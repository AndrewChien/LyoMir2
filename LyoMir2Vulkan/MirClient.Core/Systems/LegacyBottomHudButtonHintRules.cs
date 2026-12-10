using MirClient.Core.LegacyUi;

namespace MirClient.Core.Systems;

public enum LegacyBottomHudButtonHintKind
{
    Shop,
    AttackMode,
    ChatRange,
    ChatStatus,
    RefuseSay,
    RefuseCry,
    RefuseWhisper,
    RefuseGuild,
    AutoSay,
    Command,
    HideChat,
    RecallHero,
    HeroState,
    HeroBag,
    MiniMap,
    Trade,
    Belt,
    Mission,
    State,
    Bag,
    Magic,
    Option,
    Guild,
    Group,
    Friend,
    LevelRank,
    ChatRecord,
    PlusAbil,
    Store,
    Logout,
    Exit
}

public readonly record struct LegacyBottomHudButtonRect(
    LegacyBottomHudButtonHintKind Kind,
    int X,
    int Y,
    int Width,
    int Height)
{
    public int RightExclusive => X + Width;
    public int BottomExclusive => Y + Height;

    public bool Contains(int x, int y) =>
        x >= X && x < RightExclusive && y >= Y && y < BottomExclusive;
}

public enum LegacyBottomHudButtonResourceLibrary
{
    None,
    WMain,
    WMain3,
    OpUi
}

public readonly record struct LegacyBottomHudButtonHitImage(
    LegacyBottomHudButtonResourceLibrary Library,
    int ImageIndex);

public readonly record struct LegacyBottomHudButtonControlSpec(
    LegacyBottomHudButtonHintKind Kind,
    LegacyBottomHudButtonResourceLibrary Library,
    int FaceIndex,
    int MoveIndex,
    int DownIndex,
    long ClickThrottleMs,
    MirLegacyClickSound ClickSound,
    bool RequiresOpaqueHit);

public readonly record struct LegacyBottomHudButtonHint(
    LegacyBottomHudButtonHintKind Kind,
    string Text,
    int X,
    int Y,
    int ColorTColor,
    bool DrawUp,
    bool DrawLeft,
    bool ShowItem,
    bool ItemWearing);

public static class LegacyBottomHudButtonHintRules
{
    public const int ClBlack = LegacyTextRenderingRules.ClBlack;

    public const int BottomPanelHeight = 251;
    public const int MainButtonSize = 32;
    public const int SmallButtonSize = 30;
    public const long ButtonClickInvMs = MirLegacyButton.DefaultClickThrottleMs;

    public const int StateRightInset = 157;
    public const int StateTop = 62;
    public const int BagRightInset = 118;
    public const int BagTop = 42;
    public const int MagicRightInset = 78;
    public const int MagicTop = 22;
    public const int OptionRightInset = 36;
    public const int OptionTop = 12;

    public const int StateImageIndex = 8;
    public const int BagImageIndex = 9;
    public const int MagicImageIndex = 10;
    public const int OptionImageIndex = 11;

    public const int MissionRightInset = 199;
    public const int MissionTop = 64;
    public const int MissionImageIndex = 283;

    public const int MiniMapLeft = 219;
    public const int TradeLeft = 249;
    public const int BeltDfmLeft = LegacyFloatingBeltWindowRules.BottomEntryDfmLeft;
    public const int BeltDfmTop = LegacyFloatingBeltWindowRules.BottomEntryDfmTop;
    public const int BeltDfmWidth = LegacyFloatingBeltWindowRules.BottomEntryDfmWidth;
    public const int BeltDfmHeight = LegacyFloatingBeltWindowRules.BottomEntryDfmHeight;
    public const int GuildLeft = 279;
    public const int GroupLeft = 309;
    public const int FriendLeft = 209 + (30 * 4);
    public const int LevelRankLeft = 209 + (30 * 6);
    public const int SmallButtonTop = 104;
    public const int StoreLeft = 419;
    public const int StoreImageIndex = 84;
    public const int LogoutRightInset = 270;
    public const int ExitRightInset = 240;
    public const int LogoutImageIndex = 136;
    public const int ExitImageIndex = 138;
    public const string LogoutConfirmMessage = "确认退出到选择角色界面吗？";
    public const string ExitConfirmMessage = "确认退出游戏吗？";

