using MirClient.Core.LegacyUi;

namespace MirClient.Core.Systems;

public enum LegacyGroupWindowButton
{
    None = 0,
    Close = 1,
    AllowGroup = 2,
    Create = 3,
    AddMember = 4,
    DelMember = 5
}

public enum LegacyGroupWindowAction
{
    None = 0,
    ToggleAllow = 1,
    Create = 2,
    AddMember = 3,
    DelMember = 4
}

public readonly record struct LegacyGroupWindowRect(
    int Left,
    int Top,
    int Width,
    int Height)
{
    public int RightExclusive => Left + Width;
    public int BottomExclusive => Top + Height;
}

public readonly record struct LegacyGroupWindowLine(
    int SourceIndex,
    string Text,
    int X,
    int Y,
    int ForegroundTColor,
    LegacyTextDrawMode DrawMode);

public readonly record struct LegacyGroupWindowButtonControlSpec(
    LegacyGroupWindowButton Button,
    int FaceIndex,
    int MoveIndex,
    int DownIndex,
    long ClickThrottleMs,
    MirLegacyClickSound ClickSound);

public static class LegacyGroupWindowRules
{
    public const int BottomButtonImageIndex = 128;
    public const int BottomButtonDownImageIndex = 129;
    public const int BottomButtonLeft = 209 + (30 * 3);
    public const int BottomButtonTop = 104;
    public const int BottomButtonSize = 30;

    public const int WindowImageIndex = 120;
    public const int DefaultWidth = 276;
    public const int DefaultHeight = 242;

    public const int CloseImageIndex = 64;
    public const int CloseLeft = 260;
    public const int CloseTop = 0;

    public const int AllowGroupDownImageIndex = 121;
    public const int AllowGroupImageIndex = 122;
    public const int AllowGroupLeft = 20;
    public const int AllowGroupTop = 18;

    public const int CreateImageIndex = 123;
    public const int CreateLeft = 22;
    public const int CreateTop = 203;

    public const int AddMemberImageIndex = 124;
    public const int AddMemberLeft = 97;
    public const int AddMemberTop = 203;

    public const int DelMemberImageIndex = 125;
    public const int DelMemberLeft = 172;
    public const int DelMemberTop = 203;

    public const int FirstMemberTextLeft = 28;
    public const int FirstMemberTextTop = 80;
    public const int OtherMemberTextTop = 96;
    public const int OtherMemberColumnWidth = 100;
    public const int MemberTextLineHeight = 16;
    public const int MemberTextColor = LegacyTextRenderingRules.ClWhite;
    public const LegacyTextDrawMode MemberTextDrawMode = LegacyTextDrawMode.Plain;

    public const long ToggleModeCooldownMs = 2_000;
    public const long MemberMutationCooldownMs = 5_000;
    public const long ButtonClickInvMs = MirLegacyButton.DefaultClickThrottleMs;
    public const MirLegacyClickSound ButtonClickSound = MirLegacyClickSound.None;

    public static LegacyGroupWindowRect GetBottomButtonRect(int bottomTop, int width = BottomButtonSize, int height = BottomButtonSize) =>
        new(BottomButtonLeft, bottomTop + BottomButtonTop, Math.Max(0, width), Math.Max(0, height));

    public static LegacyGroupWindowRect GetWindowRect(int screenWidth, int screenHeight, int width = DefaultWidth, int height = DefaultHeight)
    {
        int safeWidth = Math.Max(0, width);
        int safeHeight = Math.Max(0, height);
        return new(
            (Math.Max(0, screenWidth) - DefaultWidth) / 2,
            (Math.Max(0, screenHeight) - DefaultHeight) / 2,
            safeWidth,
            safeHeight);
    }

    public static LegacyGroupWindowRect GetButtonRect(
        LegacyGroupWindowButton button,
        int windowLeft,
        int windowTop,
        int width,
        int height)
    {
        (int x, int y) = button switch
        {
            LegacyGroupWindowButton.Close => (CloseLeft, CloseTop),
            LegacyGroupWindowButton.AllowGroup => (AllowGroupLeft, AllowGroupTop),
            LegacyGroupWindowButton.Create => (CreateLeft, CreateTop),
            LegacyGroupWindowButton.AddMember => (AddMemberLeft, AddMemberTop),
            LegacyGroupWindowButton.DelMember => (DelMemberLeft, DelMemberTop),
            _ => (0, 0)
        };

        return new(windowLeft + x, windowTop + y, Math.Max(0, width), Math.Max(0, height));
    }

    public static int GetAllowGroupImageIndex(bool downed, bool allowGroup) =>
        downed ? AllowGroupDownImageIndex : (allowGroup ? AllowGroupImageIndex : -1);

