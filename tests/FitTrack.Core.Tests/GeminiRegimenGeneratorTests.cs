using System.Net;
using FitTrack.Core.Ai;

namespace FitTrack.Core.Tests;

public class GeminiRegimenGeneratorTests
{
    private static GeminiRegimenGenerator Create(FakeHandler handler, IApiKeySource? keys = null, TimeSpan? timeout = null) =>
        new(new HttpClient(handler), keys ?? new FakeKeySource(),
            new GeminiOptions { Model = "test-model", Timeout = timeout ?? TimeSpan.FromSeconds(5), RetryDelay = TimeSpan.FromMilliseconds(10) });

    [Fact]
    public async Task Sends_key_in_header_not_in_url()
    {
        var handler = FakeHandler.Returning(HttpStatusCode.OK, Samples.GeminiResponse(Samples.PlanJson));

        await Create(handler).GenerateAsync(Samples.Request());

        var req = handler.LastRequest!;
        Assert.Equal(HttpMethod.Post, req.Method);
        Assert.EndsWith("/v1beta/models/test-model:generateContent", req.RequestUri!.AbsoluteUri);
        Assert.DoesNotContain(FakeKeySource.Key, req.RequestUri.ToString());
        Assert.Equal(FakeKeySource.Key, Assert.Single(req.Headers.GetValues("x-goog-api-key")));
    }

    [Fact]
    public async Task Requests_structured_json_output_with_member_metrics()
    {
        var handler = FakeHandler.Returning(HttpStatusCode.OK, Samples.GeminiResponse(Samples.PlanJson));

        await Create(handler).GenerateAsync(Samples.Request(days: 3));

        var body = Json.Parse(handler.LastRequestBody!);
        var config = Json.Get(body, "generationConfig");
        Assert.Equal("application/json", Json.AsString(Json.Get(config, "responseMimeType")));
        Assert.NotNull(Json.Get(Json.Get(Json.Get(config, "responseSchema"), "properties"), "weeklySchedule"));
        var firstPart = Json.AsArray(Json.Get(Json.AsArray(Json.Get(body, "contents"))![0], "parts"))![0];
        var prompt = Json.AsString(Json.Get(firstPart, "text"))!;
        Assert.Contains("Muscle gain", prompt);
        Assert.Contains("exactly 3 training days", prompt);
        Assert.Contains("Mild knee pain", prompt);
        Assert.NotNull(Json.Get(body, "systemInstruction"));
    }

    [Fact]
    public async Task Parses_plan_and_marks_source()
    {
        var handler = FakeHandler.Returning(HttpStatusCode.OK, Samples.GeminiResponse(Samples.PlanJson));

        var plan = await Create(handler).GenerateAsync(Samples.Request());

        Assert.Equal("gemini", plan.Source);
        Assert.Equal("test-model", plan.Generator);
        Assert.Equal(3, plan.WeeklySchedule.Count);
    }

    [Fact]
    public async Task Missing_key_fails_without_calling_the_api()
    {
        var handler = FakeHandler.Returning(HttpStatusCode.OK, "{}");

        var ex = await Assert.ThrowsAsync<GeminiException>(() =>
            Create(handler, new FakeKeySource(null)).GenerateAsync(Samples.Request()));

        Assert.Equal(GeminiErrorKind.MissingApiKey, ex.Kind);
        Assert.Equal(0, handler.Calls);
    }

    [Theory]
    [InlineData((HttpStatusCode)429, GeminiErrorKind.RateLimited)]
    [InlineData(HttpStatusCode.Forbidden, GeminiErrorKind.Unauthorized)]
    [InlineData(HttpStatusCode.ServiceUnavailable, GeminiErrorKind.ServerError)]
    [InlineData(HttpStatusCode.NotFound, GeminiErrorKind.BadResponse)]
    public async Task Http_errors_are_mapped(HttpStatusCode status, GeminiErrorKind kind)
    {
        var handler = FakeHandler.Returning(status, """{"error":{"message":"something went wrong"}}""");
        var ex = await Assert.ThrowsAsync<GeminiException>(() => Create(handler).GenerateAsync(Samples.Request()));
        Assert.Equal(kind, ex.Kind);
    }

    [Fact]
    public async Task Error_messages_never_contain_the_key()
    {
        // Worst case: the API echoes the key back in its error text.
        var handler = FakeHandler.Returning(HttpStatusCode.BadRequest,
            $$$"""{"error":{"message":"API key not valid: {{{FakeKeySource.Key}}}"}}""");

        var ex = await Assert.ThrowsAsync<GeminiException>(() => Create(handler).GenerateAsync(Samples.Request()));

        Assert.Equal(GeminiErrorKind.Unauthorized, ex.Kind);
        Assert.DoesNotContain(FakeKeySource.Key, ex.ToString());
    }

    [Fact]
    public async Task Free_tier_unavailable_error_is_short_and_readable()
    {
        // Text Google returned on 2026-12-21 for a key whose project has no billing.
        var handler = FakeHandler.Returning(HttpStatusCode.Forbidden, """
            {"error":{"code":403,"message":"The Gemini API free tier is not available for this project. To use the Gemini API, please set up billing to upgrade to the paid tier at https://aistudio.google.com/billing. For more information, see https://aistudio.google.com/docs/troubleshooting#project-unavailable.","status":"PERMISSION_DENIED"}}
            """);

        var ex = await Assert.ThrowsAsync<GeminiException>(() => Create(handler).GenerateAsync(Samples.Request()));

        Assert.Equal(GeminiErrorKind.Unauthorized, ex.Kind);
        Assert.Equal("Gemini refused requests from this key's project. The Gemini API free tier is not available for this project.", ex.Message);
    }

