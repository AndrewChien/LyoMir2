using System.Globalization;
using MirClient.Core.LegacyUi;
using MirClient.Core.World;

namespace MirClient.Core.Systems;

public enum LegacyLevelRankRootTab
{
    Human = 1,
    Hero = 2,
    Master = 3
}

public enum LegacyLevelRankCategory
{
    All = 0,
    Warrior = 1,
    Wizard = 2,
    Taoist = 3
}

public enum LegacyLevelRankButton
{
    None = 0,
    Close = 1,
    HumanTab = 2,
    HeroTab = 3,
    MasterTab = 4,
    CategoryAll = 5,
    CategoryWarrior = 6,
    CategoryWizard = 7,
    CategoryTaoist = 8,
    First = 9,
    Prior = 10,
    Next = 11,
    Last = 12,
    MyRank = 13
}

public readonly record struct LegacyLevelRankWindowRect(
    int Left,
    int Top,
    int Width,
    int Height)
{
    public int RightExclusive => Left + Width;
    public int BottomExclusive => Top + Height;
}

public readonly record struct LegacyLevelRankTextLine(
    int SourceIndex,
    string Text,
    int X,
    int Y,
    int ForegroundTColor,
    LegacyTextDrawMode DrawMode);

public readonly record struct LegacyLevelRankButtonControlSpec(
    LegacyLevelRankButton Button,
    int FaceIndex,
    int MoveIndex,
    int DownIndex,
    long ClickThrottleMs,
    MirLegacyClickSound ClickSound);

public static class LegacyLevelRankWindowRules
{
    public const int BottomButtonImageIndex = 460;
    public const int BottomButtonLeft = 209 + (30 * 6);
    public const int BottomButtonTop = 104;
    public const int BottomButtonSize = 30;

    public const int WindowImageIndex = 420;
    public const int DefaultWidth = 344;
    public const int DefaultHeight = 419;
    public const int BottomReserveHeight = 120;

    public const int CloseImageIndex = 371;
    public const int CloseLeft = 325;
    public const int CloseTop = 47;

    public const int HumanTabImageIndex = 443;
    public const int HeroTabImageIndex = 444;
    public const int MasterTabImageIndex = 445;
    public const int HumanTabLeft = 30;
    public const int HeroTabLeft = 30 + (94 * 1);
    public const int MasterTabLeft = 30 + (95 * 2);
    public const int TabTop = 60;

    public const int HumanHeaderImageIndex = 423;
    public const int HeroHeaderImageIndex = 424;
    public const int MasterHeaderImageIndex = 425;
    public const int SelectedHeaderLeft = 25;
    public const int SelectedHeaderTop = 91;

    public const int HumanCategoryAllImageIndex = 427;
    public const int HumanCategoryWarriorImageIndex = 431;
    public const int HumanCategoryWizardImageIndex = 433;
    public const int HumanCategoryTaoistImageIndex = 435;
    public const int HeroCategoryAllImageIndex = 430;
    public const int HeroCategoryWarriorImageIndex = 437;
    public const int HeroCategoryWizardImageIndex = 439;
    public const int HeroCategoryTaoistImageIndex = 441;
    public const int CategoryLeft = 90;
    public const int CategoryAllTop = 115;
    public const int CategoryWarriorTop = 165;
    public const int CategoryWizardTop = 215;
    public const int CategoryTaoistTop = 265;

    public const int FirstImageIndex = 450;
    public const int PriorImageIndex = 452;
    public const int NextImageIndex = 454;
    public const int LastImageIndex = 456;
    public const int MyRankImageIndex = 458;
    public const int PageButtonTop = 345;
    public const int FirstLeft = 23;
    public const int PriorLeft = 79;
    public const int NextLeft = 131;
    public const int LastLeft = 183;
    public const int MyRankLeft = 235;

    public const int MaxPage = 199;
    public const int MyRankPage = ushort.MaxValue;
    public const int VisibleLineCount = 10;
    public const int TextTop = 120;
    public const int TextLineHeight = 22;
    public const int HitLeft = 30;
    public const int HitRightInclusive = 300;
    public const int HitTop = TextTop - (TextLineHeight / 2);
    public const int HumanIndexTextLeft = 46;
    public const int HumanNameTextLeft = 118;
    public const int HumanLevelTextLeft = 255;
    public const int HeroIndexTextLeft = 30;
    public const int HeroNameTextLeft = 65;
    public const int HeroMasterTextLeft = 160;
    public const int HeroLevelTextLeft = 260;

