using MirClient.Protocol.Packets;

namespace MirClient.Core.Systems;

public enum LegacyBuildAcusStep
{
    Ready = 0,
    Building = 1,
    Success = 2,
    Failed = 3
}

public enum LegacyBuildAcusStartClickAction
{
    None = 0,
    SwitchedToStartPage = 1,
    Confirm = 2
}

public readonly record struct LegacyBuildAcusStartClickDecision(
    LegacyBuildAcusStartClickAction Action,
    string ConfirmText);

public static class LegacyBuildAcusRules
{
    public const int WindowHelpTag = 0;
    public const int WindowMaterialTag = 1;
    public const int WindowStartTag = 2;
    public const int MaterialStdMode = 41;
    public const int SlotCount = 8;
    public const int NeedleSlotCount = 5;
    public const int CharmSlotStart = 5;
    public const int InvalidShape = -1;

    public static bool IsAcceptingWindow(bool visible, int tag, LegacyBuildAcusStep step) =>
        visible &&
        step != LegacyBuildAcusStep.Building &&
        tag is WindowMaterialTag or WindowStartTag;

    public static bool IsBuildAcusMaterial(ClientItem item) =>
        HasLegacyItemName(item) &&
        item.S.StdMode == MaterialStdMode &&
        IsBuildAcusShape(item.S.Shape);

    public static bool IsBuildAcusShape(int shape) =>
        shape is >= 10 and <= 14 or >= 30 and <= 34;

    public static bool IsNeedleShape(int shape) =>
        shape is >= 10 and <= 14;

    public static bool IsCharmShape(int shape) =>
        shape is >= 30 and <= 34;

    public static bool IsAllowedSlotForShape(int slotIndex, int shape) =>
        (IsNeedleShape(shape) && slotIndex is >= 0 and < NeedleSlotCount) ||
        (IsCharmShape(shape) && slotIndex is >= CharmSlotStart and < SlotCount);

    public static int GetShapeFamily(int shape) =>
        shape % 20;

    public static bool CanMoveItemIntoBuildAcus(ClientItem item, int movingIndex, bool heroMoving) =>
        IsBuildAcusMaterial(item) &&
        !heroMoving &&
        movingIndex >= 0 &&
        movingIndex < LegacyBottomBeltUseRules.HeroBagMovingIndexOffset &&
        movingIndex is not LegacyBottomBeltUseRules.YbDealDiamondMovingIndex and not LegacyBottomBeltUseRules.YbDealGoldMovingIndex &&
        (item.S.Overlap == 0 || item.Dura == 1);

    public static bool CanDirectBagItemEnterBuildAcus(ClientItem item) =>
        IsBuildAcusMaterial(item) &&
        (item.S.Overlap == 0 || item.Dura <= 1);

    public static bool TryFindFirstEmptyAllowedSlot(
        ReadOnlySpan<ClientItem> slots,
        ClientItem item,
        out int slotIndex)
    {
        slotIndex = -1;
        if (!IsBuildAcusMaterial(item))
            return false;

        int count = Math.Min(slots.Length, SlotCount);
        for (int i = 0; i < count; i++)
        {
            if (!IsLegacyEmpty(slots[i]))
                continue;

            if (!IsAllowedSlotForShape(i, item.S.Shape))
                continue;

            slotIndex = i;
            return true;
        }

        return false;
    }

    public static int CalculateSuccessRate(ReadOnlySpan<ClientItem> slots)
    {
        int rate = 0;
        int count = Math.Min(slots.Length, SlotCount);
        for (int i = 0; i < count; i++)
        {
            ClientItem item = slots[i];
            if (IsLegacyEmpty(item))
                continue;

            rate += GetSuccessRateContribution(item.S.Shape);
        }

        return Math.Min(100, rate);
    }

    public static int GetSuccessRateContribution(int shape) => shape switch
    {
        10 => 8,
        11 => 14,
        12 or 13 or 14 => 20,
        >= 30 and <= 34 => 20,
        _ => 0
    };

    public static bool HasAnyNeedleMaterial(ReadOnlySpan<ClientItem> slots)
    {
        int count = Math.Min(slots.Length, NeedleSlotCount);
        for (int i = 0; i < count; i++)
        {
            if (!IsLegacyEmpty(slots[i]))
                return true;
        }

        return false;
    }

    public static string FormatStartConfirm(int firstShape) => firstShape switch
    {
        10 => "是否开始锻造 一级金针？",
        11 => "是否开始锻造 二级金针？",
        12 => "是否开始锻造 三级金针？",
        13 => "是否开始锻造 四级金针？",
        14 => "是否开始锻造 五级金针？",
        _ => "是否开始锻造 ？"
    };

    public static bool IsLegacyEmpty(ClientItem item) =>
        string.IsNullOrWhiteSpace(item.NameString);

    private static bool HasLegacyItemName(ClientItem item) =>
        item.MakeIndex != 0 &&
        !string.IsNullOrWhiteSpace(item.NameString);
}
