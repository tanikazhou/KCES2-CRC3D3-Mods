using BepInEx.Configuration;
using HarmonyLib;
using KCES2.Fusebox;
using Script;

namespace CRC3D3.BugFixes;

/// <summary>Lets day end script go on when its wait ends while line still types.</summary>
/// <remarks>
/// <para>
/// <c>1day_end_start.ks</c> runs in <c>@AdvMode auto</c>, which turns message input and auto mode off.
/// <c>@wait time=1000 skip=false</c> follows each line. When wait ends, <see cref="ADVKagManager.Exec"/> sees text animation still playing,
/// finishes it and returns without next tag. Nothing calls it again, so script stops.
/// </para>
/// <para>
/// Line types at (characters - 1) x 30 ms at default text speed, so a line over about 34 characters stops script.
/// Postfix calls <see cref="ADVKagManager.Exec"/> once more in that case only: wait finished, input off, call only finished animation.
/// </para>
/// </remarks>
internal static class DayEndStall
{
    internal const string Feature = "DayEndStall";

    private static readonly AccessTools.FieldRef<BaseKagManager, IWaitItem> _execWaitItem =
        AccessTools.FieldRefAccess<BaseKagManager, IWaitItem>("execWaitItem");

    private static ConfigEntry<bool> _enabled;

    private static bool _inRetry;

    internal static void Bind(SettingList settings) =>
        _enabled = settings.Bind("Fixes", "DayEndStall", true,
            "Lets the day end go on when a line is still typing at the end of its wait. Off: the day end can stop for good after its first line.");

    internal static class Hooks
    {
        /// <summary>Notes whether this call comes from finished wait while line still types and input is off.</summary>
        [HarmonyPrefix]
        [HarmonyPatch(typeof(ADVKagManager), nameof(ADVKagManager.Exec))]
        private static void BeforeExec(ADVKagManager __instance, out bool __state)
        {
            __state = false;
            if (_inRetry || Plugin.Guard.IsOff(Feature) || !_enabled.Value) return;

            try
            {
                IWaitItem wait = _execWaitItem(__instance);
                AdvSystem.MessageManager messages = __instance.messageManager;
                __state = wait is { isFinished: true } && messages != null && !messages.enableInput && messages.isPlayingTextAnimation;
            }
            catch (Exception e)
            {
                Plugin.Guard.Fail(Feature, e);
            }
        }

        /// <summary>Runs next tag when call only finished text animation.</summary>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(ADVKagManager), nameof(ADVKagManager.Exec))]
        private static void AfterExec(ADVKagManager __instance, bool __result, bool __state)
        {
            if (!__state || !__result) return;

            try
            {
                if (__instance.messageManager.isPlayingTextAnimation) return;

                _inRetry = true;
                __instance.Exec();
                Plugin.Log.LogInfo("Day end stall: line still typed at end of wait; script continued");
            }
            catch (Exception e)
            {
                Plugin.Guard.Fail(Feature, e);
            }
            finally
            {
                _inRetry = false;
            }
        }
    }
}
