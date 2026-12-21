namespace FitTrack.Core.Common;

/// <summary>Current local time. Tests pass a clock they can move by hand.</summary>
public interface IClock
{
    DateTime Now { get; }
}

public sealed class SystemClock : IClock
{
    public static readonly SystemClock Instance = new();

    public DateTime Now => DateTime.Now;
}
