namespace CRC3D3.CustomScripts.Index;

/// <summary>Script file in mod folder.</summary>
internal sealed class ScriptEntry
{
    internal ScriptEntry(string key, string modId, string fullPath, long length, DateTime lastWriteUtc)
    {
        Key = key;
        ModId = modId;
        FullPath = fullPath;
        Length = length;
        LastWriteUtc = lastWriteUtc;
    }

    /// <summary>File name with extension, case as on disk.</summary>
    internal string Key { get; }

    /// <summary>Mod folder name.</summary>
    internal string ModId { get; }

    internal string FullPath { get; }

    /// <summary>File size in bytes.</summary>
    internal long Length { get; }

    internal DateTime LastWriteUtc { get; }

    /// <summary>Determines whether both entries name same file in same state.</summary>
    internal bool SameFile(ScriptEntry other) =>
        string.Equals(ModId, other.ModId, StringComparison.Ordinal) &&
        string.Equals(FullPath, other.FullPath, StringComparison.Ordinal) &&
        Length == other.Length &&
        LastWriteUtc == other.LastWriteUtc;
}
