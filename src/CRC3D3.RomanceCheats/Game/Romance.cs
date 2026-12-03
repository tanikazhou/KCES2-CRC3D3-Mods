using CRC;
using CRCRomanceSystem;

namespace CRC3D3.RomanceCheats.Game;

/// <summary>Live romance session objects.</summary>
internal static class Romance
{
    /// <summary>Gets romance play time controller; <see langword="null"/> without session.</summary>
    public static RomancePlayTimeController PlayTime()
    {
        SceneRomanceSystemController scene = SceneRomanceSystemController.Instance;
        return scene == null ? null : scene.PlayTime;
    }

    /// <summary>Gets romance session values; <see langword="null"/> without session.</summary>
    public static RomanceSystemSessionParams Session()
    {
        SceneRomanceSystemController scene = SceneRomanceSystemController.Instance;
        return scene == null ? null : scene.SessionParams;
    }

    /// <summary>Tries to get time manager and its play clock of active session.</summary>
    /// <param name="manager">Time manager; <see langword="null"/> if none.</param>
    /// <param name="clock">Play clock; <see langword="null"/> if none.</param>
    public static bool TryClock(out PlayTimeManager manager, out GameClockManager clock)
    {
        RomancePlayTimeController playTime = PlayTime();
        manager = playTime == null ? null : playTime.PlayTimeManager;
        clock = manager == null ? null : GameFields.Clock(manager);
        return clock != null;
    }
}
