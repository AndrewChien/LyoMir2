namespace MirClient.Core.Systems;

public static class LegacyYbDealServerMessageRules
{
    public static string ResolveAffirmDealResult(int code) => code switch
    {
        1 => "[成功]: 交易成功！",
        -1 => "[失败]：进行交易失败，请稍候操作！",
        -2 => "[失败]：不存在交易订单，交易失败！",
        -3 => "[失败]：请先进行元宝冲值！",
        -4 => "[失败]：你的背包空位不足，请整理后再进行操作",
        -5 => "[失败]：该订单已超时，你无法收购，只能[取消收购]！",
        -6 => "[失败]：您持有的元宝数不足以收购！",
        _ => "[失败]：未知错误，交易失败！"
    };

    public static bool IsAffirmDealSuccess(int code) => code == 1;

    public static string ResolveCancelSellResult(int code) => code switch
    {
        1 => "[成功]: 取消交易成功！",
        2 => "[成功]: 取消收购成功！",
        -1 => "[失败]：取消交易失败！",
        -2 => "[失败]：不存在交易订单，取消失败！",
        -3 => "[失败]：你的背包空位不足，请整理后再进行操作！",
        -4 => "[失败]：你没有可以支付的元宝，(你的物品已超期，需要支付1个元宝)",
        _ => "[失败]：未知错误，取消交易失败！"
    };

    public static bool IsCancelSellSuccess(int code) => code is 1 or 2;

    public static string ResolveQueryFailure() => "[失败]: 没有查询到指定的记录！";

    public static string ResolvePostSellResult(int code, string? extra = null) => code switch
    {
        1 => "[成功]: 系统已经成功接受您的申请！",
        -1 => "[失败]：您或者对方角色名中含有非法字符！",
        -2 => "[失败]：至少需要一件物品！",
        -3 => "[失败]：上次寄售物品已超过时间限制！",
        -4 => "[失败]：您尚未开通元宝交易系统！",
        -5 => "[失败]：您上次寄售的物品尚未成功交易！",
        -6 => "[失败]：对方已在元宝交易中！",
        -7 => "[失败]：您包裹中没有您要出售的物品！",
        -8 => "[失败]：定单失效，NPC准备未就绪，请重试！",
        -9 => "[失败]：普通交易状态下不能进行元宝买卖！",
        -10 => "[失败]：请输入合理的元宝数量，在0~9999之间！",
        -11 => "[失败]：您没有足够的金刚石，且数量在0~9999之间！",
        -12 => "[失败]：物品数量不正确！",
        -13 => $"[失败]：{extra ?? string.Empty} 禁止寄售！",
        -14 => $"[失败]：{extra ?? string.Empty} 已绑定于其他帐号，禁止寄售！",
        _ => "[失败]：未知错误"
    };

    public static bool IsPostSellSuccess(int code) => code == 1;

    public static string ResolveOpenDealResult(int code) => code switch
    {
        0 => "[成功]：成功开启元宝交易系统！",
        -2 => "[失败]：请先进行元宝冲值！",
        -3 => "[失败]：您已经开启元宝交易系统！",
        -4 => "[失败]：您的元宝数量不足开启交易系统！",
        _ => "[失败]：开通元宝交易系统失败！"
    };

    public static bool IsOpenDealSuccess(int code) => code == 0;
}
