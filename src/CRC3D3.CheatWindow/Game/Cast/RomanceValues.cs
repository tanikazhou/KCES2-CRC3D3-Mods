using CRC.Database;
using CRC.Status;
using CRCRomanceSystem;
using WfSystem;

namespace CRC3D3.CheatWindow.Game.Cast;

/// <summary>Romance values stored on cast member: Lust, Service, Perversion, Masochism levels, fetishes.</summary>
/// <remarks>
/// During romance play, scene end writes session values back over these (<see cref="RomanceSessionMaidStatusSync.WriteFromSessionToMaid"/>),
/// so window offers no write then (<see cref="IsSessionActive"/>).
/// </remarks>
internal static class RomanceValues
{
    /// <summary>Names of four romance level values, in window order.</summary>
    public static readonly string[] LevelNames = ["Lust", "Service", "Perversion", "Masochism"];

    /// <summary>Determines whether romance play runs.</summary>
    public static bool IsSessionActive() => SceneRomanceSystemController.Instance != null;

    /// <summary>Gets four romance level systems in <see cref="LevelNames"/> order; entry is <see langword="null"/> if cast member has none.</summary>
    public static ExpSystem[] Levels(MaidStatus status) => [status.lust, status.service, status.perversion, status.masochism];

    /// <summary>Gets enabled fetish names of CRC3D3 table, in id order.</summary>
    public static List<string> FetishNames() =>
        [.. CsvInstances.RomanceSexPersonalityDatabase.sexPersonalities.GetEnabledDataList().OrderBy(d => d.id).Select(d => d.name)];

    /// <summary>Determines whether cast member has fetish unlocked: entry with level 1 or more.</summary>
    public static bool IsUnlocked(MaidStatus status, string name) => status.TryGetSexPersonality(name, out ExpSystem exp) && exp != null && exp.level >= 1;

    /// <summary>Sets romance level; same level keeps EXP inside level, new level starts at its start; logs each change.</summary>
    /// <param name="guid">Cast member GUID.</param>
    /// <param name="index">Index in <see cref="LevelNames"/>.</param>
    /// <param name="level">Wanted level.</param>
    public static void SetLevel(string guid, int index, int level)
    {
        MaidStatus status = CastList.Find(guid);
        ExpSystem exp = Levels(status)[index];
        if (exp == null) return;

        long keep = Model.LevelWrite.ExpToKeep(exp.level, level, exp.currentXP);
        CastValues.Write($"{LevelNames[index]} {status.GetFullName()}", exp, level, keep);
    }

    /// <summary>Unlocks fetish at level 1, or removes its entry.</summary>
    /// <remarks>
    /// Unlock makes entry as scene end does (<c>GetOrCreateSexPersonalityForWrite</c>). Lock removes entry: romance start makes session
    /// fetish from every entry, also one at level 0 (<c>CopySexPersonalityFromMaid</c>).
    /// </remarks>
    public static void SetFetish(string guid, string name, bool unlocked)
    {
        MaidStatus status = CastList.Find(guid);
        string key = MaidStatus.SexPersonalityExpPrefix + name;
        bool before = IsUnlocked(status, name);
        if (unlocked)
        {
            if (!status.TryGetSexPersonality(name, out ExpSystem exp) || exp == null)
            {
                exp = new ExpSystem();
                exp.SetXPTableReference(RomanceExpSystemTables.SexPersonalityRelativeXPTable);
                status.levelParameters[key] = exp;
            }

            if (exp.level < 1) exp.level = 1;
        }
        else
        {
            status.levelParameters.Remove(key);
        }

        Plugin.Log.LogInfo(Model.ChangeLine.For($"Fetish {name} {status.GetFullName()}", Text(before), Text(IsUnlocked(status, name))));
    }

    private static string Text(bool unlocked) => unlocked ? "unlocked" : "locked";
}
