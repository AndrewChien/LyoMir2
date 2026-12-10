using MirClient.Core.LegacyUi;

namespace MirClient.Core.Systems;

public enum LegacyChatPanelControlId
{
    DBottom,
    DBChat,
    DEdChat,
    DBChatStatus,
    DBChatWin,
    DBChatRange,
    DBHideChat,
    DMBChat,
    DBChatPrev,
    DBChatNext,
    DBDBChatScroll
}

public enum LegacyChatPanelControlKind
{
    Window,
    Button,
    MoveButton,
    Edit
}

public readonly record struct LegacyChatPanelControlRect(
    int Left,
    int Top,
    int Width,
    int Height)
{
    public static LegacyChatPanelControlRect Empty => new(0, 0, 0, 0);
    public int Right => Left + Width;
    public int Bottom => Top + Height;
    public bool IsEmpty => Width <= 0 || Height <= 0;
}

public readonly record struct LegacyChatPanelControlSpec(
    LegacyChatPanelControlId Id,
    LegacyChatPanelControlKind Kind,
    LegacyChatPanelControlId? ParentId,
    int DfmLeft,
    int DfmTop,
    int DfmWidth,
    int DfmHeight,
    bool DfmVisible,
    bool InitialVisible,
    bool EnableFocus,
    bool DisableTransparent,
    bool RightClick,
    int Tag,
    int FaceIndex,
    MirLegacyClickSound ClickSound);

public static class LegacyChatPanelControlTreeRules
{
    public const int DesignBottomHeight = 251;
    public const int ChatEditDfmLeft = 22;
    public const int ChatEditDfmTop = 446;
    public const int ChatEditRuntimeLeft = LegacyChatInputEditRules.Left;
    public const int ChatEditRuntimeTopOffsetFromBottom = LegacyChatInputEditRules.TopOffsetFromBottom;
    public const int ChatEditRuntimeHeight = LegacyChatInputEditRules.Height;

