namespace CRC3D3.EscMenu.Discovery;

/// <summary>Values of one menu row at one read.</summary>
internal readonly struct RowState
{
    /// <summary>Initializes values of one read.</summary>
    /// <param name="label">Row text.</param>
    /// <param name="group">Group name; <see langword="null"/> = top-level row.</param>
    /// <param name="order">Sort key, lowest first.</param>
    /// <param name="shown">Row shows now.</param>
    /// <param name="keepOpen">Menu stays open while row runs.</param>
    public RowState(string label, string group, int order, bool shown, bool keepOpen)
    {
        Label = label;
        Group = group;
        Order = order;
        Shown = shown;
        KeepOpen = keepOpen;
    }

    /// <summary>Gets row text.</summary>
    public string Label { get; }

    /// <summary>Gets group name; <see langword="null"/> = top-level row.</summary>
    public string Group { get; }

    /// <summary>Gets sort key, lowest first.</summary>
    public int Order { get; }

    /// <summary>Gets a value indicating whether row shows now: active, not failed, not broken, with label and action.</summary>
    public bool Shown { get; }

    /// <summary>Gets a value indicating whether menu stays open while row runs.</summary>
    public bool KeepOpen { get; }
}
