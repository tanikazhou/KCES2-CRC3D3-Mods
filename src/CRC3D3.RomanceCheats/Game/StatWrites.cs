using CRC3D3.RomanceCheats.Model;
using CRCRomanceSystem;

namespace CRC3D3.RomanceCheats.Game;

/// <summary>Bar targets of romance values, level steps and love token clicks.</summary>
/// <remarks>
/// <para><see cref="PlayGrowthParameter.SetExp"/> clamps to 0..9999, <see cref="BodySensitivityParameter.SetValue"/> clamps to level minimum..300;
/// CRC3D3 session sync (<see cref="RomanceSessionMaidStatusSync"/>) uses same calls.</para>
/// <para>Status and token panels read session in their <c>Update</c>. Command unlock conditions and sensitivity gauges read whole display values
/// only after <see cref="PlayController.RefreshCommandButtonDisabledStates"/> or <see cref="PlayController.UpdateBodySensitivityStatusUI"/>;
/// latter makes new dictionaries and ends with command refresh. Drag writes on each pointer move, so refresh runs only if shown value
/// changes.</para>
/// </remarks>
internal static class StatWrites
{
    /// <remarks><see cref="PlayGrowthParameter.SetExp"/> clamps to this; CRC3D3 has no constant for it.</remarks>
    private const float MaxGrowthExp = 9999f;

    /// <summary>Gets arousal target.</summary>
    /// <param name="max">Bar max.</param>
    public static BarTarget Arousal(Func<float> max) => new(
        "Arousal",
        () => Status()?.ExciteValue.ToString("0.#"),
        fraction =>
        {
            PlayStatus status = Status();
            if (status == null) return;

            float old = status.ExciteValue;
            status.ExciteValue = ClickMath.ValueAt(fraction, 0f, max());
            if (ClickMath.ShownChanged(old, status.ExciteValue)) RefreshCommands();
        });

    /// <summary>Gets stamina target.</summary>
    /// <param name="max">Bar max.</param>
    public static BarTarget Stamina(Func<float> max) => new(
        "Stamina",
        () => Status()?.StaminaValue.ToString("0.#"),
        fraction => Status()?.StaminaValue = ClickMath.ValueAt(fraction, 0f, max()));

    /// <summary>Gets growth EXP target.</summary>
    /// <param name="type">Growth stat.</param>
    public static BarTarget Growth(GrowthParameterType type) => new(
        type.ToString(),
        () => Growth(type, out PlayGrowthParameter growth) ? growth.TotalExp.ToString("0.#") : null,
        fraction =>
        {
            if (Growth(type, out PlayGrowthParameter growth)) growth.SetExp(ClickMath.ValueAt(fraction, 0f, MaxGrowthExp));
        });

    /// <summary>Gets body part sensitivity value target.</summary>
    /// <param name="part">Body part.</param>
    public static BarTarget SensitivityValue(BodySensitivityStatusType part) => new(
        $"{part} sensitivity",
        () => Part(part, out BodySensitivityParameter sensitivity)
            ? $"{sensitivity.Value:0.#} (level {sensitivity.Level} minimum {BodySensitivityLimits.GetMinSensitivity(sensitivity.Level)})"
            : null,
        fraction =>
        {
            if (!Part(part, out BodySensitivityParameter sensitivity)) return;

            float old = sensitivity.Value;
            float min = BodySensitivityLimits.GetMinSensitivity(sensitivity.Level);
            sensitivity.SetValue(ClickMath.ValueAt(fraction, min, BodySensitivityLimits.MaxSensitivity));
            if (ClickMath.ShownChanged(old, sensitivity.Value)) RefreshParts();
        });

    /// <summary>Gets body part sensitivity progress target, inside current level.</summary>
    /// <param name="part">Body part.</param>
    public static BarTarget SensitivityProgress(BodySensitivityStatusType part) => new(
        $"{part} sensitivity EXP",
        () => Part(part, out BodySensitivityParameter s) ? ExpText(s.TotalExp, s.Level, s.DisplayExp, s.ExpToNextLevel) : null,
        fraction =>
        {
            if (!Part(part, out BodySensitivityParameter s)) return;
            if (!TryProgress(s.TotalExp, s.DisplayExp, s.ExpToNextLevel, fraction, out float target)) return;

            int oldExp = s.DisplayExp;
            int oldLevel = s.Level;
            s.SetExp(target);
            if (s.DisplayExp != oldExp || s.Level != oldLevel) RefreshParts();
        });

    /// <summary>Gets play skill progress target, inside current level.</summary>
    public static BarTarget SkillProgress() => new(
        "Play skill EXP",
        () => Romance.Session() == null ? null
            : SkillIfAny(out PlaySkillParameter s) ? ExpText(s.TotalExp, s.Level, s.DisplayExp, s.ExpToNextLevel) : "no entry",
        fraction =>
        {
            if (Skill(out PlaySkillParameter s) && TryProgress(s.TotalExp, s.DisplayExp, s.ExpToNextLevel, fraction, out float target)) s.SetExp(target);
        });

