using System.Runtime.CompilerServices;
using TMPro;

namespace CRC3D3.TextFit;

/// <summary>Shrinks TMP text until it fits a line count of its prefab font size.</summary>
/// <remarks>
/// <para>Limit is height of <c>maxLines</c> lines at prefab size, so smaller text may use more lines in same space.
/// Text that fits at prefab size keeps it.</para>
/// <para>Smallest size is <see cref="TMP_Text.fontSizeMin"/> of prefab (TMP auto-size minimum, 18 in all CRC3D3 boxes).
/// TMP auto-size cannot do this: it fits rect, and rect of some boxes is one line high while text overflows below it on purpose.</para>
/// </remarks>
internal static class LineFit
{
    private const float Step = 1f;

    /// <remarks>Rounding margin of TMP preferred height, px.</remarks>
    private const float Slack = 0.5f;

    /// <remarks>Prefab size per component: CRC3D3 reuses box objects, and each fill starts again from prefab size.</remarks>
    private static readonly ConditionalWeakTable<TMP_Text, StrongBox<float>> _baseSizes = new();

    /// <summary>Gets prefab font size of text, stored at first call.</summary>
    internal static float BaseSize(TMP_Text text) => _baseSizes.GetValue(text, t => new StrongBox<float>(t.fontSize)).Value;

    /// <summary>Fits text to line limit.</summary>
    /// <param name="text">Filled box text.</param>
    /// <param name="maxLines">Line count of box at prefab size.</param>
    /// <returns><see langword="true"/> if text fits; otherwise, <see langword="false"/> (size stays smallest, text overflows as before).</returns>
    internal static bool Fit(TMP_Text text, int maxLines)
    {
        float baseSize = BaseSize(text);
        text.fontSize = baseSize;
        string value = text.text;
        if (string.IsNullOrEmpty(value))
        {
            return true;
        }

        float width = text.rectTransform.rect.width;
        float limit = text.GetPreferredValues(Probe(maxLines), width, 0f).y + Slack;
        if (text.GetPreferredValues(value, width, 0f).y <= limit)
        {
            return true;
        }

        float min = Math.Min(text.fontSizeMin, baseSize);
        for (float size = baseSize - Step; size > min; size -= Step)
        {
            text.fontSize = size;
            if (text.GetPreferredValues(value, width, 0f).y <= limit)
            {
                return true;
            }
        }

        text.fontSize = min;
        return text.GetPreferredValues(value, width, 0f).y <= limit;
    }

    /// <summary>Sets prefab font size again, if plugin changed it.</summary>
    internal static void Restore(TMP_Text text)
    {
        if (_baseSizes.TryGetValue(text, out StrongBox<float> box))
        {
            text.fontSize = box.Value;
        }
    }

    private static string Probe(int lines) => string.Join("\n", Enumerable.Repeat("A", lines));
}
