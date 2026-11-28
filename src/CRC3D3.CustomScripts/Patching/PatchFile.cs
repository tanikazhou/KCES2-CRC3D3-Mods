namespace CRC3D3.CustomScripts.Patching;

/// <summary>Parsed patch file.</summary>
internal sealed class PatchFile
{
    internal PatchFile(IReadOnlyList<PatchSection> sections, IReadOnlyList<string> problems)
    {
        Sections = sections;
        Problems = problems;
    }

    /// <summary>Sections in file order.</summary>
    internal IReadOnlyList<PatchSection> Sections { get; }

    /// <summary>Warnings for whole file, e.g. <c>no sections</c>.</summary>
    internal IReadOnlyList<string> Problems { get; }
}
