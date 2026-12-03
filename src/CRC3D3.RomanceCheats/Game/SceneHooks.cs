using CRCRomanceSystem;
using HarmonyLib;

namespace CRC3D3.RomanceCheats.Game;

/// <summary>Hooks on romance main phase start and session end.</summary>
/// <remarks>
/// <para>Position change ends main phase and starts it again in same session, so main start can run more than once per session.</para>
/// <para>Release: change to pillow talk, session close or romance scene destroy, whichever comes first. Scene destroy is
/// backstop for exits without <see cref="SceneRomanceSystemController.Close"/>; it acts only for controller of active session.</para>
/// <para>Harmony patches: CRC3D3 raises no event at phase start, phase change or scene destroy.
/// <see cref="ARomancePhaseProgressionControllerBase.OnPhaseProgressionEnd"/> comes before only some <see cref="SceneRomanceSystemController.Close"/>
/// calls: <c>RomanceTimeSetControl</c> calls Close directly.</para>
/// </remarks>
internal static class SceneHooks
{
    /// <summary>Feature name in plugin guard.</summary>
    public const string Feature = "Lifetime";

    /// <remarks>Protected override in CRC3D3, so <see langword="nameof"/> cannot name it; declared on <see cref="SceneRomanceSystemController"/>.</remarks>
    private const string OnDestroyName = "OnDestroy";

    /// <summary>Romance scene controller of active session; <see langword="null"/> without session.</summary>
    private static SceneRomanceSystemController _controller;

    /// <summary>Raised at each romance main phase start.</summary>
    public static event Action MainStarted;

    /// <summary>Raised once per session at its end.</summary>
    public static event Action Released;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(RomanceSystemMainController), nameof(RomanceSystemMainController.OnPhaseStart))]
    private static void AfterMainStart() => Plugin.Guard.Run(Feature, static () =>
    {
        SceneRomanceSystemController scene = SceneRomanceSystemController.Instance;
        bool resumed = scene != null && ReferenceEquals(scene, _controller);
        _controller = scene;
        Plugin.Log.LogInfo(resumed ? "Romance main phase start (same session)" : "Romance main phase start (new session)");
        MainStarted?.Invoke();
    });

    [HarmonyPrefix]
    [HarmonyPatch(typeof(RomanceSystemPhaseManager), nameof(RomanceSystemPhaseManager.ChangePhaseObject))]
    private static void BeforeChangePhase(RomanceSystemPhaseObject.RomanceSystemPhaseName phaseName)
    {
        if (phaseName != RomanceSystemPhaseObject.RomanceSystemPhaseName.PillowTalk) return;

        Plugin.Guard.Run(Feature, static () => Release("change to PillowTalk"));
    }

    /// <remarks>Prefix: release runs before CRC3D3 writes session stats back to heroine and unloads romance scene.</remarks>
    [HarmonyPrefix]
    [HarmonyPatch(typeof(SceneRomanceSystemController), nameof(SceneRomanceSystemController.Close))]
    private static void BeforeClose() => Plugin.Guard.Run(Feature, static () => Release("session close"));

    [HarmonyPostfix]
    [HarmonyPatch(typeof(SceneRomanceSystemController), OnDestroyName)]
    private static void AfterSceneDestroy(SceneRomanceSystemController __instance)
    {
        if (!ReferenceEquals(__instance, _controller)) return;

        Plugin.Guard.Run(Feature, static () => Release("romance scene destroy"));
    }

    private static void Release(string cause)
    {
        if (_controller == null) return;

        _controller = null;
        Plugin.Log.LogInfo($"Romance session release: {cause}");
        Released?.Invoke();
    }
}
