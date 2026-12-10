using MirClient.Core.LegacyUi;

namespace MirClient.Core.Systems;

public enum LegacyHeroBottomButtonKind
{
    RecallHero,
    HeroState,
    HeroBag
}

public enum LegacyHeroBottomButtonAction
{
    None,
    RecallOrUnRecallHero,
    ToggleHeroState,
    ToggleHeroBag
}

public static class LegacyHeroBottomButtonRules
{
    public const int RecallHeroImageIndex = 372;
    public const int HeroStateImageIndex = 373;
    public const int HeroBagImageIndex = 374;

    public const int RecallHeroRightInset = 162;
    public const int RecallHeroTop = 109;
    public const int HeroStateTop = 108;
    public const int HeroBagTop = 108;
    public const int HeroStateGap = 6;
    public const int HeroBagGap = 7;
    public const int ButtonClickInvMs = 150;
    public const MirLegacyClickSound ButtonClickSound = MirLegacyClickSound.Normal;

    public static bool ShouldShowButtons(bool heroEnabled) => heroEnabled;

    public static LegacyBottomHudButtonRect GetButtonRect(
        LegacyHeroBottomButtonKind kind,
        int screenWidth,
        int bottomTop,
        int width = LegacyBottomHudButtonHintRules.SmallButtonSize,
        int height = LegacyBottomHudButtonHintRules.SmallButtonSize,
        int recallWidth = LegacyBottomHudButtonHintRules.SmallButtonSize,
        int stateWidth = LegacyBottomHudButtonHintRules.SmallButtonSize) =>
        kind switch
        {
            LegacyHeroBottomButtonKind.RecallHero => new(
                LegacyBottomHudButtonHintKind.RecallHero,
                screenWidth - RecallHeroRightInset,
                bottomTop + RecallHeroTop,
                width,
                height),
            LegacyHeroBottomButtonKind.HeroState => new(
                LegacyBottomHudButtonHintKind.HeroState,
                screenWidth - RecallHeroRightInset + recallWidth + HeroStateGap,
                bottomTop + HeroStateTop,
                width,
                height),
            LegacyHeroBottomButtonKind.HeroBag => new(
                LegacyBottomHudButtonHintKind.HeroBag,
                screenWidth - RecallHeroRightInset + recallWidth + HeroStateGap + stateWidth + HeroBagGap,
                bottomTop + HeroBagTop,
                width,
                height),
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
        };

    public static int GetImageIndex(LegacyHeroBottomButtonKind kind, bool downed = false) =>
        kind switch
        {
            LegacyHeroBottomButtonKind.RecallHero => RecallHeroImageIndex,
            LegacyHeroBottomButtonKind.HeroState => HeroStateImageIndex,
            LegacyHeroBottomButtonKind.HeroBag => HeroBagImageIndex,
            _ => 0
        };

    public static bool IsButtonClickThrottled(long clickInvMs, long nowMs) =>
        nowMs - clickInvMs <= ButtonClickInvMs;

    public static bool ShouldTriggerCapturedButton(bool stillPressed, bool releaseInside) =>
        stillPressed && releaseInside;

    public static string GetHintText(LegacyHeroBottomButtonKind kind) =>
        kind switch
        {
            LegacyHeroBottomButtonKind.RecallHero => "召唤英雄",
            LegacyHeroBottomButtonKind.HeroState => "英雄状态(N)",
            LegacyHeroBottomButtonKind.HeroBag => "英雄包裹(B)",
            _ => string.Empty
        };

    public static bool CanOpenHeroWindow(bool hasMyself, bool hasHeroObject, bool heroEnabled) =>
        hasMyself && hasHeroObject && heroEnabled;

    public static LegacyHeroBottomButtonAction GetClickAction(
        LegacyHeroBottomButtonKind kind,
        bool sessionConnected,
        bool hasMyself,
        bool hasHeroObject,
        bool heroEnabled) =>
        kind switch
        {
            LegacyHeroBottomButtonKind.RecallHero => sessionConnected && hasMyself && heroEnabled
                ? LegacyHeroBottomButtonAction.RecallOrUnRecallHero
                : LegacyHeroBottomButtonAction.None,
            LegacyHeroBottomButtonKind.HeroState => CanOpenHeroWindow(hasMyself, hasHeroObject, heroEnabled)
                ? LegacyHeroBottomButtonAction.ToggleHeroState
                : LegacyHeroBottomButtonAction.None,
            LegacyHeroBottomButtonKind.HeroBag => CanOpenHeroWindow(hasMyself, hasHeroObject, heroEnabled)
                ? LegacyHeroBottomButtonAction.ToggleHeroBag
                : LegacyHeroBottomButtonAction.None,
            _ => LegacyHeroBottomButtonAction.None
        };

    public static LegacyBottomHudButtonHintKind ToHintKind(LegacyHeroBottomButtonKind kind) =>
        kind switch
        {
            LegacyHeroBottomButtonKind.RecallHero => LegacyBottomHudButtonHintKind.RecallHero,
            LegacyHeroBottomButtonKind.HeroState => LegacyBottomHudButtonHintKind.HeroState,
            LegacyHeroBottomButtonKind.HeroBag => LegacyBottomHudButtonHintKind.HeroBag,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
        };

    public static bool TryFromHintKind(LegacyBottomHudButtonHintKind hintKind, out LegacyHeroBottomButtonKind kind)
    {
        switch (hintKind)
        {
            case LegacyBottomHudButtonHintKind.RecallHero:
                kind = LegacyHeroBottomButtonKind.RecallHero;
                return true;
            case LegacyBottomHudButtonHintKind.HeroState:
                kind = LegacyHeroBottomButtonKind.HeroState;
                return true;
            case LegacyBottomHudButtonHintKind.HeroBag:
                kind = LegacyHeroBottomButtonKind.HeroBag;
                return true;
            default:
                kind = default;
                return false;
        }
    }
}
