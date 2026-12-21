namespace FitTrack.Core.Turnstile;

public enum CheckInInputKind
{
    MemberId,
    Phone,
}

/// <summary>Validated turnstile input: either a member ID or a normalized phone number.</summary>
public readonly record struct CheckInInput(CheckInInputKind Kind, int MemberId, string Phone10);

/// <summary>
/// Strict validation of what is typed (or scanned) at the turnstile.
/// <list type="bullet">
/// <item>1–9 digits, no leading zero → Member ID.</item>
/// <item>Turkish mobile number in any of these forms → phone:
/// <c>5XXXXXXXXX</c>, <c>05XXXXXXXXX</c>, <c>905XXXXXXXXX</c>, <c>+905XXXXXXXXX</c>.
/// Spaces, '-', '(' and ')' are allowed as separators.</item>
/// <item>Anything else is rejected with a message for the screen.</item>
/// </list>
/// </summary>
public static class CheckInInputParser
{
    public const int MaxRawLength = 20;
    private const int MaxMemberIdDigits = 9;

    public static bool TryParse(string? raw, out CheckInInput input, out string error)
    {
        input = default;
        error = "";

        var text = raw?.Trim() ?? "";
        if (text.Length == 0)
        {
            error = "Enter a member ID or phone number.";
            return false;
        }
        if (text.Length > MaxRawLength)
        {
            error = "Input is too long.";
            return false;
        }

        var hasPlus = text[0] == '+';
        var digits = new System.Text.StringBuilder(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (c >= '0' && c <= '9')
                digits.Append(c);
            else if (c is ' ' or '-' or '(' or ')')
                continue;
            else if (c == '+' && i == 0)
                continue;
            else
            {
                error = "Only digits are allowed.";
                return false;
            }
        }

        var d = digits.ToString();
        if (d.Length == 0)
        {
            error = "Only digits are allowed.";
            return false;
        }

        // A '+' or a separator only makes sense in a phone number.
        var looksLikePhone = hasPlus || d.Length > MaxMemberIdDigits || d[0] == '0';
        if (!looksLikePhone)
        {
            if (text.Any(c => c is ' ' or '-' or '(' or ')'))
            {
                error = "Member ID must contain digits only.";
                return false;
            }
            var id = int.Parse(d, System.Globalization.CultureInfo.InvariantCulture);
            if (id <= 0)
            {
                error = "Member ID must be greater than zero.";
                return false;
            }
            input = new CheckInInput(CheckInInputKind.MemberId, id, "");
            return true;
        }

        string? phone10 = null;
        if (hasPlus)
        {
            if (d.Length == 12 && d.StartsWith("90", StringComparison.Ordinal))
                phone10 = d.Substring(2);
        }
        else if (d.Length == 10)
            phone10 = d;
        else if (d.Length == 11 && d[0] == '0')
            phone10 = d.Substring(1);
        else if (d.Length == 12 && d.StartsWith("90", StringComparison.Ordinal))
            phone10 = d.Substring(2);

        if (phone10 is null || phone10[0] != '5')
        {
            error = "Not a valid member ID or mobile number (05XX XXX XX XX).";
            return false;
        }

        input = new CheckInInput(CheckInInputKind.Phone, 0, phone10);
        return true;
    }

    /// <summary>
    /// Normalizes a stored phone number to the 10-digit national form, or null
    /// if it is not a Turkish mobile number. Used by the in-memory store; the
    /// SQL repository does the same comparison in T-SQL.
    /// </summary>
    public static string? NormalizePhone(string? stored)
    {
        if (string.IsNullOrWhiteSpace(stored))
            return null;
        var d = new string(stored!.Where(c => c >= '0' && c <= '9').ToArray());
        return d.Length >= 10 ? d.Substring(d.Length - 10) : null;
    }
}
