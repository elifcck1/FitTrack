using FitTrack.Core.Turnstile;

namespace FitTrack.Core.Tests;

public class CheckInInputParserTests
{
    [Theory]
    [InlineData("1", 1)]
    [InlineData("42", 42)]
    [InlineData("  1234  ", 1234)]
    [InlineData("999999999", 999999999)]
    public void Short_digit_strings_are_member_ids(string raw, int expected)
    {
        Assert.True(CheckInInputParser.TryParse(raw, out var input, out _));
        Assert.Equal(CheckInInputKind.MemberId, input.Kind);
        Assert.Equal(expected, input.MemberId);
    }

    [Theory]
    [InlineData("5321234567")]
    [InlineData("05321234567")]
    [InlineData("0532 123 45 67")]
    [InlineData("0(532) 123-45-67")]
    [InlineData("905321234567")]
    [InlineData("+90 532 123 45 67")]
    public void Turkish_mobile_numbers_are_normalized(string raw)
    {
        Assert.True(CheckInInputParser.TryParse(raw, out var input, out var error), error);
        Assert.Equal(CheckInInputKind.Phone, input.Kind);
        Assert.Equal("5321234567", input.Phone10);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("12a")]
    [InlineData("1; DROP TABLE Members")]
    [InlineData("0")]
    [InlineData("007")]
    [InlineData("12 34")]
    [InlineData("+1 555 123 4567")]
    [InlineData("02121234567")]
    [InlineData("4321234567")]
    [InlineData("053212345678")]
    [InlineData("1234567890123456789012")]
    [InlineData("+")]
    [InlineData("5+321234567")]
    public void Invalid_input_is_rejected_with_a_message(string? raw)
    {
        Assert.False(CheckInInputParser.TryParse(raw, out _, out var error));
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [Theory]
    [InlineData("0532 111 22 33", "5321112233")]
    [InlineData("+90 (532) 111-22-33", "5321112233")]
    [InlineData("5321112233", "5321112233")]
    [InlineData("12345", null)]
    [InlineData("", null)]
    public void Stored_phone_numbers_are_normalized(string stored, string? expected) =>
        Assert.Equal(expected, CheckInInputParser.NormalizePhone(stored));
}
