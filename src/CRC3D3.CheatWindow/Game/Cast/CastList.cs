using CRC.Status;
using CrcMove;

namespace CRC3D3.CheatWindow.Game.Cast;

/// <summary>Cast members of loaded save.</summary>
internal static class CastList
{
    /// <summary>Cast unique names of main heroines, in window order: Kuuru, Tenshin, Egao, Uraraka.</summary>
    private static readonly string[] _mainNames = ["Cool", "Tensin", "Egao", "Uraraka"];

    /// <summary>Reads main heroines first, then other cast members.</summary>
    /// <returns>Empty list if no save is loaded.</returns>
    public static List<CastEntry> Read()
    {
        var list = new List<CastEntry>();
        StatusStore store = GameMain.GameManager == null ? null : GameMain.GameManager.statusStore;
        if (store == null) return list;

        var main = new HashSet<string>();
        foreach (string name in _mainNames)
        {
            MaidStatus status = store.GetMaidStatus(name);
            if (status == null) continue;

            main.Add(status.guid);
            list.Add(new CastEntry(status.guid, Names.Display(status.GetFullName()), true));
        }

        foreach (MaidStatus status in store.MaidStatuses)
        {
            if (!main.Contains(status.guid)) list.Add(new CastEntry(status.guid, Names.Display(status.GetFullName()), false));
        }

        return list;
    }

    /// <summary>Gets status GUID of heroine who is with player now.</summary>
    /// <returns><see langword="null"/> if nobody is with player.</returns>
    public static string CurrentGuid()
    {
        Maid maid = WalkTogether.takingOutMaid;
        return maid == null || maid.maidStatus == null ? null : maid.maidStatus.guid;
    }

    /// <summary>Finds status by GUID.</summary>
    /// <returns><see langword="null"/> if not found or no save is loaded.</returns>
    public static MaidStatus Find(string guid)
    {
        StatusStore store = GameMain.GameManager == null ? null : GameMain.GameManager.statusStore;
        return store?.MaidStatuses.Find(s => s.guid == guid);
    }
}
