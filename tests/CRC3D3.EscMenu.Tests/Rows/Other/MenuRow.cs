namespace CRC3D3.EscMenu.Tests.Rows.Other;

// Tests set only fields they need; reader reads all by reflection.
#pragma warning disable CS0649

/// <summary>Older row class: only label and action, other fields missing.</summary>
internal sealed class MenuRow
{
    public string Label;
    public Action Run;
}
