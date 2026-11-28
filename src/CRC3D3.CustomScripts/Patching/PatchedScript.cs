using CRC3D3.CustomScripts.Index;

namespace CRC3D3.CustomScripts.Patching;

/// <summary>Script after its applied patch sections.</summary>
internal sealed class PatchedScript
{
    internal PatchedScript(byte[] data, int patchCount, ScriptEntry copy)
    {
        Data = data;
        PatchCount = patchCount;
        Copy = copy;
    }

    internal byte[] Data { get; }

    /// <summary>Number of applied sections.</summary>
    internal int PatchCount { get; }

    /// <summary>Copy that serves as base, or <see langword="null"/> for game file.</summary>
    internal ScriptEntry Copy { get; }
}
