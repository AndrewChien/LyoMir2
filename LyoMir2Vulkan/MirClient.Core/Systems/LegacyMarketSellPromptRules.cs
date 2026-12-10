using System.Globalization;

namespace MirClient.Core.Systems;

public enum LegacyMarketSellPromptKind
{
    PriceInput = 0,
    InvalidPrice = 1,
    ConfirmSell = 2
}

public readonly record struct LegacyMarketSellPromptSpec(
    LegacyMarketSellPromptKind Kind,
    string Title,
    string Message,
    LegacyDMessageDialogSize DialogSize,
    LegacyDMessageButtonSet Buttons,
    bool ShowsEdit,
    bool TrimWhitespace,
    bool NumberOnly);

public static class LegacyMarketSellPromptRules
{
    public const string Title = "寄售";
    public const string PriceInputMessage = "确认以多少金币寄售物品?";
    public const LegacyDMessageDialogSize DialogSize = LegacyDMessageDialogSize.Normal;
    public const LegacyDMessageButtonSet PriceInputButtons = LegacyDMessageButtonSet.Ok;
    public const LegacyDMessageButtonSet InvalidPriceButtons = LegacyDMessageButtonSet.Ok;
    public const LegacyDMessageButtonSet ConfirmSellButtons = LegacyDMessageButtonSet.Ok | LegacyDMessageButtonSet.Cancel;
    public const bool PriceInputShowsEdit = true;
    public const bool PriceInputTrimWhitespace = true;
    public const bool PriceInputNumberOnly = false;

    public static LegacyMarketSellPromptSpec BuildPriceInputPrompt() =>
        new(
            LegacyMarketSellPromptKind.PriceInput,
            Title,
            PriceInputMessage,
            DialogSize,
            PriceInputButtons,
            ShowsEdit: PriceInputShowsEdit,
            TrimWhitespace: PriceInputTrimWhitespace,
            NumberOnly: PriceInputNumberOnly);

    public static LegacyMarketSellPromptSpec BuildInvalidPricePrompt(int maxPrice) =>
        new(
            LegacyMarketSellPromptKind.InvalidPrice,
            Title,
            $"[失败]: 寄售定义价格有误.最大寄售价格为 {FormatLegacyGold(maxPrice)} 金币.",
            DialogSize,
            InvalidPriceButtons,
            ShowsEdit: false,
            TrimWhitespace: true,
            NumberOnly: false);

    public static LegacyMarketSellPromptSpec BuildConfirmPrompt(string? itemName, int sellPrice) =>
        new(
            LegacyMarketSellPromptKind.ConfirmSell,
            Title,
            $"{itemName ?? string.Empty} 以 {FormatLegacyGold(sellPrice)} 金币开始寄售, 确认吗?",
            DialogSize,
            ConfirmSellButtons,
            ShowsEdit: false,
            TrimWhitespace: true,
            NumberOnly: false);

    public static string FormatLegacyGold(int gold) =>
        gold.ToString("N0", CultureInfo.InvariantCulture);
}
