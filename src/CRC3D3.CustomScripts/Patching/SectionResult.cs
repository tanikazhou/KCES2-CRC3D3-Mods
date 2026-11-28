namespace CRC3D3.CustomScripts.Patching;

/// <summary>Outcome of one patch section, with reason.</summary>
internal sealed class SectionResult
{
    internal SectionResult(string source, string target, SectionOutcome outcome, string reason, int hunkCount)
    {
        Source = source;
        Target = target;
        Outcome = outcome;
        Reason = reason;
        HunkCount = hunkCount;
    }

    /// <summary>Patch file as <c>mod/file</c>.</summary>
    internal string Source { get; }

    /// <summary>Script key.</summary>
    internal string Target { get; }

    internal SectionOutcome Outcome { get; }

    /// <summary>Why section does not apply; <see langword="null"/> for other outcomes.</summary>
    internal string Reason { get; }

    internal int HunkCount { get; }
}
