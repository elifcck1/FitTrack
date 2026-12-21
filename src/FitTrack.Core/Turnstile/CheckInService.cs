using FitTrack.Core.Data;
using FitTrack.Core.Models;

namespace FitTrack.Core.Turnstile;

public enum CheckInStatus
{
    /// <summary>Gate opens, a new Attendance row was written.</summary>
    Granted,
    /// <summary>Gate opens, but the member was already logged a moment ago (double scan); nothing is written.</summary>
    AlreadyCheckedIn,
    /// <summary>Gate stays closed.</summary>
    Denied,
}

public enum DenyReason
{
    None,
    InvalidInput,
    NotFound,
    AmbiguousPhone,
    Inactive,
    NotStarted,
    Expired,
}

public sealed record CheckInResult(
    CheckInStatus Status,
    DenyReason Reason,
    string Message,
    DateTime Timestamp,
    Member? Member = null,
    int? DaysRemaining = null,
    AttendanceRecord? Record = null)
{
    public bool GateOpens => Status != CheckInStatus.Denied;
}

/// <summary>
/// Turnstile rules. A member gets in only if:
/// the input is valid, exactly one member matches, the member is active,
/// today is between StartDate and EndDate (both inclusive).
/// A second scan within <see cref="DuplicateWindow"/> opens the gate without
/// writing a duplicate Attendance row.
/// </summary>
public sealed class CheckInService
{
    public static readonly TimeSpan DefaultDuplicateWindow = TimeSpan.FromMinutes(5);
    public const int ExpiryWarningDays = 7;
    /// <summary>Attendance.TurnstileGate is NVARCHAR(30) in the team schema.</summary>
    public const int MaxGateLength = 30;

    private readonly ITurnstileRepository _repo;
    private readonly TimeProvider _clock;

    public CheckInService(ITurnstileRepository repo, TimeProvider? clock = null, TimeSpan? duplicateWindow = null)
    {
        _repo = repo ?? throw new ArgumentNullException(nameof(repo));
        _clock = clock ?? TimeProvider.System;
        DuplicateWindow = duplicateWindow ?? DefaultDuplicateWindow;
    }

    public TimeSpan DuplicateWindow { get; }

    public async Task<CheckInResult> CheckInAsync(string? rawInput, string gate, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(gate) || gate.Trim().Length > MaxGateLength)
            throw new ArgumentException($"Gate name must be 1-{MaxGateLength} characters.", nameof(gate));
        gate = gate.Trim();

        // Whole seconds: Attendance.CheckInTime is DATETIME2(0), so what we compare is what we store.
        var local = _clock.GetLocalNow().DateTime;
        var now = new DateTime(local.Ticks - local.Ticks % TimeSpan.TicksPerSecond, local.Kind);

        if (!CheckInInputParser.TryParse(rawInput, out var input, out var error))
            return Deny(DenyReason.InvalidInput, error, now);

        Member? member;
        if (input.Kind == CheckInInputKind.MemberId)
        {
            member = await _repo.FindMemberByIdAsync(input.MemberId, ct).ConfigureAwait(false);
        }
        else
        {
            var matches = await _repo.FindMembersByPhoneAsync(input.Phone10, ct).ConfigureAwait(false);
            if (matches.Count > 1)
                return Deny(DenyReason.AmbiguousPhone, "Several members share this phone number. Please use your Member ID.", now);
            member = matches.Count == 1 ? matches[0] : null;
        }

        if (member is null)
            return Deny(DenyReason.NotFound, "No member found. Please see the reception desk.", now);

        var today = now.Date;
        if (!member.IsActive)
            return Deny(DenyReason.Inactive, "Membership is not active. Please see the reception desk.", now, member);
        if (member.StartDate.Date > today)
            return Deny(DenyReason.NotStarted, $"Membership starts on {member.StartDate:dd.MM.yyyy}.", now, member);
        if (member.EndDate.Date < today)
            return Deny(DenyReason.Expired, $"Membership expired on {member.EndDate:dd.MM.yyyy}. Please renew at the reception desk.", now, member);

        var daysRemaining = (member.EndDate.Date - today).Days;
        var expiryNote = daysRemaining <= ExpiryWarningDays
            ? daysRemaining == 0 ? " Membership ends today." : $" Membership ends in {daysRemaining} day(s)."
            : "";

        var last = await _repo.GetLastCheckInAsync(member.MemberId, ct).ConfigureAwait(false);
        // Duration(): a stored time a moment "ahead" (rounding, two PCs with slightly different clocks) still counts.
        if (last is { } lastTime && (now - lastTime).Duration() < DuplicateWindow)
        {
            return new CheckInResult(CheckInStatus.AlreadyCheckedIn, DenyReason.None,
                $"Already checked in at {lastTime:HH:mm}.{expiryNote}", now, member, daysRemaining);
        }

        var record = await _repo.AddCheckInAsync(member.MemberId, now, gate, ct).ConfigureAwait(false);
        return new CheckInResult(CheckInStatus.Granted, DenyReason.None,
            $"Welcome, {member.FullName}!{expiryNote}", now, member, daysRemaining, record);
    }

    private static CheckInResult Deny(DenyReason reason, string message, DateTime now, Member? member = null) =>
        new(CheckInStatus.Denied, reason, message, now, member);
}
