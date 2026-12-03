using BepInEx;
using BepInEx.Logging;
using CRC3D3.CheatWindow.Game;
using CRC3D3.CheatWindow.Game.Input;
using CRC3D3.CheatWindow.View;
using HarmonyLib;
using KCES2.Fusebox;

namespace CRC3D3.CheatWindow;

/// <summary>Cheat window for CRC3D3: global values, cast values, items.</summary>
[BepInPlugin(Guid, "CRC3D3 Cheat Window", Version)]
[BepInProcess("CRC 3D 3.exe")]
public class Plugin : BaseUnityPlugin
{
    /// <summary>Plugin GUID, also Harmony instance ID.</summary>
    // ReSharper disable once MemberCanBePrivate.Global
    public const string Guid = "crc3d3.cheatwindow";

    /// <summary>Plugin version.</summary>
    // ReSharper disable once MemberCanBePrivate.Global
    public const string Version = "0.1.0";

    internal static ManualLogSource Log;

    internal static FeatureGuard Guard;

    /// <remarks>Never dispose: HarmonyX <c>Dispose</c> calls <see cref="Harmony.UnpatchSelf"/>.</remarks>
    private static Harmony _harmony;

    private void Awake()
    {
        Log = Logger;
        Guard = new FeatureGuard(Log);
        var settings = new SettingList(Config);

        Guard.Start("Settings", () => Settings.Bind(settings));
        Guard.Start(MainWindow.Feature, MainWindow.Init);
        Guard.Start(GlobalTab.Feature, GlobalTab.Register);
        Guard.Start(CastTab.Feature, CastTab.Register);
        Guard.Start(InventoryTab.Feature, InventoryTab.Register);
        _harmony = new Harmony(Guid);
        Guard.Start(KeyGuard.Feature, () => _harmony.PatchAll(typeof(KeyGuard)));
        Guard.Start(BondCapPatch.Feature, () => _harmony.PatchAll(typeof(BondCapPatch)));

        Log.LogInfo($"Cheat window: ready, key {Settings.Key?.Value}, {_harmony.GetPatchedMethods().Count()} hooks installed");
    }
}
