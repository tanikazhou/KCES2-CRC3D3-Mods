using BepInEx.Configuration;
using CRC;
using KCES2.Fusebox;

namespace CRC3D3.DebugTools.Menu;

/// <summary>Clock actions of the Esc menu rows in <see cref="ClockRows"/>: next time slot, end of day.</summary>
/// <remarks>
/// <c>CRC3D3.EscMenu</c> runs a row after <c>GameManager.OnClosedMainMenuCompleted</c> gives back input and the running clock,
/// so forced events (time slot change, day end at 26:00) start in the field, as after <c>@AdvGameClockCtrl</c> outside ADV mode.
/// </remarks>
internal static class ClockMenu
{
    /// <summary>Feature name for guard and log.</summary>
    internal const string Feature = "ClockMenu";

    private const int DayEndHour = 26;

    private static ConfigEntry<bool> _enabled;

    /// <summary>Binds settings and shows or hides the rows by setting.</summary>
    /// <param name="settings">Plugin setting list.</param>
    internal static void Bind(SettingList settings)
    {
        _enabled = settings.Bind("Menu", "ClockRows", true,
            "Show \"Next time slot\" and \"End the day\" in the Cheats group of the Esc menu (needs CRC3D3.EscMenu). "
            + "Each row closes the menu, then moves the game clock.");
        _enabled.SettingChanged += static (_, _) => SetActive();
        SetActive();
    }

    /// <summary>Runs <see cref="NextTimeSlot"/> under the feature guard.</summary>
    internal static void RunNextTimeSlot() => Plugin.Guard.Run(Feature, NextTimeSlot);

    /// <summary>Runs <see cref="EndDay"/> under the feature guard.</summary>
    internal static void RunEndDay() => Plugin.Guard.Run(Feature, EndDay);

    /// <summary>Moves the clock to the next time slot, or to the end of the day from late night.</summary>
    internal static void NextTimeSlot()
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

    /// <summary>Moves the clock to 26:00, the end of the day.</summary>
    internal static void EndDay()
    {
        GameClockManager clock = GameMain.GameManager.gameClockManager;
        TimeSpan from = clock.Time;
        clock.SetTime(GameTime.At(DayEndHour));
        Plugin.Log.LogInfo($"Clock: end of day, {from} -> {clock.Time}");
    }

    private static void SetActive()
    {
        foreach (MenuRow row in ClockRows.All) row.Active = _enabled.Value;
    }
}
