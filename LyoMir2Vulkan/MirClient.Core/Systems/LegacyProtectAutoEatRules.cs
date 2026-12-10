using MirClient.Core.LocalConfig;
using MirClient.Protocol.Packets;

namespace MirClient.Core.Systems;

public enum LegacyProtectAutoEatDecisionKind
{
    None = 0,
    EatItem = 1,
    Hint = 2
}

public enum LegacyProtectAutoEatReason
{
    None = 0,
    Hp = 1,
    Mp = 2,
    Special = 3,
    Book = 4
}

public readonly record struct LegacyProtectAutoEatState(
    long HealthHpTickMs,
    long HealthMpTickMs,
    long HealthSpTickMs,
    long HealthBookTickMs,
    long MsgHintTickMs);

public readonly record struct LegacyProtectAutoEatDecision(
    LegacyProtectAutoEatDecisionKind Kind,
    LegacyProtectAutoEatReason Reason,
    int SlotIndex,
    ClientItem Item,
    string HintText,
    LegacyProtectAutoEatState State)
{
    public bool ShouldEat => Kind == LegacyProtectAutoEatDecisionKind.EatItem && SlotIndex >= 0 && Item.MakeIndex != 0;
    public bool ShouldHint => Kind == LegacyProtectAutoEatDecisionKind.Hint && !string.IsNullOrEmpty(HintText);

    public static LegacyProtectAutoEatDecision None(LegacyProtectAutoEatState state) =>
        new(LegacyProtectAutoEatDecisionKind.None, LegacyProtectAutoEatReason.None, -1, default, string.Empty, state);
}

public static class LegacyProtectAutoEatRules
{
    public const long TimerIntervalMs = 100;
    public const long HintIntervalMs = 15_000;
    public const int MinimumEmptySlotsForPackage = 5;
    public const int HintForegroundTColor = LegacyTextRenderingRules.ClLime;
    public const int HintBackgroundTColor = LegacyTextRenderingRules.ClBlack;
    public const int HintSeconds = 10;

    public static LegacyProtectAutoEatDecision EvaluatePlayer(
        ReadOnlySpan<ClientItem> bagSlots,
        ClientSetIni.ProtectSettings settings,
        int hp,
        int maxHp,
        int mp,
        int maxMp,
        bool needSpecial,
        long nowMs,
        LegacyProtectAutoEatState state)
    {
        LegacyProtectBagScan scan = ScanPlayerBag(bagSlots, settings);
        return Evaluate(
            scan,
            settings.RenewHPIsAuto,
            settings.RenewMPIsAuto,
            settings.RenewSpecialIsAuto,
            settings.RenewBookIsAuto,
            settings.RenewSpecialIsAutoMP,
            settings.RenewHPPercent,
            settings.RenewMPPercent,
            settings.RenewSpecialPercent,
            settings.RenewBookPercent,
            settings.RenewHPTime,
            settings.RenewMPTime,
            settings.RenewSpecialTime,
            settings.RenewBookTime,
            hp,
            maxHp,
            mp,
            maxMp,
            needSpecial,
            nowMs,
            state,
            hero: false,
            heroName: string.Empty,
            selectedBookName: LegacySettingsProtectPageRules.GetRenewBookCaption(settings.RenewBookNowBookIndex));
    }

    public static LegacyProtectAutoEatDecision EvaluateHero(
        ReadOnlySpan<ClientItem> bagSlots,
        int heroBagSize,
        ClientSetIni.ProtectSettings settings,
        int hp,
        int maxHp,
        int mp,
        int maxMp,
        bool needSpecial,
        long nowMs,
        LegacyProtectAutoEatState state,
        string heroName = "")
    {
        LegacyProtectBagScan scan = ScanHeroBag(bagSlots, heroBagSize);
        return Evaluate(
            scan,
            settings.HeroRenewHPIsAuto,
            settings.HeroRenewMPIsAuto,
            settings.HeroRenewSpecialIsAuto,
            renewBookEnabled: false,
            settings.RenewSpecialIsAutoMP,
            settings.HeroRenewHPPercent,
            settings.HeroRenewMPPercent,
            settings.HeroRenewSpecialPercent,
            renewBookPercent: 0,
            settings.HeroRenewHPTime,
            settings.HeroRenewMPTime,
            settings.HeroRenewSpecialTime,
            renewBookTime: 0,
            hp,
            maxHp,
            mp,
            maxMp,
            needSpecial,
            nowMs,
            state,
            hero: true,
            heroName,
            selectedBookName: string.Empty);
    }

