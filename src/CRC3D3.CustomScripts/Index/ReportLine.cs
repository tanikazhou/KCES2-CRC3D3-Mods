namespace CRC3D3.CustomScripts.Index;

/// <summary>Log line of scan report.</summary>
internal sealed class ReportLine
{
    internal ReportLine(ReportLevel level, string text)
    {
        Level = level;
        Text = text;
    }

    internal ReportLevel Level { get; }

    internal string Text { get; }
}
