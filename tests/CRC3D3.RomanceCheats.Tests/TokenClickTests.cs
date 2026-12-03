using AwesomeAssertions;
using CRC3D3.RomanceCheats.Model;
using Xunit;

namespace CRC3D3.RomanceCheats.Tests;

/// <summary>Tests of <see cref="TokenClick"/> half heart count rule.</summary>
public class TokenClickTests
{
    [Fact]
    public void Count_RightHalfOfThirdHeart_IsSix() => TokenClick.Count(2, true, 2, 6).Should().Be(6);

    [Fact]
    public void Count_LeftHalfOfSecondHeart_IsThree() => TokenClick.Count(1, false, 6, 6).Should().Be(3);

    [Fact]
    public void Count_SameAsCurrent_LowersByOne() => TokenClick.Count(2, true, 6, 6).Should().Be(5);

    [Fact]
    public void Count_LeftHalfOfFirstHeart_AtOne_GivesZero() => TokenClick.Count(0, false, 1, 6).Should().Be(0);

    [Fact]
    public void Count_OverMax_Clamps() => TokenClick.Count(5, true, 0, 6).Should().Be(6);
}
