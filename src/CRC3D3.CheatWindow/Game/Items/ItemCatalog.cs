using CRC.Database;
using CRC.UI;
using CRC3D3.CheatWindow.Model;

namespace CRC3D3.CheatWindow.Game.Items;

/// <summary>Enabled items of CRC3D3 tables, one list per category, built at first use.</summary>
/// <remarks>Only ids of enabled lists: CRC3D3 offers only these (shops: <see cref="ShopUIManager"/>, <see cref="FoodShopUIManager"/>).</remarks>
internal static class ItemCatalog
{
    private static readonly Dictionary<ItemCategory, IReadOnlyList<ItemRow>> _rows = [];

    /// <summary>Gets items of category in id order.</summary>
    public static IReadOnlyList<ItemRow> Rows(ItemCategory category)
    {
        if (_rows.TryGetValue(category, out IReadOnlyList<ItemRow> rows)) return rows;

        rows = [.. Build(category).OrderBy(r => r.Id)];
        _rows[category] = rows;
        Plugin.Log.LogInfo($"Item list {category}: {rows.Count} items");
        return rows;
    }

    /// <summary>Gets enabled shop item of id.</summary>
    /// <returns><see langword="null"/> if not enabled.</returns>
    public static Shop.ShopItem ShopItem(int id) => CsvInstances.Shop.shopItems.GetEnabledData(id);

    /// <summary>Gets enabled shop sets (not parts, not DLC).</summary>
    public static IEnumerable<Shop.ShopItem> ShopSets() => CsvInstances.Shop.shopItems.EnumerateEnabledData().Where(i => !i.parts && !i.isDlc);

    private static IEnumerable<ItemRow> Build(ItemCategory category) => category switch
    {
        ItemCategory.ShopParts => CsvInstances.Shop.shopItems.EnumerateEnabledData()
            .Where(i => !i.isDlc)
            .Select(i => new ItemRow(i.id, i.parts ? Names.Display(i.productName) : $"{Names.Display(i.productName)} (set)")),
        ItemCategory.Prizes => CsvInstances.GachaponPrizes.prizess.EnumerateEnabledData().Select(p => new ItemRow(p.id, Names.Display(p.displayName))),
        ItemCategory.Ingredients => CsvInstances.FoodShop.foodShopItems.EnumerateEnabledData().Select(i => new ItemRow(i.id, Names.Display(i.productName))),
        ItemCategory.Recipes => CsvInstances.CookingData.recipeData.EnumerateEnabledData().Select(r => new ItemRow(r.id, Names.Display(r.cookingRecipeName))),
        _ => [],
    };
}
