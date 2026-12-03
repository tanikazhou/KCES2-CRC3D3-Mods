namespace CRC3D3.RomanceCheats.Model;

/// <summary>Click position to romance play value rules.</summary>
internal static class ClickMath
{
    /// <summary>Gets click place along bar, from left edge.</summary>
    /// <param name="localX">Click x in bar space.</param>
    /// <param name="xMin">Bar left edge in bar space.</param>
    /// <param name="width">Bar width.</param>
    /// <returns>0 at left edge to 1 at right edge, clamped; 0 if width is 0 or less.</returns>
    public static float Fraction(float localX, float xMin, float width)
        => width <= 0f ? 0f : Math.Max(0f, Math.Min(1f, (localX - xMin) / width));

    /// <summary>Gets value at click place of bar that spans 0..<paramref name="max"/>.</summary>
    /// <param name="fraction">Click place, 0..1.</param>
    /// <param name="min">Lowest allowed value.</param>
    /// <param name="max">Value at right edge.</param>
    /// <returns><paramref name="max"/> times <paramref name="fraction"/>, clamped to <paramref name="min"/>..<paramref name="max"/>.</returns>
    public static float ValueAt(float fraction, float min, float max) => Math.Max(min, Math.Min(max, max * fraction));

    /// <summary>Gets total EXP for click place on level progress bar.</summary>
    /// <param name="fraction">Click place, 0..1.</param>
    /// <param name="levelStartExp">Total EXP at start of current level.</param>
    /// <param name="expToNextLevel">EXP from start of current level to next level.</param>
    /// <returns>Total EXP inside current level: right edge gives 1 EXP below next level.</returns>
    /// <remarks>Level text click changes level; bar click never does.</remarks>
    public static float ProgressExp(float fraction, float levelStartExp, int expToNextLevel) =>
        levelStartExp + Math.Min(fraction * expToNextLevel, expToNextLevel - 1);

    /// <summary>Gets total EXP at start of current level.</summary>
    /// <param name="totalExp">Total EXP, fraction included.</param>
    /// <param name="displayExp">EXP inside current level, rounded down.</param>
    /// <remarks>Below max level, shown EXP is total EXP minus level start, both rounded down.</remarks>
    public static float LevelStartExp(float totalExp, int displayExp) => (float)Math.Floor(totalExp) - displayExp;

    /// <summary>Determines whether two values show different whole numbers.</summary>
    /// <param name="before">Value before write.</param>
    /// <param name="after">Value after write.</param>
    /// <remarks>CRC3D3 panels and command unlock checks read values rounded down; refresh is needed only if that number changes.</remarks>
    public static bool ShownChanged(float before, float after) => Math.Floor(before) != Math.Floor(after);
}
