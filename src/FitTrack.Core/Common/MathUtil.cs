namespace FitTrack.Core.Common;

/// <summary>Math.Clamp does not exist in .NET Framework 4.8.</summary>
public static class MathUtil
{
    public static int Clamp(int value, int min, int max) => value < min ? min : value > max ? max : value;
}
