using CRC.Status;
using CRC3D3.CheatWindow.Model;
using WfSystem;

namespace CRC3D3.CheatWindow.Game.Cast;

/// <summary>Values of one cast member: read, bond, heroine level, dating, Emotions.</summary>
internal static class CastValues
{
    /// <summary>Emotion parameters in window order: hot, relax, romantic, erotic.</summary>
    public static readonly MaidMoodParameter[] Emotions =
        [MaidMoodParameter.Hot, MaidMoodParameter.Relax, MaidMoodParameter.Romantic, MaidMoodParameter.Erotic];

    /// <summary>Player flag that CRC3D3 scripts set at dating start, per main heroine cast name (<c>?3_kan_root.ks</c>, <c>crc_op_main.ks</c>).</summary>
    private static readonly Dictionary<string, string> _loverFlags = new()
    {
        ["Tensin"] = "天真爛漫＿恋人",
        ["Cool"] = "クール＿恋人",
        ["Egao"] = "笑顔＿恋人",
        ["Uraraka"] = "麗らか＿恋人",
    };

    /// <summary>Reads values of cast member.</summary>
    /// <returns><see langword="null"/> if cast member or player relation data does not exist.</returns>
    public static CastSnapshot Read(string guid)
    {
        MaidStatus status = CastList.Find(guid);
        if (status == null || GameBusy.Player() == null || status.kizuna == null) return null;

        ExpSystem heroine = status.selectedHeroineClass?.expSystem;
        return new CastSnapshot
        {
            Name = Names.Display(status.GetFullName()),
            IsDating = status.isDating,
            Bond = Level(status.kizuna),
            BondToday = status.dailyKizunaXP,
            HeroineLevel = heroine == null ? null : Level(heroine),
        };
    }

    /// <summary>Sets bond level and EXP inside level.</summary>
    public static void SetBond(string guid, int level, long exp)
    {
        MaidStatus status = CastList.Find(guid);
        Write($"Bond {status.GetFullName()}", status.kizuna, level, exp);
    }

    /// <summary>Sets heroine class level and EXP inside level.</summary>
    public static void SetHeroineLevel(string guid, int level, long exp)
    {
        MaidStatus status = CastList.Find(guid);
        Write($"Heroine level {status.GetFullName()}", status.selectedHeroineClass.expSystem, level, exp);
    }

    /// <summary>Determines whether cast member is main heroine with dating toggle.</summary>
    public static bool CanToggleDating(string guid)
    {
        MaidStatus status = CastList.Find(guid);
        return status?.castActor != null && _loverFlags.ContainsKey(status.castActor.uniqueName);
    }

    /// <summary>Starts or ends dating with two writes of CRC3D3 scripts.</summary>
    /// <remarks>On: <c>SetManFlag('&lt;heroine&gt;＿恋人', 1)</c> and <c>SetMaidStatus(name, '交際フラグ', true)</c>. Off: flag removed, dating false.
    /// No CRC3D3 script or class reads lover flag; plugin writes it as scripts do.</remarks>
    public static void SetDating(string guid, bool dating)
    {
        MaidStatus status = CastList.Find(guid);
        PlayerStatus player = GameBusy.Player();
        string flag = _loverFlags[status.castActor.uniqueName];
        bool before = status.isDating;
        if (dating) player.flags[flag] = "1";
        else player.flags.Remove(flag);

        status.isDating = dating;
        Plugin.Log.LogInfo(ChangeLine.For($"Dating {status.GetFullName()}", before ? "yes" : "no", status.isDating ? "yes" : "no") + $" (flag {flag} {(dating ? "set" : "removed")})");
    }

    /// <summary>Reads four Emotions in <see cref="Emotions"/> order.</summary>
    public static int[] ReadEmotions(string guid)
    {
        PlayerStatus player = GameBusy.Player();
        return [.. Emotions.Select(p => player.GetMaidMoodValue(guid, p))];
    }

    /// <summary>Sets four Emotions; value only, no bond gain (<see cref="PlayerStatus.SetMaidMoodValue"/>).</summary>
    /// <param name="guid">Cast member GUID.</param>
    /// <param name="values">Values in <see cref="Emotions"/> order.</param>
    public static void SetEmotions(string guid, long[] values)
    {
        PlayerStatus player = GameBusy.Player();
        string before = EmotionText(guid);
        for (int i = 0; i < Emotions.Length; i++) player.SetMaidMoodValue(guid, Emotions[i], (int)values[i]);
        Plugin.Log.LogInfo(ChangeLine.For($"Emotions {CastList.Find(guid).GetFullName()}", before, EmotionText(guid)));
    }

    /// <summary>Moves four Emotions to targets as gain (<see cref="PlayerStatus.AddMaidMoodValue"/>): positive gain counts for bond at day end.</summary>
    /// <param name="guid">Cast member GUID.</param>
    /// <param name="targets">Wanted values in <see cref="Emotions"/> order.</param>
    public static void AddEmotions(string guid, long[] targets)
    {
        PlayerStatus player = GameBusy.Player();
        string before = EmotionText(guid);
        bool lowered = false;
        for (int i = 0; i < Emotions.Length; i++)
        {
            long delta = EmotionDelta.ForAdd(player.GetMaidMoodValue(guid, Emotions[i]), targets[i]);
            if (delta == 0) continue;

            lowered |= delta < 0;
            player.AddMaidMoodValue(guid, Emotions[i], delta);
        }

        string line = ChangeLine.For($"Emotions as gain {CastList.Find(guid).GetFullName()}", before, EmotionText(guid));
        Plugin.Log.LogInfo(lowered ? $"{line} (lowered values count nothing for bond)" : line);
    }

    /// <summary>Gets log text of four Emotions.</summary>
    public static string EmotionText(string guid)
    {
        int[] v = ReadEmotions(guid);
        return $"hot {v[0]}, relax {v[1]}, romantic {v[2]}, erotic {v[3]}";
    }

    /// <summary>Gets level value of level system.</summary>
    public static LevelValue Level(ExpSystem exp) => new(exp.level, exp.currentXP, exp.level < exp.maxLevel ? exp.GetNextLevelXP(exp.level) : 0, exp.maxLevel);

    /// <summary>Writes total EXP for clamped level and EXP inside level; logs before and after.</summary>
    public static void Write(string target, ExpSystem exp, int level, long expInLevel)
    {
        string before = Level(exp).Text;
        level = Math.Min(Math.Max(level, exp.minLevel), exp.maxLevel);
        exp.totalXP = LevelWrite.TotalXP(exp.GetRequiredTotalXP(level), exp.GetNextLevelXP(level), level >= exp.maxLevel, expInLevel);
        Plugin.Log.LogInfo(ChangeLine.For(target, before, Level(exp).Text));
    }
}
