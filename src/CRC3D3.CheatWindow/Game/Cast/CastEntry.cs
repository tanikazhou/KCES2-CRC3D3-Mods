namespace CRC3D3.CheatWindow.Game.Cast;

/// <summary>One cast member in window list.</summary>
internal sealed class CastEntry
{
    /// <summary>Initializes a new instance of the <see cref="CastEntry"/> class.</summary>
    public CastEntry(string guid, string name, bool isMainHeroine)
    {
        Guid = guid;
        Name = name;
        IsMainHeroine = isMainHeroine;
    }

    /// <summary>Status GUID.</summary>
    public string Guid { get; }

    /// <summary>Full name.</summary>
    public string Name { get; }

    /// <summary>Indicates whether cast member is one of four main heroines.</summary>
    public bool IsMainHeroine { get; }
}