    public const int NormalTextColor = LegacyTextRenderingRules.ClWhite;
    public const int SelectedTextColor = LegacyTextRenderingRules.ClRed;
    public const int HoverTextColor = LegacyTextRenderingRules.ClLime;
    public const LegacyTextDrawMode TextDrawMode = LegacyTextDrawMode.Plain;
    public const long ButtonClickInvMs = MirLegacyButton.DefaultClickThrottleMs;
    public const MirLegacyClickSound ButtonClickSound = MirLegacyClickSound.None;

    public static LegacyLevelRankWindowRect GetBottomButtonRect(int bottomTop, int width = BottomButtonSize, int height = BottomButtonSize) =>
        new(BottomButtonLeft, bottomTop + BottomButtonTop, Math.Max(0, width), Math.Max(0, height));

    public static LegacyLevelRankWindowRect GetWindowRect(int screenWidth, int screenHeight, int width = DefaultWidth, int height = DefaultHeight) =>
        new(
            (screenWidth - DefaultWidth) / 2,
            (screenHeight - DefaultHeight - BottomReserveHeight) / 2,
            Math.Max(0, width),
            Math.Max(0, height));

    public static LegacyLevelRankWindowRect GetButtonRect(
        LegacyLevelRankButton button,
        int windowLeft,
        int windowTop,
        int width,
        int height)
    {
        (int x, int y) = button switch
        {
            LegacyLevelRankButton.Close => (CloseLeft, CloseTop),
            LegacyLevelRankButton.HumanTab => (HumanTabLeft, TabTop),
            LegacyLevelRankButton.HeroTab => (HeroTabLeft, TabTop),
            LegacyLevelRankButton.MasterTab => (MasterTabLeft, TabTop),
            LegacyLevelRankButton.CategoryAll => (CategoryLeft, CategoryAllTop),
            LegacyLevelRankButton.CategoryWarrior => (CategoryLeft, CategoryWarriorTop),
            LegacyLevelRankButton.CategoryWizard => (CategoryLeft, CategoryWizardTop),
            LegacyLevelRankButton.CategoryTaoist => (CategoryLeft, CategoryTaoistTop),
            LegacyLevelRankButton.First => (FirstLeft, PageButtonTop),
            LegacyLevelRankButton.Prior => (PriorLeft, PageButtonTop),
            LegacyLevelRankButton.Next => (NextLeft, PageButtonTop),
            LegacyLevelRankButton.Last => (LastLeft, PageButtonTop),
            LegacyLevelRankButton.MyRank => (MyRankLeft, PageButtonTop),
            _ => (0, 0)
        };

        return new(windowLeft + x, windowTop + y, Math.Max(0, width), Math.Max(0, height));
    }

    public static int GetActiveTabImageIndex(LegacyLevelRankRootTab rootTab) =>
        rootTab switch
        {
            LegacyLevelRankRootTab.Hero => HeroTabImageIndex,
            LegacyLevelRankRootTab.Master => MasterTabImageIndex,
            _ => HumanTabImageIndex
        };

    public static int GetButtonImageIndex(LegacyLevelRankButton button, LegacyLevelRankRootTab rootTab = LegacyLevelRankRootTab.Human) =>
        button switch
        {
            LegacyLevelRankButton.Close => CloseImageIndex,
            LegacyLevelRankButton.HumanTab => HumanTabImageIndex,
            LegacyLevelRankButton.HeroTab => HeroTabImageIndex,
            LegacyLevelRankButton.MasterTab => MasterTabImageIndex,
            LegacyLevelRankButton.CategoryAll => TryGetCategoryImageIndex(rootTab, LegacyLevelRankCategory.All, out int all) ? all : -1,
            LegacyLevelRankButton.CategoryWarrior => TryGetCategoryImageIndex(rootTab, LegacyLevelRankCategory.Warrior, out int warrior) ? warrior : -1,
            LegacyLevelRankButton.CategoryWizard => TryGetCategoryImageIndex(rootTab, LegacyLevelRankCategory.Wizard, out int wizard) ? wizard : -1,
            LegacyLevelRankButton.CategoryTaoist => TryGetCategoryImageIndex(rootTab, LegacyLevelRankCategory.Taoist, out int taoist) ? taoist : -1,
            LegacyLevelRankButton.First => FirstImageIndex,
            LegacyLevelRankButton.Prior => PriorImageIndex,
            LegacyLevelRankButton.Next => NextImageIndex,
            LegacyLevelRankButton.Last => LastImageIndex,
            LegacyLevelRankButton.MyRank => MyRankImageIndex,
            _ => -1
        };

    public static LegacyLevelRankButtonControlSpec BuildButtonControlSpec(
        LegacyLevelRankButton button,
        LegacyLevelRankRootTab rootTab = LegacyLevelRankRootTab.Human)
    {
        int imageIndex = GetButtonImageIndex(button, rootTab);
        return new LegacyLevelRankButtonControlSpec(
            button,
            imageIndex,
            imageIndex,
            imageIndex,
            ButtonClickInvMs,
            button == LegacyLevelRankButton.None ? MirLegacyClickSound.None : ButtonClickSound);
    }

