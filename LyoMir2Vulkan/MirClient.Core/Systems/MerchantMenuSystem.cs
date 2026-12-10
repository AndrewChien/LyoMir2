using System.Globalization;
using MirClient.Core.World;
using MirClient.Core.LegacyUi;
using MirClient.Protocol;

namespace MirClient.Core.Systems;

public sealed class MerchantMenuSystem
{
    public enum ClassicButton
    {
        None = 0,
        Prev = 1,
        Next = 2,
        Action = 3,
        Close = 4
    }

    public readonly record struct ClassicImageDraw(ClassicButton Button, int ImageIndex, int X, int Y);
    public readonly record struct ClassicTextLine(string Text, int X, int Y, int TColor, LegacyTextDrawMode DrawMode);

    private const long ButtonClickThrottleMs = 150;
    private const int DetailPageStep = 10;
    public const int ClassicMenuDialogImageIndex = 385;
    public const int ClassicMenuLeft = 0;
    public const int ClassicMenuTop = 176;
    public const int ClassicMenuMaxLines = 10;
    public const int ClassicMenuListX = 14;
    public const int ClassicMenuListY = 32;
    public const int ClassicMenuListWidth = 266;
    public const int ClassicMenuLineHeight = 13;
    public const int ClassicMenuHeaderY = 11;
    public const int ClassicMenuNameTextX = 19;
    public const int ClassicMenuPriceTextX = 156;
    public const int ClassicMenuDurabilityTextX = 245;
    public const int ClassicMenuStorageDurabilityTextX = 156;
    public const int ClassicMenuStorageTooltipX = 243;
    public const int ClassicMenuStorageTooltipY = 27;
    public const int ClassicMenuNormalTooltipX = 295;
    public const int ClassicMenuNormalTooltipY = 28;
    public const int ClassicMenuHintClearLeft = 10;
    public const int ClassicMenuHintClearTop = 30;
    public const int ClassicMenuHintClearRightInset = 20;
    public const int ClassicMenuHintClearBottomInset = 50;
    public const int ClassicMenuPrevButtonX = 43;
    public const int ClassicMenuPrevButtonY = 175;
    public const int ClassicMenuNextButtonX = 90;
    public const int ClassicMenuNextButtonY = 175;
    public const int ClassicMenuActionButtonX = 215;
    public const int ClassicMenuActionButtonY = 171;
    public const int ClassicMenuCloseButtonX = 291;
    public const int ClassicMenuCloseButtonY = 0;
    public const int ClassicMenuPrevButtonImageIndex = 388;
    public const int ClassicMenuNextButtonImageIndex = 387;
    public const int ClassicMenuActionButtonImageIndex = 386;
    public const int ClassicMenuCloseButtonImageIndex = 64;
    public const int ClassicMenuTextTColor = LegacyTextRenderingRules.ClWhite;
    public const int ClassicMenuSelectedTextTColor = LegacyTextRenderingRules.ClRed;
    public const LegacyTextDrawMode ClassicMenuTextDrawMode = LegacyTextDrawMode.Plain;
    public const MirLegacyClickSound ClassicMenuButtonClickSound = MirLegacyClickSound.None;
    public const MirLegacyClickSound ClassicMenuRowSelectClickSound = MirLegacyClickSound.Glass;
    public const int ClassicSubMenuBuyCountMax = Grobal2.MAX_OVERLAPITEM;

    private readonly MirClientSession _session;
    private readonly MirWorldState _world;
    private readonly Action<string>? _log;

    private long _lastPrevClickMs;
    private long _lastNextClickMs;
    private long _lastActionClickMs;
    private int _merchantId;
    private MirMerchantMode _mode;

    public int TopIndex { get; private set; }
    public int SelectedIndex { get; private set; } = -1;
    public string DetailItemName { get; private set; } = string.Empty;

    public MerchantMenuSystem(MirClientSession session, MirWorldState world, Action<string>? log = null)
    {
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _log = log;
    }

