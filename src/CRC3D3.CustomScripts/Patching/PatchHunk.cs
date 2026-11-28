namespace CRC3D3.CustomScripts.Patching;

/// <summary>One hunk of unified diff.</summary>
internal sealed class PatchHunk
{
    internal PatchHunk(int number, IReadOnlyList<string> oldLines, IReadOnlyList<string> newLines)
    {
        Number = number;
        OldLines = oldLines;
        NewLines = newLines;
    }

    /// <summary>1-based number in section.</summary>
    internal int Number { get; }

    /// <summary>Context + removed lines, in order.</summary>
    internal IReadOnlyList<string> OldLines { get; }

    /// <summary>Context + added lines, in order.</summary>
    internal IReadOnlyList<string> NewLines { get; }
}
