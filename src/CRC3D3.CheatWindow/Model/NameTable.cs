using System.Text;

namespace CRC3D3.CheatWindow.Model;

/// <summary>Japanese to English names from XUnity text translation lines, and window display text.</summary>
/// <remarks>
/// Line format <c>ja=en</c>; <c>\=</c> is equals sign inside key or value.
/// Comments (<c>//</c>), regex lines (<c>r:</c>, <c>sr:</c>) and empty values are skipped. Last row of key wins, as in XUnity.
/// </remarks>
internal static class NameTable
{
    /// <summary>Parses translation lines.</summary>
    public static Dictionary<string, string> Parse(IEnumerable<string> lines)
    {
        var table = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string line in lines)
        {
            if (line.Length == 0 || line.StartsWith("//", StringComparison.Ordinal) || line.StartsWith("r:", StringComparison.Ordinal)
                || line.StartsWith("sr:", StringComparison.Ordinal))
            {
                continue;
            }

            int split = SeparatorIndex(line);
            if (split <= 0) continue;

            string value = Unescape(line.Substring(split + 1));
            if (value.Length > 0) table[Unescape(line.Substring(0, split))] = value;
        }

        return table;
    }

    /// <summary>Gets window text: "English (Japanese)" if table has English, else Japanese.</summary>
    public static string Display(IReadOnlyDictionary<string, string> table, string japanese) =>
        japanese != null && table.TryGetValue(japanese, out string english) && english.Length > 0 ? $"{english} ({japanese})" : japanese;

    /// <summary>Gets index of first equals sign without backslash before it; -1 if none.</summary>
    private static int SeparatorIndex(string line)
    {
        for (int i = 0; i < line.Length; i++)
        {
            if (line[i] == '\\')
            {
                i++;
                continue;
            }

            if (line[i] == '=') return i;
        }

        return -1;
    }

    private static string Unescape(string text)
    {
        if (text.IndexOf('\\') < 0) return text;

        var result = new StringBuilder(text.Length);
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] != '\\' || i + 1 >= text.Length)
            {
                result.Append(text[i]);
                continue;
            }

            char next = text[++i];
            result.Append(next == 'n' ? '\n' : next);
        }

        return result.ToString();
    }
}
