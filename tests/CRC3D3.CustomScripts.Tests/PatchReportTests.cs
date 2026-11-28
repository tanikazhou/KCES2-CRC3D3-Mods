using AwesomeAssertions;
using CRC3D3.CustomScripts.Index;
using CRC3D3.CustomScripts.Patching;
using Xunit;

namespace CRC3D3.CustomScripts.Tests;

/// <summary>Tests of <see cref="PatchReport"/>.</summary>
public class PatchReportTests
{
    [Fact]
    public void Report_Lines_Exact()
    {
        var result = new PatchResult(
            2,
            new Dictionary<string, PatchedScript>(StringComparer.OrdinalIgnoreCase),
            [
                new SectionResult("A/p.patch", "x.ks", SectionOutcome.Applied, null, 1),
                new SectionResult("A/p.patch", "y.ks", SectionOutcome.Applied, null, 2),
                new SectionResult("A/p.patch", "z.ks", SectionOutcome.AlreadyFixed, null, 1),
                new SectionResult("A/p.patch", "w.ks", SectionOutcome.NotApplied, "hunk 1: old block not found", 1),
                new SectionResult("A/p.patch", "v.ks", SectionOutcome.MissingTarget, null, 1),
            ],
            ["M/q.patch: no sections"]);
        IReadOnlyList<ReportLine> lines = PatchReport.Build(result);
        lines.Select(static l => l.Text).Should().Equal(
            "CustomScripts: M/q.patch: no sections",
            "CustomScripts: x.ks patched by A/p.patch (1 hunk)",
            "CustomScripts: y.ks patched by A/p.patch (2 hunks)",
            "CustomScripts: z.ks already fixed, A/p.patch skipped",
            "CustomScripts: w.ks: A/p.patch does not apply (hunk 1: old block not found)",
            "CustomScripts: v.ks: A/p.patch missing target",
            "CustomScripts: 2 patches, 5 sections: 2 applied, 1 already fixed, 1 not applied, 1 missing");
        lines.Select(static l => l.Level).Should().Equal(
            ReportLevel.Warning, ReportLevel.Info, ReportLevel.Info, ReportLevel.Info, ReportLevel.Warning, ReportLevel.Warning, ReportLevel.Info);
    }

    [Fact]
    public void Report_NoPatchFiles_Empty() => PatchReport.Build(PatchResult.Empty).Should().BeEmpty();
}
