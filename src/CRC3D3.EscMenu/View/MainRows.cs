using CRC3D3.EscMenu.Layout;
using CRC.UI;
using TMPro;
using UnityEngine;

namespace CRC3D3.EscMenu.View;

/// <summary>Plugin rows and group rows in main list of one Esc menu object.</summary>
/// <remarks>
/// <para>Rows are clones of <c>Belongings</c> and go after last game row shown at first open (since 2026-11-18 update:
/// <c>TimeSkip</c>), in plan order. Rows are reused between opens; only text and <c>SetActive</c> change.</para>
/// <para>Grid of <c>List</c> places rows, but frame does not resize: bottom cap <c>Bottom</c> moves down one cell per shown row.</para>
/// </remarks>
internal sealed class MainRows
{
    /// <summary>Path of row list under menu.</summary>
    public const string ListPath = "Window/ButtonList/List";

    /// <summary>Path of bottom cap under menu.</summary>
    public const string BottomPath = "Window/ButtonList/Bottom";

    /// <summary>Name of game row that rows are cloned from.</summary>
    public const string TemplateName = "Belongings";

    /// <summary>Path of game's lit mark of character status row, under row list.</summary>
    public const string LitPath = "Status/Select";

    private readonly MainMenuManager _menu;
    private readonly Transform _list;
    private readonly RectTransform _bottom;
    private readonly float _bottomBaseY;
    private readonly Action<int> _onClick;
    private readonly List<GameObject> _slots = [];
    private readonly List<TextMeshProUGUI> _texts = [];
    private readonly int _lastGameRow = -1;

    private MainRows(MainMenuManager menu, Action<int> onClick)
    {
        _menu = menu;
        _onClick = onClick;
        _list = Find(menu.transform, ListPath);
        Template = Find(_list, TemplateName);
        _bottom = (RectTransform)Find(menu.transform, BottomPath);
        _bottomBaseY = _bottom.anchoredPosition.y;
        Cell = _list.GetComponent<UnityEngine.UI.GridLayoutGroup>().cellSize.y;
        Fit = FitBelow(_bottom, Cell);
        foreach (Transform child in _list)
        {
            if (!child.gameObject.activeSelf) continue;
            GameRows++;
            _lastGameRow = child.GetSiblingIndex();
        }

        LitTemplate = _list.Find(LitPath);
    }

    /// <summary>Gets row cell height.</summary>
    public float Cell { get; }

    /// <summary>Gets count of game rows shown in list, counted before plugin rows exist.</summary>
    public int GameRows { get; }

    /// <summary>Gets bottom cap y position of frame without any row.</summary>
    public float EmptyBottomY => _bottomBaseY + (Cell * GameRows);

    /// <summary>Gets main frame (<c>ButtonList</c>).</summary>
    public Transform Frame => _list.parent;

    /// <summary>Gets game row that rows are cloned from.</summary>
    public Transform Template { get; }

    /// <summary>Gets game's lit mark of row with open panel, or <see langword="null"/> if game has none.</summary>
    public Transform LitTemplate { get; }

    /// <summary>Gets count of rows that fit between bottom cap and bottom screen edge.</summary>
    public int Fit { get; }

    /// <summary>Makes rows holder for menu object.</summary>
    /// <param name="menu">Esc menu object.</param>
    /// <param name="onClick">Click handler; gets index of entry in last shown list.</param>
    /// <returns>Holder.</returns>
    /// <exception cref="InvalidOperationException">Menu part not found.</exception>
    public static MainRows Create(MainMenuManager menu, Action<int> onClick) => new(menu, onClick);

    /// <summary>Finds child or throws.</summary>
    /// <param name="parent">Parent.</param>
    /// <param name="path">Child path.</param>
    /// <returns>Child.</returns>
    /// <exception cref="InvalidOperationException">Child not found.</exception>
    public static Transform Find(Transform parent, string path)
    {
        Transform found = parent.Find(path);
        return found != null ? found : throw new InvalidOperationException("Esc menu part not found: " + path);
    }

    /// <summary>Determines whether holder belongs to menu object and its rows still exist.</summary>
    /// <param name="menu">Esc menu object.</param>
    /// <returns><see langword="true"/> if holder can show rows in this menu.</returns>
    /// <remarks>Game can rebuild whole UI, so menu object and clones can change during session.</remarks>
    public bool IsFor(MainMenuManager menu) => ReferenceEquals(_menu, menu) && _list != null && _slots.TrueForAll(static s => s != null);

    /// <summary>Shows entries, at most <see cref="Fit"/>.</summary>
    /// <param name="entries">Entries in show order.</param>
    /// <returns>Count of entries not shown for lack of space.</returns>
    public int Show(IReadOnlyList<MainEntry> entries)
    {
        int shown = Math.Min(entries.Count, Fit);
        while (_slots.Count < shown)
        {
            int slot = _slots.Count;
            GameObject row = RowCloner.Clone(Template, _list, "EscMenuRow" + slot, () => _onClick(slot), out TextMeshProUGUI text);
            row.transform.SetSiblingIndex(_lastGameRow + 1 + slot);
            _slots.Add(row);
            _texts.Add(text);
        }

        for (int i = 0; i < _slots.Count; i++)
        {
            bool on = i < shown;
            if (on) RowCloner.SetLabel(_texts[i], entries[i].Label);
            if (_slots[i].activeSelf != on) _slots[i].SetActive(on);
        }

        Vector2 pos = _bottom.anchoredPosition;
        _bottom.anchoredPosition = new Vector2(pos.x, FrameMath.BottomY(_bottomBaseY, Cell, shown));
        return entries.Count - shown;
    }

    /// <summary>Gets row object of entry slot.</summary>
    /// <param name="slot">Index of entry in last shown list.</param>
    /// <returns>Row, or <see langword="null"/>.</returns>
    public GameObject Slot(int slot) => slot >= 0 && slot < _slots.Count ? _slots[slot] : null;

    /// <summary>Counts rows that fit under bottom cap, before any row is added.</summary>
    /// <remarks>Canvas local units are reference pixels (canvas scaler scales canvas transform).</remarks>
    private static int FitBelow(RectTransform bottom, float cell)
    {
        Canvas canvas = bottom.GetComponentInParent<Canvas>();
        if (canvas == null) return int.MaxValue;

        var root = (RectTransform)canvas.rootCanvas.transform;
        float capBottom = root.InverseTransformPoint(bottom.position).y - (bottom.rect.height * bottom.pivot.y);
        return FrameMath.FitRows(capBottom - root.rect.yMin, cell);
    }
}
