using CRC.Database;
using CRC.Status;
using CrcMove.Controller;

namespace CRC3D3.CheatWindow.Game.Items;

/// <summary>Owned state and add of items, in id sets that CRC3D3 shops and mini games write.</summary>
internal static class ItemOwnership
{
    /// <summary>Value that CRC3D3 shop writes for bought part (<see cref="CRC.UI.ShopUIBillManager.Purchase"/>).</summary>
    private const string Bought = "購入";

    /// <summary>Determines whether player owns item.</summary>
    /// <remarks>Shop parts read global list: heroine flags only tell shop whether part was bought while she followed.</remarks>
    public static bool IsOwned(ItemCategory category, int id) =>
        Set(category, out Dictionary<int, string> map) is { } set ? set.Contains(id) : map.ContainsKey(id);

    /// <summary>Adds item, as CRC3D3 shop or mini game does.</summary>
    /// <returns>Purchase event script of shop item, which add skips; <see langword="null"/> if none.</returns>
    /// <remarks>
    /// Shop: set adds its parts too. Bought parts go to global list and, if heroine follows, to her flags; then each set whose parts
    /// are all owned is marked bought, as <see cref="CRC.UI.ShopUIBillManager.Purchase"/> does.
    /// </remarks>
    public static string Add(ItemCategory category, int id)
    {
        if (category != ItemCategory.ShopParts)
        {
            Set(category, out _).Add(id);
            return null;
        }

        Shop.ShopItem item = ItemCatalog.ShopItem(id);
        Dictionary<int, string> global = GameBusy.Global().editPartPurchaseStates;
        Dictionary<int, string> heroine = FollowerFlags();
        Record(global, heroine, id);
        if (item != null && !item.parts)
        {
            foreach (int part in item.listOfHeldPartsIDs) Record(global, heroine, part);
        }

        foreach (Shop.ShopItem set in ItemCatalog.ShopSets())
        {
            if (set.listOfHeldPartsIDs.Count == 0) continue;
            if (set.listOfHeldPartsIDs.TrueForAll(global.ContainsKey)) AddOnce(global, set.id);
            if (heroine != null && set.listOfHeldPartsIDs.TrueForAll(heroine.ContainsKey)) AddOnce(heroine, set.id);
        }

        return item == null || string.IsNullOrEmpty(item.eventScriptFile) ? null : $"{item.eventScriptFile} {item.eventLabel}";
    }

    private static void Record(Dictionary<int, string> global, Dictionary<int, string> heroine, int id)
    {
        AddOnce(global, id);
        if (heroine != null) AddOnce(heroine, id);
    }

    /// <summary>Adds bought mark; keeps existing value, as <c>Dictionary.TryAdd</c> of shop does.</summary>
    private static void AddOnce(Dictionary<int, string> map, int id)
    {
        if (!map.ContainsKey(id)) map[id] = Bought;
    }

    /// <summary>Gets purchase flags of heroine who follows player, as shop finds her.</summary>
    /// <returns><see langword="null"/> if nobody follows.</returns>
    private static Dictionary<int, string> FollowerFlags()
    {
        PlayerMoveController player = PlayerMoveController.Instance;
        if (player == null || player.ChaserList.Count == 0 || player.ChaserList[0] == null || player.ChaserList[0].maid == null) return null;

        BaseStatus status = player.ChaserList[0].maid.status;
        return status?.editPartPurchaseFlags;
    }

    /// <summary>Gets id set of category; shop parts give their map instead.</summary>
    private static HashSet<int> Set(ItemCategory category, out Dictionary<int, string> map)
    {
        map = null;
        switch (category)
        {
            case ItemCategory.Prizes:
                return GameBusy.Global().miniGameStatus.gachaponPrizesID;
            case ItemCategory.Ingredients:
                return GameBusy.Player().miniGameStatus.ingredients_FoodShop;
            case ItemCategory.Recipes:
                return GameBusy.Player().miniGameStatus.recipe;
            default:
                map = GameBusy.Global().editPartPurchaseStates;
                return null;
        }
    }
}
