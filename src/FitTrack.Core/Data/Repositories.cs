using FitTrack.Core.Models;

namespace FitTrack.Core.Data;

/// <summary>
/// Data access the turnstile terminal needs. The SQL Server implementation is
/// <see cref="SqlTurnstileRepository"/>; tests and demo mode use
/// <see cref="InMemoryFitTrackStore"/>.
/// </summary>
public interface ITurnstileRepository
{
    Task<Member?> FindMemberByIdAsync(int memberId, CancellationToken ct = default);

    /// <param name="phone10">National number without leading 0, e.g. "5321234567".</param>
    Task<IReadOnlyList<Member>> FindMembersByPhoneAsync(string phone10, CancellationToken ct = default);

    Task<DateTime?> GetLastCheckInAsync(int memberId, CancellationToken ct = default);

    Task<AttendanceRecord> AddCheckInAsync(int memberId, DateTime checkInTime, string gate, CancellationToken ct = default);

    Task<IReadOnlyList<AttendanceRecord>> GetRecentCheckInsAsync(int count, CancellationToken ct = default);
}

/// <summary>Data access the AI regimen module needs (dbo.MemberPlans).</summary>
public interface IPlanRepository
{
    Task<Member?> FindMemberByIdAsync(int memberId, CancellationToken ct = default);

    /// <returns>The new PlanID.</returns>
    Task<int> SavePlanAsync(int memberId, string fitnessGoal, string planDetailsJson, DateTime generatedDate, CancellationToken ct = default);

    Task<IReadOnlyList<MemberPlan>> GetPlansForMemberAsync(int memberId, CancellationToken ct = default);

    /// <returns>True if a row was deleted.</returns>
    Task<bool> DeletePlanAsync(int planId, CancellationToken ct = default);
}
