using FitTrack.Core.Common;

namespace FitTrack.Core.Ai;

/// <summary>
/// Local, rule-based regimen templates. Used when Gemini is unavailable
/// (no key, no internet, timeout, rate limit, unusable answer), so the
/// operator always gets a plan.
/// </summary>
public sealed class OfflineTemplateLibrary : IRegimenGenerator
{
    public string Name => "Offline template library";

    public Task<WorkoutPlan> GenerateAsync(RegimenRequest request, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(Build(request));
    }

    public WorkoutPlan Build(RegimenRequest request)
    {
        var errors = request.Validate();
        if (errors.Count > 0)
            throw new ArgumentException(string.Join(" ", errors), nameof(request));

        var dose = DoseFor(request.Goal, request.Level);
        var days = WeekdaysFor(request.DaysPerWeek);
        var split = SplitFor(request.Goal, request.DaysPerWeek);
        var perDay = MathUtil.Clamp(request.SessionMinutes / 10, 4, 8);

        var plan = new WorkoutPlan
        {
            Title = $"{RegimenRequest.GoalDisplayName(request.Goal)} – {request.DaysPerWeek} day(s) per week ({request.Level})",
            Summary = $"Template plan for {RegimenRequest.GoalDisplayName(request.Goal).ToLowerInvariant()}: " +
                      $"{dose.Sets} sets of {dose.Reps} with {dose.Rest} s rest. Increase the load gradually when all sets feel easy.",
            Source = "offline",
            Generator = Name,
        };

        for (var i = 0; i < days.Length; i++)
        {
            var focus = split[i % split.Length];
            var pool = Pools[focus];
            var day = new WorkoutDay { Day = days[i], Focus = FocusName(focus) };
            // Rotate the pool so repeated focus days are not identical.
            var offset = i / split.Length;
            for (var k = 0; k < Math.Min(perDay, pool.Length); k++)
            {
                var name = pool[(k + offset) % pool.Length];
                day.Exercises.Add(CardioMachines.Contains(name)
                    ? new Exercise { Name = name, Sets = 1, Reps = request.Goal == FitnessGoal.Endurance ? "25 min" : "15 min", RestSeconds = 0, Notes = "Moderate pace; you should still be able to talk." }
                    : TimedHolds.Contains(name)
                        ? new Exercise { Name = name, Sets = Math.Min(dose.Sets, 3), Reps = "30-45 s", RestSeconds = 30, Notes = "" }
                        : new Exercise { Name = name, Sets = dose.Sets, Reps = dose.Reps, RestSeconds = dose.Rest, Notes = "" });
            }
            plan.WeeklySchedule.Add(day);
        }

        plan.GeneralTips.Add("Warm up for 5–10 minutes before every session and cool down afterwards.");
        plan.GeneralTips.Add("Use a weight you can lift with good form for every repetition.");
        plan.GeneralTips.Add("Sleep 7–9 hours and drink enough water on training days.");
        if (request.Goal == FitnessGoal.WeightLoss)
            plan.GeneralTips.Add("Combine training with a moderate calorie deficit; ask a dietitian for a meal plan.");
        if (!string.IsNullOrWhiteSpace(request.Limitations))
            plan.GeneralTips.Add($"Limitation noted ({request.Limitations!.Trim()}): a trainer should check and adapt this template before the first session.");

        return plan;
    }

    private enum Focus { FullBody, Upper, Lower, Push, Pull, Legs, Cardio, CoreMobility }

