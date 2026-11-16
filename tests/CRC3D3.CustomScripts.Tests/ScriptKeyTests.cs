using AwesomeAssertions;
using CRC3D3.CustomScripts.Index;
using Xunit;

namespace CRC3D3.CustomScripts.Tests;

/// <summary>Tests of <see cref="ScriptKey"/>.</summary>
public class ScriptKeyTests
{
    [Theory]
    [InlineData("1day_end_start.ks", "1day_end_start.ks")]
    [InlineData("Scripts/1DAY_END_START.KS", "1DAY_END_START.KS")]
    [InlineData(@"a\b\x.ks", "x.ks")]
    public void FromRequest_Script_ReturnsName(string path, string expected) => ScriptKey.FromRequest(path).Should().Be(expected);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("edit_attach_item_pos.nei")]
    [InlineData("x.ks.bak")]
    [InlineData("a/")]
    [InlineData("bad|name.ks")]
    public void FromRequest_NotScript_Null(string path) => ScriptKey.FromRequest(path).Should().BeNull();

    [Theory]
    [InlineData("x.ks", true)]
    [InlineData("X.KS", true)]
    [InlineData("x.ksx", false)]
    [InlineData("x.txt", false)]
    public void IsScript_ByExtension(string name, bool expected) => ScriptKey.IsScript(name).Should().Be(expected);

    [Theory]
    [InlineData("日本語.ks", true)]
    [InlineData("a b.ks", true)]
    [InlineData("a:b.ks", false)]
    [InlineData("a\tb.ks", false)]
    public void IsPlainName_WindowsRule(string name, bool expected) => ScriptKey.IsPlainName(name).Should().Be(expected);
}
