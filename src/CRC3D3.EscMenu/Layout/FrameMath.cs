namespace CRC3D3.EscMenu.Layout;

/// <summary>Positions in Esc menu frame, in canvas reference pixels.</summary>
/// <remarks>Frame does not resize itself: bottom cap has fixed position, so each added row moves it down by one cell.</remarks>
internal static class FrameMath
{
    /// <summary>Gets y position of bottom cap.</summary>
    /// <param name="baseBottomY">Bottom cap y position without added rows.</param>
    /// <param name="cellHeight">Row cell height.</param>
    /// <param name="addedRows">Count of shown added rows.</param>
    /// <returns>Bottom cap y position.</returns>
    public static float BottomY(float baseBottomY, float cellHeight, int addedRows) => baseBottomY - (cellHeight * addedRows);

    /// <summary>Gets count of rows that fit in height.</summary>
    /// <param name="availableHeight">Free height.</param>
    /// <param name="cellHeight">Row cell height.</param>
    /// <returns>Count of whole rows; 0 when no space.</returns>
    public static int FitRows(float availableHeight, float cellHeight) =>
        availableHeight <= 0f || cellHeight <= 0f ? 0 : (int)(availableHeight / cellHeight);
}