    private static readonly Dictionary<Focus, string[]> Pools = new()
    {
        [Focus.FullBody] = new[] { "Goblet squat", "Dumbbell bench press", "Seated cable row", "Romanian deadlift", "Dumbbell shoulder press", "Lat pulldown", "Plank", "Walking lunges" },
        [Focus.Upper] = new[] { "Barbell bench press", "Bent-over row", "Overhead press", "Lat pulldown", "Incline dumbbell press", "Face pull", "Biceps curl", "Triceps pushdown" },
        [Focus.Lower] = new[] { "Back squat", "Romanian deadlift", "Leg press", "Walking lunges", "Leg curl", "Standing calf raise", "Hip thrust", "Hanging knee raise" },
        [Focus.Push] = new[] { "Barbell bench press", "Overhead press", "Incline dumbbell press", "Cable chest fly", "Lateral raise", "Triceps pushdown", "Dips (assisted if needed)", "Push-ups" },
        [Focus.Pull] = new[] { "Deadlift", "Pull-ups (assisted if needed)", "Bent-over row", "Seated cable row", "Face pull", "Biceps curl", "Hammer curl", "Back extension" },
        [Focus.Legs] = new[] { "Back squat", "Leg press", "Romanian deadlift", "Bulgarian split squat", "Leg curl", "Leg extension", "Standing calf raise", "Cable crunch" },
        [Focus.Cardio] = new[] { "Treadmill brisk walk or jog", "Rowing machine intervals", "Stationary bike", "Elliptical trainer", "Plank", "Dead bug", "Mountain climbers", "Stretching routine" },
        [Focus.CoreMobility] = new[] { "Plank", "Side plank", "Dead bug", "Bird dog", "Glute bridge", "Cat-cow stretch", "Hip flexor stretch", "Stationary bike" },
    };

    private static readonly HashSet<string> CardioMachines = new(StringComparer.Ordinal)
    {
        "Treadmill brisk walk or jog", "Rowing machine intervals", "Stationary bike", "Elliptical trainer",
    };

    private static readonly HashSet<string> TimedHolds = new(StringComparer.Ordinal)
    {
        "Plank", "Side plank", "Mountain climbers", "Stretching routine", "Cat-cow stretch", "Hip flexor stretch",
    };

    private static Focus[] SplitFor(FitnessGoal goal, int days)
    {
        switch (goal)
        {
            case FitnessGoal.WeightLoss:
            case FitnessGoal.Endurance:
                return days <= 2
                    ? new[] { Focus.FullBody, Focus.Cardio }
                    : new[] { Focus.FullBody, Focus.Cardio, Focus.FullBody, Focus.Cardio, Focus.CoreMobility };
            case FitnessGoal.GeneralFitness:
                return days <= 3
                    ? new[] { Focus.FullBody, Focus.Cardio, Focus.FullBody }
                    : new[] { Focus.Upper, Focus.Lower, Focus.Cardio, Focus.FullBody, Focus.CoreMobility };
            default: // MuscleGain, Strength
                return days switch
                {
                    <= 3 => new[] { Focus.FullBody },
                    4 => new[] { Focus.Upper, Focus.Lower },
                    _ => new[] { Focus.Push, Focus.Pull, Focus.Legs },
                };
        }
    }

    private static string[] WeekdaysFor(int days) => days switch
    {
        1 => new[] { "Monday" },
        2 => new[] { "Monday", "Thursday" },
        3 => new[] { "Monday", "Wednesday", "Friday" },
        4 => new[] { "Monday", "Tuesday", "Thursday", "Friday" },
        5 => new[] { "Monday", "Tuesday", "Wednesday", "Friday", "Saturday" },
        6 => new[] { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday" },
        _ => new[] { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" },
    };

    private readonly record struct Dose(int Sets, string Reps, int Rest);

    private static Dose DoseFor(FitnessGoal goal, ExperienceLevel level)
    {
        var d = goal switch
        {
            FitnessGoal.Strength => new Dose(5, "4-6", 150),
            FitnessGoal.MuscleGain => new Dose(4, "8-12", 90),
            FitnessGoal.WeightLoss => new Dose(3, "12-15", 45),
            FitnessGoal.Endurance => new Dose(3, "15-20", 30),
            _ => new Dose(3, "10-12", 60),
        };
        return level switch
        {
            ExperienceLevel.Beginner => d with { Sets = Math.Max(2, d.Sets - 1) },
            ExperienceLevel.Advanced => d with { Sets = Math.Min(6, d.Sets + 1) },
            _ => d,
        };
    }

    private static string FocusName(Focus f) => f switch
    {
        Focus.FullBody => "Full body",
        Focus.Upper => "Upper body",
        Focus.Lower => "Lower body",
        Focus.Push => "Push (chest, shoulders, triceps)",
        Focus.Pull => "Pull (back, biceps)",
        Focus.Legs => "Legs",
        Focus.Cardio => "Cardio + core",
        Focus.CoreMobility => "Core + mobility",
        _ => f.ToString(),
    };
}
