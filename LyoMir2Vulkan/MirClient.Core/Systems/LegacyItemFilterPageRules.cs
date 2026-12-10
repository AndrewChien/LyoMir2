using MirClient.Core.LocalConfig;

namespace MirClient.Core.Systems;

public static class LegacyItemFilterPageRules
{
    public const int CategoryCount = 6;
    public const int PageSize = 8;
    public const int RowHeight = 18;
    public const int RowTop = 68;
    public const int RowBottomOffset = 16;
    public const int NameLeft = 25;
    public const int NameRight = 145;
    public const int RareLeft = 185;
    public const int PickLeft = 245;
    public const int ShowLeft = 305;
    public const int CheckWidth = 16;
    public const int ComboLeft = 25;
    public const int ComboTop = 220;
    public const int ComboRight = 105;
    public const int ComboBottom = 236;
    public const int CategoryListLeft = ComboLeft - 4;
    public const int CategoryListTop = ComboBottom;
    public const int CategoryListWidth = 84;
    public const int CategoryListItemHeight = 15;
    public const int CategoryListHeight = CategoryListItemHeight * CategoryCount + 1;
    public const int SearchEditLeft = 115;
    public const int SearchEditTop = 220;
    public const int SearchEditRight = 215;
    public const int SearchEditBottom = 236;
    public const int ScrollUpLeft = 384;
    public const int ScrollUpTop = 38;
    public const int ScrollDownLeft = 384;
    public const int ScrollDownTop = 227;
    public const int ScrollSlotLength = 175;

    private static readonly string[] CategoryCaptions =
    [
        "所有分类",
        "服装类",
        "武器类",
        "首饰类",
        "药品类",
        "其他类"
    ];

    public static IReadOnlyList<string> Categories => CategoryCaptions;

    public static int ClampCategory(int category) =>
        category < 0 ? 0 : category >= CategoryCount ? CategoryCount - 1 : category;

    public static int ClampPage(int page, int maxPage) =>
        page < 0 ? 0 : page > maxPage ? maxPage : page;

    public static int ResolvePageAfterItemPageActivation(int currentPage, int maxPage)
    {
        _ = currentPage;
        _ = maxPage;
        return 0;
    }

    public static LegacyItemFilterPageButtonResult ResolvePageButtonClick(int currentPage, int maxPage, int delta)
    {
        int safeMaxPage = Math.Max(0, maxPage);
        int safePage = ClampPage(currentPage, safeMaxPage);
        int nextPage = delta switch
        {
            < 0 when safePage > 0 => safePage - 1,
            > 0 when safePage < safeMaxPage => safePage + 1,
            _ => safePage
        };

        return new LegacyItemFilterPageButtonResult(nextPage, nextPage != safePage, PlayClickSound: false);
    }

    public static string GetCategoryCaption(int category) => CategoryCaptions[ClampCategory(category)];

    public static LegacyItemFilterRect GetNameRect(int row) => GetRowRect(row, NameLeft, NameRight);

    public static LegacyItemFilterRect GetRareRect(int row) => GetCheckRect(row, RareLeft);

    public static LegacyItemFilterRect GetPickRect(int row) => GetCheckRect(row, PickLeft);

    public static LegacyItemFilterRect GetShowRect(int row) => GetCheckRect(row, ShowLeft);

    public static LegacyItemFilterRect GetComboRect() =>
        new(ComboLeft, ComboTop, ComboRight, ComboBottom);

    public static LegacyItemFilterRect GetCategoryListRect() =>
        new(CategoryListLeft, CategoryListTop, CategoryListLeft + CategoryListWidth, CategoryListTop + CategoryListHeight);

    public static LegacyItemFilterRect GetCategoryListItemRect(int category)
    {
        int safeCategory = ClampCategory(category);
        int top = CategoryListTop + CategoryListItemHeight * safeCategory;
        return new LegacyItemFilterRect(CategoryListLeft, top, CategoryListLeft + CategoryListWidth, top + CategoryListItemHeight);
    }

    public static LegacyItemFilterRect GetSearchEditRect() =>
        new(SearchEditLeft, SearchEditTop, SearchEditRight, SearchEditBottom);

    public static int ResolveCategoryListIndex(int x, int y)
    {
        LegacyItemFilterRect list = GetCategoryListRect();
        if (x < list.Left || x >= list.Right || y < list.Top || y >= list.Bottom)
            return -1;

        int index = (y - list.Top) / CategoryListItemHeight;
        return index >= 0 && index < CategoryCount ? index : -1;
    }

    public static bool ShouldApplyCategorySelection(int currentCategory, int selectedCategory) =>
        selectedCategory >= 0 &&
        selectedCategory < CategoryCount &&
        ClampCategory(currentCategory) != selectedCategory;

    public static int CountCategory(
        IEnumerable<KeyValuePair<string, ItemFilterStore.ItemFilterRule>> rules,
        int category)
    {
        ArgumentNullException.ThrowIfNull(rules);

        int safeCategory = ClampCategory(category);
        int count = 0;
        foreach (KeyValuePair<string, ItemFilterStore.ItemFilterRule> kv in rules)
        {
            if (IsVisibleInCategory(kv.Value.Category, safeCategory))
                count++;
        }

        return count;
    }

    public static int ResolveMaxPage(int itemCount)
    {
        if (itemCount <= 0)
            return 0;

        return Math.Max(0, (itemCount / PageSize) + (itemCount % PageSize != 0 ? 1 : 0) - 1);
    }

    public static int ResolveScrollTrackTop(int ownerTop, int upButtonHeight) =>
        ownerTop + ScrollUpTop + Math.Max(0, upButtonHeight) - 1;

