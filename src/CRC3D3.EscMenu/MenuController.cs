using BepInEx.Bootstrap;
using CRC.UI;
using CRC3D3.EscMenu.Discovery;
using CRC3D3.EscMenu.Game;
using CRC3D3.EscMenu.Layout;
using CRC3D3.EscMenu.View;
using UnityEngine.EventSystems;

namespace CRC3D3.EscMenu;

/// <summary>Reads plugin rows, shows them in Esc menu and runs them. Main thread only.</summary>
/// <remarks>
/// <para>Rows are read at each menu open and after each keep-open row runs; never per frame.</para>
/// <para>Close-then-run row: menu closes first, and action runs after game gives back input and clock
/// (<c>GameManager.OnClosedMainMenuCompleted</c>), so events that it starts begin in field.</para>
/// </remarks>
internal static class MenuController
{
    /// <summary>Feature name for guard and log.</summary>
    internal const string Feature = "EscMenu";

    private static readonly List<FoundRow> _rows = [];
    private static readonly List<RowState> _states = [];
    private static bool _discovered;
    private static MainMenuManager _menu;
    private static MainRows _main;
    private static GroupPanel _panel;
    private static MenuPlan _plan;
    private static IReadOnlyList<int> _panelRows = [];
    private static Action _pending;
    private static FoundRow _pendingRow;

    /// <summary>Shows rows in opened menu; finds rows at first open.</summary>
    /// <param name="menu">Esc menu object.</param>
    public static void OnOpen(MainMenuManager menu)
    {
        if (!_discovered) Discover();

        _menu = menu;
        if (_main == null || !_main.IsFor(menu))
        {
            ClosePanel();
            _main = MainRows.Create(menu, ClickMain);
            _panel = GroupPanel.Create(_main, ClickPanel, static () => Plugin.Guard.Run(Feature, ClosePanel));
            Plugin.Log.LogInfo($"Esc menu: rows attached to menu object {menu.GetInstanceID()}, room for {_main.Fit} rows");
        }

        Refresh();
    }

    /// <summary>Runs close-then-run action after menu close completes.</summary>
    public static void OnClosedCompleted()
    {
        Action action = _pending;
        FoundRow row = _pendingRow;
        _pending = null;
        _pendingRow = null;
        if (action != null) Invoke(row, action);
    }

    /// <summary>Closes group panel if one is open.</summary>
    /// <remarks>Also runs when feature turns off (<see cref="OnFeatureOff"/>), so an open panel never keeps input.</remarks>
    public static void ClosePanel()
    {
        if (_panel?.OpenGroup == null) return;

        Plugin.Log.LogInfo($"Esc menu: panel \"{_panel.OpenGroup}\" closed");
        _panel.Close();
        _panelRows = [];
    }

    /// <summary>Runs row of group panel.</summary>
    /// <param name="rowIndex">Index of row in read list.</param>
    public static void RunInPanel(int rowIndex)
    {
        if (CanAct()) RunRow(rowIndex);
    }

    private static void Discover()
    {
        _discovered = true;
        int plugins = 0;
        foreach (BepInEx.PluginInfo info in Chainloader.PluginInfos.Values)
        {
            if (info.Instance == null) continue;

            int before = _rows.Count;
            RowReader.Read(info.Metadata.GUID, info.Instance.GetType(), Plugin.Log, _rows);
            if (_rows.Count > before) plugins++;
        }

        var groups = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (FoundRow row in _rows)
        {
            RowState state = row.Read();
            Plugin.Log.LogInfo($"Esc menu row: {row.PluginGuid}, group \"{state.Group}\", \"{state.Label}\", order {state.Order}");
            if (state.Group != null) groups[state.Group] = groups.TryGetValue(state.Group, out int n) ? n + 1 : 1;
        }

        string groupText = groups.Count == 0 ? "none" : string.Join(", ", groups.Select(static g => $"{g.Key}={g.Value}"));
        Plugin.Log.LogInfo($"Esc menu: {_rows.Count} rows in {plugins} plugins, groups: {groupText}");
    }

