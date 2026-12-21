namespace FitTrack.Core.Models;

/// <summary>A row of dbo.Attendance joined with the member's name.</summary>
public sealed class AttendanceRecord
{
    public int AttendanceId { get; init; }
    public int MemberId { get; init; }
    public string MemberName { get; init; } = "";
    public DateTime CheckInTime { get; init; }
    public string TurnstileGate { get; init; } = "";
}