    public static bool ShouldRunSpecialPass(int hp, int maxHp, int specialPercent) =>
        IsPercentBelow(hp, maxHp, specialPercent);

    public static int GetLegacyPercent(int value, int max)
    {
        if (max == 0)
            return 0;

        return (int)Math.Round(value / (double)max * 100d, MidpointRounding.ToEven);
    }

    private static LegacyProtectAutoEatDecision Evaluate(
        LegacyProtectBagScan scan,
        bool renewHpEnabled,
        bool renewMpEnabled,
        bool renewSpecialEnabled,
        bool renewBookEnabled,
        bool renewSpecialOnMpEnabled,
        int renewHpPercent,
        int renewMpPercent,
        int renewSpecialPercent,
        int renewBookPercent,
        int renewHpTime,
        int renewMpTime,
        int renewSpecialTime,
        int renewBookTime,
        int hp,
        int maxHp,
        int mp,
        int maxMp,
        bool needSpecial,
        long nowMs,
        LegacyProtectAutoEatState state,
        bool hero,
        string heroName,
        string selectedBookName)
    {
        bool hintReady = nowMs - state.MsgHintTickMs > HintIntervalMs;
        if (hintReady)
            state = state with { MsgHintTickMs = nowMs };

        LegacyProtectAutoEatDecision pendingHint = LegacyProtectAutoEatDecision.None(state);
        bool eatSpecial = false;

        if (!needSpecial &&
            renewHpEnabled &&
            IsPercentBelow(hp, maxHp, renewHpPercent) &&
            nowMs - state.HealthHpTickMs > renewHpTime)
        {
            state = state with { HealthHpTickMs = nowMs };
            if (scan.HpSlotIndex >= 0)
                return Eat(LegacyProtectAutoEatReason.Hp, scan.HpSlotIndex, scan.HpItem, state);

            if (scan.EmptyCount >= MinimumEmptySlotsForPackage && scan.HpPackageSlotIndex >= 0)
                return Eat(LegacyProtectAutoEatReason.Hp, scan.HpPackageSlotIndex, scan.HpPackageItem, state);

            eatSpecial = true;
            if (hintReady)
                pendingHint = Hint(LegacyProtectAutoEatReason.Hp, BuildHpEmptyText(hero, heroName), state);
        }

        if (!needSpecial &&
            renewMpEnabled &&
            IsPercentBelow(mp, maxMp, renewMpPercent) &&
            nowMs - state.HealthMpTickMs > renewMpTime)
        {
            state = state with { HealthMpTickMs = nowMs };
            if (scan.MpSlotIndex >= 0)
                return Eat(LegacyProtectAutoEatReason.Mp, scan.MpSlotIndex, scan.MpItem, state);

            if (scan.EmptyCount >= MinimumEmptySlotsForPackage && scan.MpPackageSlotIndex >= 0)
                return Eat(LegacyProtectAutoEatReason.Mp, scan.MpPackageSlotIndex, scan.MpPackageItem, state);

            if (renewSpecialOnMpEnabled)
                eatSpecial = true;
            if (hintReady)
                pendingHint = Hint(LegacyProtectAutoEatReason.Mp, BuildMpEmptyText(hero, heroName), state);
        }

        bool specialTimeReady = hero
            ? nowMs - state.HealthSpTickMs >= renewSpecialTime
            : nowMs - state.HealthSpTickMs > renewSpecialTime;
        if (renewSpecialEnabled &&
            (needSpecial || eatSpecial || (renewSpecialOnMpEnabled && IsPercentBelow(mp, maxMp, renewSpecialPercent))) &&
            specialTimeReady)
        {
            state = state with { HealthSpTickMs = nowMs };
            if (scan.SpecialSlotIndex >= 0)
                return Eat(LegacyProtectAutoEatReason.Special, scan.SpecialSlotIndex, scan.SpecialItem, state);

            if (scan.EmptyCount >= MinimumEmptySlotsForPackage && scan.SpecialPackageSlotIndex >= 0)
                return Eat(LegacyProtectAutoEatReason.Special, scan.SpecialPackageSlotIndex, scan.SpecialPackageItem, state);

            if (hintReady)
                pendingHint = Hint(LegacyProtectAutoEatReason.Special, BuildSpecialEmptyText(hero, heroName), state);
        }

        if (!hero &&
            renewBookEnabled &&
            IsPercentBelow(hp, maxHp, renewBookPercent) &&
            nowMs - state.HealthBookTickMs > renewBookTime)
        {
            state = state with { HealthBookTickMs = nowMs };
            if (scan.BookSlotIndex >= 0)
                return Eat(LegacyProtectAutoEatReason.Book, scan.BookSlotIndex, scan.BookItem, state);

            if (scan.EmptyCount >= MinimumEmptySlotsForPackage && scan.BookPackageSlotIndex >= 0)
                return Eat(LegacyProtectAutoEatReason.Book, scan.BookPackageSlotIndex, scan.BookPackageItem, state);

            if (hintReady)
                pendingHint = Hint(LegacyProtectAutoEatReason.Book, $"你的{selectedBookName}已经用完！", state);
        }

        return pendingHint with { State = state };
    }

