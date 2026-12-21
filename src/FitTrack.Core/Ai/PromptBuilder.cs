using System.Globalization;
using System.Text;

namespace FitTrack.Core.Ai;

/// <summary>Builds the instruction and user prompt sent to Gemini.</summary>
public static class PromptBuilder
{
    public const string SystemInstruction =
        "You are a certified personal trainer working at a fitness center. " +
        "You write safe, realistic weekly gym workout regimens for members. " +
        "Use only exercises that can be done in a standard gym. " +
        "Respect every limitation or injury the member mentions and avoid exercises that would aggravate it. " +
        "Do not give medical or dietary advice beyond general, safe tips. " +
        "Answer only with JSON that matches the given schema.";

    public static string BuildUserPrompt(RegimenRequest r)
    {
        var inv = CultureInfo.InvariantCulture;
        var sb = new StringBuilder();
        sb.AppendLine("Create a one-week gym workout regimen for this member.");
        sb.AppendLine();
        sb.AppendLine($"- Goal: {RegimenRequest.GoalDisplayName(r.Goal)}");
        sb.AppendLine($"- Experience level: {r.Level}");
        sb.AppendLine($"- Age: {r.Age}");
        sb.AppendLine($"- Gender: {r.Gender}");
        sb.AppendLine(string.Create(inv, $"- Height: {r.HeightCm:0} cm, weight: {r.WeightKg:0.#} kg, BMI: {r.Bmi:0.0}"));
        sb.AppendLine($"- Training days per week: {r.DaysPerWeek}");
        sb.AppendLine($"- Session length: about {r.SessionMinutes} minutes");
        var limitations = string.IsNullOrWhiteSpace(r.Limitations) ? "none" : r.Limitations.Trim();
        sb.AppendLine($"- Limitations / injuries: {limitations}");
        sb.AppendLine();
        sb.AppendLine("Rules:");
        sb.AppendLine($"- weeklySchedule must contain exactly {r.DaysPerWeek} training days; name each day with an English weekday (Monday ... Sunday) and leave rest days between hard sessions where possible.");
        sb.AppendLine("- Each day has a short focus (e.g. \"Upper body\", \"Cardio + core\") and 4 to 8 exercises that fit in the session length.");
        sb.AppendLine("- reps is a string such as \"8-10\", \"12\" or \"30 s\"; restSeconds is an integer.");
        sb.AppendLine("- Keep notes short (one sentence). Give 3 to 5 generalTips.");
        return sb.ToString();
    }
}
