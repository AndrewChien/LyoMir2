using MirClient.Protocol;
using MirClient.Core.LegacyUi;

namespace MirClient.Core.Systems;

public enum LegacyYbDealPostEditField
{
    None = 0,
    TargetName = 1,
    Price = 2
}

public enum LegacyYbDealPostButton
{
    None = 0,
    Ok = 1,
    Cancel = 2,
    Close = 3
}

public readonly record struct LegacyYbDealPostEditLayout(
    LegacyYbDealPostEditField Field,
    int Left,
    int Top,
    int Width,
    int Height,
    int MaxGbkBytes,
    bool NumberOnly);

public readonly record struct LegacyYbDealPostButtonLayout(
    LegacyYbDealPostButton Button,
    int Left,
    int Top,
    int NormalImageIndex,
    int DownImageIndex,
    bool UsesWMain3,
    bool DrawNormal,
    bool DrawDown);

public readonly record struct LegacyYbDealPostGridHit(
    int Col,
    int Row,
    int Index,
    bool VisibleSlot);

public static class LegacyYbDealPostWindowRules
{
    public const int WindowImageIndex = 209;
    public const int OkButtonImageIndex = 210;
    public const int OkButtonDownImageIndex = 211;
    public const int CancelButtonImageIndex = 212;
    public const int CancelButtonDownImageIndex = 213;
    public const int CloseButtonImageIndex = 64;

    public const int WindowLayoutWidth = 208;
    public const int WindowRightMargin = 30;
    public const int WindowTop = 0;

    public const int CloseButtonLeft = 190;
    public const int CloseButtonTop = 2;
    public const int OkButtonLeft = 87;
    public const int OkButtonTop = 173;
    public const int CancelButtonLeft = 148;
    public const int CancelButtonTop = 173;

    public const int GridLeft = 15;
    public const int GridTop = 29;
    public const int GridColumns = 5;
    public const int GridRows = 2;
    public const int GridColWidth = 36;
    public const int GridRowHeight = 32;
    public const int GridControlHeight = 33 * GridRows;
    public const int GridWidth = GridColumns * GridColWidth;
    public const int GridHeight = GridControlHeight;
    public const int GridTooltipRowStride = 34;
    public const int GridIconOffsetX = -1;
    public const int GridIconOffsetY = 1;
    public const int DiamondColumn = 4;
    public const int DiamondRow = 1;
    public const int DiamondIndex = (DiamondRow * GridColumns) + DiamondColumn;
    public const int ItemSlotCount = DiamondIndex;
    public const int MovingItemIndexBase = -30;
    public const int DiamondTextLeft = GridLeft + (GridColWidth * DiamondColumn);
    public const int DiamondCountTextTop = GridTop + 35;
    public const int DiamondNameTextTop = GridTop + 48;
    public const string DiamondName = "金刚石";

    public const int TargetNameEditLeft = 93;
    public const int TargetNameEditTop = 114;
    public const int PriceEditLeft = 93;
    public const int PriceEditTop = 144;
    public const int EditWidth = 132;
    public const int EditHeight = 18;

    public const int TargetNameMaxGbkBytes = Grobal2.ActorNameLen;
    public const int PriceMaxGbkBytes = 4;
    public const int PriceMaxValue = 9999;
    public const int DiamondMaxValue = 9999;
    public const int EditCaretBlinkMs = 400;
    public const int ButtonClickInvMs = 150;

    public static int GetWindowLeft(int screenWidth, int backgroundWidth)
    {
        int maxX = Math.Max(0, screenWidth - Math.Max(0, backgroundWidth));
        return Math.Clamp(screenWidth - WindowLayoutWidth - WindowRightMargin, 0, maxX);
    }

    public static bool TryGetEditLayout(LegacyYbDealPostEditField field, out LegacyYbDealPostEditLayout layout)
    {
        layout = field switch
        {
            LegacyYbDealPostEditField.TargetName => new LegacyYbDealPostEditLayout(
                field,
                TargetNameEditLeft,
                TargetNameEditTop,
                EditWidth,
                EditHeight,
                TargetNameMaxGbkBytes,
                NumberOnly: false),
            LegacyYbDealPostEditField.Price => new LegacyYbDealPostEditLayout(
                field,
                PriceEditLeft,
                PriceEditTop,
                EditWidth,
                EditHeight,
                PriceMaxGbkBytes,
                NumberOnly: true),
            _ => default
        };

        return field is LegacyYbDealPostEditField.TargetName or LegacyYbDealPostEditField.Price;
    }

