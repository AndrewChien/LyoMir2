using AdminContracts;
using System.Runtime.CompilerServices;
using SystemModule;
using SystemModule.Common;

namespace GameSvr;

public sealed class GameAdminRobotInventoryService
{
    private const string SourceName = "Inventory";
    private const int MaxReasonLength = 200;
    private static readonly ConditionalWeakTable<RobotPlayObject, BoundedSerialExecutor> RobotExecutors = new();

    public GameServerAdminRobotInventoryMutationResultDto AddBagItem(GameServerAdminRobotInventoryAddRequestDto request)
    {
        var robot = ResolveActiveRobot(request?.CharacterName, out var characterName, out var failReason);
        if (robot == null)
        {
            return Fail(characterName, "新增背包物品", failReason);
        }

        if (request.ItemIndex <= 0 || request.ItemIndex > ushort.MaxValue)
        {
            return Fail(characterName, "新增背包物品", "物品编号无效。");
        }

        TUserItem item = null;
        if (M2Share.UserEngine?.CopyToUserItemFromIndex(request.ItemIndex, ref item) != true || item == null)
        {
            return Fail(characterName, "新增背包物品", "标准物品不存在，无法新增。");
        }

        if (!TryApplyItemValues(item, request.Dura, request.DuraMax, request.Values, out failReason))
        {
            return Fail(characterName, "新增背包物品", failReason);
        }

        return GetRobotExecutor(robot).Execute(() =>
        {
            if (!robot.AddItemToBag(item))
            {
                return Fail(characterName, "新增背包物品", "背包已满，无法新增物品。");
            }

            robot.SafeSendAddItemForAdmin(item);

        return Success(robot, "新增背包物品", NormalizeReason(request.Reason), GameAdminRobotService.ToItemDetail("Bag", FindBagSlot(robot, item.MakeIndex), string.Empty, item));
        });
    }

    public GameServerAdminRobotInventoryMutationResultDto UpdateItem(GameServerAdminRobotInventoryUpdateRequestDto request)
    {
        var robot = ResolveActiveRobot(request?.CharacterName, out var characterName, out var failReason);
        if (robot == null)
        {
            return Fail(characterName, "保存物品属性", failReason);
        }

        if (request.MakeIndex <= 0)
        {
            return Fail(characterName, "保存物品属性", "物品实例号无效。");
        }

        return GetRobotExecutor(robot).Execute(() =>
        {
            var area = NormalizeArea(request.Area);
            var item = FindItem(robot, area, request.MakeIndex, request.SlotIndex, out var slotIndex);
            if (item == null)
            {
                return Fail(characterName, "保存物品属性", "未找到需要保存的物品。");
            }

            if (!TryApplyItemValues(item, request.Dura, request.DuraMax, request.Values, out failReason))
            {
                return Fail(characterName, "保存物品属性", failReason);
            }

            var equipped = string.Equals(area, "Equipped", StringComparison.OrdinalIgnoreCase);
            robot.RefreshAdminInventoryItem(item, equipped);
            return Success(robot, "保存物品属性", NormalizeReason(request.Reason), GameAdminRobotService.ToItemDetail(area, slotIndex, ResolveSlotName(area, slotIndex), item));

        });
    }