    public static int GetButtonImageIndex(LegacyGroupWindowButton button) =>
        button switch
        {
            LegacyGroupWindowButton.Close => CloseImageIndex,
            LegacyGroupWindowButton.AllowGroup => AllowGroupImageIndex,
            LegacyGroupWindowButton.Create => CreateImageIndex,
            LegacyGroupWindowButton.AddMember => AddMemberImageIndex,
            LegacyGroupWindowButton.DelMember => DelMemberImageIndex,
            _ => -1
        };

    public static int GetButtonDownImageIndex(LegacyGroupWindowButton button) =>
        button == LegacyGroupWindowButton.AllowGroup ? AllowGroupDownImageIndex : GetButtonImageIndex(button);

    public static LegacyGroupWindowButtonControlSpec BuildButtonControlSpec(LegacyGroupWindowButton button)
    {
        int imageIndex = GetButtonImageIndex(button);
        return new LegacyGroupWindowButtonControlSpec(
            button,
            imageIndex,
            imageIndex,
            GetButtonDownImageIndex(button),
            ButtonClickInvMs,
            button == LegacyGroupWindowButton.None ? MirLegacyClickSound.None : ButtonClickSound);
    }

    public static bool CanExecuteAction(
        LegacyGroupWindowAction action,
        int groupMemberCount,
        long nowMs,
        long blockUntilMs)
    {
        if (nowMs <= blockUntilMs)
            return false;

        return action switch
        {
            LegacyGroupWindowAction.ToggleAllow => true,
            LegacyGroupWindowAction.Create => groupMemberCount == 0,
            LegacyGroupWindowAction.AddMember => groupMemberCount > 0,
            LegacyGroupWindowAction.DelMember => groupMemberCount > 0,
            _ => false
        };
    }

    public static long GetCooldownMs(LegacyGroupWindowAction action) =>
        action == LegacyGroupWindowAction.ToggleAllow ? ToggleModeCooldownMs : MemberMutationCooldownMs;

    public static string GetInputPrompt(LegacyGroupWindowAction action) =>
        action == LegacyGroupWindowAction.DelMember
            ? "输入想退出编组人物名称："
            : "输入想加入编组人物名称：";

    public static IReadOnlyList<LegacyGroupWindowLine> BuildMemberLines(
        IReadOnlyList<string> members,
        int windowLeft,
        int windowTop)
    {
        if (members.Count == 0)
            return Array.Empty<LegacyGroupWindowLine>();

        var result = new List<LegacyGroupWindowLine>(members.Count);
        for (int i = 0; i < members.Count; i++)
        {
            string text = members[i].Trim();
            if (string.IsNullOrEmpty(text))
                continue;

            int x = windowLeft + FirstMemberTextLeft;
            int y = windowTop + FirstMemberTextTop;
            if (i > 0)
            {
                int offset = i - 1;
                x += (offset % 2) * OtherMemberColumnWidth;
                y = windowTop + OtherMemberTextTop + ((offset / 2) * MemberTextLineHeight);
            }

            result.Add(new LegacyGroupWindowLine(
                i,
                text,
                x,
                y,
                MemberTextColor,
                MemberTextDrawMode));
        }

        return result;
    }

    public static string? ResolveCreateFailureMessage(int recog) =>
        recog switch
        {
            -1 => "编组还未成立或者你还不够等级创建！",
            -2 => "输入的人物名称不正确！",
            -3 => "您想邀请加入编组的人已经加入了其它组！",
            -4 => "对方不允许编组！",
            _ => null
        };

    public static string? ResolveAddMemberFailureMessage(int recog) =>
        recog switch
        {
            -1 => "编组还未成立或者你还不够等级创建！",
            -2 => "输入的人物名称不正确！",
            -3 => "已经加入编组！",
            -4 => "对方不允许编组！",
            -5 => "您想邀请加入编组的人已经加入了其它组！",
            _ => null
        };

    public static string? ResolveDelMemberFailureMessage(int recog) =>
        recog switch
        {
            -1 => "编组还未成立或者您还不够等级创建",
            -2 => "输入的人物名称不正确！",
            -3 => "此人不在本组中！",
            _ => null
        };

    public static string ResolveGroupModeChangedChatText(bool allowGroup) =>
        allowGroup ? "[开启组队开关]" : "[关闭组队开关]";

    public static bool Contains(LegacyGroupWindowRect rect, int x, int y) =>
        x >= rect.Left &&
        x < rect.RightExclusive &&
        y >= rect.Top &&
        y < rect.BottomExclusive;
}
