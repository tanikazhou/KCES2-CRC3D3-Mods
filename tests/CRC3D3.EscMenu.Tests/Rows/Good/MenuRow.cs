namespace CRC3D3.EscMenu.Tests.Rows.Good;

// Tests set only fields they need; reader reads all by reflection.
#pragma warning disable CS0649

/// <summary>Copy of row class as another plugin compiles it: same name and fields, other type.</summary>
internal sealed class MenuRow
{
    public string Label;
    public string Group;
    public int Order;
    public bool Active = true;
    public bool Failed;
    public bool KeepOpen;
    public Action Run;
}