    public void Reset()
    {
        _merchantId = 0;
        _mode = MirMerchantMode.None;
        _lastPrevClickMs = 0;
        _lastNextClickMs = 0;
        _lastActionClickMs = 0;
        TopIndex = 0;
        SelectedIndex = -1;
        DetailItemName = string.Empty;
    }

    public void ResetPrevClickThrottle() => _lastPrevClickMs = 0;

    public void ResetNextClickThrottle() => _lastNextClickMs = 0;

    public void ResetActionClickThrottle() => _lastActionClickMs = 0;

    public void Sync(int merchantId, MirMerchantMode mode, int goodsCount, int maxLines)
    {
        goodsCount = Math.Max(0, goodsCount);

        if (merchantId != _merchantId)
        {
            _merchantId = merchantId;
            _mode = mode;
            TopIndex = 0;
            SelectedIndex = -1;
            DetailItemName = string.Empty;
        }

        if (_mode != mode)
        {
            _mode = mode;
            TopIndex = 0;
            SelectedIndex = -1;
        }

        if (SelectedIndex >= goodsCount)
            SelectedIndex = -1;

        if (mode == MirMerchantMode.DetailMenu)
        {
            TopIndex = 0;
            return;
        }

        if (maxLines <= 0)
            return;

        int maxTop = Math.Max(0, goodsCount - maxLines);
        TopIndex = Math.Clamp(TopIndex, 0, maxTop);
    }

    public void ApplyBuyItemSuccess(MirMerchantBuyItemSuccessUpdate update)
    {
        if (!update.Removed)
            return;

        int lastIndex = Math.Max(0, update.GoodsCount) - 1;
        if (SelectedIndex > lastIndex)
            SelectedIndex = lastIndex;
    }

    public void SelectItem(int index, IReadOnlyList<MirMerchantGoods> goods, bool logUi)
    {
        if ((uint)index >= (uint)goods.Count)
            return;

        SelectedIndex = index;

        if (!logUi)
            return;

        MirMerchantGoods selected = goods[index];
        if (!string.IsNullOrWhiteSpace(selected.Name))
            _log?.Invoke($"[shop] select '{selected.Name}' index={index}");
    }

    public static bool TryHitTestClassicListRow(int localX, int localY, int topIndex, int itemCount, out int index)
    {
        index = -1;

        if (localX < ClassicMenuListX ||
            localX >= ClassicMenuListX + ClassicMenuListWidth ||
            localY < ClassicMenuListY ||
            localY > ClassicMenuListY + (ClassicMenuMaxLines * ClassicMenuLineHeight))
        {
            return false;
        }

        int row = (localY - ClassicMenuListY) / ClassicMenuLineHeight;
        int candidate = Math.Max(0, topIndex) + row;
        if ((uint)candidate >= (uint)Math.Max(0, itemCount))
            return false;

        index = candidate;
        return true;
    }

    public static int GetClassicDurabilityTextX(bool storageListMode) =>
        storageListMode ? ClassicMenuStorageDurabilityTextX : ClassicMenuDurabilityTextX;

    public static string FormatClassicStorageDurability(MirMerchantGoods goods) =>
        $"{goods.Stock.ToString(CultureInfo.InvariantCulture)}/{goods.Grade.ToString(CultureInfo.InvariantCulture)}";

    public static string FormatClassicPrice(int price, string? goldName)
    {
        string suffix = string.IsNullOrWhiteSpace(goldName)
            ? Grobal2.sSTRING_GOLDNAME
            : goldName.Trim();
        return price.ToString(CultureInfo.InvariantCulture) + suffix;
    }

    public static string FormatClassicGrade(int grade) =>
        grade == -1 ? "-->>" : grade.ToString(CultureInfo.InvariantCulture);

