using System.Collections;
using System.Globalization;
using System.Web.Script.Serialization;

namespace FitTrack.Core.Ai;

/// <summary>
/// Small JSON helpers on top of JavaScriptSerializer, which ships with .NET
/// Framework (System.Web.Extensions), so FitTrack.Core needs no NuGet package.
/// Parsed JSON is plain objects: IDictionary&lt;string, object&gt; for objects,
/// IList for arrays, string, bool, int/long/decimal for numbers, null.
/// The As* methods throw <see cref="FormatException"/> when a value has the wrong JSON type.
/// </summary>
internal static class Json
{
    // A new serializer per call: JavaScriptSerializer is not documented as thread-safe.
    private static JavaScriptSerializer Create() => new() { MaxJsonLength = int.MaxValue, RecursionLimit = 64 };

    public static string Serialize(object? value) => Create().Serialize(value);

    /// <exception cref="FormatException">The text is not valid JSON.</exception>
    public static object? Parse(string text)
    {
        try
        {
            return Create().DeserializeObject(text);
        }
        catch (ArgumentException ex)
        {
            throw new FormatException("The text is not valid JSON.", ex);
        }
        catch (InvalidOperationException ex)
        {
            throw new FormatException("The text is not valid JSON.", ex);
        }
    }

    /// <summary>Property of a JSON object (exact name first, then ignoring case), or null.</summary>
    public static object? Get(object? obj, string name)
    {
        if (obj is not IDictionary<string, object?> d)
            return null;
        if (d.TryGetValue(name, out var value))
            return value;
        foreach (var pair in d)
        {
            if (string.Equals(pair.Key, name, StringComparison.OrdinalIgnoreCase))
                return pair.Value;
        }
        return null;
    }

    public static bool IsObject(object? value) => value is IDictionary<string, object?>;

    /// <returns>The array, or null if the value is missing or not an array.</returns>
    public static IList? AsArray(object? value) => value as IList;

    public static string? AsString(object? value) => value switch
    {
        null => null,
        string s => s,
        _ => throw new FormatException("Expected a JSON string."),
    };

    public static bool? AsBool(object? value) => value switch
    {
        null => null,
        bool b => b,
        _ => throw new FormatException("Expected true or false."),
    };

    /// <summary>A whole number; a numeric string such as "3" is accepted too.</summary>
    public static int? AsInt(object? value)
    {
        switch (value)
        {
            case null:
                return null;
            case int i:
                return i;
            case long l:
                return l > int.MaxValue ? int.MaxValue : l < int.MinValue ? int.MinValue : (int)l;
            case decimal m when m == decimal.Truncate(m) && m >= int.MinValue && m <= int.MaxValue:
                return (int)m;
            case string s when int.TryParse(s.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed):
                return parsed;
            default:
                throw new FormatException("Expected a whole number.");
        }
    }
}
