using CRCRomanceSystem;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CRC3D3.RomanceCheats.Game;

/// <summary>Adds click areas to romance bars, level texts and heart slots.</summary>
/// <remarks>
/// <para>Areas are children of CRC3D3 objects, so they die with romance scene; attach after position change finds them and adds none.</para>
/// <para>Hit sizes: sensitivity level line is 6 px with 11 px row gap under it; play skill bar is 5 px under play name text.
/// Hidden sensitivity rows get their areas too and show them with row.</para>
/// <para>Bars set value on click and drag; heart slots and level texts are steps, so click only.</para>
/// <para>Sensitivity level text area sits on its row, over later siblings of text: area on text itself gets no click, probably because later sibling
/// covers it.</para>
/// </remarks>
internal static class BarTargets
{
    /// <summary>Feature name in plugin guard.</summary>
    public const string Feature = "Bar clicks";

    private const float SensitivityLineBelow = 8f;
    private const float SkillBarAbove = 22f;

    /// <summary>Count of areas new in current attach.</summary>
    private static int _added;

    /// <summary>Adds missing click areas; logs count of new areas.</summary>
    public static void Attach(Panels panels)
    {
        if (!Settings.BarClicks.Value) return;

        _added = 0;
        if (panels.Clock != null) Bar(panels.Clock.RemainingTimeGauge, "TimeLeft", 0f, 0f, TimeLeftClick.Target());
        if (panels.Status != null) Status(panels.Status);
        if (panels.Sensitivity != null) Sensitivity(panels.Sensitivity);
        if (panels.Tokens != null && panels.Tokens.LoveTokenView != null) Hearts(panels.Tokens.LoveTokenView);
        if (_added > 0) Plugin.Log.LogInfo($"Bar clicks: {_added} click areas added");
    }

    private static void Status(StatusPanelControl status)
    {
        AGaugeBase excite = status.ExciteGauge;
        AGaugeBase stamina = status.StaminaGauge;
        Bar(excite, "Arousal", 0f, 0f, StatWrites.Arousal(() => Max(excite, PlayStatusLimits.MaxExcite)));
        Bar(stamina, "Stamina", 0f, 0f, StatWrites.Stamina(() => Max(stamina, PlayStatusLimits.MaxStamina)));
        foreach (KeyValuePair<GrowthParameterType, AGaugeBase> pair in status.GrowthStatusLevelGauges)
        {
            Bar(pair.Value, pair.Key.ToString(), 0f, 0f, StatWrites.Growth(pair.Key));
        }

        LevelGaugeTextView skill = GameFields.SkillGauge(status);
        if (skill == null) return;

        Bar(skill.Gauge, "SkillBar", 0f, SkillBarAbove, StatWrites.SkillProgress());
        Click(GameFields.LevelText(skill), "SkillLevel", false, Level(StatWrites.SkillLevel));
    }

    private static void Sensitivity(BodySensitivityPanelControl panel)
    {
        foreach (KeyValuePair<BodySensitivityStatusType, BodySensitivityGauge> pair in panel.BodySensitivityGauges)
        {
            BodySensitivityGauge gauge = pair.Value;
            if (gauge == null) continue;

            BodySensitivityStatusType part = pair.Key;
            Bar(gauge.SensitivityGauge, $"{part}Value", 0f, 0f, StatWrites.SensitivityValue(part));
            LevelGaugeView level = gauge.SensitivityExpGauge;
            if (level == null) continue;

            Bar(level.Gauge, $"{part}Exp", SensitivityLineBelow, 0f, StatWrites.SensitivityProgress(part));
            Click(GameFields.LevelText(level), $"{part}Level", true, Level(d => StatWrites.SensitivityLevel(part, d)));
        }
    }

    /// <remarks>Slots keep their place when empty; slots past session max get no area.</remarks>
    private static void Hearts(TokenView view)
    {
        RomanceSystemSessionParams session = Romance.Session();
        if (session == null) return;

        GameObject[] slots = GameFields.TokenSlots(view);
        int count = Math.Min(slots.Length, (session.LoveTokenMax + 1) / 2);
        for (int i = 0; i < count; i++)
        {
            GameObject full = slots[i];
            if (full == null) continue;

            int slot = i;
            Click(full.transform.parent, $"Heart{slot}", false, Left(f => StatWrites.LoveTokens(slot, f)));
        }
    }

    private static float Max(AGaugeBase gauge, float fallback) => gauge.MaxGaugeValue > 0 ? gauge.MaxGaugeValue : fallback;

    private static void Bar(Component target, string name, float below, float above, BarTarget bar)
    {
        if (target != null) Keep(ClickArea.AddBar(target.transform, name, below, above, bar));
    }

    private static void Click(Component target, string name, bool onParent, Action<float, PointerEventData.InputButton> clicked)
    {
        if (target != null) Keep(ClickArea.AddClick(target.transform, name, onParent, clicked));
    }

    private static void Keep(ClickArea area)
    {
        if (area != null) _added++;
    }

    private static Action<float, PointerEventData.InputButton> Left(Action<float> set) => (fraction, button) =>
    {
        if (button == PointerEventData.InputButton.Left) set(fraction);
    };

    private static Action<float, PointerEventData.InputButton> Level(Action<int> step) => (_, button) =>
    {
        if (button == PointerEventData.InputButton.Left) step(1);
        else if (button == PointerEventData.InputButton.Right) step(-1);
    };
}