    public GameServerAdminRobotInventoryMutationResultDto DeleteItem(GameServerAdminRobotInventoryDeleteRequestDto request)
    {
        var robot = ResolveActiveRobot(request?.CharacterName, out var characterName, out var failReason);
        if (robot == null)
        {
            return Fail(characterName, "删除物品", failReason);
        }

        if (request.MakeIndex <= 0)
        {
            return Fail(characterName, "删除物品", "物品实例号无效。");
        }

        return GetRobotExecutor(robot).Execute(() =>
        {
            var area = NormalizeArea(request.Area);
            var item = FindItem(robot, area, request.MakeIndex, request.SlotIndex, out var slotIndex);
            if (item == null)
            {
                return Fail(characterName, "删除物品", "未找到需要删除的物品。");
            }

            var detail = GameAdminRobotService.ToItemDetail(area, slotIndex, ResolveSlotName(area, slotIndex), item);
            robot.SafeSendDelItemForAdmin(item);
            if (string.Equals(area, "Equipped", StringComparison.OrdinalIgnoreCase))
            {
                robot.m_UseItems[slotIndex] = null;
                robot.RecalcAbilitys();
                robot.SendMsg(robot, Grobal2.RM_ABILITY, 0, 0, 0, 0, string.Empty);
                robot.SendMsg(robot, Grobal2.RM_SUBABILITY, 0, 0, 0, 0, string.Empty);
                robot.FeatureChanged();
            }
            else if (!robot.TryAdminDeleteBagItemByMakeIndex(request.MakeIndex, out _, out failReason))
            {
                return Fail(characterName, "删除物品", failReason);
            }

            robot.Dispose(item);
            return Success(robot, string.Equals(area, "Equipped", StringComparison.OrdinalIgnoreCase) ? "删除已穿戴装备" : "删除背包物品", NormalizeReason(request.Reason), detail);

        });
    }

    public GameServerAdminRobotInventoryMutationResultDto EquipBagItem(GameServerAdminRobotInventoryEquipRequestDto request)
    {
        var robot = ResolveActiveRobot(request?.CharacterName, out var characterName, out var failReason);
        if (robot == null)
        {
            return Fail(characterName, "穿戴背包物品", failReason);
        }

        if (request.MakeIndex <= 0 || request.SlotIndex < 0 || request.SlotIndex > 12)
        {
            return Fail(characterName, "穿戴背包物品", "物品实例号或装备槽位无效。");
        }

        return GetRobotExecutor(robot).Execute(() =>
        {
            if (!robot.TryTakeOnBagItemByMakeIndex(request.MakeIndex, (byte)request.SlotIndex, out failReason))
            {
                return Fail(characterName, "穿戴背包物品", failReason);
            }

            var equipped = FindEquippedItem(robot, request.MakeIndex, out var slotIndex);
            return Success(robot, "穿戴背包物品", NormalizeReason(request.Reason), equipped == null ? null : GameAdminRobotService.ToItemDetail("Equipped", slotIndex, ResolveSlotName("Equipped", slotIndex), equipped));

        });
    }

    public GameServerAdminRobotInventoryMutationResultDto UnequipItem(GameServerAdminRobotInventoryUnequipRequestDto request)
    {
        var robot = ResolveActiveRobot(request?.CharacterName, out var characterName, out var failReason);
        if (robot == null)
        {
            return Fail(characterName, "卸下装备到背包", failReason);
        }

        if (request.SlotIndex < 0 || request.SlotIndex > 12)
        {
            return Fail(characterName, "卸下装备到背包", "装备槽位无效。");
        }

        return GetRobotExecutor(robot).Execute(() =>
        {
            if (!robot.TryAdminTakeOffUseItemToBag((byte)request.SlotIndex, request.MakeIndex, out var item, out failReason))
            {
                return Fail(characterName, "卸下装备到背包", failReason);
            }

            return Success(robot, "卸下装备到背包", NormalizeReason(request.Reason), GameAdminRobotService.ToItemDetail("Bag", FindBagSlot(robot, item.MakeIndex), string.Empty, item));

        });
    }

    private static BoundedSerialExecutor GetRobotExecutor(RobotPlayObject robot)
    {
        return RobotExecutors.GetValue(robot, static _ => new BoundedSerialExecutor(32));
    }

    private static RobotPlayObject ResolveActiveRobot(string characterName, out string normalizedCharacterName, out string failReason)
    {
        normalizedCharacterName = NormalizeName(characterName);
        if (string.IsNullOrWhiteSpace(normalizedCharacterName))
        {
            failReason = "角色名不能为空。";
            return null;
        }

        var engine = M2Share.UserEngine;
        if (engine == null)
        {
            failReason = "UserEngine 未初始化。";
            return null;
        }

        var lookupName = normalizedCharacterName;
        var robot = engine.SnapshotActiveAIPlayObjects()
            .FirstOrDefault(item => item != null && string.Equals(item.m_sCharName, lookupName, StringComparison.OrdinalIgnoreCase));
        if (robot == null)
        {
            failReason = "未找到活动假人，待上线队列暂不能编辑实时背包和装备。";
            return null;
        }

        failReason = string.Empty;
        return robot;
    }