    private static readonly LegacyChatPanelControlSpec[] DfmControls =
    [
        new(
            LegacyChatPanelControlId.DBottom,
            LegacyChatPanelControlKind.Window,
            ParentId: null,
            DfmLeft: 6,
            DfmTop: 369,
            DfmWidth: 390,
            DfmHeight: 101,
            DfmVisible: true,
            InitialVisible: true,
            EnableFocus: false,
            DisableTransparent: false,
            RightClick: false,
            Tag: 0,
            FaceIndex: 0,
            ClickSound: MirLegacyClickSound.None),
        new(
            LegacyChatPanelControlId.DBChat,
            LegacyChatPanelControlKind.Button,
            LegacyChatPanelControlId.DBottom,
            DfmLeft: 14,
            DfmTop: 444,
            DfmWidth: 216,
            DfmHeight: 24,
            DfmVisible: false,
            InitialVisible: LegacyChatPanelVisibilityRules.InitialChatPanelVisible,
            EnableFocus: false,
            DisableTransparent: false,
            RightClick: false,
            Tag: 0,
            FaceIndex: 0,
            ClickSound: MirLegacyClickSound.None),
        new(
            LegacyChatPanelControlId.DEdChat,
            LegacyChatPanelControlKind.Edit,
            LegacyChatPanelControlId.DBottom,
            ChatEditDfmLeft,
            ChatEditDfmTop,
            DfmWidth: 119,
            DfmHeight: 15,
            DfmVisible: false,
            InitialVisible: LegacyChatPanelVisibilityRules.InitialChatInputVisible,
            EnableFocus: true,
            DisableTransparent: false,
            RightClick: LegacyChatInputEditRules.RightClickEnabled,
            Tag: 0,
            FaceIndex: 0,
            ClickSound: MirLegacyClickSound.None),
        new(
            LegacyChatPanelControlId.DBChatStatus,
            LegacyChatPanelControlKind.Button,
            LegacyChatPanelControlId.DBChat,
            DfmLeft: 147,
            DfmTop: 446,
            DfmWidth: LegacyChatBoardVisualRules.ChatWindowButtonWidth,
            DfmHeight: LegacyChatBoardVisualRules.ChatWindowButtonHeight,
            DfmVisible: true,
            InitialVisible: true,
            EnableFocus: false,
            DisableTransparent: false,
            RightClick: false,
            Tag: 1,
            FaceIndex: 0,
            ClickSound: LegacyChatBoardVisualRules.ChatWindowButtonClickSound),
        new(
            LegacyChatPanelControlId.DBChatWin,
            LegacyChatPanelControlKind.Button,
            LegacyChatPanelControlId.DBChat,
            DfmLeft: 196,
            DfmTop: 448,
            DfmWidth: 27,
            DfmHeight: 17,
            DfmVisible: false,
            InitialVisible: false,
            EnableFocus: false,
            DisableTransparent: false,
            RightClick: false,
            Tag: 1,
            FaceIndex: 0,
            ClickSound: MirLegacyClickSound.None),
        new(
            LegacyChatPanelControlId.DBChatRange,
            LegacyChatPanelControlKind.Button,
            LegacyChatPanelControlId.DBChat,
            DfmLeft: 172,
            DfmTop: 447,
            DfmWidth: LegacyChatBoardVisualRules.ChatWindowButtonWidth,
            DfmHeight: LegacyChatBoardVisualRules.ChatWindowButtonHeight,
            DfmVisible: true,
            InitialVisible: true,
            EnableFocus: false,
            DisableTransparent: false,
            RightClick: false,
            Tag: 1,
            FaceIndex: 0,
            ClickSound: LegacyChatBoardVisualRules.ChatWindowButtonClickSound),
        new(
            LegacyChatPanelControlId.DBHideChat,
            LegacyChatPanelControlKind.Button,
            LegacyChatPanelControlId.DBChatWin,
            DfmLeft: LegacyBottomChatUtilityButtonRules.HideChatDfmLeft,
            DfmTop: LegacyBottomChatUtilityButtonRules.HideChatDfmTop,
            DfmWidth: LegacyBottomChatUtilityButtonRules.HideChatDfmWidth,
            DfmHeight: LegacyBottomChatUtilityButtonRules.HideChatDfmHeight,
            DfmVisible: true,
            InitialVisible: LegacyBottomChatUtilityButtonRules.HideChatDefaultVisible,
            EnableFocus: false,
            DisableTransparent: false,
            RightClick: false,
            Tag: 1,
            FaceIndex: 0,
            ClickSound: LegacyBottomChatUtilityButtonRules.ButtonClickSound),
        new(
            LegacyChatPanelControlId.DMBChat,
            LegacyChatPanelControlKind.MoveButton,
            LegacyChatPanelControlId.DBChatWin,
            DfmLeft: 241,
            DfmTop: 445,
            DfmWidth: 11,
            DfmHeight: 20,
            DfmVisible: true,
            InitialVisible: true,
            EnableFocus: false,
            DisableTransparent: false,
            RightClick: false,
            Tag: 0,
            FaceIndex: 0,
            ClickSound: MirLegacyClickSound.None),
        new(
            LegacyChatPanelControlId.DBChatPrev,
            LegacyChatPanelControlKind.Button,
            LegacyChatPanelControlId.DBottom,
            DfmLeft: 360,
            DfmTop: 476,
            DfmWidth: 12,
            DfmHeight: 12,
            DfmVisible: true,
            InitialVisible: true,
            EnableFocus: false,
            DisableTransparent: false,
            RightClick: false,
            Tag: 0,
            FaceIndex: LegacyChatBoardVisualRules.ScrollPrevImageIndex,
            ClickSound: LegacyChatBoardVisualRules.ChatScrollButtonClickSound),
        new(
            LegacyChatPanelControlId.DBChatNext,
            LegacyChatPanelControlKind.Button,
            LegacyChatPanelControlId.DBottom,
            DfmLeft: 360,
            DfmTop: 511,
            DfmWidth: 12,
            DfmHeight: 12,
            DfmVisible: true,
            InitialVisible: true,
            EnableFocus: false,
            DisableTransparent: false,
            RightClick: false,
            Tag: 0,
            FaceIndex: LegacyChatBoardVisualRules.ScrollNextImageIndex,
            ClickSound: LegacyChatBoardVisualRules.ChatScrollButtonClickSound),
        new(
            LegacyChatPanelControlId.DBDBChatScroll,
            LegacyChatPanelControlKind.MoveButton,
            LegacyChatPanelControlId.DBottom,
            DfmLeft: 372,
            DfmTop: 485,
            DfmWidth: 12,
            DfmHeight: 28,
            DfmVisible: true,
            InitialVisible: true,
            EnableFocus: false,
            DisableTransparent: false,
            RightClick: false,
            Tag: 0,
            FaceIndex: LegacyChatBoardVisualRules.ScrollThumbImageIndex,
            ClickSound: LegacyChatBoardVisualRules.ChatScrollButtonClickSound)
    ];

