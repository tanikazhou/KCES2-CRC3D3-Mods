using System.Globalization;
using System.Text.RegularExpressions;

namespace CRC3D3.CheatWindow.Model;

/// <summary>Cap of bond level requirements in CRC3D3 conditions.</summary>
/// <remarks>Two condition forms: field event scripts (<c>GetMaidStatus('maid:0', '絆:レベル') &gt;= N</c>) and romance location tokens (<c>絆レベル|N</c>).</remarks>
internal static class BondCap
{
    private static readonly Regex _script = new(@"(絆:レベル'\)\s*>=\s*)(\d+)", RegexOptions.CultureInvariant);
    private static readonly Regex _token = new(@"^(絆レベル\|)(\d+)$", RegexOptions.CultureInvariant);

    /// <summary>Gets script with each bond requirement above <paramref name="max"/> lowered to it.</summary>
    /// <returns>Same instance if nothing changed; <see langword="null"/> for <see langword="null"/>.</returns>
    public static string CapScript(string script, int max) => script == null ? null : Cap(_script, script, max);

    /// <summary>Gets location condition token with bond requirement above <paramref name="max"/> lowered to it.</summary>
    /// <returns>Same instance if nothing changed.</returns>
    public static string CapToken(string token, int max) => token == null ? null : Cap(_token, token, max);

    private static string Cap(Regex pattern, string text, int max)
    {
        string result = pattern.Replace(text, m => int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture) > max
            ? m.Groups[1].Value + max.ToString(CultureInfo.InvariantCulture)
            : m.Value);
        return result == text ? text : result;
    }
}