    public const int NormalHintYOffset = -2;
    public const int AttackModeHintXOffset = 88;
    public const int AttackModeHintYOffset = -4;

    public static int GetBottomTop(int screenHeight) =>
        Math.Max(0, Math.Max(0, screenHeight) - BottomPanelHeight);

    public static LegacyBottomHudButtonRect GetStateButtonRect(int screenWidth, int bottomTop, int width = MainButtonSize, int height = MainButtonSize) =>
        new(LegacyBottomHudButtonHintKind.State, screenWidth - StateRightInset, bottomTop + StateTop, width, height);

    public static LegacyBottomHudButtonRect GetBagButtonRect(int screenWidth, int bottomTop, int width = MainButtonSize, int height = MainButtonSize) =>
        new(LegacyBottomHudButtonHintKind.Bag, screenWidth - BagRightInset, bottomTop + BagTop, width, height);

    public static LegacyBottomHudButtonRect GetMagicButtonRect(int screenWidth, int bottomTop, int width = MainButtonSize, int height = MainButtonSize) =>
        new(LegacyBottomHudButtonHintKind.Magic, screenWidth - MagicRightInset, bottomTop + MagicTop, width, height);

    public static LegacyBottomHudButtonRect GetOptionButtonRect(int screenWidth, int bottomTop, int width = MainButtonSize, int height = MainButtonSize) =>
        new(LegacyBottomHudButtonHintKind.Option, screenWidth - OptionRightInset, bottomTop + OptionTop, width, height);

    public static LegacyBottomHudButtonRect GetMissionButtonRect(int screenWidth, int bottomTop, int width = MainButtonSize, int height = MainButtonSize) =>
        new(LegacyBottomHudButtonHintKind.Mission, screenWidth - MissionRightInset, bottomTop + MissionTop, width, height);

    public static bool ShouldShowClientConfigButton(
        bool clientConfigSet,
        bool buttonSet,
        bool buttonEnabled) =>
        !clientConfigSet || !buttonSet || buttonEnabled;

    public static bool ShouldShowMissionButton(
        bool clientConfigSet,
        bool buttonMissionSet,
        bool buttonMissionEnabled) =>
        ShouldShowClientConfigButton(clientConfigSet, buttonMissionSet, buttonMissionEnabled);

    public static bool ShouldShowStoreButton(bool openStallSystem) => openStallSystem;

    public static LegacyBottomHudButtonRect GetAttackModeButtonRect(int screenWidth, int bottomTop, bool heroHud) =>
        FromAttackModeRect(LegacyBottomLocationStatusHudRules.GetAttackModeButtonRect(screenWidth, bottomTop, heroHud));

    private static LegacyBottomHudButtonRect FromAttackModeRect(LegacyAttackModeHudRect rect) =>
        new(LegacyBottomHudButtonHintKind.AttackMode, rect.X, rect.Y, rect.Width, rect.Height);

    public static LegacyBottomHudButtonRect GetRefuseButtonRect(
        LegacyChatRefuseButtonKind kind,
        int bottomTop,
        int width = SmallButtonSize,
        int height = SmallButtonSize) =>
        LegacyChatRefuseButtonRules.GetButtonRect(kind, bottomTop, width, height);

    public static LegacyBottomHudButtonRect GetChatUtilityButtonRect(
        LegacyBottomChatUtilityButtonKind kind,
        int bottomTop,
        int width = SmallButtonSize,
        int height = SmallButtonSize) =>
        LegacyBottomChatUtilityButtonRules.GetButtonRect(kind, bottomTop, width, height);

    public static LegacyBottomHudButtonRect GetHeroButtonRect(
        LegacyHeroBottomButtonKind kind,
        int screenWidth,
        int bottomTop,
        int width = SmallButtonSize,
        int height = SmallButtonSize,
        int recallWidth = SmallButtonSize,
        int stateWidth = SmallButtonSize) =>
        LegacyHeroBottomButtonRules.GetButtonRect(kind, screenWidth, bottomTop, width, height, recallWidth, stateWidth);

