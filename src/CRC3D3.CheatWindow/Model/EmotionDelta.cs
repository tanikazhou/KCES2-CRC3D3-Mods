namespace CRC3D3.CheatWindow.Model;

/// <summary>Amount for Emotion "Add as gain": target minus current value.</summary>
internal static class EmotionDelta
{
    /// <summary>Highest Emotion value (<see cref="CRC.Status.PlayerStatus.MaidMoodMax"/>).</summary>
    public const int Max = 9999;

    /// <summary>Gets amount that moves current value to target.</summary>
    /// <param name="now">Current value.</param>
    /// <param name="target">Wanted value, 0..<see cref="Max"/>.</param>
    /// <returns>Difference; negative if target is lower.</returns>
    public static long ForAdd(int now, long target) => target - now;
}
