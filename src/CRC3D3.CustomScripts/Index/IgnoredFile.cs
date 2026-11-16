namespace CRC3D3.CustomScripts.Index;

/// <summary>File in root that is not served.</summary>
internal sealed class IgnoredFile
{
    internal IgnoredFile(string relativePath, IgnoreReason reason)
    {
        RelativePath = relativePath;
        Reason = reason;
    }

    /// <summary>Path relative to root, with <c>/</c> separators.</summary>
    internal string RelativePath { get; }

    internal IgnoreReason Reason { get; }
}
