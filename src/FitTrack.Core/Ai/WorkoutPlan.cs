namespace FitTrack.Core.Ai;

/// <summary>
/// A weekly workout regimen. This is both the shape Gemini is asked to return
/// (see <see cref="GeminiRegimenGenerator"/>) and what is stored as JSON in
/// MemberPlans.PlanDetails.
/// </summary>
public sealed class WorkoutPlan
{
    public string Title { get; set; } = "";
    public string Summary { get; set; } = "";
    public List<WorkoutDay> WeeklySchedule { get; set; } = new();
    public List<string> GeneralTips { get; set; } = new();

    /// <summary>"gemini" or "offline". Filled in by FitTrack, not by the model.</summary>
    public string Source { get; set; } = "";

    /// <summary>Gemini model name, or the template name for offline plans.</summary>
    public string Generator { get; set; } = "";
}

public sealed class WorkoutDay
{
    public string Day { get; set; } = "";
    public string Focus { get; set; } = "";
    public List<Exercise> Exercises { get; set; } = new();
}

public sealed class Exercise
{
    public string Name { get; set; } = "";
    public int Sets { get; set; }
    public string Reps { get; set; } = "";
    public int RestSeconds { get; set; }
    public string Notes { get; set; } = "";
}

/// <summary>One flattened row for the DataGridView on the AI plan form.</summary>
public sealed record PlanGridRow(string Day, string Focus, string Exercise, int Sets, string Reps, string Rest, string Notes)
{
    public static IEnumerable<PlanGridRow> From(WorkoutPlan plan) =>
        plan.WeeklySchedule.SelectMany(d => d.Exercises.Select(e =>
            new PlanGridRow(d.Day, d.Focus, e.Name, e.Sets, e.Reps,
                e.RestSeconds > 0 ? $"{e.RestSeconds} s" : "-", e.Notes)));
}
