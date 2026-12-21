// Lets records and init-only properties (C# 9+) compile for .NET Framework 4.8.
// The compiler only checks that this type exists; nothing uses it at run time.
// Kept internal; FitTrack.App links the same file.
namespace System.Runtime.CompilerServices
{
    internal static class IsExternalInit
    {
    }
}
