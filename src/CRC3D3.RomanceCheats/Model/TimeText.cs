namespace CRC3D3.RomanceCheats.Model;

/// <summary>Romance play time left: text and play clock seconds.</summary>
internal static class TimeText
{
    /// <summary>Formats time as hours and whole minutes, e.g. <c>3:00</c>.</summary>
    /// <param name="seconds">Time in s; less than 0 = 0.</param>
    /// <returns>Text <c>h:mm</c>, minutes rounded down.</returns>
    public static string Format(double seconds)
    {
        long minutes = (long)Math.Floor(Math.Max(seconds, 0d) / 60d);
        return $"{minutes / 60}:{minutes % 60:00}";
    }

    /// <summary>Gets play clock time that gives time left.</summary>
    /// <param name="timeLeft">Time left in s; clamped to 0..<paramref name="limit"/>.</param>
    /// <param name="startSeconds">Clock time at session start, in s.</param>
    /// <param name="limit">Session time limit in s.</param>
    /// <returns>Clock time in s.</returns>
    /// <remarks>Inverse of <see cref="CRCRomanceSystem.PlayTimeManager.RemainingTime"/> = limit - (clock - start).</remarks>
    public static double ClockSecondsFor(double timeLeft, double startSeconds, double limit) => startSeconds + limit - Math.Max(0d, Math.Min(limit, timeLeft));
}
