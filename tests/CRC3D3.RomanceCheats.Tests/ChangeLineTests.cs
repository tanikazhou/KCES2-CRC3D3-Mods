using AwesomeAssertions;
using CRC3D3.RomanceCheats.Model;
using Xunit;

namespace CRC3D3.RomanceCheats.Tests;

/// <summary>Tests of <see cref="ChangeLine"/> log text.</summary>
public class ChangeLineTests
{
    [Fact]
    public void For_Click_LogsSet() => ChangeLine.For("Arousal", "0", "150", false).Should().Be("Arousal set: 0 -> 150");

    [Fact]
    public void For_Drag_LogsDragged() => ChangeLine.For("Arousal", "0", "150", true).Should().Be("Arousal dragged: 0 -> 150");

    [Fact]
    public void For_SameValue_IsUnchanged() => ChangeLine.For("Stamina", "40", "40", true).Should().Be("Stamina unchanged: 40");

    [Fact]
    public void For_NoValue_IsUnchanged() => ChangeLine.For("Stamina", null, null, false).Should().Be("Stamina unchanged: no romance session");
}
