using MirClient.Core.LegacyUi;
using MirClient.Core.World;
using System.Text;

namespace MirClient.Core.Systems;

public enum LegacyGuildWindowButton
{
    None = 0,
    Close = 1,
    Home = 2,
    MemberList = 3,
    Chat = 4,
    ScrollUp = 5,
    ScrollDown = 6,
    AddMember = 7,
    DeleteMember = 8,
    EditNotice = 9,
    EditGrade = 10,
    Ally = 11,
    BreakAlly = 12,
    War = 13,
    CancelWar = 14
}

public enum LegacyGuildWindowResourceLibrary
{
    None = 0,
    WMain = 1
}

public enum LegacyGuildEditWindowControl
{
    None = 0,
    Memo = 1,
    Ok = 2,
    Close = 3
}

public enum LegacyGuildEditSubmitAction
{
    Cancel = 0,
    Ok = 1
}

public readonly record struct LegacyGuildWindowRect(int Left, int Top, int Width, int Height);

public readonly record struct LegacyGuildMemberHit(
    int DisplayLineIndex,
    int VisibleLineIndex,
    int MemberIndex,
    string MemberName,
    int Rank,
    string RankName);

public readonly record struct LegacyGuildWindowButtonLayout(
    LegacyGuildWindowButton Button,
    int Left,
    int Top,
    int ImageIndex,
    LegacyGuildWindowResourceLibrary ResourceLibrary,
    bool VisibleForCommander,
    bool VisibleForMember);

public readonly record struct LegacyGuildWindowButtonControlSpec(
    LegacyGuildWindowButton Button,
    LegacyGuildWindowResourceLibrary ResourceLibrary,
    int FaceIndex,
    int MoveIndex,
    int DownIndex,
    long ClickThrottleMs,
    MirLegacyClickSound ClickSound,
    bool RequiresOpaqueHit,
    bool VisibleForCommander,
    bool VisibleForMember);

public readonly record struct LegacyGuildEditWindowControlLayout(
    LegacyGuildEditWindowControl Control,
    int Left,
    int Top,
    int Width,
    int Height,
    int ImageIndex,
    int DownImageIndex,
    LegacyGuildWindowResourceLibrary ResourceLibrary);

public readonly record struct LegacyGuildEditSubmitResult(
    bool ShouldSend,
    string Payload,
    bool Truncated,
    string? TruncationMessage);

public static class LegacyGuildWindowRules
{
    public const int WindowLeft = 0;
    public const int WindowInitialTop = 0;
    public const int WindowOpenTop = -3;
    public const int WindowImageIndex = 180;

    public const int CloseButtonLeft = 584;
    public const int CloseButtonTop = 6;
    public const int CloseButtonImageIndex = 64;
    public const int HomeButtonLeft = 13;
    public const int HomeButtonTop = 411;
    public const int HomeButtonImageIndex = 198;
    public const int MemberListButtonLeft = 13;
    public const int MemberListButtonTop = 429;
    public const int MemberListButtonImageIndex = 200;
    public const int ChatButtonLeft = 94;
    public const int ChatButtonTop = 429;
    public const int ChatButtonImageIndex = 190;
    public const int AddMemberButtonLeft = 243;
    public const int AddMemberButtonTop = 411;
    public const int AddMemberButtonImageIndex = 182;
    public const int DeleteMemberButtonLeft = 243;
    public const int DeleteMemberButtonTop = 429;
    public const int DeleteMemberButtonImageIndex = 192;
    public const int EditNoticeButtonLeft = 325;
    public const int EditNoticeButtonTop = 411;
    public const int EditNoticeButtonImageIndex = 196;
    public const int EditGradeButtonLeft = 325;
    public const int EditGradeButtonTop = 429;
    public const int EditGradeButtonImageIndex = 194;
    public const int AllyButtonLeft = 407;
    public const int AllyButtonTop = 411;
    public const int AllyButtonImageIndex = 184;
    public const int BreakAllyButtonLeft = 407;
    public const int BreakAllyButtonTop = 429;
    public const int BreakAllyButtonImageIndex = 186;
    public const int WarButtonLeft = 529;
    public const int WarButtonTop = 411;
    public const int WarButtonImageIndex = 202;
    public const int CancelWarButtonLeft = 529;
    public const int CancelWarButtonTop = 429;
    public const int CancelWarButtonImageIndex = 188;
    public const int ScrollUpButtonLeft = 595;
    public const int ScrollUpButtonTop = 239;
    public const int ScrollUpButtonImageIndex = 373;
    public const int ScrollDownButtonLeft = 595;
    public const int ScrollDownButtonTop = 291;
    public const int ScrollDownButtonImageIndex = 372;

