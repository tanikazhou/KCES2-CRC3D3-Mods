using AwesomeAssertions;
using CRC3D3.CustomScripts.Index;
using CRC3D3.CustomScripts.Patching;
using Xunit;

namespace CRC3D3.CustomScripts.Tests;

/// <summary>Tests of <see cref="PatchSet"/>.</summary>
public class PatchSetTests : TempRoot
{
    private static readonly string[] _bToB = ["@@ -1,3 +1,3 @@", " a", "-b", "+B", " c"];
    private static readonly string[] _dToD = ["@@ -3,3 +3,3 @@", " c", "-d", "+D", " e"];
    private static readonly string[] _bToX = ["@@ -1,3 +1,3 @@", " a", "-b", "+X", " c"];

    private readonly Dictionary<string, byte[]> _game = new(StringComparer.OrdinalIgnoreCase);

    public PatchSetTests()
    {
        _game["x.ks"] = Script("a", "b", "c", "d", "e");
    }

    [Fact]
    public void Evaluate_GameBase_Applied()
    {
        WritePatch("A/p.patch", "x.ks", _bToB);
        PatchResult r = Evaluate();
        r.PatchFileCount.Should().Be(1);
        r.Sections.Should().ContainSingle().Which.Outcome.Should().Be(SectionOutcome.Applied);
        PatchedScript p = r.Scripts["x.ks"];
        p.Copy.Should().BeNull();
        p.PatchCount.Should().Be(1);
        p.Data.Should().Equal(Script("a", "B", "c", "d", "e"));
    }

    [Fact]
    public void Evaluate_CopyBase_PatchesCopy()
    {
        WriteBytes("A/x.ks", Script("a", "b", "c", "d", "e", "copy"));
        WritePatch("B/p.patch", "x.ks", _bToB);
        PatchedScript p = Evaluate().Scripts["x.ks"];
        p.Copy.ModId.Should().Be("A");
        p.Data.Should().Equal(Script("a", "B", "c", "d", "e", "copy"));
    }

    [Fact]
    public void Evaluate_ConflictBase_GameFile()
    {
        WriteBytes("A/x.ks", Script("a", "b", "c", "one"));
        WriteBytes("C/x.ks", Script("a", "b", "c", "two"));
        WritePatch("B/p.patch", "x.ks", _bToB);
        PatchedScript p = Evaluate().Scripts["x.ks"];
        p.Copy.Should().BeNull();
        p.Data.Should().Equal(Script("a", "B", "c", "d", "e"));
    }

    [Fact]
    public void Evaluate_NewNameInConflict_Missing()
    {
        WriteBytes("A/new.ks", Script("a", "b", "c"));
        WriteBytes("C/new.ks", Script("a", "b", "c"));
        WritePatch("B/p.patch", "new.ks", _bToB);
        PatchResult r = Evaluate();
        r.Sections.Should().ContainSingle().Which.Outcome.Should().Be(SectionOutcome.MissingTarget);
        r.Scripts.Should().BeEmpty();
    }

    [Fact]
    public void Evaluate_ThreeSectionsOneMissing()
    {
        _game["y.ks"] = Script("a", "b", "c");
        WriteBytes("A/p.patch", TestText.Patch([.. Header("x.ks"), .. _bToB, .. Header("y.ks"), .. _bToB, .. Header("z.ks"), .. _bToB]));
        PatchResult r = Evaluate();
        r.Sections.Select(static s => s.Outcome).Should().Equal(SectionOutcome.Applied, SectionOutcome.Applied, SectionOutcome.MissingTarget);
        r.Sections.Select(static s => s.Target).Should().Equal("x.ks", "y.ks", "z.ks");
    }

    [Fact]
    public void Evaluate_TwoModsDifferentPlaces_BothInModOrder()
    {
        WritePatch("B/p.patch", "x.ks", _dToD);
        WritePatch("A/p.patch", "x.ks", _bToB);
        PatchResult r = Evaluate();
        r.Sections.Select(static s => s.Source).Should().Equal("A/p.patch", "B/p.patch");
        r.Scripts["x.ks"].PatchCount.Should().Be(2);
        r.Scripts["x.ks"].Data.Should().Equal(Script("a", "B", "c", "D", "e"));
    }

    [Fact]
    public void Evaluate_TwoModsSameLines_SecondNotApplied()
    {
        WritePatch("A/p.patch", "x.ks", _bToB);
        WritePatch("B/p.patch", "x.ks", _bToX);
        PatchResult r = Evaluate();
        r.Sections[1].Outcome.Should().Be(SectionOutcome.NotApplied);
        r.Sections[1].Reason.Should().Be("hunk 1: old block not found");
        r.Scripts["x.ks"].Data.Should().Equal(Script("a", "B", "c", "d", "e"));
    }

    [Fact]
    public void Evaluate_TargetCase_Ignored()
    {
        WritePatch("A/p.patch", "X.KS", _bToB);
        Evaluate().Scripts.Should().ContainKey("x.ks");
    }

    [Fact]
    public void Evaluate_EmptyPatchFile_ProblemNoScript()
    {
        Write("A/p.patch", "");
        PatchResult r = Evaluate();
        r.PatchFileCount.Should().Be(1);
        r.Problems.Should().Equal("A/p.patch: no sections");
        r.Scripts.Should().BeEmpty();
    }

    [Fact]
    public void Evaluate_InvalidUtf8Base_NotAppliedOthersApply()
    {
        _game["x.ks"] = [0x61, 0xFF];
        _game["y.ks"] = Script("a", "b", "c");
        WriteBytes("A/p.patch", TestText.Patch([.. Header("x.ks"), .. _bToB, .. Header("y.ks"), .. _bToB]));
        PatchResult r = Evaluate();
        r.Sections[0].Reason.Should().Be("invalid UTF-8");
        r.Sections[1].Outcome.Should().Be(SectionOutcome.Applied);
        r.Scripts.Keys.Should().Equal("y.ks");
    }

    [Fact]
    public void Evaluate_GameBytesThrows_NotApplied()
    {
        WritePatch("A/p.patch", "x.ks", _bToB);
        PatchResult r = PatchSet.Evaluate(ModScan.Scan(Root), static _ => throw new IOException("boom"), File.ReadAllBytes);
        r.Sections.Should().ContainSingle().Which.Reason.Should().Be("cannot read base: boom");
        r.Scripts.Should().BeEmpty();
    }

    [Fact]
    public void Evaluate_RefusedSection_NotAppliedWithoutBase()
    {
        WriteBytes("A/p.patch", TestText.Patch(["--- a/x.ks", "+++ b/y.ks", .. _bToB]));
        PatchResult r = Evaluate();
        r.Sections.Should().ContainSingle().Which.Reason.Should().Be("rename: x.ks -> y.ks");
    }

    [Fact]
    public void Evaluate_NoPatches_Empty()
    {
        Write("A/x.ks", "a");
        PatchResult r = Evaluate();
        r.PatchFileCount.Should().Be(0);
        r.Sections.Should().BeEmpty();
        r.Scripts.Should().BeEmpty();
    }

    private static byte[] Script(params string[] lines) => TestText.Crlf(true, lines);

    private static string[] Header(string target) => ["--- a/" + target, "+++ b/" + target];

    private void WritePatch(string relativePath, string target, string[] hunk) => WriteBytes(relativePath, TestText.Patch([.. Header(target), .. hunk]));

    private PatchResult Evaluate() => PatchSet.Evaluate(ModScan.Scan(Root), k => _game.TryGetValue(k, out byte[] b) ? b : null, File.ReadAllBytes);
}
