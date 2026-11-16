using System.Runtime.CompilerServices;
using TMPro;
using UnityEngine;

namespace CRC3D3.TextFit;

/// <summary>Widens TMP label rect to the right until text fits one line, up to parent edge.</summary>
/// <remarks>
/// <para>For static labels with free space to their right. Left edge stays; rect grows from prefab width.
/// If text is wider than space up to parent edge, label takes that width and text shrinks to one line.</para>
/// <para>Each call starts from prefab width, position and font size, so repeated calls give same result.</para>
/// </remarks>
internal static class Widen
{
    /// <remarks>Free space kept at parent edge, px.</remarks>
    private const float Margin = 24f;

    private static readonly ConditionalWeakTable<TMP_Text, Base> _bases = new();

    /// <summary>Fits label text to one line by widening its rect to the right.</summary>
    /// <returns><see langword="true"/> if text fits; otherwise, <see langword="false"/>.</returns>
    internal static bool ToRight(TMP_Text text)
    {
        RectTransform rect = text.rectTransform;
        Base start = Restore(text);
        if (string.IsNullOrEmpty(text.text))
        {
            return true;
        }

        float need = text.GetPreferredValues(text.text, float.PositiveInfinity, float.PositiveInfinity).x + 1f;
        if (need <= start.Width)
        {
            return true;
        }

        var parent = rect.parent as RectTransform;
        float room = parent == null ? need : RoomToRight(rect, parent, start.Width);
        float width = Math.Max(start.Width, Math.Min(need, room));
        float delta = width - start.Width;
        rect.sizeDelta = new Vector2(start.SizeX + delta, rect.sizeDelta.y);
        rect.anchoredPosition = new Vector2(start.PositionX + (delta * rect.pivot.x), rect.anchoredPosition.y);
        return need <= width || LineFit.Fit(text, 1);
    }

    /// <summary>Sets prefab width, position and font size again.</summary>
    /// <returns>Prefab values.</returns>
    internal static Base Restore(TMP_Text text)
    {
        RectTransform rect = text.rectTransform;
        Base start = _bases.GetValue(text, _ => new Base(rect.rect.width, rect.sizeDelta.x, rect.anchoredPosition.x));
        rect.sizeDelta = new Vector2(start.SizeX, rect.sizeDelta.y);
        rect.anchoredPosition = new Vector2(start.PositionX, rect.anchoredPosition.y);
        LineFit.Restore(text);
        return start;
    }

    /// <remarks>Width from label's left edge to parent's right edge minus margin, in parent units (label scale 1).</remarks>
    private static float RoomToRight(RectTransform rect, RectTransform parent, float width)
    {
        Rect bounds = parent.rect;
        float left = rect.localPosition.x - (rect.pivot.x * width);
        return bounds.xMax - Margin - left;
    }

    /// <summary>Prefab values of label rect.</summary>
    internal sealed class Base
    {
        public Base(float width, float sizeX, float positionX)
        {
            Width = width;
            SizeX = sizeX;
            PositionX = positionX;
        }

        /// <summary>Rect width, px.</summary>
        public float Width { get; }

        /// <summary>Size delta x.</summary>
        public float SizeX { get; }

        /// <summary>Anchored position x.</summary>
        public float PositionX { get; }
    }
}