    public const int TitleTextLeft = 320;
    public const int TitleTextTop = 13;
    public const int BodyTextLeft = 24;
    public const int BodyTextTop = 41;
    public const int BodyLineHeight = 14;
    public const int BodyLineHitHeight = BodyLineHeight;
    public const int BodyTextSlotCharWidth = LegacyTextRenderingRules.TextWidthAPlainCharWidth;

    public const int EditWindowImageIndex = 204;
    public const int EditMemoLeft = 16;
    public const int EditMemoTop = 36;
    public const int EditMemoWidth = 571;
    public const int EditMemoHeight = 246;
    public const int EditHintLeft = 18;
    public const int EditHintTop = 291;
    public const int EditOkButtonLeft = 514;
    public const int EditOkButtonTop = 287;
    public const int EditOkButtonImageIndex = 361;
    public const int EditOkButtonDownImageIndex = 362;
    public const int EditCloseButtonLeft = CloseButtonLeft;
    public const int EditCloseButtonTop = CloseButtonTop;
    public const int EditCloseButtonImageIndex = CloseButtonImageIndex;
    public const int EditCloseButtonDownImageIndex = 65;
    public const int EditNoticePayloadLimit = 14000;
    public const int EditGradePayloadLimit = 15000;
    public const string EditNoticeHint = "[修改行会公告内容。]";
    public const string EditGradeHint = "[修改行会成员的等级和职位。 # 警告 : 不能增加行会成员/删除行会成员。]";
    public const string EditNoticeTruncationMessage = "公告内容超过限制大小，公告内容将被截短！";
    public const string EditGradeTruncationMessage = "内容超过限制大小，内容将被截短！";

    public const int VisibleLineCount = 26;
    public const int ScrollStep = 3;
    public const int ScrollDownThreshold = 12;
    public const long ButtonClickInvMs = MirLegacyButton.DefaultClickThrottleMs;
    public const MirLegacyClickSound ButtonClickSound = MirLegacyClickSound.Normal;

    public static MirLegacyClickSound GetButtonClickSound(LegacyGuildWindowButton button) =>
        button == LegacyGuildWindowButton.None ? MirLegacyClickSound.None : ButtonClickSound;

    public static bool HasLegacyClickHandler(LegacyGuildWindowButton button) =>
        button is not LegacyGuildWindowButton.None and not LegacyGuildWindowButton.War and not LegacyGuildWindowButton.CancelWar;

    public static LegacyGuildWindowRect GetWindowRect(int imageWidth, int imageHeight, int left = WindowLeft, int top = WindowOpenTop) =>
        new(left, top, Math.Max(0, imageWidth), Math.Max(0, imageHeight));

    public static bool TryGetButtonLayout(LegacyGuildWindowButton button, out LegacyGuildWindowButtonLayout layout)
    {
        layout = button switch
        {
            LegacyGuildWindowButton.Close => Common(button, CloseButtonLeft, CloseButtonTop, CloseButtonImageIndex),
            LegacyGuildWindowButton.Home => Common(button, HomeButtonLeft, HomeButtonTop, HomeButtonImageIndex),
            LegacyGuildWindowButton.MemberList => Common(button, MemberListButtonLeft, MemberListButtonTop, MemberListButtonImageIndex),
            LegacyGuildWindowButton.Chat => Common(button, ChatButtonLeft, ChatButtonTop, ChatButtonImageIndex),
            LegacyGuildWindowButton.ScrollUp => Common(button, ScrollUpButtonLeft, ScrollUpButtonTop, ScrollUpButtonImageIndex),
            LegacyGuildWindowButton.ScrollDown => Common(button, ScrollDownButtonLeft, ScrollDownButtonTop, ScrollDownButtonImageIndex),
            LegacyGuildWindowButton.AddMember => Commander(button, AddMemberButtonLeft, AddMemberButtonTop, AddMemberButtonImageIndex),
            LegacyGuildWindowButton.DeleteMember => Commander(button, DeleteMemberButtonLeft, DeleteMemberButtonTop, DeleteMemberButtonImageIndex),
            LegacyGuildWindowButton.EditNotice => Commander(button, EditNoticeButtonLeft, EditNoticeButtonTop, EditNoticeButtonImageIndex),
            LegacyGuildWindowButton.EditGrade => Commander(button, EditGradeButtonLeft, EditGradeButtonTop, EditGradeButtonImageIndex),
            LegacyGuildWindowButton.Ally => Commander(button, AllyButtonLeft, AllyButtonTop, AllyButtonImageIndex),
            LegacyGuildWindowButton.BreakAlly => Commander(button, BreakAllyButtonLeft, BreakAllyButtonTop, BreakAllyButtonImageIndex),
            LegacyGuildWindowButton.War => Commander(button, WarButtonLeft, WarButtonTop, WarButtonImageIndex),
            LegacyGuildWindowButton.CancelWar => Commander(button, CancelWarButtonLeft, CancelWarButtonTop, CancelWarButtonImageIndex),
            _ => default
        };

        return button is not LegacyGuildWindowButton.None;

        static LegacyGuildWindowButtonLayout Common(LegacyGuildWindowButton button, int left, int top, int imageIndex) =>
            new(button, left, top, imageIndex, LegacyGuildWindowResourceLibrary.WMain, true, true);

        static LegacyGuildWindowButtonLayout Commander(LegacyGuildWindowButton button, int left, int top, int imageIndex) =>
            new(button, left, top, imageIndex, LegacyGuildWindowResourceLibrary.WMain, true, false);
    }