    public static LegacyBottomHudButtonRect GetMiniMapButtonRect(int bottomTop) =>
        new(LegacyBottomHudButtonHintKind.MiniMap, MiniMapLeft, bottomTop + SmallButtonTop, SmallButtonSize, SmallButtonSize);

    public static LegacyBottomHudButtonRect GetTradeButtonRect(int bottomTop) =>
        new(LegacyBottomHudButtonHintKind.Trade, TradeLeft, bottomTop + SmallButtonTop, SmallButtonSize, SmallButtonSize);

    public static LegacyBottomHudButtonRect GetBeltDfmButtonRect() =>
        new(LegacyBottomHudButtonHintKind.Belt, BeltDfmLeft, BeltDfmTop, BeltDfmWidth, BeltDfmHeight);

    public static LegacyBottomHudButtonRect GetGuildButtonRect(int bottomTop) =>
        new(LegacyBottomHudButtonHintKind.Guild, GuildLeft, bottomTop + SmallButtonTop, SmallButtonSize, SmallButtonSize);

    public static LegacyBottomHudButtonRect GetGroupButtonRect(int bottomTop) =>
        new(LegacyBottomHudButtonHintKind.Group, GroupLeft, bottomTop + SmallButtonTop, SmallButtonSize, SmallButtonSize);

    public static LegacyBottomHudButtonRect GetFriendButtonRect(int bottomTop) =>
        new(LegacyBottomHudButtonHintKind.Friend, FriendLeft, bottomTop + SmallButtonTop, SmallButtonSize, SmallButtonSize);

    public static LegacyBottomHudButtonRect GetLevelRankButtonRect(int bottomTop) =>
        new(LegacyBottomHudButtonHintKind.LevelRank, LevelRankLeft, bottomTop + SmallButtonTop, SmallButtonSize, SmallButtonSize);

    public static LegacyBottomHudButtonRect GetChatRecordButtonRect(int bottomTop) =>
        new(
            LegacyBottomHudButtonHintKind.ChatRecord,
            LegacyChatRecordWindowRules.ToggleButtonLeft,
            bottomTop + LegacyChatRecordWindowRules.ToggleButtonTop,
            LegacyChatRecordWindowRules.ToggleButtonSize,
            LegacyChatRecordWindowRules.ToggleButtonSize);

    public static LegacyBottomHudButtonRect GetPlusAbilButtonRect(int bottomTop) =>
        new(
            LegacyBottomHudButtonHintKind.PlusAbil,
            LegacyAdjustAbilityWindowRules.BottomButtonLeft,
            bottomTop + LegacyAdjustAbilityWindowRules.BottomButtonTop,
            LegacyAdjustAbilityWindowRules.BottomButtonSize,
            LegacyAdjustAbilityWindowRules.BottomButtonSize);

    public static LegacyBottomHudButtonRect GetStoreButtonRect(int bottomTop, int width = SmallButtonSize, int height = SmallButtonSize) =>
        new(LegacyBottomHudButtonHintKind.Store, StoreLeft, bottomTop + SmallButtonTop, width, height);

    public static LegacyBottomHudButtonRect GetLogoutButtonRect(int screenWidth, int bottomTop, int width = SmallButtonSize, int height = SmallButtonSize) =>
        new(LegacyBottomHudButtonHintKind.Logout, screenWidth - LogoutRightInset, bottomTop + SmallButtonTop, width, height);

    public static LegacyBottomHudButtonRect GetExitButtonRect(int screenWidth, int bottomTop, int width = SmallButtonSize, int height = SmallButtonSize) =>
        new(LegacyBottomHudButtonHintKind.Exit, screenWidth - ExitRightInset, bottomTop + SmallButtonTop, width, height);

