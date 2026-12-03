namespace CRC3D3.CheatWindow.Model;

/// <summary>CRC3D3 time slots and forward jump rule.</summary>
/// <remarks>Start hours as <see cref="CRC.TimeOfDay.GetHoursRange"/>. Hours after midnight count on from 24, as CRC3D3 clock does.</remarks>
internal static class SlotJump
{
    /// <summary>Slots in day order.</summary>
    public static IReadOnlyList<Slot> Slots { get; } =
    [
        new("Early Morning", 6),
        new("Morning", 8),
        new("Noon", 11),
        new("Evening", 15),
        new("Night", 18),
        new("Late Night", 22),
    ];

    /// <summary>Determines whether jump to slot start is allowed: forward only, before day end.</summary>
    /// <param name="startHour">Start hour of target slot.</param>
    /// <param name="nowHours">Current CRC3D3 clock time in hours.</param>
    /// <param name="dayEndHours">Day end time in hours.</param>
    public static bool IsAllowed(int startHour, double nowHours, double dayEndHours) => startHour > nowHours && startHour < dayEndHours;

    /// <summary>One time slot.</summary>
    internal sealed class Slot
    {
        /// <summary>Initializes a new instance of the <see cref="Slot"/> class.</summary>
        public Slot(string name, int startHour)
        {
            Name = name;
            StartHour = startHour;
        }

        /// <summary>Slot name for window.</summary>
        public string Name { get; }

        /// <summary>Start hour.</summary>
        public int StartHour { get; }
    }
}
