using MirClient.Protocol;
using MirClient.Protocol.Text;

namespace MirClient.Core.Systems;

public static class LegacyMallDialogRules
{
    public const int GiftTargetMaxGbkBytes = Grobal2.ActorNameLen;
    public const string GiftTargetPrompt = "请输入赠送人的名称:";
    public const string GiftInvalidTargetMessage = "赠送人名称输入有误！";

    public static string FormatBuyConfirm(string itemName) =>
        $"是否确认购买 {itemName} ？";

    public static string FormatGiftConfirm(string itemName, string targetName) =>
        $"是否确认购买 {itemName} 赠送给 {targetName} ？";

    public static bool IsValidGiftTargetName(string? targetName, string? selfName)
    {
        string target = targetName?.Trim() ?? string.Empty;
        if (target.Length == 0)
            return false;

        if (GbkEncoding.Instance.GetByteCount(target) > GiftTargetMaxGbkBytes)
            return false;

        string self = selfName?.Trim() ?? string.Empty;
        return self.Length == 0 || !string.Equals(target, self, StringComparison.Ordinal);
    }
}