    public static LegacyLevelRankButton GetTabButton(LegacyLevelRankRootTab rootTab) =>
        rootTab switch
        {
            LegacyLevelRankRootTab.Hero => LegacyLevelRankButton.HeroTab,
            LegacyLevelRankRootTab.Master => LegacyLevelRankButton.MasterTab,
            _ => LegacyLevelRankButton.HumanTab
        };

    public static LegacyLevelRankRootTab GetRootTabForButton(LegacyLevelRankButton button) =>
        button switch
        {
            LegacyLevelRankButton.HeroTab => LegacyLevelRankRootTab.Hero,
            LegacyLevelRankButton.MasterTab => LegacyLevelRankRootTab.Master,
            _ => LegacyLevelRankRootTab.Human
        };

    public static int GetSelectedHeaderImageIndex(LegacyLevelRankRootTab rootTab) =>
        rootTab switch
        {
            LegacyLevelRankRootTab.Hero => HeroHeaderImageIndex,
            LegacyLevelRankRootTab.Master => MasterHeaderImageIndex,
            _ => HumanHeaderImageIndex
        };

    public static bool ShouldShowCategories(LegacyLevelRankRootTab rootTab) =>
        rootTab is LegacyLevelRankRootTab.Human or LegacyLevelRankRootTab.Hero;

    public static bool TryGetCategoryImageIndex(
        LegacyLevelRankRootTab rootTab,
        LegacyLevelRankCategory category,
        out int imageIndex)
    {
        imageIndex = (rootTab, category) switch
        {
            (LegacyLevelRankRootTab.Human, LegacyLevelRankCategory.All) => HumanCategoryAllImageIndex,
            (LegacyLevelRankRootTab.Human, LegacyLevelRankCategory.Warrior) => HumanCategoryWarriorImageIndex,
            (LegacyLevelRankRootTab.Human, LegacyLevelRankCategory.Wizard) => HumanCategoryWizardImageIndex,
            (LegacyLevelRankRootTab.Human, LegacyLevelRankCategory.Taoist) => HumanCategoryTaoistImageIndex,
            (LegacyLevelRankRootTab.Hero, LegacyLevelRankCategory.All) => HeroCategoryAllImageIndex,
            (LegacyLevelRankRootTab.Hero, LegacyLevelRankCategory.Warrior) => HeroCategoryWarriorImageIndex,
            (LegacyLevelRankRootTab.Hero, LegacyLevelRankCategory.Wizard) => HeroCategoryWizardImageIndex,
            (LegacyLevelRankRootTab.Hero, LegacyLevelRankCategory.Taoist) => HeroCategoryTaoistImageIndex,
            _ => -1
        };

        return imageIndex >= 0;
    }

    public static LegacyLevelRankCategory GetCategoryForButton(LegacyLevelRankButton button) =>
        button switch
        {
            LegacyLevelRankButton.CategoryWarrior => LegacyLevelRankCategory.Warrior,
            LegacyLevelRankButton.CategoryWizard => LegacyLevelRankCategory.Wizard,
            LegacyLevelRankButton.CategoryTaoist => LegacyLevelRankCategory.Taoist,
            _ => LegacyLevelRankCategory.All
        };

    public static int GetTypeForCategory(LegacyLevelRankRootTab rootTab, LegacyLevelRankCategory category) =>
        (int)category + (((int)rootTab - 1) * 4);

    public static int ApplyPageAction(int currentPage, LegacyLevelRankButton button)
    {
        int safePage = Math.Max(0, currentPage);
        return button switch
        {
            LegacyLevelRankButton.First => 0,
            LegacyLevelRankButton.Prior => Math.Max(0, safePage - 1),
            LegacyLevelRankButton.Next => Math.Min(MaxPage, safePage + 1),
            LegacyLevelRankButton.Last => MaxPage,
            LegacyLevelRankButton.MyRank => MyRankPage,
            _ => safePage
        };
    }

    public static bool TryGetRowIndex(
        int mouseX,
        int mouseY,
        int windowLeft,
        int windowTop,
        out int rowIndex)
    {
        rowIndex = -1;
        int localX = mouseX - windowLeft;
        int localY = mouseY - windowTop;
        if (localX < HitLeft ||
            localX > HitRightInclusive ||
            localY < HitTop)
        {
            return false;
        }

        int index = (localY - TextTop) / TextLineHeight;
        if ((uint)index >= VisibleLineCount)
            return false;

        rowIndex = index;
        return true;
    }

