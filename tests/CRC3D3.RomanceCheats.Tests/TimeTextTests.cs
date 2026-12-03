using AwesomeAssertions;
using CRC3D3.RomanceCheats.Model;
using Xunit;

namespace CRC3D3.RomanceCheats.Tests;

/// <summary>Tests of <see cref="TimeText"/> clock text and clock seconds.</summary>
public class TimeTextTests
{
    private const double Precision = 0.001;

    [Fact]
    public void Format_FullLimit_IsThreeHours() => TimeText.Format(10800).Should().Be("3:00");

    [Fact]
    public void Format_PartMinute_FloorsMinutes() => TimeText.Format(5399).Should().Be("1:29");

    [Fact]
    public void Format_Negative_IsZero() => TimeText.Format(-5).Should().Be("0:00");

    [Fact]
    public void ClockSecondsFor_OneHourLeft_IsTwoHoursAfterStart() => TimeText.ClockSecondsFor(3600, 72000, 10800).Should().BeApproximately(79200, Precision);

    [Fact]
    public void ClockSecondsFor_AboveLimit_ClampsToStart() => TimeText.ClockSecondsFor(20000, 72000, 10800).Should().BeApproximately(72000, Precision);

    [Fact]
    public void ClockSecondsFor_Negative_ClampsToEnd() => TimeText.ClockSecondsFor(-1, 72000, 10800).Should().BeApproximately(82800, Precision);
}
