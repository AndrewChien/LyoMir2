using MirClient.Protocol;
using MirClient.Protocol.Packets;

namespace MirClient.Core.Systems;

public static class LegacyMerchantBuyResultRules
{
    public static string? ResolveBuyItemFailureMessage(int code) => code switch
    {
        1 => "此物品被卖出",
        2 => "您无法携带更多物品了",
        3 => "您没有足够的钱来购买此物品",
        _ => null
    };
}

public static class LegacyMerchantMakeDrugResultRules
{
    public static string ResolveSuccessMessage() => "您要的物品已经搞定了";

    public static string? ResolveFailureMessage(int code, string? goldName) => code switch
    {
        1 => "未知错误",
        2 => "发生了错误",
        3 => NormalizeGoldName(goldName) + "不足",
        4 => "你缺乏所必需的物品",
        _ => null
    };

    private static string NormalizeGoldName(string? goldName) =>
        string.IsNullOrWhiteSpace(goldName) ? Grobal2.sSTRING_GOLDNAME : goldName.Trim();
}

public static class LegacyMerchantSellResultRules
{
    public const string SellFailureMessage = "此物品不能出售";
    public const string RepairFailureMessage = "您不能修理此物品";

    public static string ResolveSellFailureMessage(int code)
    {
        _ = code;
        return SellFailureMessage;
    }

    public static string ResolveSellCountFailureMessage(int code)
    {
        _ = code;
        return SellFailureMessage;
    }

    public static string ResolveRepairFailureMessage(int code)
    {
        _ = code;
        return RepairFailureMessage;
    }
}

public static class LegacyStorageResultRules
{
    public const string StorageFullMessage = "您的个人仓库已经满了，不能再保管任何东西了";
    public const string StorageGenericFailureMessage = "您不能寄存物品";
    public const int PartialSuccessChatForegroundTColor = 0xFF0000;
    public const int PartialSuccessChatBackgroundTColor = LegacyTextRenderingRules.ClWhite;

    public static string? ResolveStorageFailureMessage(int code) => code switch
    {
        2 => $"寄存物品失败,同类单个物品最高重叠数量是 {Grobal2.MAX_OVERLAPITEM}",
        3 => null,
        _ => StorageGenericFailureMessage
    };

    public static string? ResolveStoragePartialSuccessChatMessage(ClientItem waitingItem, int code, int storedCount)
    {
        if (code != 3 || storedCount <= 0 || waitingItem.MakeIndex == 0)
            return null;

        return $"成功寄存 {waitingItem.NameString} {storedCount}个";
    }
}
