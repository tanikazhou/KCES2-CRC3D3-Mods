using System.Text;

namespace CRC3D3.CustomScripts.Tests;

/// <summary>Script and patch bytes for tests.</summary>
internal static class TestText
{
    private static readonly byte[] _bom = [0xEF, 0xBB, 0xBF];

    /// <summary>Joins lines with CRLF, with CRLF after last line.</summary>
    internal static byte[] Crlf(bool bom, params string[] lines) => Join(bom, "\r\n", lines);

    /// <summary>Joins lines with LF, with LF after last line.</summary>
    internal static byte[] Lf(params string[] lines) => Join(false, "\n", lines);

    /// <summary>Patch text: lines joined with LF, UTF-8 without BOM.</summary>
    internal static byte[] Patch(params string[] lines) => Join(false, "\n", lines);

    private static byte[] Join(bool bom, string end, string[] lines)
    {
        byte[] text = Encoding.UTF8.GetBytes(string.Concat(lines.Select(l => l + end)));
        return bom ? [.. _bom, .. text] : text;
    }
}
