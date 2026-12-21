using System.Data;
using FitTrack.Core.Models;
using Microsoft.Data.SqlClient;

namespace FitTrack.Core.Data;

/// <summary>ADO.NET access to dbo.MemberPlans (AI-generated regimens).</summary>
public sealed class SqlPlanRepository : IPlanRepository
{
    private readonly string _connectionString;

    public SqlPlanRepository(string connectionString)
    {
        _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
    }

    public Task<Member?> FindMemberByIdAsync(int memberId, CancellationToken ct = default) =>
        new SqlTurnstileRepository(_connectionString).FindMemberByIdAsync(memberId, ct);

    public async Task<int> SavePlanAsync(int memberId, string fitnessGoal, string planDetailsJson, DateTime generatedDate, CancellationToken ct = default)
    {
        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand("""
            INSERT INTO dbo.MemberPlans (MemberID, FitnessGoal, PlanDetails, GeneratedDate)
            OUTPUT INSERTED.PlanID
            VALUES (@MemberID, @FitnessGoal, @PlanDetails, @GeneratedDate);
            """, conn);
        cmd.Parameters.Add("@MemberID", SqlDbType.Int).Value = memberId;
        cmd.Parameters.Add("@FitnessGoal", SqlDbType.NVarChar, 150).Value = fitnessGoal;
        cmd.Parameters.Add("@PlanDetails", SqlDbType.NVarChar, -1).Value = planDetailsJson;
        cmd.Parameters.Add("@GeneratedDate", SqlDbType.DateTime2).Value = generatedDate;
        await conn.OpenAsync(ct).ConfigureAwait(false);
        return (int)(await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false))!;
    }

    public async Task<IReadOnlyList<MemberPlan>> GetPlansForMemberAsync(int memberId, CancellationToken ct = default)
    {
        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand("""
            SELECT PlanID, MemberID, FitnessGoal, PlanDetails, GeneratedDate
            FROM dbo.MemberPlans
            WHERE MemberID = @MemberID
            ORDER BY GeneratedDate DESC, PlanID DESC;
            """, conn);
        cmd.Parameters.Add("@MemberID", SqlDbType.Int).Value = memberId;
        await conn.OpenAsync(ct).ConfigureAwait(false);
        await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        var list = new List<MemberPlan>();
        while (await reader.ReadAsync(ct).ConfigureAwait(false))
        {
            list.Add(new MemberPlan
            {
                PlanId = reader.GetInt32(0),
                MemberId = reader.GetInt32(1),
                FitnessGoal = reader.GetString(2),
                PlanDetails = reader.GetString(3),
                GeneratedDate = reader.GetDateTime(4),
            });
        }
        return list;
    }

    public async Task<bool> DeletePlanAsync(int planId, CancellationToken ct = default)
    {
        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand("DELETE FROM dbo.MemberPlans WHERE PlanID = @PlanID;", conn);
        cmd.Parameters.Add("@PlanID", SqlDbType.Int).Value = planId;
        await conn.OpenAsync(ct).ConfigureAwait(false);
        return await cmd.ExecuteNonQueryAsync(ct).ConfigureAwait(false) > 0;
    }

    /// <summary>Quick connectivity check used at start-up.</summary>
    public static async Task<bool> CanConnectAsync(string connectionString, CancellationToken ct = default)
    {
        try
        {
            await using var conn = new SqlConnection(connectionString);
            await conn.OpenAsync(ct).ConfigureAwait(false);
            await using var cmd = new SqlCommand(
                "SELECT COUNT(*) FROM sys.tables WHERE name IN ('Members', 'Attendance', 'MemberPlans');", conn);
            return (int)(await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false))! == 3;
        }
        catch (SqlException)
        {
            return false;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }
}
