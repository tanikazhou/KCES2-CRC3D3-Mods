using System.Text;
using AwesomeAssertions;
using CRC3D3.CustomScripts.Patching;
using Xunit;

namespace CRC3D3.CustomScripts.Tests;

/// <summary>Tests of <see cref="PatchParser"/>.</summary>
public class PatchParserTests
{
    private static readonly string[] _hunk = ["@@ -1,3 +1,3 @@", " a", "-b", "+B", " c"];

    [Fact]
    public void Parse_DiffU_TabTimestampAndQuotedName()
    {
        PatchFile file = Parse(
        [
            "--- arc/x.ks\t2026-11-28 18:26:00.972055453 +0100",
            "+++ \"CRC 3D 3/m/x.ks\"\t2026-11-28 20:38:18.347766851 +0100",
            .. _hunk,
        ]);
        PatchSection section = file.Sections.Should().ContainSingle().Subject;
        section.Refused.Should().BeNull();
        section.Source.Should().Be("M/p.patch");
        section.Target.Should().Be("x.ks");
        section.Hunks.Should().ContainSingle();
        section.Hunks[0].Number.Should().Be(1);
        section.Hunks[0].OldLines.Should().Equal("a", "b", "c");
        section.Hunks[0].NewLines.Should().Equal("a", "B", "c");
        file.Problems.Should().BeEmpty();
    }

    [Fact]
    public void Parse_GitHeaders_Skipped()
    {
        PatchFile file = Parse(["diff --git a/x.ks b/x.ks", "index 1111111..2222222 100644", "--- a/x.ks", "+++ b/x.ks", .. _hunk]);
        file.Sections.Should().ContainSingle().Which.Refused.Should().BeNull();
        file.Problems.Should().BeEmpty();
    }

    [Fact]
    public void Parse_OctalQuotedName_Unquoted()
    {
        PatchFile file = Parse(["--- \"a/\\346\\227\\245.ks\"", "+++ \"b/\\346\\227\\245.ks\"", .. _hunk]);
        file.Sections[0].Target.Should().Be("日.ks");
        file.Sections[0].Refused.Should().BeNull();
    }

    [Fact]
    public void Parse_NoCounts_CountIsOne()
    {
        PatchHunk hunk = Parse(["--- a/x.ks", "+++ b/x.ks", "@@ -1 +1 @@", "-a", "+b"]).Sections[0].Hunks.Should().ContainSingle().Subject;
        hunk.OldLines.Should().Equal("a");
        hunk.NewLines.Should().Equal("b");
    }

    [Fact]
    public void Parse_FormatPatchTrailer_NotARemovedLine()
    {
        PatchSection section = Parse(["--- a/x.ks", "+++ b/x.ks", .. _hunk, "-- ", "2.43.0"]).Sections[0];
        section.Refused.Should().BeNull();
        section.Hunks.Should().ContainSingle().Which.OldLines.Should().Equal("a", "b", "c");
    }

    [Fact]
    public void Parse_BomInFirstHunkLine_Dropped()
    {
        PatchHunk hunk = Parse(["--- a/x.ks", "+++ b/x.ks", "@@ -1,2 +1,3 @@", " ﻿*top", "+f", " *L0"]).Sections[0].Hunks[0];
        hunk.OldLines.Should().Equal("*top", "*L0");
        hunk.NewLines.Should().Equal("*top", "f", "*L0");
    }

    [Fact]
    public void Parse_EmptyLineAndNoNewlineMarker_Read()
    {
        PatchHunk hunk = Parse(["--- a/x.ks", "+++ b/x.ks", "@@ -1,2 +1,2 @@", "", "-b", "\\ No newline at end of file", "+B", "\\ No newline at end of file"])
            .Sections[0].Hunks[0];
        hunk.OldLines.Should().Equal("", "b");
        hunk.NewLines.Should().Equal("", "B");
    }

    [Fact]
    public void Parse_CrlfAndBom_SameAsLf()
    {
        string[] lines = ["--- a/x.ks", "+++ b/x.ks", .. _hunk];
        byte[] crlf = [0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes(string.Join("\r\n", lines) + "\r\n")];
        PatchSection windows = PatchParser.Parse("M/p.patch", crlf).Sections[0];
        PatchSection unix = Parse(lines).Sections[0];
        windows.Target.Should().Be(unix.Target);
        windows.Hunks[0].OldLines.Should().Equal(unix.Hunks[0].OldLines);
        windows.Hunks[0].NewLines.Should().Equal(unix.Hunks[0].NewLines);
    }

