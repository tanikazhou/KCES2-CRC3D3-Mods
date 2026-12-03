namespace CRC3D3.CheatWindow.Model;

/// <summary>One item of inventory list.</summary>
internal sealed class ItemRow
{
    /// <summary>Initializes a new instance of the <see cref="ItemRow"/> class.</summary>
    public ItemRow(int id, string name)
    {
        Id = id;
        Name = name ?? string.Empty;
        IdText = id.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>Item id of CRC3D3 table.</summary>
    public int Id { get; }

    /// <summary>Item name.</summary>
    public string Name { get; }

    /// <summary>Id as text, made once for search.</summary>
    public string IdText { get; }
}
