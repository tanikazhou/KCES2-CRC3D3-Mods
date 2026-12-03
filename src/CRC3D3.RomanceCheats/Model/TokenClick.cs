namespace CRC3D3.RomanceCheats.Model;

/// <summary>Love token count for click on heart.</summary>
/// <remarks>Each heart is 2 tokens, half heart is 1 (<see cref="CRCRomanceSystem.TokenView"/>).</remarks>
internal static class TokenClick
{
    /// <summary>Gets love token count for click.</summary>
    /// <param name="slot">Heart index from left, 0-based.</param>
    /// <param name="rightHalf"><see langword="true"/> if click is on right half of heart.</param>
    /// <param name="current">Current count.</param>
    /// <param name="max">Highest count.</param>
    /// <returns>2 x slot + 1 (left half) or + 2 (right half), clamped to 0..<paramref name="max"/>; one less if equal to current, so 0 is reachable.</returns>
    public static int Count(int slot, bool rightHalf, int current, int max)
    {
        int count = Math.Max(0, Math.Min(max, (2 * slot) + (rightHalf ? 2 : 1)));
        return count == current ? Math.Max(0, count - 1) : count;
    }
}