    public static bool TryGetMappedButtonRect(
        LegacyBottomHudButtonHintKind kind,
        int screenWidth,
        int bottomTop,
        out LegacyBottomHudButtonRect rect)
    {
        switch (kind)
        {
            case LegacyBottomHudButtonHintKind.Guild:
                rect = GetGuildButtonRect(bottomTop);
                return true;
            case LegacyBottomHudButtonHintKind.Group:
                rect = GetGroupButtonRect(bottomTop);
                return true;
            case LegacyBottomHudButtonHintKind.Friend:
                rect = GetFriendButtonRect(bottomTop);
                return true;
            case LegacyBottomHudButtonHintKind.LevelRank:
                rect = GetLevelRankButtonRect(bottomTop);
                return true;
            case LegacyBottomHudButtonHintKind.Store:
                rect = GetStoreButtonRect(bottomTop);
                return true;
            case LegacyBottomHudButtonHintKind.Logout:
                rect = GetLogoutButtonRect(screenWidth, bottomTop);
                return true;
            case LegacyBottomHudButtonHintKind.Exit:
                rect = GetExitButtonRect(screenWidth, bottomTop);
                return true;
            default:
                rect = default;
                return false;
        }
    }

    public static LegacyBottomHudButtonRect GetShopButtonRect(int screenWidth, int screenHeight, int width = SmallButtonSize, int height = SmallButtonSize)
    {
        LegacyMallToggleButtonPosition position = LegacyMallWindowRules.GetToggleButtonPosition(screenWidth, screenHeight, width, height);
        return new(LegacyBottomHudButtonHintKind.Shop, position.X, position.Y, width, height);
    }

    public static bool TryBuildHint(
        LegacyBottomHudButtonHintKind kind,
        LegacyBottomHudButtonRect rect,
        bool chatStatusLarge,
        out LegacyBottomHudButtonHint hint)
    {
        if (!TryGetText(kind, chatStatusLarge, out string text))
        {
            hint = default;
            return false;
        }

        bool attackMode = kind == LegacyBottomHudButtonHintKind.AttackMode;
        bool drawLeft =
            LegacyChatRefuseButtonRules.TryFromHintKind(kind, out _) ||
            (LegacyBottomChatUtilityButtonRules.TryFromHintKind(kind, out LegacyBottomChatUtilityButtonKind utilityKind) &&
             LegacyBottomChatUtilityButtonRules.HintDrawsLeft(utilityKind));
        hint = new LegacyBottomHudButtonHint(
            kind,
            text,
            rect.X + (attackMode ? AttackModeHintXOffset : 0),
            rect.Y + (attackMode ? AttackModeHintYOffset : NormalHintYOffset),
            ClBlack,
            DrawUp: !attackMode,
            DrawLeft: drawLeft,
            ShowItem: false,
            ItemWearing: false);
        return true;
    }

    public static bool TryGetText(LegacyBottomHudButtonHintKind kind, bool chatStatusLarge, out string text)
    {
        text = kind switch
        {
            LegacyBottomHudButtonHintKind.Shop => "商铺",
            LegacyBottomHudButtonHintKind.AttackMode => "左键切换",
            LegacyBottomHudButtonHintKind.ChatRange => "改变大小",
            LegacyBottomHudButtonHintKind.ChatStatus => chatStatusLarge ? "隐藏聊天栏" : "显示聊天栏",
            LegacyBottomHudButtonHintKind.RefuseSay => LegacyChatRefuseButtonRules.GetHintText(LegacyChatRefuseButtonKind.Say),
            LegacyBottomHudButtonHintKind.RefuseCry => LegacyChatRefuseButtonRules.GetHintText(LegacyChatRefuseButtonKind.Cry),
            LegacyBottomHudButtonHintKind.RefuseWhisper => LegacyChatRefuseButtonRules.GetHintText(LegacyChatRefuseButtonKind.Whisper),
            LegacyBottomHudButtonHintKind.RefuseGuild => LegacyChatRefuseButtonRules.GetHintText(LegacyChatRefuseButtonKind.Guild),
            LegacyBottomHudButtonHintKind.AutoSay => LegacyBottomChatUtilityButtonRules.GetHintText(LegacyBottomChatUtilityButtonKind.AutoSay),
            LegacyBottomHudButtonHintKind.Command => LegacyBottomChatUtilityButtonRules.GetHintText(LegacyBottomChatUtilityButtonKind.Command),
            LegacyBottomHudButtonHintKind.HideChat => LegacyBottomChatUtilityButtonRules.GetHintText(LegacyBottomChatUtilityButtonKind.HideChat),
            LegacyBottomHudButtonHintKind.RecallHero => LegacyHeroBottomButtonRules.GetHintText(LegacyHeroBottomButtonKind.RecallHero),
            LegacyBottomHudButtonHintKind.HeroState => LegacyHeroBottomButtonRules.GetHintText(LegacyHeroBottomButtonKind.HeroState),
            LegacyBottomHudButtonHintKind.HeroBag => LegacyHeroBottomButtonRules.GetHintText(LegacyHeroBottomButtonKind.HeroBag),
            LegacyBottomHudButtonHintKind.MiniMap => "小地图(TAB)",
            LegacyBottomHudButtonHintKind.Trade => "物品交易(T)",
            LegacyBottomHudButtonHintKind.Belt => LegacyFloatingBeltWindowRules.BottomEntryHintText,
            LegacyBottomHudButtonHintKind.Mission => "任务日志(O)",
            LegacyBottomHudButtonHintKind.State => "状态信息(F10)",
            LegacyBottomHudButtonHintKind.Bag => "包裹信息(F9)",
            LegacyBottomHudButtonHintKind.Magic => "技能信息(F11)",
            LegacyBottomHudButtonHintKind.Option => "声音开关",
            LegacyBottomHudButtonHintKind.Guild => "行会信息(G)",
            LegacyBottomHudButtonHintKind.Group => "组队控制(右键开关)",
            LegacyBottomHudButtonHintKind.Friend => "关系系统",
            LegacyBottomHudButtonHintKind.LevelRank => "排行榜",
            LegacyBottomHudButtonHintKind.ChatRecord => "聊天记录",
            LegacyBottomHudButtonHintKind.PlusAbil => "属性调整",
            LegacyBottomHudButtonHintKind.Store => "摆摊",
            LegacyBottomHudButtonHintKind.Logout => "小退(ALT-X)",
            LegacyBottomHudButtonHintKind.Exit => "退出(ALT-Q)",
            _ => string.Empty
        };

        return text.Length > 0;
    }

