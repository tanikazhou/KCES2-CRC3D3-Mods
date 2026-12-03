using CRC.UI;
using CRC3D3.CheatWindow.View;
using CrcMove.Controller;
using HarmonyLib;
using Scourt.Utility;
using UnityEngine;

namespace CRC3D3.CheatWindow.Game.Input;

/// <summary>Guard of two CRC3D3 R key actions while window is open.</summary>
/// <remarks>
/// Both read R outside CRC3D3 input layers: <c>PlayerMoveController.Update</c> resets camera on R, <c>EventPointsSpeechBubble.Update</c> opens
/// romance information on R. Typing R in window field would trigger both. Camera reset prefix runs each frame while R is held, and blocks only
/// calls while R is held: CRC3D3 also resets camera at camera setup and camera mode change.
/// </remarks>
[HarmonyPatch]
internal static class KeyGuard
{
    /// <summary>Feature name in plugin guard.</summary>
    public const string Feature = "Key guard";

    private static bool _logged;

    [HarmonyPrefix]
    [HarmonyPatch(typeof(PlayerMoveController), nameof(PlayerMoveController.ResetCameraPosition))]
    private static bool BeforeResetCamera() => !InputUtility.GetKey(KeyCode.R) || Allow("camera reset");

    [HarmonyPrefix]
    [HarmonyPatch(typeof(EventPointsSpeechBubble), "RomanceInformationOpen")]
    private static bool BeforeRomanceInformation() => Allow("romance information");

    /// <summary>Lets action run if window is closed; logs first block.</summary>
    /// <returns><see langword="true"/> to run CRC3D3 method.</returns>
    private static bool Allow(string action)
    {
        if (!MainWindow.IsOpen) return true;

        if (!_logged) Plugin.Log.LogInfo($"Key guard: R {action} blocked while window is open");
        _logged = true;
        return false;
    }
}
