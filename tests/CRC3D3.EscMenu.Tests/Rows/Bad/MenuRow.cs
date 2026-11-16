namespace CRC3D3.EscMenu.Tests.Rows.Bad;

// Tests set only fields they need; reader reads all by reflection.
#pragma warning disable CS0649

/// <summary>Row class with right name but wrong field type.</summary>
internal sealed class MenuRow
{
    public string Label;
    public string Order;
    public Action Run;
}
