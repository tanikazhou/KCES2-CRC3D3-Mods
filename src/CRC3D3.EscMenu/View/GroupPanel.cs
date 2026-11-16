using CRC3D3.EscMenu.Layout;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CRC3D3.EscMenu.View;

/// <summary>Side panel with rows of one group, right of Esc menu main list. One per menu object.</summary>
/// <remarks>
/// <para>Panel frame is clone of main frame (<c>ButtonList</c>: top cap, row list, bottom cap) with rows cloned from game row,
/// so it looks like main list with every UI skin.</para>
/// <para>Transparent full-screen blocker behind frame catches clicks, as blocker of game's character panel does,
/// so no main row runs by mistake. Click on blocker closes panel.</para>
/// <para>Group row is lit while panel is open with copy of game's own lit mark (<c>Status/Select</c>).</para>
/// </remarks>
internal sealed class GroupPanel
{
    /// <summary>Gap between main frame and panel frame, in canvas reference pixels.</summary>
    private const float PanelGap = 24f;

    private readonly MainRows _main;
    private readonly GameObject _root;
    private readonly Transform _list;
    private readonly RectTransform _bottom;
    private readonly GameObject _lit;
    private readonly PanelInputLayer _layer;
    private readonly Action<int> _onClick;
    private readonly List<GameObject> _slots = [];
    private readonly List<TextMeshProUGUI> _texts = [];
    private readonly int _fit;
    private bool _layerOn;

    private GroupPanel(MainRows main, Action<int> onClick, Action close)
    {
        _main = main;
        _onClick = onClick;
        _layer = new PanelInputLayer(close);
        _fit = main.Fit + main.GameRows;

        _root = new GameObject("EscMenuGroupPanel", typeof(RectTransform));
        _root.SetActive(false);
        _root.transform.SetParent(main.Frame.parent, false);
        Stretch((RectTransform)_root.transform);

        var blocker = new GameObject("Blocker", typeof(RectTransform), typeof(Image), typeof(Button));
        blocker.transform.SetParent(_root.transform, false);
        Stretch((RectTransform)blocker.transform);
        blocker.GetComponent<Image>().color = Color.clear;
        Button button = blocker.GetComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(() => close());

        GameObject frame = Object.Instantiate(main.Frame.gameObject, _root.transform, false);
        frame.name = "Frame";
        var frameRect = (RectTransform)frame.transform;
        frameRect.anchoredPosition += new Vector2(((RectTransform)main.Frame).rect.width + PanelGap, 0f);
        _list = MainRows.Find(frame.transform, "List");
        _bottom = (RectTransform)MainRows.Find(frame.transform, "Bottom");
        for (int i = _list.childCount - 1; i >= 0; i--) Object.DestroyImmediate(_list.GetChild(i).gameObject);

        if (main.LitTemplate != null)
        {
            _lit = Object.Instantiate(main.LitTemplate.gameObject);
            _lit.name = "EscMenuGroupLit";
            _lit.SetActive(false);
        }
    }

    /// <summary>Gets name of open group; <see langword="null"/> while panel is closed.</summary>
    public string OpenGroup { get; private set; }

    /// <summary>Makes panel for menu object of main rows.</summary>
    /// <param name="main">Main rows of same menu object.</param>
    /// <param name="onClick">Click handler; gets index of row in shown panel list.</param>
    /// <param name="close">Closes panel (Esc, right click, click outside panel).</param>
    /// <returns>Panel, closed.</returns>
    /// <exception cref="InvalidOperationException">Menu part not found.</exception>
    public static GroupPanel Create(MainRows main, Action<int> onClick, Action close) => new(main, onClick, close);

    /// <summary>Opens panel with rows of group.</summary>
    /// <param name="group">Group name.</param>
    /// <param name="labels">Row texts in show order.</param>
    /// <param name="groupRow">Main row of group, lit while panel is open.</param>
    /// <returns>Count of rows not shown for lack of space.</returns>
    public int Open(string group, IReadOnlyList<string> labels, GameObject groupRow)
    {
        OpenGroup = group;
        int hidden = Show(labels, groupRow);
        _root.transform.SetAsLastSibling();
        _root.SetActive(true);
        if (!_layerOn)
        {
            GameMain.InputManager.SetInputLayerActive(_layer, true);
            _layerOn = true;
        }

        return hidden;
    }

    /// <summary>Shows rows and lit mark again, after rows changed while panel is open.</summary>
    /// <param name="labels">Row texts in show order.</param>
    /// <param name="groupRow">Main row of group.</param>
    /// <returns>Count of rows not shown for lack of space.</returns>
    public int Show(IReadOnlyList<string> labels, GameObject groupRow)
    {
        int shown = Math.Min(labels.Count, _fit);
        while (_slots.Count < shown)
        {
            int slot = _slots.Count;
            _slots.Add(RowCloner.Clone(_main.Template, _list, "EscMenuPanelRow" + slot, () => _onClick(slot), out TextMeshProUGUI text));
            _texts.Add(text);
        }

        for (int i = 0; i < _slots.Count; i++)
        {
            bool on = i < shown;
            if (on) RowCloner.SetLabel(_texts[i], labels[i]);
            if (_slots[i].activeSelf != on) _slots[i].SetActive(on);
        }

        Vector2 pos = _bottom.anchoredPosition;
        _bottom.anchoredPosition = new Vector2(pos.x, FrameMath.BottomY(_main.EmptyBottomY, _main.Cell, shown));
        if (_lit != null && groupRow != null)
        {
            _lit.transform.SetParent(groupRow.transform, false);
            _lit.transform.SetAsLastSibling();
            _lit.SetActive(true);
        }

        return labels.Count - shown;
    }

    /// <summary>Closes panel; nothing happens if it is closed.</summary>
    public void Close()
    {
        OpenGroup = null;
        if (_layerOn)
        {
            GameMain.InputManager.SetInputLayerActive(_layer, false);
            _layerOn = false;
        }

        if (_root != null) _root.SetActive(false);
        if (_lit != null) _lit.SetActive(false);
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
