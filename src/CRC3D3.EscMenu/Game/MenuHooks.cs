using CRC;
using CRC.UI;
using HarmonyLib;

namespace CRC3D3.EscMenu.Game;

/// <summary>Hooks on Esc menu open, close, close completion and game row click.</summary>
internal static class MenuHooks
{
    [HarmonyPostfix]
    [HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.Open))]
    private static void AfterOpen(MainMenuManager __instance)
    {
        if (Plugin.Guard.IsOff(MenuController.Feature)) return;

        Plugin.Guard.Run(MenuController.Feature, () => MenuController.OnOpen(__instance));
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.Close))]
    private static void AfterClose()
    {
        if (Plugin.Guard.IsOff(MenuController.Feature)) return;

        Plugin.Guard.Run(MenuController.Feature, MenuController.ClosePanel);
    }

    /// <remarks>Game row click: plugin panel closes first, so panels never stack.</remarks>
    [HarmonyPrefix]
    [HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.UICallButton))]
    private static void BeforeGameRow()
    {
        if (Plugin.Guard.IsOff(MenuController.Feature)) return;

        Plugin.Guard.Run(MenuController.Feature, MenuController.ClosePanel);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(GameManager), "OnClosedMainMenuCompleted")]
    private static void AfterMenuClosed()
    {
        if (Plugin.Guard.IsOff(MenuController.Feature)) return;

        Plugin.Guard.Run(MenuController.Feature, MenuController.OnClosedCompleted);
    }
}
