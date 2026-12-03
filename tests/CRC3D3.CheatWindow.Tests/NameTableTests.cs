using AwesomeAssertions;
using CRC3D3.CheatWindow.Model;
using Xunit;

namespace CRC3D3.CheatWindow.Tests;

/// <summary>Tests of <see cref="NameTable"/> parse of XUnity text lines and display text.</summary>
public class NameTableTests
{
    private static readonly string[] _lines =
    [
        "// comment",
        string.Empty,
        "水着上=Swimsuit Tops",
        "獲得エモーション：hot＝大=Emotion gained: hot \\= High",
        "a\\=b=key with equals",
        "r:\"^(.+)のテスト$\"=Test of $1",
        "sr:\"^x$\"=y",
        "水着上=Second English",
        "no separator line",
    ];

    [Fact]
    public void Parse_DuplicateKey_LastRowWins() => NameTable.Parse(_lines)["水着上"].Should().Be("Second English");

    [Fact]
    public void Parse_EscapedEqualsInValue_KeepsEquals() => NameTable.Parse(_lines)["獲得エモーション：hot＝大"].Should().Be("Emotion gained: hot = High");

    [Fact]
    public void Parse_EscapedEqualsInKey_KeepsEquals() => NameTable.Parse(_lines)["a=b"].Should().Be("key with equals");

    [Fact]
    public void Parse_CommentsRegexAndBadLines_Skipped() => NameTable.Parse(_lines).Should().HaveCount(3);

    [Fact]
    public void Display_Translated_ShowsEnglishAndJapanese() =>
        NameTable.Display(NameTable.Parse(_lines), "水着上").Should().Be("Second English (水着上)");

    [Fact]
    public void Display_Untranslated_KeepsJapanese() => NameTable.Display(NameTable.Parse(_lines), "制服").Should().Be("制服");
}
