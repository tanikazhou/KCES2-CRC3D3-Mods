namespace CRC3D3.CheatWindow.Model;

/// <summary>Log text of one value write.</summary>
internal static class ChangeLine
{
    /// <summary>Gets log line for one write.</summary>
    /// <param name="target">Value name, with cast member name where one applies.</param>
    /// <param name="before">Value text before write.</param>
    /// <param name="after">Value text read back after write; <see langword="null"/> if write was refused.</param>
    public static string For(string target, string before, string after) =>
        after == null ? $"{target} not set: {before}"
        : before == after ? $"{target} unchanged: {after}"
        : $"{target} set: {before} -> {after}";
}
