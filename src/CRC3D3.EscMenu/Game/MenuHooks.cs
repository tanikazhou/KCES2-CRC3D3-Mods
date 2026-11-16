using CRC;
using CRC.UI;
using HarmonyLib;

namespace CRC3D3.EscMenu.Game;

/// <summary>Hooks on Esc menu open, close, close completion and game row click.</summary>
internal static class MenuHooks
{
    /// <remarks>Own catch with <see cref="KCES2.Fusebox.FeatureGuard.Fail"/>: a lambda that captures the menu allocates on each open.</remarks>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.Open))]
    private static void AfterOpen(MainMenuManager __instance)
    {
        if (Plugin.Guard.IsOff(MenuController.Feature)) return;

        try
        {
            MenuController.OnOpen(__instance);
        }
        catch (Exception e)
        {
            Plugin.Guard.Fail(MenuController.Feature, e);
        }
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
