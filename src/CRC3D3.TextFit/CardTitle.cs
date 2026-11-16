using CRC.UI;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace CRC3D3.TextFit;

/// <summary>Shrinks reception card titles that are wider than their card.</summary>
/// <remarks>
/// <para>Title is a ticker: two copies side by side in masked <c>Band</c>; <c>ReceptionItemsButton.ProcessInput</c> scrolls them,
/// but CRC3D3 never makes a card an active input layer, so title stands still and is cut at card edge.
/// <c>TitleScroll</c> sets copy width from source string length (31 px per character + 3), so longer text also runs under second copy.</para>
/// <para>Fit: font size so first copy fits visible band width, then both copies as wide as visible band or text + 3-character gap,
/// so second copy starts past card edge.</para>
/// <para>Quest list sets card size in layout pass after <c>TitleScroll</c>, so <see cref="BandWatcher"/> fits again on band size change.</para>
/// </remarks>
internal static class CardTitle
{
    /// <summary>Card titles of reception menu and quest list.</summary>
    internal static readonly Box Box = new("Reception", "CardTitle", "card width",
        "Shrinks card titles that are wider than the card. Off: longer titles are cut at the card edge.");

    /// <remarks>Free space at right card edge, text units.</remarks>
    private const float Margin = 8f;

    /// <remarks>Gap between copies in characters, as in CRC3D3 width formula.</remarks>
    private const float GapCharacters = 3f;

    private const float Step = 1f;

    private static readonly AccessTools.FieldRef<ReceptionItemsButton, RectTransform> _text1 =
        AccessTools.FieldRefAccess<ReceptionItemsButton, RectTransform>("m_text1");

    private static readonly AccessTools.FieldRef<ReceptionItemsButton, RectTransform> _text2 =
        AccessTools.FieldRefAccess<ReceptionItemsButton, RectTransform>("m_text2");

    private static readonly AccessTools.FieldRef<ReceptionItemsButton, GameObject> _scrollArea =
        AccessTools.FieldRefAccess<ReceptionItemsButton, GameObject>("m_scrollArea");

    /// <summary>Fits title of card.</summary>
    internal static void Apply(ReceptionItemsButton button)
    {
        RectTransform r1 = _text1(button);
        RectTransform r2 = _text2(button);
        GameObject area = _scrollArea(button);
        if (r1 == null || r2 == null || area == null)
        {
            return;
        }

        TMP_Text t1 = r1.GetComponent<TMP_Text>();
        TMP_Text t2 = r2.GetComponent<TMP_Text>();
        if (t1 == null || t2 == null || string.IsNullOrEmpty(t1.text))
        {
            return;
        }

        var band = (RectTransform)area.transform;
        Box.Apply(t1, () => Fit(button, band, r1, r2, t1, t2), () =>
        {
            LineFit.Restore(t1);
            LineFit.Restore(t2);
        });
    }

    private static bool Fit(ReceptionItemsButton button, RectTransform band, RectTransform r1, RectTransform r2, TMP_Text t1, TMP_Text t2)
    {
        if (!band.TryGetComponent(out BandWatcher watcher))
        {
            watcher = band.gameObject.AddComponent<BandWatcher>();
        }

        watcher.Button = button;

        float baseSize = LineFit.BaseSize(t1);
        LineFit.BaseSize(t2);
        float available = (band.rect.width / r1.localScale.x) - Margin;
        if (available <= 0f)
        {
            return true;
        }

        t1.fontSize = baseSize;
        float width = t1.GetPreferredValues(t1.text).x;
        if (width > available)
        {
            float min = Math.Min(t1.fontSizeMin, baseSize);
            float size = Math.Max(min, (float)Math.Floor(baseSize * available / width));
            t1.fontSize = size;
            width = t1.GetPreferredValues(t1.text).x;
            while (width > available && size - Step >= min)
            {
                size -= Step;
                t1.fontSize = size;
                width = t1.GetPreferredValues(t1.text).x;
            }
        }

        t2.fontSize = t1.fontSize;
        float copyWidth = Math.Max(width, available) + (GapCharacters * t1.fontSize);
        r1.sizeDelta = new Vector2(copyWidth, r1.sizeDelta.y);
        r2.sizeDelta = new Vector2(copyWidth, r2.sizeDelta.y);
        return width <= available;
    }

    /// <summary>Fits card title again when band size changes.</summary>
    /// <remarks>Fit changes only children of band, so it does not fire this again.</remarks>
    internal sealed class BandWatcher : MonoBehaviour
    {
        /// <summary>Card of band.</summary>
        internal ReceptionItemsButton Button;

        private void OnRectTransformDimensionsChange()
        {
            if (Button != null)
            {
                Apply(Button);
            }
        }
    }
}
