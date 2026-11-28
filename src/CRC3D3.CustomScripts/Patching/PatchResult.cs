namespace CRC3D3.CustomScripts.Patching;

/// <summary>Patched scripts and section outcomes of one scan.</summary>
internal sealed class PatchResult
{
    internal PatchResult(
        int patchFileCount,
        IReadOnlyDictionary<string, PatchedScript> scripts,
        IReadOnlyList<SectionResult> sections,
        IReadOnlyList<string> problems)
    {
        PatchFileCount = patchFileCount;
        Scripts = scripts;
        Sections = sections;
        Problems = problems;
    }

    /// <summary>Result without patch files.</summary>
    internal static PatchResult Empty { get; } = new(0, new Dictionary<string, PatchedScript>(StringComparer.OrdinalIgnoreCase), [], []);

    internal int PatchFileCount { get; }

    /// <summary>Scripts with at least one applied section, by key, case ignored.</summary>
    internal IReadOnlyDictionary<string, PatchedScript> Scripts { get; }

    /// <summary>Section outcomes in evaluation order.</summary>
    internal IReadOnlyList<SectionResult> Sections { get; }

    /// <summary>Warnings for whole patch files, as <c>mod/file: problem</c>.</summary>
    internal IReadOnlyList<string> Problems { get; }
}