    private static LegacyProtectBagScan ScanPlayerBag(ReadOnlySpan<ClientItem> bagSlots, ClientSetIni.ProtectSettings settings)
    {
        var scan = new LegacyProtectBagScan();
        int maxHp = int.MaxValue / 2 - 1;
        int maxMp = int.MaxValue / 2 - 1;
        int maxSpecial = int.MaxValue / 2 - 1;
        string bookName = LegacySettingsProtectPageRules.GetRenewBookCaption(settings.RenewBookNowBookIndex);
        string bookPackageName = bookName + "包";

        for (int i = bagSlots.Length - 1; i >= 0; i--)
        {
            ClientItem item = bagSlots[i];
            if (!HasName(item) || item.S.NeedIdentify >= 4)
            {
                scan.EmptyCount++;
                continue;
            }

            switch (item.S.StdMode)
            {
                case 0 when item.S.Shape == 0:
                    if (settings.RenewHPIsAuto && item.S.AC > 0 && item.S.AC < maxHp)
                    {
                        maxHp = item.S.AC;
                        scan.HpSlotIndex = i;
                        scan.HpItem = item;
                    }

                    if (settings.RenewMPIsAuto && item.S.MAC > 0 && item.S.MAC < maxMp)
                    {
                        maxMp = item.S.MAC;
                        scan.MpSlotIndex = i;
                        scan.MpItem = item;
                    }
                    break;
                case 0 when item.S.Shape == 1:
                    if (settings.RenewSpecialIsAuto && item.S.AC > 0 && item.S.AC < maxSpecial)
                    {
                        maxSpecial = item.S.AC;
                        scan.SpecialSlotIndex = i;
                        scan.SpecialItem = item;
                    }
                    break;
                case 2:
                case 3:
                    if (settings.RenewBookIsAuto && NameEquals(item, bookName))
                    {
                        scan.BookSlotIndex = i;
                        scan.BookItem = item;
                    }
                    break;
                case 31:
                    switch (item.S.AniCount)
                    {
                        case 1 when settings.RenewHPIsAuto:
                            scan.HpPackageSlotIndex = i;
                            scan.HpPackageItem = item;
                            break;
                        case 2 when settings.RenewMPIsAuto:
                            scan.MpPackageSlotIndex = i;
                            scan.MpPackageItem = item;
                            break;
                        case 3 when settings.RenewSpecialIsAuto:
                            scan.SpecialPackageSlotIndex = i;
                            scan.SpecialPackageItem = item;
                            break;
                        default:
                            if (settings.RenewBookIsAuto && NameEquals(item, bookPackageName))
                            {
                                scan.BookPackageSlotIndex = i;
                                scan.BookPackageItem = item;
                            }
                            break;
                    }
                    break;
            }
        }

        return scan;
    }

