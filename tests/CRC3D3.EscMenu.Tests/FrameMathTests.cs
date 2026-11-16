using AwesomeAssertions;
using CRC3D3.EscMenu.Layout;
using Xunit;

namespace CRC3D3.EscMenu.Tests;

/// <summary>Tests of <see cref="FrameMath"/> with Esc menu prefab values (cell 38, bottom cap at -321).</summary>
public class FrameMathTests
{
    /// <summary>Two added rows put bottom cap where two cloned rows put it in game.</summary>
    [Fact]
    public void BottomY_TwoRows() => FrameMath.BottomY(-321f, 38f, 2).Should().Be(-397f);

    [Fact]
    public void BottomY_NoRows_Unchanged() => FrameMath.BottomY(-321f, 38f, 0).Should().Be(-321f);

    [Fact]
    public void FitRows_Floors() => FrameMath.FitRows(1000f, 38f).Should().Be(26);

    [Fact]
    public void FitRows_NoSpace_Zero() => FrameMath.FitRows(-5f, 38f).Should().Be(0);
}
