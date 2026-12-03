namespace CRC3D3.CheatWindow.Model;

/// <summary>Range of list rows inside scroll area, for list that draws only visible rows.</summary>
internal static class VisibleRows
{
    /// <summary>Gets first row and end row (exclusive) to draw.</summary>
    /// <param name="scrollY">Scroll position from top.</param>
    /// <param name="rowHeight">Fixed row height.</param>
    /// <param name="viewHeight">Height of scroll area.</param>
    /// <param name="count">Row count.</param>
    /// <returns>Range with two extra rows below view; both values within 0 .. <paramref name="count"/>.</returns>
    public static (int First, int Last) For(float scrollY, float rowHeight, float viewHeight, int count)
    {
        int first = Math.Min(Math.Max((int)(scrollY / rowHeight), 0), count);
        int last = Math.Min(count, first + (int)(viewHeight / rowHeight) + 2);
        return (first, last);
    }
}
