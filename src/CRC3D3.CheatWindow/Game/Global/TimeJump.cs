using CRC;
using CRC3D3.CheatWindow.Model;
using CRC3D3.CheatWindow.View;

namespace CRC3D3.CheatWindow.Game.Global;

/// <summary>Forward jump to time slot start, on official Time Skip path.</summary>
/// <remarks>
/// Only sets clock, as <see cref="CRC.UI.TimeSkipUIManager.Decide"/> does, then closes window.
/// Next frame, CRC3D3 <see cref="EventManager"/> starts slot change event (slot screen, slot setup, BGM, work prompt); plugin never runs slot setup itself.
/// </remarks>
internal static class TimeJump
{
    /// <summary>Day end that Time Skip uses when CRC3D3 has none (<c>TimeSkipUIManager.FALLBACK_MAX_TIME</c>).</summary>
    private static readonly TimeSpan _fallbackDayEnd = GameTime.At(29, 30);

    /// <summary>Gets current CRC3D3 clock time in hours.</summary>
    public static double NowHours() => GameMain.GameManager.gameClockManager.Time.TotalHours;

    /// <summary>Gets day end in hours, as Time Skip computes it.</summary>
    public static double DayEndHours()
    {
        TimeSpan dayEnd = GameMain.GameManager.eventManager.DayEndTime;
        return (dayEnd == TimeSpan.Zero ? _fallbackDayEnd : GameTime.Normalize(dayEnd)).TotalHours;
    }

    /// <summary>Gets clock text for window: day, slot, time.</summary>
    public static string ClockText()
    {
        GameClockManager clock = GameMain.GameManager.gameClockManager;
        return $"Day {clock.DisplayDay}  {GameTime.ToGameTimeString(clock.Time)}";
    }

    /// <summary>Sets clock to slot start and closes window, if CRC3D3 is free and slot is allowed.</summary>
    /// <param name="startHour">Start hour of target slot.</param>
    public static void Jump(int startHour)
    {
        string busy = GameBusy.Reason();
        if (busy != null)
        {
            Plugin.Log.LogInfo($"Time jump refused: {busy}");
            return;
        }

        if (!SlotJump.IsAllowed(startHour, NowHours(), DayEndHours()))
        {
            Plugin.Log.LogInfo($"Time jump refused: {startHour}:00 is not a later slot before day end");
            return;
        }

        GameClockManager clock = GameMain.GameManager.gameClockManager;
        string before = ClockText();
        clock.SetTime(GameTime.At(startHour));
        Plugin.Log.LogInfo($"Time jump: {before} -> {ClockText()}");
        MainWindow.Close();
    }
}
