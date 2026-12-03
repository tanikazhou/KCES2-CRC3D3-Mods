namespace CRC3D3.CheatWindow.Game.Cast;

/// <summary>Level, EXP inside level and level span of one level system.</summary>
internal sealed class LevelValue
{
    /// <summary>Initializes a new instance of the <see cref="LevelValue"/> class.</summary>
    public LevelValue(int level, long exp, long span, int maxLevel)
    {
        Level = level;
        Exp = exp;
        Span = span;
        MaxLevel = maxLevel;
    }

    /// <summary>Level.</summary>
    public int Level { get; }

    /// <summary>EXP inside level.</summary>
    public long Exp { get; }

    /// <summary>EXP from level start to next level; 0 at max level.</summary>
    public long Span { get; }

    /// <summary>Max level.</summary>
    public int MaxLevel { get; }

    /// <summary>Log and window text, for example "Lv4 42 / 200".</summary>
    public string Text => Level >= MaxLevel ? $"Lv{Level} (max)" : $"Lv{Level} {Exp} / {Span}";
}
