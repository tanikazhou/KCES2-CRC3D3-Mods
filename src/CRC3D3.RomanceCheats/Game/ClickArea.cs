using CRC3D3.RomanceCheats.Model;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CRC3D3.RomanceCheats.Game;

/// <summary>Transparent click area over CRC3D3 bar or text; bar areas also follow left mouse drag.</summary>
/// <remarks>
/// <para>Raycast target takes pointer, so CRC3D3 controls under it get no click. Mouse Control mode reacts only to pointer over its own area,
/// so areas do not trigger it.
/// Area can be taller than target (thin bars); click place is measured over target rect.</para>
/// <para>Acts at mouse down. uGUI sends mouse up to object of mouse down, also after drag. Drag events come per pointer move,
/// not per frame; their write delegate is made once per area. One log line per press, at mouse up.</para>
/// </remarks>
internal sealed class ClickArea : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IBeginDragHandler, IDragHandler
{
    private const string Prefix = "RomanceCheats.";

    private RectTransform _target;

    /// <summary>Step handler of click-only area; <see langword="null"/> for bar area.</summary>
    private Action<float, PointerEventData.InputButton> _clicked;

    /// <summary>Value of bar area; <see langword="null"/> for click-only area.</summary>
    private BarTarget _bar;

    private Action _writePending;
    private float _pending;

    /// <summary>Value text at mouse down; <see langword="null"/> while no press runs.</summary>
    private string _pressStart;

    private bool _pressed;
    private bool _moved;

    /// <summary>Adds bar area that sets value at left mouse down and while left mouse drags.</summary>
    /// <param name="target">CRC3D3 bar.</param>
    /// <param name="name">Area name, without prefix.</param>
    /// <param name="below">Extra height under target, in target units.</param>
    /// <param name="above">Extra height over target, in target units.</param>
    /// <param name="bar">Value behind bar.</param>
    /// <returns>New area; <see langword="null"/> if area exists or target has no rect.</returns>
    public static ClickArea AddBar(Transform target, string name, float below, float above, BarTarget bar)
    {
        ClickArea area = Create(target, target, name, below, above);
        if (area == null) return null;

        area._bar = bar;
        area._writePending = area.WritePending;
        return area;
    }

    /// <summary>Adds click-only area.</summary>
    /// <param name="target">CRC3D3 text or heart slot.</param>
    /// <param name="name">Area name, without prefix.</param>
    /// <param name="onParent"><see langword="true"/> to add area to parent of target, over its later siblings, with rect of target.</param>
    /// <param name="clicked">Click handler: place 0..1 from left edge of target, mouse button.</param>
    /// <returns>New area; <see langword="null"/> if area exists or target has no rect.</returns>
    public static ClickArea AddClick(Transform target, string name, bool onParent, Action<float, PointerEventData.InputButton> clicked)
    {
        ClickArea area = Create(target, onParent ? target.parent : target, name, 0f, 0f);
        if (area == null) return null;

        area._clicked = clicked;
        return area;
    }

    /// <inheritdoc/>
    public void OnPointerDown(PointerEventData eventData)
    {
        if (!TryFraction(eventData, out float fraction)) return;

        if (_bar == null)
        {
            PointerEventData.InputButton button = eventData.button;
            Plugin.Guard.Run(BarTargets.Feature, () => _clicked(fraction, button));
            return;
        }

        if (eventData.button != PointerEventData.InputButton.Left) return;

        _pressed = true;
        _moved = false;
        Plugin.Guard.Run(BarTargets.Feature, () => _pressStart = _bar.Text());
        _pending = fraction;
        Plugin.Guard.Run(BarTargets.Feature, _writePending);
    }

    /// <inheritdoc/>
    public void OnBeginDrag(PointerEventData eventData) => _moved = _pressed;

    /// <inheritdoc/>
    public void OnDrag(PointerEventData eventData)
    {
        if (!_pressed || !TryFraction(eventData, out _pending)) return;

        Plugin.Guard.Run(BarTargets.Feature, _writePending);
    }

    /// <inheritdoc/>
    public void OnPointerUp(PointerEventData eventData)
    {
        if (!_pressed || eventData.button != PointerEventData.InputButton.Left) return;

        _pressed = false;
        string before = _pressStart;
        _pressStart = null;
        bool moved = _moved;
        Plugin.Guard.Run(BarTargets.Feature, () => Plugin.Log.LogInfo(ChangeLine.For(_bar.Name, before, _bar.Text(), moved)));
    }

    private static ClickArea Create(Transform target, Transform host, string name, float below, float above)
    {
        if (target is not RectTransform rect || host is not RectTransform hostRect) return null;

        string fullName = Prefix + name;
        if (hostRect.Find(fullName) != null) return null;

        var area = new GameObject(fullName, typeof(RectTransform), typeof(Image), typeof(LayoutElement), typeof(ClickArea));
        var areaRect = (RectTransform)area.transform;
        areaRect.SetParent(hostRect, false);
        if (hostRect == rect)
        {
            areaRect.anchorMin = Vector2.zero;
            areaRect.anchorMax = Vector2.one;
            areaRect.offsetMin = new Vector2(0f, -below);
            areaRect.offsetMax = new Vector2(0f, above);
        }
        else
        {
            areaRect.anchorMin = rect.anchorMin;
            areaRect.anchorMax = rect.anchorMax;
            areaRect.pivot = rect.pivot;
            areaRect.anchoredPosition = rect.anchoredPosition;
            areaRect.sizeDelta = rect.sizeDelta;
        }

        areaRect.SetAsLastSibling();
        area.GetComponent<LayoutElement>().ignoreLayout = true;
        Image image = area.GetComponent<Image>();
        image.color = Color.clear;
        image.raycastTarget = true;
        ClickArea click = area.GetComponent<ClickArea>();
        click._target = rect;
        return click;
    }

    private void WritePending() => _bar.Write(_pending);

    private bool TryFraction(PointerEventData eventData, out float fraction)
    {
        fraction = 0f;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_target, eventData.position, eventData.pressEventCamera, out Vector2 local))
        {
            return false;
        }

        Rect rect = _target.rect;
        fraction = ClickMath.Fraction(local.x, rect.xMin, rect.width);
        return true;
    }
}
