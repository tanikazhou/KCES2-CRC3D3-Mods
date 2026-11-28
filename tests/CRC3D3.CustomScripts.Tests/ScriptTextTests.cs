using System.Text;
using AwesomeAssertions;
using CRC3D3.CustomScripts.Patching;
using Xunit;

namespace CRC3D3.CustomScripts.Tests;

/// <summary>Tests of <see cref="ScriptText"/>.</summary>
public class ScriptTextTests
{
    [Fact]
    public void Parse_BomCrlf_RoundTrips()
    {
        byte[] data = TestText.Crlf(true, "a", "b ");
        var text = ScriptText.Parse(data);
        text.Bom.Should().BeTrue();
        text.Lines.Should().Equal("a", "b ");
        text.Ends.Should().Equal("\r\n", "\r\n");
        text.ToBytes().Should().Equal(data);
    }

    [Fact]
    public void Parse_NoFinalEnd_LastEndEmpty()
    {
        byte[] data = Encoding.UTF8.GetBytes("a\r\nb");
        var text = ScriptText.Parse(data);
        text.Ends.Should().Equal("\r\n", "");
        text.ToBytes().Should().Equal(data);
    }

    [Fact]
    public void Parse_MixedEnds_Kept()
    {
        byte[] data = Encoding.UTF8.GetBytes("a\nb\r\nc\n");
        var text = ScriptText.Parse(data);
        text.Lines.Should().Equal("a", "b", "c");
        text.FirstEnd.Should().Be("\n");
        text.ToBytes().Should().Equal(data);
    }

    [Fact]
    public void Parse_Empty_NoLinesCrlfDefault()
    {
        var text = ScriptText.Parse([]);
        text.Lines.Should().BeEmpty();
        text.FirstEnd.Should().Be("\r\n");
    }

    [Fact]
    public void Parse_InvalidUtf8_Throws() => FluentActions.Invoking(static () => ScriptText.Parse([0x61, 0xFF])).Should().Throw<DecoderFallbackException>();
}
