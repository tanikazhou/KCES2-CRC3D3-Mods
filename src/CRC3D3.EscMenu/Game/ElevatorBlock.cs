using CRC.UI;
using HarmonyLib;

namespace CRC3D3.EscMenu.Game;

/// <summary>Game check that refuses menu actions in elevator, with game's own dialog.</summary>
internal static class ElevatorBlock
{
    private static Func<MainMenuManager, bool> _check;

    /// <summary>Binds private game method once.</summary>
    /// <exception cref="MissingMethodException">Game method not found.</exception>
    public static void Init()
    {
        System.Reflection.MethodInfo method = AccessTools.Method(typeof(MainMenuManager), "TryBlockMenuActionInElevator");
        _check = method != null
            ? AccessTools.MethodDelegate<Func<MainMenuManager, bool>>(method)
            : throw new MissingMethodException(nameof(MainMenuManager), "TryBlockMenuActionInElevator");
    }

    /// <summary>Determines whether player is in elevator; then game shows its dialog.</summary>
    /// <param name="menu">Esc menu object.</param>
    /// <returns><see langword="true"/> if action must stop.</returns>
    public static bool Blocks(MainMenuManager menu) => _check(menu);
}