    private static bool TryApplyItemValues(TUserItem item, int? dura, int? duraMax, IReadOnlyList<int> values, out string failReason)
    {
        if (item == null)
        {
            failReason = "物品为空。";
            return false;
        }

        if (!TryToUShort(dura, "当前持久", out var normalizedDura, out failReason)
            || !TryToUShort(duraMax, "最大持久", out var normalizedDuraMax, out failReason))
        {
            return false;
        }

        if (dura.HasValue)
        {
            item.Dura = normalizedDura;
        }

        if (duraMax.HasValue)
        {
            item.DuraMax = normalizedDuraMax;
        }

        if (values == null || values.Count == 0)
        {
            EnsureValueArray(item);
            failReason = string.Empty;
            return true;
        }

        if (values.Count > 14)
        {
            failReason = "扩展值最多 14 个。";
            return false;
        }

        EnsureValueArray(item);
        Array.Clear(item.btValue, 0, item.btValue.Length);
        for (var i = 0; i < values.Count; i++)
        {
            var value = values[i];
            if (value < byte.MinValue || value > byte.MaxValue)
            {
                failReason = "扩展值必须在 0-255 之间。";
                return false;
            }

            item.btValue[i] = (byte)value;
        }

        failReason = string.Empty;
        return true;
    }

    private static bool TryToUShort(int? value, string label, out ushort result, out string failReason)
    {
        result = 0;
        if (!value.HasValue)
        {
            failReason = string.Empty;
            return true;
        }

        if (value.Value < ushort.MinValue || value.Value > ushort.MaxValue)
        {
            failReason = label + "必须在 0-65535 之间。";
            return false;
        }

        result = (ushort)value.Value;
        failReason = string.Empty;
        return true;
    }

    private static void EnsureValueArray(TUserItem item)
    {
        if (item.btValue == null || item.btValue.Length != 14)
        {
            item.btValue = new byte[14];
        }
    }

    private static TUserItem FindItem(RobotPlayObject robot, string area, int makeIndex, int slotIndex, out int resolvedSlotIndex)
    {
        if (string.Equals(area, "Equipped", StringComparison.OrdinalIgnoreCase))
        {
            return FindEquippedItem(robot, makeIndex, out resolvedSlotIndex, slotIndex);
        }

        return FindBagItem(robot, makeIndex, out resolvedSlotIndex);
    }

    private static TUserItem FindBagItem(RobotPlayObject robot, int makeIndex, out int slotIndex)
    {
        slotIndex = -1;
        if (robot?.m_ItemList == null)
        {
            return null;
        }

        for (var i = 0; i < robot.m_ItemList.Count; i++)
        {
            var item = robot.m_ItemList[i];
            if (item != null && item.MakeIndex == makeIndex)
            {
                slotIndex = i;
                return item;
            }
        }

        return null;
    }

    private static TUserItem FindEquippedItem(RobotPlayObject robot, int makeIndex, out int slotIndex, int preferredSlotIndex = -1)
    {
        slotIndex = -1;
        if (robot?.m_UseItems == null)
        {
            return null;
        }

        if (preferredSlotIndex >= 0 && preferredSlotIndex < robot.m_UseItems.Length)
        {
            var preferred = robot.m_UseItems[preferredSlotIndex];
            if (preferred != null && preferred.MakeIndex == makeIndex)
            {
                slotIndex = preferredSlotIndex;
                return preferred;
            }
        }

        for (var i = 0; i < robot.m_UseItems.Length; i++)
        {
            var item = robot.m_UseItems[i];
            if (item != null && item.MakeIndex == makeIndex)
            {
                slotIndex = i;
                return item;
            }
        }

        return null;
    }