    [Theory]
    [InlineData("", "")]
    [InlineData("Short message.", "Short message.")]
    [InlineData("Only a link: https://x.y/z.", "")]
    public void Shorten_for_screen_drops_link_sentences(string input, string expected) =>
        Assert.Equal(expected, GeminiRegimenGenerator.ShortenForScreen(input));

    [Fact]
    public void Shorten_for_screen_clips_long_text()
    {
        var shortened = GeminiRegimenGenerator.ShortenForScreen(new string('a', 500));
        Assert.Equal(200, shortened.Length);
        Assert.EndsWith("...", shortened);
    }

    [Fact]
    public async Task Temporary_server_error_is_retried_once_then_succeeds()
    {
        var calls = 0;
        var handler = new FakeHandler((_, _) => Task.FromResult(++calls == 1
            ? new HttpResponseMessage(HttpStatusCode.ServiceUnavailable) { Content = new StringContent("""{"error":{"message":"This model is currently experiencing high demand."}}""") }
            : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(Samples.GeminiResponse(Samples.PlanJson)) }));

        var plan = await Create(handler).GenerateAsync(Samples.Request());

        Assert.Equal(2, handler.Calls);
        Assert.Equal("gemini", plan.Source);
    }

    [Fact]
    public async Task Server_error_twice_gives_up_after_one_retry()
    {
        var handler = FakeHandler.Returning(HttpStatusCode.ServiceUnavailable, """{"error":{"message":"high demand"}}""");
        var ex = await Assert.ThrowsAsync<GeminiException>(() => Create(handler).GenerateAsync(Samples.Request()));
        Assert.Equal(GeminiErrorKind.ServerError, ex.Kind);
        Assert.Equal(2, handler.Calls);
    }

    [Fact]
    public async Task Rate_limit_is_not_retried()
    {
        var handler = FakeHandler.Returning((HttpStatusCode)429, "{}");
        await Assert.ThrowsAsync<GeminiException>(() => Create(handler).GenerateAsync(Samples.Request()));
        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public async Task Slow_answer_times_out()
    {
        var handler = new FakeHandler(async (_, ct) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(30), ct);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });

        var ex = await Assert.ThrowsAsync<GeminiException>(() =>
            Create(handler, timeout: TimeSpan.FromMilliseconds(100)).GenerateAsync(Samples.Request()));

        Assert.Equal(GeminiErrorKind.Timeout, ex.Kind);
    }

    [Fact]
    public async Task User_cancel_is_not_reported_as_timeout()
    {
        var handler = new FakeHandler(async (_, ct) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(30), ct);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            Create(handler).GenerateAsync(Samples.Request(), cts.Token));
    }

    [Fact]
    public async Task Network_failure_is_reported()
    {
        var handler = new FakeHandler((_, _) => throw new HttpRequestException("No such host"));
        var ex = await Assert.ThrowsAsync<GeminiException>(() => Create(handler).GenerateAsync(Samples.Request()));
        Assert.Equal(GeminiErrorKind.Network, ex.Kind);
    }

    [Theory]
    [InlineData("""{"promptFeedback":{"blockReason":"SAFETY"}}""", GeminiErrorKind.Blocked)]
    [InlineData("""{"candidates":[{"finishReason":"SAFETY"}]}""", GeminiErrorKind.Blocked)]
    [InlineData("""{"candidates":[]}""", GeminiErrorKind.BadResponse)]
    [InlineData("""{"candidates":[{"content":{"parts":[{"text":""}]},"finishReason":"MAX_TOKENS"}]}""", GeminiErrorKind.BadResponse)]
    [InlineData("<html>oops</html>", GeminiErrorKind.BadResponse)]
    [InlineData("""{"candidates":[{"content":{"parts":[{"text":5}]}}]}""", GeminiErrorKind.BadResponse)]
    [InlineData("""{"candidates":{"oops":true}}""", GeminiErrorKind.BadResponse)]
    public async Task Unusable_responses_are_reported(string body, GeminiErrorKind kind)
    {
        var handler = FakeHandler.Returning(HttpStatusCode.OK, body);
        var ex = await Assert.ThrowsAsync<GeminiException>(() => Create(handler).GenerateAsync(Samples.Request()));
        Assert.Equal(kind, ex.Kind);
    }

    [Fact]
    public async Task Malformed_plan_json_is_reported_as_bad_response()
    {
        var handler = FakeHandler.Returning(HttpStatusCode.OK, Samples.GeminiResponse("{\"weeklySchedule\": []}"));
        var ex = await Assert.ThrowsAsync<GeminiException>(() => Create(handler).GenerateAsync(Samples.Request()));
        Assert.Equal(GeminiErrorKind.BadResponse, ex.Kind);
    }

    [Fact]
    public void Thought_parts_are_ignored()
    {
        var body = $$$"""
            {"candidates":[{"content":{"parts":[{"text":"thinking...","thought":true},{"text":{{{Json.Serialize(Samples.PlanJson)}}}}]}}]}
            """;
        var text = GeminiRegimenGenerator.ExtractText(body);
        Assert.DoesNotContain("thinking", text);
    }

    [Fact]
    public async Task Invalid_request_is_rejected_before_calling_the_api()
    {
        var handler = FakeHandler.Returning(HttpStatusCode.OK, "{}");
        var bad = Samples.Request() with { Age = 5 };
        await Assert.ThrowsAsync<ArgumentException>(() => Create(handler).GenerateAsync(bad));
        Assert.Equal(0, handler.Calls);
    }
}