    [Fact]
    public void Parse_TwoFilesTwoHunks_InFileOrder()
    {
        PatchFile file = Parse(
        [
            "--- a/x.ks", "+++ b/x.ks", .. _hunk, "@@ -9,1 +9,1 @@", "-y", "+Y",
            "--- a/z.ks", "+++ b/z.ks", .. _hunk,
        ]);
        file.Sections.Select(static s => s.Target).Should().Equal("x.ks", "z.ks");
        file.Sections[0].Hunks.Select(static h => h.Number).Should().Equal(1, 2);
    }

    [Theory]
    [InlineData("--- /dev/null|+++ b/x.ks|@@ -0,0 +1 @@|+a", "adding or deleting files is not supported")]
    [InlineData("--- a/x.ks|+++ /dev/null|@@ -1 +0,0 @@|-a", "adding or deleting files is not supported")]
    [InlineData("--- a/x.ks|+++ b/y.ks|@@ -1 +1 @@|-a|+b", "rename: x.ks -> y.ks")]
    [InlineData("--- a/x.txt|+++ b/x.txt|@@ -1 +1 @@|-a|+b", "not a .ks file")]
    [InlineData("--- a/x.ks|+++ b/x.ks|@@ -1,3 +1,3 @@| a|-b|+B", "hunk 1: counts do not fit")]
    [InlineData("--- a/x.ks|+++ b/x.ks|@@ -1 +1 @@|?a|+b", "hunk 1: bad line")]
    [InlineData("--- a/x.ks|+++ b/x.ks|@@ -0,0 +1 @@|+a", "hunk 1: no old lines")]
    [InlineData("--- a/x.ks|+++ b/x.ks|@@ -1,2 +1,2 @@| a| b", "hunk 1: changes nothing")]
    [InlineData("--- a/x.ks|+++ b/x.ks", "no hunks")]
    public void Parse_Refused_Reason(string patch, string reason) =>
        Parse(patch.Split('|')).Sections.Should().ContainSingle().Which.Refused.Should().Be(reason);

    [Theory]
    [InlineData("--- \"a/\\777.ks\"|+++ \"b/\\777.ks\"|@@ -1 +1 @@|-a|+b")]
    [InlineData("--- \"a/\\377.ks\"|+++ \"b/\\377.ks\"|@@ -1 +1 @@|-a|+b")]
    [InlineData("--- a/y.ks|+++ b/y.ks|@@ -1,99999999999 +1 @@|-a|+b")]
    public void Parse_BadSecondSection_FirstKept(string bad)
    {
        PatchFile file = Parse(["--- a/x.ks", "+++ b/x.ks", .. _hunk, .. bad.Split('|')]);
        file.Problems.Should().BeEmpty();
        file.Sections.Should().HaveCount(2);
        file.Sections[0].Refused.Should().BeNull();
        file.Sections[1].Refused.Should().NotBeNull();
    }

    [Theory]
    [InlineData("+extra")]
    [InlineData("-extra")]
    public void Parse_ChangeLineAfterCountedHunk_Refused(string extra) =>
        Parse(["--- a/x.ks", "+++ b/x.ks", .. _hunk, extra]).Sections[0].Refused.Should().Be("hunk 1: counts do not fit");

    [Fact]
    public void Parse_Binary_Problem() =>
        Parse(["diff --git a/x.ks b/x.ks", "Binary files a/x.ks and b/x.ks differ"]).Problems.Should().Equal("binary patch ignored", "no sections");

    [Fact]
    public void Parse_Empty_NoSections()
    {
        PatchFile file = PatchParser.Parse("M/p.patch", []);
        file.Sections.Should().BeEmpty();
        file.Problems.Should().Equal("no sections");
    }

    [Fact]
    public void Parse_InvalidUtf8_Problem() => PatchParser.Parse("M/p.patch", [0x2D, 0xFF]).Problems.Should().Equal("invalid UTF-8");

    private static PatchFile Parse(string[] lines) => PatchParser.Parse("M/p.patch", TestText.Patch(lines));
}
