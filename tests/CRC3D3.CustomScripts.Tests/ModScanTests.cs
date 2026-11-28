using AwesomeAssertions;
using CRC3D3.CustomScripts.Index;
using Xunit;

namespace CRC3D3.CustomScripts.Tests;

/// <summary>Tests of <see cref="ModScan"/>.</summary>
public class ModScanTests : TempRoot
{
    [Fact]
    public void Scan_NoRoot_Empty() => ModScan.Scan(Path.Combine(Root, "none")).ModCount.Should().Be(0);

    [Fact]
    public void Scan_ModFile_Served()
    {
        Write("A/x.ks", "a");
        ModSnapshot s = ModScan.Scan(Root);
        s.ModCount.Should().Be(1);
        s.Served["X.KS"].ModId.Should().Be("A");
        s.Served["x.ks"].Length.Should().Be(1);
    }

    [Fact]
    public void Scan_SameKeyTwoMods_Conflict()
    {
        Write("B/x.ks", "b");
        Write("A/X.ks", "a");
        ModSnapshot s = ModScan.Scan(Root);
        s.Served.Should().BeEmpty();
        s.Conflicts["x.ks"].Should().Equal("A", "B");
    }

    [Fact]
    public void Scan_CaseTwinsInOneMod_Conflict()
    {
        Write("A/x.ks", "1");
        Write("A/X.ks", "2");
        ModSnapshot s = ModScan.Scan(Root);
        s.Served.Should().BeEmpty();
        s.Conflicts["x.ks"].Should().Equal("A", "A");
    }

    [Fact]
    public void Scan_EmptyFile_BlocksKey()
    {
        Write("A/x.ks", "");
        ModSnapshot s = ModScan.Scan(Root);
        s.Served.Should().BeEmpty();
        s.Conflicts.Should().BeEmpty();
        s.Ignored.Should().ContainSingle(i => i.Reason == IgnoreReason.Empty && i.RelativePath == "A/x.ks");
    }

    [Fact]
    public void Scan_TooLarge_BlocksKey()
    {
        WriteBytes("A/x.ks", new byte[ModScan.MaxBytes + 1]);
        Write("B/x.ks", "b");
        ModSnapshot s = ModScan.Scan(Root);
        s.Served.Should().BeEmpty();
        s.Conflicts.Should().BeEmpty();
        s.Ignored.Should().ContainSingle(i => i.Reason == IgnoreReason.TooLarge);
    }

    [Fact]
    public void Scan_RootFileAndOtherType_Ignored()
    {
        Write("x.ks", "a");
        Write("A/t.neimp", "a");
        ModScan.Scan(Root).Ignored.Select(i => i.Reason).Should().BeEquivalentTo([IgnoreReason.NotInModFolder, IgnoreReason.NotScript]);
    }

    [Fact]
    public void Scan_SubfolderFile_NotSeen()
    {
        Write("A/sub/x.ks", "a");
        ModSnapshot s = ModScan.Scan(Root);
        s.Served.Should().BeEmpty();
        s.Ignored.Should().BeEmpty();
    }

    [Fact]
    public void Scan_NonAsciiModName_Served()
    {
        Write("日本語 mod/x.ks", "a");
        ModScan.Scan(Root).Served["x.ks"].ModId.Should().Be("日本語 mod");
    }

    [Fact]
    public void SameAs_EditedFile_False()
    {
        string path = Write("A/x.ks", "a");
        ModSnapshot first = ModScan.Scan(Root);
        ModScan.Scan(Root).SameAs(first).Should().BeTrue();
        File.WriteAllText(path, "bb");
        ModScan.Scan(Root).SameAs(first).Should().BeFalse();
    }

    [Fact]
    public void Scan_PatchFile_InPatchesNotIgnored()
    {
        Write("B/z.patch", "z");
        Write("A/fix.PATCH", "p");
        ModSnapshot s = ModScan.Scan(Root);
        s.Patches.Select(static p => p.ModId + "/" + p.Key).Should().Equal("A/fix.PATCH", "B/z.patch");
        s.Ignored.Should().BeEmpty();
        s.Served.Should().BeEmpty();
    }

    [Fact]
    public void SameAs_PatchEdited_False()
    {
        string path = Write("A/fix.patch", "p");
        ModSnapshot first = ModScan.Scan(Root);
        ModScan.Scan(Root).SameAs(first).Should().BeTrue();
        File.WriteAllText(path, "pp");
        ModScan.Scan(Root).SameAs(first).Should().BeFalse();
    }

    [Fact]
    public void SameAs_Null_False() => ModSnapshot.Empty.SameAs(null).Should().BeFalse();
}
