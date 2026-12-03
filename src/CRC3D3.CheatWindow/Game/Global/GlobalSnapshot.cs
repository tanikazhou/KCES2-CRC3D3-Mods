namespace CRC3D3.CheatWindow.Game.Global;

/// <summary>Global values read at one moment.</summary>
internal sealed class GlobalSnapshot
{
    /// <summary>EC.</summary>
    public long Credits { get; set; }

    /// <summary>Prize points.</summary>
    public long PrizePoints { get; set; }

    /// <summary>Action Points.</summary>
    public int ActionPoints { get; set; }

    /// <summary>Action Points max.</summary>
    public int MaxActionPoints { get; set; }

    /// <summary>Skill points.</summary>
    public int SkillPoints { get; set; }

    /// <summary>Influence.</summary>
    public int Influence { get; set; }

    /// <summary>Hot town visitors.</summary>
    public int Hot { get; set; }

    /// <summary>Relax town visitors.</summary>
    public int Relax { get; set; }

    /// <summary>Romantic town visitors.</summary>
    public int Romantic { get; set; }

    /// <summary>Erotic town visitors.</summary>
    public int Erotic { get; set; }
}
