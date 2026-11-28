using CRC3D3.CustomScripts.Index;
using CRC3D3.CustomScripts.Patching;

namespace CRC3D3.CustomScripts.PatchCheck;

/// <summary>Runs patch files of mods folder on script extract, as plugin does in CRC3D3.</summary>
/// <remarks>
/// Same scan, base choice and patch code as plugin: extract stands in for CRC3D3 archive.
/// Exit code 0 only when every section applies, no patch file has problem and no target changed; 1 otherwise; 2 for bad arguments.
/// </remarks>
internal static class Program
{
    private const string Usage = "usage: PatchCheck <mods root> <script extract> [--old <old script extract>] [--out <output folder>]";

    private static int Main(string[] args)
    {
        if (!TryParse(args, out string modsRoot, out string extract, out string oldExtract, out string outDir))
        {
            Console.Error.WriteLine(Usage);
            return 2;
        }

        Dictionary<string, string> current = Files(extract);
        ModSnapshot snapshot = ModScan.Scan(modsRoot);
        PatchResult result = PatchSet.Evaluate(snapshot, key => current.TryGetValue(key, out string path) ? File.ReadAllBytes(path) : null, File.ReadAllBytes);
        foreach (ReportLine line in PatchReport.Build(result))
        {
            Console.WriteLine(line.Text);
        }

        int changed = 0;
        if (oldExtract != null)
        {
            Dictionary<string, string> old = Files(oldExtract);
            foreach (string key in result.Sections.Select(static s => s.Target).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (!SameBytes(current, old, key))
                {
                    Console.WriteLine("target changed in this build: " + key);
                    changed++;
                }
            }
        }

        if (outDir != null)
        {
            Directory.CreateDirectory(outDir);
            foreach (KeyValuePair<string, PatchedScript> pair in result.Scripts)
            {
                File.WriteAllBytes(Path.Combine(outDir, pair.Key), pair.Value.Data);
            }
        }

        bool allApplied = result.Sections.Count > 0 && result.Sections.All(static s => s.Outcome == SectionOutcome.Applied);
        return allApplied && result.Problems.Count == 0 && changed == 0 ? 0 : 1;
    }

    private static bool TryParse(string[] args, out string modsRoot, out string extract, out string oldExtract, out string outDir)
    {
        modsRoot = extract = oldExtract = outDir = null;
        var plain = new List<string>();
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] is "--old" or "--out")
            {
                if (i + 1 == args.Length)
                {
                    return false;
                }

                if (args[i] == "--old")
                {
                    oldExtract = args[++i];
                }
                else
                {
                    outDir = args[++i];
                }

                continue;
            }

            plain.Add(args[i]);
        }

        if (plain.Count != 2 || !Directory.Exists(plain[0]) || !Directory.Exists(plain[1]) || (oldExtract != null && !Directory.Exists(oldExtract)))
        {
            return false;
        }

        modsRoot = plain[0];
        extract = plain[1];
        return true;
    }

    /// <summary>Lists files of folder by name, case ignored (extract names are lower case, requests are not).</summary>
    private static Dictionary<string, string> Files(string folder)
    {
        var files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (string path in Directory.GetFiles(folder))
        {
            files[Path.GetFileName(path)] = path;
        }

        return files;
    }

    private static bool SameBytes(Dictionary<string, string> current, Dictionary<string, string> old, string key)
    {
        bool inCurrent = current.TryGetValue(key, out string currentPath);
        bool inOld = old.TryGetValue(key, out string oldPath);
        return inCurrent == inOld && (!inCurrent || File.ReadAllBytes(currentPath).AsSpan().SequenceEqual(File.ReadAllBytes(oldPath)));
    }
}
