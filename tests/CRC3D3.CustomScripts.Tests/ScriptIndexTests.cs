using AwesomeAssertions;
using CRC3D3.CustomScripts.Index;
using CRC3D3.CustomScripts.Patching;
using Xunit;

namespace CRC3D3.CustomScripts.Tests;

/// <summary>Tests of <see cref="ScriptIndex"/>.</summary>
public class ScriptIndexTests : TempRoot
{
    private readonly List<ModSnapshot> _changes = [];
    private long _now;

    [Fact]
    public void Index_NoChange_ChangedOnce()
    {
        Write("A/x.ks", "a");
        var index = new ScriptIndex(Root, NoPatches, Report((snapshot, _) => _changes.Add(snapshot)), NoWrite);
        index.Has("x.ks").Should().BeTrue();
        index.Has("x.ks").Should().BeTrue();
        _changes.Should().HaveCount(1);
    }

    [Fact]
    public void Index_FileEdited_ChangedAgain()
    {
        string path = Write("A/x.ks", "a");
        ScriptIndex index = NewIndex(_changes.Add);
        index.Has("x.ks");
        File.WriteAllText(path, "bb");
        _now += ScriptIndex.RescanMs;
        index.Has("x.ks");
        _changes.Should().HaveCount(2);
        _changes[1].Served["x.ks"].Length.Should().Be(2);
    }

    [Fact]
    public void Index_RootDeleted_ReportsChangeOnce()
    {
        Write("A/x.ks", "a");
        ScriptIndex index = NewIndex(_changes.Add);
        index.Has("x.ks").Should().BeTrue();
        Directory.Delete(Root, true);
        _now += ScriptIndex.RescanMs;
        index.Has("x.ks").Should().BeFalse();
        _now += ScriptIndex.RescanMs;
        index.Has("x.ks").Should().BeFalse();
        _changes.Should().HaveCount(2);
        _changes[1].ModCount.Should().Be(0);
    }

    [Fact]
    public void Index_ReportThrows_ReportsAgain()
    {
        Write("A/x.ks", "a");
        int calls = 0;
        ScriptIndex index = NewIndex(_ =>
        {
            calls++;
            if (calls == 1)
            {
                throw new InvalidOperationException("log");
            }
        });
        FluentActions.Invoking(() => index.Has("x.ks")).Should().Throw<InvalidOperationException>();
        index.Has("x.ks").Should().BeTrue();
        calls.Should().Be(2);
    }

    [Fact]
    public void Index_WithinRescanTime_KeepsSnapshot()
    {
        Write("A/x.ks", "a");
        ScriptIndex index = NewIndex(_changes.Add);
        index.Has("x.ks").Should().BeTrue();
        Write("B/y.ks", "b");
        _now += ScriptIndex.RescanMs - 1;
        index.Has("y.ks").Should().BeFalse();
        _changes.Should().HaveCount(1);
    }

    [Fact]
    public void Index_AfterRescanTime_ScansAgain()
    {
        Write("A/x.ks", "a");
        ScriptIndex index = NewIndex(_changes.Add);
        index.Has("x.ks");
        Write("B/y.ks", "b");
        _now += ScriptIndex.RescanMs;
        index.Has("y.ks").Should().BeTrue();
        _changes.Should().HaveCount(2);
    }

    [Fact]
    public void Index_Conflict_NotServed()
    {
        Write("A/x.ks", "a");
        Write("B/x.ks", "b");
        new ScriptIndex(Root, NoPatches, Report((snapshot, _) => _changes.Add(snapshot)), NoWrite).Has("x.ks").Should().BeFalse();
    }

    [Fact]
    public void Read_Served_ReturnsBytes()
    {
        byte[] data = [0xEF, 0xBB, 0xBF, (byte)'x', 0x0D, 0x0A];
        WriteBytes("A/x.ks", data);
        ScriptRead read = new ScriptIndex(Root, NoPatches, Report((snapshot, _) => _changes.Add(snapshot)), NoWrite).Read("X.KS");
        read.Data.Should().Equal(data);
        read.Entry.ModId.Should().Be("A");
        read.Error.Should().BeNull();
    }

