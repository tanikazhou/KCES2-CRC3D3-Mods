using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using KCES2.Fusebox;

namespace CRC3D3.BugFixes;

/// <summary>Fixes bugs of CRC3D3 game, one setting per fix.</summary>
[BepInPlugin(Guid, "CRC3D3 Bug Fixes", Version)]
[BepInProcess("CRC 3D 3.exe")]
public class Plugin : BaseUnityPlugin
{
    /// <summary>Plugin GUID, also Harmony instance ID.</summary>
    // ReSharper disable once MemberCanBePrivate.Global
    public const string Guid = "crc3d3.bugfixes";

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
        _harmony = new Harmony(Guid);

        Guard.Start(DayEndStall.Feature, () =>
        {
            DayEndStall.Bind(settings);
            _harmony.PatchAll(typeof(DayEndStall.Hooks));
        });

        Guard.Start(RomanceSkillGrowth.Feature, () =>
        {
            RomanceSkillGrowth.Bind(settings);
            _harmony.PatchAll(typeof(RomanceSkillGrowth.Hooks));
        });
    }
}
