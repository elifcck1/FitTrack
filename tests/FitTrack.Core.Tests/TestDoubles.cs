using System.Net;
using FitTrack.Core.Ai;

namespace FitTrack.Core.Tests;

/// <summary>Clock that tests move by hand. Local time zone is UTC so results do not depend on the machine.</summary>
internal sealed class ManualClock : TimeProvider
{
    private DateTimeOffset _now;

    public ManualClock(DateTime localNow) => _now = new DateTimeOffset(localNow, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => _now;

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    public void Advance(TimeSpan by) => _now += by;
}

/// <summary>Fixed fake key. Tests never read a real key from the environment.</summary>
internal sealed class FakeKeySource : IApiKeySource
{
    public const string Key = "test-key-NOT-A-REAL-KEY";
    private readonly string? _key;

    public FakeKeySource(string? key = Key) => _key = key;

    public string? GetApiKey() => _key;
}

/// <summary>HttpMessageHandler that records the request and returns a canned answer.</summary>
internal sealed class FakeHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _respond;

    public FakeHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond) => _respond = respond;

    public static FakeHandler Returning(HttpStatusCode status, string body) =>
        new((_, _) => Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) }));

    public HttpRequestMessage? LastRequest { get; private set; }
    public string? LastRequestBody { get; private set; }
    public int Calls { get; private set; }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        Calls++;
        LastRequest = request;
        LastRequestBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(ct);
        return await _respond(request, ct);
    }
}

internal static class Samples
{
    public static RegimenRequest Request(int days = 3, FitnessGoal goal = FitnessGoal.MuscleGain) =>
        new(Age: 25, Gender: Gender.Female, HeightCm: 168, WeightKg: 62, Goal: goal,
            Level: ExperienceLevel.Intermediate, DaysPerWeek: days, SessionMinutes: 60, Limitations: "Mild knee pain");

    public const string PlanJson = """
        {
          "title": "3-day muscle gain",
          "summary": "Full body three times a week.",
          "weeklySchedule": [
            { "day": "Monday", "focus": "Full body", "exercises": [ { "name": "Squat", "sets": 4, "reps": "8-10", "restSeconds": 90, "notes": "" } ] },
            { "day": "Wednesday", "focus": "Upper", "exercises": [ { "name": "Bench press", "sets": 4, "reps": "8-10", "restSeconds": 90 } ] },
            { "day": "Friday", "focus": "Lower", "exercises": [ { "name": "Leg press", "sets": 3, "reps": "12", "restSeconds": 60 } ] }
          ],
          "generalTips": ["Warm up."]
        }
        """;

    /// <summary>Wraps text the way the generateContent endpoint returns it.</summary>
    public static string GeminiResponse(string text)
    {
        var escaped = System.Text.Json.JsonSerializer.Serialize(text);
        return $$"""
            { "candidates": [ { "content": { "role": "model", "parts": [ { "text": {{escaped}} } ] }, "finishReason": "STOP" } ] }
            """;
    }
}
