using System.Text;
using AwesomeAssertions;
using CRC3D3.CustomScripts.Patching;
using Xunit;

namespace CRC3D3.CustomScripts.Tests;

/// <summary>Tests of <see cref="PatchEngine"/>.</summary>
public class PatchEngineTests
{
    private static readonly (string[] Old, string[] New) _insertAfterTop = (["*top", "*L0", "x"], ["*top", "f1", "f2", "*L0", "x"]);

    [Fact]
    public void Apply_OneHunk_BytesExact()
    {
        var text = ScriptText.Parse(TestText.Crlf(true, "*top", "*L0", "x", "y"));
        SectionResult result = PatchEngine.Apply(Section(_insertAfterTop), text, out ScriptText output);
        result.Outcome.Should().Be(SectionOutcome.Applied);
        result.Reason.Should().BeNull();
        result.HunkCount.Should().Be(1);
        result.Source.Should().Be("M/p.patch");
        result.Target.Should().Be("x.ks");
        output.ToBytes().Should().Equal(TestText.Crlf(true, "*top", "f1", "f2", "*L0", "x", "y"));
    }

    [Fact]
    public void Apply_ChangedLine_Applies()
    {
        var text = ScriptText.Parse(TestText.Crlf(true, "a", "b", "@face name照", "c", "d"));
        PatchSection section = Section((["a", "b", "@face name照", "c", "d"], ["a", "b", "@face name=照", "c", "d"]));
        PatchEngine.Apply(section, text, out ScriptText output).Outcome.Should().Be(SectionOutcome.Applied);
        output.ToBytes().Should().Equal(TestText.Crlf(true, "a", "b", "@face name=照", "c", "d"));
    }

    [Fact]
    public void Apply_NewBlockPresent_AlreadyFixed()
    {
        var text = ScriptText.Parse(TestText.Crlf(true, "*top", "f1", "f2", "*L0", "x", "y"));
        PatchEngine.Apply(Section(_insertAfterTop), text, out ScriptText output).Outcome.Should().Be(SectionOutcome.AlreadyFixed);
        output.Should().BeSameAs(text);
    }

    [Fact]
    public void Apply_NeitherBlock_NotFound()
    {
        var text = ScriptText.Parse(TestText.Crlf(true, "*top", "*L1", "x"));
        SectionResult result = PatchEngine.Apply(Section(_insertAfterTop), text, out ScriptText output);
        result.Outcome.Should().Be(SectionOutcome.NotApplied);
        result.Reason.Should().Be("hunk 1: old block not found");
        output.Should().BeSameAs(text);
    }

    [Fact]
    public void Apply_OldBlockTwice_NotApplied()
    {
        var text = ScriptText.Parse(TestText.Crlf(true, "*top", "*L0", "x", "*top", "*L0", "x"));
        PatchEngine.Apply(Section(_insertAfterTop), text, out _).Reason.Should().Be("hunk 1: old block found 2 times");
    }

    [Fact]
    public void Apply_OneSidedInsert_CannotDetectOwnFix()
    {
        var text = ScriptText.Parse(TestText.Crlf(false, "a", "b"));
        SectionResult result = PatchEngine.Apply(Section((["a", "b"], ["a", "b", "z"])), text, out ScriptText output);
        result.Outcome.Should().Be(SectionOutcome.NotApplied);
        result.Reason.Should().Be("cannot detect its own fix");
        output.Should().BeSameAs(text);
    }

    [Fact]
    public void Apply_OneAlreadyOneApplies_Applied()
    {
        var text = ScriptText.Parse(TestText.Crlf(false, "*top", "f1", "f2", "*L0", "x", "y", "q", "r", "s"));
        PatchSection section = Section(_insertAfterTop, (["q", "r", "s"], ["q", "R", "s"]));
        PatchEngine.Apply(section, text, out ScriptText output).Outcome.Should().Be(SectionOutcome.Applied);
        output.Lines.Should().Equal("*top", "f1", "f2", "*L0", "x", "y", "q", "R", "s");
    }

