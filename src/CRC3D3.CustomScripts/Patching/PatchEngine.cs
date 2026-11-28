namespace CRC3D3.CustomScripts.Patching;

/// <summary>Applies one patch section to script text by content.</summary>
/// <remarks>
/// <para>
/// Hunk applies where its old block occurs exactly once. Else it is already in script where its new block occurs exactly once.
/// Section applies only as whole: any hunk that does neither, or two hunks at overlapping lines, skip section.
/// </para>
/// <para>
/// Self-check: applied section must give "already fixed" on its own output, else it is skipped.
/// Hunk whose old block is part of new block (insert with context on one side only) would apply again after same fix in game.
/// </para>
/// </remarks>
internal static class PatchEngine
{
    /// <summary>Applies section to text.</summary>
    /// <param name="section">Parsed section.</param>
    /// <param name="text">Script before section.</param>
    /// <param name="output">Patched script when outcome is <see cref="SectionOutcome.Applied"/>; else <paramref name="text"/>.</param>
    /// <returns>Outcome with reason.</returns>
    internal static SectionResult Apply(PatchSection section, ScriptText text, out ScriptText output)
    {
        output = text;
        if (section.Refused != null)
        {
            return Result(section, SectionOutcome.NotApplied, section.Refused);
        }

        string reason = Match(section, text, out List<Place> places);
        if (reason != null)
        {
            return Result(section, SectionOutcome.NotApplied, reason);
        }

        if (places.All(static p => !p.Applies))
        {
            return Result(section, SectionOutcome.AlreadyFixed, null);
        }

        ScriptText patched = Build(text, places);
        if (Match(section, patched, out List<Place> again) != null || again.Any(static p => p.Applies))
        {
            return Result(section, SectionOutcome.NotApplied, "cannot detect its own fix");
        }

        output = patched;
        return Result(section, SectionOutcome.Applied, null);
    }

    private static SectionResult Result(PatchSection section, SectionOutcome outcome, string reason) =>
        new(section.Source, section.Target, outcome, reason, section.Hunks.Count);

    /// <summary>Finds place of each hunk.</summary>
    /// <returns>Reason why section does not apply, or <see langword="null"/> with <paramref name="places"/> in line order.</returns>
    private static string Match(PatchSection section, ScriptText text, out List<Place> places)
    {
        places = [];
        foreach (PatchHunk hunk in section.Hunks)
        {
            int oldCount = Find(text.Lines, hunk.OldLines, out int oldStart);
            if (oldCount == 1)
            {
                places.Add(new Place(hunk, oldStart, hunk.OldLines.Count, true));
                continue;
            }

            if (Find(text.Lines, hunk.NewLines, out int newStart) == 1)
            {
                places.Add(new Place(hunk, newStart, hunk.NewLines.Count, false));
                continue;
            }

            return "hunk " + hunk.Number + ": " + (oldCount >= 2 ? "old block found " + oldCount + " times" : "old block not found");
        }

        places.Sort(static (a, b) => a.Start.CompareTo(b.Start));
        for (int i = 0; i + 1 < places.Count; i++)
        {
            if (places[i].Start + places[i].Length > places[i + 1].Start)
            {
                int first = Math.Min(places[i].Hunk.Number, places[i + 1].Hunk.Number);
                int second = Math.Max(places[i].Hunk.Number, places[i + 1].Hunk.Number);
                return "hunks " + first + " and " + second + " overlap";
            }
        }

        return null;
    }

    /// <summary>Counts occurrences of block in lines, exact match.</summary>
    /// <returns>Count; <paramref name="start"/> = first occurrence, or -1.</returns>
    private static int Find(IReadOnlyList<string> lines, IReadOnlyList<string> block, out int start)
    {
        start = -1;
        int count = 0;
        for (int i = 0; i + block.Count <= lines.Count; i++)
        {
            int j = 0;
            while (j < block.Count && string.Equals(lines[i + j], block[j], StringComparison.Ordinal))
            {
                j++;
            }

            if (j == block.Count)
            {
                start = count++ == 0 ? i : start;
            }
        }

        return count;
    }

    /// <summary>Replaces old blocks of applying hunks with new blocks.</summary>
    /// <remarks>
    /// Kept lines and common leading + trailing lines of hunk keep their line ends; other new lines get <see cref="ScriptText.FirstEnd"/>.
    /// Last line keeps state of original: no line end when original had none.
    /// </remarks>
    private static ScriptText Build(ScriptText text, List<Place> places)
    {
        var lines = new List<string>();
        var ends = new List<string>();
        int next = 0;
        foreach (Place place in places.Where(static p => p.Applies))
        {
            for (; next < place.Start; next++)
            {
                lines.Add(text.Lines[next]);
                ends.Add(text.Ends[next]);
            }

            IReadOnlyList<string> oldLines = place.Hunk.OldLines;
            IReadOnlyList<string> newLines = place.Hunk.NewLines;
            int lead = Common(oldLines, newLines, false);
            int tail = Math.Min(Common(oldLines, newLines, true), Math.Min(oldLines.Count, newLines.Count) - lead);
            for (int j = 0; j < newLines.Count; j++)
            {
                lines.Add(newLines[j]);
                ends.Add(j < lead ? text.Ends[place.Start + j]
                    : j >= newLines.Count - tail ? text.Ends[place.Start + oldLines.Count - (newLines.Count - j)]
                    : text.FirstEnd);
            }

            next = place.Start + oldLines.Count;
        }

        for (; next < text.Lines.Count; next++)
        {
            lines.Add(text.Lines[next]);
            ends.Add(text.Ends[next]);
        }

        for (int i = 0; i + 1 < ends.Count; i++)
        {
            if (ends[i].Length == 0)
            {
                ends[i] = text.FirstEnd;
            }
        }

        bool lastWithoutEnd = text.Ends.Count > 0 && text.Ends[text.Ends.Count - 1].Length == 0;
        if (ends.Count > 0)
        {
            ends[ends.Count - 1] = lastWithoutEnd ? "" : ends[ends.Count - 1].Length == 0 ? text.FirstEnd : ends[ends.Count - 1];
        }

        return new ScriptText(text.Bom, lines, ends);
    }

    /// <summary>Counts equal lines at start (or end) of both blocks.</summary>
    private static int Common(IReadOnlyList<string> a, IReadOnlyList<string> b, bool fromEnd)
    {
        int n = 0;
        int max = Math.Min(a.Count, b.Count);
        while (n < max && string.Equals(a[fromEnd ? a.Count - 1 - n : n], b[fromEnd ? b.Count - 1 - n : n], StringComparison.Ordinal))
        {
            n++;
        }

        return n;
    }

    /// <summary>Lines of script where hunk applies or is already present.</summary>
    private readonly struct Place
    {
        internal Place(PatchHunk hunk, int start, int length, bool applies)
        {
            Hunk = hunk;
            Start = start;
            Length = length;
            Applies = applies;
        }

        internal PatchHunk Hunk { get; }

        internal int Start { get; }

        internal int Length { get; }

        /// <summary>Indicates whether hunk applies here; <see langword="false"/> = already present.</summary>
        internal bool Applies { get; }
    }
}
