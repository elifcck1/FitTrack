using System.Data;
using FitTrack.Core.Models;
using Microsoft.Data.SqlClient;

namespace FitTrack.Core.Data;

/// <summary>
/// ADO.NET access to dbo.Members / dbo.Attendance for the turnstile.
/// Every value goes in as a typed parameter (no string concatenation).
/// When the team's shared DatabaseHelper is ready, these methods can call it
/// instead of opening their own connections; the interface stays the same.
/// </summary>
public sealed class SqlTurnstileRepository : ITurnstileRepository
{
    private readonly string _connectionString;

    public SqlTurnstileRepository(string connectionString)
    {
        _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
    }

    internal const string MemberSelect = """
        SELECT m.MemberID, m.PackageID, m.FullName, m.PhoneNumber, m.StartDate, m.EndDate, m.IsActive, p.PackageName
        FROM dbo.Members AS m
        LEFT JOIN dbo.Packages AS p ON p.PackageID = m.PackageID
        """;

    // Compare on the last 10 digits so "0532 123 45 67", "+90 532..." and
    // "5321234567" stored by the registration form all match.
    internal const string PhoneDigits =
        "RIGHT(REPLACE(REPLACE(REPLACE(REPLACE(REPLACE(m.PhoneNumber, ' ', ''), '-', ''), '(', ''), ')', ''), '+', ''), 10)";

    public async Task<Member?> FindMemberByIdAsync(int memberId, CancellationToken ct = default)
    {
        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(MemberSelect + " WHERE m.MemberID = @MemberID;", conn);
        cmd.Parameters.Add("@MemberID", SqlDbType.Int).Value = memberId;
        await conn.OpenAsync(ct).ConfigureAwait(false);
        await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        return await reader.ReadAsync(ct).ConfigureAwait(false) ? ReadMember(reader) : null;
    }

    public async Task<IReadOnlyList<Member>> FindMembersByPhoneAsync(string phone10, CancellationToken ct = default)
    {
        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(MemberSelect + $" WHERE {PhoneDigits} = @Phone;", conn);
        cmd.Parameters.Add("@Phone", SqlDbType.NVarChar, 20).Value = phone10;
        await conn.OpenAsync(ct).ConfigureAwait(false);
        await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        var list = new List<Member>();
        while (await reader.ReadAsync(ct).ConfigureAwait(false))
            list.Add(ReadMember(reader));
        return list;
    }

    public async Task<DateTime?> GetLastCheckInAsync(int memberId, CancellationToken ct = default)
    {
        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(
            "SELECT MAX(CheckInTime) FROM dbo.Attendance WHERE MemberID = @MemberID;", conn);
        cmd.Parameters.Add("@MemberID", SqlDbType.Int).Value = memberId;
        await conn.OpenAsync(ct).ConfigureAwait(false);
        var value = await cmd.ExecuteScalarAsync(ct).ConfigureAwait(false);
        return value is DateTime dt ? dt : null;
    }

    public async Task<AttendanceRecord> AddCheckInAsync(int memberId, DateTime checkInTime, string gate, CancellationToken ct = default)
    {
        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand("""
            INSERT INTO dbo.Attendance (MemberID, CheckInTime, TurnstileGate)
            OUTPUT INSERTED.AttendanceID
            VALUES (@MemberID, @CheckInTime, @Gate);

            SELECT FullName FROM dbo.Members WHERE MemberID = @MemberID;
            """, conn);
        cmd.Parameters.Add("@MemberID", SqlDbType.Int).Value = memberId;
        cmd.Parameters.Add("@CheckInTime", SqlDbType.DateTime2).Value = checkInTime;
        cmd.Parameters.Add("@Gate", SqlDbType.NVarChar, Turnstile.CheckInService.MaxGateLength).Value = gate;
        await conn.OpenAsync(ct).ConfigureAwait(false);
        await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        await reader.ReadAsync(ct).ConfigureAwait(false);
        var id = reader.GetInt32(0);
        var name = "";
        if (await reader.NextResultAsync(ct).ConfigureAwait(false) && await reader.ReadAsync(ct).ConfigureAwait(false))
            name = reader.GetString(0);
        return new AttendanceRecord
        {
            AttendanceId = id,
            MemberId = memberId,
            MemberName = name,
            CheckInTime = checkInTime,
            TurnstileGate = gate,
        };
    }

    public async Task<IReadOnlyList<AttendanceRecord>> GetRecentCheckInsAsync(int count, CancellationToken ct = default)
    {
        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand("""
            SELECT TOP (@Count) a.AttendanceID, a.MemberID, m.FullName, a.CheckInTime, a.TurnstileGate
            FROM dbo.Attendance AS a
            INNER JOIN dbo.Members AS m ON m.MemberID = a.MemberID
            ORDER BY a.CheckInTime DESC, a.AttendanceID DESC;
            """, conn);
        cmd.Parameters.Add("@Count", SqlDbType.Int).Value = Math.Clamp(count, 1, 500);
        await conn.OpenAsync(ct).ConfigureAwait(false);
        await using var reader = await cmd.ExecuteReaderAsync(ct).ConfigureAwait(false);
        var list = new List<AttendanceRecord>();
        while (await reader.ReadAsync(ct).ConfigureAwait(false))
        {
            list.Add(new AttendanceRecord
            {
                AttendanceId = reader.GetInt32(0),
                MemberId = reader.GetInt32(1),
                MemberName = reader.GetString(2),
                CheckInTime = reader.GetDateTime(3),
                TurnstileGate = reader.IsDBNull(4) ? "" : reader.GetString(4),
            });
        }
        return list;
    }

    internal static Member ReadMember(SqlDataReader r) => new()
    {
        MemberId = r.GetInt32(0),
        PackageId = r.IsDBNull(1) ? null : r.GetInt32(1),
        FullName = r.GetString(2),
        PhoneNumber = r.IsDBNull(3) ? "" : r.GetString(3),
        StartDate = r.GetDateTime(4),
        EndDate = r.GetDateTime(5),
        IsActive = r.GetBoolean(6),
        PackageName = r.IsDBNull(7) ? null : r.GetString(7),
    };
}
