using System.Net;
using FitTrack.Core.Ai;

namespace FitTrack.Core.Tests;

public class RegimenServiceTests
{
    [Fact]
    public async Task Uses_ai_plan_when_gemini_answers()
    {
        var handler = FakeHandler.Returning(HttpStatusCode.OK, Samples.GeminiResponse(Samples.PlanJson));
        var service = new RegimenService(new GeminiRegimenGenerator(new HttpClient(handler), new FakeKeySource()));

        var result = await service.GenerateAsync(Samples.Request());

        Assert.True(result.FromAi);
        Assert.Null(result.FallbackReason);
        Assert.Equal("gemini", result.Plan.Source);
    }

    [Fact]
    public async Task Falls_back_to_template_when_gemini_fails()
    {
        var handler = FakeHandler.Returning(HttpStatusCode.TooManyRequests, "{}");
        var service = new RegimenService(new GeminiRegimenGenerator(new HttpClient(handler), new FakeKeySource()));

        var result = await service.GenerateAsync(Samples.Request(days: 4));

        Assert.False(result.FromAi);
        Assert.Contains("rate limit", result.FallbackReason!, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("offline", result.Plan.Source);
        Assert.Equal(4, result.Plan.WeeklySchedule.Count);
    }

    [Fact]
    public async Task Without_ai_uses_template_and_says_why()
    {
        var result = await new RegimenService(null).GenerateAsync(Samples.Request());
        Assert.False(result.FromAi);
        Assert.Contains("FITTRACK_GEMINI_API_KEY", result.FallbackReason);
    }

    [Fact]
    public void Key_variable_does_not_clash_with_other_gemini_tools() =>
        // Reading the environment here could pull a real key into test output, so only the name is checked.
        Assert.Equal("FITTRACK_GEMINI_API_KEY", EnvironmentApiKeySource.DefaultVariable);

    [Fact]
    public async Task User_cancel_is_passed_through()
    {
        var handler = new FakeHandler(async (_, ct) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(30), ct);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });
        var service = new RegimenService(new GeminiRegimenGenerator(new HttpClient(handler), new FakeKeySource()));
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.GenerateAsync(Samples.Request(), cts.Token));
    }
}
