using System.Globalization;

namespace CRC3D3.CheatWindow.Model;

/// <summary>Whole number text of window fields: parse with range check, format with group separators.</summary>
internal static class NumberText
{
    private const string NotWhole = "not a whole number";

    /// <summary>Tries to parse field text; commas and spaces are group separators.</summary>
    /// <param name="text">Field text.</param>
    /// <param name="min">Lowest allowed value.</param>
    /// <param name="max">Highest allowed value.</param>
    /// <param name="value">Parsed value; 0 if parse fails.</param>
    /// <param name="reason">Why parse failed, for window and log; <see langword="null"/> on success.</param>
    /// <returns><see langword="true"/> if text is whole number in range.</returns>
    public static bool TryParse(string text, long min, long max, out long value, out string reason)
    {
        value = 0;
        reason = null;
        string digits = (text ?? string.Empty).Replace(",", string.Empty).Replace(" ", string.Empty);
        bool negative = digits.StartsWith("-", StringComparison.Ordinal);
        if (negative) digits = digits.Substring(1);

        if (digits.Length == 0 || !IsAllDigits(digits))
        {
            reason = NotWhole;
            return false;
        }

        if (negative)
        {
            reason = $"below {Format(min)}";
            return false;
        }

        if (!long.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out long parsed) || parsed > max)
        {
            reason = $"above {Format(max)}";
            return false;
        }

        if (parsed < min)
        {
            reason = $"below {Format(min)}";
            return false;
        }

        value = parsed;
        return true;
    }

    /// <summary>Formats value with comma group separators.</summary>
    public static string Format(long value) => value.ToString("#,0", CultureInfo.InvariantCulture);

    private static bool IsAllDigits(string text)
    {
        foreach (char c in text)
        {
            if (c is < '0' or > '9') return false;
        }

        return true;
    }
}
