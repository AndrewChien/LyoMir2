using AdminContracts;
using GameSvr.Scripting;

namespace GameSvr;

public sealed class GameAdminShopService
{
    public GameServerAdminShopCatalogDto GetCatalog(string keyword = null, int? classFilter = null, bool giftOnly = false, int take = 200)
    {
        var normalizedKeyword = (keyword ?? string.Empty).Trim();
        var normalizedTake = Math.Clamp(take, 1, 500);
        var shopItemPath = ResolveEnvirFile("ShopItemList.txt");
        var saleItemPath = ResolveEnvirFile("SaleItemList.txt");
        var warnings = new List<string>();

        var shopItems = (M2Share.g_GameShopItemList ?? Array.Empty<GameShopItemDefinition>())
            .Where(static item => item != null)
            .ToArray();
        var saleItems = (M2Share.g_GameShopSaleItemList ?? Array.Empty<GameShopSaleItemDefinition>())
            .Where(static item => item != null)
            .ToArray();

        if (!File.Exists(shopItemPath))
        {
            warnings.Add("ShopItemList.txt 当前不存在：" + shopItemPath);
        }
        else if (shopItems.Length == 0)
        {
            warnings.Add("ShopItemList.txt 已存在，但当前运行态没有加载出商城物品。");
        }

        if (!File.Exists(saleItemPath))
        {
            warnings.Add("SaleItemList.txt 当前不存在：" + saleItemPath);
        }

        var filteredShopItems = shopItems
            .Where(item => !classFilter.HasValue || item.Class == classFilter.Value)
            .Where(item => !giftOnly || item.AllowGift)
            .Where(item => MatchesKeyword(item.ItemName, item.Explain, normalizedKeyword))
            .OrderBy(item => item.Class)
            .ThenBy(item => item.ItemName, StringComparer.OrdinalIgnoreCase)
            .Take(normalizedTake)
            .Select(static item => new GameServerAdminShopItemDto
            {
                ClassId = item.Class,
                ItemName = item.ItemName ?? string.Empty,
                Looks = item.Looks,
                Price = item.Price,
                Shape1 = item.Shape1,
                Shape2 = item.Shape2,
                AllowGift = item.AllowGift,
                Explain = item.Explain ?? string.Empty
            })
            .ToArray();

        var filteredSaleItems = saleItems
            .Where(item => MatchesKeyword(item.ItemName, item.Explain, normalizedKeyword))
            .OrderBy(item => item.ItemName, StringComparer.OrdinalIgnoreCase)
            .Take(normalizedTake)
            .Select(static item => new GameServerAdminShopSaleItemDto
            {
                ItemName = item.ItemName ?? string.Empty,
                Price = item.Price,
                Explain = item.Explain ?? string.Empty
            })
            .ToArray();

        return new GameServerAdminShopCatalogDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            Keyword = normalizedKeyword,
            ClassFilter = classFilter,
            GiftOnly = giftOnly,
            Take = normalizedTake,
            ShopItemPath = shopItemPath,
            SaleItemPath = saleItemPath,
            ShopItemFileExists = File.Exists(shopItemPath),
            SaleItemFileExists = File.Exists(saleItemPath),
            ShopItemLastModifiedUtc = TryGetLastModifiedUtc(shopItemPath),
            SaleItemLastModifiedUtc = TryGetLastModifiedUtc(saleItemPath),
            TotalShopItemCount = shopItems.Length,
            ReturnedShopItemCount = filteredShopItems.Length,
            TotalSaleItemCount = saleItems.Length,
            ReturnedSaleItemCount = filteredSaleItems.Length,
            DistinctClassCount = shopItems.Select(static item => item.Class).Distinct().Count(),
            Warnings = warnings,
            ShopItems = filteredShopItems,
            SaleItems = filteredSaleItems
        };
    }

    private static bool MatchesKeyword(string itemName, string explain, string keyword)
    {
        if (string.IsNullOrWhiteSpace(keyword))
        {
            return true;
        }

        return (!string.IsNullOrWhiteSpace(itemName) && itemName.Contains(keyword, StringComparison.OrdinalIgnoreCase))
            || (!string.IsNullOrWhiteSpace(explain) && explain.Contains(keyword, StringComparison.OrdinalIgnoreCase));
    }

    private static DateTimeOffset? TryGetLastModifiedUtc(string path)
    {
        return File.Exists(path) ? File.GetLastWriteTimeUtc(path) : null;
    }

    private static string ResolveEnvirFile(string fileName)
    {
        var basePath = string.IsNullOrWhiteSpace(M2Share.sConfigPath)
            ? AppContext.BaseDirectory
            : M2Share.sConfigPath;
        var envirDir = M2Share.g_Config?.sEnvirDir ?? ".\\Envir\\";
        return Path.GetFullPath(Path.Combine(basePath, envirDir, fileName));
    }
}
