using System.Collections;
using FitTrack.Core.Common;

namespace FitTrack.Core.Ai;

public sealed class PlanFormatException : Exception
{
    public PlanFormatException(string message, Exception? inner = null) : base(message, inner) { }
}

/// <summary>
/// (De)serializes <see cref="WorkoutPlan"/> as camelCase JSON and checks that a
/// plan coming from the model is usable before it is shown or saved.
/// Property names are matched ignoring case, and numbers written as strings
/// ("sets": "3") are accepted.
/// </summary>
public static class PlanJson
{
    public const int MaxExercisesPerDay = 15;
    private const int MaxTextLength = 400;

    public static string Serialize(WorkoutPlan plan) => Json.Serialize(new
    {
        title = plan.Title,
        summary = plan.Summary,
        weeklySchedule = plan.WeeklySchedule.Select(d => new
        {
            day = d.Day,
            focus = d.Focus,
            exercises = d.Exercises.Select(e => new
            {
                name = e.Name,
                sets = e.Sets,
                reps = e.Reps,
                restSeconds = e.RestSeconds,
                notes = e.Notes,
            }).ToList(),
        }).ToList(),
        generalTips = plan.GeneralTips,
        source = plan.Source,
        generator = plan.Generator,
    });

    /// <summary>Parses and validates plan JSON (model output or a saved PlanDetails value).</summary>
    /// <exception cref="PlanFormatException">The JSON is malformed or the plan is unusable.</exception>
    public static WorkoutPlan Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            throw new PlanFormatException("The plan is empty.");

        WorkoutPlan plan;
        try
        {
            var root = Json.Parse(StripCodeFence(json!));
            if (root is null)
                throw new PlanFormatException("The plan is empty.");
            if (!Json.IsObject(root))
                throw new PlanFormatException("The plan is not valid JSON.");
            plan = ReadPlan(root);
        }
        catch (FormatException ex)
        {
            throw new PlanFormatException("The plan is not valid JSON.", ex);
        }

        Normalize(plan);
        return plan;
    }

    private static WorkoutPlan ReadPlan(object root) => new()
    {
        Title = Json.AsString(Json.Get(root, "title")) ?? "",
        Summary = Json.AsString(Json.Get(root, "summary")) ?? "",
        WeeklySchedule = ReadList(Json.Get(root, "weeklySchedule"), d => new WorkoutDay
        {
            Day = Json.AsString(Json.Get(d, "day")) ?? "",
            Focus = Json.AsString(Json.Get(d, "focus")) ?? "",
            Exercises = ReadList(Json.Get(d, "exercises"), e => new Exercise
            {
                Name = Json.AsString(Json.Get(e, "name")) ?? "",
                Sets = Json.AsInt(Json.Get(e, "sets")) ?? 0,
                Reps = Json.AsString(Json.Get(e, "reps")) ?? "",
                RestSeconds = Json.AsInt(Json.Get(e, "restSeconds")) ?? 0,
                Notes = Json.AsString(Json.Get(e, "notes")) ?? "",
            }),
        }),
        GeneralTips = ReadList(Json.Get(root, "generalTips"), t => Json.AsString(t) ?? ""),
        Source = Json.AsString(Json.Get(root, "source")) ?? "",
        Generator = Json.AsString(Json.Get(root, "generator")) ?? "",
    };

    /// <summary>Reads a JSON array; null items are skipped, a non-array value is an error.</summary>
    private static List<T> ReadList<T>(object? value, Func<object, T> read)
    {
        if (value is null)
            return new List<T>();
        if (value is not IList items)
            throw new FormatException("Expected a JSON array.");
        var list = new List<T>(items.Count);
        foreach (var item in items)
        {
            if (item is null)
                continue;
            if (typeof(T) != typeof(string) && !Json.IsObject(item))
                throw new FormatException("Expected a JSON object.");
            list.Add(read(item));
        }
        return list;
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
        return t.Substring(firstNewLine + 1, lastFence - firstNewLine - 1).Trim();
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
                e.Sets = MathUtil.Clamp(e.Sets, 1, 10);
                e.RestSeconds = MathUtil.Clamp(e.RestSeconds, 0, 600);
            }
        }

        plan.Title = Clip(plan.Title);
        plan.Summary = Clip(plan.Summary);
        plan.GeneralTips = plan.GeneralTips.Where(t => !string.IsNullOrWhiteSpace(t)).Select(Clip).Take(10).ToList();
    }

    private static string Clip(string? s)
    {
        s = s?.Trim() ?? "";
        return s.Length > MaxTextLength ? s.Substring(0, MaxTextLength) : s;
    }
}