    public static IReadOnlyList<LegacyChatPanelControlSpec> GetDfmControlSpecs() => DfmControls;

    public static LegacyChatPanelControlSpec GetDfmControlSpec(LegacyChatPanelControlId id)
    {
        for (int i = 0; i < DfmControls.Length; i++)
        {
            if (DfmControls[i].Id == id)
                return DfmControls[i];
        }

        throw new ArgumentOutOfRangeException(nameof(id), id, null);
    }

    public static IReadOnlyList<LegacyChatPanelControlId> GetDfmChildOrder(LegacyChatPanelControlId parentId)
    {
        var result = new List<LegacyChatPanelControlId>();
        for (int i = 0; i < DfmControls.Length; i++)
        {
            if (DfmControls[i].ParentId == parentId)
                result.Add(DfmControls[i].Id);
        }

        return result;
    }

    public static LegacyChatPanelControlRect GetEditSurfaceRect(int screenWidth, int screenHeight)
    {
        int safeWidth = Math.Max(0, screenWidth);
        int left = ChatEditRuntimeLeft;
        if (left >= safeWidth)
            return LegacyChatPanelControlRect.Empty;

        int width = LegacyChatInputEditRules.GetWidth(safeWidth);
        if (width <= 0)
            width = Math.Max(0, safeWidth - left);
        if (left + width > safeWidth)
            width = Math.Max(0, safeWidth - left);

        return new LegacyChatPanelControlRect(
            left,
            Math.Max(0, Math.Max(0, screenHeight) - ChatEditRuntimeTopOffsetFromBottom),
            width,
            ChatEditRuntimeHeight);
    }

    public static LegacyChatPanelControlRect GetChatWindowButtonSurfaceRect(
        LegacyChatWindowButtonKind button,
        LegacyChatPanelControlRect editSurfaceRect)
    {
        if (editSurfaceRect.IsEmpty)
            return LegacyChatPanelControlRect.Empty;

        return button switch
        {
            LegacyChatWindowButtonKind.Status => new(
                editSurfaceRect.Left + LegacyChatBoardVisualRules.ChatStatusButtonOffsetX,
                editSurfaceRect.Top + LegacyChatBoardVisualRules.ChatStatusButtonOffsetY,
                LegacyChatBoardVisualRules.ChatWindowButtonWidth,
                LegacyChatBoardVisualRules.ChatWindowButtonHeight),
            LegacyChatWindowButtonKind.Range => new(
                editSurfaceRect.Left + LegacyChatBoardVisualRules.ChatRangeButtonOffsetX,
                editSurfaceRect.Top + LegacyChatBoardVisualRules.ChatRangeButtonOffsetY,
                LegacyChatBoardVisualRules.ChatWindowButtonWidth,
                LegacyChatBoardVisualRules.ChatWindowButtonHeight),
            _ => LegacyChatPanelControlRect.Empty
        };
    }
}