    /// <summary>Raises or lowers body part sensitivity level by one; logs it.</summary>
    /// <param name="part">Body part.</param>
    /// <param name="delta">+1 or -1.</param>
    public static void SensitivityLevel(BodySensitivityStatusType part, int delta)
    {
        string name = $"{part} sensitivity level";
        if (!Part(part, out BodySensitivityParameter sensitivity))
        {
            Plugin.Log.LogInfo(ChangeLine.For(name, null, null, false));
            return;
        }

        int old = sensitivity.Level;
        sensitivity.SetLevel(old + delta);
        if (Blocked(name, old, sensitivity.Level)) return;

        RefreshParts();
        Plugin.Log.LogInfo($"{name} set: {old} -> {sensitivity.Level} (value {sensitivity.Value:0.#})");
    }

    /// <summary>Raises or lowers play skill level by one; logs it.</summary>
    /// <param name="delta">+1 or -1.</param>
    public static void SkillLevel(int delta)
    {
        const string name = "Play skill level";
        if (!Skill(out PlaySkillParameter skill))
        {
            Plugin.Log.LogInfo(ChangeLine.For(name, null, null, false));
            return;
        }

        int old = skill.Level;
        skill.SetLevel(old + delta);
        if (Blocked(name, old, skill.Level)) return;

        Plugin.Log.LogInfo($"{name} set: {old} -> {skill.Level}");
    }

    /// <summary>Sets love token count for click on heart slot; logs it.</summary>
    /// <param name="slot">Heart index from left, 0-based.</param>
    /// <param name="fraction">Click place on heart, 0..1.</param>
    public static void LoveTokens(int slot, float fraction)
    {
        RomanceSystemSessionParams session = Romance.Session();
        if (session == null)
        {
            Plugin.Log.LogInfo(ChangeLine.For("Love Token", null, null, false));
            return;
        }

        int old = session.LoveTokenCount;
        session.LoveTokenCount = TokenClick.Count(slot, fraction >= 0.5f, old, session.LoveTokenMax);
        RefreshCommands();
        Plugin.Log.LogInfo($"Love Token set: {old} -> {session.LoveTokenCount} of {session.LoveTokenMax}");
    }

    private static PlayStatus Status() => Romance.Session()?.PlayStatus;

    private static bool Growth(GrowthParameterType type, out PlayGrowthParameter growth)
    {
        growth = null;
        PlayGrowthStatus status = Romance.Session()?.PlayGrowthStatus;
        return status != null && status.TryGetParameter(type, out growth);
    }

    private static bool Part(BodySensitivityStatusType part, out BodySensitivityParameter sensitivity)
    {
        sensitivity = null;
        BodySensitivityStatus status = Romance.Session()?.BodySensitivityStatus;
        return status != null && status.TryGetParameter(part, out sensitivity);
    }

    /// <remarks>Entry exists after first EXP of play; <see cref="PlaySkillStatus.GetOrCreate"/> makes it as CRC3D3 does.</remarks>
    private static bool Skill(out PlaySkillParameter skill)
    {
        RomanceSystemSessionParams session = Romance.Session();
        skill = session?.PlaySkillStatus == null || session.PlayInfo == null ? null : session.PlaySkillStatus.GetOrCreate(session.PlayInfo.PlayId);
        return skill != null;
    }

    /// <remarks>Read only: CRC3D3 writes each entry to heroine at scene end, so read makes no entry.</remarks>
    private static bool SkillIfAny(out PlaySkillParameter skill)
    {
        skill = null;
        RomanceSystemSessionParams session = Romance.Session();
        return session?.PlaySkillStatus != null && session.PlayInfo != null && session.PlaySkillStatus.TryGetParameter(session.PlayInfo.PlayId, out skill);
    }

    /// <remarks>
    /// At max level, <see cref="RomanceExpValue.DisplayExp"/> equals <see cref="RomanceExpValue.ExpToNextLevel"/>: CRC3D3 shows bar full,
    /// and no progress exists to set.
    /// </remarks>
    private static bool TryProgress(float totalExp, int displayExp, int expToNextLevel, float fraction, out float target)
    {
        target = 0f;
        if (displayExp >= expToNextLevel) return false;

        target = ClickMath.ProgressExp(fraction, ClickMath.LevelStartExp(totalExp, displayExp), expToNextLevel);
        return true;
    }

    /// <summary>Logs level step that changed nothing.</summary>
    /// <returns><see langword="true"/> if level did not change.</returns>
    /// <remarks><see cref="RomanceExpValue.SetLevel"/> clamps to 1..max level, so step past limit keeps level.</remarks>
    private static bool Blocked(string name, int before, int after)
    {
        if (after != before) return false;

        Plugin.Log.LogInfo($"{name} unchanged: at level {after}, its limit");
        return true;
    }

    private static string ExpText(float total, int level, int shown, int toNext) => $"total {total:0.#}, level {level} at {shown}/{toNext}";

    private static void RefreshCommands()
    {
        PlayController play = PlayController.Active;
        if (play != null) play.RefreshCommandButtonDisabledStates();
    }

    private static void RefreshParts()
    {
        PlayController play = PlayController.Active;
        if (play != null) play.UpdateBodySensitivityStatusUI();
    }
}