    public static MirLegacyClickSound GetButtonClickSound(LegacyBottomHudButtonHintKind kind) =>
        kind is LegacyBottomHudButtonHintKind.State or
                LegacyBottomHudButtonHintKind.Bag or
                LegacyBottomHudButtonHintKind.Magic or
                LegacyBottomHudButtonHintKind.Option
            ? MirLegacyClickSound.Glass
            : MirLegacyClickSound.Normal;

    public static LegacyBottomHudButtonControlSpec BuildButtonControlSpec(LegacyBottomHudButtonHintKind kind)
    {
        bool hasHitImage = TryGetHitImage(kind, out LegacyBottomHudButtonHitImage image);
        int imageIndex = hasHitImage ? image.ImageIndex : -1;
        LegacyBottomHudButtonResourceLibrary library = hasHitImage
            ? image.Library
            : LegacyBottomHudButtonResourceLibrary.None;
        int downIndex = ResolveControlDownIndex(kind, imageIndex);

        return new LegacyBottomHudButtonControlSpec(
            kind,
            library,
            imageIndex,
            imageIndex,
            downIndex,
            ButtonClickInvMs,
            GetButtonClickSound(kind),
            hasHitImage);
    }

    private static int ResolveControlDownIndex(LegacyBottomHudButtonHintKind kind, int faceIndex) =>
        faceIndex >= 0 &&
        kind is LegacyBottomHudButtonHintKind.Guild or
                LegacyBottomHudButtonHintKind.Group or
                LegacyBottomHudButtonHintKind.Friend or
                LegacyBottomHudButtonHintKind.LevelRank or
                LegacyBottomHudButtonHintKind.Store or
                LegacyBottomHudButtonHintKind.Logout or
                LegacyBottomHudButtonHintKind.Exit
            ? faceIndex + 1
            : faceIndex;