    public static ClassicTextLine[] BuildClassicTextLines(
        IReadOnlyList<MirMerchantGoods> goods,
        int topIndex,
        int selectedIndex,
        bool storageListMode,
        int panelX,
        int panelY,
        string? goldName)
    {
        ArgumentNullException.ThrowIfNull(goods);

        int top = Math.Max(0, topIndex);
        int shown = Math.Min(ClassicMenuMaxLines, Math.Max(0, goods.Count - top));
        int durabilityTextX = GetClassicDurabilityTextX(storageListMode);
        var lines = new List<ClassicTextLine>((storageListMode ? 2 : 3) + (shown * (storageListMode ? 2 : 3)));

        lines.Add(new ClassicTextLine(
            "物品列表",
            panelX + ClassicMenuNameTextX,
            panelY + ClassicMenuHeaderY,
            ClassicMenuTextTColor,
            ClassicMenuTextDrawMode));
        if (!storageListMode)
        {
            lines.Add(new ClassicTextLine(
                "费用",
                panelX + ClassicMenuPriceTextX,
                panelY + ClassicMenuHeaderY,
                ClassicMenuTextTColor,
                ClassicMenuTextDrawMode));
        }

        lines.Add(new ClassicTextLine(
            "持久",
            panelX + durabilityTextX,
            panelY + ClassicMenuHeaderY,
            ClassicMenuTextTColor,
            ClassicMenuTextDrawMode));

        for (int row = 0; row < shown; row++)
        {
            int index = top + row;
            MirMerchantGoods goodsRow = goods[index];
            if (string.IsNullOrWhiteSpace(goodsRow.Name))
                continue;

            int color = index == selectedIndex ? ClassicMenuSelectedTextTColor : ClassicMenuTextTColor;
            int y = panelY + ClassicMenuListY + (row * ClassicMenuLineHeight);
            lines.Add(new ClassicTextLine(goodsRow.Name, panelX + ClassicMenuNameTextX, y, color, ClassicMenuTextDrawMode));
            if (storageListMode)
            {
                lines.Add(new ClassicTextLine(
                    FormatClassicStorageDurability(goodsRow),
                    panelX + durabilityTextX,
                    y,
                    color,
                    ClassicMenuTextDrawMode));
            }
            else
            {
                lines.Add(new ClassicTextLine(
                    FormatClassicPrice(goodsRow.Price, goldName),
                    panelX + ClassicMenuPriceTextX,
                    y,
                    color,
                    ClassicMenuTextDrawMode));
                lines.Add(new ClassicTextLine(
                    FormatClassicGrade(goodsRow.Grade),
                    panelX + durabilityTextX,
                    y,
                    color,
                    ClassicMenuTextDrawMode));
            }
        }

        return lines.ToArray();
    }

    public static (int X, int Y) GetClassicTooltipAnchor(bool storageListMode, int itemIndex, int topIndex)
    {
        int row = itemIndex - Math.Max(0, topIndex);
        int x = storageListMode ? ClassicMenuStorageTooltipX : ClassicMenuNormalTooltipX;
        int y = storageListMode ? ClassicMenuStorageTooltipY : ClassicMenuNormalTooltipY;
        return (x, y + (row * ClassicMenuLineHeight));
    }

    public static bool ShouldClearClassicTooltipOnMouseMove(int localX, int localY, int panelWidth, int panelHeight)
    {
        if (panelWidth <= 0 || panelHeight <= 0)
            return true;

        return localX < ClassicMenuHintClearLeft ||
            localX > panelWidth - ClassicMenuHintClearRightInset ||
            localY < ClassicMenuHintClearTop ||
            localY > panelHeight - ClassicMenuHintClearBottomInset;
    }

    public static int GetClassicButtonImageIndex(ClassicButton button) => button switch
    {
        ClassicButton.Prev => ClassicMenuPrevButtonImageIndex,
        ClassicButton.Next => ClassicMenuNextButtonImageIndex,
        ClassicButton.Action => ClassicMenuActionButtonImageIndex,
        ClassicButton.Close => ClassicMenuCloseButtonImageIndex,
        _ => -1
    };

    public static int GetClassicButtonDrawImageIndex(ClassicButton button, bool downed)
    {
        _ = downed;
        return GetClassicButtonImageIndex(button);
    }

