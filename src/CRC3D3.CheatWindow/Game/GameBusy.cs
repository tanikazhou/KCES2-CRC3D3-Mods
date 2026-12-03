using CRC;
using CRC.Status;
using CrcMove.Controller;

namespace CRC3D3.CheatWindow.Game;

/// <summary>Gate of window writes: CRC3D3 states that refuse them.</summary>
internal static class GameBusy
{
    /// <summary>Gets reason why writes are not safe now.</summary>
    /// <returns><see langword="null"/> if writes are safe; else short reason for window and log.</returns>
    /// <remarks>
    /// Field gate is gate that CRC3D3 main menu uses (<see cref="GameInputLayer.ProcessInput"/>): events, menus and romance play turn it off.
    /// Elevator gate is gate of its menu buttons (<c>GameManager.TryBlockActionInElevator</c>).
    /// </remarks>
    public static string Reason()
    {
        GameManager manager = GameMain.GameManager;
        PlayerMoveController player = PlayerMoveController.Instance;
        return manager == null || manager.statusStore.GlobalStatus == null || manager.statusStore.CurrentPlayerStatus == null ? "no save loaded"
            : player != null && player.InElevator ? "player in the elevator"
            : manager.worldManager != null && manager.worldManager.IsSettingUpDaySection ? "time slot setup running"
            : manager.CanStartFieldInteraction ? null
            : "field not free (event, menu or romance play)";
    }

    /// <summary>Gets player status of loaded save.</summary>
    /// <returns><see langword="null"/> if no save is loaded.</returns>
    public static PlayerStatus Player()
    {
        GameManager manager = GameMain.GameManager;
        return manager == null ? null : manager.statusStore.CurrentPlayerStatus;
    }

    /// <summary>Gets global status of loaded save.</summary>
    /// <returns><see langword="null"/> if no save is loaded.</returns>
    public static GlobalStatus Global()
    {
        GameManager manager = GameMain.GameManager;
        return manager == null ? null : manager.statusStore.GlobalStatus;
    }
}
