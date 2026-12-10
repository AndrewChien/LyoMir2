namespace MirClient.Core.Systems;

public static class LegacyStallServerMessageRules
{
    public static string? ResolveOpenStallFailure(int code, string? detail) => code switch
    {
        -1 => "[失败] 当前地图不允许摆摊",
        -2 => "[失败] 骑马状态不能摆摊",
        -3 => "[失败] 你周围没有位置摆摊",
        -4 => "[失败] 交易状态不允许摆摊",
        -5 => "[失败] 物品出售价格类型定义错误",
        -6 => "[失败] 金币价格定义超过允许的范围(1~150,000,000)",
        -7 => "[失败] 元宝价格定义超过允许的范围(1~8,000,000)",
        -8 => "[失败] 物品不存在",
        -9 => string.IsNullOrWhiteSpace(detail) ? "[失败] 不允许出售" : $"[失败] {detail.Trim()} 不允许出售",
        -10 => "[失败] 同一物品不可多次出售",
        -11 => string.IsNullOrWhiteSpace(detail) ? "[失败] 已绑定于其他帐号，不允许出售" : $"[失败] {detail.Trim()} 已绑定于其他帐号，不允许出售",
        _ => null
    };

    public static string? ResolveUpdateStallItemFailure(int code, string? detail) => code switch
    {
        -1 => "[失败] 交易状态不能更改摆摊物品！",
        -2 => "[失败] 摊位已满，不能继续增加物品！",
        -3 => "[失败] 物品ID错误，不能增加到摊位中！",
        -4 => "[失败] 物品出售价格类型定义错误，不能增加到摊位中！",
        -5 => "[失败] 物品不存在，不能增加到摊位中！",
        -6 => "[失败] 金币价格定义超过允许的范围(1~150,000,000)",
        -7 => "[失败] 元宝价格定义超过允许的范围(1~8,000,000)",
        -8 => "[失败] 物品不存在",
        -9 => string.IsNullOrWhiteSpace(detail) ? "[失败] 不允许出售" : $"[失败] {detail.Trim()} 不允许出售",
        -10 => "[失败] 没有可取消的物品！",
        -11 => "[失败] 不能取消此物品，物品已经出售了！",
        -12 => "[失败] 物品不存在，不能移动到包裹中！",
        -13 => string.IsNullOrWhiteSpace(detail) ? "[失败] 已绑定于其他帐号，不允许出售" : $"[失败] {detail.Trim()} 已绑定于其他帐号，不允许出售",
        _ => null
    };

    public static string? ResolveBuyStallItemFailure(int code, string? detail) => code switch
    {
        -1 => "[失败] 物品已经被售出",
        -2 => string.IsNullOrWhiteSpace(detail) ? "[失败] 对方携带的金币太多，无法装下你将交易给他(她)的元宝" : $"[失败] {detail.Trim()}携带的金币太多，无法装下你将交易给他(她)的元宝",
        -3 => string.IsNullOrWhiteSpace(detail) ? "[失败] 你的金币不足以购买" : $"[失败] 你的金币不足以购买：{detail.Trim()}",
        -4 => string.IsNullOrWhiteSpace(detail) ? "[失败] 对方携带的元宝太多，无法装下你将交易给他(她)的元宝" : $"[失败] {detail.Trim()}携带的元宝太多，无法装下你将交易给他(她)的元宝",
        -5 => string.IsNullOrWhiteSpace(detail) ? "[失败] 你的元宝不足以购买" : $"[失败] 你的元宝不足以购买 {detail.Trim()}",
        -6 => "[失败] 购买的物品不存在",
        -7 => "[失败] 你无法携带更多的物品",
        _ => null
    };
}
