namespace CRC3D3.CustomScripts.Patching;

/// <summary>Hunks of one <c>---</c> / <c>+++</c> pair.</summary>
internal sealed class PatchSection
{
    internal PatchSection(string source, string target, IReadOnlyList<PatchHunk> hunks, string refused)
    {
        Source = source;
        Target = target;
        Hunks = hunks;
        Refused = refused;
    }

    /// <summary>Patch file as <c>mod/file</c>.</summary>
    internal string Source { get; }

    /// <summary>Script key from <c>+++</c> name, or from <c>---</c> name when <c>+++</c> is <c>/dev/null</c>.</summary>
    internal string Target { get; }

    internal IReadOnlyList<PatchHunk> Hunks { get; }

    /// <summary>Reason why section cannot apply, or <see langword="null"/> for usable section.</summary>
    internal string Refused { get; }
}
