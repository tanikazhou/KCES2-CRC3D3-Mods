using AwesomeAssertions;
using CRC3D3.CheatWindow.Model;
using Xunit;

namespace CRC3D3.CheatWindow.Tests;

/// <summary>Tests of <see cref="ChangeLine"/> log text.</summary>
public class ChangeLineTests
{
    [Fact]
    public void For_Change_SaysSet() => ChangeLine.For("EC", "1000", "5000").Should().Be("EC set: 1000 -> 5000");

    [Fact]
    public void For_Same_SaysUnchanged() => ChangeLine.For("EC", "5000", "5000").Should().Be("EC unchanged: 5000");

    [Fact]
    public void For_Refused_SaysNotSet() => ChangeLine.For("EC", "5000", null).Should().Be("EC not set: 5000");
}