    public static MirLegacyClickSound GetClassicButtonClickSound(ClassicButton button) =>
        button == ClassicButton.None ? MirLegacyClickSound.None : ClassicMenuButtonClickSound;

    public static bool IsClassicSubMenuBuyCountValid(int count) =>
        count > 0 && count <= ClassicSubMenuBuyCountMax;

    public static (int X, int Y) GetClassicButtonOffset(ClassicButton button) => button switch
    {
        ClassicButton.Prev => (ClassicMenuPrevButtonX, ClassicMenuPrevButtonY),
        ClassicButton.Next => (ClassicMenuNextButtonX, ClassicMenuNextButtonY),
        ClassicButton.Action => (ClassicMenuActionButtonX, ClassicMenuActionButtonY),
        ClassicButton.Close => (ClassicMenuCloseButtonX, ClassicMenuCloseButtonY),
        _ => (0, 0)
    };

    public static ClassicImageDraw[] BuildClassicImageDrawSequence(
        bool prevDowned,
        bool nextDowned,
        bool actionDowned,
        bool closeDowned) =>
    [
        new(ClassicButton.None, ClassicMenuDialogImageIndex, 0, 0),
        new(ClassicButton.Prev, GetClassicButtonDrawImageIndex(ClassicButton.Prev, prevDowned), ClassicMenuPrevButtonX, ClassicMenuPrevButtonY),
        new(ClassicButton.Next, GetClassicButtonDrawImageIndex(ClassicButton.Next, nextDowned), ClassicMenuNextButtonX, ClassicMenuNextButtonY),
        new(ClassicButton.Action, GetClassicButtonDrawImageIndex(ClassicButton.Action, actionDowned), ClassicMenuActionButtonX, ClassicMenuActionButtonY),
        new(ClassicButton.Close, GetClassicButtonDrawImageIndex(ClassicButton.Close, closeDowned), ClassicMenuCloseButtonX, ClassicMenuCloseButtonY)
    ];

    public static bool IsClassicButtonOpaqueHit(ClassicButton button, IMirLegacyHitMask? hitMask, int localX, int localY)
    {
        if (button == ClassicButton.None || GetClassicButtonImageIndex(button) < 0 || hitMask == null)
            return false;

        return hitMask.IsOpaque(localX, localY);
    }

    public void TryScrollPrev(int goodsCount, int maxLines)
    {
        if (goodsCount <= 0 || maxLines <= 0)
            return;

        if (!TryBeginPrev())
            return;

        int pageStep = Math.Max(1, maxLines - 1);
        TopIndex = Math.Max(0, TopIndex - pageStep);
    }

    public void TryScrollNext(int goodsCount, int maxLines)
    {
        if (goodsCount <= 0 || maxLines <= 0)
            return;

        if (!TryBeginNext())
            return;

        int maxTop = Math.Max(0, goodsCount - maxLines);
        int pageStep = Math.Max(1, maxLines - 1);
        if (TopIndex + maxLines < goodsCount)
            TopIndex = Math.Min(maxTop, TopIndex + pageStep);
    }

    public async ValueTask TryDetailPrevAsync(int merchantId, int currentTopLine, CancellationToken token)
    {
        if (!TryBeginPrev())
            return;

        if (merchantId <= 0)
        {
            _log?.Invoke("[shop] detail page ignored: merchant not set");
            return;
        }

        if (string.IsNullOrWhiteSpace(DetailItemName))
        {
            _log?.Invoke("[shop] detail page ignored: no detail item name");
            return;
        }

        int topLine = Math.Max(0, currentTopLine);
        int nextTopLine = Math.Max(0, topLine - DetailPageStep);
        _world.SetMerchantMenuTopLine(nextTopLine);
        await TrySendDetailAsync(merchantId, nextTopLine, DetailItemName, token);
    }

