using CRC3D3.CheatWindow.Game;
using CRC3D3.CheatWindow.Game.Items;
using CRC3D3.CheatWindow.Model;
using UnityEngine;

namespace CRC3D3.CheatWindow.View;

/// <summary>Inventory tab: category, search, owned mark, add one, add all shown.</summary>
/// <remarks>
/// <para>Search runs only when query or category changes (<see cref="ItemFilter"/> keeps last result).</para>
/// <para>List draws only rows inside its scroll area, with fixed row height and spaces for rows above and below.</para>
/// </remarks>
internal static class InventoryTab
{
    /// <summary>Feature name in plugin guard.</summary>
    public const string Feature = "Inventory";

    private const float RowHeight = 24f;
    private const float ListHeight = 360f;
    private const float AddWidth = 60f;
    private const float NameWidth = 520f;

    private static readonly GUIContent[] _categoryLabels = [new("Shop clothing"), new("Prizes"), new("Ingredients"), new("Recipes")];
    private static readonly GUILayoutOption[] _listOptions = [GUILayout.Height(ListHeight)];
    private static readonly GUILayoutOption[] _rowOptions = [GUILayout.Height(RowHeight)];
    private static readonly GUILayoutOption[] _nameOptions = [GUILayout.Width(NameWidth), GUILayout.Height(RowHeight)];
    private static readonly GUILayoutOption[] _addOptions = [GUILayout.Width(AddWidth), GUILayout.Height(RowHeight)];
    private static readonly Dictionary<ItemCategory, ItemFilter> _filters = [];
    private static readonly HashSet<int> _owned = [];

    private static ItemCategory _category;
    private static string _query = string.Empty;
    private static ItemCategory _pickedCategory;
    private static string _typedQuery;
    private static ItemRow _clickedRow;
    private static IReadOnlyList<ItemRow> _shown = [];
    private static Vector2 _scroll;
    private static int _first;
    private static int _last;
    private static string _ownedText;
    private static string _busy;
    private static string _busyText;
    private static string _message;
    private static bool _loaded;
    private static GUIStyle _itemStyle;

    /// <summary>Adds tab to window.</summary>
    public static void Register() => MainWindow.AddTab(CheatTab.Inventory, Feature, Settings.Inventory, Read, Draw);

    /// <summary>Reads owned items of current category; list of rows builds at first use of category.</summary>
    private static void Read()
    {
        _busy = GameBusy.Reason();
        _busyText = _busy == null ? null : $"Writes off: {_busy}.";
        _loaded = GameBusy.Global() != null && GameBusy.Player() != null;
        if (!_loaded) return;

        IReadOnlyList<ItemRow> rows = ItemCatalog.Rows(_category);
        if (!_filters.ContainsKey(_category)) _filters[_category] = new ItemFilter(rows);

        _owned.Clear();
        foreach (ItemRow row in rows)
        {
            if (ItemOwnership.IsOwned(_category, row.Id)) _owned.Add(row.Id);
        }

        _ownedText = $"Owned: {_owned.Count} / {rows.Count}";
        _shown = _filters[_category].Apply(_query);
    }

    private static void Draw()
    {
        if (!_loaded)
        {
            GUILayout.Label("No save loaded.");
            return;
        }

        int picked = GUILayout.Toolbar((int)_category, _categoryLabels);
        if (picked != (int)_category)
        {
            _pickedCategory = (ItemCategory)picked;
            MainWindow.Defer(PickCategory);
        }

        GUILayout.BeginHorizontal();
        GUILayout.Label("Search");
        string query = GUILayout.TextField(_query);
        GUILayout.Label(_ownedText);
        GUILayout.EndHorizontal();
        if (query != _query)
        {
            _typedQuery = query;
            MainWindow.Defer(Search);
        }

        if (_busyText != null) GUILayout.Label(_busyText);
        GUI.enabled = _busy == null;
        DrawList();
        if (GUILayout.Button("Add all shown")) MainWindow.Defer(AddAllShown);
        GUI.enabled = true;
        if (_message != null) GUILayout.Label(_message);
    }

