using AwesomeAssertions;
using CRC3D3.CheatWindow.Model;
using Xunit;

namespace CRC3D3.CheatWindow.Tests;

/// <summary>Tests of <see cref="EmotionDelta"/> add amount.</summary>
public class EmotionDeltaTests
{
    [Fact]
    public void ForAdd_TargetAbove_IsPositive() => EmotionDelta.ForAdd(12, 30).Should().Be(18);

    [Fact]
    public void ForAdd_TargetBelow_IsNegative() => EmotionDelta.ForAdd(30, 12).Should().Be(-18);
}
