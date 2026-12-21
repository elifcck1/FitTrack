using System.Text.Json;

namespace FitTrack.Core.Ai;

public sealed class PlanFormatException : Exception
{
    public PlanFormatException(string message, Exception? inner = null) : base(message, inner) { }
}

/// <summary>
/// (De)serializes <see cref="WorkoutPlan"/> with System.Text.Json and checks
/// that a plan coming from the model is usable before it is shown or saved.
/// </summary>
public static class PlanJson
{
    public const int MaxExercisesPerDay = 15;
    private const int MaxTextLength = 400;

    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = false,
    };

    public static string Serialize(WorkoutPlan plan) => JsonSerializer.Serialize(plan, Options);

    /// <summary>Parses and validates plan JSON (model output or a saved PlanDetails value).</summary>
    /// <exception cref="PlanFormatException">The JSON is malformed or the plan is unusable.</exception>
    public static WorkoutPlan Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            throw new PlanFormatException("The plan is empty.");

        WorkoutPlan? plan;
        try
        {
            plan = JsonSerializer.Deserialize<WorkoutPlan>(StripCodeFence(json), Options);
        }
        catch (JsonException ex)
        {
            throw new PlanFormatException("The plan is not valid JSON.", ex);
        }

        if (plan is null)
            throw new PlanFormatException("The plan is empty.");

        Normalize(plan);
        return plan;
    }

    /// <summary>Models sometimes wrap JSON in ```json fences even when asked not to.</summary>
    internal static string StripCodeFence(string text)
    {
        var t = text.Trim();
        if (!t.StartsWith("```", StringComparison.Ordinal))
            return t;
        var firstNewLine = t.IndexOf('\n');
        var lastFence = t.LastIndexOf("```", StringComparison.Ordinal);
        if (firstNewLine < 0 || lastFence <= firstNewLine)
            return t;
        return t[(firstNewLine + 1)..lastFence].Trim();
    }

    private static void Normalize(WorkoutPlan plan)
    {
        plan.WeeklySchedule ??= new();
        plan.GeneralTips ??= new();

        plan.WeeklySchedule.RemoveAll(d => d is null);
        if (plan.WeeklySchedule.Count is 0 or > 7)
            throw new PlanFormatException($"The plan must have 1 to 7 training days (got {plan.WeeklySchedule.Count}).");

        foreach (var day in plan.WeeklySchedule)
        {
            day.Day = Clip(day.Day);
            day.Focus = Clip(day.Focus);
            day.Exercises ??= new();
            day.Exercises.RemoveAll(e => e is null || string.IsNullOrWhiteSpace(e.Name));
            if (string.IsNullOrWhiteSpace(day.Day))
                throw new PlanFormatException("A training day has no name.");
            if (day.Exercises.Count == 0)
                throw new PlanFormatException($"{day.Day} has no exercises.");
            if (day.Exercises.Count > MaxExercisesPerDay)
                day.Exercises = day.Exercises.Take(MaxExercisesPerDay).ToList();

            foreach (var e in day.Exercises)
            {
                e.Name = Clip(e.Name);
                e.Reps = Clip(e.Reps);
                e.Notes = Clip(e.Notes);
                e.Sets = Math.Clamp(e.Sets, 1, 10);
                e.RestSeconds = Math.Clamp(e.RestSeconds, 0, 600);
            }
        }

        plan.Title = Clip(plan.Title);
        plan.Summary = Clip(plan.Summary);
        plan.GeneralTips = plan.GeneralTips.Where(t => !string.IsNullOrWhiteSpace(t)).Select(Clip).Take(10).ToList();
    }

    private static string Clip(string? s)
    {
        s = s?.Trim() ?? "";
        return s.Length > MaxTextLength ? s[..MaxTextLength] : s;
    }
}
