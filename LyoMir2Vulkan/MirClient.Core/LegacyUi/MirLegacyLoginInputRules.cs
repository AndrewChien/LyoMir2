namespace MirClient.Core.LegacyUi;

public enum MirLegacyLoginInputAction
{
    None = 0,
    FocusAccount = 1,
    FocusPassword = 2,
    Submit = 3
}

public readonly record struct MirLegacyLoginInputDecision(bool Consumed, MirLegacyLoginInputAction Action)
{
    public static MirLegacyLoginInputDecision Ignore { get; } = new(false, MirLegacyLoginInputAction.None);
}

public static class MirLegacyLoginInputRules
{
    public static MirLegacyLoginInputDecision HandleAccountKeyDown(int key, bool hasAccount)
    {
        return key switch
        {
            MirLegacyKeys.Enter => new(true, MirLegacyLoginInputAction.Submit),
            MirLegacyKeys.Tab => new(true, MirLegacyLoginInputAction.FocusPassword),
            _ => MirLegacyLoginInputDecision.Ignore
        };
    }

    public static MirLegacyLoginInputDecision HandlePasswordKeyDown(int key, bool accountEmpty, bool passwordEmpty)
    {
        return key switch
        {
            MirLegacyKeys.Enter => new(true, MirLegacyLoginInputAction.Submit),
            MirLegacyKeys.Tab => new(true, MirLegacyLoginInputAction.FocusAccount),
            _ => MirLegacyLoginInputDecision.Ignore
        };
    }

    public static char RemapPasswordChar(char key)
    {
        return key is '~' or '\'' ? '_' : key;
    }
}
