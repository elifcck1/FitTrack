using FitTrack.Core.Data;
using FitTrack.Core.Turnstile;

namespace FitTrack.Core.Tests;

public class CheckInServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 21, 18, 30, 0);
    private const string Gate = "Gate A";

    private static (CheckInService Service, InMemoryFitTrackStore Store, ManualClock Clock) Create()
    {
        var clock = new ManualClock(Now);
        var store = InMemoryFitTrackStore.WithSampleData(Now);
        return (new CheckInService(store, clock), store, clock);
    }

    [Fact]
    public async Task Active_member_is_admitted_and_logged()
    {
        var (service, store, _) = Create();

        var result = await service.CheckInAsync("1", Gate);

        Assert.Equal(CheckInStatus.Granted, result.Status);
        Assert.True(result.GateOpens);
        Assert.Equal("Ahmet Yılmaz", result.Member!.FullName);
        var row = Assert.Single(store.Attendance);
        Assert.Equal(1, row.MemberId);
        Assert.Equal(Now, row.CheckInTime);
        Assert.Equal(Gate, row.TurnstileGate);
    }

    [Theory]
    [InlineData("0532 111 22 33")]
    [InlineData("+905321112233")]
    public async Task Member_can_check_in_with_phone_number(string phone)
    {
        var (service, _, _) = Create();
        var result = await service.CheckInAsync(phone, Gate);
        Assert.Equal(CheckInStatus.Granted, result.Status);
        Assert.Equal(1, result.Member!.MemberId);
    }

    [Theory]
    [InlineData("3", DenyReason.Expired)]
    [InlineData("4", DenyReason.Inactive)]
    [InlineData("5", DenyReason.NotStarted)]
    [InlineData("999", DenyReason.NotFound)]
    [InlineData("0599 999 99 99", DenyReason.NotFound)]
    [InlineData("0530 999 00 11", DenyReason.AmbiguousPhone)]
    [InlineData("hello", DenyReason.InvalidInput)]
    public async Task Denied_cases_do_not_write_attendance(string input, DenyReason reason)
    {
        var (service, store, _) = Create();

        var result = await service.CheckInAsync(input, Gate);

        Assert.Equal(CheckInStatus.Denied, result.Status);
        Assert.Equal(reason, result.Reason);
        Assert.False(result.GateOpens);
        Assert.Empty(store.Attendance);
    }

    [Fact]
    public async Task Expiring_membership_is_admitted_with_a_warning()
    {
        var (service, _, _) = Create();
        var result = await service.CheckInAsync("2", Gate);
        Assert.Equal(CheckInStatus.Granted, result.Status);
        Assert.Equal(3, result.DaysRemaining);
        Assert.Contains("3 day", result.Message);
    }

    [Fact]
    public async Task Membership_ending_today_is_still_valid_today()
    {
        var clock = new ManualClock(Now);
        var store = new InMemoryFitTrackStore(new[]
        {
            new Models.Member { MemberId = 10, FullName = "Test Üye", StartDate = Now.Date.AddDays(-30), EndDate = Now.Date, IsActive = true },
        });
        var service = new CheckInService(store, clock);

        var today = await service.CheckInAsync("10", Gate);
        clock.Advance(TimeSpan.FromDays(1));
        var tomorrow = await service.CheckInAsync("10", Gate);

        Assert.Equal(CheckInStatus.Granted, today.Status);
        Assert.Contains("ends today", today.Message);
        Assert.Equal(DenyReason.Expired, tomorrow.Reason);
    }

    [Fact]
    public async Task Second_scan_within_window_opens_gate_without_duplicate_row()
    {
        var (service, store, clock) = Create();

        await service.CheckInAsync("1", Gate);
        clock.Advance(TimeSpan.FromMinutes(2));
        var again = await service.CheckInAsync("1", Gate);

        Assert.Equal(CheckInStatus.AlreadyCheckedIn, again.Status);
        Assert.True(again.GateOpens);
        Assert.Single(store.Attendance);
    }

    [Fact]
    public async Task Stored_time_is_whole_seconds_and_a_slightly_later_stored_time_is_still_a_duplicate()
    {
        var clock = new ManualClock(Now.AddMilliseconds(700));
        var store = InMemoryFitTrackStore.WithSampleData(Now);
        var service = new CheckInService(store, clock);

        await service.CheckInAsync("1", Gate);
        Assert.Equal(Now, store.Attendance[0].CheckInTime);

        // Simulate SQL rounding the stored value up by a second.
        await store.AddCheckInAsync(6, Now.AddSeconds(1), Gate);
        var again = await service.CheckInAsync("6", Gate);
        Assert.Equal(CheckInStatus.AlreadyCheckedIn, again.Status);
    }

    [Fact]
    public async Task Scan_after_window_is_a_new_visit()
    {
        var (service, store, clock) = Create();

        await service.CheckInAsync("1", Gate);
        clock.Advance(CheckInService.DefaultDuplicateWindow + TimeSpan.FromSeconds(1));
        var later = await service.CheckInAsync("1", Gate);

        Assert.Equal(CheckInStatus.Granted, later.Status);
        Assert.Equal(2, store.Attendance.Count);
    }

    [Fact]
    public async Task Gate_name_longer_than_the_column_is_rejected()
    {
        var (service, _, _) = Create();
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.CheckInAsync("1", new string('G', CheckInService.MaxGateLength + 1)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Gate_name_is_required(string gate)
    {
        var (service, _, _) = Create();
        await Assert.ThrowsAsync<ArgumentException>(() => service.CheckInAsync("1", gate));
    }

    [Fact]
    public async Task Recent_check_ins_are_newest_first()
    {
        var (service, store, clock) = Create();
        await service.CheckInAsync("1", Gate);
        clock.Advance(TimeSpan.FromMinutes(1));
        await service.CheckInAsync("2", "Gate B");

        var recent = await store.GetRecentCheckInsAsync(10);

        Assert.Equal(new[] { 2, 1 }, recent.Select(r => r.MemberId));
        Assert.Equal("Ayşe Demir", recent[0].MemberName);
    }
}
