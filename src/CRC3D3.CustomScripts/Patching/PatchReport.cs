using CRC3D3.CustomScripts.Index;

namespace CRC3D3.CustomScripts.Patching;

/// <summary>Log lines of patch outcomes.</summary>
internal static class PatchReport
{
    private const string Prefix = "CustomScripts: ";

    /// <summary>Builds report of result.</summary>
    /// <returns>File problems, one line per section, then summary; empty without patch files.</returns>
    internal static IReadOnlyList<ReportLine> Build(PatchResult result)
    {
        var lines = new List<ReportLine>();
        if (result.PatchFileCount == 0)
        {
            return lines;
        }

        lines.AddRange(result.Problems.Select(static p => new ReportLine(ReportLevel.Warning, Prefix + p)));
        foreach (SectionResult section in result.Sections)
        {
            lines.Add(section.Outcome switch
            {
                SectionOutcome.Applied => new ReportLine(
                    ReportLevel.Info,
                    Prefix + section.Target + " patched by " + section.Source + " (" + section.HunkCount + (section.HunkCount == 1 ? " hunk)" : " hunks)")),
                SectionOutcome.AlreadyFixed => new ReportLine(ReportLevel.Info, Prefix + section.Target + " already fixed, " + section.Source + " skipped"),
                SectionOutcome.MissingTarget => new ReportLine(ReportLevel.Warning, Prefix + section.Target + ": " + section.Source + " missing target"),
                _ => new ReportLine(ReportLevel.Warning, Prefix + section.Target + ": " + section.Source + " does not apply (" + section.Reason + ")"),
            });
        }

        lines.Add(new ReportLine(
            ReportLevel.Info,
            Prefix + result.PatchFileCount + " patches, " + result.Sections.Count + " sections: " + Count(result, SectionOutcome.Applied) + " applied, " +
            Count(result, SectionOutcome.AlreadyFixed) + " already fixed, " + Count(result, SectionOutcome.NotApplied) + " not applied, " +
            Count(result, SectionOutcome.MissingTarget) + " missing"));
        return lines;
    }

    private static int Count(PatchResult result, SectionOutcome outcome) => result.Sections.Count(s => s.Outcome == outcome);
}