    public static IReadOnlyList<LegacyGuildWindowButtonLayout> BuildButtonLayouts(bool commanderMode)
    {
        LegacyGuildWindowButton[] buttons =
        [
            LegacyGuildWindowButton.Close,
            LegacyGuildWindowButton.Home,
            LegacyGuildWindowButton.MemberList,
            LegacyGuildWindowButton.Chat,
            LegacyGuildWindowButton.ScrollUp,
            LegacyGuildWindowButton.ScrollDown,
            LegacyGuildWindowButton.AddMember,
            LegacyGuildWindowButton.DeleteMember,
            LegacyGuildWindowButton.EditNotice,
            LegacyGuildWindowButton.EditGrade,
            LegacyGuildWindowButton.Ally,
            LegacyGuildWindowButton.BreakAlly,
            LegacyGuildWindowButton.War,
            LegacyGuildWindowButton.CancelWar
        ];

        var layouts = new List<LegacyGuildWindowButtonLayout>(buttons.Length);
        foreach (LegacyGuildWindowButton button in buttons)
        {
            if (IsButtonVisible(button, commanderMode) && TryGetButtonLayout(button, out LegacyGuildWindowButtonLayout layout))
                layouts.Add(layout);
        }

        return layouts;
    }

    public static bool IsButtonVisible(LegacyGuildWindowButton button, bool commanderMode)
    {
        if (!TryGetButtonLayout(button, out LegacyGuildWindowButtonLayout layout))
            return false;

        return commanderMode ? layout.VisibleForCommander : layout.VisibleForMember;
    }

    public static LegacyGuildWindowButtonControlSpec BuildButtonControlSpec(LegacyGuildWindowButton button)
    {
        if (!TryGetButtonLayout(button, out LegacyGuildWindowButtonLayout layout))
            return default;

        return new LegacyGuildWindowButtonControlSpec(
            button,
            layout.ResourceLibrary,
            layout.ImageIndex,
            layout.ImageIndex,
            layout.ImageIndex,
            ButtonClickInvMs,
            GetButtonClickSound(button),
            RequiresOpaqueHit: true,
            layout.VisibleForCommander,
            layout.VisibleForMember);
    }

    public static bool TryGetEditWindowControlLayout(
        LegacyGuildEditWindowControl control,
        out LegacyGuildEditWindowControlLayout layout)
    {
        layout = control switch
        {
            LegacyGuildEditWindowControl.Memo => new(
                control,
                EditMemoLeft,
                EditMemoTop,
                EditMemoWidth,
                EditMemoHeight,
                ImageIndex: 0,
                DownImageIndex: 0,
                LegacyGuildWindowResourceLibrary.None),
            LegacyGuildEditWindowControl.Ok => new(
                control,
                EditOkButtonLeft,
                EditOkButtonTop,
                Width: 0,
                Height: 0,
                EditOkButtonImageIndex,
                EditOkButtonDownImageIndex,
                LegacyGuildWindowResourceLibrary.WMain),
            LegacyGuildEditWindowControl.Close => new(
                control,
                EditCloseButtonLeft,
                EditCloseButtonTop,
                Width: 0,
                Height: 0,
                EditCloseButtonImageIndex,
                EditCloseButtonDownImageIndex,
                LegacyGuildWindowResourceLibrary.WMain),
            _ => default
        };

        return control is not LegacyGuildEditWindowControl.None;
    }

    public static int GetEditButtonDrawImageIndex(LegacyGuildEditWindowControl control, bool downed)
    {
        if (!TryGetEditWindowControlLayout(control, out LegacyGuildEditWindowControlLayout layout))
            return -1;

        return downed && layout.DownImageIndex > 0 ? layout.DownImageIndex : layout.ImageIndex;
    }

