using AwesomeAssertions;
using CRC3D3.CheatWindow.Model;
using Xunit;

namespace CRC3D3.CheatWindow.Tests;

/// <summary>Tests of <see cref="NumberText"/> parse and format.</summary>
public class NumberTextTests
{
    private const long Max = 99_999_999_999;

    [Theory]
    [InlineData("1250000", 1250000)]
    [InlineData("1,250,000", 1250000)]
    [InlineData(" 42 ", 42)]
    public void TryParse_Valid_ReturnsValue(string text, long expected)
    {
        NumberText.TryParse(text, 0, Max, out long value, out _).Should().BeTrue();
        value.Should().Be(expected);
    }

    [Theory]
    [InlineData("abc", "not a whole number")]
    [InlineData("1e9", "not a whole number")]
    [InlineData("", "not a whole number")]
    [InlineData(null, "not a whole number")]
    [InlineData("-5", "below 0")]
    [InlineData("100000000000", "above 99,999,999,999")]
    [InlineData("999999999999999999999999999999", "above 99,999,999,999")]
    public void TryParse_Invalid_ReturnsReason(string text, string reason)
    {
        NumberText.TryParse(text, 0, Max, out _, out string why).Should().BeFalse();
        why.Should().Be(reason);
    }

    [Fact]
    public void Format_Large_GroupsThousands() => NumberText.Format(1250000).Should().Be("1,250,000");
}
