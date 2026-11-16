namespace CRC3D3.CustomScripts.Index;

/// <summary>Log lines that list state of mod folders.</summary>
internal static class ScanReport
{
    private const string Prefix = "CustomScripts: ";

    /// <summary>Builds report of snapshot.</summary>
    /// <param name="snapshot">Scan result.</param>
    /// <param name="gameHasFile">Determines whether CRC3D3 has file of key.</param>
    /// <returns>Served files, conflicts, ignored files, then summary line.</returns>
    internal static IReadOnlyList<ReportLine> Build(ModSnapshot snapshot, Func<string, bool> gameHasFile)
    {
        var lines = new List<ReportLine>();
        foreach (ScriptEntry entry in snapshot.Served.Values.OrderBy(static e => e.Key, StringComparer.Ordinal))
        {
            string kind = gameHasFile(entry.Key) ? "replaces game file" : "new file";
            lines.Add(new ReportLine(ReportLevel.Info, Prefix + entry.Key + " from " + entry.ModId + " (" + kind + ")"));
        }

        foreach (KeyValuePair<string, IReadOnlyList<string>> pair in snapshot.Conflicts.OrderBy(static p => p.Key, StringComparer.Ordinal))
        {
            string serving = gameHasFile(pair.Key) ? "serving the game file" : "serving nothing";
            lines.Add(new ReportLine(ReportLevel.Error, Prefix + pair.Key + " is in " + string.Join(", ", pair.Value) + ": " + serving));
        }

        foreach (IgnoredFile file in snapshot.Ignored.OrderBy(static f => f.RelativePath, StringComparer.Ordinal))
        {
            lines.Add(new ReportLine(ReportLevel.Warning, Prefix + file.RelativePath + " ignored: " + ReasonText(file.Reason)));
        }

        lines.Add(new ReportLine(
            ReportLevel.Info,
            Prefix + snapshot.ModCount + " mods, " + snapshot.Served.Count + " files served, " + snapshot.Conflicts.Count + " conflicts, " +
            snapshot.Ignored.Count + " ignored"));
        return lines;
    }

    private static string ReasonText(IgnoreReason reason) => reason switch
    {
        IgnoreReason.NotInModFolder => "not in a mod folder",
        IgnoreReason.NotScript => "not a .ks file",
        IgnoreReason.TooLarge => "over 1 MiB",
        IgnoreReason.Empty => "empty file",
        _ => "name not allowed",
    };
}