    public static int ResolveScrollThumbOffset(int page, int maxPage, int thumbHeight)
    {
        if (maxPage <= 0 || ScrollSlotLength <= thumbHeight)
            return 0;

        int normalizedPage = ClampPage(page, maxPage);
        int travel = ScrollSlotLength - thumbHeight;
        return Math.Clamp(RoundLegacy(travel / (double)maxPage * normalizedPage), 0, travel);
    }

    public static int ResolveScrollPageFromDrag(
        int startThumbTop,
        int startPointerY,
        int currentPointerY,
        int trackTop,
        int thumbHeight,
        int maxPage)
    {
        int nextThumbTop = startThumbTop + currentPointerY - startPointerY;
        return ResolveScrollPageFromThumbTop(nextThumbTop, trackTop, thumbHeight, maxPage);
    }

    public static int ResolveScrollPageFromThumbTop(int thumbTop, int trackTop, int thumbHeight, int maxPage)
    {
        if (maxPage <= 0 || ScrollSlotLength <= thumbHeight)
            return 0;

        int travel = ScrollSlotLength - thumbHeight;
        int clampedTop = Math.Clamp(thumbTop, trackTop, trackTop + travel);
        return Math.Clamp(RoundLegacy((clampedTop - trackTop) / (travel / (double)maxPage)), 0, maxPage);
    }

    public static IReadOnlyList<LegacyItemFilterPageRow> BuildRows(
        IEnumerable<KeyValuePair<string, ItemFilterStore.ItemFilterRule>> rules,
        int category,
        int page)
    {
        ArgumentNullException.ThrowIfNull(rules);

        int safeCategory = ClampCategory(category);
        int total = CountCategory(rules, safeCategory);
        int safePage = ClampPage(page, ResolveMaxPage(total));
        int startIndex = safePage * PageSize;
        int endIndex = startIndex + PageSize;
        int visibleIndex = 0;
        var rows = new List<LegacyItemFilterPageRow>(PageSize);

        foreach (KeyValuePair<string, ItemFilterStore.ItemFilterRule> kv in rules)
        {
            if (!IsVisibleInCategory(kv.Value.Category, safeCategory))
                continue;

            if (visibleIndex >= startIndex && visibleIndex < endIndex)
            {
                rows.Add(new LegacyItemFilterPageRow(
                    RowIndex: visibleIndex - startIndex,
                    ItemIndex: visibleIndex,
                    Name: kv.Key,
                    Rule: kv.Value));
            }

            visibleIndex++;
            if (visibleIndex >= endIndex)
                break;
        }

        return rows;
    }

    public static IReadOnlyList<LegacyItemFilterPageRow> BuildRowsForSearch(
        IEnumerable<KeyValuePair<string, ItemFilterStore.ItemFilterRule>> currentPageRules,
        IEnumerable<KeyValuePair<string, ItemFilterStore.ItemFilterRule>> allRules,
        string? searchText)
    {
        ArgumentNullException.ThrowIfNull(currentPageRules);
        ArgumentNullException.ThrowIfNull(allRules);

        if (string.IsNullOrEmpty(searchText))
        {
            var restored = new List<LegacyItemFilterPageRow>(PageSize);
            int rowIndex = 0;
            foreach (KeyValuePair<string, ItemFilterStore.ItemFilterRule> kv in currentPageRules)
            {
                if (rowIndex >= PageSize)
                    break;

                restored.Add(new LegacyItemFilterPageRow(
                    RowIndex: rowIndex,
                    ItemIndex: rowIndex,
                    Name: kv.Key,
                    Rule: kv.Value));
                rowIndex++;
            }

            return restored;
        }

        foreach (KeyValuePair<string, ItemFilterStore.ItemFilterRule> kv in allRules)
        {
            if (string.Equals(kv.Key, searchText, StringComparison.Ordinal))
            {
                return
                [
                    new LegacyItemFilterPageRow(
                        RowIndex: 0,
                        ItemIndex: 0,
                        Name: kv.Key,
                        Rule: kv.Value)
                ];
            }
        }

        return Array.Empty<LegacyItemFilterPageRow>();
    }

    public static bool IsVisibleInCategory(int defaultCategory, int pageCategory)
    {
        return ClampCategory(pageCategory) switch
        {
            0 => true,
            1 => defaultCategory == 0,
            2 => defaultCategory == 1,
            3 => defaultCategory == 2,
            4 => defaultCategory == 3,
            _ => defaultCategory < 0 || defaultCategory > 3
        };
    }

    private static LegacyItemFilterRect GetCheckRect(int row, int left) =>
        GetRowRect(row, left, left + CheckWidth);

    private static LegacyItemFilterRect GetRowRect(int row, int left, int right)
    {
        int safeRow = row < 0 ? 0 : row >= PageSize ? PageSize - 1 : row;
        int top = RowTop + RowHeight * safeRow;
        return new LegacyItemFilterRect(left, top, right, top + RowBottomOffset);
    }

    private static int RoundLegacy(double value) =>
        (int)Math.Round(value, MidpointRounding.ToEven);
}

public readonly record struct LegacyItemFilterPageRow(
    int RowIndex,
    int ItemIndex,
    string Name,
    ItemFilterStore.ItemFilterRule Rule);

public readonly record struct LegacyItemFilterPageButtonResult(int Page, bool Changed, bool PlayClickSound);

public readonly record struct LegacyItemFilterRect(int Left, int Top, int Right, int Bottom)
{
    public int Width => Right - Left;
    public int Height => Bottom - Top;
}