    private static LegacyProtectBagScan ScanHeroBag(ReadOnlySpan<ClientItem> bagSlots, int heroBagSize)
    {
        var scan = new LegacyProtectBagScan();
        int maxHp = int.MaxValue / 2 - 1;
        int maxMp = int.MaxValue / 2 - 1;
        int maxSpecial = int.MaxValue / 2 - 1;
        int count = Math.Clamp(heroBagSize, 0, bagSlots.Length);

        for (int i = count - 1; i >= 0; i--)
        {
            ClientItem item = bagSlots[i];
            if (!HasName(item))
            {
                scan.EmptyCount++;
                continue;
            }

            switch (item.S.StdMode)
            {
                case 0 when item.S.Shape == 0:
                    if (item.S.AC > 0 && item.S.AC < maxHp)
                    {
                        maxHp = item.S.AC;
                        scan.HpSlotIndex = i;
                        scan.HpItem = item;
                    }

                    if (item.S.MAC > 0 && item.S.MAC < maxMp)
                    {
                        maxMp = item.S.MAC;
                        scan.MpSlotIndex = i;
                        scan.MpItem = item;
                    }
                    break;
                case 0 when item.S.Shape == 1:
                    if (item.S.AC > 0 && item.S.AC < maxSpecial)
                    {
                        maxSpecial = item.S.AC;
                        scan.SpecialSlotIndex = i;
                        scan.SpecialItem = item;
                    }
                    break;
                case 31:
                    switch (item.S.AniCount)
                    {
                        case 1:
                            scan.HpPackageSlotIndex = i;
                            scan.HpPackageItem = item;
                            break;
                        case 2:
                            scan.MpPackageSlotIndex = i;
                            scan.MpPackageItem = item;
                            break;
                        case 3:
                            scan.SpecialPackageSlotIndex = i;
                            scan.SpecialPackageItem = item;
                            break;
                    }
                    break;
            }
        }

        return scan;
    }

    private static bool IsPercentBelow(int value, int max, int threshold)
    {
        if (max == 0)
            return false;

        return GetLegacyPercent(value, max) < threshold;
    }

    private static bool HasName(ClientItem item) =>
        item.MakeIndex != 0 && !string.IsNullOrEmpty(item.NameString);

    private static bool NameEquals(ClientItem item, string name) =>
        string.Equals(item.NameString, name, StringComparison.OrdinalIgnoreCase);

    private static LegacyProtectAutoEatDecision Eat(
        LegacyProtectAutoEatReason reason,
        int slotIndex,
        ClientItem item,
        LegacyProtectAutoEatState state) =>
        new(LegacyProtectAutoEatDecisionKind.EatItem, reason, slotIndex, item, string.Empty, state);

    private static LegacyProtectAutoEatDecision Hint(
        LegacyProtectAutoEatReason reason,
        string text,
        LegacyProtectAutoEatState state) =>
        new(LegacyProtectAutoEatDecisionKind.Hint, reason, -1, default, text, state);

    private static string BuildHpEmptyText(bool hero, string heroName) =>
        hero ? $"{FormatHeroPrefix(heroName)}的金创药已经用完！" : "你的金创药已经用完！";

    private static string BuildMpEmptyText(bool hero, string heroName) =>
        hero ? $"{FormatHeroPrefix(heroName)}的魔法药已经用完！" : "你的魔法药已经用完！";

    private static string BuildSpecialEmptyText(bool hero, string heroName) =>
        hero ? $"{FormatHeroPrefix(heroName)}的特殊药品已经用完！" : "你的特殊药品已经用完！";

    private static string FormatHeroPrefix(string heroName) =>
        string.IsNullOrWhiteSpace(heroName) ? "英雄" : $"英雄[{heroName}]";

    private struct LegacyProtectBagScan
    {
        public LegacyProtectBagScan()
        {
            EmptyCount = 0;
            HpSlotIndex = -1;
            HpItem = default;
            MpSlotIndex = -1;
            MpItem = default;
            SpecialSlotIndex = -1;
            SpecialItem = default;
            BookSlotIndex = -1;
            BookItem = default;
            HpPackageSlotIndex = -1;
            HpPackageItem = default;
            MpPackageSlotIndex = -1;
            MpPackageItem = default;
            SpecialPackageSlotIndex = -1;
            SpecialPackageItem = default;
            BookPackageSlotIndex = -1;
            BookPackageItem = default;
        }

        public int EmptyCount;

        public int HpSlotIndex;
        public ClientItem HpItem;
        public int MpSlotIndex;
        public ClientItem MpItem;
        public int SpecialSlotIndex;
        public ClientItem SpecialItem;
        public int BookSlotIndex;
        public ClientItem BookItem;

        public int HpPackageSlotIndex;
        public ClientItem HpPackageItem;
        public int MpPackageSlotIndex;
        public ClientItem MpPackageItem;
        public int SpecialPackageSlotIndex;
        public ClientItem SpecialPackageItem;
        public int BookPackageSlotIndex;
        public ClientItem BookPackageItem;
    }
}
