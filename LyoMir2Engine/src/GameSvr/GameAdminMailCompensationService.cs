using AdminContracts;
using GameSvr.Scripting;
using System.Globalization;
using SystemModule;

namespace GameSvr;

public sealed class GameAdminMailCompensationService
{
    private const int MaxSenderNameLength = 32;
    private const int MaxReceiverNameLength = 64;
    private const int MaxReasonLength = 300;
    private const int MaxItemKinds = 12;
    private const int MaxTotalItemCount = 40;

    public GameServerAdminMailCompensationResultDto Send(GameServerAdminMailCompensationRequestDto request)
    {
        if (!NpcParcelStore.HasPersistenceTarget)
        {
            return Failed("NPC 邮件持久化目标不可用，无法发送补偿。");
        }

        var receiverName = NormalizeText(request?.ReceiverName);
        if (string.IsNullOrWhiteSpace(receiverName))
        {
            return Failed("收件角色不能为空。");
        }

        if (receiverName.Length > MaxReceiverNameLength)
        {
            return Failed("收件角色不能超过 " + MaxReceiverNameLength + " 个字符。");
        }

        if (!NpcParcelStore.TryFindCharacter(receiverName, out var exists, out var storedReceiverName, out var receiverAccount, out var findMessage))
        {
            return Failed("核对收件角色失败：" + findMessage);
        }

        if (!exists)
        {
            return Failed("未找到收件角色：" + receiverName);
        }

        var senderName = NormalizeText(request?.SenderName);
        if (string.IsNullOrWhiteSpace(senderName))
        {
            senderName = "系统补偿";
        }

        if (senderName.Length > MaxSenderNameLength)
        {
            return Failed("发件人不能超过 " + MaxSenderNameLength + " 个字符。");
        }

        var reason = NormalizeReason(request?.Reason);
        if (reason.Length > MaxReasonLength)
        {
            return Failed("补偿原因不能超过 " + MaxReasonLength + " 个字符。");
        }

        if (request?.Gold < 0 || request?.Gold > int.MaxValue)
        {
            return Failed("补偿金币必须在 0 到 " + int.MaxValue.ToString(CultureInfo.InvariantCulture) + " 之间。");
        }

        var itemRequests = NormalizeItems(request?.Items, out var itemMessage);
        if (!string.IsNullOrWhiteSpace(itemMessage))
        {
            return Failed(itemMessage);
        }

        var gold = request?.Gold ?? 0;
        if (gold == 0 && itemRequests.Count == 0)
        {
            return Failed("补偿必须包含金币或物品。");
        }

        if (!TryCreateItems(itemRequests, out var items, out var createMessage))
        {
            return Failed(createMessage);
        }

        var parcel = new NpcParcelRecord
        {
            SenderName = senderName,
            ReceiverName = string.IsNullOrWhiteSpace(storedReceiverName) ? receiverName : storedReceiverName,
            Gold = (uint)gold,
            Cost = 0,
            Stamped = true,
            Items = items,
            CreatedTick = HUtil32.GetTickCount()
        };

        if (!NpcParcelStore.TrySave(parcel, out var parcelId, out var saveMessage))
        {
            return Failed("补偿邮件持久化失败，未产生投递记录：" + saveMessage);
        }

        return new GameServerAdminMailCompensationResultDto
        {
            Success = true,
            SentAtUtc = DateTimeOffset.UtcNow,
            ParcelId = parcelId,
            ReceiverName = parcel.ReceiverName,
            ReceiverAccount = receiverAccount,
            SenderName = senderName,
            Gold = gold,
            ItemCount = items.Count,
            Reason = reason,
            Summary = "已发送补偿邮件给 " + parcel.ReceiverName + "，金币 " + gold.ToString("N0", CultureInfo.InvariantCulture) + "，物品 " + items.Count.ToString("N0", CultureInfo.InvariantCulture) + " 件。"
        };
    }

    private static List<GameServerAdminMailCompensationItemDto> NormalizeItems(
        IReadOnlyList<GameServerAdminMailCompensationItemDto> items,
        out string message)
    {
        message = string.Empty;
        var result = new List<GameServerAdminMailCompensationItemDto>();
        foreach (var item in items ?? Array.Empty<GameServerAdminMailCompensationItemDto>())
        {
            var name = NormalizeText(item?.ItemName);
            if (string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            if (item.Count <= 0)
            {
                message = "物品数量必须大于 0：" + name;
                return result;
            }

            result.Add(new GameServerAdminMailCompensationItemDto
            {
                ItemName = name,
                Count = item.Count
            });
        }

        if (result.Count > MaxItemKinds)
        {
            message = "单封补偿邮件最多支持 " + MaxItemKinds + " 种物品。";
            return result;
        }

        var totalCount = result.Sum(static item => Math.Max(0, item.Count));
        if (totalCount > MaxTotalItemCount)
        {
            message = "单封补偿邮件最多支持 " + MaxTotalItemCount + " 件物品。";
        }

        return result;
    }

    private static bool TryCreateItems(
        IReadOnlyList<GameServerAdminMailCompensationItemDto> itemRequests,
        out List<TUserItem> items,
        out string message)
    {
        items = new List<TUserItem>();
        message = string.Empty;
        if (itemRequests == null || itemRequests.Count == 0)
        {
            return true;
        }

        if (M2Share.UserEngine == null)
        {
            message = "UserEngine 未初始化，无法按标准物品生成补偿物品。";
            return false;
        }

        foreach (var request in itemRequests)
        {
            for (var index = 0; index < request.Count; index++)
            {
                TUserItem userItem = null;
                if (!M2Share.UserEngine.CopyToUserItemFromName(request.ItemName, ref userItem) || userItem == null)
                {
                    message = "未找到标准物品或物品名存在歧义：" + request.ItemName;
                    return false;
                }

                items.Add(userItem);
            }
        }

        return true;
    }

    private static GameServerAdminMailCompensationResultDto Failed(string summary)
    {
        return new GameServerAdminMailCompensationResultDto
        {
            Success = false,
            SentAtUtc = DateTimeOffset.UtcNow,
            Reason = summary,
            Summary = summary
        };
    }

    private static string NormalizeText(string value)
    {
        return (value ?? string.Empty).Trim();
    }

    private static string NormalizeReason(string value)
    {
        return (value ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n').Trim();
    }
}
