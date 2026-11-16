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
    /// <param name="minSize">Smallest font size, pt; 0 = prefab <see cref="TMP_Text.fontSizeMin"/>.</param>
    /// <returns><see langword="true"/> if text fits; otherwise, <see langword="false"/> (size stays smallest, text overflows as before).</returns>
    internal static bool Fit(TMP_Text text, int maxLines, float minSize = 0f)
    {
        float baseSize = BaseSize(text);
        text.fontSize = baseSize;
        float width = text.rectTransform.rect.width;
        return FitTo(text, text.GetPreferredValues(Probe(maxLines), width, 0f).y, minSize);
    }

    /// <summary>Fits text to height of its rect.</summary>
    /// <param name="text">Filled box text.</param>
    /// <param name="minSize">Smallest font size, pt; 0 = prefab <see cref="TMP_Text.fontSizeMin"/>.</param>
    /// <returns><see langword="true"/> if text fits; otherwise, <see langword="false"/> (size stays smallest).</returns>
    /// <remarks>For boxes whose rect is the visible area, e.g. overflow mode Truncate.</remarks>
    internal static bool FitHeight(TMP_Text text, float minSize = 0f)
    {
        text.fontSize = BaseSize(text);
        return FitTo(text, text.rectTransform.rect.height, minSize);
    }

    /// <summary>Sets prefab font size again, if plugin changed it.</summary>
    internal static void Restore(TMP_Text text)
    {
        if (_baseSizes.TryGetValue(text, out StrongBox<float> box))
        {
            text.fontSize = box.Value;
        }
    }

    /// <remarks>Starts at prefab size, set by caller; steps down until preferred height fits limit.</remarks>
    private static bool FitTo(TMP_Text text, float limit, float minSize)
    {
        string value = text.text;
        if (string.IsNullOrEmpty(value))
        {
            return true;
        }

        float baseSize = text.fontSize;
        float width = text.rectTransform.rect.width;
        limit += Slack;
        if (text.GetPreferredValues(value, width, 0f).y <= limit)
        {
            return true;
        }

        float min = Math.Min(minSize > 0f ? minSize : text.fontSizeMin, baseSize);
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

    private static string Probe(int lines) => string.Join("\n", Enumerable.Repeat("A", lines));
}
