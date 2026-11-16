using AwesomeAssertions;
using CRC3D3.CustomScripts.Index;
using Xunit;

namespace CRC3D3.CustomScripts.Tests;

/// <summary>Tests of <see cref="ScriptIndex"/>.</summary>
public class ScriptIndexTests : TempRoot
{
    private readonly List<ModSnapshot> _changes = [];

    [Fact]
    public void Index_NoChange_ChangedOnce()
    {
        Write("A/x.ks", "a");
        var index = new ScriptIndex(Root, _changes.Add);
        index.Has("x.ks").Should().BeTrue();
        index.Has("x.ks").Should().BeTrue();
        _changes.Should().HaveCount(1);
    }

    [Fact]
    public void Index_FileEdited_ChangedAgain()
    {
        string path = Write("A/x.ks", "a");
        var index = new ScriptIndex(Root, _changes.Add);
        index.Has("x.ks");
        File.WriteAllText(path, "bb");
        index.Has("x.ks");
        _changes.Should().HaveCount(2);
        _changes[1].Served["x.ks"].Length.Should().Be(2);
    }

    [Fact]
    public void Index_RootDeleted_ReportsChangeOnce()
    {
        Write("A/x.ks", "a");
        var index = new ScriptIndex(Root, _changes.Add);
        index.Has("x.ks").Should().BeTrue();
        Directory.Delete(Root, true);
        index.Has("x.ks").Should().BeFalse();
        index.Has("x.ks").Should().BeFalse();
        _changes.Should().HaveCount(2);
        _changes[1].ModCount.Should().Be(0);
    }

    [Fact]
    public void Index_ReportThrows_ReportsAgain()
    {
        Write("A/x.ks", "a");
        int calls = 0;
        var index = new ScriptIndex(Root, _ =>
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
    public void Index_Conflict_NotServed()
    {
        Write("A/x.ks", "a");
        Write("B/x.ks", "b");
        new ScriptIndex(Root, _changes.Add).Has("x.ks").Should().BeFalse();
    }

    [Fact]
    public void Read_Served_ReturnsBytes()
    {
        byte[] data = [0xEF, 0xBB, 0xBF, (byte)'x', 0x0D, 0x0A];
        WriteBytes("A/x.ks", data);
        ScriptRead read = new ScriptIndex(Root, _changes.Add).Read("X.KS");
        read.Data.Should().Equal(data);
        read.Entry.ModId.Should().Be("A");
        read.Error.Should().BeNull();
    }

    [Fact]
    public void Read_NotServed_AllNull()
    {
        ScriptRead read = new ScriptIndex(Root, _changes.Add).Read("x.ks");
        read.Data.Should().BeNull();
        read.Entry.Should().BeNull();
        read.Error.Should().BeNull();
    }

    [Fact]
    public void Read_FileGone_FallsBack()
    {
        Write("A/x.ks", "a");
        ScriptRead read = new ScriptIndex(Root, _changes.Add, static _ => throw new FileNotFoundException("gone")).Read("x.ks");
        read.Data.Should().BeNull();
        read.Entry.ModId.Should().Be("A");
        read.Error.Should().Be("gone");
    }
}
