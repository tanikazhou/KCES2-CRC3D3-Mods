using KCES2.Fusebox;

namespace CRC3D3.DebugTools.Menu;

/// <summary>Esc menu rows of the clock feature, group "Cheats". <c>CRC3D3.EscMenu</c> finds them on <see cref="Plugin.EscMenuRows"/>.</summary>
/// <remarks>
/// Rows run through lambdas and this class has no field of a game type, so a read of the rows does not load <see cref="ClockMenu"/>
/// or game types.
/// </remarks>
internal static class ClockRows
{
    /// <summary>Row that moves the clock to the next time slot.</summary>
    internal static readonly MenuRow NextSlot = new()
    {
        Group = "Cheats",
        Order = 100,
        Label = "Next time slot",
        Run = static () => ClockMenu.RunNextTimeSlot(),
    };

    /// <summary>Row that moves the clock to the end of the day.</summary>
    internal static readonly MenuRow EndDay = new()
    {
        Group = "Cheats",
        Order = 110,
        Label = "End the day",
        Run = static () => ClockMenu.RunEndDay(),
    };

    /// <summary>All clock rows.</summary>
    internal static readonly MenuRow[] All = [NextSlot, EndDay];
}