    public static LegacyYbDealPostEditField GetNextEditField(LegacyYbDealPostEditField field) => field switch
    {
        LegacyYbDealPostEditField.TargetName => LegacyYbDealPostEditField.Price,
        LegacyYbDealPostEditField.Price => LegacyYbDealPostEditField.TargetName,
        _ => LegacyYbDealPostEditField.TargetName
    };

    public static bool TryGetButtonLayout(LegacyYbDealPostButton button, out LegacyYbDealPostButtonLayout layout)
    {
        layout = button switch
        {
            LegacyYbDealPostButton.Ok => new LegacyYbDealPostButtonLayout(
                button,
                OkButtonLeft,
                OkButtonTop,
                OkButtonImageIndex,
                OkButtonDownImageIndex,
                UsesWMain3: true,
                DrawNormal: true,
                DrawDown: true),
            LegacyYbDealPostButton.Cancel => new LegacyYbDealPostButtonLayout(
                button,
                CancelButtonLeft,
                CancelButtonTop,
                CancelButtonImageIndex,
                CancelButtonDownImageIndex,
                UsesWMain3: true,
                DrawNormal: true,
                DrawDown: true),
            LegacyYbDealPostButton.Close => new LegacyYbDealPostButtonLayout(
                button,
                CloseButtonLeft,
                CloseButtonTop,
                CloseButtonImageIndex,
                CloseButtonImageIndex,
                UsesWMain3: false,
                DrawNormal: false,
                DrawDown: true),
            _ => default
        };

        return button is LegacyYbDealPostButton.Ok or LegacyYbDealPostButton.Cancel or LegacyYbDealPostButton.Close;
    }

    public static int GetButtonImageIndex(LegacyYbDealPostButton button, bool down)
    {
        return TryGetButtonLayout(button, out LegacyYbDealPostButtonLayout layout)
            ? (down ? layout.DownImageIndex : layout.NormalImageIndex)
            : -1;
    }

    public static bool ShouldDrawButtonImage(LegacyYbDealPostButton button, bool down)
    {
        return TryGetButtonLayout(button, out LegacyYbDealPostButtonLayout layout) &&
               (down ? layout.DrawDown : layout.DrawNormal);
    }

    public static bool IsButtonOpaqueHit(LegacyYbDealPostButton button, IMirLegacyHitMask? hitMask, int localX, int localY)
    {
        if (!TryGetButtonLayout(button, out _) || hitMask == null)
            return false;

        return hitMask.IsOpaque(localX, localY);
    }

    public static bool TryHitGridLocal(float localX, float localY, out LegacyYbDealPostGridHit hit)
    {
        hit = default;

        if (localX < 0 || localY < 0 || localX >= GridWidth || localY >= GridControlHeight)
            return false;

        int col = (int)(localX / GridColWidth);
        int row = (int)(localY / GridRowHeight);
        int index = (row * GridColumns) + col;
        bool visibleSlot = col >= 0 &&
            col < GridColumns &&
            row >= 0 &&
            row < GridRows &&
            index >= 0 &&
            index < GridColumns * GridRows;

        hit = new LegacyYbDealPostGridHit(col, row, index, visibleSlot);
        return true;
    }

    public static int GetMovingItemIndex(int slot) =>
        (uint)slot < ItemSlotCount ? MovingItemIndexBase - slot : int.MinValue;

    public static bool TryGetSlotFromMovingItemIndex(int movingIndex, out int slot)
    {
        slot = MovingItemIndexBase - movingIndex;
        return (uint)slot < ItemSlotCount;
    }

    public static (int X, int Y) GetGridTooltipAnchor(int panelX, int panelY, int col, int row) =>
        (panelX + GridLeft + (col * GridColWidth), panelY + GridTop + ((row + 1) * GridTooltipRowStride));

    public static (int X, int Y) GetGridItemIconPosition(int slotLeft, int slotTop, int imageWidth, int imageHeight) =>
        (slotLeft + ((GridColWidth - imageWidth) / 2) + GridIconOffsetX,
         slotTop + ((GridRowHeight - imageHeight) / 2) + GridIconOffsetY);

    public static bool ShouldShowGridItemTooltip(string itemName, bool movingItemHasName) =>
        !movingItemHasName && !string.IsNullOrWhiteSpace(itemName);

    public static bool ShouldShowDiamondTooltip(int diamondCount, bool movingItemHasName) =>
        diamondCount > 0 && ShouldShowGridItemTooltip(DiamondName, movingItemHasName);
}
