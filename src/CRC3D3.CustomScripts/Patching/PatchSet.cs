using System.Text;
using CRC3D3.CustomScripts.Index;

namespace CRC3D3.CustomScripts.Patching;

/// <summary>Applies all patch files of snapshot to their scripts.</summary>
/// <remarks>
/// <para>
/// Base of script = file that copy rules serve without patches: copy of single mod, else CRC3D3 file.
/// Sections apply in mod, file and section order; each sees result of sections before it.
/// </para>
/// <para>Each section gets own outcome: no exception leaves <see cref="Evaluate"/>, so one bad patch never stops other patches or copies.</para>
/// </remarks>
internal static class PatchSet
{
    /// <summary>Evaluates every section of snapshot.</summary>
    /// <param name="snapshot">Scan with copies and patch files.</param>
    /// <param name="gameBytes">Returns CRC3D3 bytes of key, or <see langword="null"/> when CRC3D3 has no such file.</param>
    /// <param name="readFile">Reads file of mod folder.</param>
    /// <returns>Patched scripts and one outcome per section.</returns>
    internal static PatchResult Evaluate(ModSnapshot snapshot, Func<string, byte[]> gameBytes, Func<string, byte[]> readFile)
    {
        if (snapshot.Patches.Count == 0)
        {
            return PatchResult.Empty;
        }

        var problems = new List<string>();
        var sections = new List<PatchSection>();
        foreach (ScriptEntry entry in snapshot.Patches)
        {
            string source = entry.ModId + "/" + entry.Key;
            try
            {
                PatchFile file = PatchParser.Parse(source, readFile(entry.FullPath));
                sections.AddRange(file.Sections);
                problems.AddRange(file.Problems.Select(p => source + ": " + p));
            }
            catch (Exception e)
            {
                problems.Add(source + ": cannot read: " + e.Message);
            }
        }

        var bases = new Dictionary<string, Base>(StringComparer.OrdinalIgnoreCase);
        var results = new List<SectionResult>();
        foreach (PatchSection section in sections)
        {
            if (section.Refused != null)
            {
                results.Add(Result(section, SectionOutcome.NotApplied, section.Refused));
                continue;
            }

            if (!bases.TryGetValue(section.Target, out Base state))
            {
                state = Load(section.Target, snapshot, gameBytes, readFile);
                bases.Add(section.Target, state);
            }

            results.Add(Apply(section, state));
        }

        var scripts = new Dictionary<string, PatchedScript>(StringComparer.OrdinalIgnoreCase);
        foreach (KeyValuePair<string, Base> pair in bases.Where(static p => p.Value.Applied > 0))
        {
            Base state = pair.Value;
            scripts.Add(pair.Key, new PatchedScript(state.Text.ToBytes(), state.Applied, state.Copy));
        }

        return new PatchResult(snapshot.Patches.Count, scripts, results, problems);
    }

    private static SectionResult Result(PatchSection section, SectionOutcome outcome, string reason) =>
        new(section.Source, section.Target, outcome, reason, section.Hunks.Count);

    private static Base Load(string key, ModSnapshot snapshot, Func<string, byte[]> gameBytes, Func<string, byte[]> readFile)
    {
        var state = new Base();
        try
        {
            byte[] data;
            if (snapshot.Served.TryGetValue(key, out ScriptEntry copy))
            {
                state.Copy = copy;
                data = readFile(copy.FullPath) ?? throw new IOException("no data");
            }
            else
            {
                data = gameBytes(key);
                if (data == null)
                {
                    state.Missing = true;
                    return state;
                }
            }

            state.Text = ScriptText.Parse(data);
        }
        catch (DecoderFallbackException)
        {
            state.Error = "invalid UTF-8";
        }
        catch (Exception e)
        {
            state.Error = "cannot read base: " + e.Message;
        }

        return state;
    }

    private static SectionResult Apply(PatchSection section, Base state)
    {
        if (state.Missing)
        {
            return Result(section, SectionOutcome.MissingTarget, null);
        }

        if (state.Error != null)
        {
            return Result(section, SectionOutcome.NotApplied, state.Error);
        }

        try
        {
            SectionResult result = PatchEngine.Apply(section, state.Text, out ScriptText output);
            if (result.Outcome == SectionOutcome.Applied)
            {
                state.Text = output;
                state.Applied++;
            }

            return result;
        }
        catch (Exception e)
        {
            return Result(section, SectionOutcome.NotApplied, e.Message);
        }
    }

    /// <summary>Base and current text of one script during evaluation.</summary>
    private sealed class Base
    {
        /// <summary>Copy that serves as base, or <see langword="null"/> for CRC3D3 file.</summary>
        internal ScriptEntry Copy { get; set; }

        /// <summary>Indicates whether neither CRC3D3 nor single mod has script.</summary>
        internal bool Missing { get; set; }

        /// <summary>Why base cannot be used, or <see langword="null"/>.</summary>
        internal string Error { get; set; }

        /// <summary>Text after sections applied so far.</summary>
        internal ScriptText Text { get; set; }

        internal int Applied { get; set; }
    }
}
