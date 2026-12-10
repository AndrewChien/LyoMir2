using MirClient.Protocol;

namespace MirClient.Core.Systems;

public readonly record struct LegacyMarketResultDecision(
    int Code,
    string Name,
    string? Message,
    bool OpenSellDialog,
    bool RestoreWaitingSellItem,
    bool ClearWaitingSellItem,
    bool CloseSellDialog);

public static class LegacyMarketResultRules
{
    public const int MarketAllowLevel = 10;
    public const int MarketMaxSellCount = 15;
    public const int MarketChargeMoney = 1_000;
    public const int MarketMaxTrustMoney = 100_000_000;
    public const int MaxMarketPrice = 100_000_000;

    public static LegacyMarketResultDecision Resolve(int code) => code switch
    {
        Grobal2.UMResult_Success => Decision(code, "Success"),
        Grobal2.UMResult_Fail => Decision(code, "Fail", "[失败]: 使用交易市场出错, 请告知管理员."),
        Grobal2.UMResult_ReadFail => Decision(code, "ReadFail", "[失败]: 读取寄售物品列表出错, 请告知管理员."),
        Grobal2.UMResult_WriteFail => Decision(code, "WriteFail", "[失败]: 存储寄售物品出错, 请告知管理员."),
        Grobal2.UMResult_ReadyToSell => Decision(code, "ReadyToSell", openSellDialog: true),
        Grobal2.UMResult_OverSellCount => Decision(code, "OverSellCount", $"[失败]: 寄售物品超过限制. 最多可以寄售 {MarketMaxSellCount} 个物品."),
        Grobal2.UMResult_LessMoney => Decision(code, "LessMoney", "[失败]: 你携带的金币不足以支付寄售的费用.", restoreWaitingSellItem: true),
        Grobal2.UMResult_LessLevel => Decision(code, "LessLevel", $"[失败]: 需要 {MarketAllowLevel} 级以上才能使用交易市场."),
        Grobal2.UMResult_MaxBagItemCount => Decision(code, "MaxBagItemCount", "[失败]: 背包空位不足."),
        Grobal2.UMResult_NoItem => Decision(code, "NoItem", "[失败]: 物品不存在."),
        Grobal2.UMResult_DontSell => Decision(code, "DontSell", "[失败]: 该物品不能寄售.", restoreWaitingSellItem: true),
        Grobal2.UMResult_DontBuy => Decision(code, "DontBuy", "[失败]: 不能购买自己的物品."),
        Grobal2.UMResult_DontGetMoney => Decision(code, "DontGetMoney"),
        Grobal2.UMResult_MarketNotReady => Decision(code, "MarketNotReady", "[失败]: 交易市场未准备就绪."),
        Grobal2.UMResult_LessTrustMoney => Decision(code, "LessTrustMoney", $"[失败]: 寄售物品价格至少 {MarketChargeMoney} 金币.", restoreWaitingSellItem: true),
        Grobal2.UMResult_MaxTrustMoney => Decision(code, "MaxTrustMoney", $"[失败]: 寄售物品价格不能大于 {MarketMaxTrustMoney} 金币."),
        Grobal2.UMResult_CancelFail => Decision(code, "CancelFail", "[失败]: 该物品不属于你."),
        Grobal2.UMResult_OverMoney => Decision(code, "OverMoney", "[失败]: 达到金币存放的限额."),
        Grobal2.UMResult_SellOK => Decision(code, "SellOK", clearWaitingSellItem: true, closeSellDialog: true),
        Grobal2.UMResult_BuyOK => Decision(code, "BuyOK"),
        Grobal2.UMResult_CancelOK => Decision(code, "CancelOK"),
        Grobal2.UMResult_GetPayOK => Decision(code, "GetPayOK"),
        _ => Decision(code, "Unknown")
    };

    private static LegacyMarketResultDecision Decision(
        int code,
        string name,
        string? message = null,
        bool openSellDialog = false,
        bool restoreWaitingSellItem = false,
        bool clearWaitingSellItem = false,
        bool closeSellDialog = false) =>
        new(
            code,
            name,
            message,
            openSellDialog,
            restoreWaitingSellItem,
            clearWaitingSellItem,
            closeSellDialog);
}
