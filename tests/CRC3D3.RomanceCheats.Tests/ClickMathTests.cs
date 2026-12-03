using AwesomeAssertions;
using CRC3D3.RomanceCheats.Model;
using Xunit;

namespace CRC3D3.RomanceCheats.Tests;

/// <summary>Tests of <see cref="ClickMath"/> click position, value, level progress and shown value rules.</summary>
public class ClickMathTests
{
    [Fact]
    public void Fraction_LeftEdge_IsZero() => ClickMath.Fraction(-50f, -50f, 200f).Should().Be(0f);

    [Fact]
    public void Fraction_Middle_IsHalf() => ClickMath.Fraction(50f, -50f, 200f).Should().Be(0.5f);

    [Fact]
    public void Fraction_OutsideRight_ClampsToOne() => ClickMath.Fraction(400f, -50f, 200f).Should().Be(1f);

    [Fact]
    public void Fraction_OutsideLeft_ClampsToZero() => ClickMath.Fraction(-400f, -50f, 200f).Should().Be(0f);

    [Fact]
    public void Fraction_ZeroWidth_IsZero() => ClickMath.Fraction(10f, 0f, 0f).Should().Be(0f);

    [Fact]
    public void ValueAt_UnderMinimum_GivesMinimum() => ClickMath.ValueAt(0.1f, 60f, 300f).Should().Be(60f);

    [Fact]
    public void ValueAt_HalfOfStamina_IsHalfMax() => ClickMath.ValueAt(0.5f, 0f, 1000f).Should().Be(500f);

    [Fact]
    public void ValueAt_Full_IsMax() => ClickMath.ValueAt(1f, 0f, 300f).Should().Be(300f);

    [Fact]
    public void ProgressExp_Half_IsMidLevel() => ClickMath.ProgressExp(0.5f, 100f, 200).Should().Be(200f);

    [Fact]
    public void ProgressExp_RightEdge_StaysInLevel() => ClickMath.ProgressExp(1f, 100f, 200).Should().Be(299f);

    [Fact]
    public void ProgressExp_LeftEdge_IsLevelStart() => ClickMath.ProgressExp(0f, 100f, 200).Should().Be(100f);

    [Fact]
    public void LevelStartExp_PartLevel_IsTotalMinusShown() => ClickMath.LevelStartExp(342.6f, 42).Should().Be(300f);

    [Fact]
    public void ShownChanged_SameWholeNumber_IsFalse() => ClickMath.ShownChanged(57.2f, 57.9f).Should().BeFalse();

    [Fact]
    public void ShownChanged_NextWholeNumber_IsTrue() => ClickMath.ShownChanged(57.9f, 58.0f).Should().BeTrue();
}