    private static int FindBagSlot(RobotPlayObject robot, int makeIndex)
    {
        _ = FindBagItem(robot, makeIndex, out var slotIndex);
        return slotIndex;
    }

    private static string NormalizeArea(string area)
    {
        return string.Equals((area ?? string.Empty).Trim(), "Equipped", StringComparison.OrdinalIgnoreCase)
            ? "Equipped"
            : "Bag";
    }

    private static string ResolveSlotName(string area, int slotIndex)
    {
        return string.Equals(area, "Equipped", StringComparison.OrdinalIgnoreCase) && slotIndex >= 0
            ? M2Share.GetUseItemName(slotIndex)
            : string.Empty;
    }

    private static GameServerAdminRobotInventoryMutationResultDto Success(RobotPlayObject robot, string action, string reason, GameServerAdminRobotItemDetailDto item)
    {
        var summary = action + "成功：" + (item?.Name ?? "物品") + " / 实例 " + (item?.MakeIndex.ToString() ?? "-");
        var result = new GameServerAdminRobotInventoryMutationResultDto
        {
            Success = true,
            AppliedAtUtc = DateTimeOffset.UtcNow,
            CharacterName = robot.m_sCharName ?? string.Empty,
            Action = action,
            Summary = summary,
            Reason = reason,
            Item = item,
            Items = new[]
            {
                BuildOperationItem(robot, "成功", summary)
            }
        };
        RecordEvent(robot, action, result.Summary, reason, success: true);
        return result;
    }

    private static GameServerAdminRobotInventoryMutationResultDto Fail(string characterName, string action, string reason)
    {
        var summary = action + "失败：" + reason;
        var result = new GameServerAdminRobotInventoryMutationResultDto
        {
            Success = false,
            AppliedAtUtc = DateTimeOffset.UtcNow,
            CharacterName = characterName ?? string.Empty,
            Action = action,
            Summary = summary,
            Reason = reason,
            Items = new[]
            {
                new GameServerAdminRobotOperationItemResultDto
                {
                    CharacterName = characterName ?? string.Empty,
                    Source = SourceName,
                    Result = "失败",
                    Detail = reason
                }
            }
        };
        GameAdminRobotEventBuffer.Record(
            "假人物品编辑",
            action,
            "Rejected",
            characterName ?? string.Empty,
            summary,
            reason,
            source: "GameSvr",
            severity: "错误",
            target: "RobotInventory:" + (characterName ?? string.Empty));
        return result;
    }

    private static GameServerAdminRobotOperationItemResultDto BuildOperationItem(RobotPlayObject robot, string result, string detail)
    {
        return new GameServerAdminRobotOperationItemResultDto
        {
            CharacterName = robot.m_sCharName ?? string.Empty,
            Source = SourceName,
            Result = result,
            Detail = detail,
            MapName = robot.m_sMapName ?? string.Empty,
            ConfigFileName = robot.m_sConfigFileName ?? string.Empty
        };
    }

    private static void RecordEvent(RobotPlayObject robot, string action, string summary, string detail, bool success)
    {
        GameAdminRobotEventBuffer.Record(
            "假人物品编辑",
            action,
            success ? "Applied" : "Rejected",
            robot.m_sCharName ?? string.Empty,
            summary,
            detail,
            source: "GameSvr",
            severity: success ? "正常" : "错误",
            account: robot.m_sUserID ?? string.Empty,
            mapName: robot.m_sMapName ?? string.Empty,
            x: robot.m_nCurrX,
            y: robot.m_nCurrY,
            target: "RobotInventory:" + (robot.m_sCharName ?? string.Empty),
            configFileName: robot.m_sConfigFileName ?? string.Empty);
    }

    private static string NormalizeName(string value)
    {
        return (value ?? string.Empty).Trim();
    }

    private static string NormalizeReason(string value)
    {
        var normalized = (value ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n').Trim();
        if (normalized.Length == 0)
        {
            return "后台假人物品编辑";
        }

        return normalized.Length <= MaxReasonLength ? normalized : normalized[..MaxReasonLength];
    }
}