    public async ValueTask TryDetailNextAsync(int merchantId, int currentTopLine, CancellationToken token)
    {
        if (!TryBeginNext())
            return;

        if (merchantId <= 0)
        {
            _log?.Invoke("[shop] detail page ignored: merchant not set");
            return;
        }

        if (string.IsNullOrWhiteSpace(DetailItemName))
        {
            _log?.Invoke("[shop] detail page ignored: no detail item name");
            return;
        }

        int topLine = Math.Max(0, currentTopLine);
        int nextTopLine = topLine + DetailPageStep;
        _world.SetMerchantMenuTopLine(nextTopLine);
        await TrySendDetailAsync(merchantId, nextTopLine, DetailItemName, token);
    }

    public async ValueTask TryActionAsync(int merchantId, MirMerchantMode mode, MirMerchantGoods selected, ushort buyCount, CancellationToken token)
    {
        if (!TryBeginAction())
            return;

        if (merchantId <= 0)
        {
            _log?.Invoke("[shop] action ignored: merchant not set");
            return;
        }

        string itemName = (selected.Name ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(itemName))
        {
            _log?.Invoke("[shop] action ignored: empty item name");
            return;
        }

        if (mode == MirMerchantMode.MakeDrug)
        {
            try
            {
                await _session.SendClientStringAsync(Grobal2.CM_USERMAKEDRUGITEM, merchantId, 0, 0, 0, itemName, token);
                _log?.Invoke($"[shop] CM_USERMAKEDRUGITEM merchant={merchantId} '{itemName}'");
            }
            catch (Exception ex)
            {
                _log?.Invoke($"[shop] CM_USERMAKEDRUGITEM send failed: {ex.GetType().Name}: {ex.Message}");
            }

            return;
        }

        if (selected.SubMenu > 0 && selected.SubMenu != 2)
        {
            DetailItemName = itemName;
            _world.SetMerchantMenuTopLine(0);
            await TrySendDetailAsync(merchantId, topLine: 0, itemName, token);
            return;
        }

        if (selected.SubMenu == 2)
        {
            if (!IsClassicSubMenuBuyCountValid(buyCount))
            {
                _log?.Invoke($"[shop] buy ignored: count out of legacy range ({buyCount})");
                return;
            }
        }

        int itemServerIndex = selected.Stock;
        ushort lo = unchecked((ushort)(itemServerIndex & 0xFFFF));
        ushort hi = unchecked((ushort)((itemServerIndex >> 16) & 0xFFFF));

        try
        {
            await _session.SendClientStringAsync(Grobal2.CM_USERBUYITEM, merchantId, lo, hi, buyCount, itemName, token);
            _log?.Invoke($"[shop] CM_USERBUYITEM merchant={merchantId} idx={itemServerIndex} count={buyCount} '{itemName}'");
        }
        catch (Exception ex)
        {
            _log?.Invoke($"[shop] CM_USERBUYITEM send failed: {ex.GetType().Name}: {ex.Message}");
        }
    }

    private bool TryBeginPrev() => TryBeginButtonAction(ref _lastPrevClickMs);

    private bool TryBeginNext() => TryBeginButtonAction(ref _lastNextClickMs);

    private bool TryBeginAction() => TryBeginButtonAction(ref _lastActionClickMs);

    private static bool TryBeginButtonAction(ref long lastClickMs)
    {
        long nowMs = Environment.TickCount64;
        if (nowMs - lastClickMs < ButtonClickThrottleMs)
            return false;

        lastClickMs = nowMs;
        return true;
    }

    private async ValueTask TrySendDetailAsync(int merchantId, int topLine, string itemName, CancellationToken token)
    {
        ushort topLineU16 = unchecked((ushort)Math.Clamp(topLine, 0, 65535));

        try
        {
            await _session.SendClientStringAsync(Grobal2.CM_USERGETDETAILITEM, merchantId, topLineU16, 0, 0, itemName, token);
            _log?.Invoke($"[shop] CM_USERGETDETAILITEM merchant={merchantId} topLine={topLine} '{itemName}'");
        }
        catch (Exception ex)
        {
            _log?.Invoke($"[shop] CM_USERGETDETAILITEM send failed: {ex.GetType().Name}: {ex.Message}");
        }
    }
}
