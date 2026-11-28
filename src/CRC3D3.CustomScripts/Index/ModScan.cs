namespace CRC3D3.CustomScripts.Index;

/// <summary>Scans mod folders below root.</summary>
/// <remarks>
/// Each folder directly below root is one mod; folder name is mod id. Only top level of each mod folder counts.
/// Key in more than one file -> conflict, none served. Empty or too large script blocks its key, so CRC3D3 file serves.
/// Plain <c>.patch</c> files of mod folders go to <see cref="ModSnapshot.Patches"/>.
/// </remarks>
internal static class ModScan
{
    /// <summary>Max size of served script, in bytes.</summary>
    internal const long MaxBytes = 1024 * 1024;

    /// <summary>Scans root.</summary>
    /// <returns>Snapshot; <see cref="ModSnapshot.Empty"/> when root is missing.</returns>
    internal static ModSnapshot Scan(string root)
    {
        if (!Directory.Exists(root))
        {
            return ModSnapshot.Empty;
        }

        var ignored = new List<IgnoredFile>();
        foreach (string file in Sorted(Directory.GetFiles(root)))
        {
            ignored.Add(new IgnoredFile(ScriptKey.LastSegment(file), IgnoreReason.NotInModFolder));
        }

        var byKey = new Dictionary<string, List<ScriptEntry>>(StringComparer.OrdinalIgnoreCase);
        var blocked = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var patches = new List<ScriptEntry>();
        string[] mods = Sorted(Directory.GetDirectories(root));

        foreach (string dir in mods)
        {
            string modId = ScriptKey.LastSegment(dir);
            foreach (string file in Sorted(Directory.GetFiles(dir)))
            {
                string name = ScriptKey.LastSegment(file);
                string relativePath = modId + "/" + name;
                if (ScriptKey.IsPlainName(name) && ScriptKey.IsPatch(name))
                {
                    var info = new FileInfo(file);
                    patches.Add(new ScriptEntry(name, modId, file, info.Length, info.LastWriteTimeUtc));
                    continue;
                }

                IgnoreReason? reason = Check(name, file, out long length, out DateTime lastWriteUtc);
                if (reason != null)
                {
                    ignored.Add(new IgnoredFile(relativePath, reason.Value));
                    if (reason is IgnoreReason.Empty or IgnoreReason.TooLarge)
                    {
                        blocked.Add(name);
                    }

                    continue;
                }

                if (!byKey.TryGetValue(name, out List<ScriptEntry> entries))
                {
                    entries = [];
                    byKey.Add(name, entries);
                }

                entries.Add(new ScriptEntry(name, modId, file, length, lastWriteUtc));
            }
        }

        var served = new Dictionary<string, ScriptEntry>(StringComparer.OrdinalIgnoreCase);
        var conflicts = new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (KeyValuePair<string, List<ScriptEntry>> pair in byKey)
        {
            if (blocked.Contains(pair.Key))
            {
                continue;
            }

            if (pair.Value.Count == 1)
            {
                served.Add(pair.Key, pair.Value[0]);
            }
            else
            {
                conflicts.Add(pair.Key, [.. pair.Value.Select(static e => e.ModId).OrderBy(static m => m, StringComparer.Ordinal)]);
            }
        }

        return new ModSnapshot(mods.Length, served, conflicts, ignored, patches);
    }

    /// <summary>Checks file of mod folder.</summary>
    /// <returns>Reason why file is not served, or <see langword="null"/> for servable script.</returns>
    private static IgnoreReason? Check(string name, string file, out long length, out DateTime lastWriteUtc)
    {
        length = 0;
        lastWriteUtc = default;
        if (!ScriptKey.IsPlainName(name))
        {
            return IgnoreReason.BadName;
        }

        if (!ScriptKey.IsScript(name))
        {
            return IgnoreReason.NotScript;
        }

        var info = new FileInfo(file);
        length = info.Length;
        lastWriteUtc = info.LastWriteTimeUtc;
        return length == 0 ? IgnoreReason.Empty : length > MaxBytes ? IgnoreReason.TooLarge : null;
    }

    private static string[] Sorted(string[] paths)
    {
        Array.Sort(paths, StringComparer.Ordinal);
        return paths;
    }
}
