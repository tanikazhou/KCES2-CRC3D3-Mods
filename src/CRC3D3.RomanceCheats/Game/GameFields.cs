using System.Reflection;
using CRC;
using CRCRomanceSystem;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace CRC3D3.RomanceCheats.Game;

/// <summary>Private fields of CRC3D3 romance panels.</summary>
/// <remarks>Made in <see cref="Init"/>, inside guard start: missing field turns feature off there.</remarks>
internal static class GameFields
{
    /// <remarks>Play clock is private field of <see cref="PlayTimeManager"/> without getter.</remarks>
    private static AccessTools.FieldRef<PlayTimeManager, GameClockManager> _clock;

    /// <remarks>Private in CRC3D3: <see cref="StatusPanelControl"/> has no getter for it.</remarks>
    private static AccessTools.FieldRef<StatusPanelControl, LevelGaugeTextView> _skillGauge;

    /// <remarks>Private in CRC3D3: <see cref="LevelGaugeView"/> has only a private setter for level text.</remarks>
    private static AccessTools.FieldRef<LevelGaugeView, TMP_Text> _levelText;

    /// <remarks>Private in CRC3D3 without getter; <c>TokenView.TokenImage</c> is private nested class, so no typed delegate.</remarks>
    private static FieldInfo _tokenImages;

    private static FieldInfo _tokenImage;

    /// <summary>Creates field access; throws if CRC3D3 lacks field.</summary>
    public static void Init()
    {
        _clock = AccessTools.FieldRefAccess<PlayTimeManager, GameClockManager>("clockManager");
        _skillGauge = AccessTools.FieldRefAccess<StatusPanelControl, LevelGaugeTextView>("skillNameGauge");
        _levelText = AccessTools.FieldRefAccess<LevelGaugeView, TMP_Text>("levelText");
        _tokenImages = AccessTools.Field(typeof(TokenView), "tokenImages") ?? throw new MissingFieldException(nameof(TokenView), "tokenImages");
        Type element = _tokenImages.FieldType.GetElementType() ?? throw new MissingFieldException(nameof(TokenView), "tokenImages element");
        _tokenImage = AccessTools.Field(element, "tokenImage") ?? throw new MissingFieldException(element.Name, "tokenImage");
    }

    /// <summary>Gets play clock of romance time manager.</summary>
    public static GameClockManager Clock(PlayTimeManager manager) => _clock(manager);

    /// <summary>Gets play skill gauge of status panel.</summary>
    public static LevelGaugeTextView SkillGauge(StatusPanelControl status) => _skillGauge(status);

    /// <summary>Gets level text of level gauge.</summary>
    public static TMP_Text LevelText(LevelGaugeView gauge) => _levelText(gauge);

    /// <summary>Gets full heart object of each token slot, left to right.</summary>
    /// <param name="view">Love token view.</param>
    /// <returns>Heart objects; empty if view has no slots.</returns>
    public static GameObject[] TokenSlots(TokenView view)
    {
        if (_tokenImages.GetValue(view) is not Array slots) return [];

        var result = new GameObject[slots.Length];
        for (int i = 0; i < slots.Length; i++)
        {
            object slot = slots.GetValue(i);
            result[i] = slot == null ? null : (GameObject)_tokenImage.GetValue(slot);
        }

        return result;
    }
}