    public static IReadOnlyList<LegacyLevelRankTextLine> BuildHumanLines(
        IReadOnlyList<MirHumanLevelRank> ranks,
        int selectedIndex,
        int hoverIndex,
        int windowLeft,
        int windowTop)
    {
        int show = Math.Min(VisibleLineCount, ranks.Count);
        if (show <= 0)
            return Array.Empty<LegacyLevelRankTextLine>();

        var result = new List<LegacyLevelRankTextLine>(show * 3);
        for (int i = 0; i < show; i++)
        {
            MirHumanLevelRank rank = ranks[i];
            string name = rank.Name.Trim();
            if (name.Length == 0)
                continue;

            int y = windowTop + TextTop + (i * TextLineHeight);
            int color = GetRowTextColor(i, selectedIndex, hoverIndex);
            result.Add(new LegacyLevelRankTextLine(i, rank.Index.ToString(CultureInfo.InvariantCulture), windowLeft + HumanIndexTextLeft, y, color, TextDrawMode));
            result.Add(new LegacyLevelRankTextLine(i, name, windowLeft + HumanNameTextLeft, y, color, TextDrawMode));
            result.Add(new LegacyLevelRankTextLine(i, rank.Level.ToString(CultureInfo.InvariantCulture), windowLeft + HumanLevelTextLeft, y, color, TextDrawMode));
        }

        return result;
    }

    public static IReadOnlyList<LegacyLevelRankTextLine> BuildHeroLines(
        IReadOnlyList<MirHeroLevelRank> ranks,
        int selectedIndex,
        int hoverIndex,
        int windowLeft,
        int windowTop)
    {
        int show = Math.Min(VisibleLineCount, ranks.Count);
        if (show <= 0)
            return Array.Empty<LegacyLevelRankTextLine>();

        var result = new List<LegacyLevelRankTextLine>(show * 4);
        for (int i = 0; i < show; i++)
        {
            MirHeroLevelRank rank = ranks[i];
            string heroName = rank.HeroName.Trim();
            string masterName = rank.MasterName.Trim();
            if (heroName.Length == 0)
                heroName = " ";
            if (masterName.Length == 0)
                masterName = " ";

            int y = windowTop + TextTop + (i * TextLineHeight);
            int color = GetRowTextColor(i, selectedIndex, hoverIndex);
            result.Add(new LegacyLevelRankTextLine(i, rank.Index.ToString(CultureInfo.InvariantCulture), windowLeft + HeroIndexTextLeft, y, color, TextDrawMode));
            result.Add(new LegacyLevelRankTextLine(i, heroName, windowLeft + HeroNameTextLeft, y, color, TextDrawMode));
            result.Add(new LegacyLevelRankTextLine(i, masterName, windowLeft + HeroMasterTextLeft, y, color, TextDrawMode));
            result.Add(new LegacyLevelRankTextLine(i, rank.Level.ToString(CultureInfo.InvariantCulture), windowLeft + HeroLevelTextLeft, y, color, TextDrawMode));
        }

        return result;
    }

    public static bool TryBuildDoubleClickWhisperInput(
        int type,
        int selectedIndex,
        IReadOnlyList<MirHumanLevelRank> humanRanks,
        IReadOnlyList<MirHeroLevelRank> heroRanks,
        out string inputText)
    {
        inputText = string.Empty;
        if ((uint)selectedIndex >= VisibleLineCount)
            return false;

        string name;
        if (type is >= 0 and <= 3)
        {
            if (selectedIndex >= humanRanks.Count)
                return false;

            name = humanRanks[selectedIndex].Name;
        }
        else if (type is >= 4 and <= 7)
        {
            if (selectedIndex >= heroRanks.Count)
                return false;

            name = heroRanks[selectedIndex].MasterName;
        }
        else
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(name))
            return false;

        inputText = BuildWhisperInputText(name);
        return true;
    }

    public static string BuildWhisperInputText(string? name)
    {
        string safeName = name?.Trim() ?? string.Empty;
        return "/" + safeName + " ";
    }

    public static string ResolveNoRankMessage(int type) =>
        type is >= 4 and <= 7
            ? "[提示]: 你的英雄在该版没有排名"
            : "[提示]: 你在该版没有排名";

    public static bool Contains(LegacyLevelRankWindowRect rect, int x, int y) =>
        x >= rect.Left &&
        x < rect.RightExclusive &&
        y >= rect.Top &&
        y < rect.BottomExclusive;

    private static int GetRowTextColor(int rowIndex, int selectedIndex, int hoverIndex)
    {
        if (rowIndex == selectedIndex)
            return SelectedTextColor;

        if (rowIndex == hoverIndex)
            return HoverTextColor;

        return NormalTextColor;
    }
}
