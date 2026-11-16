using AwesomeAssertions;
using CRC3D3.CustomScripts.Index;
using Xunit;

namespace CRC3D3.CustomScripts.Tests;

/// <summary>Tests of <see cref="ScanReport"/>.</summary>
public class ScanReportTests : TempRoot
{
    [Fact]
    public void Report_ReplaceNewConflictSummary()
    {
        Write("A/1day_end_start.ks", "a");
        Write("A/my.ks", "a");
        Write("A/c.ks", "a");
        Write("B/c.ks", "b");
        ScanReport.Build(ModScan.Scan(Root), static k => k is "1day_end_start.ks").Select(static l => l.Text).Should().Equal(
            "CustomScripts: 1day_end_start.ks from A (replaces game file)",
            "CustomScripts: my.ks from A (new file)",
            "CustomScripts: c.ks is in A, B: serving nothing",
            "CustomScripts: 2 mods, 2 files served, 1 conflicts, 0 ignored");
    }

    [Fact]
    public void Report_ConflictOnGameFile_ServesGameFile()
    {
        Write("A/c.ks", "a");
        Write("B/c.ks", "b");
        ReportLine line = ScanReport.Build(ModScan.Scan(Root), static _ => true)[0];
        line.Level.Should().Be(ReportLevel.Error);
        line.Text.Should().Be("CustomScripts: c.ks is in A, B: serving the game file");
    }

    [Fact]
    public void Report_Ignored_WarningPerFile()
    {
        Write("x.ks", "a");
        Write("A/t.neimp", "a");
        Write("A/e.ks", "");
        IReadOnlyList<ReportLine> lines = ScanReport.Build(ModScan.Scan(Root), static _ => false);
        lines.Where(static l => l.Level == ReportLevel.Warning).Select(static l => l.Text).Should().Equal(
            "CustomScripts: A/e.ks ignored: empty file",
            "CustomScripts: A/t.neimp ignored: not a .ks file",
            "CustomScripts: x.ks ignored: not in a mod folder");
        lines[^1].Text.Should().Be("CustomScripts: 1 mods, 0 files served, 0 conflicts, 3 ignored");
    }

    [Fact]
    public void Report_Empty_SummaryOnly() =>
        ScanReport.Build(ModSnapshot.Empty, static _ => false).Select(static l => l.Text).Should().Equal(
            "CustomScripts: 0 mods, 0 files served, 0 conflicts, 0 ignored");
}
