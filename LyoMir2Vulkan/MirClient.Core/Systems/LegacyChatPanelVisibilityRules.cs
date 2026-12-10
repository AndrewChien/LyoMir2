namespace MirClient.Core.Systems;

public static class LegacyChatPanelVisibilityRules
{
    public const bool InitialChatPanelVisible = false;
    public const bool InitialChatInputVisible = false;

    public static bool ToggleHideChat(bool chatPanelVisible) => !chatPanelVisible;

    public static bool ResolvePanelVisibleAfterChatInputClose(
        bool chatPanelVisible,
        bool chatStatusLarge) =>
        chatStatusLarge && chatPanelVisible;

    public static bool ShouldUsePanelWheelStep(bool chatPanelVisible) =>
        chatPanelVisible;
}
