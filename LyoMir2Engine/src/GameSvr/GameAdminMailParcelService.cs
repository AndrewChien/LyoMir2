using System.Globalization;
using AdminContracts;
using GameSvr.Scripting;
using SystemModule;

namespace GameSvr;

public sealed class GameAdminMailParcelService
{
    public GameServerAdminMailParcelListDto GetPending(string keyword = null, int take = 100)
    {
        var normalizedKeyword = (keyword ?? string.Empty).Trim();
        var normalizedTake = Math.Clamp(take, 1, 500);
        var warnings = new List<string>();

        if (!NpcParcelStore.TryDescribePersistenceTarget(out var available, out var providerName, out var target, out var describeMessage))
        {
            warnings.Add(string.IsNullOrWhiteSpace(describeMessage) ? "NPC 邮件持久化目标不可用。" : describeMessage);
            return new GameServerAdminMailParcelListDto
            {
                GeneratedAtUtc = DateTimeOffset.UtcNow,
                Keyword = normalizedKeyword,
                Take = normalizedTake,
                PersistenceAvailable = false,
                PersistenceProvider = providerName,
                PersistenceTarget = target,
                Warnings = warnings
            };
        }

        if (!NpcParcelStore.TryQueryPending(normalizedKeyword, normalizedTake, out var parcels, out var totalCount, out var queryMessage))
        {
            warnings.Add(string.IsNullOrWhiteSpace(queryMessage) ? "读取待领取邮件失败。" : queryMessage);
            return new GameServerAdminMailParcelListDto
            {
                GeneratedAtUtc = DateTimeOffset.UtcNow,
                Keyword = normalizedKeyword,
                Take = normalizedTake,
                PersistenceAvailable = available,
                PersistenceProvider = providerName,
                PersistenceTarget = target,
                Warnings = warnings
            };
        }

        var items = parcels.Select(BuildItem).ToArray();
        return new GameServerAdminMailParcelListDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            Keyword = normalizedKeyword,
            Take = normalizedTake,
            PersistenceAvailable = available,
            PersistenceProvider = providerName,
            PersistenceTarget = target,
            TotalCount = totalCount,
            ReturnedCount = items.Length,
            PendingGoldTotal = parcels.Sum(static item => (long)item.Gold),
            PendingItemCount = parcels.Sum(static item => item.Items?.Count ?? 0),
            Warnings = warnings,
            Items = items
        };
    }

    private static GameServerAdminMailParcelListItemDto BuildItem(NpcParcelRecord parcel)
    {
        var groupedItems = (parcel.Items ?? new List<TUserItem>())
            .Select(ResolveItemName)
            .Where(static name => !string.IsNullOrWhiteSpace(name))
            .GroupBy(static name => name, StringComparer.OrdinalIgnoreCase)
            .OrderBy(static group => group.Key, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var summary = groupedItems.Length == 0
            ? "-"
            : string.Join("，", groupedItems.Take(4).Select(group =>
                group.Key + " x" + group.Count().ToString(CultureInfo.InvariantCulture)));
        if (groupedItems.Length > 4)
        {
            summary += " 等 " + groupedItems.Length.ToString(CultureInfo.InvariantCulture) + " 种";
        }

        return new GameServerAdminMailParcelListItemDto
        {
            ParcelId = parcel.ParcelId,
            CreatedAtUtc = parcel.CreatedAtUtc,
            ReceiverName = parcel.ReceiverName ?? string.Empty,
            SenderName = parcel.SenderName ?? string.Empty,
            Gold = parcel.Gold,
            Stamped = parcel.Stamped,
            ItemKindCount = groupedItems.Length,
            ItemCount = parcel.Items?.Count ?? 0,
            ItemSummary = summary
        };
    }

    private static string ResolveItemName(TUserItem item)
    {
        if (item == null)
        {
            return string.Empty;
        }

        var standardItem = M2Share.UserEngine?.GetStdItem(item.wIndex);
        if (!string.IsNullOrWhiteSpace(standardItem?.Name))
        {
            return standardItem.Name;
        }

        return item.wIndex > 0
            ? "StdIndex#" + item.wIndex.ToString(CultureInfo.InvariantCulture)
            : "未知物品";
    }
}
