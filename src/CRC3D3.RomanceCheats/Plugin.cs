using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using CRC3D3.RomanceCheats.Game;
using HarmonyLib;
using KCES2.Fusebox;

namespace CRC3D3.RomanceCheats;

/// <summary>Cheats on CRC3D3 romance play screen: clock pause button, click-to-set bars.</summary>
[BepInPlugin(Guid, "CRC3D3 Romance Cheats", Version)]
[BepInProcess("CRC 3D 3.exe")]
public class Plugin : BaseUnityPlugin
{
    /// <summary>Plugin GUID, also Harmony instance ID.</summary>
    // ReSharper disable once MemberCanBePrivate.Global
    public const string Guid = "crc3d3.romancecheats";

    /// <summary>Plugin version.</summary>
    // ReSharper disable once MemberCanBePrivate.Global
    public const string Version = "0.1.0";

    internal static ManualLogSource Log;

    internal static FeatureGuard Guard;

    /// <remarks>Never dispose: HarmonyX <c>Dispose</c> calls <see cref="Harmony.UnpatchSelf"/>.</remarks>
    private static Harmony _harmony;

    /// <summary>Indicates whether private field access exists.</summary>
    private static bool _fieldsReady;

    /// <remarks>One panel find per main start serves all features.</remarks>
    private static void OnMainStarted()
    {
        if (!_fieldsReady) return;

        var panels = Panels.Find();
        Guard.Run(ClockPause.Feature, () => ClockPause.Attach(panels));
        Guard.Run(BarTargets.Feature, () => BarTargets.Attach(panels));
    }

    private static string OnOff(ConfigEntry<bool> entry) => entry != null && entry.Value ? "on" : "off";

    private void Awake()
    {
        Log = Logger;
        Guard = new FeatureGuard(Log);
        var settings = new SettingList(Config);
        _harmony = new Harmony(Guid);

        Guard.Start("Settings", () => Settings.Bind(settings));
        Guard.Start(SceneHooks.Feature, () =>
        {
            _harmony.PatchAll(typeof(SceneHooks));
            SceneHooks.MainStarted += OnMainStarted;
        });
        _fieldsReady = Guard.Start("Fields", GameFields.Init);
        if (_fieldsReady)
        {
            Guard.Start(ClockPause.Feature, ClockPause.Init);
        }

        string pause = OnOff(Settings.PauseButton);
        string bars = OnOff(Settings.BarClicks);
        Log.LogInfo($"Romance cheats: {_harmony.GetPatchedMethods().Count()} hooks installed; pause button {pause}, bar clicks {bars}");
    }
}
