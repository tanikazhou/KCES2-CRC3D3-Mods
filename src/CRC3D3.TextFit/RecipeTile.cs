using HarmonyLib;
using TMPro;
using UnityEngine;

namespace CRC3D3.TextFit;

/// <summary>Shrinks recipe tile names that are wider than their tile.</summary>
/// <remarks>
/// <para>Name is one line whose rect width follows the text (ContentSizeFitter) inside a masked panel.
/// <c>CookingRecipeText</c> scrolls it while pointer is on tile, from text and panel widths that <c>Start</c> measures once,
/// and CRC3D3 picks the scrolling tile by source name length. A longer translated name is cut at rest.</para>
/// <para>Fit: font size so name fits panel width from its start position, down to prefab minimum.
/// Then stored text width and scroll end are set again, so the hover scroll matches the shown name.</para>
/// </remarks>
internal static class RecipeTile
{
    /// <summary>Recipe tile names of cooking recipe list.</summary>
    internal static readonly Box Box = new("Cooking", "RecipeTileName", "tile width",
        "Shrinks recipe names that are wider than their tile. Off: a long name is cut at the tile edge until the pointer is on it.");

    /// <remarks>Free space at right panel edge, px.</remarks>
    private const float Margin = 6f;

    private const float Step = 1f;

    private static readonly AccessTools.FieldRef<CookingRecipeText, TMP_Text> _text =
        AccessTools.FieldRefAccess<CookingRecipeText, TMP_Text>("m_textMove");

    private static readonly AccessTools.FieldRef<CookingRecipeText, RectTransform> _textRect =
        AccessTools.FieldRefAccess<CookingRecipeText, RectTransform>("m_textRectTransform");

    private static readonly AccessTools.FieldRef<CookingRecipeText, RectTransform> _panel =
        AccessTools.FieldRefAccess<CookingRecipeText, RectTransform>("m_parentRectTransform");

    private static readonly AccessTools.FieldRef<CookingRecipeText, float> _textWidth =
        AccessTools.FieldRefAccess<CookingRecipeText, float>("m_textWidth");

    private static readonly AccessTools.FieldRef<CookingRecipeText, float> _finishLine =
        AccessTools.FieldRefAccess<CookingRecipeText, float>("m_finishLineValue");

    private static readonly AccessTools.FieldRef<CookingRecipeText, Vector3> _start =
        AccessTools.FieldRefAccess<CookingRecipeText, Vector3>("m_startPosition");

    private static readonly AccessTools.FieldRef<CookingRecipeText, float> _finishAdd =
        AccessTools.FieldRefAccess<CookingRecipeText, float>("m_scrollFinishLineAddValue");

    /// <summary>Fits name of tile.</summary>
    internal static void Apply(CookingRecipeText tile)
    {
        TMP_Text text = _text(tile);
        RectTransform rect = _textRect(tile);
        RectTransform panel = _panel(tile);
        if (text == null || rect == null || panel == null)
        {
            return;
        }

        Box.Apply(text, () => Fit(tile, text, rect, panel), () =>
        {
            LineFit.Restore(text);
            Remeasure(tile, text, rect);
        });
    }

    private static bool Fit(CookingRecipeText tile, TMP_Text text, RectTransform rect, RectTransform panel)
    {
        float baseSize = LineFit.BaseSize(text);
        text.fontSize = baseSize;
        float available = panel.rect.width - rect.anchoredPosition.x - Margin;
        bool fits = true;
        if (!string.IsNullOrEmpty(text.text) && available > 0f)
        {
            float min = Math.Min(text.fontSizeMin, baseSize);
            float width = text.GetPreferredValues(text.text).x;
            for (float size = baseSize - Step; width > available && size >= min; size -= Step)
            {
                text.fontSize = size;
                width = text.GetPreferredValues(text.text).x;
            }

            fits = width <= available;
        }

        Remeasure(tile, text, rect);
        return fits;
    }

    /// <remarks>Sets width and scroll end that <c>Start</c> stored, from the shown text; no change before <c>Start</c> ran.</remarks>
    private static void Remeasure(CookingRecipeText tile, TMP_Text text, RectTransform rect)
    {
        if (_textWidth(tile) <= 0f)
        {
            return;
        }

        float width = text.GetPreferredValues(text.text).x;
        rect.sizeDelta = new Vector2(width, rect.sizeDelta.y);
        _textWidth(tile) = width;
        _finishLine(tile) = width + _start(tile).x + _finishAdd(tile);
    }
}
