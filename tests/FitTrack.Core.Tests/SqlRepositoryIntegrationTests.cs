using System.Text.RegularExpressions;
using FitTrack.Core.Ai;
using FitTrack.Core.Data;
using FitTrack.Core.Turnstile;
using Microsoft.Data.SqlClient;

namespace FitTrack.Core.Tests;

/// <summary>Runs only when (localdb)\MSSQLLocalDB is reachable; otherwise the test is skipped.</summary>
public sealed class LocalDbFactAttribute : FactAttribute
{
    public LocalDbFactAttribute()
    {
        if (!LocalDbDatabase.IsAvailable)
            Skip = "LocalDB (MSSQLLocalDB) is not available on this machine.";
    }
}

/// <summary>
/// Creates a throw-away database from database/FitTrackDB_dev_schema.sql and
/// drops it afterwards, so the real FitTrackDB is never touched.
/// </summary>
public sealed class LocalDbDatabase : IDisposable
{
    private const string Server = @"Data Source=(localdb)\MSSQLLocalDB;Integrated Security=True;Encrypt=False;Connect Timeout=10";

    private static readonly Lazy<bool> Available = new(() =>
    {
        try
        {
            using var c = new SqlConnection(Server + ";Initial Catalog=master");
            c.Open();
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    });

    public static bool IsAvailable => Available.Value;

    public string Name { get; } = "FitTrackDB_Test_" + Guid.NewGuid().ToString("N")[..12];
    public string ConnectionString => $"{Server};Initial Catalog={Name}";

    public LocalDbDatabase()
    {
        if (!IsAvailable)
            return;
        var script = File.ReadAllText(FindSchemaScript()).Replace("FitTrackDB", Name, StringComparison.Ordinal);
        using var conn = new SqlConnection(Server + ";Initial Catalog=master");
        conn.Open();
        foreach (var batch in Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(batch))
                continue;
            using var cmd = new SqlCommand(batch, conn) { CommandTimeout = 120 };
            cmd.ExecuteNonQuery();
        }
    }

    public int Scalar(string sql)
    {
        using var conn = new SqlConnection(ConnectionString);
        conn.Open();
        using var cmd = new SqlCommand(sql, conn);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    public void Dispose()
    {
        if (!IsAvailable)
            return;
        SqlConnection.ClearAllPools();
        using var conn = new SqlConnection(Server + ";Initial Catalog=master");
        conn.Open();
        using var cmd = new SqlCommand(
            $"IF DB_ID(N'{Name}') IS NOT NULL BEGIN ALTER DATABASE [{Name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{Name}]; END", conn);
        cmd.ExecuteNonQuery();
    }

    private static string FindSchemaScript()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var candidate = Path.Combine(dir.FullName, "database", "FitTrackDB_dev_schema.sql");
            if (File.Exists(candidate))
                return candidate;
        }
        throw new FileNotFoundException("database/FitTrackDB_dev_schema.sql not found above the test output folder.");
    }
}

/// <summary>
/// Exercises the real ADO.NET repositories against LocalDB with the sample
/// data from the dev schema (member IDs 1–6; same shape as the team's FitTrackDB.mdf).
/// </summary>
public sealed class SqlRepositoryIntegrationTests : IDisposable
{
    private const string Gate = "Gate A - Main entrance";
    private readonly LocalDbDatabase _db = new();

    public void Dispose() => _db.Dispose();

    private SqlTurnstileRepository Turnstile => new(_db.ConnectionString);
    private SqlPlanRepository Plans => new(_db.ConnectionString);

    [LocalDbFact]
    public async Task Finds_member_by_id_with_package()
    {
        var m = await Turnstile.FindMemberByIdAsync(1);
        Assert.NotNull(m);
        Assert.Equal("Ahmet Yılmaz", m!.FullName);
        Assert.Equal("3 Aylık Avantaj", m.PackageName);
        Assert.True(m.IsActive);
        Assert.Equal(DateTime.Today.AddDays(70), m.EndDate);
        Assert.Null(await Turnstile.FindMemberByIdAsync(999));
    }

    [LocalDbFact]
    public async Task Finds_members_by_phone_whatever_the_stored_format()
    {
        Assert.Equal(1, Assert.Single(await Turnstile.FindMembersByPhoneAsync("5321112233")).MemberId); // "0532 111 22 33"
        Assert.Equal(2, Assert.Single(await Turnstile.FindMembersByPhoneAsync("5421112233")).MemberId); // "05421112233"
        Assert.Equal(3, Assert.Single(await Turnstile.FindMembersByPhoneAsync("5550001122")).MemberId); // "+90 555 000 11 22"
        Assert.Empty(await Turnstile.FindMembersByPhoneAsync("' OR 1=1 --"));                         // parameterized
    }

