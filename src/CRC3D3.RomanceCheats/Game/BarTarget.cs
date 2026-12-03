namespace CRC3D3.RomanceCheats.Game;

/// <summary>Romance value behind one bar: silent write at click place, value text for log.</summary>
internal sealed class BarTarget
{
    /// <summary>Initializes a new instance of the <see cref="BarTarget"/> class.</summary>
    /// <param name="name">Name in log.</param>
    /// <param name="text">Gets value text; <see langword="null"/> without romance session.</param>
    /// <param name="write">Writes value at click place 0..1; no log, refreshes CRC3D3 panels only if shown value changes.</param>
    public BarTarget(string name, Func<string> text, Action<float> write)
    {
        Name = name;
        Text = text;
        Write = write;
    }

    /// <summary>Gets name in log.</summary>
    public string Name { get; }

    /// <summary>Gets value text reader; it returns <see langword="null"/> without romance session.</summary>
    public Func<string> Text { get; }

    /// <summary>Gets silent writer of value at click place 0..1.</summary>
    public Action<float> Write { get; }
}
