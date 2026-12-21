namespace FitTrack.Core.Models;

/// <summary>
/// A row of dbo.Members (plus the package name joined from dbo.Packages).
/// Only the fields the turnstile and AI modules need are mapped here.
/// </summary>
public sealed class Member
{
    public int MemberId { get; init; }
    public int? PackageId { get; init; }
    public string FullName { get; init; } = "";
    public string PhoneNumber { get; init; } = "";
    public DateTime StartDate { get; init; }
    public DateTime EndDate { get; init; }
    public bool IsActive { get; init; }
    public string? PackageName { get; init; }
}
