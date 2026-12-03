using AwesomeAssertions;
using CRC3D3.CheatWindow.Model;
using Xunit;

namespace CRC3D3.CheatWindow.Tests;

/// <summary>Tests of <see cref="SlotJump"/> slot list and jump rule.</summary>
public class SlotJumpTests
{
    [Theory]
    [InlineData(15, 13.5, 30.0, true)]
    [InlineData(11, 13.5, 30.0, false)]
    [InlineData(8, 13.5, 30.0, false)]
    [InlineData(22, 13.5, 22.0, false)]
    [InlineData(22, 13.5, 24.0, true)]
    public void IsAllowed_SlotAndDayEnd_MatchesRule(int start, double now, double dayEnd, bool expected) =>
        SlotJump.IsAllowed(start, now, dayEnd).Should().Be(expected);

    [Fact]
    public void Slots_Hours_MatchCrc3d3Slots() => SlotJump.Slots.Select(s => s.StartHour).Should().Equal(6, 8, 11, 15, 18, 22);

    [Fact]
    public void Slots_Names_MatchCrc3d3Slots() =>
        SlotJump.Slots.Select(s => s.Name).Should().Equal("Early Morning", "Morning", "Noon", "Evening", "Night", "Late Night");
}
