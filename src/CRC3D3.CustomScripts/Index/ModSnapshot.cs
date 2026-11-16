namespace CRC3D3.CustomScripts.Index;

/// <summary>State of mod folders at one scan.</summary>
internal sealed class ModSnapshot
{
    internal ModSnapshot(
        int modCount,
        IReadOnlyDictionary<string, ScriptEntry> served,
        IReadOnlyDictionary<string, IReadOnlyList<string>> conflicts,
        IReadOnlyList<IgnoredFile> ignored)
    {
        ModCount = modCount;
        Served = served;
        Conflicts = conflicts;
        Ignored = ignored;
    }

    /// <summary>Snapshot without mod folders.</summary>
    internal static ModSnapshot Empty { get; } = new(
        0,
        new Dictionary<string, ScriptEntry>(StringComparer.OrdinalIgnoreCase),
        new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase),
        []);

    internal int ModCount { get; }

    /// <summary>Served scripts by key, case ignored.</summary>
    internal IReadOnlyDictionary<string, ScriptEntry> Served { get; }

    /// <summary>Keys in more than one file -> mod ids in ordinal order.</summary>
    /// <remarks>Two files of one mod whose names differ only in case put that mod in twice.</remarks>
    internal IReadOnlyDictionary<string, IReadOnlyList<string>> Conflicts { get; }

    /// <summary>Files not served, in scan order.</summary>
    internal IReadOnlyList<IgnoredFile> Ignored { get; }

    /// <summary>Determines whether other snapshot has same mods, files, conflicts and ignored files.</summary>
    /// <remarks>File size and write time count, so edit of served file is change.</remarks>
    internal bool SameAs(ModSnapshot other)
    {
        if (other == null || other.ModCount != ModCount || other.Served.Count != Served.Count ||
            other.Conflicts.Count != Conflicts.Count || other.Ignored.Count != Ignored.Count)
        {
            return false;
        }

        foreach (KeyValuePair<string, ScriptEntry> pair in Served)
        {
            if (!other.Served.TryGetValue(pair.Key, out ScriptEntry entry) || !pair.Value.SameFile(entry))
            {
                return false;
            }
        }

        foreach (KeyValuePair<string, IReadOnlyList<string>> pair in Conflicts)
        {
            if (!other.Conflicts.TryGetValue(pair.Key, out IReadOnlyList<string> mods) || !mods.SequenceEqual(pair.Value, StringComparer.Ordinal))
            {
                return false;
            }
        }

        for (int i = 0; i < Ignored.Count; i++)
        {
            if (Ignored[i].Reason != other.Ignored[i].Reason ||
                !string.Equals(Ignored[i].RelativePath, other.Ignored[i].RelativePath, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }
}
