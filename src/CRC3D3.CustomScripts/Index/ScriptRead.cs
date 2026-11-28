using CRC3D3.CustomScripts.Patching;

namespace CRC3D3.CustomScripts.Index;

/// <summary>Result of script read.</summary>
internal sealed class ScriptRead
{
    internal ScriptRead(byte[] data, ScriptEntry entry, string error, PatchedScript patched)
    {
        Data = data;
        Entry = entry;
        Error = error;
        Patched = patched;
    }

    /// <summary>Result when no mod serves key.</summary>
    internal static ScriptRead NotServed { get; } = new(null, null, null, null);

    /// <summary>File bytes as on disk or patched, or <see langword="null"/> when not served or not read.</summary>
    internal byte[] Data { get; }

    /// <summary>Served file or copy under patches, or <see langword="null"/> when no mod file is used.</summary>
    internal ScriptEntry Entry { get; }

    /// <summary>Read error message, or <see langword="null"/> when read worked or nothing was read.</summary>
    internal string Error { get; }

    /// <summary>Patched script, or <see langword="null"/> when no patch applied.</summary>
    internal PatchedScript Patched { get; }
}
