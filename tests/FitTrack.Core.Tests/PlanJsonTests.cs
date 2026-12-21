using FitTrack.Core.Ai;

namespace FitTrack.Core.Tests;

public class PlanJsonTests
{
    [Fact]
    public void Parses_valid_plan()
    {
        var plan = PlanJson.Parse(Samples.PlanJson);
        Assert.Equal(3, plan.WeeklySchedule.Count);
        Assert.Equal("Squat", plan.WeeklySchedule[0].Exercises[0].Name);
        Assert.Equal(90, plan.WeeklySchedule[0].Exercises[0].RestSeconds);
    }

    [Fact]
    public void Strips_markdown_code_fence()
    {
        var plan = PlanJson.Parse("```json\n" + Samples.PlanJson + "\n```");
        Assert.Equal(3, plan.WeeklySchedule.Count);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("{\"title\":\"x\",\"weeklySchedule\":[]}")]
    [InlineData("{\"weeklySchedule\":[{\"day\":\"Monday\",\"exercises\":[]}]}")]
    [InlineData("{\"weeklySchedule\":[{\"day\":\"\",\"exercises\":[{\"name\":\"Squat\",\"sets\":3}]}]}")]
    public void Rejects_unusable_plans(string json) =>
        Assert.Throws<PlanFormatException>(() => PlanJson.Parse(json));

    [Fact]
    public void Clamps_out_of_range_numbers()
    {
        const string json = """
            {"weeklySchedule":[{"day":"Monday","exercises":[{"name":"Squat","sets":50,"reps":"5","restSeconds":-10}]}]}
            """;
        var e = PlanJson.Parse(json).WeeklySchedule[0].Exercises[0];
        Assert.Equal(10, e.Sets);
        Assert.Equal(0, e.RestSeconds);
    }

    [Fact]
    public void Round_trips_through_serialize()
    {
        var plan = PlanJson.Parse(Samples.PlanJson);
        plan.Source = "gemini";
        plan.Generator = "model-x";

        var again = PlanJson.Parse(PlanJson.Serialize(plan));

        Assert.Equal("gemini", again.Source);
        Assert.Equal("model-x", again.Generator);
        Assert.Equal(plan.WeeklySchedule.Count, again.WeeklySchedule.Count);
    }

    [Fact]
    public void Grid_rows_flatten_days_and_exercises()
    {
        var rows = PlanGridRow.From(PlanJson.Parse(Samples.PlanJson)).ToList();
        Assert.Equal(3, rows.Count);
        Assert.Equal("Wednesday", rows[1].Day);
        Assert.Equal("90 s", rows[0].Rest);
    }
}