    /// <summary>Draws rows inside scroll area only; row range is fixed in layout event.</summary>
    private static void DrawList()
    {
        bool writable = GUI.enabled;
        _scroll = GUILayout.BeginScrollView(_scroll, false, false, GUIStyle.none, GUI.skin.verticalScrollbar, _listOptions);
        int count = _shown.Count;

        // Scroll view moves _scroll during scrollbar events; range from layout event keeps row count same in following events.
        if (Event.current.type == EventType.Layout) (_first, _last) = VisibleRows.For(_scroll.y, RowHeight, ListHeight, count);

        int first = Math.Min(_first, count);
        int last = Math.Min(_last, count);
        GUILayout.Space(first * RowHeight);
        for (int i = first; i < last; i++)
        {
            ItemRow row = _shown[i];
            bool owned = _owned.Contains(row.Id);
            GUILayout.BeginHorizontal(_rowOptions);
            GUI.enabled = false;
            GUILayout.Toggle(owned, row.Name, ItemStyle(), _nameOptions);
            GUI.enabled = writable && !owned;
            if (GUILayout.Button("Add", _addOptions))
            {
                _clickedRow = row;
                MainWindow.Defer(AddOne);
            }

            GUI.enabled = writable;
            GUILayout.EndHorizontal();
        }

        GUILayout.Space((count - last) * RowHeight);
        GUILayout.EndScrollView();
    }

    /// <summary>Gets toggle style that cuts long names at row width instead of wrapping; made at first draw (skin exists only in <c>OnGUI</c>).</summary>
    private static GUIStyle ItemStyle() => _itemStyle ??= new GUIStyle(GUI.skin.toggle) { wordWrap = false, clipping = TextClipping.Clip };

    /// <remarks>Static method groups and pending fields: no closure on each IMGUI event.</remarks>
    private static void PickCategory()
    {
        _category = _pickedCategory;
        _scroll = Vector2.zero;
        _message = null;
        Read();
        Plugin.Log.LogInfo($"Inventory category {_category}");
    }

    private static void Search()
    {
        _query = _typedQuery;
        _scroll = Vector2.zero;
        _shown = _filters[_category].Apply(_query);
    }

    private static void AddOne()
    {
        ItemRow row = _clickedRow;
        if (!CanWrite()) return;

        string skipped = ItemOwnership.Add(_category, row.Id);
        string line = $"Item added: {_category} {row.Id} {row.Name}";
        Plugin.Log.LogInfo(skipped == null ? line : $"{line} (skipped purchase event {skipped})");
        _message = $"Added {row.Name}.";
        Read();
    }

    private static void AddAllShown()
    {
        if (!CanWrite()) return;

        int added = 0;
        foreach (ItemRow row in _shown)
        {
            if (_owned.Contains(row.Id) || ItemOwnership.IsOwned(_category, row.Id)) continue;

            string skipped = ItemOwnership.Add(_category, row.Id);
            if (skipped != null) Plugin.Log.LogInfo($"Item added: {_category} {row.Id} {row.Name} (skipped purchase event {skipped})");
            added++;
        }

        Plugin.Log.LogInfo($"Items added: {added} of {_shown.Count} shown, {_category}, search \"{_query}\"");
        _message = $"Added {added} items.";
        Read();
    }

    /// <summary>Checks CRC3D3 state at click time; shows and logs refusal.</summary>
    /// <returns><see langword="true"/> if writes are allowed.</returns>
    private static bool CanWrite()
    {
        string busy = GameBusy.Reason();
        if (busy == null) return true;

        _message = $"Not added: {busy}.";
        Plugin.Log.LogInfo($"Item add refused: {busy}");
        Read();
        return false;
    }
}
