using BepInEx;
using BepInEx.Logging;
using CRC3D3.EscMenu.Game;
using HarmonyLib;
using KCES2.Fusebox;

namespace CRC3D3.EscMenu;

/// <summary>Esc menu rows for CRC3D3: rows that other plugins declare, with one level of named groups.</summary>
/// <remarks>
/// <para>At first menu open, plugin reads static <c>MenuRow[]</c> fields of all loaded plugins (by class name, no reference).
/// Rows are read again at each open and after each keep-open row; no per-frame work.</para>
/// </remarks>
[BepInPlugin(Guid, "CRC3D3 Esc Menu", Version)]
[BepInProcess("CRC 3D 3.exe")]
public class Plugin : BaseUnityPlugin
{
    /// <summary>Plugin GUID, also Harmony instance ID.</summary>
    // ReSharper disable once MemberCanBePrivate.Global
    public const string Guid = "crc3d3.escmenu";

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
        ManagerObjectCheck.Run(Log);
        _harmony = new Harmony(Guid);

        Guard.Start(MenuController.Feature, () =>
        {
            ElevatorBlock.Init();
            _harmony.PatchAll(typeof(MenuHooks));
        }, [new OnFeatureOff(MenuController.ClosePanel)]);

        Log.LogInfo($"Hooks: {_harmony.GetPatchedMethods().Count()} game methods patched");
    }
}
