namespace CRC3D3.EscMenu.Layout;

/// <summary>Entry of Esc menu main list: plugin row or group row.</summary>
internal readonly struct MainEntry
{
    /// <summary>Initializes entry.</summary>
    /// <param name="label">Row text; group name for group row.</param>
    /// <param name="group">Group name of group row; <see langword="null"/> for plugin row.</param>
    /// <param name="rowIndex">Index of plugin row in read list; -1 for group row.</param>
    public MainEntry(string label, string group, int rowIndex)
    {
        Label = label;
        Group = group;
        RowIndex = rowIndex;
    }

    /// <summary>Gets row text; group name for group row.</summary>
    public string Label { get; }

    /// <summary>Gets group name of group row; <see langword="null"/> for plugin row.</summary>
    public string Group { get; }

    /// <summary>Gets index of plugin row in read list; -1 for group row.</summary>
    public int RowIndex { get; }
}
