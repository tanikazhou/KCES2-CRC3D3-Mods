using CRC;
using CRC3D3.RomanceCheats.Model;
using CRCRomanceSystem;

namespace CRC3D3.RomanceCheats.Game;

/// <summary>Time Left bar target.</summary>
/// <remarks>
/// Moves play clock and never writes <see cref="PlayTimeManager.LimitTime"/>: at close, CRC3D3 adds session limit (situation mode: total limit) to day clock.
/// <see cref="GameClockManager.AddTime"/>, not <see cref="GameClockManager.SetTime(TimeSpan)"/>: <c>GameTime.Normalize</c> in SetTime wraps 30:00
/// or later to morning and drops fractional seconds. Target is <see cref="PlayTimeManager.StartTimeSeconds"/> or later, so 6:00 floor of AddTime
/// never applies.
/// </remarks>
internal static class TimeLeftClick
{
    /// <summary>Gets Time Left target.</summary>
    public static BarTarget Target() => new("Time Left", Text, SetTimeLeft);

    private static string Text() => Romance.TryClock(out PlayTimeManager manager, out _)
        ? $"{TimeText.Format(manager.RemainingTime)} ({manager.RemainingTime:0} s of {manager.LimitTime:0} s)"
        : null;

    private static void SetTimeLeft(float fraction)
    {
        if (!Romance.TryClock(out PlayTimeManager manager, out GameClockManager clock)) return;

        float target = ClickMath.ValueAt(fraction, 0f, manager.LimitTime);
        double seconds = TimeText.ClockSecondsFor(target, manager.StartTimeSeconds, manager.LimitTime);
        clock.AddTime(TimeSpan.FromSeconds(seconds - clock.Time.TotalSeconds));
    }
}
