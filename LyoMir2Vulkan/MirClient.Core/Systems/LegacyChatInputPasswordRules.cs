namespace MirClient.Core.Systems;

public enum LegacyChatInputSubmitKind
{
    None,
    TogglePasswordMask,
    ServerPassword,
    Say
}

public readonly record struct LegacyChatInputPasswordState(
    bool ServerPasswordInputMode,
    bool CommandPasswordMask)
{
    public bool IsMasked => ServerPasswordInputMode || CommandPasswordMask;
}

public readonly record struct LegacyChatInputSubmitDecision(
    LegacyChatInputSubmitKind Kind,
    LegacyChatInputPasswordState NextState)
{
    public bool SendSay => Kind == LegacyChatInputSubmitKind.Say;
    public bool SendServerPassword => Kind == LegacyChatInputSubmitKind.ServerPassword;
    public bool TogglePasswordMaskOnly => Kind == LegacyChatInputSubmitKind.TogglePasswordMask;
}

public static class LegacyChatInputPasswordRules
{
    public const string PasswordMaskCommand = "@password";

    public static bool IsPasswordMaskCommand(string? text) =>
        string.Equals(text, PasswordMaskCommand, StringComparison.Ordinal);

    public static bool IsChatInputMasked(bool serverPasswordInputMode, bool commandPasswordMask) =>
        serverPasswordInputMode || commandPasswordMask;

    public static LegacyChatInputPasswordState ResolveServerPasswordToggle(
        bool serverPasswordInputMode,
        bool commandPasswordMask)
    {
        _ = commandPasswordMask;
        return new LegacyChatInputPasswordState(!serverPasswordInputMode, CommandPasswordMask: false);
    }

    public static LegacyChatInputSubmitDecision ResolveSubmit(
        string? text,
        bool serverPasswordInputMode,
        bool commandPasswordMask)
    {
        if (!LegacyChatInputHistoryRules.ShouldSubmitText(text))
            return new LegacyChatInputSubmitDecision(
                LegacyChatInputSubmitKind.None,
                new LegacyChatInputPasswordState(serverPasswordInputMode, commandPasswordMask));

        if (serverPasswordInputMode)
            return new LegacyChatInputSubmitDecision(
                LegacyChatInputSubmitKind.ServerPassword,
                new LegacyChatInputPasswordState(ServerPasswordInputMode: false, CommandPasswordMask: false));

        if (IsPasswordMaskCommand(text))
            return new LegacyChatInputSubmitDecision(
                LegacyChatInputSubmitKind.TogglePasswordMask,
                new LegacyChatInputPasswordState(
                    ServerPasswordInputMode: false,
                    CommandPasswordMask: !commandPasswordMask));

        return new LegacyChatInputSubmitDecision(
            LegacyChatInputSubmitKind.Say,
            new LegacyChatInputPasswordState(ServerPasswordInputMode: false, CommandPasswordMask: false));
    }
}