    [Fact]
    public void Apply_OneNotApplies_SectionSkipped()
    {
        var text = ScriptText.Parse(TestText.Crlf(false, "*top", "*L0", "x", "y", "q", "r", "s"));
        PatchSection section = Section(_insertAfterTop, (["q", "t", "s"], ["q", "T", "s"]));
        SectionResult result = PatchEngine.Apply(section, text, out ScriptText output);
        result.Reason.Should().Be("hunk 2: old block not found");
        output.Should().BeSameAs(text);
    }

    [Fact]
    public void Apply_OverlappingHunks_NotApplied()
    {
        var text = ScriptText.Parse(TestText.Crlf(false, "a", "b", "c", "d"));
        PatchSection section = Section((["a", "b", "c"], ["a", "B", "c"]), (["b", "c", "d"], ["b", "C", "d"]));
        PatchEngine.Apply(section, text, out _).Reason.Should().Be("hunks 1 and 2 overlap");
    }

    [Fact]
    public void Apply_TrailingAndFullWidthSpaces_ExactOnly()
    {
        var text = ScriptText.Parse(TestText.Crlf(false, "a ", "　b", "c"));
        PatchEngine.Apply(Section((["a", "　b", "c"], ["a", "B", "c"])), text, out _).Reason.Should().Be("hunk 1: old block not found");
        PatchEngine.Apply(Section((["a ", "b", "c"], ["a ", "B", "c"])), text, out _).Reason.Should().Be("hunk 1: old block not found");
        PatchEngine.Apply(Section((["a ", "　b", "c"], ["a ", "B", "c"])), text, out _).Outcome.Should().Be(SectionOutcome.Applied);
    }

    [Fact]
    public void Apply_LfBase_KeepsLf()
    {
        var text = ScriptText.Parse(TestText.Lf("*top", "*L0", "x"));
        PatchEngine.Apply(Section(_insertAfterTop), text, out ScriptText output);
        output.ToBytes().Should().Equal(TestText.Lf("*top", "f1", "f2", "*L0", "x"));
    }

    [Fact]
    public void Apply_NoFinalEnd_KeepsNone()
    {
        var text = ScriptText.Parse(Encoding.UTF8.GetBytes("a\r\nb\r\nc"));
        PatchEngine.Apply(Section((["a", "b", "c"], ["a", "B", "c", "d"])), text, out ScriptText output).Outcome.Should().Be(SectionOutcome.Applied);
        output.ToBytes().Should().Equal(Encoding.UTF8.GetBytes("a\r\nB\r\nc\r\nd"));
    }

    [Fact]
    public void Apply_MixedEnds_ContextKeepsOwnEnd()
    {
        var text = ScriptText.Parse(Encoding.UTF8.GetBytes("a\nb\r\nc\n"));
        PatchEngine.Apply(Section((["a", "b", "c"], ["a", "X", "b", "c"])), text, out ScriptText output);
        output.ToBytes().Should().Equal(Encoding.UTF8.GetBytes("a\nX\nb\r\nc\n"));
    }

    [Fact]
    public void Apply_PatchFromBomScript_OnNoBomBase_Applies()
    {
        PatchSection section = PatchParser.Parse(
            "M/p.patch",
            TestText.Patch("--- a/x.ks", "+++ b/x.ks", "@@ -1,3 +1,5 @@", " ﻿*top", "+f1", "+f2", " *L0", " x")).Sections[0];
        var text = ScriptText.Parse(TestText.Crlf(false, "*top", "*L0", "x"));
        PatchEngine.Apply(section, text, out ScriptText output).Outcome.Should().Be(SectionOutcome.Applied);
        output.ToBytes().Should().Equal(TestText.Crlf(false, "*top", "f1", "f2", "*L0", "x"));
    }

    [Fact]
    public void Apply_Refused_NotAppliedWithReason()
    {
        var section = new PatchSection("M/p.patch", "x.ks", [], "no hunks");
        var text = ScriptText.Parse(TestText.Crlf(false, "a"));
        SectionResult result = PatchEngine.Apply(section, text, out ScriptText output);
        result.Outcome.Should().Be(SectionOutcome.NotApplied);
        result.Reason.Should().Be("no hunks");
        output.Should().BeSameAs(text);
    }

    private static PatchSection Section(params (string[] Old, string[] New)[] hunks) =>
        new("M/p.patch", "x.ks", [.. hunks.Select(static (h, i) => new PatchHunk(i + 1, h.Old, h.New))], null);
}
