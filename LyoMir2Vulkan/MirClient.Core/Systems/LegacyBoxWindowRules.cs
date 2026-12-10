using MirClient.Core.LegacyUi;

namespace MirClient.Core.Systems;

public enum LegacyBoxWindowButton
{
    None = 0,
    Flash = 1,
    Slot1 = 2,
    Slot2 = 3,
    Slot3 = 4,
    Slot4 = 5,
    Slot5 = 6,
    Slot6 = 7,
    Slot7 = 8,
    Slot8 = 9,
    Slot9 = 10
}

public readonly record struct LegacyBoxWindowRect(
    int Left,
    int Top,
    int Width,
    int Height)
{
    public int RightExclusive => Left + Width;
    public int BottomExclusive => Top + Height;
}

public readonly record struct LegacyBoxButtonControlSpec(
    LegacyBoxWindowButton Button,
    int SlotIndex,
    int FaceIndex,
    int MoveIndex,
    int DownIndex,
    long ClickThrottleMs,
    MirLegacyClickSound ClickSound);

public static class LegacyBoxWindowRules
{
    public const int WindowImageIndex = 510;
    public const int WindowLeftCenterOffset = 152;
    public const int WindowTopFromBottom = 510;

    public const int SlotImageIndex = 514;
    public const int CenterSlotImageIndex = 513;
    public const int FlashButtonImageIndex = 511;
    public const int FlashButtonEffectBaseIndex = 515;
    public const int SelectedLightBaseIndex = 600;
    public const int SlotWidth = 34;
    public const int SlotHeight = 31;
    public const int FlashLeft = 27;
    public const int FlashTop = 175;
    public const long ButtonClickInvMs = MirLegacyButton.DefaultClickThrottleMs;
    public const MirLegacyClickSound ButtonClickSound = MirLegacyClickSound.None;

    public static readonly LegacyBoxWindowButton[] Buttons =
    {
        LegacyBoxWindowButton.Flash,
        LegacyBoxWindowButton.Slot1,
        LegacyBoxWindowButton.Slot2,
        LegacyBoxWindowButton.Slot3,
        LegacyBoxWindowButton.Slot4,
        LegacyBoxWindowButton.Slot5,
        LegacyBoxWindowButton.Slot6,
        LegacyBoxWindowButton.Slot7,
        LegacyBoxWindowButton.Slot8,
        LegacyBoxWindowButton.Slot9
    };

    public static LegacyBoxWindowRect GetWindowRect(int screenWidth, int screenHeight, int width, int height)
    {
        int left = Math.Clamp((screenWidth / 2) - WindowLeftCenterOffset, 0, Math.Max(0, screenWidth - width));
        int top = Math.Clamp(screenHeight - WindowTopFromBottom, 0, Math.Max(0, screenHeight - height));
        return new LegacyBoxWindowRect(left, top, Math.Max(0, width), Math.Max(0, height));
    }

    public static LegacyBoxWindowRect GetButtonRect(
        LegacyBoxWindowButton button,
        int windowLeft,
        int windowTop,
        int width = SlotWidth,
        int height = SlotHeight)
    {
        (int x, int y) = button switch
        {
            LegacyBoxWindowButton.Flash => (FlashLeft, FlashTop),
            LegacyBoxWindowButton.Slot1 => (30, 26),
            LegacyBoxWindowButton.Slot2 => (80, 26),
            LegacyBoxWindowButton.Slot3 => (130, 26),
            LegacyBoxWindowButton.Slot4 => (130, 76),
            LegacyBoxWindowButton.Slot5 => (130, 126),
            LegacyBoxWindowButton.Slot6 => (80, 126),
            LegacyBoxWindowButton.Slot7 => (30, 126),
            LegacyBoxWindowButton.Slot8 => (30, 76),
            LegacyBoxWindowButton.Slot9 => (75, 71),
            _ => (0, 0)
        };

        return new LegacyBoxWindowRect(windowLeft + x, windowTop + y, Math.Max(0, width), Math.Max(0, height));
    }

    public static int GetButtonImageIndex(LegacyBoxWindowButton button) =>
        button switch
        {
            LegacyBoxWindowButton.Flash => FlashButtonImageIndex,
            LegacyBoxWindowButton.Slot9 => CenterSlotImageIndex,
            LegacyBoxWindowButton.Slot1 or
            LegacyBoxWindowButton.Slot2 or
            LegacyBoxWindowButton.Slot3 or
            LegacyBoxWindowButton.Slot4 or
            LegacyBoxWindowButton.Slot5 or
            LegacyBoxWindowButton.Slot6 or
            LegacyBoxWindowButton.Slot7 or
            LegacyBoxWindowButton.Slot8 => SlotImageIndex,
            _ => -1
        };

    public static LegacyBoxButtonControlSpec BuildButtonControlSpec(LegacyBoxWindowButton button)
    {
        int imageIndex = GetButtonImageIndex(button);
        return new LegacyBoxButtonControlSpec(
            button,
            GetSlotIndex(button),
            imageIndex,
            imageIndex,
            imageIndex,
            ButtonClickInvMs,
            button == LegacyBoxWindowButton.None ? MirLegacyClickSound.None : ButtonClickSound);
    }

    public static LegacyBoxWindowButton GetSlotButton(int slotIndex) =>
        slotIndex switch
        {
            0 => LegacyBoxWindowButton.Slot1,
            1 => LegacyBoxWindowButton.Slot2,
            2 => LegacyBoxWindowButton.Slot3,
            3 => LegacyBoxWindowButton.Slot4,
            4 => LegacyBoxWindowButton.Slot5,
            5 => LegacyBoxWindowButton.Slot6,
            6 => LegacyBoxWindowButton.Slot7,
            7 => LegacyBoxWindowButton.Slot8,
            8 => LegacyBoxWindowButton.Slot9,
            _ => LegacyBoxWindowButton.None
        };

    public static int GetSlotIndex(LegacyBoxWindowButton button) =>
        button switch
        {
            LegacyBoxWindowButton.Slot1 => 0,
            LegacyBoxWindowButton.Slot2 => 1,
            LegacyBoxWindowButton.Slot3 => 2,
            LegacyBoxWindowButton.Slot4 => 3,
            LegacyBoxWindowButton.Slot5 => 4,
            LegacyBoxWindowButton.Slot6 => 5,
            LegacyBoxWindowButton.Slot7 => 6,
            LegacyBoxWindowButton.Slot8 => 7,
            LegacyBoxWindowButton.Slot9 => 8,
            _ => -1
        };

    public static bool Contains(LegacyBoxWindowRect rect, int x, int y) =>
        x >= rect.Left &&
        x < rect.RightExclusive &&
        y >= rect.Top &&
        y < rect.BottomExclusive;
}
