using System.Text;

namespace CRC3D3.CustomScripts.Patching;

/// <summary>Script as lines, each with own line end.</summary>
/// <remarks>BOM and line ends are kept, so unchanged lines give same bytes again.</remarks>
internal sealed class ScriptText
{
    private static readonly UTF8Encoding _utf8 = new(false, true);
    private static readonly byte[] _bom = [0xEF, 0xBB, 0xBF];

    internal ScriptText(bool bom, IReadOnlyList<string> lines, IReadOnlyList<string> ends)
    {
        Bom = bom;
        Lines = lines;
        Ends = ends;
        FirstEnd = ends.FirstOrDefault(static e => e.Length > 0) ?? "\r\n";
    }

    internal bool Bom { get; }

    /// <summary>Lines without line ends.</summary>
    internal IReadOnlyList<string> Lines { get; }

    /// <summary>Line end of each line: CRLF, LF, or empty for last line without line end.</summary>
    internal IReadOnlyList<string> Ends { get; }

    /// <summary>First line end of text; CRLF when text has none.</summary>
    internal string FirstEnd { get; }

    /// <summary>Splits UTF-8 bytes into lines.</summary>
    /// <remarks>Final line end ends last line: no empty line follows it.</remarks>
    /// <exception cref="DecoderFallbackException"><paramref name="data"/> is not valid UTF-8.</exception>
    internal static ScriptText Parse(byte[] data)
    {
        bool bom = data.Length >= 3 && data[0] == _bom[0] && data[1] == _bom[1] && data[2] == _bom[2];
        int skip = bom ? 3 : 0;
        string text = _utf8.GetString(data, skip, data.Length - skip);

        var lines = new List<string>();
        var ends = new List<string>();
        int start = 0;
        while (start < text.Length)
        {
            int lf = text.IndexOf('\n', start);
            if (lf < 0)
            {
                lines.Add(text.Substring(start));
                ends.Add("");
                break;
            }

            bool cr = lf > start && text[lf - 1] == '\r';
            lines.Add(text.Substring(start, (cr ? lf - 1 : lf) - start));
            ends.Add(cr ? "\r\n" : "\n");
            start = lf + 1;
        }

        return new ScriptText(bom, lines, ends);
    }

    /// <summary>Joins lines and line ends to UTF-8 bytes, with BOM when <see cref="Bom"/> is set.</summary>
    internal byte[] ToBytes()
    {
        var builder = new StringBuilder();
        for (int i = 0; i < Lines.Count; i++)
        {
            builder.Append(Lines[i]).Append(Ends[i]);
        }

        byte[] text = _utf8.GetBytes(builder.ToString());
        return Bom ? [.. _bom, .. text] : text;
    }
}