    private static void Refresh()
    {
        _states.Clear();
        foreach (FoundRow row in _rows) _states.Add(row.Read());

        _plan = MenuPlan.Build(_states);
        int hidden = _main.Show(_plan.Main);
        if (hidden > 0) Plugin.Log.LogWarning($"Esc menu: {hidden} rows do not fit on screen, not shown");
        if (_panel?.OpenGroup != null) ShowPanel(_panel.OpenGroup, false);
    }

    /// <summary>Opens group panel, or shows its rows again; closes it when group has no shown row.</summary>
    private static void ShowPanel(string group, bool open)
    {
        _panelRows = _plan.GroupRows(group);
        int slot = -1;
        for (int i = 0; i < _plan.Main.Count && slot < 0; i++)
        {
            if (_plan.Main[i].Group == group) slot = i;
        }

        if (_panelRows.Count == 0 || slot < 0)
        {
            ClosePanel();
            return;
        }

        string[] labels = [.. _panelRows.Select(static i => _states[i].Label)];
        int hidden = open ? _panel.Open(group, labels, _main.Slot(slot)) : _panel.Show(labels, _main.Slot(slot));
        if (open) Plugin.Log.LogInfo($"Esc menu: panel \"{group}\" open, {labels.Length} rows");
        if (hidden > 0) Plugin.Log.LogWarning($"Esc menu: {hidden} rows of \"{group}\" do not fit on screen, not shown");
    }

    private static void ClickMain(int slot)
    {
        Plugin.Guard.Run(Feature, () =>
        {
            EventSystem events = EventSystem.current;
            if (events != null) events.SetSelectedGameObject(null);
            if (_plan == null || slot >= _plan.Main.Count || !CanAct()) return;

            MainEntry entry = _plan.Main[slot];
            if (entry.Group != null)
            {
                TogglePanel(entry.Group);
                return;
            }

            RunRow(entry.RowIndex);
        });
    }

    private static void ClickPanel(int slot)
    {
        Plugin.Guard.Run(Feature, () =>
        {
            EventSystem events = EventSystem.current;
            if (events != null) events.SetSelectedGameObject(null);
            if (slot < _panelRows.Count) RunInPanel(_panelRows[slot]);
        });
    }

    /// <summary>Opens group panel; second click on open group closes it.</summary>
    /// <param name="group">Group name.</param>
    private static void TogglePanel(string group)
    {
        bool same = _panel.OpenGroup == group;
        ClosePanel();
        if (!same) ShowPanel(group, true);
    }

    /// <summary>Determines whether click can act: menu idle, no action pending, player not in elevator.</summary>
    /// <remarks>Elevator check shows game's dialog.</remarks>
    private static bool CanAct() => _menu != null && !_menu.m_inOperation && _pending == null && !ElevatorBlock.Blocks(_menu);

    private static void RunRow(int rowIndex)
    {
        FoundRow row = _rows[rowIndex];
        RowState state = _states[rowIndex];
        Action action = row.GetRun();
        if (action == null) return;

        Plugin.Log.LogInfo($"Esc menu: {row.PluginGuid} \"{state.Label}\" pressed{(state.KeepOpen ? ", menu stays open" : string.Empty)}");
        if (state.KeepOpen)
        {
            Invoke(row, action);
            Refresh();
            return;
        }

        _pending = action;
        _pendingRow = row;
        ClosePanel();
        _menu.Close();
    }

    /// <summary>Runs row action; exception hides row for session, other rows keep working.</summary>
    private static void Invoke(FoundRow row, Action action)
    {
        try
        {
            action();
        }
        catch (Exception e)
        {
            row.Broken = true;
            Plugin.Log.LogError($"Esc menu: {row.PluginGuid} row \"{row.Read().Label}\" failed, hidden for this session: {e}");
        }
    }
}
