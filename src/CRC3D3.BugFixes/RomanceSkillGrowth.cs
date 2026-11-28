using BepInEx.Configuration;
using CRC.Database;
using CRCRomanceSystem;
using HarmonyLib;
using KCES2.Fusebox;

namespace CRC3D3.BugFixes;

/// <summary>Gives play skill experience to romance commands whose table row has none.</summary>
/// <remarks>
/// <para>
/// Romance play table gives play skill experience only in missionary and doggy style plays, so other positions stay at skill level 1
/// and their skill level texts never play. Fix fills rows whose two skill values are 0 with <see cref="SkillGrowthRule"/>.
/// </para>
/// <para>
/// <see cref="CommandInfoCreator.CreateCommandInfoReadData"/> is only reader of the two record fields. It copies them into struct
/// <see cref="CommandPlaySkillEffect"/> of each <see cref="CommandInfo"/>, called from <see cref="RomancePlayDatabase.OnAfterCsvInitialize"/>
/// in same table load. Load runs once, after plugin start, so prefix on that method is first point where records exist and last one
/// before copy.
/// </para>
/// </remarks>
internal static class RomanceSkillGrowth
{
    internal const string Feature = "RomanceSkillGrowth";

    private static ConfigEntry<bool> _enabled;

    internal static void Bind(SettingList settings) =>
        _enabled = settings.Bind("Fixes", "RomanceSkillGrowth", true,
            "Gives play skill experience to every romance position, with the values of missionary sex. Off: most positions stay at skill level 1. "
            + "Takes effect at next CRC3D3 start.");

    private static void FillTable(RomancePlayDatabase database)
    {
        var enabledPlays = new HashSet<int>();
        foreach (RomancePlayInfoRecord play in database.plays.EnumerateEnabledData())
        {
            if (play != null) enabledPlays.Add(play.playId);
        }

        var before = new HashSet<int>();
        var after = new HashSet<int>();
        var perType = new SortedDictionary<string, int>(StringComparer.Ordinal);
        int filled = 0;
        int filledInEnabled = 0;
        int lastStage = 0;
        foreach (RomanceCommandInfoRecord record in database.commands.EnumerateEnabledData())
        {
            if (record == null) continue;

            if (HasSkillExp(record)) before.Add(record.parentPlayInfoId);
            if (SkillGrowthRule.Fill(record.commandTypeString, record.group, ref record.playSkillExpOnCommandStart, ref record.playSkillExpPerSec))
            {
                filled++;
                if (enabledPlays.Contains(record.parentPlayInfoId)) filledInEnabled++;
                if (record.playSkillExpOnCommandStart == SkillGrowthRule.LastStageClimax) lastStage++;
                perType.TryGetValue(record.commandTypeString, out int count);
                perType[record.commandTypeString] = count + 1;
            }

            if (HasSkillExp(record)) after.Add(record.parentPlayInfoId);
        }

        before.IntersectWith(enabledPlays);
        after.IntersectWith(enabledPlays);
        Plugin.Log.LogInfo($"Romance skill growth: filled {filled} commands ({filledInEnabled} in enabled plays, {lastStage} climaxes at {SkillGrowthRule.LastStageClimax}): "
            + string.Join(", ", perType.Select(static p => $"{p.Key} {p.Value}"))
            + $"; enabled plays with skill experience {before.Count} -> {after.Count} of {enabledPlays.Count}");
    }

    private static bool HasSkillExp(RomanceCommandInfoRecord record) => record.playSkillExpOnCommandStart != 0f || record.playSkillExpPerSec != 0f;

    internal static class Hooks
    {
        /// <summary>Fills command records before command list copies their values.</summary>
        [HarmonyPrefix]
        [HarmonyPatch(typeof(RomancePlayDatabase), nameof(RomancePlayDatabase.OnAfterCsvInitialize))]
        private static void BeforeInitialize(RomancePlayDatabase __instance)
        {
            if (Plugin.Guard.IsOff(Feature)) return;

            if (!_enabled.Value)
            {
                Plugin.Log.LogInfo("Romance skill growth fix off: table values kept");
                return;
            }

            try
            {
                FillTable(__instance);
            }
            catch (Exception e)
            {
                Plugin.Guard.Fail(Feature, e);
            }
        }
    }
}
