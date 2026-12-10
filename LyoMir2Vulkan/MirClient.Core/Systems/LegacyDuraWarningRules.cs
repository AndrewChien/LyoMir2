using MirClient.Protocol.Packets;

namespace MirClient.Core.Systems;

public enum LegacyDuraWarningOwner
{
    Player,
    Hero
}

public readonly record struct LegacyDuraWarningMessage(
    LegacyDuraWarningOwner Owner,
    int SlotIndex,
    string ItemName,
    string Text,
    int ForegroundTColor,
    int BackgroundTColor,
    int Seconds);

public static class LegacyDuraWarningRules
{
    public const long IntervalMs = 60_000;
    public const ushort LowDuraThreshold = 1500;
    public const int CenterSeconds = 10;
    public const int AutoRepairSearchSlotCount = 46;
    public const byte RepairWaterStdMode = 2;
    public const byte RepairWaterShape = 9;
    public const int ForegroundTColor = LegacySystemMessageVisualRules.ClLime;
    public const int BackgroundTColor = LegacySystemMessageVisualRules.ClBlack;

    public static bool ShouldRunTimer(bool warningEnabled, bool autoRepairEnabled, long nowMs, long lastTickMs) =>
        (warningEnabled || autoRepairEnabled) &&
        nowMs - lastTickMs > IntervalMs;

    public static IReadOnlyList<LegacyDuraWarningMessage> BuildWarningMessages(
        IReadOnlyDictionary<int, ClientItem> useItems,
        LegacyDuraWarningOwner owner,
        bool warningEnabled)
    {
        ArgumentNullException.ThrowIfNull(useItems);

        if (!warningEnabled || useItems.Count == 0)
            return Array.Empty<LegacyDuraWarningMessage>();

        var messages = new List<LegacyDuraWarningMessage>();
        foreach (KeyValuePair<int, ClientItem> entry in useItems.OrderByDescending(static item => item.Key))
        {
            if (TryBuildWarningMessage(entry.Key, entry.Value, owner, out LegacyDuraWarningMessage message))
                messages.Add(message);
        }

        return messages;
    }

    public static bool TryBuildWarningMessage(
        int slotIndex,
        in ClientItem item,
        LegacyDuraWarningOwner owner,
        out LegacyDuraWarningMessage message)
    {
        string name = item.NameString;
        if (name.Length == 0 ||
            IsIgnoredStdMode(item.S.StdMode) ||
            item.Dura >= LowDuraThreshold)
        {
            message = default;
            return false;
        }

        message = new LegacyDuraWarningMessage(
            owner,
            slotIndex,
            name,
            BuildWarningText(owner, name),
            ForegroundTColor,
            BackgroundTColor,
            CenterSeconds);
        return true;
    }

    public static string BuildWarningText(LegacyDuraWarningOwner owner, string itemName) =>
        owner == LegacyDuraWarningOwner.Hero
            ? $"(英雄) 你的[{itemName}]持久已到底限，请及时修理！"
            : $"你的[{itemName}]持久已到底限，请及时修理！";

    public static bool IsIgnoredStdMode(byte stdMode) => stdMode is 7 or 25;

    public static bool TryFindRepairWater(
        ReadOnlySpan<ClientItem> bagSlots,
        LegacyDuraWarningOwner owner,
        out int slotIndex,
        out ClientItem item)
    {
        int start = Math.Min(AutoRepairSearchSlotCount, bagSlots.Length) - 1;
        for (int i = start; i >= 0; i--)
        {
            ClientItem candidate = bagSlots[i];
            if (!IsRepairWater(candidate, owner))
                continue;

            slotIndex = i;
            item = candidate;
            return true;
        }

        slotIndex = -1;
        item = default;
        return false;
    }

    public static bool IsRepairWater(in ClientItem item, LegacyDuraWarningOwner owner)
    {
        if (item.NameString.Length == 0 ||
            item.S.StdMode != RepairWaterStdMode ||
            item.S.Shape != RepairWaterShape ||
            item.Dura == 0)
        {
            return false;
        }

        return owner == LegacyDuraWarningOwner.Hero || item.S.NeedIdentify < 4;
    }

    public static string BuildRepairWaterEmptyText(LegacyDuraWarningOwner owner) =>
        owner == LegacyDuraWarningOwner.Hero
            ? "(英雄) 你的修复神水已经用完，请及时补充！"
            : "你的修复神水已经用完，请及时补充！";
}