    [LocalDbFact]
    public async Task Check_in_flow_writes_exactly_one_row_per_visit()
    {
        var service = new CheckInService(Turnstile);

        var first = await service.CheckInAsync("0532 111 22 33", Gate);
        var second = await service.CheckInAsync("1", Gate);
        var expired = await service.CheckInAsync("3", Gate);
        var inactive = await service.CheckInAsync("4", Gate);

        Assert.Equal(CheckInStatus.Granted, first.Status);
        Assert.True(first.Record!.AttendanceId > 0);
        Assert.Equal("Ahmet Yılmaz", first.Record.MemberName);
        Assert.Equal(CheckInStatus.AlreadyCheckedIn, second.Status);
        Assert.Equal(DenyReason.Expired, expired.Reason);
        Assert.Equal(DenyReason.Inactive, inactive.Reason);
        Assert.Equal(1, _db.Scalar("SELECT COUNT(*) FROM dbo.Attendance"));
        Assert.Equal(first.Timestamp, await Turnstile.GetLastCheckInAsync(1));
    }

    [LocalDbFact]
    public async Task Recent_check_ins_are_newest_first_with_names()
    {
        var t0 = DateTime.Today.AddHours(9);
        await Turnstile.AddCheckInAsync(1, t0, Gate);
        await Turnstile.AddCheckInAsync(2, t0.AddMinutes(1), "Gate B - Side entrance");
        await Turnstile.AddCheckInAsync(6, t0.AddMinutes(2), Gate);

        var recent = await Turnstile.GetRecentCheckInsAsync(2);

        Assert.Equal(new[] { 6, 2 }, recent.Select(r => r.MemberId));
        Assert.Equal("Elif Şahin", recent[0].MemberName);
        Assert.Equal("Gate B - Side entrance", recent[1].TurnstileGate);
    }

    [LocalDbFact]
    public async Task Attendance_for_unknown_member_violates_foreign_key()
    {
        await Assert.ThrowsAsync<SqlException>(() => Turnstile.AddCheckInAsync(999, DateTime.Now, Gate));
    }

    [LocalDbFact]
    public async Task Plans_can_be_saved_listed_and_deleted()
    {
        var plan = new OfflineTemplateLibrary().Build(Samples.Request());
        var json = PlanJson.Serialize(plan);

        var older = await Plans.SavePlanAsync(1, "Muscle gain", json, DateTime.Now.AddDays(-1));
        var newer = await Plans.SavePlanAsync(1, "Strength", json, DateTime.Now);
        var list = await Plans.GetPlansForMemberAsync(1);

        Assert.Equal(new[] { newer, older }, list.Select(p => p.PlanId));
        Assert.Equal(plan.WeeklySchedule.Count, PlanJson.Parse(list[0].PlanDetails).WeeklySchedule.Count);
        Assert.Empty(await Plans.GetPlansForMemberAsync(2));

        Assert.True(await Plans.DeletePlanAsync(older));
        Assert.False(await Plans.DeletePlanAsync(older));
        Assert.Single(await Plans.GetPlansForMemberAsync(1));
    }

    [LocalDbFact]
    public async Task Plain_text_plans_from_other_modules_are_stored_and_listed()
    {
        // The team's sample data stores some plans as plain text, not plan JSON.
        const string text = "Pazartesi: Göğüs & Triceps | Çarşamba: Sırt & Biceps | Cuma: Bacak & Omuz (4x10 tekrar)";
        var id = await Plans.SavePlanAsync(2, "Kas Kütlesi Artırma", text, DateTime.Now);

        var saved = Assert.Single(await Plans.GetPlansForMemberAsync(2));
        Assert.Equal(id, saved.PlanId);
        Assert.Equal(text, saved.PlanDetails);
        Assert.Throws<PlanFormatException>(() => PlanJson.Parse(saved.PlanDetails));
    }

    [LocalDbFact]
    public async Task Gate_names_up_to_the_column_length_are_stored()
    {
        var gate = new string('G', CheckInService.MaxGateLength);
        var record = await Turnstile.AddCheckInAsync(1, DateTime.Now, gate);
        Assert.Equal(gate, (await Turnstile.GetRecentCheckInsAsync(1))[0].TurnstileGate);
        Assert.True(record.AttendanceId > 0);
    }

    [LocalDbFact]
    public async Task Duplicate_phone_numbers_are_rejected_by_the_schema()
    {
        await Assert.ThrowsAsync<SqlException>(() => Task.Run(() => _db.Scalar(
            "INSERT INTO dbo.Members (PackageID, FullName, PhoneNumber, StartDate, EndDate) " +
            "SELECT TOP 1 PackageID, N'Kopya Üye', N'0532 111 22 33', '2026-01-01', '2026-12-31' FROM dbo.Packages; SELECT 1")));
    }

    [LocalDbFact]
    public async Task Connectivity_check_sees_the_tables()
    {
        Assert.True(await SqlPlanRepository.CanConnectAsync(_db.ConnectionString));
        Assert.False(await SqlPlanRepository.CanConnectAsync(
            @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=master;Integrated Security=True;Encrypt=False;Connect Timeout=5"));
    }
}
