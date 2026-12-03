namespace CRC3D3.CheatWindow.Game.Cast;

/// <summary>Values of one cast member read at one moment.</summary>
internal sealed class CastSnapshot
{
    /// <summary>Full name.</summary>
    public string Name { get; set; }

    /// <summary>Indicates whether cast member dates player.</summary>
    public bool IsDating { get; set; }

    /// <summary>Bond level.</summary>
    public LevelValue Bond { get; set; }

    /// <summary>Today's bond EXP that day end adds.</summary>
    public long BondToday { get; set; }

    /// <summary>Heroine class level; <see langword="null"/> if cast member has no class.</summary>
    public LevelValue HeroineLevel { get; set; }
}
