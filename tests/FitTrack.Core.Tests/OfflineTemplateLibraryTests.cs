using FitTrack.Core.Ai;

namespace FitTrack.Core.Tests;

public class OfflineTemplateLibraryTests
{
    public static IEnumerable<object[]> AllCombinations() =>
        from goal in Enum.GetValues(typeof(FitnessGoal)).Cast<FitnessGoal>()
        from level in Enum.GetValues(typeof(ExperienceLevel)).Cast<ExperienceLevel>()
        from days in Enumerable.Range(1, 7)
        select new object[] { goal, level, days };

    [Theory]
    [MemberData(nameof(AllCombinations))]
    public void Every_goal_level_and_day_count_gives_a_valid_plan(FitnessGoal goal, ExperienceLevel level, int days)
    {
        var request = Samples.Request(days, goal) with { Level = level };

        var plan = new OfflineTemplateLibrary().Build(request);
        var reparsed = PlanJson.Parse(PlanJson.Serialize(plan)); // must survive the same validation as AI output

        Assert.Equal(days, reparsed.WeeklySchedule.Count);
        Assert.Equal(days, reparsed.WeeklySchedule.Select(d => d.Day).Distinct().Count());
        Assert.All(reparsed.WeeklySchedule, d => Assert.InRange(d.Exercises.Count, 4, 8));
        Assert.Equal("offline", reparsed.Source);
    }

    [Fact]
    public void Limitations_are_mentioned_in_tips()
    {
        var plan = new OfflineTemplateLibrary().Build(Samples.Request());
        Assert.Contains(plan.GeneralTips, t => t.Contains("Mild knee pain"));
    }

    [Fact]
    public void Beginners_get_fewer_sets_than_advanced()
    {
        var lib = new OfflineTemplateLibrary();
        int FirstSets(ExperienceLevel l) =>
            lib.Build(Samples.Request() with { Level = l }).WeeklySchedule[0].Exercises[0].Sets;

        Assert.True(FirstSets(ExperienceLevel.Beginner) < FirstSets(ExperienceLevel.Advanced));
    }

    [Fact]
    public void Invalid_request_is_rejected() =>
        Assert.Throws<ArgumentException>(() => new OfflineTemplateLibrary().Build(Samples.Request() with { DaysPerWeek = 0 }));
}