    public static bool TryGetHitImage(LegacyBottomHudButtonHintKind kind, out LegacyBottomHudButtonHitImage image)
    {
        image = kind switch
        {
            LegacyBottomHudButtonHintKind.Shop => new(LegacyBottomHudButtonResourceLibrary.WMain3, LegacyMallWindowRules.ToggleButtonImageIndex),
            LegacyBottomHudButtonHintKind.RefuseSay => new(LegacyBottomHudButtonResourceLibrary.WMain3, LegacyChatRefuseButtonRules.SayImageIndex),
            LegacyBottomHudButtonHintKind.RefuseCry => new(LegacyBottomHudButtonResourceLibrary.WMain3, LegacyChatRefuseButtonRules.CryImageIndex),
            LegacyBottomHudButtonHintKind.RefuseWhisper => new(LegacyBottomHudButtonResourceLibrary.WMain3, LegacyChatRefuseButtonRules.WhisperImageIndex),
            LegacyBottomHudButtonHintKind.RefuseGuild => new(LegacyBottomHudButtonResourceLibrary.WMain3, LegacyChatRefuseButtonRules.GuildImageIndex),
            LegacyBottomHudButtonHintKind.AutoSay => new(LegacyBottomHudButtonResourceLibrary.WMain3, LegacyBottomChatUtilityButtonRules.AutoSayImageIndex),
            LegacyBottomHudButtonHintKind.Command => new(LegacyBottomHudButtonResourceLibrary.WMain3, LegacyBottomChatUtilityButtonRules.CommandImageIndex),
            LegacyBottomHudButtonHintKind.RecallHero => new(LegacyBottomHudButtonResourceLibrary.WMain3, LegacyHeroBottomButtonRules.RecallHeroImageIndex),
            LegacyBottomHudButtonHintKind.HeroState => new(LegacyBottomHudButtonResourceLibrary.WMain3, LegacyHeroBottomButtonRules.HeroStateImageIndex),
            LegacyBottomHudButtonHintKind.HeroBag => new(LegacyBottomHudButtonResourceLibrary.WMain3, LegacyHeroBottomButtonRules.HeroBagImageIndex),
            LegacyBottomHudButtonHintKind.Mission => new(LegacyBottomHudButtonResourceLibrary.WMain, MissionImageIndex),
            LegacyBottomHudButtonHintKind.State => new(LegacyBottomHudButtonResourceLibrary.WMain, StateImageIndex),
            LegacyBottomHudButtonHintKind.Bag => new(LegacyBottomHudButtonResourceLibrary.WMain, BagImageIndex),
            LegacyBottomHudButtonHintKind.Magic => new(LegacyBottomHudButtonResourceLibrary.WMain, MagicImageIndex),
            LegacyBottomHudButtonHintKind.Option => new(LegacyBottomHudButtonResourceLibrary.WMain, OptionImageIndex),
            LegacyBottomHudButtonHintKind.MiniMap => new(LegacyBottomHudButtonResourceLibrary.WMain, 130),
            LegacyBottomHudButtonHintKind.Trade => new(LegacyBottomHudButtonResourceLibrary.WMain, 132),
            LegacyBottomHudButtonHintKind.Guild => new(LegacyBottomHudButtonResourceLibrary.WMain, 134),
            LegacyBottomHudButtonHintKind.Group => new(LegacyBottomHudButtonResourceLibrary.WMain, LegacyGroupWindowRules.BottomButtonImageIndex),
            LegacyBottomHudButtonHintKind.Friend => new(LegacyBottomHudButtonResourceLibrary.WMain3, LegacyFriendWindowRules.BottomButtonImageIndex),
            LegacyBottomHudButtonHintKind.LevelRank => new(LegacyBottomHudButtonResourceLibrary.WMain3, LegacyLevelRankWindowRules.BottomButtonImageIndex),
            LegacyBottomHudButtonHintKind.ChatRecord => new(LegacyBottomHudButtonResourceLibrary.WMain, LegacyChatRecordWindowRules.ToggleButtonImageIndex),
            LegacyBottomHudButtonHintKind.PlusAbil => new(LegacyBottomHudButtonResourceLibrary.WMain, LegacyAdjustAbilityWindowRules.BottomButtonImageIndex),
            LegacyBottomHudButtonHintKind.Store => new(LegacyBottomHudButtonResourceLibrary.OpUi, StoreImageIndex),
            LegacyBottomHudButtonHintKind.Logout => new(LegacyBottomHudButtonResourceLibrary.WMain, LogoutImageIndex),
            LegacyBottomHudButtonHintKind.Exit => new(LegacyBottomHudButtonResourceLibrary.WMain, ExitImageIndex),
            _ => default
        };

        return image.Library != LegacyBottomHudButtonResourceLibrary.None && image.ImageIndex >= 0;
    }
}
