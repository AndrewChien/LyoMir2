using MirClient.Core.LegacyUi;

namespace MirClient.Core.Systems;

public enum LegacyChatRefuseButtonKind
{
    Say,
    Cry,
    Whisper,
    Guild
}

public readonly record struct LegacyChatRefuseToggleResult(
    LegacyChatRefuseButtonKind Kind,
    bool Refused,
    string ChatText,
    int ForegroundPaletteIndex,
    int BackgroundTColor);

public static class LegacyChatRefuseButtonRules
{
    public const int Left = 176;
    public const int Top = 120;
    public const int VerticalStep = 22;

    public const int SayImageIndex = 280;
    public const int CryImageIndex = 282;
    public const int WhisperImageIndex = 284;
    public const int GuildImageIndex = 286;

    public const int ToggleForegroundPaletteIndex = 219;
    public const int AllowedBackgroundTColor = LegacyTextRenderingRules.ClWhite;
    public const int RefusedBackgroundTColor = LegacyTextRenderingRules.ClBlack;
    public const int ButtonClickInvMs = 150;
    public const MirLegacyClickSound ButtonClickSound = MirLegacyClickSound.Normal;

    public static LegacyBottomHudButtonRect GetButtonRect(
        LegacyChatRefuseButtonKind kind,
        int bottomTop,
        int width = LegacyBottomHudButtonHintRules.SmallButtonSize,
        int height = LegacyBottomHudButtonHintRules.SmallButtonSize) =>
        new(ToHintKind(kind), Left, bottomTop + Top + GetOrder(kind) * VerticalStep, width, height);

    public static int GetImageIndex(LegacyChatRefuseButtonKind kind, bool refused, bool downed = false) =>
        GetBaseImageIndex(kind) + (refused ? 1 : 0);

    public static bool IsButtonClickThrottled(long clickInvMs, long nowMs) =>
        nowMs - clickInvMs <= ButtonClickInvMs;

    public static bool ShouldTriggerCapturedButton(bool stillPressed, bool releaseInside) =>
        stillPressed && releaseInside;

    public static LegacyChatRefuseToggleResult Toggle(LegacyChatRefuseButtonKind kind, bool currentRefused)
    {
        bool next = !currentRefused;
        return new LegacyChatRefuseToggleResult(
            kind,
            next,
            GetToggleChatText(kind, next),
            ToggleForegroundPaletteIndex,
            next ? RefusedBackgroundTColor : AllowedBackgroundTColor);
    }

    public static string GetToggleChatText(LegacyChatRefuseButtonKind kind, bool refused) =>
        kind switch
        {
            LegacyChatRefuseButtonKind.Say => refused ? "拒绝接收公聊信息" : "允许接收公聊信息",
            LegacyChatRefuseButtonKind.Cry => refused ? "拒绝接收喊话信息" : "允许接收喊话信息",
            LegacyChatRefuseButtonKind.Whisper => refused ? "拒绝接收私聊信息" : "允许接收私聊信息",
            LegacyChatRefuseButtonKind.Guild => refused ? "拒绝接收行会聊天信息" : "允许接收行会聊天信息",
            _ => string.Empty
        };

    public static string GetHintText(LegacyChatRefuseButtonKind kind) =>
        kind switch
        {
            LegacyChatRefuseButtonKind.Say => "接收公聊信息",
            LegacyChatRefuseButtonKind.Cry => "拒绝喊话信息",
            LegacyChatRefuseButtonKind.Whisper => "拒绝私聊信息",
            LegacyChatRefuseButtonKind.Guild => "拒绝行会信息",
            _ => string.Empty
        };

    public static LegacyBottomHudButtonHintKind ToHintKind(LegacyChatRefuseButtonKind kind) =>
        kind switch
        {
            LegacyChatRefuseButtonKind.Say => LegacyBottomHudButtonHintKind.RefuseSay,
            LegacyChatRefuseButtonKind.Cry => LegacyBottomHudButtonHintKind.RefuseCry,
            LegacyChatRefuseButtonKind.Whisper => LegacyBottomHudButtonHintKind.RefuseWhisper,
            LegacyChatRefuseButtonKind.Guild => LegacyBottomHudButtonHintKind.RefuseGuild,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
        };

    public static bool TryFromHintKind(LegacyBottomHudButtonHintKind hintKind, out LegacyChatRefuseButtonKind kind)
    {
        switch (hintKind)
        {
            case LegacyBottomHudButtonHintKind.RefuseSay:
                kind = LegacyChatRefuseButtonKind.Say;
                return true;
            case LegacyBottomHudButtonHintKind.RefuseCry:
                kind = LegacyChatRefuseButtonKind.Cry;
                return true;
            case LegacyBottomHudButtonHintKind.RefuseWhisper:
                kind = LegacyChatRefuseButtonKind.Whisper;
                return true;
            case LegacyBottomHudButtonHintKind.RefuseGuild:
                kind = LegacyChatRefuseButtonKind.Guild;
                return true;
            default:
                kind = default;
                return false;
        }
    }

    private static int GetOrder(LegacyChatRefuseButtonKind kind) =>
        kind switch
        {
            LegacyChatRefuseButtonKind.Say => 0,
            LegacyChatRefuseButtonKind.Cry => 1,
            LegacyChatRefuseButtonKind.Whisper => 2,
            LegacyChatRefuseButtonKind.Guild => 3,
            _ => 0
        };

    private static int GetBaseImageIndex(LegacyChatRefuseButtonKind kind) =>
        kind switch
        {
            LegacyChatRefuseButtonKind.Say => SayImageIndex,
            LegacyChatRefuseButtonKind.Cry => CryImageIndex,
            LegacyChatRefuseButtonKind.Whisper => WhisperImageIndex,
            LegacyChatRefuseButtonKind.Guild => GuildImageIndex,
            _ => 0
        };
}
