using CRC.Status;
using CRC3D3.CheatWindow.Model;

namespace CRC3D3.CheatWindow.Game.Global;

/// <summary>Global values of loaded save: read and write through CRC3D3 clamping properties.</summary>
internal static class GlobalValues
{
    /// <summary>Highest EC (<see cref="GlobalStatus.empireCredits"/> clamp).</summary>
    public const long MaxCredits = 99_999_999_999;

    /// <summary>Highest prize points (<see cref="MiniGameStatus_Global.prizesPoints"/> clamp).</summary>
    public const long MaxPrizePoints = 999_999_999;

    /// <summary>Highest skill points (<see cref="PlayerStatus.skillPoints"/> clamp).</summary>
    public const long MaxSkillPoints = 99_999;

    /// <summary>Highest influence (<see cref="BaseStatus.influencePoint"/> clamp).</summary>
    public const long MaxInfluence = 99_999_999;

    /// <summary>Highest town visitor count (<see cref="GlobalStatus.hot"/> and other three).</summary>
    public const long MaxVisitors = 999_999_999;

    /// <summary>Reads all global values.</summary>
    /// <returns><see langword="null"/> if no save is loaded.</returns>
    public static GlobalSnapshot Read()
    {
        GlobalStatus global = GameBusy.Global();
        PlayerStatus player = GameBusy.Player();
        return global == null || player == null ? null : new GlobalSnapshot
        {
            Credits = global.empireCredits,
            PrizePoints = global.miniGameStatus.prizesPoints,
            ActionPoints = player.actionPoints,
            MaxActionPoints = player.maxActionPoints,
            SkillPoints = player.skillPoints,
            Influence = player.influencePoint,
            Hot = global.hot,
            Relax = global.relax,
            Romantic = global.romantic,
            Erotic = global.erotic,
        };
    }

    /// <summary>Sets EC.</summary>
    public static void SetCredits(long value)
    {
        GlobalStatus global = GameBusy.Global();
        long before = global.empireCredits;
        global.empireCredits = value;
        Log("EC", before, global.empireCredits);
    }

    /// <summary>Sets prize points.</summary>
    public static void SetPrizePoints(long value)
    {
        MiniGameStatus_Global status = GameBusy.Global().miniGameStatus;
        long before = status.prizesPoints;
        status.prizesPoints = value;
        Log("Prize points", before, status.prizesPoints);
    }

    /// <summary>Fills Action Points to max, as CRC3D3 day start does.</summary>
    public static void FillActionPoints()
    {
        PlayerStatus player = GameBusy.Player();
        int before = player.actionPoints;
        player.actionPoints = player.maxActionPoints;
        Log("Action Points", before, player.actionPoints);
        RefreshPointsDisplay(player.actionPoints);
    }

    /// <summary>Sets skill points.</summary>
    public static void SetSkillPoints(long value)
    {
        PlayerStatus player = GameBusy.Player();
        int before = player.skillPoints;
        player.skillPoints = (int)value;
        Log("Skill points", before, player.skillPoints);
    }

    /// <summary>Sets influence of player; Reception does guest rank up from it.</summary>
    public static void SetInfluence(long value)
    {
        PlayerStatus player = GameBusy.Player();
        int before = player.influencePoint;
        player.influencePoint = (int)value;
        Log("Influence", before, player.influencePoint);
    }

    /// <summary>Sets four town visitor counts.</summary>
    public static void SetVisitors(long hot, long relax, long romantic, long erotic)
    {
        GlobalStatus global = GameBusy.Global();
        string before = Visitors(global);
        global.hot = (int)hot;
        global.relax = (int)relax;
        global.romantic = (int)romantic;
        global.erotic = (int)erotic;
        Plugin.Log.LogInfo(ChangeLine.For("Town visitors", before, Visitors(global)));
    }

    /// <summary>Redraws Action Points display under clock, as CRC3D3 does when clock window opens.</summary>
    /// <remarks>
    /// Display reads value only in <see cref="ShowRomancePoints.Show"/>;
    /// <see cref="ShowRomancePoints.RomancePointsUpdate"/> redraws it without changing its visibility.
    /// </remarks>
    private static void RefreshPointsDisplay(int points)
    {
        ShowRomancePoints display = GameMain.GameManager == null || GameMain.GameManager.gameUI == null ? null : GameMain.GameManager.gameUI.showRomancePoints;
        if (display == null)
        {
            Plugin.Log.LogInfo("Action Points display not found, not redrawn");
            return;
        }

        display.RomancePointsUpdate(points);
        Plugin.Log.LogInfo($"Action Points display redrawn: {points}");
    }

    private static string Visitors(GlobalStatus g) => $"hot {g.hot}, relax {g.relax}, romantic {g.romantic}, erotic {g.erotic}";

    private static void Log(string target, long before, long after) =>
        Plugin.Log.LogInfo(ChangeLine.For(target, NumberText.Format(before), NumberText.Format(after)));
}