    [Fact]
    public void Read_NotServed_AllNull()
    {
        ScriptRead read = new ScriptIndex(Root, NoPatches, Report((snapshot, _) => _changes.Add(snapshot)), NoWrite).Read("x.ks");
        read.Data.Should().BeNull();
        read.Entry.Should().BeNull();
        read.Error.Should().BeNull();
    }

    [Fact]
    public void Read_EmptiedWithinRescanTime_FallsBack()
    {
        string path = Write("A/x.ks", "a");
        ScriptIndex index = NewIndex(_changes.Add);
        index.Has("x.ks").Should().BeTrue();
        File.WriteAllBytes(path, []);
        _now += ScriptIndex.RescanMs / 2;
        ScriptRead read = index.Read("x.ks");
        read.Data.Should().BeNull();
        read.Entry.ModId.Should().Be("A");
        read.Error.Should().Be("empty file");
    }

    [Fact]
    public void Read_GrownOverLimitWithinRescanTime_FallsBack()
    {
        string path = Write("A/x.ks", "a");
        ScriptIndex index = NewIndex(_changes.Add);
        index.Has("x.ks").Should().BeTrue();
        File.WriteAllBytes(path, new byte[ModScan.MaxBytes + 1]);
        _now += ScriptIndex.RescanMs / 2;
        ScriptRead read = index.Read("x.ks");
        read.Data.Should().BeNull();
        read.Error.Should().Be("over 1 MiB");
    }

    [Fact]
    public void Read_FileGone_FallsBack()
    {
        Write("A/x.ks", "a");
        var index = new ScriptIndex(Root, NoPatches, Report((snapshot, _) => _changes.Add(snapshot)), NoWrite, static _ => throw new FileNotFoundException("gone"), () => _now);
        ScriptRead read = index.Read("x.ks");
        read.Data.Should().BeNull();
        read.Entry.ModId.Should().Be("A");
        read.Error.Should().Be("gone");
    }

    [Fact]
    public void Index_PatchFileEdited_ChangedAgain()
    {
        string path = Write("A/p.patch", "p");
        ScriptIndex index = NewIndex(_changes.Add);
        index.Has("x.ks");
        File.WriteAllText(path, "pp");
        _now += ScriptIndex.RescanMs / 2;
        index.Has("x.ks");
        _changes.Should().HaveCount(1);
        _now += ScriptIndex.RescanMs;
        index.Has("x.ks");
        _changes.Should().HaveCount(2);
    }

    [Fact]
    public void Index_PatchFileRemoved_ChangedAgain()
    {
        string path = Write("A/p.patch", "p");
        ScriptIndex index = NewIndex(_changes.Add);
        index.Has("x.ks");
        File.Delete(path);
        _now += ScriptIndex.RescanMs;
        index.Has("x.ks");
        _changes.Should().HaveCount(2);
        _changes[1].Patches.Should().BeEmpty();
    }

    [Fact]
    public void Read_PatchedKey_ReturnsPatchedWithoutFileRead()
    {
        WriteBytes("A/p.patch", TestText.Patch("--- a/x.ks", "+++ b/x.ks", "@@ -1,3 +1,3 @@", " a", "-b", "+B", " c"));
        var results = new List<PatchResult>();
        ScriptIndex index = PatchedIndex(results);
        ScriptRead read = index.Read("X.KS");
        read.Data.Should().Equal(TestText.Crlf(true, "a", "B", "c"));
        read.Patched.Copy.Should().BeNull();
        read.Entry.Should().BeNull();
        read.Error.Should().BeNull();
        results.Should().ContainSingle().Which.Scripts.Should().ContainKey("x.ks");
    }