    public static LegacyGuildEditSubmitResult BuildNoticeSubmit(LegacyGuildEditSubmitAction action, string? value)
    {
        if (action != LegacyGuildEditSubmitAction.Ok)
            return new LegacyGuildEditSubmitResult(false, string.Empty, false, null);

        string payload = BuildNoticePayload(value);
        bool truncated = payload.Length > EditNoticePayloadLimit;
        if (truncated)
            payload = payload[..EditNoticePayloadLimit];

        return new LegacyGuildEditSubmitResult(
            true,
            payload,
            truncated,
            truncated ? EditNoticeTruncationMessage : null);
    }

    public static LegacyGuildEditSubmitResult BuildGradeSubmit(LegacyGuildEditSubmitAction action, string? value)
    {
        if (action != LegacyGuildEditSubmitAction.Ok)
            return new LegacyGuildEditSubmitResult(false, string.Empty, false, null);

        string payload = BuildGradePayload(value);
        bool truncated = payload.Length > EditGradePayloadLimit;
        if (truncated)
            payload = payload[..EditGradePayloadLimit];

        return new LegacyGuildEditSubmitResult(
            true,
            payload,
            truncated,
            truncated ? EditGradeTruncationMessage : null);
    }

    public static string BuildNoticePayload(string? value)
    {
        string[] lines = NormalizeEditLines(value);
        var builder = new StringBuilder((value ?? string.Empty).Length + Math.Max(1, lines.Length) * 2);
        foreach (string line in lines)
        {
            builder.Append(line.Length == 0 ? " " : line);
            builder.Append('\r');
        }

        return builder.ToString();
    }

    public static string BuildGradePayload(string? value)
    {
        string[] lines = NormalizeEditLines(value);
        var builder = new StringBuilder((value ?? string.Empty).Length + Math.Max(1, lines.Length));
        foreach (string line in lines)
            builder.Append(line).Append('\r');

        return builder.ToString();
    }

    private static string[] NormalizeEditLines(string? value)
    {
        string normalized = (value ?? string.Empty).Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        return normalized.Split('\n');
    }

    public static int ApplyScrollUp(int top) =>
        Math.Max(0, Math.Max(0, top) - ScrollStep);

    public static int ApplyScrollDown(int top, int lineCount)
    {
        int safeTop = Math.Max(0, top);
        if (safeTop + ScrollDownThreshold < Math.Max(0, lineCount))
            safeTop += ScrollStep;

        return safeTop;
    }

    public static int ClampTopLineForDraw(int top) =>
        Math.Max(0, top);

    public static int GetVisibleLineCount(int top, int lineCount) =>
        Math.Min(VisibleLineCount, Math.Max(0, Math.Max(0, lineCount) - ClampTopLineForDraw(top)));

    public static bool TryGetVisibleDisplayLineIndex(int localX, int localY, int top, int lineCount, out int displayLineIndex, out int visibleLineIndex)
    {
        displayLineIndex = -1;
        visibleLineIndex = -1;

        if (localX < BodyTextLeft)
            return false;

        int row = (localY - BodyTextTop) / BodyLineHeight;
        if (localY < BodyTextTop || row < 0 || row >= VisibleLineCount)
            return false;

        int safeTop = ClampTopLineForDraw(top);
        int index = safeTop + row;
        if ((uint)index >= (uint)Math.Max(0, lineCount))
            return false;

        displayLineIndex = index;
        visibleLineIndex = row;
        return true;
    }

    public static bool TryHitMemberLine(
        int localX,
        int localY,
        int top,
        IReadOnlyList<MirGuildDisplayLine> lines,
        out LegacyGuildMemberHit hit)
    {
        hit = default;
        ArgumentNullException.ThrowIfNull(lines);

        if (!TryGetVisibleDisplayLineIndex(localX, localY, top, lines.Count, out int displayLineIndex, out int visibleLineIndex))
            return false;

        MirGuildDisplayLine line = lines[displayLineIndex];
        if (line.Members.Count <= 0)
            return false;

        int textX = localX - BodyTextLeft;
        if (textX < 0)
            return false;

        int charIndex = textX / Math.Max(1, BodyTextSlotCharWidth);
        for (int i = 0; i < line.Members.Count; i++)
        {
            MirGuildDisplayMemberEntry member = line.Members[i];
            int start = Math.Max(0, member.TextStart);
            int length = Math.Max(1, member.TextLength);
            if (charIndex < start || charIndex >= start + length)
                continue;

            hit = new LegacyGuildMemberHit(
                displayLineIndex,
                visibleLineIndex,
                i,
                member.Name,
                member.Rank,
                member.RankName);
            return true;
        }

        return false;
    }
}
