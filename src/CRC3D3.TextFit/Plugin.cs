using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using KCES2.Fusebox;

namespace CRC3D3.TextFit;

/// <summary>Fits text that is longer than its fixed CRC3D3 text box, e.g. translated text.</summary>
/// <remarks>Hooks run when CRC3D3 fills a box; no per-frame work. Text that fits keeps its size.</remarks>
[BepInPlugin(Guid, "CRC3D3 Text Fit", Version)]
[BepInProcess("CRC 3D 3.exe")]
public class Plugin : BaseUnityPlugin
{
    /// <summary>Plugin GUID, also Harmony instance ID.</summary>
    // ReSharper disable once MemberCanBePrivate.Global
    public const string Guid = "crc3d3.textfit";

    /// <summary>Plugin version.</summary>
    // ReSharper disable once MemberCanBePrivate.Global
    public const string Version = "0.1.0";

    internal static ManualLogSource Log;

    internal static FeatureGuard Guard;

    private const string HooksFeature = "Hooks";

    /// <remarks>Never dispose: HarmonyX <c>Dispose</c> calls <see cref="Harmony.UnpatchSelf"/>.</remarks>
    private static Harmony _harmony;

    private static void Install(SettingList settings)
    {
        foreach (Box box in Boxes.All)
        {
            box.Bind(settings);
        }

        _harmony.PatchAll(typeof(Boxes.Hooks));
        _harmony.PatchAll(typeof(PictureFit.Hooks));
        Refit.Install();
        int hooks = _harmony.GetPatchedMethods().Count();
        Log.LogInfo($"{hooks} hooks installed; boxes: {string.Join(", ", Boxes.All.Select(b => $"{b.Feature} {(b.IsOn ? "on" : "off")}"))}");
    }

    private void Awake()
    {
        Log = Logger;
        Guard = new FeatureGuard(Log);
        var settings = new SettingList(Config);
        _harmony = new Harmony(Guid);

        Guard.Start(HooksFeature, () => Install(settings));
    }
}
