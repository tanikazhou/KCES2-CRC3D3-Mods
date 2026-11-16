using BepInEx.Configuration;
using CRC;
using CRC.UI;
using CrcMove.Controller;
using HarmonyLib;
using KCES2.Fusebox;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CRC3D3.DebugTools.Menu;

/// <summary>Esc menu rows that move game clock: next time slot, end of day.</summary>
/// <remarks>
/// <para>Rows are clones of <c>Belongings</c> row under <c>MainMenu/Window/ButtonList/List</c> (grid layout, one cell per visible row).
/// Bottom cap <c>ButtonList/Bottom</c> has fixed position, so it moves down one cell per added row.</para>
/// <para>Click closes menu; clock changes only after <c>GameManager.OnClosedMainMenuCompleted</c> gives back input and running clock,
/// so forced events (time slot change, day end at 26:00) start in field, as after <c>@AdvGameClockCtrl</c> outside ADV mode.</para>
/// </remarks>
internal static class ClockMenu
{
    /// <summary>Feature name for guard and log.</summary>
    internal const string Feature = "ClockMenu";

    private const string ListPath = "Window/ButtonList/List";

    private const string BottomPath = "Window/ButtonList/Bottom";

    private const string TemplateName = "Belongings";

    private const int DayEndHour = 26;

    private static readonly List<GameObject> _rows = [];

    private static ConfigEntry<bool> _enabled;

    private static MainMenuManager _menu;

    private static RectTransform _bottom;

    private static float _bottomY;

    private static Action _pending;

    /// <summary>Binds settings.</summary>
    /// <param name="settings">Plugin setting list.</param>
    internal static void Bind(SettingList settings)
    {
        _enabled = settings.Bind("Menu", "ClockRows", true,
            "Add \"Next time slot\" and \"End the day\" rows to the Esc menu. Each row closes the menu, then moves the game clock.");
    }

    /// <summary>Adds rows to menu once per menu object and shows or hides them by setting.</summary>
    private static void Refresh(MainMenuManager menu)
    {
        if (_menu != menu || _rows.Count == 0 || _rows[0] == null) Create(menu);

        int shown = 0;
        foreach (GameObject row in _rows)
        {
            row.SetActive(_enabled.Value);
            if (_enabled.Value) shown++;
        }

        float cell = _rows[0].transform.parent.GetComponent<GridLayoutGroup>().cellSize.y;
        Vector2 pos = _bottom.anchoredPosition;
        _bottom.anchoredPosition = new Vector2(pos.x, _bottomY - (cell * shown));
    }

    private static void Create(MainMenuManager menu)
    {
        _rows.Clear();
        _menu = menu;
        Transform list = Find(menu.transform, ListPath);
        Transform template = Find(list, TemplateName);
        _bottom = (RectTransform)Find(menu.transform, BottomPath);
        _bottomY = _bottom.anchoredPosition.y;

        int index = template.GetSiblingIndex();
        _rows.Add(Clone(template, list, ++index, "DebugNextTimeSlot", "Next time slot", NextTimeSlot));
        _rows.Add(Clone(template, list, ++index, "DebugEndDay", "End the day", EndDay));
        Plugin.Log.LogInfo($"Clock rows added to Esc menu: {_rows.Count} rows after {TemplateName}");
    }

    private static Transform Find(Transform parent, string path)
    {
        Transform found = parent.Find(path);
        return found != null ? found : throw new InvalidOperationException("Esc menu part not found: " + path);
    }

    private static GameObject Clone(Transform template, Transform list, int index, string name, string label, Action action)
    {
        GameObject row = Object.Instantiate(template.gameObject, list, false);
        row.name = name;
        row.transform.SetSiblingIndex(index);
        foreach (I2.Loc.Localize localize in row.GetComponentsInChildren<I2.Loc.Localize>(true)) Object.Destroy(localize);

        row.GetComponentInChildren<TextMeshProUGUI>(true).text = label;
        Button button = row.GetComponentInChildren<Button>(true);
        button.onClick.RemoveAllListeners();
        for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++) button.onClick.SetPersistentListenerState(i, UnityEventCallState.Off);

        button.onClick.AddListener(() => Click(name, action));
        return row;
    }

    private static void Click(string name, Action action)
    {
        Plugin.Guard.Run(Feature, () =>
        {
            if (PlayerMoveController.Instance != null && PlayerMoveController.Instance.InElevator) return;

            Plugin.Log.LogInfo($"Clock row pressed: {name}");
            _pending = action;
            _menu.Close();
        });
    }

    private static void NextTimeSlot()
    {
        GameClockManager clock = GameMain.GameManager.gameClockManager;
        TimeOfDay.TimeOfDaySection from = clock.Section;
        if (from == TimeOfDay.TimeOfDaySection.LateNight)
        {
            EndDay();
            return;
        }

        clock.SetSection(from + 1);
        Plugin.Log.LogInfo($"Clock: time slot {from} -> {clock.Section} ({clock.Time})");
    }

    private static void EndDay()
    {
        GameClockManager clock = GameMain.GameManager.gameClockManager;
        TimeSpan from = clock.Time;
        clock.SetTime(GameTime.At(DayEndHour));
        Plugin.Log.LogInfo($"Clock: end of day, {from} -> {clock.Time}");
    }

    /// <summary>Hooks on Esc menu open and on menu close completion.</summary>
    internal static class Hooks
    {
        [HarmonyPostfix]
        [HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.Open))]
        private static void AfterOpen(MainMenuManager __instance)
        {
            if (Plugin.Guard.IsOff(Feature)) return;

            Plugin.Guard.Run(Feature, () => Refresh(__instance));
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(GameManager), "OnClosedMainMenuCompleted")]
        private static void AfterMenuClosed()
        {
            Action action = _pending;
            _pending = null;
            if (action == null || Plugin.Guard.IsOff(Feature)) return;

            Plugin.Guard.Run(Feature, action);
        }
    }
}
