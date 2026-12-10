namespace MirClient.Core.Systems;

public static class AutoPlayAssistantRules
{
    public const int OptionCount = 7;
    public const int StartX = 35;
    public const int StartY = 70;
    public const int RowHeight = 24;
    public const int CheckHeight = 16;

    private static readonly AutoPlayAssistantOption[] Options =
    {
        new(0, StartX, StartY + RowHeight * 0, StartX + 142, StartY + RowHeight * 0 + CheckHeight, "开启挂机(Ctrl+Alt+X)"),
        new(1, StartX, StartY + RowHeight * 1, StartX + 72, StartY + RowHeight * 1 + CheckHeight, "红药用完回城"),
        new(2, StartX, StartY + RowHeight * 2, StartX + 72, StartY + RowHeight * 2 + CheckHeight, "蓝药用完回城"),
        new(3, StartX, StartY + RowHeight * 3, StartX + 72, StartY + RowHeight * 3 + CheckHeight, "符毒用完回城"),
        new(4, StartX, StartY + RowHeight * 4, StartX + 72, StartY + RowHeight * 4 + CheckHeight, "背包满时回城"),
        new(5, StartX, StartY + RowHeight * 5, StartX + 120, StartY + RowHeight * 5 + CheckHeight, "自定物品过滤(钩选编辑)"),
        new(6, StartX, StartY + RowHeight * 6, StartX + 120, StartY + RowHeight * 6 + CheckHeight, "自定打怪过滤(钩选编辑)")
    };

    public static IReadOnlyList<AutoPlayAssistantOption> AllOptions => Options;

    public static IEnumerable<AutoPlayAssistantOption> EnumerateVisibleOptions(bool openAutoPlay)
    {
        foreach (AutoPlayAssistantOption option in Options)
        {
            if (IsVisible(option.Index, openAutoPlay))
                yield return option;
        }
    }

    public static bool IsValidIndex(int index) => (uint)index < OptionCount;

    public static bool IsVisible(int index, bool openAutoPlay)
    {
        if (!IsValidIndex(index))
            return false;

        return openAutoPlay || index == 5;
    }

    public static bool TryGetOption(int index, out AutoPlayAssistantOption option)
    {
        if (!IsValidIndex(index))
        {
            option = default;
            return false;
        }

        option = Options[index];
        return true;
    }
}

public readonly record struct AutoPlayAssistantOption(
    int Index,
    int Left,
    int Top,
    int Right,
    int Bottom,
    string Caption);
