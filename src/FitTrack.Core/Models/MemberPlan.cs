namespace FitTrack.Core.Models;

/// <summary>
/// A row of dbo.MemberPlans. <see cref="PlanDetails"/> holds the workout plan
/// as JSON (see <see cref="Ai.PlanJson"/>).
/// </summary>
public sealed class MemberPlan
{
    public int PlanId { get; init; }
    public int MemberId { get; init; }
    public string FitnessGoal { get; init; } = "";
    public string PlanDetails { get; init; } = "";
    public DateTime GeneratedDate { get; init; }
}
