namespace FitTrack.Core.Ai;

public enum FitnessGoal
{
    WeightLoss,
    MuscleGain,
    Strength,
    Endurance,
    GeneralFitness,
}

public enum ExperienceLevel
{
    Beginner,
    Intermediate,
    Advanced,
}

public enum Gender
{
    Unspecified,
    Female,
    Male,
}

/// <summary>
/// What the operator enters to get a regimen. It deliberately contains no
/// name, phone number or member ID: only these anonymous metrics are sent to
/// the Gemini API.
/// </summary>
public sealed record RegimenRequest(
    int Age,
    Gender Gender,
    decimal HeightCm,
    decimal WeightKg,
    FitnessGoal Goal,
    ExperienceLevel Level,
    int DaysPerWeek,
    int SessionMinutes,
    string? Limitations = null)
{
    public const int MaxLimitationsLength = 300;

    public decimal Bmi => HeightCm <= 0 ? 0 : Math.Round(WeightKg / (HeightCm / 100m * (HeightCm / 100m)), 1);

    /// <returns>Validation messages; empty if the request is valid.</returns>
    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();
        if (Age is < 14 or > 90) errors.Add("Age must be between 14 and 90.");
        if (HeightCm is < 120 or > 230) errors.Add("Height must be between 120 and 230 cm.");
        if (WeightKg is < 30 or > 250) errors.Add("Weight must be between 30 and 250 kg.");
        if (DaysPerWeek is < 1 or > 7) errors.Add("Training days must be between 1 and 7.");
        if (SessionMinutes is < 20 or > 180) errors.Add("Session length must be between 20 and 180 minutes.");
        if (!Enum.IsDefined(typeof(FitnessGoal), Goal)) errors.Add("Unknown fitness goal.");
        if (!Enum.IsDefined(typeof(ExperienceLevel), Level)) errors.Add("Unknown experience level.");
        if (!Enum.IsDefined(typeof(Gender), Gender)) errors.Add("Unknown gender.");
        if (Limitations is { Length: > MaxLimitationsLength })
            errors.Add($"Limitations text must be at most {MaxLimitationsLength} characters.");
        return errors;
    }

    public static string GoalDisplayName(FitnessGoal goal) => goal switch
    {
        FitnessGoal.WeightLoss => "Weight loss",
        FitnessGoal.MuscleGain => "Muscle gain",
        FitnessGoal.Strength => "Strength",
        FitnessGoal.Endurance => "Endurance",
        FitnessGoal.GeneralFitness => "General fitness",
        _ => goal.ToString(),
    };
}
