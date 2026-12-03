using AwesomeAssertions;
using CRC3D3.CheatWindow.Model;
using Xunit;

namespace CRC3D3.CheatWindow.Tests;

/// <summary>Tests of <see cref="LevelWrite"/> total EXP math.</summary>
public class LevelWriteTests
{
    [Fact]
    public void TotalXP_InLevel_AddsLevelStart() => LevelWrite.TotalXP(300, 200, false, 42).Should().Be(342);

    [Fact]
    public void TotalXP_AtNextLevel_ClampsBelowNext() => LevelWrite.TotalXP(300, 200, false, 500).Should().Be(499);

    [Fact]
    public void TotalXP_Negative_ClampsToLevelStart() => LevelWrite.TotalXP(300, 200, false, -3).Should().Be(300);

    [Fact]
    public void TotalXP_MaxLevel_KeepsLevelStart() => LevelWrite.TotalXP(900, 0, true, 42).Should().Be(900);

    [Fact]
    public void ExpToKeep_SameLevel_KeepsExp() => LevelWrite.ExpToKeep(3, 3, 57).Should().Be(57);

    [Fact]
    public void ExpToKeep_OtherLevel_StartsAtZero() => LevelWrite.ExpToKeep(3, 4, 57).Should().Be(0);
}
