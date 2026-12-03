namespace CRC3D3.RomanceCheats.Model;

/// <summary>Log text of one bar change.</summary>
internal static class ChangeLine
{
    /// <summary>Gets log line for click or drag.</summary>
    /// <param name="name">Bar name.</param>
    /// <param name="before">Value text before; <see langword="null"/> if no session.</param>
    /// <param name="after">Value text read back after; <see langword="null"/> if no session.</param>
    /// <param name="dragged"><see langword="true"/> for drag, else click.</param>
    public static string For(string name, string before, string after, bool dragged) =>
        before == null || after == null ? $"{name} unchanged: no romance session"
        : before == after ? $"{name} unchanged: {after}"
        : $"{name} {(dragged ? "dragged" : "set")}: {before} -> {after}";
}
