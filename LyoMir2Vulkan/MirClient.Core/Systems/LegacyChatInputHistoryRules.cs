namespace MirClient.Core.Systems;

public readonly record struct LegacyChatSendHistoryNavigation(
    int NextIndex,
    int SelectedIndex)
{
    public bool HasSelection => SelectedIndex >= 0;
}

public static class LegacyChatInputHistoryRules
{
    public const int InitialHistoryIndex = 0;

    public static bool ShouldSubmitText(string? text) =>
        !string.IsNullOrEmpty(text);

    public static bool ShouldAppendSendHistory(IReadOnlyList<string> history, string? text)
    {
        ArgumentNullException.ThrowIfNull(history);
        if (!ShouldSubmitText(text))
            return false;

        for (int i = 0; i < history.Count; i++)
        {
            if (string.Equals(history[i], text, StringComparison.Ordinal))
                return false;
        }

        return true;
    }

    public static bool TryAppendSendHistory(IList<string> history, string? text)
    {
        ArgumentNullException.ThrowIfNull(history);
        if (!ShouldSubmitText(text))
            return false;

        for (int i = 0; i < history.Count; i++)
        {
            if (string.Equals(history[i], text, StringComparison.Ordinal))
                return false;
        }

        history.Add(text!);
        return true;
    }

    public static LegacyChatSendHistoryNavigation Navigate(int currentIndex, int historyCount, bool previous)
    {
        int count = Math.Max(0, historyCount);
        int nextIndex = Math.Clamp(currentIndex, 0, count);

        if (previous)
        {
            if (nextIndex > 0)
                nextIndex--;
        }
        else if (nextIndex < count - 1)
        {
            nextIndex++;
        }

        int selectedIndex = nextIndex < count ? nextIndex : -1;
        return new LegacyChatSendHistoryNavigation(nextIndex, selectedIndex);
    }
}