    [Fact]
    public void Read_PatchedCopy_EntryIsCopy()
    {
        WriteBytes("A/x.ks", TestText.Crlf(true, "a", "b", "c", "copy"));
        WriteBytes("B/p.patch", TestText.Patch("--- a/x.ks", "+++ b/x.ks", "@@ -1,3 +1,3 @@", " a", "-b", "+B", " c"));
        ScriptRead read = PatchedIndex([]).Read("x.ks");
        read.Entry.ModId.Should().Be("A");
        read.Patched.Copy.ModId.Should().Be("A");
        read.Data.Should().Equal(TestText.Crlf(true, "a", "B", "c", "copy"));
    }

    [Fact]
    public void Index_ReportThrowsAfterChange_RetriesOncePerRescanTime()
    {
        Write("A/x.ks", "a");
        int evaluations = 0;
        var index = new ScriptIndex(
            Root,
            _ =>
            {
                evaluations++;
                return PatchResult.Empty;
            },
            Report((_, _) =>
            {
                if (evaluations > 1)
                {
                    throw new InvalidOperationException("log");
                }
            }),
            NoWrite,
            File.ReadAllBytes,
            () => _now);
        index.Has("x.ks");
        Write("B/y.ks", "b");
        _now += ScriptIndex.RescanMs;
        for (int i = 0; i < 10; i++)
        {
            try
            {
                index.Has("x.ks");
            }
            catch (InvalidOperationException)
            {
            }
        }

        evaluations.Should().Be(2);
    }

    [Fact]
    public void Index_WriteOutsideLock_OtherRequestNotBlocked()
    {
        Write("A/x.ks", "a");
        bool otherDone = false;
        ScriptIndex index = null;
        index = new ScriptIndex(
            Root,
            NoPatches,
            static (_, _) => [new ReportLine(ReportLevel.Info, "line")],
            _ =>
            {
                var other = new Thread(() => index.Has("x.ks"));
                other.Start();
                otherDone = other.Join(2000);
            },
            File.ReadAllBytes,
            () => _now);
        index.Has("x.ks");
        otherDone.Should().BeTrue();
    }

    [Fact]
    public void Index_Change_WritesReportLinesOnce()
    {
        Write("A/x.ks", "a");
        var written = new List<string>();
        var index = new ScriptIndex(
            Root,
            NoPatches,
            static (_, _) => [new ReportLine(ReportLevel.Info, "line")],
            lines => written.AddRange(lines.Select(static l => l.Text)),
            File.ReadAllBytes,
            () => _now);
        index.Has("x.ks");
        index.Read("x.ks");
        written.Should().Equal("line");
    }

    private static PatchResult NoPatches(ModSnapshot snapshot) => PatchResult.Empty;

    private static Func<ModSnapshot, PatchResult, IReadOnlyList<ReportLine>> Report(Action<ModSnapshot, PatchResult> seen) =>
        (snapshot, result) =>
        {
            seen(snapshot, result);
            return [];
        };

    private static void NoWrite(IReadOnlyList<ReportLine> lines)
    {
    }

    private ScriptIndex NewIndex(Action<ModSnapshot> changed) =>
        new(Root, NoPatches, Report((snapshot, _) => changed(snapshot)), NoWrite, File.ReadAllBytes, () => _now);

    /// <summary>Index with real patch evaluation; its own file read throws, so served patched bytes come from cache.</summary>
    private ScriptIndex PatchedIndex(List<PatchResult> results)
    {
        byte[] game = TestText.Crlf(true, "a", "b", "c");
        return new ScriptIndex(
            Root,
            snapshot => PatchSet.Evaluate(
                snapshot,
                key => key.Equals("x.ks", StringComparison.OrdinalIgnoreCase) ? game : null,
                File.ReadAllBytes),
            Report((snapshot, result) =>
            {
                _changes.Add(snapshot);
                results.Add(result);
            }),
            NoWrite,
            static _ => throw new InvalidOperationException("read"),
            () => _now);
    }
}
