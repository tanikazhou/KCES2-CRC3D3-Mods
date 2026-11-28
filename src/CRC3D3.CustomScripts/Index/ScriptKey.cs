namespace CRC3D3.CustomScripts.Index;

/// <summary>Name rules of served scripts.</summary>
/// <remarks>
/// Key is file name with extension; case does not matter, as in CRC3D3 file system.
/// Pure code without CRC3D3 types, so unit tests link this file.
/// </remarks>
internal static class ScriptKey
{
    /// <summary>Extension of served files.</summary>
    internal const string Extension = ".ks";

    /// <summary>Extension of patch files.</summary>
    internal const string PatchExtension = ".patch";

    private static readonly char[] _separators = ['\\', '/'];

    /// <summary>Determines whether name holds no folder and no character that Windows refuses.</summary>
    /// <remarks><see cref="Path.GetFileName(string)"/> on CRC3D3 Mono throws on such characters, so fixed character set is used instead.</remarks>
    internal static bool IsPlainName(string name)
    {
        foreach (char c in name)
        {
            if (c < 32 || "\\/:*?\"<>|".IndexOf(c) >= 0)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Determines whether name ends in script extension.</summary>
    internal static bool IsScript(string name) => name.EndsWith(Extension, StringComparison.OrdinalIgnoreCase);

    /// <summary>Determines whether name ends in patch extension.</summary>
    internal static bool IsPatch(string name) => name.EndsWith(PatchExtension, StringComparison.OrdinalIgnoreCase);

    /// <summary>Gets script key of requested path.</summary>
    /// <returns>File name without folders, or <see langword="null"/> when request is no plain script name.</returns>
    internal static string FromRequest(string path)
    {
        // Extension first: every other file request returns here without allocation.
        if (string.IsNullOrEmpty(path) || !IsScript(path!))
        {
            return null;
        }

        string name = LastSegment(path);
        return name.Length > Extension.Length && IsPlainName(name) ? name : null;
    }

    /// <summary>Gets part of path after last <c>\</c> or <c>/</c>.</summary>
    /// <remarks>Same reason as <see cref="IsPlainName"/>: no <see cref="Path.GetFileName(string)"/>.</remarks>
    internal static string LastSegment(string path) => path.Substring(path.LastIndexOfAny(_separators) + 1);
}
