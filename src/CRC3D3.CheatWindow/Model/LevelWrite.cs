namespace CRC3D3.CheatWindow.Model;

/// <summary>Total EXP of level system write: level start plus EXP inside level.</summary>
internal static class LevelWrite
{
    /// <summary>Gets total EXP for level and EXP inside it.</summary>
    /// <param name="levelStart">Total EXP at start of level (<c>ExpSystem.GetRequiredTotalXP(level)</c>).</param>
    /// <param name="levelSpan">EXP from level start to next level (<c>ExpSystem.GetNextLevelXP(level)</c>).</param>
    /// <param name="isMaxLevel"><see langword="true"/> at max level: EXP inside level is 0.</param>
    /// <param name="expInLevel">Wanted EXP inside level; clamped to 0 .. span - 1, so level stays.</param>
    public static long TotalXP(long levelStart, long levelSpan, bool isMaxLevel, long expInLevel) =>
        isMaxLevel || levelSpan <= 0 ? levelStart : levelStart + Math.Min(Math.Max(expInLevel, 0), levelSpan - 1);

    /// <summary>Gets EXP inside level for level-only write: kept if level stays, else 0 (level start).</summary>
    /// <param name="currentLevel">Level now.</param>
    /// <param name="wantedLevel">Level of write.</param>
    /// <param name="currentExp">EXP inside current level.</param>
    public static long ExpToKeep(int currentLevel, int wantedLevel, long currentExp) => currentLevel == wantedLevel ? currentExp : 0;
}
