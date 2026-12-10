using DrawingRectangle = System.Drawing.Rectangle;
using DrawingSize = System.Drawing.Size;
using System.Numerics;
using System.Text;
using System.Windows.Forms;
using MirClient.Assets.PackData;
using MirClient.Assets.Wil;
using MirClient.Core;
using MirClient.Core.LegacyUi;
using MirClient.Core.Systems;
using MirClient.Protocol;
using MirClient.Protocol.Startup;
using MirClient.Protocol.Text;
using MirClient.Rendering.Vulkan;

namespace MirClient;

internal partial class Main
{
    private enum LoginUiScreen
    {
        None = 0,
        Login = 1,
        ChangePassword = 2,
        Register = 3,
        UpdateAccount = 4,
        SelectServer = 5,
        SelectCharacter = 6,
        CreateCharacter = 7,
        RestoreDeletedCharacter = 8,
        OpeningDoor = 9
    }

    private const string LoginUiLegacyEnglishVersionSsNo = "650101-1455111";
    private static readonly bool LoginUiLegacyEnglishVersion = true;

    private enum UiModalButtons
    {
        Ok = 0,
        OkCancel = 1,
        YesNo = 2
    }

    private enum UiModalLayout
    {
        Default = 0,
        Classic0 = 1,
        Classic1 = 2,
        Classic2 = 3
    }

    private enum UiModalResult
    {
        Ok = 0,
        Cancel = 1,
        Yes = 2,
        No = 3
    }

    private enum UiTextPromptButtons
    {
        OkCancel = 0,
        OkCancelAbort = 1,
        Ok = 2,
        OkAbort = 3
    }

    private enum UiTextPromptLayout
    {
        Default = 0,
        LegacyDMessageClassic1 = 1,
        LegacyGuildEditNotice = 2
    }

    private enum UiTextPromptResult
    {
        Ok = 0,
        Cancel = 1,
        Abort = 2
    }

    private sealed class UiModal
    {
        public required string Title { get; init; }
        public required string Message { get; init; }
        public required UiModalButtons Buttons { get; init; }
        public UiModalLayout Layout { get; init; } = UiModalLayout.Default;
        public UiTextInput? FocusAfterClose { get; init; }
        public required Action<UiModalResult> OnResult { get; init; }
    }

    private sealed class UiTextPrompt
    {
        public required string Title { get; init; }
        public required string Prompt { get; init; }
        public required UiTextPromptButtons Buttons { get; init; }
        public UiTextPromptLayout Layout { get; init; } = UiTextPromptLayout.Default;
        public required UiTextInput Input { get; init; }
        public required Action<UiTextPromptResult, string> OnResult { get; init; }
    }

    private readonly record struct LegacyDMessageDialogLayout(
        int BackgroundImageIndex,
        int NominalWidth,
        int NominalHeight,
        int MessageX,
        int MessageY,
        int ButtonBaseX,
        int ButtonY);

    private readonly record struct LegacyDMessageButton(
        UiModalResult Result,
        int ImageIndex,
        DrawingRectangle Rect);

    private readonly record struct LegacyGuildMemoVisualLine(
        string Text,
        int StartIndex,
        int EndIndex);

    private sealed class UiTextInput
    {
        public UiTextInput(string label, bool password = false, bool multiline = false, int maxGbkBytes = 0, bool trimWhitespace = true, bool numberOnly = false)
        {
            Label = label;
            IsPassword = password;
            IsMultiline = multiline;
            MaxGbkBytes = maxGbkBytes;
            TrimWhitespace = trimWhitespace;
            IsNumberOnly = numberOnly;
        }

        public string Label { get; }
        public bool IsPassword { get; set; }
        public bool IsMultiline { get; set; }
        public int MaxGbkBytes { get; set; }
        public bool TrimWhitespace { get; set; }
        public bool IsNumberOnly { get; set; }

        public string Text { get; private set; } = string.Empty;
        public int CaretIndex { get; private set; }
        public int SelectionAnchorIndex { get; private set; } = -1;
        public bool HasSelection => SelectionAnchorIndex >= 0 && SelectionAnchorIndex != CaretIndex;
        public int SelectionStart => HasSelection ? Math.Min(SelectionAnchorIndex, CaretIndex) : CaretIndex;
        public int SelectionEnd => HasSelection ? Math.Max(SelectionAnchorIndex, CaretIndex) : CaretIndex;
        public int StartTextX { get; set; }

        public void Set(string? value)
        {
            Text = FilterInput(value ?? string.Empty);
            TrimToLimit();
            CaretIndex = Text.Length;
            SelectionAnchorIndex = -1;
            StartTextX = 0;
        }

        public void SetState(string? value, int caretIndex, int selectionAnchorIndex, int startTextX = 0)
        {
            Text = FilterInput(value ?? string.Empty);
            TrimToLimit();
            CaretIndex = Math.Clamp(caretIndex, 0, Text.Length);
            SelectionAnchorIndex = selectionAnchorIndex < 0 ? -1 : Math.Clamp(selectionAnchorIndex, 0, Text.Length);
            if (SelectionAnchorIndex == CaretIndex)
                SelectionAnchorIndex = -1;

            StartTextX = Math.Max(0, startTextX);
        }

        public void SetLegacyDMessageState(string? value, int caretByteIndex, int selectionAnchorByteIndex, int startTextX = 0)
        {
            Text = FilterInput(value ?? string.Empty);
            TrimToLimit();
            CaretIndex = LegacyDMessageTextRules.GetEditCharIndexFromByteIndex(Text, caretByteIndex);
            SelectionAnchorIndex = selectionAnchorByteIndex < 0
                ? -1
                : LegacyDMessageTextRules.GetEditCharIndexFromByteIndex(Text, selectionAnchorByteIndex);
            if (SelectionAnchorIndex == CaretIndex)
                SelectionAnchorIndex = -1;

            StartTextX = Math.Max(0, startTextX);
        }

        public void Clear()
        {
            Text = string.Empty;
            CaretIndex = 0;
            SelectionAnchorIndex = -1;
            StartTextX = 0;
        }

        public void Backspace()
        {
            if (DeleteSelection())
                return;

            if (Text.Length == 0 || CaretIndex <= 0)
                return;

            if (CaretIndex >= Environment.NewLine.Length &&
                Text.AsSpan(0, CaretIndex).EndsWith(Environment.NewLine.AsSpan(), StringComparison.Ordinal))
            {
                Text = Text.Remove(CaretIndex - Environment.NewLine.Length, Environment.NewLine.Length);
                CaretIndex -= Environment.NewLine.Length;
                return;
            }

            Text = Text.Remove(CaretIndex - 1, 1);
            CaretIndex--;
        }

        public void BackspaceLegacyDMessage()
        {
            if (DeleteSelection())
                return;

            int previous = LegacyDMessageTextRules.MoveEditCaretCharIndexByLegacyByte(Text, CaretIndex, -1);
            if (previous >= CaretIndex)
                return;

            Text = Text.Remove(previous, CaretIndex - previous);
            CaretIndex = previous;
        }

        public void DeleteForward()
        {
            if (DeleteSelection())
                return;

            if (Text.Length == 0 || CaretIndex >= Text.Length)
                return;

            if (CaretIndex <= Text.Length - Environment.NewLine.Length &&
                Text.AsSpan(CaretIndex).StartsWith(Environment.NewLine.AsSpan(), StringComparison.Ordinal))
            {
                Text = Text.Remove(CaretIndex, Environment.NewLine.Length);
                return;
            }

            Text = Text.Remove(CaretIndex, 1);
        }

        public void DeleteForwardLegacyDMessage()
        {
            if (DeleteSelection())
                return;

            int next = LegacyDMessageTextRules.MoveEditCaretCharIndexByLegacyByte(Text, CaretIndex, 1);
            if (next <= CaretIndex)
                return;

            Text = Text.Remove(CaretIndex, next - CaretIndex);
        }

        public void Append(string value)
        {
            if (string.IsNullOrEmpty(value))
                return;

            string filtered = FilterInput(value);
            if (filtered.Length == 0)
                return;

            if (MaxGbkBytes > 0)
            {
                filtered = LegacyDMessageTextRules.ClampEditInsertionToLegacyMaxBytes(
                    Text,
                    filtered,
                    SelectionStart,
                    SelectionEnd,
                    MaxGbkBytes);
                if (filtered.Length == 0)
                    return;
            }

            DeleteSelection();
            CaretIndex = Math.Clamp(CaretIndex, 0, Text.Length);
            Text = Text.Insert(CaretIndex, filtered);
            CaretIndex += filtered.Length;
            if (MaxGbkBytes <= 0)
                TrimToLimit();
        }

        public void MoveCaret(int delta, bool extendSelection = false) => SetCaretIndex(CaretIndex + delta, extendSelection);

        public void MoveCaretLegacyDMessage(int direction, bool extendSelection = false)
        {
            int next = LegacyDMessageTextRules.MoveEditCaretCharIndexByLegacyByte(Text, CaretIndex, direction);
            SetCaretIndex(next, extendSelection);
        }

        public void SetCaretIndex(int index, bool extendSelection = false)
        {
            int next = Math.Clamp(index, 0, Text.Length);
            if (extendSelection)
            {
                if (SelectionAnchorIndex < 0)
                    SelectionAnchorIndex = CaretIndex;
                CaretIndex = next;
                if (SelectionAnchorIndex == CaretIndex)
                    SelectionAnchorIndex = -1;
                return;
            }

            CaretIndex = next;
            SelectionAnchorIndex = -1;
        }

        public void SelectLegacyDMessageHomeEnd(int targetIndex)
        {
            int target = Math.Clamp(targetIndex, 0, Text.Length);
            if (target == CaretIndex)
            {
                SelectionAnchorIndex = -1;
                return;
            }

            SelectionAnchorIndex = target;
        }

        public void SelectAll()
        {
            if (Text.Length == 0)
            {
                SelectionAnchorIndex = -1;
                CaretIndex = 0;
                return;
            }

            SelectionAnchorIndex = 0;
            CaretIndex = Text.Length;
        }

        public string GetSelectedText()
        {
            if (!HasSelection)
                return string.Empty;

            int start = SelectionStart;
            return Text.Substring(start, SelectionEnd - start);
        }

        public string CutSelectedText()
        {
            string selected = GetSelectedText();
            if (selected.Length > 0)
                DeleteSelection();

            return selected;
        }

        public bool DeleteSelectedText() => DeleteSelection();

        public string GetDisplayText()
        {
            if (!IsPassword)
                return Text;

            return Text.Length == 0 ? string.Empty : new string('*', Text.Length);
        }

        public string GetDisplayTextBeforeCaret()
        {
            int caret = Math.Clamp(CaretIndex, 0, Text.Length);
            if (!IsPassword)
                return caret == 0 ? string.Empty : Text[..caret];

            return caret == 0 ? string.Empty : new string('*', caret);
        }

        public string GetTrimmed() => string.IsNullOrEmpty(Text) ? string.Empty : (TrimWhitespace ? Text.Trim() : Text);

        private string FilterInput(string value)
        {
            if (!IsNumberOnly || value.Length == 0)
                return value;

            StringBuilder sb = new(value.Length);
            foreach (char c in value)
            {
                if (LegacyDMessageTextRules.IsEditNumberOnlyAcceptedChar(c))
                    sb.Append(c);
            }

            return sb.ToString();
        }

        private void TrimToLimit()
        {
            if (MaxGbkBytes <= 0)
                return;

            string value = GetTrimmed();
            while (value.Length > 0 && GbkEncoding.Instance.GetByteCount(value) > MaxGbkBytes)
                value = value[..^1];
            Text = value;
            CaretIndex = Math.Clamp(CaretIndex, 0, Text.Length);
            if (SelectionAnchorIndex >= 0)
                SelectionAnchorIndex = Math.Clamp(SelectionAnchorIndex, 0, Text.Length);
            if (SelectionAnchorIndex == CaretIndex)
                SelectionAnchorIndex = -1;
        }

        private bool DeleteSelection()
        {
            if (!HasSelection)
                return false;

            int start = SelectionStart;
            int length = SelectionEnd - start;
            Text = Text.Remove(start, length);
            CaretIndex = start;
            SelectionAnchorIndex = -1;
            return true;
        }
    }

    private static bool TextPromptHasCancel(UiTextPromptButtons buttons) =>
        buttons is UiTextPromptButtons.OkCancel or UiTextPromptButtons.OkCancelAbort;

    private static bool TextPromptHasAbort(UiTextPromptButtons buttons) =>
        buttons is UiTextPromptButtons.OkCancelAbort or UiTextPromptButtons.OkAbort;

    private LoginUiScreen _loginUiScreen = LoginUiScreen.None;
    private UiModal? _loginUiModal;
    private UiTextPrompt? _uiTextPrompt;
    private bool _legacyDMessageHiddenChatImeTextBox;
    private DrawingRectangle? _loginUiModalRect;
    private bool _loginUiModalFrameRendered;
    private UiModalResult? _loginUiModalPressedResult;
    private UiModalResult? _loginUiModalDownResult;
    private UiModalResult? _loginUiModalThrottledResult;
    private bool _loginUiModalPointerCaptured;
    private bool _uiTextPromptFrameRendered;
    private DrawingRectangle? _uiTextPromptGuildMemoRect;
    private int _uiTextPromptGuildMemoTopLine;
    private DrawingRectangle? _uiTextPromptGuildOkRect;
    private DrawingRectangle? _uiTextPromptGuildCloseRect;
    private UiTextPromptResult? _uiTextPromptPressedResult;
    private UiTextPromptResult? _uiTextPromptDownResult;
    private UiTextPromptResult? _uiTextPromptThrottledResult;
    private bool _uiTextPromptPointerCaptured;
    private bool _uiTextPromptGuildMemoSelecting;
    private bool _uiTextPromptLegacyEditSelecting;
    private int _uiTextPromptEditContextMenuSelected = -1;
    private int _uiTextPromptEditContextMenuPressed = -1;
    private readonly bool[] _uiTextPromptEditContextMenuEnabled = new bool[LegacyDMessageTextRules.EditContextMenuItemCount];
    private long _loginUiDMessageOkClickInvMs;
    private long _loginUiDMessageYesClickInvMs;
    private long _loginUiDMessageCancelClickInvMs;
    private long _loginUiDMessageNoClickInvMs;

    private const long LegacyDMessageButtonClickThrottleMs = LegacyDMessageTextRules.ButtonClickThrottleMs;
    private const int LegacyGuildEditNoticeMemoLineHeight = LegacyGuildWindowRules.BodyLineHeight;
    private const int LegacyGuildEditNoticeMemoWheelLines = 3;
    private static readonly string[] LegacyTextPromptEditContextMenuCaptions =
    [
        " 剪切 (Ctrl+X) ",
        " 复制 (Ctrl+C) ",
        " 粘贴 (Ctrl+V) ",
        " 删除 (Delete) ",
        " 全选 (Ctrl+A) "
    ];

    private string _loginUiResourceRoot = string.Empty;
    private string? _loginUiChrSelPath;
    private string? _loginUiPrgusePath;
    private string? _loginUiPrguse3Path;
    private string? _loginUiOpUiPath;
    private string? _loginUiWMainPath;

    private bool _loginUiDoorCharactersReady;
    private bool _loginUiDoorPlayedSfx;

    private IReadOnlyList<MirLegacySelectCharacterSlotState> LoginUiCharSlots => _selectCharacterScene.Slots;
    private int _loginUiCreateSlotIndex;

    private readonly UiTextInput _uiLoginAccount = new("账号", maxGbkBytes: 10);
    private readonly UiTextInput _uiLoginPassword = new("密码", password: true, maxGbkBytes: 10, trimWhitespace: false);

    private readonly UiTextInput _uiChangePwdAccount = new("账号", maxGbkBytes: 10);
    private readonly UiTextInput _uiChangePwdOld = new("旧密码", password: true, maxGbkBytes: 10, trimWhitespace: false);
    private readonly UiTextInput _uiChangePwdNew = new("新密码", password: true, maxGbkBytes: 10, trimWhitespace: false);
    private readonly UiTextInput _uiChangePwdConfirm = new("确认新密码", password: true, maxGbkBytes: 10, trimWhitespace: false);

    private readonly UiTextInput _uiAccAccount = new("账号", maxGbkBytes: 10);
    private readonly UiTextInput _uiAccPassword = new("密码", password: true, maxGbkBytes: 10, trimWhitespace: false);
    private readonly UiTextInput _uiAccConfirm = new("确认密码", password: true, maxGbkBytes: 10, trimWhitespace: false);
    private readonly UiTextInput _uiAccUserName = new("用户名", maxGbkBytes: 20);
    private readonly UiTextInput _uiAccQuiz1 = new("密保问题1", maxGbkBytes: 20);
    private readonly UiTextInput _uiAccAnswer1 = new("答案1", maxGbkBytes: 12);
    private readonly UiTextInput _uiAccQuiz2 = new("密保问题2", maxGbkBytes: 20);
    private readonly UiTextInput _uiAccAnswer2 = new("答案2", maxGbkBytes: 12);
    private readonly UiTextInput _uiAccBirthDay = new("生日", maxGbkBytes: 10);
    private readonly UiTextInput _uiAccSsNo = new("身份证号", maxGbkBytes: 14);
    private readonly UiTextInput _uiAccPhone = new("电话", maxGbkBytes: 14);
    private readonly UiTextInput _uiAccEmail = new("邮箱", maxGbkBytes: 40);
    private readonly UiTextInput _uiAccMobilePhone = new("手机", maxGbkBytes: 13);

    private readonly UiTextInput _uiNewCharName = new("角色名", maxGbkBytes: Grobal2.ActorNameLen);
    private readonly ImeProxyTextBox _loginImeTextBox = new()
    {
        BorderStyle = BorderStyle.None,
        Multiline = false,
        TabStop = false,
        ShortcutsEnabled = true,
        MaxLength = Grobal2.ActorNameLen,
        BackColor = System.Drawing.Color.Black,
        ForeColor = System.Drawing.Color.Transparent,
        Enabled = false,
        Visible = false
    };
    private bool _loginImeSyncing;
    private byte _uiNewCharJob;
    private byte _uiNewCharSex;
    private byte _uiNewCharHair;

    private UiTextInput? _uiFocusedInput;
    private long _uiFocusStartMs;
    private readonly bool _loginInputDebugEnabled = ResolveLoginInputDebugEnabled();
    private MirLegacyHint? _loginUiLegacyEditContextMenuHint;
    private MirLegacyTextEdit? _loginUiLegacyEditContextMenuEdit;
    private UiTextInput? _loginUiLegacyEditContextMenuInput;
    private int _loginUiLegacyEditContextMenuSelected = -1;
    private readonly bool[] _loginUiLegacyEditContextMenuEnabled = new bool[LegacyDMessageTextRules.EditContextMenuItemCount];
    private MirLegacyUiManager? _uiTextPromptEditContextMenuManager;
    private MirLegacyUiControl? _uiTextPromptEditContextMenuRoot;
    private MirLegacyTextEdit? _uiTextPromptEditContextMenuEdit;
    private MirLegacyHint? _uiTextPromptEditContextMenuHint;
    private MirLegacyUiManager? _legacyGuildEditNoticeUiManager;
    private MirLegacyWindow? _legacyGuildEditNoticeWindow;
    private MirLegacyTextEdit? _legacyGuildEditNoticeMemoEdit;
    private MirLegacyButton? _legacyGuildEditNoticeOkButton;
    private MirLegacyButton? _legacyGuildEditNoticeCloseButton;

    private IReadOnlyList<ServerListItem> _uiServers = Array.Empty<ServerListItem>();
    private int _uiServerSelectedIndex;

    private IReadOnlyList<MirCharacterInfo> _uiCharacters = Array.Empty<MirCharacterInfo>();
    private int _uiCharacterSelectedIndex;

    private IReadOnlyList<MirDeletedCharacterInfo> _uiDeletedCharacters = Array.Empty<MirDeletedCharacterInfo>();
    private int _uiDeletedSelectedIndex;
    private long _uiDeletedCharactersQueryLastMs;
    private bool _loginUiSendLogin;
    private string _loginUiSubmittedAccount = string.Empty;
    private string _loginUiSubmittedPassword = string.Empty;

    private bool LoginUiVisible => _loginUiScreen != LoginUiScreen.None || _loginUiModal != null || _uiTextPrompt != null;

    private void AppendLoginInputDebug(string message)
    {
        if (_loginInputDebugEnabled)
        {
            string line = $"[login-input] {message}";
            AppendLog(line);
            Core.Diagnostics.MirErrorLog.Write(line);
        }
    }

    private static bool ResolveLoginInputDebugEnabled()
    {
        string? envValue = Environment.GetEnvironmentVariable("MIRCLIENT_LOGIN_INPUT_DEBUG");
        if (!string.IsNullOrWhiteSpace(envValue) && TryParseIniBoolValue(envValue, out bool envEnabled))
            return envEnabled;

        string lscfgPath = GetLegacySetupIniPath();
        if (TryReadIniBool(lscfgPath, "Setup", "MIRCLIENT_LOGIN_INPUT_DEBUG", out bool setupEnabled))
            return setupEnabled;

        return TryReadIniBoolAnySection(lscfgPath, "MIRCLIENT_LOGIN_INPUT_DEBUG", out bool enabled) && enabled;
    }

    private void FocusRenderControlForLoginInput(string reason)
    {
        bool focusResult = false;
        try { ActiveControl = _renderControl; } catch { /* ignore */ }
        try { _renderControl.Select(); } catch { /* ignore */ }
        try { focusResult = _renderControl.Focus(); } catch { /* ignore */ }
        AppendLoginInputDebug($"FocusRenderControl reason={reason} result={focusResult} active={ActiveControl?.GetType().Name ?? "<none>"} renderFocused={_renderControl.Focused} renderContainsFocus={_renderControl.ContainsFocus} renderCanFocus={_renderControl.CanFocus}");
    }

    private bool LoginUiLegacyEditContextMenuVisible =>
        _loginUiLegacyEditContextMenuHint?.Visible == true &&
        _loginUiLegacyEditContextMenuEdit != null &&
        _loginUiLegacyEditContextMenuInput != null;

    private void ClearLoginUiLegacyEditContextMenu()
    {
        _loginUiLegacyEditContextMenuEdit = null;
        _loginUiLegacyEditContextMenuInput = null;
        _loginUiLegacyEditContextMenuSelected = -1;
        if (_loginUiLegacyEditContextMenuHint != null)
        {
            _loginUiLegacyEditContextMenuHint.Visible = false;
            _loginUiLegacyEditContextMenuHint.ItemSelected = -1;
        }
    }

    private void MarkLoginUiSendLogin(string account, string password)
    {
        _loginUiSendLogin = true;
        _loginUiSubmittedAccount = account;
        _loginUiSubmittedPassword = password;

        _uiLoginAccount.Clear();
        _uiLoginPassword.Clear();
        if (_classicLoginAccountEdit != null)
            _classicLoginAccountEdit.Text = string.Empty;
        if (_classicLoginPasswordEdit != null)
            _classicLoginPasswordEdit.Text = string.Empty;
        ClearLoginUiLegacyEditContextMenu();
    }

    private void ResetLoginUiSendLogin()
    {
        _loginUiSendLogin = false;
        _loginUiSubmittedAccount = string.Empty;
        _loginUiSubmittedPassword = string.Empty;
    }

    private bool TryConsumeLoginUiSubmittedCredentials(out string account, out string password)
    {
        account = _loginUiSubmittedAccount;
        password = _loginUiSubmittedPassword;
        _loginUiSubmittedAccount = string.Empty;
        _loginUiSubmittedPassword = string.Empty;

        return _loginUiSendLogin &&
               !string.IsNullOrWhiteSpace(account) &&
               !string.IsNullOrEmpty(password);
    }

    private void ShowLoginUiLegacyEditContextMenu(MirLegacyTextEdit edit, UiTextInput input, Vector2 logical, bool fromRightMouseUp)
    {
        if (_loginUiScreen == LoginUiScreen.None ||
            !LegacyDMessageTextRules.ShouldShowEditContextMenu(input.IsNumberOnly))
        {
            ClearLoginUiLegacyEditContextMenu();
            return;
        }

        MirLegacyUiManager? manager = GetClassicLoginUiManagerForScreen(_loginUiScreen);
        if (manager != null &&
            (manager.MouseCaptureControl != null || manager.FocusedControl != null))
        {
            if (!ReferenceEquals(manager.MouseCaptureControl, edit) &&
                !ReferenceEquals(manager.FocusedControl, edit))
            {
                manager.SetFocus(edit);
            }
        }

        MirLegacyHint hint = EnsureLoginUiLegacyEditContextMenuHint(edit, input);

        bool hasSelection = edit.HasSelection;
        bool hasText = edit.Text.Length > 0;
        bool hasClipboardText = TryGetClipboardText(out string clipboardText) && clipboardText.Length > 0;

        for (int i = 0; i < _loginUiLegacyEditContextMenuEnabled.Length; i++)
        {
            _loginUiLegacyEditContextMenuEnabled[i] =
                LegacyDMessageTextRules.TryGetEditContextCommand(i, out LegacyDMessageEditContextCommand command) &&
                LegacyDMessageTextRules.IsEditContextCommandEnabled(
                    command,
                    hasSelection,
                    hasText,
                    hasClipboardText);
        }

        int menuWidth = LegacyDMessageTextRules.EditContextMenuWidth;
        int menuHeight = LegacyDMessageTextRules.EditContextMenuHeight;
        DrawingSize viewSize = GetLoginUiLogicalSizeFallback();
        int x = Math.Clamp((int)MathF.Floor(logical.X), 0, Math.Max(0, viewSize.Width - menuWidth));
        int y = (int)MathF.Floor(logical.Y) - menuHeight;
        if (fromRightMouseUp && y < 0)
            y = (int)MathF.Floor(logical.Y);
        y = Math.Clamp(y, 0, Math.Max(0, viewSize.Height - menuHeight));

        _loginUiLegacyEditContextMenuEdit = edit;
        _loginUiLegacyEditContextMenuInput = input;
        _loginUiLegacyEditContextMenuSelected = GetLoginUiLegacyEditContextMenuItemIndex(logical);
        int editSurfaceX = edit.SurfaceX(edit.Left);
        int editSurfaceY = edit.SurfaceY(edit.Top);
        hint.Left = x - editSurfaceX;
        hint.Top = y - editSurfaceY;
        hint.Width = menuWidth;
        hint.Height = menuHeight;
        hint.ParentControl = edit;
        if (hint.Parent != null && !ReferenceEquals(hint.Parent, edit))
            hint.Parent.RemoveChild(hint);
        edit.AddChild(hint);
        hint.SetItems(CreateLoginUiLegacyContextMenuItems());
        hint.ItemSelected = _loginUiLegacyEditContextMenuSelected;
        hint.Visible = true;
    }

    private MirLegacyHint EnsureLoginUiLegacyEditContextMenuHint(MirLegacyTextEdit edit, UiTextInput input)
    {
        if (_loginUiLegacyEditContextMenuHint != null &&
            ReferenceEquals(_loginUiLegacyEditContextMenuEdit, edit) &&
            ReferenceEquals(_loginUiLegacyEditContextMenuInput, input))
            return _loginUiLegacyEditContextMenuHint;

        _loginUiLegacyEditContextMenuHint = new MirLegacyHint(0, 0, LegacyDMessageTextRules.EditContextMenuWidth, LegacyDMessageTextRules.EditContextMenuHeight)
        {
            Visible = false,
            EnableFocus = true,
            Tag = 1,
            RightClick = true,
            ParentControl = edit,
            SelectionColor = LegacyDMessageTextRules.EditSelectionRgb,
            LineSpace2 = LegacyDMessageTextRules.EditContextMenuLineSpace,
            FontHeight = LegacyDMessageTextRules.EditContextMenuFontHeight,
            SelectionInsetX = LegacyDMessageTextRules.EditContextMenuSelectionInsetX,
            SelectionOffsetY = LegacyDMessageTextRules.EditContextMenuSelectionOffsetY,
            SelectionExtraHeight = LegacyDMessageTextRules.EditContextMenuSelectionExtraHeight
        };
        _loginUiLegacyEditContextMenuHint.SetItems(CreateLoginUiLegacyContextMenuItems());
        _loginUiLegacyEditContextMenuHint.ChangeSelected += (_, args) =>
        {
            _loginUiLegacyEditContextMenuSelected = args.SelectedIndex;
            if (args.SelectedIndex < 0)
                return;

            ApplyLoginUiLegacyEditContextMenuSelection(args.SelectedIndex);
        };

        return _loginUiLegacyEditContextMenuHint;
    }

    private IEnumerable<MirLegacyListItem> CreateLoginUiLegacyContextMenuItems()
    {
        int count = Math.Min(LegacyDMessageTextRules.EditContextMenuItemCount, LegacyTextPromptEditContextMenuCaptions.Length);
        for (int i = 0; i < count; i++)
        {
            bool enabled = i < _loginUiLegacyEditContextMenuEnabled.Length && _loginUiLegacyEditContextMenuEnabled[i];
            yield return new MirLegacyListItem(LegacyTextPromptEditContextMenuCaptions[i], disabled: !enabled);
        }
    }

    private int GetLoginUiLegacyEditContextMenuItemIndex(Vector2 logical)
    {
        if (_loginUiLegacyEditContextMenuHint is not { } hint)
            return -1;

        DrawingRectangle rect = new(hint.SurfaceX(hint.Left), hint.SurfaceY(hint.Top), hint.Width, hint.Height);
        if (!RectContains(rect, logical))
            return -1;

        return LegacyDMessageTextRules.GetEditContextMenuItemIndex(rect.Top, (int)MathF.Floor(logical.Y));
    }

    private void ApplyLoginUiLegacyEditContextMenuSelection(int selectedIndex)
    {
        if (_loginUiLegacyEditContextMenuInput == null || _loginUiLegacyEditContextMenuEdit == null)
            return;

        if (selectedIndex < 0 || selectedIndex >= _loginUiLegacyEditContextMenuEnabled.Length || !_loginUiLegacyEditContextMenuEnabled[selectedIndex])
            return;

        if (!LegacyDMessageTextRules.TryGetEditContextCommand(selectedIndex, out LegacyDMessageEditContextCommand command))
            return;

        UiTextInput input = _loginUiLegacyEditContextMenuInput;
        MirLegacyTextEdit edit = _loginUiLegacyEditContextMenuEdit;
        int selectionStart = Math.Min(edit.SelectionStart, edit.SelectionEnd);
        int selectionLength = edit.HasSelection ? Math.Abs(edit.SelectionEnd - edit.SelectionStart) : 0;
        string clipboardText = command == LegacyDMessageEditContextCommand.Paste ? TryGetLegacyClipboardText() : string.Empty;
        LegacyChatInputEditCommandResult result = LegacyChatInputEditRules.ApplyContextCommand(
            edit.Text,
            selectionStart,
            selectionLength,
            command,
            clipboardText,
            input.IsPassword,
            edit.MaxLength > 0 ? edit.MaxLength : LegacyChatInputEditRules.MaxLengthBytes);

        if (!result.Handled)
            return;

        if (result.ShouldSetClipboard)
            TrySetLegacyClipboardText(result.ClipboardText);

        edit.Text = result.Text;
        int resultSelectionStart = Math.Clamp(result.SelectionStart, 0, result.Text.Length);
        int resultSelectionEnd = Math.Clamp(
            result.SelectionStart + result.SelectionLength,
            resultSelectionStart,
            result.Text.Length);
        int resultSelectionStartByte = LegacyDMessageTextRules.GetEditByteIndexFromCharIndex(result.Text, resultSelectionStart);
        int resultSelectionEndByte = LegacyDMessageTextRules.GetEditByteIndexFromCharIndex(result.Text, resultSelectionEnd);
        edit.RestoreCaretAndSelection(
            resultSelectionEndByte,
            resultSelectionStartByte,
            Math.Max(0, resultSelectionEndByte - resultSelectionStartByte));

        if (ReferenceEquals(edit, _classicLoginAccountEdit))
            NormalizeClassicLoginAccountText();

        int selectionAnchor = result.SelectionLength > 0 ? resultSelectionStartByte : -1;
        input.SetLegacyDMessageState(edit.Text, resultSelectionEndByte, selectionAnchor, edit.StartTextX);

        _uiFocusedInput = input;
        _uiFocusStartMs = Environment.TickCount64;
        SyncActiveClassicLegacyFocusFromUi();
    }

    private void ShowLoginUi(LoginUiScreen screen)
    {
        DeactivateLoginImeProxy(flush: true);
        _loginUiScreen = screen;
        _loginUiModal = null;
        _uiTextPrompt = null;
        _loginUiModalFrameRendered = false;
        _loginUiModalPressedResult = null;
        _loginUiModalDownResult = null;
        _loginUiModalThrottledResult = null;
        _uiTextPromptDownResult = null;
        ClearLoginUiLegacyEditContextMenu();
        ReleaseLoginUiModalPointerCapture();
        ReleaseTextPromptPointerCapture();
        ResetClassicLoginLegacyUi();
        if (screen == LoginUiScreen.Login)
            ResetLoginUiSendLogin();

        if (screen == LoginUiScreen.SelectCharacter)
            InitializeLoginUiCharacterSlots();

        _uiFocusStartMs = Environment.TickCount64;
        _uiFocusedInput = GetDefaultFocusForScreen(screen);

        UpdateLoginUiBgm();

        FocusRenderControlForLoginInput("ShowLoginUi");
        UpdateLoginImeProxyState(focusRequested: true);
        AppendLoginInputDebug($"ShowLoginUi screen={_loginUiScreen} focused={_uiFocusedInput?.Label ?? "<none>"} renderFocused={_renderControl.Focused} renderCanFocus={_renderControl.CanFocus}");
    }

    private void HideLoginUi()
    {
        DeactivateLoginImeProxy(flush: true);
        LoginUiScreen closingScreen = _loginUiScreen;
        _loginUiModal = null;
        _uiTextPrompt = null;
        _uiTextPromptFrameRendered = false;
        _uiTextPromptGuildMemoRect = null;
        _uiTextPromptGuildMemoTopLine = 0;
        _uiTextPromptGuildOkRect = null;
        _uiTextPromptGuildCloseRect = null;
        _loginUiModalFrameRendered = false;
        _loginUiModalPressedResult = null;
        _loginUiModalDownResult = null;
        _loginUiModalThrottledResult = null;
        _uiTextPromptPressedResult = null;
        _uiTextPromptDownResult = null;
        _uiTextPromptThrottledResult = null;
        ClearLoginUiLegacyEditContextMenu();
        ReleaseLoginUiModalPointerCapture();
        ReleaseTextPromptPointerCapture();
        _loginUiScreen = LoginUiScreen.None;
        _uiFocusedInput = null;
        ResetClassicLoginLegacyUi();
        ApplyLegacySceneMusicDecision(ResolveLoginUiCloseMusic(closingScreen));
    }

    private bool ShouldActivateLoginImeProxy() =>
        LoginUiVisible &&
        _loginUiScreen == LoginUiScreen.CreateCharacter &&
        _loginUiModal == null &&
        _uiTextPrompt == null &&
        ReferenceEquals(_uiFocusedInput, _uiNewCharName) &&
        _classicCreateCharacterNameEdit != null &&
        !IsDisposed &&
        !Disposing;

    private bool IsLoginImeProxyFocused() =>
        ShouldActivateLoginImeProxy() &&
        _loginImeTextBox.Enabled &&
        _loginImeTextBox.Focused;

    private bool IsLoginImeProxyMessageTarget(Message message) =>
        ShouldActivateLoginImeProxy() &&
        _loginImeTextBox.Enabled &&
        _loginImeTextBox.IsHandleCreated &&
        message.HWnd == _loginImeTextBox.Handle;

    private void UpdateLoginImeProxyState(bool focusRequested)
    {
        if (!ShouldActivateLoginImeProxy())
        {
            DeactivateLoginImeProxy(flush: true);
            return;
        }

        bool wasEnabled = _loginImeTextBox.Enabled;
        if (!wasEnabled || focusRequested)
            SyncLoginImeProxyFromCreateCharacterEdit();

        try
        {
            _loginImeTextBox.Enabled = true;
            _loginImeTextBox.Visible = true;
            UpdateLoginImeProxyBounds();
            _loginImeTextBox.BringToFront();
            if (!wasEnabled || focusRequested)
            {
                ActiveControl = _loginImeTextBox;
                _loginImeTextBox.Focus();
            }
        }
        catch
        {
            // 登录界面关闭期间 WinForms 句柄可能已开始释放。
        }
    }

    private void DeactivateLoginImeProxy(bool flush)
    {
        if (flush)
            FlushLoginImeProxyToCreateCharacterEdit(LegacyChatImeProxySyncReason.FocusLost);

        try
        {
            _loginImeSyncing = true;
            _loginImeTextBox.Enabled = false;
            _loginImeTextBox.Visible = false;
        }
        catch
        {
            // 登录界面关闭期间 WinForms 句柄可能已开始释放。
        }
        finally
        {
            _loginImeSyncing = false;
        }
    }

    private void UpdateLoginImeProxyBounds()
    {
        if (_classicCreateCharacterNameEdit == null || !_loginImeTextBox.Enabled)
            return;

        float scaleX = _lastViewScale.X > 0 ? _lastViewScale.X : 1f;
        float scaleY = _lastViewScale.Y > 0 ? _lastViewScale.Y : 1f;
        int logicalX = _classicCreateCharacterNameEdit.SurfaceX(_classicCreateCharacterNameEdit.Left);
        int logicalY = _classicCreateCharacterNameEdit.SurfaceY(_classicCreateCharacterNameEdit.Top) +
                       _classicCreateCharacterNameEdit.Height;
        int x = (int)MathF.Round(logicalX * scaleX + _lastViewOffset.X);
        int y = (int)MathF.Round(logicalY * scaleY + _lastViewOffset.Y);
        _loginImeTextBox.SetBounds(x, y, 1, 1);
    }

    private void SyncLoginImeProxyFromCreateCharacterEdit()
    {
        MirLegacyTextEdit? edit = _classicCreateCharacterNameEdit;
        if (edit == null || _loginImeSyncing)
            return;

        try
        {
            _loginImeSyncing = true;
            int selectionStartByte = edit.HasSelection
                ? Math.Min(edit.SelectionStart, edit.SelectionEnd)
                : edit.CaretBytePosition;
            int selectionEndByte = edit.HasSelection
                ? Math.Max(edit.SelectionStart, edit.SelectionEnd)
                : edit.CaretBytePosition;
            int selectionStartChar = LegacyDMessageTextRules.GetEditCharIndexFromByteIndex(edit.Text, selectionStartByte);
            int selectionEndChar = LegacyDMessageTextRules.GetEditCharIndexFromByteIndex(edit.Text, selectionEndByte);

            _uiNewCharName.SetState(
                edit.Text,
                selectionEndChar,
                selectionEndChar > selectionStartChar ? selectionStartChar : -1,
                edit.StartTextX);
            if (!string.Equals(_loginImeTextBox.Text, _uiNewCharName.Text, StringComparison.Ordinal))
                _loginImeTextBox.Text = _uiNewCharName.Text;

            int start = Math.Clamp(selectionStartChar, 0, _loginImeTextBox.TextLength);
            int length = Math.Clamp(selectionEndChar - selectionStartChar, 0, _loginImeTextBox.TextLength - start);
            _loginImeTextBox.SelectionStart = start;
            _loginImeTextBox.SelectionLength = length;
        }
        finally
        {
            _loginImeSyncing = false;
        }
    }

    private void QueueLoginImeProxyFlush(LegacyChatImeProxySyncReason reason)
    {
        if (!_loginImeTextBox.Enabled || _loginImeSyncing || IsDisposed || Disposing)
            return;

        void Flush() => FlushLoginImeProxyToCreateCharacterEdit(reason);
        try { BeginInvoke((Action)Flush); }
        catch { Flush(); }
    }

    private void FlushLoginImeProxyToCreateCharacterEdit(LegacyChatImeProxySyncReason reason)
    {
        if (!_loginImeTextBox.Enabled || _loginImeSyncing || IsDisposed || Disposing)
            return;

        LegacyChatImeProxySyncState state = LegacyChatImeProxySyncRules.ResolveProxyState(
            _loginImeTextBox.Text,
            _loginImeTextBox.SelectionStart,
            _loginImeTextBox.SelectionLength);

        try
        {
            _loginImeSyncing = true;
            int requestedCaret = state.SelectionStartChar + state.SelectionLengthChar;
            int requestedAnchor = state.SelectionLengthChar > 0 ? state.SelectionStartChar : -1;
            _uiNewCharName.SetState(state.Text, requestedCaret, requestedAnchor);

            int selectionStart = _uiNewCharName.HasSelection
                ? _uiNewCharName.SelectionStart
                : _uiNewCharName.CaretIndex;
            int selectionLength = _uiNewCharName.HasSelection
                ? _uiNewCharName.SelectionEnd - _uiNewCharName.SelectionStart
                : 0;
            LegacyChatImeProxySyncState appliedState = LegacyChatImeProxySyncRules.ResolveProxyState(
                _uiNewCharName.Text,
                selectionStart,
                selectionLength);

            if (_classicCreateCharacterNameEdit != null)
            {
                if (!string.Equals(_classicCreateCharacterNameEdit.Text, appliedState.Text, StringComparison.Ordinal))
                    _classicCreateCharacterNameEdit.Text = appliedState.Text;

                _classicCreateCharacterNameEdit.RestoreCaretAndSelection(
                    appliedState.CaretBytePosition,
                    appliedState.SelectionStartByte,
                    appliedState.SelectionLengthByte);
                _uiNewCharName.SetLegacyDMessageState(
                    appliedState.Text,
                    appliedState.CaretBytePosition,
                    appliedState.SelectionLengthByte > 0 ? appliedState.SelectionStartByte : -1,
                    _classicCreateCharacterNameEdit.StartTextX);

                if (LegacyChatImeProxySyncRules.ShouldRefocusLegacyEditAfterFlush(reason))
                    _classicCreateCharacterLegacyUiManager?.SetFocus(_classicCreateCharacterNameEdit);
            }

            if (!string.Equals(_loginImeTextBox.Text, appliedState.Text, StringComparison.Ordinal))
                _loginImeTextBox.Text = appliedState.Text;
            int proxyStart = Math.Clamp(appliedState.SelectionStartChar, 0, _loginImeTextBox.TextLength);
            int proxyLength = Math.Clamp(appliedState.SelectionLengthChar, 0, _loginImeTextBox.TextLength - proxyStart);
            _loginImeTextBox.SelectionStart = proxyStart;
            _loginImeTextBox.SelectionLength = proxyLength;
        }
        finally
        {
            _loginImeSyncing = false;
        }

        _uiFocusStartMs = Environment.TickCount64;
        UpdateLoginImeProxyBounds();
    }

    private void UpdateLoginUiBgm()
    {
        if (_session.Stage is MirSessionStage.RunGate or MirSessionStage.InGame)
            return;

        LegacySceneMusicDecision decision = _loginUiScreen switch
        {
            LoginUiScreen.SelectCharacter or LoginUiScreen.CreateCharacter or LoginUiScreen.RestoreDeletedCharacter =>
                LegacySceneMusicRules.ResolveSelectBgm(),
            _ => LegacySceneMusicRules.ResolveIntroBgm()
        };

        ApplyLegacySceneMusicDecision(decision);
    }

    private static LegacySceneMusicDecision ResolveLoginUiCloseMusic(LoginUiScreen screen) =>
        screen is LoginUiScreen.SelectCharacter or
            LoginUiScreen.CreateCharacter or
            LoginUiScreen.RestoreDeletedCharacter
            ? LegacySceneMusicRules.ResolveSelectSceneClose()
            : LegacySceneMusicRules.ResolveIntroSceneClose();

    private void InitializeLoginUiCharacterSlots()
    {
        _selectCharacterScene.InitializeSlots();
        IReadOnlyList<MirLegacySelectCharacterSlotState> slots = LoginUiCharSlots;
        int selectedIndex = Math.Clamp(_uiCharacterSelectedIndex, 0, Math.Max(0, Math.Min(1, slots.Count - 1)));

        if (slots[selectedIndex].Valid)
        {
            string name = slots[selectedIndex].Name.Trim();
            if (!string.IsNullOrWhiteSpace(name))
                SelectCharacterForLoginFlow(name);
        }
    }

    private void BeginLoginUiDoorOpening()
    {
        _loginScene.BeginDoorOpening(Environment.TickCount64);
        _loginUiDoorCharactersReady = true;
        _loginUiDoorPlayedSfx = false;
        ShowLoginUi(LoginUiScreen.OpeningDoor);
    }

    private void MarkLoginUiDoorCharactersReady()
    {
        _loginUiDoorCharactersReady = true;
    }

    private void TickLoginUiDoorOpening(long nowTimestamp, long nowMs)
    {
        if (_loginUiScreen == LoginUiScreen.OpeningDoor)
            _loginScene.Tick(nowTimestamp, nowMs);
    }

    private void TickLoginUiSelectCharacter(long nowTimestamp, long nowMs)
    {
        if (_loginUiScreen is LoginUiScreen.SelectCharacter or
            LoginUiScreen.CreateCharacter or
            LoginUiScreen.RestoreDeletedCharacter)
        {
            _selectCharacterScene.Tick(nowTimestamp, nowMs);
            if (_loginUiScreen == LoginUiScreen.SelectCharacter &&
                _selectCharacterScene.TryConsumeAutoReloginStartRequest())
            {
                BeginLoginUiPrimaryAction();
            }
        }
    }

    private bool TryEnsureLoginUiArchives()
    {
        string resourceRoot = GetResourceRootDir();
        if (string.Equals(resourceRoot, _loginUiResourceRoot, StringComparison.OrdinalIgnoreCase) &&
            _loginUiChrSelPath != null &&
            _loginUiPrgusePath != null &&
            _loginUiPrguse3Path != null)
        {
            return true;
        }

        _loginUiResourceRoot = resourceRoot;
        _loginUiChrSelPath = null;
        _loginUiPrgusePath = null;
        _loginUiPrguse3Path = null;
        _loginUiOpUiPath = null;
        _loginUiWMainPath = null;

        string dataDir = Path.Combine(resourceRoot, "Data");
        if (!Directory.Exists(dataDir))
            return false;

        _loginUiChrSelPath = TryResolveArchiveFilePath(dataDir, "ChrSel");
        _loginUiPrgusePath = TryResolveArchiveFilePath(dataDir, "Prguse");
        _loginUiPrguse3Path = TryResolveArchiveFilePath(dataDir, "Prguse3");
        _loginUiOpUiPath = TryResolveArchiveFilePath(dataDir, "NewopUI");
        _loginUiWMainPath = TryResolveArchiveFilePath(dataDir, "WMain");

        return _loginUiChrSelPath != null && _loginUiPrgusePath != null && _loginUiPrguse3Path != null;
    }

    private string? TryEnsureLegacyDMessageWMainPath()
    {
        string resourceRoot = GetResourceRootDir();
        if (!string.Equals(resourceRoot, _loginUiResourceRoot, StringComparison.OrdinalIgnoreCase))
        {
            _loginUiResourceRoot = resourceRoot;
            _loginUiChrSelPath = null;
            _loginUiPrgusePath = null;
            _loginUiPrguse3Path = null;
            _loginUiOpUiPath = null;
            _loginUiWMainPath = null;
        }

        if (!string.IsNullOrWhiteSpace(_loginUiWMainPath))
            return _loginUiWMainPath;

        string dataDir = Path.Combine(resourceRoot, "Data");
        if (!Directory.Exists(dataDir))
            return null;

        _loginUiWMainPath = TryResolveArchiveFilePath(dataDir, "WMain");
        return _loginUiWMainPath;
    }

    private UiTextInput? GetDefaultFocusForScreen(LoginUiScreen screen) =>
        screen switch
        {
            LoginUiScreen.Login => string.IsNullOrWhiteSpace(_uiLoginAccount.Text) ? _uiLoginAccount : _uiLoginPassword,
            LoginUiScreen.ChangePassword => _uiChangePwdAccount,
            LoginUiScreen.Register => _uiAccAccount,
            LoginUiScreen.UpdateAccount => _uiAccAccount,
            LoginUiScreen.CreateCharacter => _uiNewCharName,
            _ => null
        };

    private UiTextInput[] GetFocusableFieldsForScreen(LoginUiScreen screen) =>
        screen switch
        {
            LoginUiScreen.Login => new[] { _uiLoginAccount, _uiLoginPassword },
            LoginUiScreen.ChangePassword => new[] { _uiChangePwdAccount, _uiChangePwdOld, _uiChangePwdNew, _uiChangePwdConfirm },
            LoginUiScreen.Register => GetNewAccountFocusableFields(),
            LoginUiScreen.UpdateAccount => GetNewAccountFocusableFields(),
            LoginUiScreen.CreateCharacter => new[] { _uiNewCharName },
            _ => Array.Empty<UiTextInput>()
        };

    private UiTextInput[] GetNewAccountFocusableFields() =>
        LoginUiLegacyEnglishVersion
            ?
            [
                _uiAccAccount,
                _uiAccPassword,
                _uiAccConfirm,
                _uiAccUserName,
                _uiAccBirthDay,
                _uiAccQuiz1,
                _uiAccAnswer1,
                _uiAccQuiz2,
                _uiAccAnswer2,
                _uiAccPhone,
                _uiAccMobilePhone,
                _uiAccEmail
            ]
            :
            [
                _uiAccAccount,
                _uiAccPassword,
                _uiAccConfirm,
                _uiAccUserName,
                _uiAccSsNo,
                _uiAccBirthDay,
                _uiAccQuiz1,
                _uiAccAnswer1,
                _uiAccQuiz2,
                _uiAccAnswer2,
                _uiAccPhone,
                _uiAccMobilePhone,
                _uiAccEmail
            ];

    private void FocusNextField(bool backward)
    {
        UiTextInput[] fields = GetFocusableFieldsForScreen(_loginUiScreen);
        if (fields.Length == 0)
            return;

        int idx = Array.IndexOf(fields, _uiFocusedInput);
        if (idx < 0)
            idx = 0;

        idx = backward ? (idx - 1 + fields.Length) % fields.Length : (idx + 1) % fields.Length;
        FocusField(fields[idx]);
    }

    private void FocusNextClassicNewAccountField()
    {
        if (_uiFocusedInput == null)
            return;

        for (int i = 0; i < LegacyLoginAccountDialogRules.NewAccountFieldCount; i++)
        {
            if (!ReferenceEquals(GetClassicNewAccountField(i), _uiFocusedInput))
                continue;

            int nextIndex = LegacyLoginAccountDialogRules.GetNextNewAccountFieldIndex(i, LoginUiLegacyEnglishVersion);
            UiTextInput? next = GetClassicNewAccountField(nextIndex);
            if (next != null)
                FocusField(next);
            return;
        }
    }

    private void FocusNextClassicChangePasswordField()
    {
        if (_uiFocusedInput == null)
            return;

        for (int i = 0; i < LegacyLoginAccountDialogRules.ChangePasswordFieldCount; i++)
        {
            if (!ReferenceEquals(GetClassicChangePasswordField(i), _uiFocusedInput))
                continue;

            UiTextInput? next = GetClassicChangePasswordField(LegacyLoginAccountDialogRules.GetNextChangePasswordFieldIndex(i));
            if (next != null)
                FocusField(next);
            return;
        }
    }

    private bool TryHandleClassicNewAccountEnterKey()
    {
        if (_loginUiScreen is not (LoginUiScreen.Register or LoginUiScreen.UpdateAccount))
            return false;

        string title = GetClassicNewAccountDialogTitle();
        UiTextInput? focus = _uiFocusedInput;
        if (focus == null)
            return true;

        if (ReferenceEquals(focus, _uiAccAccount))
        {
            string account = _uiAccAccount.GetTrimmed();
            _uiAccAccount.Set(account);
            if (account.Length < 3)
            {
                ShowModal(title, "登录帐号的长度必须大于3位.", UiModalButtons.Ok, _ => { }, focusAfterClose: _uiAccAccount);
                return true;
            }
        }
        else if (ReferenceEquals(focus, _uiAccPassword))
        {
            if (_uiAccPassword.Text.Length < 4)
            {
                ShowModal(title, "密码长度必须大于 4位.", UiModalButtons.Ok, _ => { }, focusAfterClose: _uiAccPassword);
                return true;
            }
        }
        else if (ReferenceEquals(focus, _uiAccConfirm))
        {
            if (!string.Equals(_uiAccPassword.Text, _uiAccConfirm.Text, StringComparison.Ordinal))
            {
                ShowModal(title, "二次输入的密码不一至！！！", UiModalButtons.Ok, _ => { }, focusAfterClose: _uiAccConfirm);
                return true;
            }
        }
        else if (ReferenceEquals(focus, _uiAccSsNo) && !LoginUiLegacyEnglishVersion)
        {
            if (!TryValidateSsno(_uiAccSsNo.GetTrimmed(), out _))
            {
                FocusField(_uiAccSsNo);
                return true;
            }
        }
        else if (ReferenceEquals(focus, _uiAccBirthDay))
        {
            if (!TryValidateBirthDay(_uiAccBirthDay.GetTrimmed(), out _))
            {
                FocusField(_uiAccBirthDay);
                return true;
            }
        }
        else if (ReferenceEquals(focus, _uiAccUserName) ||
                 ReferenceEquals(focus, _uiAccQuiz1) ||
                 ReferenceEquals(focus, _uiAccAnswer1) ||
                 ReferenceEquals(focus, _uiAccQuiz2) ||
                 ReferenceEquals(focus, _uiAccAnswer2) ||
                 ReferenceEquals(focus, _uiAccPhone) ||
                 ReferenceEquals(focus, _uiAccMobilePhone) ||
                 ReferenceEquals(focus, _uiAccEmail))
        {
            string trimmed = focus.GetTrimmed();
            focus.Set(trimmed);
            if (trimmed.Length == 0)
            {
                FocusField(focus);
                return true;
            }
        }

        if (focus.Text.Length != 0 || (LoginUiLegacyEnglishVersion && ReferenceEquals(focus, _uiAccSsNo)))
            FocusNextClassicNewAccountField();

        return true;
    }

    private bool TryHandleClassicChangePasswordEnterKey()
    {
        if (_loginUiScreen != LoginUiScreen.ChangePassword)
            return false;

        if (_uiFocusedInput == null)
            return true;

        FocusNextClassicChangePasswordField();
        return true;
    }

    private string GetClassicNewAccountDialogTitle() =>
        _loginUiScreen == LoginUiScreen.UpdateAccount ? "修改资料" : "注册账号";

    private void ShowModal(
        string title,
        string message,
        UiModalButtons buttons,
        Action<UiModalResult> onResult,
        UiModalLayout layout = UiModalLayout.Default,
        UiTextInput? focusAfterClose = null)
    {
        UiModalLayout resolvedLayout = GetEffectiveModalLayout(layout);

        DeactivateLoginImeProxy(flush: true);
        HideVisibleTextEditsForLegacyDMessage();
        ReleaseLoginUiModalPointerCapture();
        _loginUiModal = new UiModal
        {
            Title = title,
            Message = message,
            Buttons = buttons,
            Layout = resolvedLayout,
            FocusAfterClose = focusAfterClose,
            OnResult = onResult
        };
        _uiTextPrompt = null;
        ClearTextPromptEditContextMenu();
        _uiFocusedInput = null;
        _loginUiModalFrameRendered = false;
        _loginUiModalPressedResult = null;
        _loginUiModalDownResult = null;
        _loginUiModalThrottledResult = null;
    }

    private void ResolveModalDefault(bool cancel)
    {
        if (_loginUiModal == null)
            return;

        UiModal modal = _loginUiModal;
        UiModalResult result = modal.Buttons switch
        {
            UiModalButtons.Ok => UiModalResult.Ok,
            UiModalButtons.OkCancel => cancel ? UiModalResult.Cancel : UiModalResult.Ok,
            UiModalButtons.YesNo => cancel ? UiModalResult.No : UiModalResult.Yes,
            _ => UiModalResult.Ok
        };

        ResolveModalResult(result);
    }

    private void ResolveModalResult(UiModalResult result)
    {
        if (_loginUiModal == null)
            return;

        UiModal modal = _loginUiModal;
        _loginUiModal = null;
        _loginUiModalFrameRendered = false;
        _loginUiModalPressedResult = null;
        _loginUiModalDownResult = null;
        _loginUiModalThrottledResult = null;
        ReleaseLoginUiModalPointerCapture();

        try { modal.OnResult(result); } catch { /* ignore */ }

        _uiFocusedInput = modal.FocusAfterClose ?? GetDefaultFocusForScreen(_loginUiScreen);
        _uiFocusStartMs = Environment.TickCount64;
        RestoreFocusAfterLegacyDMessageClose();
        if (_uiFocusedInput != null)
            SyncActiveClassicLegacyFocusFromUi();
        UpdateLoginImeProxyState(focusRequested: true);
    }

    private bool IsLegacyTextPrompt(UiTextPrompt prompt) =>
        prompt.Layout is UiTextPromptLayout.LegacyDMessageClassic1 or UiTextPromptLayout.LegacyGuildEditNotice;

    private static bool IsLegacyGuildEditNoticeTextPrompt(UiTextPrompt prompt) =>
        prompt.Layout == UiTextPromptLayout.LegacyGuildEditNotice;

    private UiTextPromptLayout GetEffectiveTextPromptLayout(UiTextPromptLayout layout)
    {
        if (LegacyLoginUiFallbackRules.ShouldPromoteDefaultTextPromptToLegacyDMessage(
                hasScreen: _loginUiScreen != LoginUiScreen.None,
                isDefaultLayout: layout == UiTextPromptLayout.Default))
        {
            return UiTextPromptLayout.LegacyDMessageClassic1;
        }

        return layout;
    }

    private static UiModalResult ToModalResult(UiTextPromptResult result) =>
        result switch
        {
            UiTextPromptResult.Cancel => UiModalResult.Cancel,
            UiTextPromptResult.Abort => UiModalResult.No,
            _ => UiModalResult.Ok
        };

    private static UiTextPromptResult ToTextPromptResult(UiModalResult result) =>
        result switch
        {
            UiModalResult.Cancel => UiTextPromptResult.Cancel,
            UiModalResult.No => UiTextPromptResult.Abort,
            _ => UiTextPromptResult.Ok
        };

    private static LegacyDMessageButtonSet ToLegacyDMessageButtonSet(UiModalButtons buttons) =>
        buttons switch
        {
            UiModalButtons.OkCancel => LegacyDMessageButtonSet.Ok | LegacyDMessageButtonSet.Cancel,
            UiModalButtons.YesNo => LegacyDMessageButtonSet.Yes | LegacyDMessageButtonSet.No,
            _ => LegacyDMessageButtonSet.Ok
        };

    private static LegacyDMessageButtonSet ToLegacyDMessageButtonSet(UiTextPromptButtons buttons)
    {
        LegacyDMessageButtonSet set = LegacyDMessageButtonSet.Ok;
        if (buttons is UiTextPromptButtons.OkCancel or UiTextPromptButtons.OkCancelAbort)
            set |= LegacyDMessageButtonSet.Cancel;

        return set;
    }

    private static LegacyDMessageButtonKind ToLegacyDMessageButtonKind(UiModalResult result) =>
        result switch
        {
            UiModalResult.Cancel => LegacyDMessageButtonKind.Cancel,
            UiModalResult.Yes => LegacyDMessageButtonKind.Yes,
            UiModalResult.No => LegacyDMessageButtonKind.No,
            _ => LegacyDMessageButtonKind.Ok
        };

    private static UiModalResult ToUiModalResult(LegacyDMessageButtonKind kind) =>
        kind switch
        {
            LegacyDMessageButtonKind.Cancel => UiModalResult.Cancel,
            LegacyDMessageButtonKind.Yes => UiModalResult.Yes,
            LegacyDMessageButtonKind.No => UiModalResult.No,
            _ => UiModalResult.Ok
        };

    private Task<(UiTextPromptResult Result, string Value)> PromptTextAsync(
        string title,
        string prompt,
        UiTextPromptButtons buttons = UiTextPromptButtons.OkCancel,
        string? initialValue = null,
        bool password = false,
        bool multiline = false,
        int maxGbkBytes = 0,
        bool trimWhitespace = true,
        UiTextPromptLayout layout = UiTextPromptLayout.Default,
        bool numberOnly = false)
    {
        var tcs = new TaskCompletionSource<(UiTextPromptResult, string)>(TaskCreationOptions.RunContinuationsAsynchronously);

        void Show()
        {
            if (IsDisposed || Disposing)
            {
                tcs.TrySetResult((UiTextPromptResult.Cancel, string.Empty));
                return;
            }

            if (_loginUiModal != null)
            {
                tcs.TrySetResult((UiTextPromptResult.Cancel, string.Empty));
                return;
            }

            if (_uiTextPrompt != null)
                ResolveTextPrompt(UiTextPromptResult.Cancel);

            DeactivateLoginImeProxy(flush: true);
            HideVisibleTextEditsForLegacyDMessage();

            var input = new UiTextInput(label: string.Empty, password: password, multiline: multiline, maxGbkBytes: maxGbkBytes, trimWhitespace: trimWhitespace, numberOnly: numberOnly);
            input.Set(initialValue);
            UiTextPromptLayout effectiveLayout = GetEffectiveTextPromptLayout(layout);

            _uiTextPrompt = new UiTextPrompt
            {
                Title = title,
                Prompt = prompt,
                Buttons = buttons,
                Layout = effectiveLayout,
                Input = input,
                OnResult = (result, value) => tcs.TrySetResult((result, value))
            };
            if (effectiveLayout == UiTextPromptLayout.LegacyGuildEditNotice)
                EnsureLegacyGuildEditNoticeUi();

            _uiTextPromptFrameRendered = false;
            _uiTextPromptGuildMemoRect = null;
            _uiTextPromptGuildMemoTopLine = 0;
            _uiTextPromptGuildOkRect = null;
            _uiTextPromptGuildCloseRect = null;
            _uiTextPromptPressedResult = null;
            _uiTextPromptDownResult = null;
            _uiTextPromptThrottledResult = null;
            ClearTextPromptEditContextMenu();
            ReleaseTextPromptPointerCapture();
            _uiFocusedInput = input;
            _uiFocusStartMs = Environment.TickCount64;

            FocusRenderControlForLoginInput("ShowTextPrompt");
        }

        if (InvokeRequired)
            BeginInvoke((Action)Show);
        else
            Show();

        return tcs.Task;
    }

    private void ResolveTextPrompt(UiTextPromptResult result)
    {
        if (_uiTextPrompt == null)
            return;

        UiTextPrompt prompt = _uiTextPrompt;
        _uiTextPrompt = null;
        _uiTextPromptFrameRendered = false;
        _uiTextPromptGuildMemoRect = null;
        _uiTextPromptGuildMemoTopLine = 0;
        _uiTextPromptGuildOkRect = null;
        _uiTextPromptGuildCloseRect = null;
        _uiTextPromptPressedResult = null;
        _uiTextPromptDownResult = null;
        _uiTextPromptThrottledResult = null;
        HideLegacyGuildEditNoticeUi();
        ClearTextPromptEditContextMenu();
        ReleaseTextPromptPointerCapture();

        string value = prompt.Input.GetTrimmed();
        try { prompt.OnResult(result, value); } catch { /* ignore */ }

        _uiFocusedInput = GetDefaultFocusForScreen(_loginUiScreen);
        _uiFocusStartMs = Environment.TickCount64;
        RestoreFocusAfterLegacyDMessageClose();
        UpdateLoginImeProxyState(focusRequested: true);
    }

    private void RestoreFocusAfterLegacyDMessageClose()
    {
        if (_loginUiModal != null || _uiTextPrompt != null)
            return;

        if (_legacyDMessageHiddenChatImeTextBox)
        {
            _legacyDMessageHiddenChatImeTextBox = false;
            if (!LoginUiVisible && _chatInputActive && _chatImeTextBox.Enabled)
            {
                try { _chatImeTextBox.Visible = true; } catch { /* ignore */ }
            }
        }

        if (LoginUiVisible)
            return;

        if (!LegacyDMessageTextRules.ShouldRestoreChatFocusAfterClose(_chatInputActive && _chatImeTextBox.Visible))
            return;

        FocusChatImeTextBox();
    }

    private void HideVisibleTextEditsForLegacyDMessage()
    {
        if (_legacyDMessageHiddenChatImeTextBox)
            return;

        if (!LegacyDMessageTextRules.ShouldHideTextEditDuringDialog(
            _chatInputActive &&
            _chatImeTextBox.Enabled &&
            _chatImeTextBox.Visible))
        {
            return;
        }

        _legacyDMessageHiddenChatImeTextBox = true;
        FlushChatImeProxyToLegacyEdit(LegacyChatImeProxySyncReason.FocusLost);
        try { _chatImeTextBox.Visible = false; } catch { /* ignore */ }
        FocusRenderControlForLoginInput("HideVisibleTextEditsForLegacyDMessage");
    }

    private bool TryHandleLoginUiCmdKey(Keys keyData)
    {
        if (!LoginUiVisible)
            return false;

        Keys keyCode = keyData & Keys.KeyCode;
        bool ctrl = (keyData & Keys.Control) != 0;
        bool alt = (keyData & Keys.Alt) != 0;
        bool shift = (keyData & Keys.Shift) != 0;

        if (IsLoginImeProxyFocused())
        {
            bool compositionCommand = keyCode is Keys.Enter or Keys.Escape &&
                                      LegacyChatImeProxySyncRules.ShouldLetProxyHandleCompositionCommand(
                                          proxyFocused: true,
                                          _loginImeTextBox.IsImeComposing,
                                          ctrl,
                                          alt);
            if (compositionCommand)
                return false;

            if (!alt && ctrl)
                return false;

            if (!ctrl && !alt && keyCode is Keys.Back or Keys.Delete or Keys.Left or Keys.Right or Keys.Home or Keys.End or Keys.Insert)
                return false;
        }

        if (TryHandleLegacyTextPromptEditContextMenuKeyDown(keyCode, ctrl, alt, shift))
            return true;

        if (_loginUiModal != null)
        {
            UiModal modal = _loginUiModal;
            bool legacyModal = IsLegacyDMessageModalLayout(GetEffectiveModalLayout(modal));
            if (legacyModal && !_loginUiModalFrameRendered)
            {
                return true;
            }

            if (!ctrl && !alt && keyCode == Keys.Escape)
            {
                if (legacyModal)
                {
                    if (LegacyDMessageTextRules.TryResolveKeyDownButton(
                        ToLegacyDMessageButtonSet(modal.Buttons),
                        enter: false,
                        escape: true,
                        out LegacyDMessageButtonKind kind))
                    {
                        ResolveModalResult(ToUiModalResult(kind));
                    }

                    return true;
                }

                ResolveModalDefault(cancel: true);
                return true;
            }

            if (!ctrl && !alt && keyCode == Keys.Enter)
            {
                if (legacyModal &&
                    LegacyDMessageTextRules.TryResolveKeyDownButton(
                        ToLegacyDMessageButtonSet(modal.Buttons),
                        enter: true,
                        escape: false,
                        out LegacyDMessageButtonKind kind))
                {
                    ResolveModalResult(ToUiModalResult(kind));
                    return true;
                }

                ResolveModalDefault(cancel: false);
                return true;
            }

            return true;
        }

        if (_uiTextPrompt != null)
        {
            UiTextInput input = _uiTextPrompt.Input;
            bool legacyPrompt = IsLegacyTextPrompt(_uiTextPrompt);
            bool legacyDMessageSingleLinePrompt = legacyPrompt && !IsLegacyGuildEditNoticeTextPrompt(_uiTextPrompt);
            if (legacyPrompt && !_uiTextPromptFrameRendered)
                return true;

            if (!ctrl && !alt && keyCode == Keys.Escape)
            {
                if (legacyPrompt)
                {
                    if (LegacyDMessageTextRules.TryResolveKeyDownButton(
                        ToLegacyDMessageButtonSet(_uiTextPrompt.Buttons),
                        enter: false,
                        escape: true,
                        out LegacyDMessageButtonKind kind))
                    {
                        ResolveTextPrompt(ToTextPromptResult(ToUiModalResult(kind)));
                    }

                    return true;
                }

                ResolveTextPrompt(UiTextPromptResult.Cancel);
                return true;
            }

            if (!ctrl && !alt && keyCode == Keys.Enter)
            {
                if (input.IsMultiline)
                {
                    input.Append(Environment.NewLine);
                    EnsureLegacyGuildEditNoticeMemoCaretVisible();
                    return true;
                }

                if (legacyPrompt &&
                    LegacyDMessageTextRules.TryResolveKeyDownButton(
                        ToLegacyDMessageButtonSet(_uiTextPrompt.Buttons),
                        enter: true,
                        escape: false,
                        out LegacyDMessageButtonKind kind))
                {
                    ResolveTextPrompt(ToTextPromptResult(ToUiModalResult(kind)));
                    return true;
                }

                ResolveTextPrompt(UiTextPromptResult.Ok);
                return true;
            }

            if (!ctrl && !alt && keyCode == Keys.Back)
            {
                if (legacyDMessageSingleLinePrompt)
                    input.BackspaceLegacyDMessage();
                else
                    input.Backspace();
                EnsureLegacyGuildEditNoticeMemoCaretVisible();
                return true;
            }

            if (!ctrl && !alt && keyCode == Keys.Delete)
            {
                if (legacyDMessageSingleLinePrompt)
                    input.DeleteForwardLegacyDMessage();
                else
                    input.DeleteForward();
                EnsureLegacyGuildEditNoticeMemoCaretVisible();
                return true;
            }

            if (!ctrl && !alt && keyCode == Keys.Tab && legacyPrompt)
            {
                if (LegacyDMessageTextRules.ShouldConsumeTabInLegacyEdit(input.IsMultiline))
                    return true;
            }

            if (!ctrl && !alt && keyCode == Keys.Left)
            {
                if (legacyDMessageSingleLinePrompt)
                    input.MoveCaretLegacyDMessage(-1, shift);
                else
                    input.MoveCaret(-1, shift);
                EnsureLegacyGuildEditNoticeMemoCaretVisible();
                return true;
            }

            if (!ctrl && !alt && keyCode == Keys.Right)
            {
                if (legacyDMessageSingleLinePrompt)
                    input.MoveCaretLegacyDMessage(1, shift);
                else
                    input.MoveCaret(1, shift);
                EnsureLegacyGuildEditNoticeMemoCaretVisible();
                return true;
            }

            if (!ctrl && !alt && keyCode == Keys.Up)
            {
                MoveLegacyGuildEditNoticeMemoCaretVertical(-1, shift);
                return true;
            }

            if (!ctrl && !alt && keyCode == Keys.Down)
            {
                MoveLegacyGuildEditNoticeMemoCaretVertical(1, shift);
                return true;
            }

            if (!ctrl && !alt && keyCode == Keys.PageUp)
            {
                MoveLegacyGuildEditNoticeMemoCaretPage(-1, shift);
                return true;
            }

            if (!ctrl && !alt && keyCode == Keys.PageDown)
            {
                MoveLegacyGuildEditNoticeMemoCaretPage(1, shift);
                return true;
            }

            if (!ctrl && !alt && keyCode == Keys.Home)
            {
                if (shift && legacyDMessageSingleLinePrompt)
                    input.SelectLegacyDMessageHomeEnd(0);
                else
                    input.SetCaretIndex(0, shift);
                EnsureLegacyGuildEditNoticeMemoCaretVisible();
                return true;
            }

            if (!ctrl && !alt && keyCode == Keys.End)
            {
                if (shift && legacyDMessageSingleLinePrompt)
                    input.SelectLegacyDMessageHomeEnd(input.Text.Length);
                else
                    input.SetCaretIndex(input.Text.Length, shift);
                EnsureLegacyGuildEditNoticeMemoCaretVisible();
                return true;
            }

            if (ctrl && !alt && keyCode == Keys.A)
            {
                if (!LegacyDMessageTextRules.ShouldApplyEditControlShortcut(input.IsNumberOnly, (char)1))
                    return true;

                input.SelectAll();
                EnsureLegacyGuildEditNoticeMemoCaretVisible();
                return true;
            }

            if (ctrl && !alt && keyCode == Keys.C)
            {
                if (!LegacyDMessageTextRules.ShouldApplyEditControlShortcut(input.IsNumberOnly, (char)3))
                    return true;

                string selected = input.IsPassword ? string.Empty : input.GetSelectedText();
                if (!string.IsNullOrEmpty(selected))
                {
                    try { Clipboard.SetText(selected); } catch { /* ignore */ }
                }

                return true;
            }

            if (ctrl && !alt && keyCode == Keys.X)
            {
                if (!LegacyDMessageTextRules.ShouldApplyEditControlShortcut(input.IsNumberOnly, (char)24))
                    return true;

                string selected = input.IsPassword ? string.Empty : input.CutSelectedText();
                if (!string.IsNullOrEmpty(selected))
                {
                    try { Clipboard.SetText(selected); } catch { /* ignore */ }
                    EnsureLegacyGuildEditNoticeMemoCaretVisible();
                }

                return true;
            }

            if (ctrl && !alt && keyCode == Keys.V)
            {
                if (!LegacyDMessageTextRules.ShouldApplyEditControlShortcut(input.IsNumberOnly, (char)22))
                    return true;

                try
                {
                    string clip = Clipboard.GetText();
                    if (!string.IsNullOrEmpty(clip))
                    {
                        input.Append(clip);
                        EnsureLegacyGuildEditNoticeMemoCaretVisible();
                    }
                }
                catch
                {
                    // ignore
                }

                return true;
            }

            return true;
        }

        if (TryHandleClassicLoginCmdKey(keyData))
            return true;

        if (TryHandleClassicSelectCharacterKeyboard(keyCode))
            return true;

        if (ShouldConsumeLoginUiGenericInputFallback())
            return true;

        if (!ctrl && !alt && keyCode == Keys.Enter &&
            (TryHandleClassicNewAccountEnterKey() || TryHandleClassicChangePasswordEnterKey()))
        {
            return true;
        }

        if (!ctrl && !alt && keyCode == Keys.Tab)
        {
            FocusNextField(backward: (keyData & Keys.Shift) != 0);
            return true;
        }

        if (!ctrl && !alt && keyCode == Keys.Back && _uiFocusedInput != null)
        {
            _uiFocusedInput.Backspace();
            return true;
        }

        if (!ctrl && !alt && keyCode == Keys.Enter)
        {
            if (_loginUiScreen == LoginUiScreen.SelectServer)
                return false;

            BeginLoginUiPrimaryAction();
            return true;
        }

        if (!ctrl && !alt && keyCode == Keys.Up)
        {
            if (_loginUiScreen == LoginUiScreen.SelectCharacter)
                MoveCharacterSelection(-1);
            else if (_loginUiScreen == LoginUiScreen.RestoreDeletedCharacter)
                MoveDeletedSelection(-1);
            else
                return false;

            return true;
        }

        if (!ctrl && !alt && keyCode == Keys.Down)
        {
            if (_loginUiScreen == LoginUiScreen.SelectCharacter)
                MoveCharacterSelection(1);
            else if (_loginUiScreen == LoginUiScreen.RestoreDeletedCharacter)
                MoveDeletedSelection(1);
            else
                return false;

            return true;
        }

        if (ctrl && !alt && keyCode == Keys.V && _uiFocusedInput != null)
        {
            if (!LegacyDMessageTextRules.ShouldApplyEditControlShortcut(_uiFocusedInput.IsNumberOnly, (char)22))
                return true;

            try
            {
                string clip = Clipboard.GetText();
                if (!string.IsNullOrEmpty(clip))
                    _uiFocusedInput.Append(clip);
            }
            catch
            {
                // ignore
            }
            return true;
        }

        if (!ctrl && !alt && keyCode == Keys.Escape)
        {
            switch (_loginUiScreen)
            {
                case LoginUiScreen.Login:
                    HideLoginUi();
                    break;
                case LoginUiScreen.CreateCharacter:
                    LoginUiClassicCancelCreateCharacter();
                    break;
                case LoginUiScreen.RestoreDeletedCharacter:
                    CloseRestoreDeletedCharacterList();
                    break;
                default:
                    ShowLoginUi(LoginUiScreen.Login);
                    break;
            }
            return true;
        }

        return false;
    }

    private void HandleLoginUiKeyPress(char keyChar)
    {
        if (IsLoginImeProxyFocused())
            return;

        if (!LoginUiVisible || _loginUiModal != null)
        {
            if (!char.IsControl(keyChar))
                AppendLoginInputDebug($"HandleLoginUiKeyPress ignored visible={LoginUiVisible} modal={_loginUiModal != null} code={(int)keyChar}");
            return;
        }

        if (_uiTextPrompt != null && IsLegacyTextPrompt(_uiTextPrompt) && !_uiTextPromptFrameRendered)
        {
            if (!char.IsControl(keyChar))
                AppendLoginInputDebug($"HandleLoginUiKeyPress ignored legacy prompt frame not rendered code={(int)keyChar}");
            return;
        }

        if (TryHandleClassicLoginKeyPress(keyChar))
        {
            if (!char.IsControl(keyChar))
                AppendLoginInputDebug($"classic handled code={(int)keyChar} focus={_uiFocusedInput?.Label ?? "<none>"} focusLen={_uiFocusedInput?.Text.Length ?? -1}");
            return;
        }

        if (TryHandleFocusedClassicLoginInputKeyPress(keyChar))
        {
            AppendLoginInputDebug($"focused fallback handled code={(int)keyChar} focus={_uiFocusedInput?.Label ?? "<none>"} focusLen={_uiFocusedInput?.Text.Length ?? -1}");
            return;
        }

        if (ShouldConsumeLoginUiGenericInputFallback())
        {
            if (!char.IsControl(keyChar))
                AppendLoginInputDebug($"generic input fallback consumed code={(int)keyChar} screen={_loginUiScreen} focus={_uiFocusedInput?.Label ?? "<none>"}");
            return;
        }

        UiTextInput? focus = _uiFocusedInput;
        if (focus == null)
        {
            if (!char.IsControl(keyChar))
                AppendLoginInputDebug($"no focused input code={(int)keyChar} screen={_loginUiScreen}");
            return;
        }

        if ((keyChar == '\r' || keyChar == '\n') && focus.IsMultiline)
        {
            focus.Append(Environment.NewLine);
            EnsureLegacyGuildEditNoticeMemoCaretVisible();
            return;
        }

        if (char.IsControl(keyChar))
            return;

        focus.Append(keyChar.ToString());
        EnsureLegacyGuildEditNoticeMemoCaretVisible();
        AppendLoginInputDebug($"generic handled code={(int)keyChar} focus={focus.Label} focusLen={focus.Text.Length}");
    }

    private bool TryHandleFocusedClassicLoginInputKeyPress(char keyChar)
    {
        if (char.IsControl(keyChar) ||
            _loginUiModal != null ||
            _uiTextPrompt != null ||
            !IsClassicLoginUiScreen(_loginUiScreen))
        {
            return false;
        }

        UiTextInput? focus = _uiFocusedInput;
        if (focus == null)
        {
            AppendLoginInputDebug($"focused fallback skipped: no focus code={(int)keyChar} screen={_loginUiScreen}");
            return false;
        }

        UiTextInput[] fields = GetFocusableFieldsForScreen(_loginUiScreen);
        bool focusBelongsToScreen = false;
        for (int i = 0; i < fields.Length; i++)
        {
            if (ReferenceEquals(fields[i], focus))
            {
                focusBelongsToScreen = true;
                break;
            }
        }

        if (!focusBelongsToScreen)
        {
            AppendLoginInputDebug($"focused fallback skipped: focus not in screen code={(int)keyChar} screen={_loginUiScreen} focus={focus.Label}");
            return false;
        }

        char mapped = focus.IsPassword ? MirLegacyLoginInputRules.RemapPasswordChar(keyChar) : keyChar;
        focus.Append(mapped.ToString());
        _uiFocusStartMs = Environment.TickCount64;
        EnsureActiveClassicLegacyUi(GetLoginUiLogicalSizeFallback());
        return true;
    }

    private void BeginLoginUiPrimaryAction()
    {
        if (IsDisposed || Disposing)
            return;

        BeginInvoke(async () =>
        {
            try { await HandleLoginUiPrimaryActionAsync().ConfigureAwait(true); } catch { /* ignore */ }
        });
    }

    private void MoveCharacterSelection(int delta)
    {
        int count = Math.Min(2, _uiCharacters.Count);
        if (count <= 0)
            return;

        int nextIndex = MirLegacySelectCharacterRules.MoveSelection(_uiCharacterSelectedIndex, count, delta);
        if (nextIndex == _uiCharacterSelectedIndex)
            return;

        _uiCharacterSelectedIndex = nextIndex;

        if (_loginUiScreen is LoginUiScreen.SelectCharacter or LoginUiScreen.CreateCharacter or LoginUiScreen.RestoreDeletedCharacter)
        {
            LoginUiClassicSelectCharacter(nextIndex);
            return;
        }

        if (nextIndex >= 0 && nextIndex < _uiCharacters.Count)
        {
            string selectedName = _uiCharacters[nextIndex].Name;
            if (!string.IsNullOrWhiteSpace(selectedName))
                SelectCharacterForLoginFlow(selectedName);
        }
    }

    private void MoveDeletedSelection(int delta)
    {
        if (_uiDeletedCharacters.Count == 0)
            return;

        _uiDeletedSelectedIndex = MirLegacySelectCharacterRules.MoveSelection(_uiDeletedSelectedIndex, _uiDeletedCharacters.Count, delta);
    }

    private async Task HandleLoginUiPrimaryActionAsync()
    {
        if (!LoginUiVisible || _loginUiModal != null)
            return;

        switch (_loginUiScreen)
        {
            case LoginUiScreen.Login:
                await LoginUiTryLoginAsync().ConfigureAwait(true);
                break;
            case LoginUiScreen.SelectServer:
                await LoginUiTrySelectServerAsync().ConfigureAwait(true);
                break;
            case LoginUiScreen.SelectCharacter:
                await LoginUiTryEnterGameAsync().ConfigureAwait(true);
                break;
            case LoginUiScreen.CreateCharacter:
                await LoginUiTryCreateCharacterAsync().ConfigureAwait(true);
                break;
            case LoginUiScreen.RestoreDeletedCharacter:
                await LoginUiTryRestoreDeletedCharacterAsync().ConfigureAwait(true);
                break;
            case LoginUiScreen.ChangePassword:
                await LoginUiTryChangePasswordAsync().ConfigureAwait(true);
                break;
            case LoginUiScreen.Register:
                await LoginUiTryRegisterAsync().ConfigureAwait(true);
                break;
            case LoginUiScreen.UpdateAccount:
                await LoginUiTryUpdateAccountAsync().ConfigureAwait(true);
                break;
        }
    }

    private void LoginUiSetServerList(string raw, string? preferredServerName)
    {
        _uiServers = ParseServerListRaw(raw);
        _uiServerSelectedIndex = 0;

        if (!string.IsNullOrWhiteSpace(preferredServerName))
        {
            string preferred = preferredServerName.Trim();
            for (int i = 0; i < _uiServers.Count; i++)
            {
                if (string.Equals(_uiServers[i].Name, preferred, StringComparison.OrdinalIgnoreCase))
                {
                    _uiServerSelectedIndex = i;
                    break;
                }
            }
        }
    }

    private void ApplyAccountUpdateServerList(MirServerListResult serverList, string? preferredServerName)
    {
        _loginServerListRaw = serverList.ServerListRaw;
        ApplyServerListToUi(serverList.ServerListRaw, preferredServerName);
        LoginUiSetServerList(serverList.ServerListRaw, preferredServerName);
    }

    private void LoginUiSetCharacterList(IReadOnlyList<MirCharacterInfo> characters)
    {
        _uiCharacters = characters;
        _uiCharacterSelectedIndex = 0;

        for (int i = 0; i < Math.Min(2, _uiCharacters.Count); i++)
        {
            if (_uiCharacters[i].Selected)
            {
                _uiCharacterSelectedIndex = i;
                break;
            }
        }

        string selectedName = _uiCharacters.Count > 0
            ? _uiCharacters[Math.Clamp(_uiCharacterSelectedIndex, 0, _uiCharacters.Count - 1)].Name
            : string.Empty;
        _selectCharacterScene.ApplyCharacters(_uiCharacters, selectedName);

        if (_uiCharacters.Count > 0)
        {
            if (!string.IsNullOrWhiteSpace(selectedName))
                SelectCharacterForLoginFlow(selectedName);
        }
        else
        {
            SelectCharacterForLoginFlow(string.Empty);
        }

        if (_loginUiScreen is LoginUiScreen.SelectCharacter or LoginUiScreen.CreateCharacter or LoginUiScreen.OpeningDoor)
            InitializeLoginUiCharacterSlots();

        if (_loginUiScreen == LoginUiScreen.OpeningDoor)
            MarkLoginUiDoorCharactersReady();
    }

    private async Task LoginUiTryLoginAsync()
    {
        if (_loginFlowInProgress)
            return;

        _ = EnsureStartupInfo("login-ui");

        string account = _uiLoginAccount.GetTrimmed().ToLowerInvariant();
        string password = _uiLoginPassword.GetTrimmed();
        if (string.IsNullOrWhiteSpace(account))
        {
            ShowModal("登录", "账号不能为空。", UiModalButtons.Ok, _ => { });
            _uiFocusedInput = _uiLoginAccount;
            return;
        }

        if (string.IsNullOrEmpty(password))
        {
            ShowModal("登录", "密码不能为空。", UiModalButtons.Ok, _ => { });
            _uiFocusedInput = _uiLoginPassword;
            return;
        }

        MarkLoginUiSendLogin(account, password);

        await AdvanceLoginFlowAsync().ConfigureAwait(true);
    }

    private async Task LoginUiTrySelectServerAsync()
    {
        if (_loginFlowInProgress)
            return;

        if (_uiServers.Count == 0)
        {
            ShowModal("选择服务器", "没有可用的服务器。", UiModalButtons.Ok, _ => { });
            return;
        }

        int idx = Math.Clamp(_uiServerSelectedIndex, 0, _uiServers.Count - 1);
        string serverName = _uiServers[idx].Name;
        if (string.IsNullOrWhiteSpace(serverName))
            return;

        MirStartupInfo current = EnsureStartupInfo("select-server");
        _startup = current with { ServerName = serverName };
        _selectedServerName = serverName;
        _lblStartup.Text = $"登录网关: {_startup.ServerAddress}:{_startup.ServerPort}  服务器名: {_startup.ServerName}  资源目录: {_startup.ResourceDir}";
        SelectServerInUi(serverName);
        _selectServerScene.SelectServer(serverName);

        await AdvanceLoginFlowAsync().ConfigureAwait(true);
    }

    private async Task LoginUiTryEnterGameAsync()
    {
        if (_loginFlowInProgress)
            return;

        string name;
        if (_loginUiScreen == LoginUiScreen.SelectCharacter)
        {
            if (IsClassicSelectCharacterStartButtonLocked())
                return;

            if (!TryGetClassicSelectCharacterStartName(out name))
            {
                ShowModal("选择角色", MirLegacySelectCharacterRules.StartNoCharacterMessage, UiModalButtons.Ok, _ => { });
                return;
            }
        }
        else
        {
            if (_uiCharacters.Count == 0)
            {
                ShowModal("选择角色", "没有可用的角色。", UiModalButtons.Ok, _ => { });
                return;
            }

            name = _selectedCharacterName.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                int idx = Math.Clamp(_uiCharacterSelectedIndex, 0, _uiCharacters.Count - 1);
                name = _uiCharacters[idx].Name.Trim();
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                ShowModal("选择角色", "请先选择一个角色。", UiModalButtons.Ok, _ => { });
                return;
            }
        }

        SelectCharacterForLoginFlow(name);

        HideLoginUi();

        bool entered = await StartPlayStepAsync().ConfigureAwait(true);
        if (!entered && _session.Stage == MirSessionStage.SelectCharacter)
            ShowLoginUi(LoginUiScreen.SelectCharacter);
    }

    private async Task LoginUiTryCreateCharacterAsync()
    {
        if (_loginFlowInProgress)
            return;

        string name = _uiNewCharName.GetTrimmed();
        if (!MirLegacySelectCharacterRules.ShouldSubmitCreateCharacterName(name))
        {
            if (IsClassicLoginUiScreen(_loginUiScreen))
            {
                _uiFocusedInput = _uiNewCharName;
                SyncClassicCreateCharacterFocusFromUi();
                return;
            }

            ShowModal("创建角色", "角色名不能为空。", UiModalButtons.Ok, _ => { });
            _uiFocusedInput = _uiNewCharName;
            return;
        }

        if (string.IsNullOrWhiteSpace(_loginAccount) || _loginCertification == 0)
        {
            ShowModal("创建角色", "登录信息已失效，请返回重新登录。", UiModalButtons.Ok, __ => { _ = DisconnectAsync(DisconnectBehavior.PromptLogin); });
            return;
        }

        CancellationToken token = _loginCts?.Token ?? CancellationToken.None;
        try
        {
            byte hair = MirLegacySelectCharacterRules.RollCreateCharacterHair(Random.Shared);
            MirCharacterListResult created = await _session.CreateCharacterAsync(
                _loginAccount,
                _loginCertification,
                name,
                hair: hair,
                job: _uiNewCharJob,
                sex: _uiNewCharSex,
                token).ConfigureAwait(true);

            ApplyCharacterListToUi(created.Characters);
            LoginUiSetCharacterList(created.Characters);
            SelectCharacterForLoginFlow(name);
            ShowLoginUi(LoginUiScreen.SelectCharacter);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // cancelled
        }
        catch (Exception ex)
        {
            ShowModal("创建角色失败", ex.Message, UiModalButtons.Ok, _ => { });
        }
    }

    private async Task LoginUiTryRestoreDeletedCharacterAsync()
    {
        if (_loginFlowInProgress)
            return;

        if (string.IsNullOrWhiteSpace(_loginAccount) || _loginCertification == 0)
        {
            ShowModal("恢复角色", "登录信息已失效，请返回重新登录。", UiModalButtons.Ok, __ => { _ = DisconnectAsync(DisconnectBehavior.PromptLogin); });
            return;
        }

        if (_uiDeletedCharacters.Count == 0 || _uiDeletedSelectedIndex < 0 || _uiDeletedSelectedIndex >= _uiDeletedCharacters.Count)
            return;

        string deletedName = _uiDeletedCharacters[_uiDeletedSelectedIndex].Name;
        if (string.IsNullOrWhiteSpace(deletedName))
            return;

        CancellationToken token = _loginCts?.Token ?? CancellationToken.None;
        CloseRestoreDeletedCharacterList();
        try
        {
            MirCharacterListResult restored = await _session.RestoreDeletedCharacterAsync(_loginAccount, _loginCertification, deletedName, token).ConfigureAwait(true);
            ApplyCharacterListToUi(restored.Characters);
            LoginUiSetCharacterList(restored.Characters);
            ShowLoginUi(LoginUiScreen.SelectCharacter);
        }
        catch (Exception ex)
        {
            ShowModal("恢复失败", ex.Message, UiModalButtons.Ok, _ => { });
        }
    }

    private async Task LoginUiTryChangePasswordAsync()
    {
        if (_loginFlowInProgress)
            return;

        MirStartupInfo startup = EnsureStartupInfo("change-password");

        string account = _uiChangePwdAccount.GetTrimmed();
        string oldPwd = _uiChangePwdOld.GetTrimmed();
        string newPwd = _uiChangePwdNew.GetTrimmed();
        if (newPwd != _uiChangePwdConfirm.GetTrimmed())
        {
            ShowModal("修改密码", "二次输入的密码不匹配！！！。", UiModalButtons.Ok, _ => { }, focusAfterClose: _uiChangePwdNew);
            return;
        }

        ShowLoginUi(LoginUiScreen.Login);

        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            MirChangePasswordResult result = await _session.ChangePasswordAsync(startup, account, oldPwd, newPwd, cts.Token).ConfigureAwait(true);
            if (result.Success)
                _uiLoginPassword.Set(newPwd);

            ShowModal("修改密码", result.Message, UiModalButtons.Ok, _ => { });
        }
        catch (Exception ex)
        {
            ShowModal("修改密码失败", ex.Message, UiModalButtons.Ok, _ => { });
        }
    }

    private bool TryBuildAccountEntry(bool isRegister, out MirAccountFullEntry entry, out string error, out UiTextInput? focus)
    {
        entry = default!;
        error = string.Empty;
        focus = null;

        string account = _uiAccAccount.GetTrimmed().ToLowerInvariant();
        string password = _uiAccPassword.GetTrimmed();
        string confirm = _uiAccConfirm.GetTrimmed();
        string userName = _uiAccUserName.GetTrimmed();
        string ssno = _uiAccSsNo.GetTrimmed();
        string phone = _uiAccPhone.GetTrimmed();
        string email = _uiAccEmail.GetTrimmed();
        string mobilePhone = _uiAccMobilePhone.GetTrimmed();
        string quiz1 = _uiAccQuiz1.GetTrimmed();
        string answer1 = _uiAccAnswer1.GetTrimmed();
        string quiz2 = _uiAccQuiz2.GetTrimmed();
        string answer2 = _uiAccAnswer2.GetTrimmed();
        string birthDay = _uiAccBirthDay.GetTrimmed();

        if (isRegister)
        {
            string accountText = _uiAccAccount.GetTrimmed();
            string quiz1Text = _uiAccQuiz1.GetTrimmed();
            string userNameText = _uiAccUserName.GetTrimmed();
            _uiAccAccount.Set(accountText);
            _uiAccQuiz1.Set(quiz1Text);
            _uiAccUserName.Set(userNameText);
            account = accountText.ToLowerInvariant();
            quiz1 = quiz1Text;
            userName = userNameText;

            if (accountText.Length < 3)
            {
                error = "登录帐号的长度必须大于3位.";
                focus = _uiAccAccount;
                return false;
            }

            if (!LoginUiLegacyEnglishVersion && !TryValidateSsno(ssno, out _))
            {
                focus = _uiAccSsNo;
                return false;
            }

            if (!TryValidateBirthDay(birthDay, out _))
            {
                focus = _uiAccBirthDay;
                return false;
            }

            if (password.Length < 3)
            {
                focus = _uiAccPassword;
                return false;
            }

            if (password != confirm)
            {
                focus = _uiAccConfirm;
                return false;
            }

            if (quiz1.Length < 1)
            {
                focus = _uiAccQuiz1;
                return false;
            }

            if (answer1.Length < 1)
            {
                focus = _uiAccAnswer1;
                return false;
            }

            if (quiz2.Length < 1)
            {
                focus = _uiAccQuiz2;
                return false;
            }

            if (answer2.Length < 1)
            {
                focus = _uiAccAnswer2;
                return false;
            }

            if (userName.Length < 1)
            {
                focus = _uiAccUserName;
                return false;
            }

            if (!LoginUiLegacyEnglishVersion && ssno.Length < 1)
            {
                focus = _uiAccSsNo;
                return false;
            }

            entry = new MirAccountFullEntry(
                Account: account,
                Password: password,
                UserName: userName,
                Quiz1: quiz1,
                Answer1: answer1,
                Quiz2: quiz2,
                Answer2: answer2,
                BirthDay: birthDay,
                SSNo: LoginUiLegacyEnglishVersion ? LoginUiLegacyEnglishVersionSsNo : ssno,
                Phone: phone,
                EMail: email,
                MobilePhone: mobilePhone);
            return true;
        }

        if (string.IsNullOrWhiteSpace(account))
        {
            error = "账号不能为空。";
            focus = _uiAccAccount;
            return false;
        }

        if (account.Trim().Length < 3)
        {
            error = "登录帐号的长度必须大于3位.";
            focus = _uiAccAccount;
            return false;
        }

        if (string.IsNullOrEmpty(password))
        {
            error = "密码不能为空。";
            focus = _uiAccPassword;
            return false;
        }

        if (password.Length < 3)
        {
            error = "密码长度必须大于 3位.";
            focus = _uiAccPassword;
            return false;
        }

        if (password != confirm)
        {
            error = "二次输入的密码不一至！！！";
            focus = _uiAccConfirm;
            return false;
        }

        if (string.IsNullOrWhiteSpace(userName))
        {
            error = "用户名不能为空。";
            focus = _uiAccUserName;
            return false;
        }

        if (!LoginUiLegacyEnglishVersion && !TryValidateSsno(ssno, out string ssnoError))
        {
            error = ssnoError;
            focus = _uiAccSsNo;
            return false;
        }

        if (string.IsNullOrWhiteSpace(quiz2) || string.IsNullOrWhiteSpace(answer2))
        {
            error = "密保问题2/答案2不能为空（避免服务器要求更新）。";
            focus = string.IsNullOrWhiteSpace(quiz2) ? _uiAccQuiz2 : _uiAccAnswer2;
            return false;
        }

        if (string.IsNullOrWhiteSpace(quiz1) || string.IsNullOrWhiteSpace(answer1))
        {
            error = "密保问题1/答案1不能为空。";
            focus = string.IsNullOrWhiteSpace(quiz1) ? _uiAccQuiz1 : _uiAccAnswer1;
            return false;
        }

        if (!TryValidateBirthDay(birthDay, out string birthError))
        {
            error = birthError;
            focus = _uiAccBirthDay;
            return false;
        }

        entry = new MirAccountFullEntry(
            Account: account,
            Password: password,
            UserName: userName,
            Quiz1: quiz1,
            Answer1: answer1,
            Quiz2: quiz2,
            Answer2: answer2,
            BirthDay: birthDay,
            SSNo: LoginUiLegacyEnglishVersion ? LoginUiLegacyEnglishVersionSsNo : ssno,
            Phone: phone,
            EMail: email,
            MobilePhone: mobilePhone);
        return true;
    }

    private static bool TryValidateSsno(string value, out string error)
    {
        error = string.Empty;

        // Delphi (IntroScn.pas:NewIdCheckSSno): expects "720101-146720".
        string trimmed = value.Trim();
        int dash = trimmed.IndexOf('-');
        if (dash <= 0 || dash >= trimmed.Length - 1)
        {
            error = "请输入你的身份证号 (例如：720101-146720)";
            return false;
        }

        string t1 = trimmed[..dash];
        string t2 = trimmed[(dash + 1)..];
        if (t1.Length != 6 || t2.Length != 7)
        {
            error = "请输入你的身份证号 (例如：720101-146720)";
            return false;
        }

        if (!int.TryParse(t1.Substring(2, 2), out int month) || month is <= 0 or > 12)
        {
            error = "请输入你的身份证号 (例如：720101-146720)";
            return false;
        }

        if (!int.TryParse(t1.Substring(4, 2), out int day) || day is <= 0 or > 31)
        {
            error = "请输入你的身份证号 (例如：720101-146720)";
            return false;
        }

        if (!int.TryParse(t2.Substring(0, 1), out int sex) || sex is <= 0 or > 2)
        {
            error = "请输入你的身份证号 (例如：720101-146720)";
            return false;
        }

        return true;
    }

    private static bool TryValidateBirthDay(string value, out string error)
    {
        error = string.Empty;

        // Delphi (IntroScn.pas:NewIdCheckBirthDay): expects "1977/10/15".
        string trimmed = value.Trim();
        string[] parts = trimmed.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length != 3 ||
            !int.TryParse(parts[0], out int year) ||
            !int.TryParse(parts[1], out int month) ||
            !int.TryParse(parts[2], out int day))
        {
            error = "请输入您的生日 (例如：1977/10/15)";
            return false;
        }

        bool ok = year is > 1890 and <= 2101 && month is > 0 and <= 12 && day is > 0 and <= 31;
        if (!ok)
        {
            error = "请输入您的生日 (例如：1977/10/15)";
            return false;
        }

        return true;
    }

    private async Task LoginUiTryRegisterAsync()
    {
        MirStartupInfo startup = EnsureStartupInfo("register");

        if (!TryBuildAccountEntry(isRegister: true, out MirAccountFullEntry entry, out string error, out UiTextInput? focus))
        {
            if (string.IsNullOrEmpty(error))
            {
                if (focus != null)
                    FocusField(focus);
                return;
            }

            ShowModal("注册账号", error, UiModalButtons.Ok, _ => { }, focusAfterClose: focus);
            return;
        }

        MirAccountFullEntry retryEntry = entry with { Account = string.Empty, Password = string.Empty };
        ShowLoginUi(LoginUiScreen.Login);

        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            MirCreateAccountResult result = await _session.CreateAccountAsync(startup, entry, cts.Token).ConfigureAwait(true);
            if (result.Success)
            {
                ShowModal("注册账号", result.Message, UiModalButtons.Ok, _ => { });
                return;
            }

            if (result.Code == 0)
            {
                ShowModal(
                    "注册账号",
                    result.Message,
                    UiModalButtons.Ok,
                    _ =>
                    {
                        ApplyRegisterRetryEntry(retryEntry);
                        ShowLoginUi(LoginUiScreen.Register);
                    });
                return;
            }

            ShowModal("注册账号", result.Message, UiModalButtons.Ok, _ => { });
        }
        catch (Exception ex)
        {
            ShowModal("注册失败", ex.Message, UiModalButtons.Ok, _ => { });
        }
    }

    private async Task LoginUiTryUpdateAccountAsync()
    {
        MirStartupInfo startup = EnsureStartupInfo("update-account");

        if (!TryBuildAccountEntry(isRegister: false, out MirAccountFullEntry entry, out string error, out UiTextInput? focus))
        {
            ShowModal("修改资料", error, UiModalButtons.Ok, _ => { }, focusAfterClose: focus);
            return;
        }

        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            MirAccountUpdateResult result = await _session.UpdateAccountAsync(startup, entry, cts.Token).ConfigureAwait(true);
            ApplyAccountUpdateServerList(result.ServerList, startup.ServerName);
            _uiLoginAccount.Set(entry.Account);
            _uiLoginPassword.Set(entry.Password);
            string message = result.Success ? "账号资料更新成功。" : result.Message;
            ShowModal("修改资料", message, UiModalButtons.Ok, _ => ShowLoginUi(LoginUiScreen.SelectServer));
        }
        catch (Exception ex)
        {
            ShowModal("修改资料失败", ex.Message, UiModalButtons.Ok, _ => { });
        }
    }

    private static DrawingRectangle GetLoginUiPanelRect(DrawingSize logicalSize)
    {
        int w = logicalSize.Width;
        int h = logicalSize.Height;

        int panelW = Math.Clamp(w - 32, 520, 860);
        int panelH = Math.Clamp(h - 64, 320, 560);

        int x0 = Math.Max(16, (w - panelW) / 2);
        int y0 = Math.Max(16, (h - panelH) / 2);
        return new DrawingRectangle(x0, y0, panelW, panelH);
    }

    private void DrawRectBorder(DrawingRectangle rect, Color4 color)
    {
        if (_spriteBatch == null || _whiteTexture == null)
            return;

        _spriteBatch.Draw(_whiteTexture, new DrawingRectangle(rect.Left, rect.Top, rect.Width, 1), color: color);
        _spriteBatch.Draw(_whiteTexture, new DrawingRectangle(rect.Left, rect.Bottom - 1, rect.Width, 1), color: color);
        _spriteBatch.Draw(_whiteTexture, new DrawingRectangle(rect.Left, rect.Top, 1, rect.Height), color: color);
        _spriteBatch.Draw(_whiteTexture, new DrawingRectangle(rect.Right - 1, rect.Top, 1, rect.Height), color: color);
    }

    private static string ClipMultiline(string text, int maxLines, int maxCharsPerLine)
    {
        if (string.IsNullOrEmpty(text))
            return string.Empty;

        string[] lines = text.Replace("\r\n", "\n").Split('\n');
        int take = Math.Min(maxLines, lines.Length);

        var sb = new StringBuilder(text.Length);
        for (int i = 0; i < take; i++)
        {
            string line = lines[i];
            if (line.Length > maxCharsPerLine)
                line = line[..maxCharsPerLine] + "...";

            if (i > 0)
                sb.AppendLine();
            sb.Append(line);
        }

        if (lines.Length > take)
            sb.AppendLine("...");

        return sb.ToString();
    }

    private static string[] GetLegacyTextPromptDisplayLines(string text)
    {
        if (string.IsNullOrEmpty(text))
            return [string.Empty];

        return text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
    }

    private IReadOnlyList<LegacyGuildMemoVisualLine> GetLegacyGuildEditNoticeMemoVisualLines(string text, DrawingRectangle memoRect)
    {
        var result = new List<LegacyGuildMemoVisualLine>();
        if (string.IsNullOrEmpty(text))
        {
            result.Add(new LegacyGuildMemoVisualLine(string.Empty, 0, 0));
            return result;
        }

        int index = 0;
        int wrapWidth = Math.Max(1, memoRect.Width - 20);
        while (index <= text.Length)
        {
            int paragraphStart = index;
            while (index < text.Length && text[index] is not '\r' and not '\n')
                index++;

            int paragraphEnd = index;
            AddLegacyGuildEditNoticeMemoWrappedLine(text, paragraphStart, paragraphEnd, wrapWidth, result);

            if (index >= text.Length)
                break;

            if (text[index] == '\r' && index + 1 < text.Length && text[index + 1] == '\n')
                index += 2;
            else
                index++;

            if (index == text.Length)
            {
                result.Add(new LegacyGuildMemoVisualLine(string.Empty, index, index));
                break;
            }
        }

        if (result.Count == 0)
            result.Add(new LegacyGuildMemoVisualLine(string.Empty, 0, 0));

        return result;
    }

    private void AddLegacyGuildEditNoticeMemoWrappedLine(
        string text,
        int startIndex,
        int endIndex,
        int wrapWidth,
        List<LegacyGuildMemoVisualLine> result)
    {
        if (endIndex <= startIndex)
        {
            result.Add(new LegacyGuildMemoVisualLine(string.Empty, startIndex, startIndex));
            return;
        }

        int segmentStart = startIndex;
        while (segmentStart < endIndex)
        {
            int take = GetLegacyGuildEditNoticeMemoWrapLength(text, segmentStart, endIndex, wrapWidth);
            int segmentEnd = Math.Min(endIndex, segmentStart + Math.Max(1, take));
            result.Add(new LegacyGuildMemoVisualLine(text[segmentStart..segmentEnd], segmentStart, segmentEnd));
            segmentStart = segmentEnd;
        }
    }

    private int GetLegacyGuildEditNoticeMemoWrapLength(string text, int startIndex, int endIndex, int wrapWidth)
    {
        int length = endIndex - startIndex;
        if (length <= 0)
            return 0;

        if (_textRenderer == null)
            return Math.Clamp(wrapWidth / 8, 1, length);

        for (int count = 1; count <= length; count++)
        {
            string candidate = text.Substring(startIndex, count);
            if (_textRenderer.MeasureTextWidth(candidate) > wrapWidth)
                return count == 1 ? 1 : count - 1;
        }

        return length;
    }

    private static int FindLegacyGuildEditNoticeMemoVisualLine(IReadOnlyList<LegacyGuildMemoVisualLine> lines, int textIndex)
    {
        if (lines.Count == 0)
            return 0;

        int safeIndex = Math.Max(0, textIndex);
        for (int i = 0; i < lines.Count; i++)
        {
            LegacyGuildMemoVisualLine line = lines[i];
            if (safeIndex >= line.StartIndex && safeIndex < line.EndIndex)
                return i;

            if (safeIndex == line.EndIndex)
            {
                if (i + 1 < lines.Count && lines[i + 1].StartIndex == safeIndex)
                    continue;

                return i;
            }
        }

        return lines.Count - 1;
    }

    private static int GetLegacyGuildEditNoticeMemoColumnFromIndex(LegacyGuildMemoVisualLine line, int textIndex) =>
        Math.Clamp(textIndex - line.StartIndex, 0, line.Text.Length);

    private static int GetLegacyGuildEditNoticeMemoIndexFromVisualLineColumn(
        LegacyGuildMemoVisualLine line,
        int column) =>
        Math.Clamp(line.StartIndex + Math.Clamp(column, 0, line.Text.Length), line.StartIndex, line.EndIndex);

    private static (int Line, int Column) GetLegacyTextPromptLineColumn(string text, int index)
    {
        int target = Math.Clamp(index, 0, text.Length);
        int line = 0;
        int column = 0;

        for (int i = 0; i < target; i++)
        {
            char c = text[i];
            if (c == '\r')
            {
                if (i + 1 < target && text[i + 1] == '\n')
                    i++;

                line++;
                column = 0;
                continue;
            }

            if (c == '\n')
            {
                line++;
                column = 0;
                continue;
            }

            column++;
        }

        return (line, column);
    }

    private static int GetLegacyTextPromptIndexFromLineColumn(string text, int targetLine, int targetColumn)
    {
        int line = 0;
        int index = 0;
        int safeTargetLine = Math.Max(0, targetLine);
        int safeTargetColumn = Math.Max(0, targetColumn);

        while (index < text.Length && line < safeTargetLine)
        {
            char c = text[index++];
            if (c == '\r')
            {
                if (index < text.Length && text[index] == '\n')
                    index++;

                line++;
            }
            else if (c == '\n')
            {
                line++;
            }
        }

        if (line < safeTargetLine)
            return text.Length;

        int column = 0;
        while (index < text.Length && column < safeTargetColumn)
        {
            char c = text[index];
            if (c is '\r' or '\n')
                break;

            index++;
            column++;
        }

        return index;
    }

    private static (int StartLine, int StartColumn, int EndLine, int EndColumn) GetLegacyTextPromptSelectionRange(UiTextInput input)
    {
        (int startLine, int startColumn) = GetLegacyTextPromptLineColumn(input.Text, input.SelectionStart);
        (int endLine, int endColumn) = GetLegacyTextPromptLineColumn(input.Text, input.SelectionEnd);
        return (startLine, startColumn, endLine, endColumn);
    }

    private UiModalLayout GetEffectiveModalLayout(UiModal modal) =>
        GetEffectiveModalLayout(modal.Layout);

    private UiModalLayout GetEffectiveModalLayout(UiModalLayout layout)
    {
        if (IsLegacyDMessageModalLayout(layout))
            return layout;

        if (LegacyLoginUiFallbackRules.ShouldPromoteDefaultModalToLegacyDMessage(
                hasScreen: _loginUiScreen != LoginUiScreen.None,
                isDefaultLayout: layout == UiModalLayout.Default))
        {
            return UiModalLayout.Classic1;
        }

        return UiModalLayout.Default;
    }

    private static bool IsLegacyDMessageModalLayout(UiModalLayout layout) =>
        layout is UiModalLayout.Classic0 or UiModalLayout.Classic1 or UiModalLayout.Classic2;

    private static bool TryGetLegacyDMessageDialogLayout(
        UiModalLayout layout,
        DrawingRectangle hostPanel,
        out DrawingRectangle rect,
        out LegacyDMessageDialogLayout legacy)
    {
        LegacyDMessageDialogSize? dialogSize = layout switch
        {
            UiModalLayout.Classic0 => LegacyDMessageDialogSize.Small,
            UiModalLayout.Classic1 => LegacyDMessageDialogSize.Normal,
            UiModalLayout.Classic2 => LegacyDMessageDialogSize.Tall,
            _ => null
        };

        if (!dialogSize.HasValue ||
            !LegacyDMessageTextRules.TryGetDialogLayout(dialogSize.Value, out LegacyDMessageTextLayout textLayout))
        {
            legacy = default;
            rect = default;
            return false;
        }

        legacy = new LegacyDMessageDialogLayout(
            textLayout.BackgroundImageIndex,
            textLayout.NominalWidth,
            textLayout.NominalHeight,
            textLayout.MessageX,
            textLayout.MessageY,
            textLayout.ButtonBaseX,
            textLayout.ButtonY);

        int x = hostPanel.X + (hostPanel.Width - legacy.NominalWidth) / 2;
        int y = hostPanel.Y + (hostPanel.Height - legacy.NominalHeight) / 2;
        rect = new DrawingRectangle(x, y, legacy.NominalWidth, legacy.NominalHeight);
        return true;
    }

    private int GetLegacyDMessageButtonDrawIndex(LegacyDMessageButton button) =>
        LegacyDMessageTextRules.GetButtonDrawImageIndex(
            ToLegacyDMessageButtonKind(button.Result),
            _loginUiModalDownResult == button.Result);

    private long GetLegacyDMessageButtonClickInv(UiModalResult result) =>
        result switch
        {
            UiModalResult.Ok => _loginUiDMessageOkClickInvMs,
            UiModalResult.Yes => _loginUiDMessageYesClickInvMs,
            UiModalResult.Cancel => _loginUiDMessageCancelClickInvMs,
            UiModalResult.No => _loginUiDMessageNoClickInvMs,
            _ => 0
        };

    private void SetLegacyDMessageButtonClickInv(UiModalResult result, long value)
    {
        switch (result)
        {
            case UiModalResult.Ok:
                _loginUiDMessageOkClickInvMs = value;
                break;
            case UiModalResult.Yes:
                _loginUiDMessageYesClickInvMs = value;
                break;
            case UiModalResult.Cancel:
                _loginUiDMessageCancelClickInvMs = value;
                break;
            case UiModalResult.No:
                _loginUiDMessageNoClickInvMs = value;
                break;
        }
    }

    private bool IsLegacyDMessageButtonClickThrottled(UiModalResult result, long nowMs) =>
        nowMs - GetLegacyDMessageButtonClickInv(result) <= LegacyDMessageButtonClickThrottleMs;

    private void CaptureLoginUiModalPointer()
    {
        _loginUiModalPointerCaptured = true;
        try { _renderControl.Capture = true; } catch { /* ignore */ }
    }

    private void ReleaseLoginUiModalPointerCapture()
    {
        _loginUiModalDownResult = null;
        if (!_loginUiModalPointerCaptured)
            return;

        _loginUiModalPointerCaptured = false;
        try { _renderControl.Capture = false; } catch { /* ignore */ }
    }

    private void CaptureTextPromptPointer()
    {
        _uiTextPromptPointerCaptured = true;
        try { _renderControl.Capture = true; } catch { /* ignore */ }
    }

    private void ReleaseTextPromptPointerCapture()
    {
        _uiTextPromptGuildMemoSelecting = false;
        _uiTextPromptLegacyEditSelecting = false;
        _uiTextPromptDownResult = null;
        if (!_uiTextPromptPointerCaptured)
            return;

        _uiTextPromptPointerCaptured = false;
        try { _renderControl.Capture = false; } catch { /* ignore */ }
    }

    private void ClearTextPromptEditContextMenu()
    {
        _uiTextPromptEditContextMenuSelected = -1;
        _uiTextPromptEditContextMenuPressed = -1;
        _uiTextPromptEditContextMenuManager?.ReleaseCapture();
        _uiTextPromptEditContextMenuManager?.ReleaseFocus();
        if (_uiTextPromptEditContextMenuHint != null)
        {
            _uiTextPromptEditContextMenuHint.Visible = false;
            _uiTextPromptEditContextMenuHint.ItemSelected = -1;
        }

        if (_uiTextPromptEditContextMenuRoot != null)
            _uiTextPromptEditContextMenuRoot.Visible = false;
    }

    private static IReadOnlyList<LegacyDMessageButton> BuildLegacyDMessageButtons(
        UiModalButtons buttons,
        DrawingRectangle rect,
        LegacyDMessageDialogLayout legacy)
    {
        IReadOnlyList<LegacyDMessageButtonLayout> layouts = LegacyDMessageTextRules.BuildButtonLayouts(
            ToLegacyDMessageButtonSet(buttons),
            rect.Left,
            rect.Top,
            legacy.ButtonBaseX,
            legacy.ButtonY);
        var result = new List<LegacyDMessageButton>(layouts.Count);

        foreach (LegacyDMessageButtonLayout layout in layouts)
        {
            result.Add(new LegacyDMessageButton(
                ToUiModalResult(layout.Kind),
                layout.ImageIndex,
                new DrawingRectangle(layout.X, layout.Y, layout.Width, layout.Height)));
        }

        return result;
    }

    private IReadOnlyList<LegacyDMessageButton> BuildLegacyTextPromptButtons(
        UiTextPromptButtons buttons,
        DrawingRectangle rect,
        LegacyDMessageDialogLayout legacy)
    {
        IReadOnlyList<LegacyDMessageButtonLayout> layouts = LegacyDMessageTextRules.BuildButtonLayouts(
            ToLegacyDMessageButtonSet(buttons),
            rect.Left,
            rect.Top,
            legacy.ButtonBaseX,
            legacy.ButtonY);
        var result = new List<LegacyDMessageButton>(layouts.Count);

        foreach (LegacyDMessageButtonLayout layout in layouts)
        {
            result.Add(new LegacyDMessageButton(
                ToUiModalResult(layout.Kind),
                layout.ImageIndex,
                new DrawingRectangle(layout.X, layout.Y, layout.Width, layout.Height)));
        }

        return result;
    }

    private int GetLegacyTextPromptButtonDrawIndex(LegacyDMessageButton button)
    {
        UiTextPromptResult textResult = ToTextPromptResult(button.Result);
        return _uiTextPromptDownResult == textResult ? button.ImageIndex + 1 : button.ImageIndex;
    }

    private int GetLegacyGuildEditNoticeButtonDrawIndex(UiTextPromptResult result) =>
        _uiTextPromptDownResult == result
            ? LegacyGuildWindowRules.GetEditButtonDrawImageIndex(ToLegacyGuildEditWindowControl(result), downed: true)
            : LegacyGuildWindowRules.GetEditButtonDrawImageIndex(ToLegacyGuildEditWindowControl(result), downed: false);

    private static int GetLegacyGuildEditNoticeButtonHitIndex(UiTextPromptResult result) =>
        LegacyGuildWindowRules.TryGetEditWindowControlLayout(
            ToLegacyGuildEditWindowControl(result),
            out LegacyGuildEditWindowControlLayout layout)
            ? layout.ImageIndex
            : -1;

    private static LegacyGuildEditWindowControl ToLegacyGuildEditWindowControl(UiTextPromptResult result) =>
        result == UiTextPromptResult.Ok ? LegacyGuildEditWindowControl.Ok : LegacyGuildEditWindowControl.Close;

    private bool IsLegacyGuildEditNoticeButtonRealHit(UiTextPromptResult result, DrawingRectangle rect, Vector2 logical)
    {
        if (!RectContains(rect, logical))
            return false;

        string? wMainPath = TryEnsureLegacyDMessageWMainPath();
        return !string.IsNullOrWhiteSpace(wMainPath) &&
               TryHitTestArchiveOpaquePixel(wMainPath, GetLegacyGuildEditNoticeButtonHitIndex(result), rect, logical);
    }

    private bool IsLegacyDMessageButtonRealHit(LegacyDMessageButton button, Vector2 logical)
    {
        if (!RectContains(button.Rect, logical))
            return false;

        string? wMainPath = TryEnsureLegacyDMessageWMainPath();
        return !string.IsNullOrWhiteSpace(wMainPath) &&
               TryHitTestArchiveOpaquePixel(wMainPath, button.ImageIndex, button.Rect, logical);
    }

    private static string GetJobName(byte job) =>
        job switch
        {
            0 => "战士",
            1 => "法师",
            2 => "道士",
            _ => $"职业{job}"
        };

    private static string GetSexName(byte sex) =>
        sex switch
        {
            0 => "男",
            1 => "女",
            _ => $"性别{sex}"
        };

    private bool TryDrawLoginUi(VulkanFrame frame, VulkanViewTransform view, out SpriteBatchStats stats)
    {
        stats = default;
        _loginUiModalRect = null;
        _loginUiModalFrameRendered = false;
        _uiTextPromptFrameRendered = false;
        _loginUiClassicFrameRendered = false;

        if (_loginUiLegacyEditContextMenuHint != null &&
            (!_loginUiLegacyEditContextMenuHint.Visible || _loginUiLegacyEditContextMenuInput == null))
            ClearLoginUiLegacyEditContextMenu();

        if (IsLegacyTextPromptEditContextMenuVisible() &&
            (_uiTextPrompt == null || !IsLegacyTextPrompt(_uiTextPrompt) || IsLegacyGuildEditNoticeTextPrompt(_uiTextPrompt)))
        {
            ClearTextPromptEditContextMenu();
        }

        if (!LoginUiVisible)
            return false;

        if (_spriteBatch == null)
            return false;

        int w = view.LogicalSize.Width;
        int h = view.LogicalSize.Height;
        if (w <= 0 || h <= 0)
            return false;

        if (TryDrawLoginUiClassic(frame, view, out stats))
            return true;

        if (ShouldSuppressLoginUiGenericFallback())
        {
            _loginUiClassicClickPoints.Clear();
            return false;
        }

        DrawingRectangle full = new(0, 0, w, h);
        bool hasScreen = _loginUiScreen != LoginUiScreen.None;
        bool legacyTextPrompt = _uiTextPrompt != null && IsLegacyTextPrompt(_uiTextPrompt);
        bool classic = legacyTextPrompt && IsClassicLoginUiScreen(_loginUiScreen) && TryEnsureLoginUiArchives();
        DrawingRectangle panel = !hasScreen || classic ? full : GetLoginUiPanelRect(view.LogicalSize);

        bool caretOn = ((Environment.TickCount64 - _uiFocusStartMs) / 500) % 2 == 0;

        if (_uiTextPrompt != null && legacyTextPrompt)
        {
            _spriteBatch.Begin(frame.CommandList, view, SpriteSampler.Point, SpriteBlendMode.AlphaBlend);
            bool drawn = TryDrawLegacyTextPrompt(frame, panel);
            _spriteBatch.End();
            if (!drawn)
                return false;

            stats = _spriteBatch.Stats;
            return true;
        }

        if (_loginUiModal != null)
        {
            _spriteBatch.Begin(frame.CommandList, view, SpriteSampler.Point, SpriteBlendMode.AlphaBlend);
            bool drawn = DrawLoginUiModal(frame, panel);
            _spriteBatch.End();
            if (!drawn)
                return false;

            stats = _spriteBatch.Stats;
            return true;
        }

        if (ShouldSkipLoginUiGenericScreenFallback() && _loginUiModal == null && _uiTextPrompt == null)
        {
            _loginUiClassicClickPoints.Clear();
            return false;
        }

        if (_whiteTexture == null)
            return false;

        _spriteBatch.Begin(frame.CommandList, view, SpriteSampler.Point, SpriteBlendMode.AlphaBlend);
        _spriteBatch.Draw(_whiteTexture, full, color: new Color4(0, 0, 0, 0.45f));

        void DrawField(DrawingRectangle rect, UiTextInput field)
        {
            bool focused = ReferenceEquals(_uiFocusedInput, field);
            _spriteBatch.Draw(_whiteTexture, rect, color: new Color4(0.05f, 0.05f, 0.05f, 0.55f));
            DrawRectBorder(rect, focused ? new Color4(0.95f, 0.75f, 0.35f, 1f) : new Color4(0, 0, 0, 0.65f));

            if (focused && caretOn && _textRenderer != null)
            {
                string displayBeforeCaret = field.GetDisplayTextBeforeCaret();
                float textWidthBack = string.IsNullOrEmpty(displayBeforeCaret) ? 0f : _textRenderer.MeasureTextWidth(displayBeforeCaret);
                float scaleX = Math.Max(0.0001f, view.Scale.X);
                int caretX = rect.X + 6 + (int)MathF.Round(textWidthBack / scaleX) + 1;
                int caretY = rect.Y + 5;
                int caretH = Math.Max(6, rect.Height - 10);
                _spriteBatch.Draw(_whiteTexture, new DrawingRectangle(caretX, caretY, 2, caretH), color: new Color4(0.95f, 0.85f, 0.55f, 0.95f));
            }
        }

        void DrawButton(DrawingRectangle rect, bool enabled)
        {
            Color4 bg = enabled ? new Color4(0.22f, 0.22f, 0.28f, 0.95f) : new Color4(0.15f, 0.15f, 0.18f, 0.85f);
            _spriteBatch.Draw(_whiteTexture, rect, color: bg);
            DrawRectBorder(rect, new Color4(0, 0, 0, 0.65f));
        }

        if (_uiTextPrompt != null)
        {
            bool hasCancel = TextPromptHasCancel(_uiTextPrompt.Buttons);
            bool hasAbort = TextPromptHasAbort(_uiTextPrompt.Buttons);
            GetTextPromptLayout(panel, hasCancel, hasAbort, out DrawingRectangle rect, out DrawingRectangle promptRect, out DrawingRectangle inputRect, out DrawingRectangle btnOk, out DrawingRectangle btnCancel, out DrawingRectangle btnAbort);
            _spriteBatch.Draw(_whiteTexture, rect, color: new Color4(0, 0, 0, 0.88f));
            _spriteBatch.Draw(_whiteTexture, new DrawingRectangle(rect.X + 1, rect.Y + 1, rect.Width - 2, rect.Height - 2), color: new Color4(0.12f, 0.12f, 0.16f, 0.96f));
            _spriteBatch.Draw(_whiteTexture, new DrawingRectangle(rect.X + 1, rect.Y + 1, rect.Width - 2, 34), color: new Color4(0.18f, 0.18f, 0.23f, 0.96f));

            _spriteBatch.Draw(_whiteTexture, promptRect, color: new Color4(0.05f, 0.05f, 0.05f, 0.35f));
            DrawRectBorder(promptRect, new Color4(0, 0, 0, 0.65f));

            DrawField(inputRect, _uiTextPrompt.Input);

            DrawButton(btnOk, enabled: true);
            if (hasCancel)
                DrawButton(btnCancel, enabled: true);
            if (hasAbort)
                DrawButton(btnAbort, enabled: true);
        }

        _spriteBatch.End();
        stats = _spriteBatch.Stats;
        return true;
    }

    private bool TryDrawLegacyTextPrompt(VulkanFrame frame, DrawingRectangle panel)
    {
        if (_spriteBatch == null || _uiTextPrompt == null || !IsLegacyTextPrompt(_uiTextPrompt))
            return false;

        if (IsLegacyGuildEditNoticeTextPrompt(_uiTextPrompt))
            return TryDrawLegacyGuildEditNoticeTextPrompt(frame, panel);

        if (!TryGetLegacyTextPromptLayout(panel, out DrawingRectangle rect, out DrawingRectangle inputRect, out LegacyDMessageDialogLayout legacy))
            return false;

        _loginUiModalRect = rect;

        string? wMainPath = TryEnsureLegacyDMessageWMainPath();
        if (string.IsNullOrWhiteSpace(wMainPath))
            return false;

        PrefetchArchiveImageCached(wMainPath, legacy.BackgroundImageIndex);
        if (!TryGetArchiveTextureCached(frame, wMainPath, legacy.BackgroundImageIndex, out VulkanTexture2D bg))
            return false;

        IReadOnlyList<LegacyDMessageButton> buttons = BuildLegacyTextPromptButtons(_uiTextPrompt.Buttons, rect, legacy);
        var buttonTextures = new List<(LegacyDMessageButton Button, VulkanTexture2D Texture)>(buttons.Count);
        foreach (LegacyDMessageButton button in buttons)
        {
            int drawIndex = GetLegacyTextPromptButtonDrawIndex(button);
            PrefetchArchiveImageCached(wMainPath, drawIndex);
            if (!TryGetArchiveTextureCached(frame, wMainPath, drawIndex, out VulkanTexture2D buttonTexture))
                return false;

            buttonTextures.Add((button, buttonTexture));
        }

        _spriteBatch.Draw(bg, rect);

        if (_whiteTexture != null && _textRenderer != null)
        {
            UiTextInput input = _uiTextPrompt.Input;
            bool focused = ReferenceEquals(_uiFocusedInput, _uiTextPrompt.Input);
            int startTextX = ResolveLegacyTextPromptEditStartTextX(input, inputRect);

            if (focused && input.HasSelection)
            {
                int selectionStartWidth = MeasureLegacyTextPromptSourcePrefixWidth(input, input.SelectionStart);
                int selectionEndWidth = MeasureLegacyTextPromptSourcePrefixWidth(input, input.SelectionEnd);
                if (LegacyDMessageTextRules.TryGetEditSelectionSpan(
                    inputRect.Left,
                    inputRect.Top,
                    inputRect.Width,
                    selectionStartWidth,
                    selectionEndWidth,
                    startTextX,
                    out LegacyDMessageEditSpan selectionSpan))
                {
                    _spriteBatch.Draw(
                        _whiteTexture,
                        new DrawingRectangle(selectionSpan.Left, selectionSpan.Top, selectionSpan.Width, selectionSpan.Height),
                        color: ToColor4(((uint)LegacyDMessageTextRules.EditSelectionAlpha << 24) | (uint)LegacyDMessageTextRules.EditSelectionRgb));
                }
            }

        }

        foreach ((LegacyDMessageButton button, VulkanTexture2D buttonTexture) in buttonTextures)
            _spriteBatch.Draw(buttonTexture, button.Rect);

        DrawLegacyTextPromptEditContextMenu();

        _uiTextPromptFrameRendered = true;
        return true;
    }

    private bool TryDrawLegacyTextPromptCaretOverlay(VulkanFrame frame, VulkanViewTransform view)
    {
        if (_spriteBatch == null ||
            _whiteTexture == null ||
            _uiTextPrompt == null ||
            !_uiTextPromptFrameRendered ||
            !IsLegacyTextPrompt(_uiTextPrompt) ||
            IsLegacyGuildEditNoticeTextPrompt(_uiTextPrompt))
        {
            return false;
        }

        UiTextInput input = _uiTextPrompt.Input;
        if (!ReferenceEquals(_uiFocusedInput, input))
            return false;

        bool caretOn = ((Environment.TickCount64 - _uiFocusStartMs) / LegacyDMessageTextRules.EditCaretBlinkMs) % 2 == 0;
        if (!caretOn)
            return false;

        DrawingRectangle full = new(0, 0, view.LogicalSize.Width, view.LogicalSize.Height);
        bool classic = IsClassicLoginUiScreen(_loginUiScreen) && TryEnsureLoginUiArchives();
        DrawingRectangle panel = classic || _loginUiScreen == LoginUiScreen.None ? full : GetLoginUiPanelRect(view.LogicalSize);
        if (!TryGetLegacyTextPromptLayout(panel, out _, out DrawingRectangle inputRect, out _))
            return false;

        int startTextX = ResolveLegacyTextPromptEditStartTextX(input, inputRect);
        int caretWidth = MeasureLegacyTextPromptSourcePrefixWidth(input, input.CaretIndex);
        LegacyDMessageEditSpan caretSpan = LegacyDMessageTextRules.GetEditCaretSpan(
            inputRect.Left,
            inputRect.Top,
            caretWidth,
            startTextX);

        _spriteBatch.Begin(frame.CommandList, view, SpriteSampler.Point, SpriteBlendMode.AlphaBlend);
        _spriteBatch.Draw(
            _whiteTexture,
            new DrawingRectangle(caretSpan.Left, caretSpan.Top, caretSpan.Width, caretSpan.Height),
            color: ToColor4(0xFF000000u | (uint)LegacyDMessageTextRules.EditCaretRgb));
        _spriteBatch.End();
        return true;
    }

    private void DrawLegacyTextPromptEditContextMenu()
    {
        if (_spriteBatch == null || _whiteTexture == null || !TryGetVisibleLegacyTextPromptEditContextMenu(out MirLegacyHint hint, out _))
            return;

        MirLegacyHintPaintLayout paint = hint.BuildPaintLayout();
        if (paint.Background.Width <= 0 || paint.Background.Height <= 0)
            return;

        _spriteBatch.Draw(
            _whiteTexture,
            new DrawingRectangle(paint.Background.Left, paint.Background.Top, paint.Background.Width, paint.Background.Height),
            color: ToColor4(0xFF000000u | ((uint)paint.Background.Color & 0x00FFFFFFu)));

        if (paint.Selection is { Width: > 0, Height: > 0 } selection)
        {
            _spriteBatch.Draw(
                _whiteTexture,
                new DrawingRectangle(selection.Left, selection.Top, selection.Width, selection.Height),
                color: ToColor4(0xFF000000u | ((uint)selection.Color & 0x00FFFFFFu)));
        }
    }

    private int ResolveLegacyTextPromptEditStartTextX(UiTextInput input, DrawingRectangle inputRect)
    {
        int widthBeforeCaret = MeasureLegacyTextPromptSourcePrefixWidth(input, input.CaretIndex);
        input.StartTextX = LegacyDMessageTextRules.UpdateEditStartTextX(inputRect.Width, widthBeforeCaret, input.StartTextX);
        return input.StartTextX;
    }

    private string GetLegacyTextPromptEditDisplayText(UiTextInput input) =>
        LegacyDMessageTextRules.GetEditDisplayText(input.Text, input.IsPassword);

    private int MeasureLegacyTextPromptSourcePrefixWidth(UiTextInput input, int charIndex) =>
        LegacyDMessageTextRules.MeasureEditDisplayPrefixWidth(input.Text, charIndex, input.IsPassword);

    private int GetLegacyTextPromptEditCaretIndexFromPoint(UiTextInput input, DrawingRectangle inputRect, float logicalX)
    {
        if (input.Text.Length == 0)
            return 0;

        int startTextX = ResolveLegacyTextPromptEditStartTextX(input, inputRect);
        float targetX = logicalX - inputRect.Left + startTextX;
        if (targetX <= 0)
            return 0;

        return LegacyDMessageTextRules.GetEditCaretCharIndexFromClickX(
            input.Text,
            (int)MathF.Floor(targetX));
    }

    private void SetLegacyTextPromptEditCaretFromPoint(DrawingRectangle inputRect, Vector2 logical, bool extendSelection)
    {
        if (_uiTextPrompt == null)
            return;

        UiTextInput input = _uiTextPrompt.Input;
        int caretIndex = GetLegacyTextPromptEditCaretIndexFromPoint(input, inputRect, logical.X);
        input.SetCaretIndex(caretIndex, extendSelection);
        ResolveLegacyTextPromptEditStartTextX(input, inputRect);
        _uiFocusStartMs = Environment.TickCount64;
    }

    private void ShowLegacyTextPromptEditContextMenu(Vector2 logical, DrawingRectangle inputRect)
    {
        if (_uiTextPrompt == null ||
            !LegacyDMessageTextRules.ShouldShowEditContextMenu(_uiTextPrompt.Input.IsNumberOnly))
        {
            ClearTextPromptEditContextMenu();
            return;
        }

        UiTextInput input = _uiTextPrompt.Input;
        bool hasClipboardText = TryGetClipboardText(out string clipboardText) && clipboardText.Length > 0;
        for (int i = 0; i < LegacyDMessageTextRules.EditContextMenuItemCount; i++)
        {
            _uiTextPromptEditContextMenuEnabled[i] =
                LegacyDMessageTextRules.TryGetEditContextCommand(i, out LegacyDMessageEditContextCommand command) &&
                LegacyDMessageTextRules.IsEditContextCommandEnabled(command, input.HasSelection, input.Text.Length > 0, hasClipboardText);
        }

        MirLegacyHint hint = EnsureLegacyTextPromptEditContextMenuHint();
        int menuWidth = LegacyDMessageTextRules.EditContextMenuWidth;
        int menuHeight = LegacyDMessageTextRules.EditContextMenuHeight;
        int x = (int)MathF.Floor(logical.X);
        int y = (int)MathF.Floor(logical.Y) - menuHeight;
        if (_uiTextPromptEditContextMenuEdit != null)
        {
            _uiTextPromptEditContextMenuEdit.Left = inputRect.Left;
            _uiTextPromptEditContextMenuEdit.Top = inputRect.Top;
            _uiTextPromptEditContextMenuEdit.Width = inputRect.Width;
            _uiTextPromptEditContextMenuEdit.Height = inputRect.Height;
            _uiTextPromptEditContextMenuEdit.Visible = true;
        }

        int editSurfaceX = _uiTextPromptEditContextMenuEdit?.SurfaceX(_uiTextPromptEditContextMenuEdit.Left) ?? 0;
        int editSurfaceY = _uiTextPromptEditContextMenuEdit?.SurfaceY(_uiTextPromptEditContextMenuEdit.Top) ?? 0;

        hint.Left = x - editSurfaceX;
        hint.Top = y - editSurfaceY;
        hint.Width = menuWidth;
        hint.Height = menuHeight;
        hint.SetItems(CreateLegacyTextPromptEditContextMenuItems());
        _uiTextPromptEditContextMenuPressed = -1;
        if (_uiTextPromptEditContextMenuRoot != null)
            _uiTextPromptEditContextMenuRoot.Visible = true;
        hint.Visible = true;
        _uiTextPromptEditContextMenuSelected = GetLegacyTextPromptEditContextMenuItemIndex(logical);
        hint.ItemSelected = _uiTextPromptEditContextMenuSelected;
        if (_uiTextPromptEditContextMenuManager != null && _uiTextPromptEditContextMenuEdit != null)
            _uiTextPromptEditContextMenuManager.SetFocus(_uiTextPromptEditContextMenuEdit);
    }

    private MirLegacyHint EnsureLegacyTextPromptEditContextMenuHint()
    {
        if (_uiTextPromptEditContextMenuManager != null &&
            _uiTextPromptEditContextMenuRoot != null &&
            _uiTextPromptEditContextMenuEdit != null &&
            _uiTextPromptEditContextMenuHint != null)
        {
            return _uiTextPromptEditContextMenuHint;
        }

        var manager = new MirLegacyUiManager();
        var root = new MirLegacyUiControl(0, 0, 0, 0)
        {
            Visible = false,
            EnableFocus = true,
            DisableTransparent = true
        };
        var edit = new MirLegacyTextEdit(0, 0, 0, 0)
        {
            Visible = true,
            EnableFocus = true,
            RightClick = true,
            DisableTransparent = true
        };
        var hint = new MirLegacyHint(0, 0, LegacyDMessageTextRules.EditContextMenuWidth, LegacyDMessageTextRules.EditContextMenuHeight)
        {
            Visible = false,
            EnableFocus = true,
            Tag = 1,
            RightClick = true,
            ParentControl = edit,
            SelectionColor = LegacyDMessageTextRules.EditSelectionRgb,
            LineSpace2 = LegacyDMessageTextRules.EditContextMenuLineSpace,
            FontHeight = LegacyDMessageTextRules.EditContextMenuFontHeight,
            SelectionInsetX = LegacyDMessageTextRules.EditContextMenuSelectionInsetX,
            SelectionOffsetY = LegacyDMessageTextRules.EditContextMenuSelectionOffsetY,
            SelectionExtraHeight = LegacyDMessageTextRules.EditContextMenuSelectionExtraHeight
        };
        hint.SetItems(CreateLegacyTextPromptEditContextMenuItems());
        hint.ChangeSelected += (_, args) =>
        {
            _uiTextPromptEditContextMenuSelected = args.SelectedIndex;
            if (args.SelectedIndex < 0)
                return;

            ApplyLegacyTextPromptEditContextMenuSelection(args.SelectedIndex);
        };

        edit.AddChild(hint);
        root.AddChild(edit);
        manager.AddWindow(root);

        _uiTextPromptEditContextMenuManager = manager;
        _uiTextPromptEditContextMenuRoot = root;
        _uiTextPromptEditContextMenuEdit = edit;
        _uiTextPromptEditContextMenuHint = hint;
        return hint;
    }

    private IEnumerable<MirLegacyListItem> CreateLegacyTextPromptEditContextMenuItems()
    {
        int count = Math.Min(LegacyDMessageTextRules.EditContextMenuItemCount, LegacyTextPromptEditContextMenuCaptions.Length);
        for (int i = 0; i < count; i++)
        {
            bool enabled = i < _uiTextPromptEditContextMenuEnabled.Length && _uiTextPromptEditContextMenuEnabled[i];
            yield return new MirLegacyListItem(LegacyTextPromptEditContextMenuCaptions[i], disabled: !enabled);
        }
    }

    private bool TryGetClipboardText(out string text)
    {
        try
        {
            text = Clipboard.GetText();
            return true;
        }
        catch
        {
            text = string.Empty;
            return false;
        }
    }

    private int GetLegacyTextPromptEditContextMenuItemIndex(Vector2 logical)
    {
        if (!TryGetVisibleLegacyTextPromptEditContextMenu(out _, out DrawingRectangle rect) || !RectContains(rect, logical))
            return -1;

        return LegacyDMessageTextRules.GetEditContextMenuItemIndex(rect.Top, (int)MathF.Floor(logical.Y));
    }

    private bool IsLegacyTextPromptEditContextMenuVisible() =>
        TryGetVisibleLegacyTextPromptEditContextMenu(out _, out _);

    private bool TryGetVisibleLegacyTextPromptEditContextMenu(out MirLegacyHint hint, out DrawingRectangle rect)
    {
        hint = null!;
        rect = default;
        if (_uiTextPromptEditContextMenuManager == null ||
            _uiTextPromptEditContextMenuRoot?.Visible != true ||
            _uiTextPromptEditContextMenuEdit == null ||
            _uiTextPromptEditContextMenuHint == null)
        {
            return false;
        }

        foreach (MirLegacyUiControl control in _uiTextPromptEditContextMenuManager.EnumeratePaintOrder())
        {
            if (control is MirLegacyHint candidate &&
                candidate.Visible &&
                ReferenceEquals(candidate, _uiTextPromptEditContextMenuHint) &&
                ReferenceEquals(candidate.ParentControl, _uiTextPromptEditContextMenuEdit))
            {
                hint = candidate;
                rect = new DrawingRectangle(
                    candidate.SurfaceX(candidate.Left),
                    candidate.SurfaceY(candidate.Top),
                    candidate.Width,
                    candidate.Height);
                return true;
            }
        }

        return false;
    }

    private bool IsLegacyTextPromptEditContextMenuItemEnabled(int itemIndex) =>
        itemIndex >= 0 &&
        itemIndex < _uiTextPromptEditContextMenuEnabled.Length &&
        _uiTextPromptEditContextMenuEnabled[itemIndex];

    private void HandleLegacyTextPromptEditContextMenuMouseUp(Vector2 logical)
    {
        if (!TryGetVisibleLegacyTextPromptEditContextMenu(out MirLegacyHint hint, out DrawingRectangle rect))
        {
            _uiTextPromptEditContextMenuPressed = -1;
            ReleaseTextPromptPointerCapture();
            ClearTextPromptEditContextMenu();
            return;
        }

        int pressedIndex = _uiTextPromptEditContextMenuPressed;
        _uiTextPromptEditContextMenuPressed = -1;
        ReleaseTextPromptPointerCapture();

        int selectedIndex = RectContains(rect, logical)
            ? LegacyDMessageTextRules.GetEditContextMenuItemIndex(rect.Top, (int)MathF.Floor(logical.Y))
            : -1;
        _uiTextPromptEditContextMenuSelected = selectedIndex;
        hint.ItemSelected = selectedIndex;
        if (pressedIndex < 0)
            return;

        _uiTextPromptEditContextMenuManager?.MouseUp(
            MirLegacyMouseButton.Left,
            BuildChatLegacyMouseShift(left: true, right: false, ctrl: false),
            (int)MathF.Floor(logical.X),
            (int)MathF.Floor(logical.Y));

        if (!hint.Visible)
            ClearTextPromptEditContextMenu();
    }

    private bool TryHandleLegacyTextPromptEditContextMenuKeyDown(Keys keyCode, bool ctrl, bool alt, bool shift)
    {
        if (!TryGetVisibleLegacyTextPromptEditContextMenu(out MirLegacyHint hint, out _))
            return false;

        if (_uiTextPrompt == null || !IsLegacyTextPrompt(_uiTextPrompt) || IsLegacyGuildEditNoticeTextPrompt(_uiTextPrompt))
        {
            ClearTextPromptEditContextMenu();
            return false;
        }

        if (ctrl || alt)
            return false;

        if (keyCode == Keys.Escape)
        {
            ClearTextPromptEditContextMenu();
            _uiFocusStartMs = Environment.TickCount64;
            return true;
        }

        if (keyCode is Keys.Up or Keys.Down or Keys.PageUp or Keys.PageDown)
        {
            _uiTextPromptEditContextMenuManager?.SetFocus(_uiTextPromptEditContextMenuEdit);
            bool handled = _uiTextPromptEditContextMenuManager?.KeyDown(
                new MirLegacyKeyDownEventArgs((int)keyCode, BuildChatLegacyKeyShift(ctrl: false, shift))) ?? false;
            if (!handled)
            {
                hint.KeyDown(new MirLegacyKeyDownEventArgs(
                    (int)keyCode,
                    BuildChatLegacyKeyShift(ctrl: false, shift)));
            }

            _uiTextPromptEditContextMenuSelected = hint.ItemSelected;
            _uiFocusStartMs = Environment.TickCount64;
            return true;
        }

        if (keyCode == Keys.Enter)
        {
            _uiTextPromptEditContextMenuPressed = -1;
            bool handled = hint.ActivateSelected(
                MirLegacyMouseButton.Left,
                BuildChatLegacyKeyShift(ctrl: false, shift));
            if (handled && !hint.Visible)
                ClearTextPromptEditContextMenu();

            _uiFocusStartMs = Environment.TickCount64;
            return true;
        }

        return false;
    }

    private void ApplyLegacyTextPromptEditContextMenuSelection(int selectedIndex)
    {
        if (!IsLegacyTextPromptEditContextMenuItemEnabled(selectedIndex))
            return;

        if (LegacyDMessageTextRules.TryGetEditContextCommand(selectedIndex, out LegacyDMessageEditContextCommand command))
            ApplyLegacyTextPromptEditContextCommand(command);
    }

    private void ApplyLegacyTextPromptEditContextCommand(LegacyDMessageEditContextCommand command)
    {
        if (_uiTextPrompt == null ||
            !LegacyDMessageTextRules.ShouldShowEditContextMenu(_uiTextPrompt.Input.IsNumberOnly))
        {
            return;
        }

        UiTextInput input = _uiTextPrompt.Input;
        switch (command)
        {
            case LegacyDMessageEditContextCommand.Cut:
            {
                if (input.IsPassword)
                    break;

                string selected = input.CutSelectedText();
                if (!string.IsNullOrEmpty(selected))
                {
                    try { Clipboard.SetText(selected); } catch { /* ignore */ }
                }
                break;
            }
            case LegacyDMessageEditContextCommand.Copy:
            {
                if (input.IsPassword)
                    break;

                string selected = input.GetSelectedText();
                if (!string.IsNullOrEmpty(selected))
                {
                    try { Clipboard.SetText(selected); } catch { /* ignore */ }
                }
                break;
            }
            case LegacyDMessageEditContextCommand.Paste:
            {
                if (TryGetClipboardText(out string clip) && !string.IsNullOrEmpty(clip))
                    input.Append(clip);
                break;
            }
            case LegacyDMessageEditContextCommand.DeleteSelection:
                input.DeleteSelectedText();
                break;
            case LegacyDMessageEditContextCommand.SelectAll:
                input.SelectAll();
                break;
        }

        _uiFocusStartMs = Environment.TickCount64;
    }

    private bool TryDrawLegacyGuildEditNoticeTextPrompt(VulkanFrame frame, DrawingRectangle panel)
    {
        if (_spriteBatch == null || _uiTextPrompt == null)
            return false;

        _uiTextPromptGuildMemoRect = null;
        _uiTextPromptGuildOkRect = null;
        _uiTextPromptGuildCloseRect = null;

        string? wMainPath = TryEnsureLegacyDMessageWMainPath();
        if (string.IsNullOrWhiteSpace(wMainPath))
            return false;

        const int bgIndex = LegacyGuildWindowRules.EditWindowImageIndex;
        int okIndex = GetLegacyGuildEditNoticeButtonHitIndex(UiTextPromptResult.Ok);
        int closeIndex = GetLegacyGuildEditNoticeButtonHitIndex(UiTextPromptResult.Cancel);

        PrefetchArchiveImageCached(wMainPath, bgIndex);
        PrefetchArchiveImageCached(wMainPath, GetLegacyGuildEditNoticeButtonDrawIndex(UiTextPromptResult.Ok));
        PrefetchArchiveImageCached(wMainPath, GetLegacyGuildEditNoticeButtonDrawIndex(UiTextPromptResult.Cancel));

        if (!TryGetArchiveTextureCached(frame, wMainPath, bgIndex, out VulkanTexture2D bg) ||
            !TryGetArchiveTextureCached(frame, wMainPath, okIndex, out VulkanTexture2D okHitTexture) ||
            !TryGetArchiveTextureCached(frame, wMainPath, closeIndex, out VulkanTexture2D closeHitTexture))
        {
            return false;
        }

        int x = panel.Left + (panel.Width - bg.Width) / 2;
        int y = panel.Top + (panel.Height - bg.Height) / 2;
        DrawingRectangle rect = new(x, y, bg.Width, bg.Height);
        LegacyGuildWindowRules.TryGetEditWindowControlLayout(LegacyGuildEditWindowControl.Memo, out LegacyGuildEditWindowControlLayout memoLayout);
        LegacyGuildWindowRules.TryGetEditWindowControlLayout(LegacyGuildEditWindowControl.Ok, out LegacyGuildEditWindowControlLayout okLayout);
        LegacyGuildWindowRules.TryGetEditWindowControlLayout(LegacyGuildEditWindowControl.Close, out LegacyGuildEditWindowControlLayout closeLayout);
        DrawingRectangle memoRect = new(rect.Left + memoLayout.Left, rect.Top + memoLayout.Top, memoLayout.Width, memoLayout.Height);
        DrawingRectangle okRect = new(rect.Left + okLayout.Left, rect.Top + okLayout.Top, okHitTexture.Width, okHitTexture.Height);
        DrawingRectangle closeRect = new(rect.Left + closeLayout.Left, rect.Top + closeLayout.Top, closeHitTexture.Width, closeHitTexture.Height);

        _loginUiModalRect = rect;
        _uiTextPromptGuildMemoRect = memoRect;
        _uiTextPromptGuildOkRect = okRect;
        _uiTextPromptGuildCloseRect = closeRect;
        SyncLegacyGuildEditNoticeUiFromDraw(wMainPath);

        int okDrawIndex = GetLegacyGuildEditNoticeButtonDrawIndex(UiTextPromptResult.Ok);
        int closeDrawIndex = GetLegacyGuildEditNoticeButtonDrawIndex(UiTextPromptResult.Cancel);
        if (!TryGetArchiveTextureCached(frame, wMainPath, okDrawIndex, out VulkanTexture2D okTexture) ||
            !TryGetArchiveTextureCached(frame, wMainPath, closeDrawIndex, out VulkanTexture2D closeTexture))
        {
            return false;
        }

        _spriteBatch.Draw(bg, rect);

        if (_whiteTexture != null)
        {
            bool focused = ReferenceEquals(_uiFocusedInput, _uiTextPrompt.Input);
            Color4 border = focused ? new Color4(0.35f, 0.60f, 0.66f, 1f) : new Color4(0.10f, 0.10f, 0.10f, 1f);
            _spriteBatch.Draw(_whiteTexture, memoRect, color: new Color4(0f, 0f, 0f, 0.72f));
            _spriteBatch.Draw(_whiteTexture, new DrawingRectangle(memoRect.Left - 1, memoRect.Top - 1, memoRect.Width + 2, 1), color: border);
            _spriteBatch.Draw(_whiteTexture, new DrawingRectangle(memoRect.Left - 1, memoRect.Bottom, memoRect.Width + 2, 1), color: border);
            _spriteBatch.Draw(_whiteTexture, new DrawingRectangle(memoRect.Left - 1, memoRect.Top - 1, 1, memoRect.Height + 2), color: border);
            _spriteBatch.Draw(_whiteTexture, new DrawingRectangle(memoRect.Right, memoRect.Top - 1, 1, memoRect.Height + 2), color: border);

            const int lineH = LegacyGuildEditNoticeMemoLineHeight;
            UiTextInput input = _uiTextPrompt.Input;
            IReadOnlyList<LegacyGuildMemoVisualLine> lines = GetLegacyGuildEditNoticeMemoVisualLines(input.Text, memoRect);
            int maxLines = Math.Max(1, memoRect.Height / lineH);
            int maxTopLine = Math.Max(0, lines.Count - maxLines);
            _uiTextPromptGuildMemoTopLine = Math.Clamp(_uiTextPromptGuildMemoTopLine, 0, maxTopLine);

            if (focused && input.HasSelection && _textRenderer != null)
            {
                int selectionStart = input.SelectionStart;
                int selectionEnd = input.SelectionEnd;
                int firstVisibleLine = _uiTextPromptGuildMemoTopLine;
                int lastVisibleLine = Math.Min(lines.Count - 1, firstVisibleLine + maxLines - 1);
                int drawStartLine = Math.Max(FindLegacyGuildEditNoticeMemoVisualLine(lines, selectionStart), firstVisibleLine);
                int drawEndLine = Math.Min(FindLegacyGuildEditNoticeMemoVisualLine(lines, selectionEnd), lastVisibleLine);

                for (int lineIndex = drawStartLine; lineIndex <= drawEndLine; lineIndex++)
                {
                    LegacyGuildMemoVisualLine line = lines[Math.Clamp(lineIndex, 0, lines.Count - 1)];
                    int selectStartColumn = GetLegacyGuildEditNoticeMemoColumnFromIndex(line, Math.Max(selectionStart, line.StartIndex));
                    int selectEndColumn = GetLegacyGuildEditNoticeMemoColumnFromIndex(line, Math.Min(selectionEnd, line.EndIndex));
                    if (selectEndColumn <= selectStartColumn)
                        continue;

                    string beforeSelection = line.Text[..selectStartColumn];
                    string selectedLine = line.Text[..selectEndColumn];
                    int x0 = memoRect.Left + 4 + (int)MathF.Round(string.IsNullOrEmpty(beforeSelection) ? 0f : _textRenderer.MeasureTextWidth(beforeSelection));
                    int x1 = memoRect.Left + 4 + (int)MathF.Round(string.IsNullOrEmpty(selectedLine) ? 0f : _textRenderer.MeasureTextWidth(selectedLine));
                    x0 = Math.Clamp(x0, memoRect.Left + 4, memoRect.Right - 4);
                    x1 = Math.Clamp(x1, memoRect.Left + 4, memoRect.Right - 4);
                    if (x1 <= x0)
                        continue;

                    int ySel = memoRect.Top + 2 + ((lineIndex - _uiTextPromptGuildMemoTopLine) * lineH);
                    _spriteBatch.Draw(
                        _whiteTexture,
                        new DrawingRectangle(x0, ySel, x1 - x0, Math.Max(8, lineH - 2)),
                        color: new Color4(0.20f, 0.42f, 0.95f, 0.55f));
                }
            }

            bool caretOn = ((Environment.TickCount64 - _uiFocusStartMs) / 400) % 2 == 0;
            if (focused && caretOn && _textRenderer != null)
            {
                int caretLine = FindLegacyGuildEditNoticeMemoVisualLine(lines, input.CaretIndex);
                int caretColumn = GetLegacyGuildEditNoticeMemoColumnFromIndex(lines[caretLine], input.CaretIndex);
                int visibleIndex = caretLine - _uiTextPromptGuildMemoTopLine;
                if (visibleIndex >= 0 && visibleIndex < maxLines)
                {
                    string caretLineText = lines[Math.Clamp(caretLine, 0, lines.Count - 1)].Text;
                    string beforeCaret = caretLineText[..Math.Clamp(caretColumn, 0, caretLineText.Length)];
                    float textWidthBack = string.IsNullOrEmpty(beforeCaret) ? 0f : _textRenderer.MeasureTextWidth(beforeCaret);
                    int caretX = memoRect.Left + 4 + Math.Min(memoRect.Width - 8, (int)MathF.Round(textWidthBack) + 1);
                    int caretY = memoRect.Top + 2 + (visibleIndex * lineH);
                    _spriteBatch.Draw(_whiteTexture, new DrawingRectangle(caretX, caretY, 1, Math.Max(8, lineH - 2)), color: new Color4(1f, 1f, 1f, 1f));
                }
            }
        }

        _spriteBatch.Draw(okTexture, okRect);
        _spriteBatch.Draw(closeTexture, closeRect);

        _uiTextPromptFrameRendered = true;
        return true;
    }

    private void EnsureLegacyGuildEditNoticeUi()
    {
        if (_legacyGuildEditNoticeUiManager != null &&
            _legacyGuildEditNoticeWindow != null &&
            _legacyGuildEditNoticeMemoEdit != null &&
            _legacyGuildEditNoticeOkButton != null &&
            _legacyGuildEditNoticeCloseButton != null)
        {
            return;
        }

        LegacyGuildWindowRules.TryGetEditWindowControlLayout(LegacyGuildEditWindowControl.Memo, out LegacyGuildEditWindowControlLayout memoLayout);
        LegacyGuildWindowRules.TryGetEditWindowControlLayout(LegacyGuildEditWindowControl.Ok, out LegacyGuildEditWindowControlLayout okLayout);
        LegacyGuildWindowRules.TryGetEditWindowControlLayout(LegacyGuildEditWindowControl.Close, out LegacyGuildEditWindowControlLayout closeLayout);

        var manager = new MirLegacyUiManager();
        var window = new MirLegacyWindow(0, 0, 0, 0)
        {
            Visible = false,
            FaceIndex = LegacyGuildWindowRules.EditWindowImageIndex,
            EnableFocus = true,
            DisableTransparent = true
        };

        var memo = new MirLegacyTextEdit(memoLayout.Left, memoLayout.Top, memoLayout.Width, memoLayout.Height)
        {
            Visible = false,
            EnableFocus = true,
            RightClick = true,
            DisableTransparent = true,
            MaxLength = MirLegacyTextEdit.DefaultMaxLengthBytes
        };
        memo.MouseDowned += (_, _) =>
        {
            if (_uiTextPrompt != null)
                FocusField(_uiTextPrompt.Input);
        };
        window.AddChild(memo);

        var okButton = new MirLegacyButton(okLayout.Left, okLayout.Top, 0, 0)
        {
            Visible = false,
            FaceIndex = okLayout.ImageIndex,
            MoveIndex = okLayout.ImageIndex,
            DownIndex = okLayout.DownImageIndex,
            ClickThrottleMs = LegacyDMessageTextRules.ButtonClickThrottleMs,
            ClickSound = MirLegacyClickSound.Stone,
            DisableTransparent = true
        };
        okButton.ClickSoundRequested += (_, args) =>
        {
            if (args.Sound != MirLegacyClickSound.None)
                TryPlayLegacyClickSound(args.Sound);
        };
        okButton.Clicked += (_, _) => ResolveTextPrompt(UiTextPromptResult.Ok);
        window.AddChild(okButton);

        var closeButton = new MirLegacyButton(closeLayout.Left, closeLayout.Top, 0, 0)
        {
            Visible = false,
            FaceIndex = closeLayout.ImageIndex,
            MoveIndex = closeLayout.ImageIndex,
            DownIndex = closeLayout.DownImageIndex,
            ClickThrottleMs = LegacyDMessageTextRules.ButtonClickThrottleMs,
            ClickSound = MirLegacyClickSound.Stone,
            DisableTransparent = true
        };
        closeButton.ClickSoundRequested += (_, args) =>
        {
            if (args.Sound != MirLegacyClickSound.None)
                TryPlayLegacyClickSound(args.Sound);
        };
        closeButton.Clicked += (_, _) => ResolveTextPrompt(UiTextPromptResult.Cancel);
        window.AddChild(closeButton);

        manager.AddWindow(window);
        _legacyGuildEditNoticeUiManager = manager;
        _legacyGuildEditNoticeWindow = window;
        _legacyGuildEditNoticeMemoEdit = memo;
        _legacyGuildEditNoticeOkButton = okButton;
        _legacyGuildEditNoticeCloseButton = closeButton;
    }

    private void SyncLegacyGuildEditNoticeUiFromDraw(string? wMainPath = null)
    {
        EnsureLegacyGuildEditNoticeUi();
        if (_legacyGuildEditNoticeUiManager == null ||
            _legacyGuildEditNoticeWindow == null ||
            _legacyGuildEditNoticeMemoEdit == null ||
            _legacyGuildEditNoticeOkButton == null ||
            _legacyGuildEditNoticeCloseButton == null)
        {
            return;
        }

        bool visible = _uiTextPrompt != null &&
                       IsLegacyGuildEditNoticeTextPrompt(_uiTextPrompt) &&
                       _loginUiModalRect is { } rect;
        _legacyGuildEditNoticeWindow.Visible = visible;
        if (!visible)
        {
            HideLegacyGuildEditNoticeUi();
            return;
        }

        DrawingRectangle windowRect = _loginUiModalRect!.Value;
        _legacyGuildEditNoticeWindow.Left = windowRect.Left;
        _legacyGuildEditNoticeWindow.Top = windowRect.Top;
        _legacyGuildEditNoticeWindow.Width = windowRect.Width;
        _legacyGuildEditNoticeWindow.Height = windowRect.Height;
        _legacyGuildEditNoticeWindow.FaceIndex = LegacyGuildWindowRules.EditWindowImageIndex;

        LegacyGuildWindowRules.TryGetEditWindowControlLayout(LegacyGuildEditWindowControl.Memo, out LegacyGuildEditWindowControlLayout memoLayout);
        _legacyGuildEditNoticeMemoEdit.Visible = _uiTextPromptGuildMemoRect is { };
        _legacyGuildEditNoticeMemoEdit.Left = memoLayout.Left;
        _legacyGuildEditNoticeMemoEdit.Top = memoLayout.Top;
        _legacyGuildEditNoticeMemoEdit.Width = memoLayout.Width;
        _legacyGuildEditNoticeMemoEdit.Height = memoLayout.Height;
        _legacyGuildEditNoticeMemoEdit.Text = _uiTextPrompt?.Input.Text ?? string.Empty;

        SyncButton(
            _legacyGuildEditNoticeOkButton,
            LegacyGuildEditWindowControl.Ok,
            _uiTextPromptGuildOkRect);
        SyncButton(
            _legacyGuildEditNoticeCloseButton,
            LegacyGuildEditWindowControl.Close,
            _uiTextPromptGuildCloseRect);

        if (!string.IsNullOrWhiteSpace(wMainPath))
        {
            _legacyGuildEditNoticeWindow.HitMask = TryCreateArchiveHitMask(wMainPath, LegacyGuildWindowRules.EditWindowImageIndex);
            _legacyGuildEditNoticeWindow.DisableTransparent = _legacyGuildEditNoticeWindow.HitMask == null;
        }
        else if (_legacyGuildEditNoticeWindow.HitMask == null)
        {
            _legacyGuildEditNoticeWindow.DisableTransparent = true;
        }

        void SyncButton(MirLegacyButton button, LegacyGuildEditWindowControl control, DrawingRectangle? surfaceRect)
        {
            LegacyGuildWindowRules.TryGetEditWindowControlLayout(control, out LegacyGuildEditWindowControlLayout layout);
            button.Visible = surfaceRect is { };
            button.Left = layout.Left;
            button.Top = layout.Top;
            button.FaceIndex = layout.ImageIndex;
            button.MoveIndex = layout.ImageIndex;
            button.DownIndex = layout.DownImageIndex;
            if (surfaceRect is { } buttonRect)
            {
                button.Width = buttonRect.Width;
                button.Height = buttonRect.Height;
            }

            if (button.Visible && !string.IsNullOrWhiteSpace(wMainPath))
            {
                button.HitMask = TryCreateArchiveHitMask(wMainPath, layout.ImageIndex);
                button.DisableTransparent = button.HitMask == null;
            }
            else if (!button.Visible)
            {
                button.HitMask = null;
                button.DisableTransparent = true;
                button.ResetInteractionState(resetClickInv: false);
            }
            else if (button.HitMask == null)
            {
                button.DisableTransparent = true;
            }
        }
    }

    private void HideLegacyGuildEditNoticeUi()
    {
        if (_legacyGuildEditNoticeUiManager == null || _legacyGuildEditNoticeWindow == null)
            return;

        if (IsControlOrDescendant(_legacyGuildEditNoticeWindow, _legacyGuildEditNoticeUiManager.MouseCaptureControl))
            _legacyGuildEditNoticeUiManager.ReleaseCapture();
        if (IsControlOrDescendant(_legacyGuildEditNoticeWindow, _legacyGuildEditNoticeUiManager.FocusedControl))
            _legacyGuildEditNoticeUiManager.ReleaseFocus();

        _legacyGuildEditNoticeWindow.Visible = false;
        if (_legacyGuildEditNoticeMemoEdit != null)
            _legacyGuildEditNoticeMemoEdit.Visible = false;
        _legacyGuildEditNoticeOkButton?.ResetInteractionState();
        _legacyGuildEditNoticeCloseButton?.ResetInteractionState();
    }

    private bool DrawLoginUiModal(VulkanFrame frame, DrawingRectangle panel)
    {
        if (_spriteBatch == null || _loginUiModal == null)
            return false;

        UiModal modal = _loginUiModal;
        UiModalLayout layout = GetEffectiveModalLayout(modal);

        if (!TryGetLegacyDMessageDialogLayout(layout, panel, out DrawingRectangle rect, out LegacyDMessageDialogLayout legacy))
            return false;

        _loginUiModalRect = rect;

        string? wMainPath = TryEnsureLegacyDMessageWMainPath();
        if (string.IsNullOrWhiteSpace(wMainPath))
            return false;

        PrefetchArchiveImageCached(wMainPath, legacy.BackgroundImageIndex);
        if (!TryGetArchiveTextureCached(frame, wMainPath, legacy.BackgroundImageIndex, out VulkanTexture2D bg))
            return false;

        IReadOnlyList<LegacyDMessageButton> buttons = BuildLegacyDMessageButtons(modal.Buttons, rect, legacy);
        var buttonTextures = new List<(LegacyDMessageButton Button, VulkanTexture2D Texture)>(buttons.Count);
        foreach (LegacyDMessageButton button in buttons)
        {
            int drawIndex = GetLegacyDMessageButtonDrawIndex(button);
            PrefetchArchiveImageCached(wMainPath, drawIndex);
            if (!TryGetArchiveTextureCached(frame, wMainPath, drawIndex, out VulkanTexture2D buttonTexture))
                return false;

            buttonTextures.Add((button, buttonTexture));
        }

        _spriteBatch.Draw(bg, rect);
        _loginUiModalFrameRendered = true;

        foreach ((LegacyDMessageButton button, VulkanTexture2D buttonTexture) in buttonTextures)
            _spriteBatch.Draw(buttonTexture, button.Rect);

        return true;
    }

    private bool TryGetArchiveTextureCached(VulkanFrame frame, string archivePath, int imageIndex, out VulkanTexture2D texture)
    {
        if (archivePath.EndsWith(".wil", StringComparison.OrdinalIgnoreCase) ||
            archivePath.EndsWith(".wis", StringComparison.OrdinalIgnoreCase) ||
            archivePath.EndsWith(".wzl", StringComparison.OrdinalIgnoreCase))
        {
            texture = null!;
            if (_wilTextureCache == null)
                return false;

            var key = new WilImageKey(archivePath, imageIndex);
            if (_wilTextureCache.TryGet(key, out texture!))
                return true;

            if (_wilImageCache.TryGetImage(key, out WilImage image))
            {
                texture = _wilTextureCache.GetOrCreate(
                    key,
                    () => VulkanTexture2D.CreateFromBgra32(frame.Device, image.Bgra32, image.Width, image.Height));
                return true;
            }

            return false;
        }

        texture = null!;
        if (_dataTextureCache == null)
            return false;

        var dataKey = new PackDataImageKey(archivePath, imageIndex);
        if (_dataTextureCache.TryGet(dataKey, out texture!))
            return true;

        if (_packDataImageCache.TryGetImage(dataKey, out PackDataImage dataImage))
        {
            texture = _dataTextureCache.GetOrCreate(
                dataKey,
                () => VulkanTexture2D.CreateFromBgra32(frame.Device, dataImage.Bgra32, dataImage.Width, dataImage.Height, dataImage.IsRealPng));
            return true;
        }

        return false;
    }

    private void PrefetchArchiveImageCached(string archivePath, int imageIndex)
    {
        if (archivePath.EndsWith(".wil", StringComparison.OrdinalIgnoreCase) ||
            archivePath.EndsWith(".wis", StringComparison.OrdinalIgnoreCase) ||
            archivePath.EndsWith(".wzl", StringComparison.OrdinalIgnoreCase))
        {
            _ = _wilImageCache.GetImageAsyncFullPath(archivePath, imageIndex);
            return;
        }

        _ = _packDataImageCache.GetImageAsyncFullPath(archivePath, imageIndex);
    }

    private void AppendLoginUiText(VulkanViewTransform view)
    {
        if (!LoginUiVisible || _textRenderer == null)
            return;

        if (_loginUiClassicFrameRendered && AppendLoginUiTextClassic(view))
            return;

        if (ShouldSuppressLoginUiGenericFallback())
            return;

        DrawingRectangle full = new(0, 0, view.LogicalSize.Width, view.LogicalSize.Height);
        bool legacyTextPrompt = _uiTextPrompt != null && IsLegacyTextPrompt(_uiTextPrompt);
        bool classic = legacyTextPrompt && IsClassicLoginUiScreen(_loginUiScreen) && TryEnsureLoginUiArchives();
        DrawingRectangle panel = classic || _loginUiScreen == LoginUiScreen.None ? full : GetLoginUiPanelRect(view.LogicalSize);

        if (_loginUiScreen == LoginUiScreen.None)
        {
            if (_loginUiModal != null)
                AppendLoginUiModalText(panel, view);
            else if (_uiTextPrompt != null)
                AppendTextPromptText(panel, view);
            return;
        }

        if (ShouldSkipLoginUiGenericScreenFallback())
        {
            if (_loginUiModal != null)
                AppendLoginUiModalText(panel, view);
            else if (_uiTextPrompt != null)
                AppendTextPromptText(panel, view);
            return;
        }
    }

    private void AppendTextPromptText(DrawingRectangle panel, VulkanViewTransform view)
    {
        if (_uiTextPrompt == null || _textRenderer == null)
            return;

        if (IsLegacyTextPrompt(_uiTextPrompt))
        {
            AppendLegacyTextPromptText(panel, view);
            return;
        }

        const int pad = 14;

        bool hasCancel = TextPromptHasCancel(_uiTextPrompt.Buttons);
        bool hasAbort = TextPromptHasAbort(_uiTextPrompt.Buttons);
        GetTextPromptLayout(panel, hasCancel, hasAbort, out DrawingRectangle rect, out DrawingRectangle promptRect, out DrawingRectangle inputRect, out DrawingRectangle btnOk, out DrawingRectangle btnCancel, out DrawingRectangle btnAbort);

        Vector2 pTitle = view.ToBackBuffer(new Vector2(rect.X + pad, rect.Y + 10));
        _textRenderer.DrawText(_uiTextPrompt.Title, pTitle.X, pTitle.Y, new Color4(0.95f, 0.95f, 0.95f, 1));

        string msg = ClipMultiline(_uiTextPrompt.Prompt, maxLines: 6, maxCharsPerLine: 120);
        Vector2 pMsg = view.ToBackBuffer(new Vector2(promptRect.X + 2, promptRect.Y + 2));
        _textRenderer.DrawText(msg, pMsg.X, pMsg.Y, new Color4(0.9f, 0.9f, 0.9f, 1));

        Vector2 pInput = view.ToBackBuffer(new Vector2(inputRect.X + 6, inputRect.Y + 6));
        _textRenderer.DrawText(_uiTextPrompt.Input.GetDisplayText(), pInput.X, pInput.Y, new Color4(0.92f, 0.92f, 0.92f, 1));

        Vector2 pOk = view.ToBackBuffer(new Vector2(btnOk.X + 10, btnOk.Y + 6));
        _textRenderer.DrawText("确定", pOk.X, pOk.Y, new Color4(0.92f, 0.92f, 0.92f, 1));

        if (hasCancel)
        {
            Vector2 pCancel = view.ToBackBuffer(new Vector2(btnCancel.X + 10, btnCancel.Y + 6));
            _textRenderer.DrawText("取消", pCancel.X, pCancel.Y, new Color4(0.92f, 0.92f, 0.92f, 1));
        }

        if (hasAbort)
        {
            Vector2 pAbort = view.ToBackBuffer(new Vector2(btnAbort.X + 10, btnAbort.Y + 6));
            _textRenderer.DrawText("中止", pAbort.X, pAbort.Y, new Color4(0.92f, 0.92f, 0.92f, 1));
        }
    }

    private void AppendLegacyTextPromptText(DrawingRectangle panel, VulkanViewTransform view)
    {
        if (_uiTextPrompt == null || _textRenderer == null || !_uiTextPromptFrameRendered)
            return;

        if (IsLegacyGuildEditNoticeTextPrompt(_uiTextPrompt))
        {
            AppendLegacyGuildEditNoticeTextPromptText(view);
            return;
        }

        if (!TryGetLegacyTextPromptLayout(panel, out DrawingRectangle rect, out DrawingRectangle inputRect, out LegacyDMessageDialogLayout legacy))
            return;

        const int lineH = LegacyDMessageTextRules.LineHeight;
        int maxLines = Math.Max(1, (inputRect.Top - (rect.Top + legacy.MessageY)) / lineH);
        IReadOnlyList<LegacyDMessageVisualLine> lines = LegacyDMessageTextRules.BuildVisualLines(
            _uiTextPrompt.Prompt,
            rect.Left + legacy.MessageX,
            rect.Top + legacy.MessageY,
            maxLines);
        DrawLegacyDMessageVisualLines(lines, view);

        UiTextInput input = _uiTextPrompt.Input;
        int startTextX = ResolveLegacyTextPromptEditStartTextX(input, inputRect);
        LegacyDMessageEditSpan clipSpan = LegacyDMessageTextRules.GetEditTextClipSpan(
            inputRect.Left,
            inputRect.Top,
            inputRect.Width,
            inputRect.Height);
        Vector2 pInput = view.ToBackBuffer(new Vector2(
            LegacyDMessageTextRules.GetEditTextDrawLeft(inputRect.Left, startTextX),
            inputRect.Top));
        DrawingRectangle clipRect = view.ToBackBuffer(new DrawingRectangle(
            clipSpan.Left,
            clipSpan.Top,
            clipSpan.Width,
            clipSpan.Height));
        _textRenderer.DrawTextInRect(
            GetLegacyTextPromptEditDisplayText(input),
            pInput.X,
            pInput.Y,
            clipRect,
            ToColor4(0xFF000000u | (uint)LegacyDMessageTextRules.ForegroundRgb),
            LegacyDMessageTextRules.FontSizeDip,
            bold: false);

        bool focused = ReferenceEquals(_uiFocusedInput, _uiTextPrompt.Input);
        if (focused && input.HasSelection)
        {
            string displayText = GetLegacyTextPromptEditDisplayText(input);
            int selectionStartWidth = MeasureLegacyTextPromptSourcePrefixWidth(input, input.SelectionStart);
            int selectionEndWidth = MeasureLegacyTextPromptSourcePrefixWidth(input, input.SelectionEnd);
            if (LegacyDMessageTextRules.TryGetEditSelectionSpan(
                inputRect.Left,
                inputRect.Top,
                inputRect.Width,
                selectionStartWidth,
                selectionEndWidth,
                startTextX,
                out LegacyDMessageEditSpan selectedTextSpan))
            {
                DrawingRectangle selectedTextClip = view.ToBackBuffer(new DrawingRectangle(
                    selectedTextSpan.Left,
                    selectedTextSpan.Top,
                    selectedTextSpan.Width,
                    selectedTextSpan.Height));
                _textRenderer.DrawTextInRect(
                    displayText,
                    pInput.X,
                    pInput.Y,
                    selectedTextClip,
                    ToColor4(0xFF000000u | (uint)LegacyDMessageTextRules.EditSelectedTextRgb),
                    LegacyDMessageTextRules.FontSizeDip,
                    bold: false);
            }
        }

        AppendLegacyTextPromptEditContextMenuText(view);
    }

    private void AppendLegacyTextPromptEditContextMenuText(VulkanViewTransform view)
    {
        if (_textRenderer == null || !TryGetVisibleLegacyTextPromptEditContextMenu(out MirLegacyHint hint, out _))
            return;

        MirLegacyHintPaintLayout paint = hint.BuildPaintLayout();
        foreach (MirLegacyHintTextRun run in paint.TextRuns)
        {
            Vector2 p = view.ToBackBuffer(new Vector2(run.X, run.Y));
            _textRenderer.DrawText(
                run.Text,
                p.X,
                p.Y,
                ToColor4(0xFF000000u | ((uint)run.Color & 0x00FFFFFFu)),
                LegacyDMessageTextRules.FontSizeDip,
                bold: false);
        }
    }

    private void DrawLegacyDMessageVisualLines(IReadOnlyList<LegacyDMessageVisualLine> lines, VulkanViewTransform view)
    {
        foreach (LegacyDMessageVisualLine line in lines)
            DrawLegacyDMessageVisualLine(line, view);
    }

    private void DrawLegacyDMessageVisualLine(LegacyDMessageVisualLine line, VulkanViewTransform view)
    {
        if (_textRenderer == null || !line.DrawText)
            return;

        DrawLegacyText(
            view,
            line.Text,
            line.X,
            line.Y,
            ToColor4(0xFF000000u | (uint)LegacyDMessageTextRules.ForegroundRgb),
            ToColor4(0xFF000000u | (uint)LegacyDMessageTextRules.ShadowRgb),
            LegacyDMessageTextRules.FontSizeDip,
            fontBold: false,
            drawMode: LegacyDMessageTextRules.DrawMode);
    }

    private void AppendLegacyGuildEditNoticeTextPromptText(VulkanViewTransform view)
    {
        if (_uiTextPrompt == null || _textRenderer == null || _loginUiModalRect is not { } rect || _uiTextPromptGuildMemoRect is not { } memoRect)
            return;

        const int lineH = LegacyGuildEditNoticeMemoLineHeight;
        const int maxCharsPerLine = 120;
        IReadOnlyList<LegacyGuildMemoVisualLine> lines = GetLegacyGuildEditNoticeMemoVisualLines(_uiTextPrompt.Input.GetDisplayText(), memoRect);
        int maxLines = Math.Max(1, memoRect.Height / lineH);
        int maxTopLine = Math.Max(0, lines.Count - maxLines);
        _uiTextPromptGuildMemoTopLine = Math.Clamp(_uiTextPromptGuildMemoTopLine, 0, maxTopLine);
        int take = Math.Min(lines.Count - _uiTextPromptGuildMemoTopLine, maxLines);

        for (int i = 0; i < take; i++)
        {
            string line = lines[_uiTextPromptGuildMemoTopLine + i].Text;
            if (line.Length > maxCharsPerLine)
                line = line[..maxCharsPerLine] + "...";

            Vector2 pLine = view.ToBackBuffer(new Vector2(memoRect.Left + 4, memoRect.Top + 2 + (i * lineH)));
            _textRenderer.DrawText(line, pLine.X, pLine.Y, new Color4(0.95f, 0.95f, 0.95f, 1));
        }

        Vector2 pHintShadow = view.ToBackBuffer(new Vector2(
            rect.Left + LegacyGuildWindowRules.EditHintLeft + 1,
            rect.Top + LegacyGuildWindowRules.EditHintTop + 1));
        _textRenderer.DrawText(_uiTextPrompt.Prompt, pHintShadow.X, pHintShadow.Y, new Color4(0f, 0f, 0f, 1f));

        Vector2 pHint = view.ToBackBuffer(new Vector2(
            rect.Left + LegacyGuildWindowRules.EditHintLeft,
            rect.Top + LegacyGuildWindowRules.EditHintTop));
        _textRenderer.DrawText(_uiTextPrompt.Prompt, pHint.X, pHint.Y, new Color4(1f, 1f, 0f, 1f));
    }

    private bool TryHandleLoginUiMouseWheel(MouseEventArgs e)
    {
        if (_uiTextPrompt == null ||
            !IsLegacyGuildEditNoticeTextPrompt(_uiTextPrompt) ||
            _uiTextPromptGuildMemoRect is not { } memoRect ||
            e.Delta == 0 ||
            !TryGetLogicalPoint(e.Location, out Vector2 logical) ||
            !RectContains(memoRect, logical))
        {
            return false;
        }

        IReadOnlyList<LegacyGuildMemoVisualLine> lines = GetLegacyGuildEditNoticeMemoVisualLines(_uiTextPrompt.Input.GetDisplayText(), memoRect);
        int maxLines = Math.Max(1, memoRect.Height / LegacyGuildEditNoticeMemoLineHeight);
        int maxTopLine = Math.Max(0, lines.Count - maxLines);
        int direction = e.Delta > 0 ? -1 : 1;
        int nextTopLine = _uiTextPromptGuildMemoTopLine + (direction * LegacyGuildEditNoticeMemoWheelLines);
        _uiTextPromptGuildMemoTopLine = Math.Clamp(nextTopLine, 0, maxTopLine);
        FocusField(_uiTextPrompt.Input);
        return true;
    }

    private bool TryHandleLoginUiMouseMove(Vector2 logical)
    {
        if (TryUpdateLegacyDMessageModalButtonDownState(logical))
            return true;

        if (_loginUiModal != null)
            return true;

        if (TryUpdateLegacyTextPromptButtonDownState(logical))
            return true;

        if (TryGetVisibleLegacyTextPromptEditContextMenu(out MirLegacyHint contextMenuHint, out _))
        {
            MouseButtons buttons = Control.MouseButtons;
            _uiTextPromptEditContextMenuManager?.MouseMove(
                BuildChatLegacyMouseShift(
                    left: (buttons & MouseButtons.Left) != 0,
                    right: (buttons & MouseButtons.Right) != 0,
                    ctrl: (Control.ModifierKeys & Keys.Control) != 0),
                (int)MathF.Floor(logical.X),
                (int)MathF.Floor(logical.Y));
            _uiTextPromptEditContextMenuSelected = contextMenuHint.ItemSelected;
            return true;
        }

        if (_uiTextPromptLegacyEditSelecting)
        {
            if (_uiTextPrompt == null || IsLegacyGuildEditNoticeTextPrompt(_uiTextPrompt))
            {
                ReleaseTextPromptPointerCapture();
                return true;
            }

            bool leftButtonDown = (Control.MouseButtons & MouseButtons.Left) != 0;
            if (!leftButtonDown)
            {
                ReleaseTextPromptPointerCapture();
                return true;
            }

            Keys modifiers = Control.ModifierKeys;
            if (!LegacyDMessageTextRules.ShouldUpdateEditSelectionOnMouseMove(
                leftButtonDown,
                shiftKeyDown: (modifiers & Keys.Shift) != 0,
                controlKeyDown: (modifiers & Keys.Control) != 0,
                altKeyDown: (modifiers & Keys.Alt) != 0))
            {
                return true;
            }

            DrawingSize logicalSize = GetLoginUiLogicalSizeFallback();
            DrawingRectangle full = new(0, 0, logicalSize.Width, logicalSize.Height);
            bool legacyPrompt = IsLegacyTextPrompt(_uiTextPrompt);
            bool classic = ((legacyPrompt && _loginUiScreen == LoginUiScreen.None) || IsClassicLoginUiScreen(_loginUiScreen)) && TryEnsureLoginUiArchives();
            DrawingRectangle panel = classic || _loginUiScreen == LoginUiScreen.None
                ? full
                : GetLoginUiPanelRect(logicalSize);

            if (!TryGetLegacyTextPromptLayout(panel, out _, out DrawingRectangle inputRect, out _))
            {
                ReleaseTextPromptPointerCapture();
                return true;
            }

            SetLegacyTextPromptEditCaretFromPoint(inputRect, logical, extendSelection: true);
            return true;
        }

        if (!_uiTextPromptGuildMemoSelecting)
            return false;

        if (_uiTextPrompt == null ||
            !IsLegacyGuildEditNoticeTextPrompt(_uiTextPrompt) ||
            _uiTextPromptGuildMemoRect is not { } memoRect)
        {
            ReleaseTextPromptPointerCapture();
            return true;
        }

        if ((Control.MouseButtons & MouseButtons.Left) == 0)
        {
            ReleaseTextPromptPointerCapture();
            return true;
        }

        IReadOnlyList<LegacyGuildMemoVisualLine> lines = GetLegacyGuildEditNoticeMemoVisualLines(_uiTextPrompt.Input.Text, memoRect);
        int maxLines = Math.Max(1, memoRect.Height / LegacyGuildEditNoticeMemoLineHeight);
        int maxTopLine = Math.Max(0, lines.Count - maxLines);
        if (logical.Y < memoRect.Top)
            _uiTextPromptGuildMemoTopLine = Math.Max(0, _uiTextPromptGuildMemoTopLine - 1);
        else if (logical.Y >= memoRect.Bottom)
            _uiTextPromptGuildMemoTopLine = Math.Min(maxTopLine, _uiTextPromptGuildMemoTopLine + 1);

        SetLegacyGuildEditNoticeMemoCaretFromPoint(logical, extendSelection: true);
        EnsureLegacyGuildEditNoticeMemoCaretVisible();
        return true;
    }

    private bool TryUpdateLegacyDMessageModalButtonDownState(Vector2 logical)
    {
        if (!_loginUiModalPointerCaptured || _loginUiModal == null || _loginUiModalPressedResult is not { } pressedResult)
            return false;

        bool leftButtonDown = (Control.MouseButtons & MouseButtons.Left) != 0;
        bool stillInsideButton = leftButtonDown && IsLegacyDMessageModalButtonRealHit(_loginUiModal, pressedResult, logical);
        _loginUiModalDownResult = LegacyDMessageTextRules.ShouldKeepButtonDownOnMouseMove(
            leftButtonDown,
            mouseCaptured: true,
            startedOnButton: true,
            stillInsideButton)
            ? pressedResult
            : null;
        return true;
    }

    private bool IsLegacyDMessageModalButtonRealHit(UiModal modal, UiModalResult result, Vector2 logical)
    {
        DrawingSize logicalSize = GetLoginUiLogicalSizeFallback();
        DrawingRectangle full = new(0, 0, logicalSize.Width, logicalSize.Height);
        bool legacyPrompt = _uiTextPrompt != null && IsLegacyTextPrompt(_uiTextPrompt);
        bool classic = ((legacyPrompt && _loginUiScreen == LoginUiScreen.None) || IsClassicLoginUiScreen(_loginUiScreen)) && TryEnsureLoginUiArchives();
        DrawingRectangle panel = classic || _loginUiScreen == LoginUiScreen.None ? full : GetLoginUiPanelRect(logicalSize);
        UiModalLayout layout = GetEffectiveModalLayout(modal);

        if (!TryGetLegacyDMessageDialogLayout(layout, panel, out DrawingRectangle legacyRect, out LegacyDMessageDialogLayout legacy))
            return false;

        DrawingRectangle rect = _loginUiModalRect is { } last && last.Width > 0 && last.Height > 0 ? last : legacyRect;
        foreach (LegacyDMessageButton button in BuildLegacyDMessageButtons(modal.Buttons, rect, legacy))
        {
            if (button.Result == result)
                return IsLegacyDMessageButtonRealHit(button, logical);
        }

        return false;
    }

    private bool TryUpdateLegacyTextPromptButtonDownState(Vector2 logical)
    {
        if (!_uiTextPromptPointerCaptured || _uiTextPrompt == null || _uiTextPromptPressedResult is not { } pressedResult)
            return false;

        if (IsLegacyGuildEditNoticeTextPrompt(_uiTextPrompt) &&
            _legacyGuildEditNoticeUiManager?.MouseCaptureControl is MirLegacyButton)
        {
            _legacyGuildEditNoticeUiManager.MouseMove(
                BuildChatLegacyMouseShift(left: (Control.MouseButtons & MouseButtons.Left) != 0, right: false, ctrl: false),
                (int)MathF.Floor(logical.X),
                (int)MathF.Floor(logical.Y));
            _uiTextPromptDownResult = GetLegacyGuildEditNoticeCapturedResult() == pressedResult &&
                                      IsLegacyGuildEditNoticeButtonDowned(pressedResult)
                ? pressedResult
                : null;
            return true;
        }

        bool leftButtonDown = (Control.MouseButtons & MouseButtons.Left) != 0;
        bool stillInsideButton = leftButtonDown && IsLegacyTextPromptButtonRealHit(_uiTextPrompt, pressedResult, logical);
        _uiTextPromptDownResult = LegacyDMessageTextRules.ShouldKeepButtonDownOnMouseMove(
            leftButtonDown,
            mouseCaptured: true,
            startedOnButton: true,
            stillInsideButton)
            ? pressedResult
            : null;
        return true;
    }

    private bool IsLegacyTextPromptButtonRealHit(UiTextPrompt prompt, UiTextPromptResult result, Vector2 logical)
    {
        if (IsLegacyGuildEditNoticeTextPrompt(prompt))
        {
            DrawingRectangle? buttonRect = result == UiTextPromptResult.Ok
                ? _uiTextPromptGuildOkRect
                : result == UiTextPromptResult.Cancel ? _uiTextPromptGuildCloseRect : null;
            return buttonRect is { } guildButtonRect && IsLegacyGuildEditNoticeButtonRealHit(result, guildButtonRect, logical);
        }

        DrawingSize logicalSize = GetLoginUiLogicalSizeFallback();
        DrawingRectangle full = new(0, 0, logicalSize.Width, logicalSize.Height);
        bool legacyPrompt = IsLegacyTextPrompt(prompt);
        bool classic = ((legacyPrompt && _loginUiScreen == LoginUiScreen.None) || IsClassicLoginUiScreen(_loginUiScreen)) && TryEnsureLoginUiArchives();
        DrawingRectangle panel = classic || _loginUiScreen == LoginUiScreen.None
            ? full
            : GetLoginUiPanelRect(logicalSize);

        if (!TryGetLegacyTextPromptLayout(panel, out DrawingRectangle promptRect, out _, out LegacyDMessageDialogLayout legacy))
            return false;

        foreach (LegacyDMessageButton button in BuildLegacyTextPromptButtons(prompt.Buttons, promptRect, legacy))
        {
            if (ToTextPromptResult(button.Result) == result)
                return IsLegacyDMessageButtonRealHit(button, logical);
        }

        return false;
    }

    private void EnsureLegacyGuildEditNoticeMemoCaretVisible()
    {
        if (_uiTextPrompt == null ||
            !IsLegacyGuildEditNoticeTextPrompt(_uiTextPrompt) ||
            _uiTextPromptGuildMemoRect is not { } memoRect)
        {
            return;
        }

        IReadOnlyList<LegacyGuildMemoVisualLine> lines = GetLegacyGuildEditNoticeMemoVisualLines(_uiTextPrompt.Input.Text, memoRect);
        int maxLines = Math.Max(1, memoRect.Height / LegacyGuildEditNoticeMemoLineHeight);
        int maxTopLine = Math.Max(0, lines.Count - maxLines);
        int caretLine = FindLegacyGuildEditNoticeMemoVisualLine(lines, _uiTextPrompt.Input.CaretIndex);

        if (caretLine < _uiTextPromptGuildMemoTopLine)
            _uiTextPromptGuildMemoTopLine = caretLine;
        else if (caretLine >= _uiTextPromptGuildMemoTopLine + maxLines)
            _uiTextPromptGuildMemoTopLine = caretLine - maxLines + 1;

        _uiTextPromptGuildMemoTopLine = Math.Clamp(_uiTextPromptGuildMemoTopLine, 0, maxTopLine);
    }

    private void MoveLegacyGuildEditNoticeMemoCaretVertical(int delta, bool extendSelection = false)
    {
        if (_uiTextPrompt == null || !IsLegacyGuildEditNoticeTextPrompt(_uiTextPrompt) || delta == 0)
            return;

        UiTextInput input = _uiTextPrompt.Input;
        DrawingRectangle memoRect = _uiTextPromptGuildMemoRect ?? DrawingRectangle.Empty;
        IReadOnlyList<LegacyGuildMemoVisualLine> lines = GetLegacyGuildEditNoticeMemoVisualLines(input.Text, memoRect);
        int caretLine = FindLegacyGuildEditNoticeMemoVisualLine(lines, input.CaretIndex);
        int caretColumn = GetLegacyGuildEditNoticeMemoColumnFromIndex(lines[caretLine], input.CaretIndex);
        int targetLine = Math.Clamp(caretLine + delta, 0, lines.Count - 1);
        int targetColumn = Math.Min(caretColumn, lines[targetLine].Text.Length);
        input.SetCaretIndex(GetLegacyGuildEditNoticeMemoIndexFromVisualLineColumn(lines[targetLine], targetColumn), extendSelection);
        _uiFocusStartMs = Environment.TickCount64;
        EnsureLegacyGuildEditNoticeMemoCaretVisible();
    }

    private void MoveLegacyGuildEditNoticeMemoCaretPage(int direction, bool extendSelection = false)
    {
        if (_uiTextPrompt == null ||
            !IsLegacyGuildEditNoticeTextPrompt(_uiTextPrompt) ||
            _uiTextPromptGuildMemoRect is not { } memoRect ||
            direction == 0)
        {
            return;
        }

        int pageLines = Math.Max(1, (memoRect.Height / LegacyGuildEditNoticeMemoLineHeight) - 1);
        MoveLegacyGuildEditNoticeMemoCaretVertical(Math.Sign(direction) * pageLines, extendSelection);
    }

    private void SetLegacyGuildEditNoticeMemoCaretFromPoint(Vector2 logical, bool extendSelection = false)
    {
        if (_uiTextPrompt == null || _uiTextPromptGuildMemoRect is not { } memoRect)
            return;

        IReadOnlyList<LegacyGuildMemoVisualLine> lines = GetLegacyGuildEditNoticeMemoVisualLines(_uiTextPrompt.Input.Text, memoRect);
        int maxLines = Math.Max(1, memoRect.Height / LegacyGuildEditNoticeMemoLineHeight);
        int maxTopLine = Math.Max(0, lines.Count - maxLines);
        _uiTextPromptGuildMemoTopLine = Math.Clamp(_uiTextPromptGuildMemoTopLine, 0, maxTopLine);

        int visibleLine = Math.Clamp(
            (int)MathF.Floor((logical.Y - memoRect.Top - 2) / LegacyGuildEditNoticeMemoLineHeight),
            0,
            maxLines - 1);
        int targetLine = Math.Clamp(_uiTextPromptGuildMemoTopLine + visibleLine, 0, lines.Count - 1);
        int targetColumn = GetLegacyGuildEditNoticeMemoColumnFromX(lines[targetLine].Text, logical.X - memoRect.Left - 4);
        int caretIndex = GetLegacyGuildEditNoticeMemoIndexFromVisualLineColumn(lines[targetLine], targetColumn);
        _uiTextPrompt.Input.SetCaretIndex(caretIndex, extendSelection);
        _uiFocusStartMs = Environment.TickCount64;
    }

    private int GetLegacyGuildEditNoticeMemoColumnFromX(string line, float logicalX)
    {
        if (line.Length == 0 || logicalX <= 0)
            return 0;

        if (_textRenderer == null)
            return Math.Clamp((int)MathF.Round(logicalX / 8f), 0, line.Length);

        float previousWidth = 0f;
        for (int i = 1; i <= line.Length; i++)
        {
            float width = _textRenderer.MeasureTextWidth(line[..i]);
            if (logicalX < previousWidth + ((width - previousWidth) * 0.5f))
                return i - 1;

            previousWidth = width;
        }

        return line.Length;
    }

    private void AppendLoginUiModalText(DrawingRectangle panel, VulkanViewTransform view)
    {
        if (_loginUiModal == null || _textRenderer == null)
            return;

        UiModal modal = _loginUiModal;
        UiModalLayout layout = GetEffectiveModalLayout(modal);

        if (!_loginUiModalFrameRendered ||
            !TryGetLegacyDMessageDialogLayout(layout, panel, out DrawingRectangle legacyRect, out LegacyDMessageDialogLayout legacy))
        {
            return;
        }

        DrawingRectangle rect = _loginUiModalRect is { } last && last.Width > 0 && last.Height > 0 ? last : legacyRect;
        int maxLines = Math.Max(1, (legacy.ButtonY - legacy.MessageY) / LegacyDMessageTextRules.LineHeight);
        IReadOnlyList<LegacyDMessageVisualLine> lines = LegacyDMessageTextRules.BuildVisualLines(
            modal.Message,
            rect.Left + legacy.MessageX,
            rect.Top + legacy.MessageY,
            maxLines);
        DrawLegacyDMessageVisualLines(lines, view);
    }

    private static void GetTextPromptLayout(
        DrawingRectangle hostPanel,
        bool hasCancel,
        bool hasAbort,
        out DrawingRectangle rect,
        out DrawingRectangle promptRect,
        out DrawingRectangle inputRect,
        out DrawingRectangle btnOk,
        out DrawingRectangle btnCancel,
        out DrawingRectangle btnAbort)
    {
        const int pad = 14;
        const int btnH = 28;
        const int gap = 10;
        const int inputH = 28;

        int w = Math.Clamp(hostPanel.Width - 80, 420, 740);
        int h = 240;
        int x = hostPanel.X + (hostPanel.Width - w) / 2;
        int y = hostPanel.Y + (hostPanel.Height - h) / 2;

        rect = new DrawingRectangle(x, y, w, h);

        int btnW = 120;
        int yBtn = y + h - pad - btnH;
        int xBtnOk = x + w - pad - btnW;

        btnOk = new DrawingRectangle(xBtnOk, yBtn, btnW, btnH);
        btnCancel = new DrawingRectangle(xBtnOk - (btnW + gap), yBtn, btnW, btnH);
        btnAbort = new DrawingRectangle(
            xBtnOk - ((btnW + gap) * (hasCancel ? 2 : 1)),
            yBtn,
            btnW,
            btnH);

        int inputY = yBtn - gap - inputH;
        inputRect = new DrawingRectangle(x + pad, inputY, w - (pad * 2), inputH);

        int promptY = y + 46;
        int promptH = Math.Max(1, inputY - gap - promptY);
        promptRect = new DrawingRectangle(x + pad, promptY, w - (pad * 2), promptH);

        if (!hasCancel)
            btnCancel = default;

        if (!hasAbort)
            btnAbort = default;
    }

    private bool TryGetLegacyTextPromptLayout(
        DrawingRectangle hostPanel,
        out DrawingRectangle rect,
        out DrawingRectangle inputRect,
        out LegacyDMessageDialogLayout legacy)
    {
        if (!TryGetLegacyDMessageDialogLayout(UiModalLayout.Classic1, hostPanel, out rect, out legacy))
        {
            inputRect = default;
            return false;
        }

        if (!LegacyDMessageTextRules.TryGetEditLayout(LegacyDMessageDialogSize.Normal, out LegacyDMessageEditLayout editLayout))
        {
            inputRect = default;
            return false;
        }

        inputRect = new DrawingRectangle(rect.Left + editLayout.Left, rect.Top + editLayout.Top, editLayout.Width, editLayout.Height);
        return true;
    }

    private static bool RectContains(DrawingRectangle rect, Vector2 logical) =>
        logical.X >= rect.Left && logical.X < rect.Right && logical.Y >= rect.Top && logical.Y < rect.Bottom;

    private DrawingSize GetLoginUiLogicalSizeFallback()
    {
        // Mirrors old MShare.pas startup defaults: SCREENWIDTH/SCREENHEIGHT begin at 800x600,
        // then ClMain.pas replaces them with the active client surface size.
        return LegacyLoginUiLogicalSizeRules.Resolve(_lastLogicalSize, _renderControl.ClientSize);
    }

    private void FocusField(UiTextInput field)
    {
        _uiFocusedInput = field;
        _uiFocusStartMs = Environment.TickCount64;
        EnsureActiveClassicLegacyUi(GetLoginUiLogicalSizeFallback());
        SyncActiveClassicLegacyFocusFromUi();
        FocusRenderControlForLoginInput("FocusField");
        UpdateLoginImeProxyState(focusRequested: ReferenceEquals(field, _uiNewCharName));
        AppendLoginInputDebug($"FocusField field={field.Label} screen={_loginUiScreen} renderFocused={_renderControl.Focused} renderCanFocus={_renderControl.CanFocus}");
    }

    private void PrefillAndShowChangePassword()
    {
        _uiChangePwdAccount.Set(_uiLoginAccount.GetTrimmed());
        _uiChangePwdOld.Clear();
        _uiChangePwdNew.Clear();
        _uiChangePwdConfirm.Clear();
        ShowLoginUi(LoginUiScreen.ChangePassword);
    }

    private void PrefillAndShowRegister()
    {
        ClearRegisterFields();
        ShowLoginUi(LoginUiScreen.Register);
    }

    private void ClearRegisterFields()
    {
        _uiAccAccount.Clear();
        _uiAccPassword.Clear();
        _uiAccConfirm.Clear();
        _uiAccUserName.Clear();
        _uiAccSsNo.Clear();
        _uiAccQuiz1.Clear();
        _uiAccAnswer1.Clear();
        _uiAccQuiz2.Clear();
        _uiAccAnswer2.Clear();
        _uiAccBirthDay.Clear();
        _uiAccPhone.Clear();
        _uiAccMobilePhone.Clear();
        _uiAccEmail.Clear();
    }

    private void ApplyRegisterRetryEntry(MirAccountFullEntry entry)
    {
        _uiAccAccount.Clear();
        _uiAccPassword.Clear();
        _uiAccConfirm.Clear();
        _uiAccUserName.Set(entry.UserName);
        _uiAccSsNo.Set(entry.SSNo);
        _uiAccQuiz1.Set(entry.Quiz1);
        _uiAccAnswer1.Set(entry.Answer1);
        _uiAccQuiz2.Set(entry.Quiz2);
        _uiAccAnswer2.Set(entry.Answer2);
        _uiAccBirthDay.Set(entry.BirthDay);
        _uiAccPhone.Set(entry.Phone);
        _uiAccMobilePhone.Set(entry.MobilePhone);
        _uiAccEmail.Set(entry.EMail);
    }

    private void PrefillAndShowUpdateAccount()
    {
        _uiAccAccount.Set(_uiLoginAccount.GetTrimmed());
        _uiAccPassword.Set(_uiLoginPassword.GetTrimmed());
        _uiAccConfirm.Clear();
        _uiAccUserName.Clear();
        _uiAccSsNo.Clear();
        _uiAccQuiz1.Clear();
        _uiAccAnswer1.Clear();
        _uiAccQuiz2.Clear();
        _uiAccAnswer2.Clear();
        _uiAccBirthDay.Clear();
        _uiAccPhone.Clear();
        _uiAccMobilePhone.Clear();
        _uiAccEmail.Clear();
        ShowLoginUi(LoginUiScreen.UpdateAccount);
    }

    private void PrefillAndShowUpdateAccount(MirAccountFullEntry entry)
    {
        string account = string.IsNullOrWhiteSpace(entry.Account)
            ? _uiLoginAccount.GetTrimmed()
            : entry.Account.Trim();
        string password = string.IsNullOrEmpty(entry.Password)
            ? _uiLoginPassword.GetTrimmed()
            : entry.Password;

        _uiLoginAccount.Set(account.ToLowerInvariant());
        _uiLoginPassword.Set(password);
        _uiAccAccount.Set(account.ToLowerInvariant());
        _uiAccPassword.Set(password);
        _uiAccConfirm.Set(password);
        _uiAccUserName.Set(entry.UserName);
        _uiAccSsNo.Set(entry.SSNo);
        _uiAccQuiz1.Set(entry.Quiz1);
        _uiAccAnswer1.Set(entry.Answer1);
        _uiAccQuiz2.Set(entry.Quiz2);
        _uiAccAnswer2.Set(entry.Answer2);
        _uiAccBirthDay.Set(entry.BirthDay);
        _uiAccPhone.Set(entry.Phone);
        _uiAccMobilePhone.Set(entry.MobilePhone);
        _uiAccEmail.Set(entry.EMail);
        ShowLoginUi(LoginUiScreen.UpdateAccount);
    }

    private async Task<bool> TryHandleLoginUiMouseDownAsync(Vector2 logical, bool left, bool right)
    {
        if (!LoginUiVisible)
            return false;

        if (!left && !right)
            return true;

        DrawingSize logicalSize = GetLoginUiLogicalSizeFallback();
        DrawingRectangle full = new(0, 0, logicalSize.Width, logicalSize.Height);

        bool classic = IsClassicLoginUiScreen(_loginUiScreen) && TryEnsureLoginUiArchives();
        DrawingRectangle panel = classic || _loginUiScreen == LoginUiScreen.None ? full : GetLoginUiPanelRect(logicalSize);

        if (_loginUiModal != null)
        {
            HandleLoginUiModalMouseDown(panel, logical, left);
            return true;
        }

        if (_uiTextPrompt != null)
        {
            HandleTextPromptClick(panel, logical, left, right);
            return true;
        }

        if (classic)
        {
            bool consumed = await TryHandleLoginUiMouseDownClassicAsync(logical, left, right).ConfigureAwait(true);
            if (consumed)
                return true;
        }

        if (ShouldSuppressLoginUiGenericFallback())
            return true;

        if (ShouldSkipLoginUiGenericScreenFallback())
            return true;

        return true;
    }

    private void HandleLoginUiModalMouseDown(DrawingRectangle panel, Vector2 logical, bool left)
    {
        if (!left || _loginUiModal == null)
            return;

        UiModal modal = _loginUiModal;
        UiModalLayout layout = GetEffectiveModalLayout(modal);

        _loginUiModalPressedResult = null;
        _loginUiModalDownResult = null;
        _loginUiModalThrottledResult = null;
        ReleaseLoginUiModalPointerCapture();

        if (!_loginUiModalFrameRendered ||
            !TryGetLegacyDMessageDialogLayout(layout, panel, out DrawingRectangle legacyRect, out LegacyDMessageDialogLayout legacy))
        {
            return;
        }

        DrawingRectangle rect = _loginUiModalRect is { } last && last.Width > 0 && last.Height > 0 ? last : legacyRect;
        foreach (LegacyDMessageButton button in BuildLegacyDMessageButtons(modal.Buttons, rect, legacy))
        {
            if (IsLegacyDMessageButtonRealHit(button, logical))
            {
                if (IsLegacyDMessageButtonClickThrottled(button.Result, Environment.TickCount64))
                {
                    _loginUiModalThrottledResult = button.Result;
                    break;
                }

                _loginUiModalPressedResult = button.Result;
                _loginUiModalDownResult = button.Result;
                CaptureLoginUiModalPointer();
                break;
            }
        }
    }

    private bool TryHandleLoginUiMouseDoubleClick(Vector2 logical)
    {
        if (_loginUiModal != null || _uiTextPrompt != null)
            return false;

        if (!IsClassicLoginUiScreen(_loginUiScreen) || !TryEnsureLoginUiArchives())
            return false;

        EnsureActiveClassicLegacyUi(GetLoginUiLogicalSizeFallback());

        MirLegacyUiManager? manager = _loginUiScreen switch
        {
            LoginUiScreen.Login => _classicLoginLegacyUiManager,
            LoginUiScreen.ChangePassword => _classicChangePasswordLegacyUiManager,
            LoginUiScreen.Register or LoginUiScreen.UpdateAccount => _classicNewAccountLegacyUiManager,
            LoginUiScreen.SelectServer => _classicSelectServerLegacyUiManager,
            LoginUiScreen.SelectCharacter => _classicSelectCharacterLegacyUiManager,
            LoginUiScreen.CreateCharacter => _classicCreateCharacterLegacyUiManager,
            LoginUiScreen.RestoreDeletedCharacter => _classicRestoreDeletedLegacyUiManager,
            _ => null
        };

        if (manager == null)
            return false;

        return manager.DblClick((int)logical.X, (int)logical.Y);
    }

    private MirLegacyUiManager? GetClassicLoginUiManagerForScreen(LoginUiScreen screen) =>
        screen switch
        {
            LoginUiScreen.Login => _classicLoginLegacyUiManager,
            LoginUiScreen.ChangePassword => _classicChangePasswordLegacyUiManager,
            LoginUiScreen.Register or LoginUiScreen.UpdateAccount => _classicNewAccountLegacyUiManager,
            LoginUiScreen.SelectServer => _classicSelectServerLegacyUiManager,
            LoginUiScreen.SelectCharacter => _classicSelectCharacterLegacyUiManager,
            LoginUiScreen.CreateCharacter => _classicCreateCharacterLegacyUiManager,
            LoginUiScreen.RestoreDeletedCharacter => _classicRestoreDeletedLegacyUiManager,
            _ => null
        };

    private void HandleLoginUiMouseUp(Vector2 logical, bool left, bool right)
    {
        if ((left || right) && TryHandleClassicLoginMouseUp(logical, left, right))
            return;

        if (right && TryHandleLegacyTextPromptRightMouseUp(logical))
            return;

        if (left && _uiTextPromptEditContextMenuPressed >= 0)
        {
            HandleLegacyTextPromptEditContextMenuMouseUp(logical);
            return;
        }

        if (left && _uiTextPromptLegacyEditSelecting)
        {
            if (_uiTextPrompt != null && !IsLegacyGuildEditNoticeTextPrompt(_uiTextPrompt))
            {
                DrawingSize promptLogicalSize = GetLoginUiLogicalSizeFallback();
                DrawingRectangle promptFull = new(0, 0, promptLogicalSize.Width, promptLogicalSize.Height);
                bool promptLegacy = IsLegacyTextPrompt(_uiTextPrompt);
                bool promptClassic = ((promptLegacy && _loginUiScreen == LoginUiScreen.None) || IsClassicLoginUiScreen(_loginUiScreen)) && TryEnsureLoginUiArchives();
                DrawingRectangle promptPanel = promptClassic || _loginUiScreen == LoginUiScreen.None
                    ? promptFull
                    : GetLoginUiPanelRect(promptLogicalSize);

                if (TryGetLegacyTextPromptLayout(promptPanel, out _, out DrawingRectangle inputRect, out _))
                    SetLegacyTextPromptEditCaretFromPoint(inputRect, logical, extendSelection: true);
            }

            ReleaseTextPromptPointerCapture();
            return;
        }

        if (left && _uiTextPromptGuildMemoSelecting)
        {
            ReleaseTextPromptPointerCapture();
            return;
        }

        if (left && _uiTextPrompt != null && (_uiTextPromptPressedResult != null || _uiTextPromptThrottledResult != null))
        {
            HandleTextPromptMouseUp(logical);
            return;
        }

        if (!left || _loginUiModal == null || (_loginUiModalPressedResult == null && _loginUiModalThrottledResult == null))
            return;

        UiModal modal = _loginUiModal;
        DrawingSize logicalSize = GetLoginUiLogicalSizeFallback();
        DrawingRectangle full = new(0, 0, logicalSize.Width, logicalSize.Height);
        bool legacyPrompt = _uiTextPrompt != null && IsLegacyTextPrompt(_uiTextPrompt);
        bool classic = ((legacyPrompt && _loginUiScreen == LoginUiScreen.None) || IsClassicLoginUiScreen(_loginUiScreen)) && TryEnsureLoginUiArchives();
        DrawingRectangle panel = classic || _loginUiScreen == LoginUiScreen.None ? full : GetLoginUiPanelRect(logicalSize);
        UiModalLayout layout = GetEffectiveModalLayout(modal);

        if (!TryGetLegacyDMessageDialogLayout(layout, panel, out DrawingRectangle legacyRect, out LegacyDMessageDialogLayout legacy))
        {
            _loginUiModalPressedResult = null;
            _loginUiModalThrottledResult = null;
            ReleaseLoginUiModalPointerCapture();
            return;
        }

        UiModalResult? pressedResult = _loginUiModalPressedResult;
        UiModalResult? throttledResult = _loginUiModalThrottledResult;
        _loginUiModalPressedResult = null;
        _loginUiModalThrottledResult = null;
        ReleaseLoginUiModalPointerCapture();

        if (!_loginUiModalFrameRendered)
            return;

        DrawingRectangle rect = _loginUiModalRect is { } last && last.Width > 0 && last.Height > 0 ? last : legacyRect;
        foreach (LegacyDMessageButton button in BuildLegacyDMessageButtons(modal.Buttons, rect, legacy))
        {
            if (throttledResult == button.Result && IsLegacyDMessageButtonRealHit(button, logical))
            {
                SetLegacyDMessageButtonClickInv(button.Result, 0);
                return;
            }

            if (pressedResult == button.Result && IsLegacyDMessageButtonRealHit(button, logical))
            {
                long nowMs = Environment.TickCount64;
                if (IsLegacyDMessageButtonClickThrottled(button.Result, nowMs))
                {
                    SetLegacyDMessageButtonClickInv(button.Result, 0);
                    return;
                }

                SetLegacyDMessageButtonClickInv(button.Result, nowMs);
                TryPlayLegacyClickSound(MirLegacyClickSound.Stone);
                ResolveModalResult(button.Result);
                break;
            }
        }
    }

    private bool TryHandleLegacyTextPromptRightMouseUp(Vector2 logical)
    {
        if (_uiTextPrompt == null ||
            !IsLegacyTextPrompt(_uiTextPrompt) ||
            IsLegacyGuildEditNoticeTextPrompt(_uiTextPrompt))
        {
            return false;
        }

        if (!_uiTextPromptFrameRendered)
            return true;

        DrawingSize logicalSize = GetLoginUiLogicalSizeFallback();
        DrawingRectangle full = new(0, 0, logicalSize.Width, logicalSize.Height);
        bool promptLegacy = IsLegacyTextPrompt(_uiTextPrompt);
        bool classic = ((promptLegacy && _loginUiScreen == LoginUiScreen.None) || IsClassicLoginUiScreen(_loginUiScreen)) && TryEnsureLoginUiArchives();
        DrawingRectangle panel = classic || _loginUiScreen == LoginUiScreen.None
            ? full
            : GetLoginUiPanelRect(logicalSize);

        if (!TryGetLegacyTextPromptLayout(panel, out _, out DrawingRectangle inputRect, out _))
            return true;

        ClearTextPromptEditContextMenu();
        if (!RectContains(inputRect, logical))
            return true;

        FocusField(_uiTextPrompt.Input);
        if (LegacyDMessageTextRules.ShouldOpenEditContextMenuOnMouseUp(
            rightButton: true,
            numberOnly: _uiTextPrompt.Input.IsNumberOnly))
        {
            ShowLegacyTextPromptEditContextMenu(logical, inputRect);
        }

        return true;
    }

    private void HandleTextPromptClick(DrawingRectangle panel, Vector2 logical, bool left, bool right)
    {
        if ((!left && !right) || _uiTextPrompt == null)
            return;

        if (IsLegacyTextPrompt(_uiTextPrompt))
        {
            HandleLegacyTextPromptMouseDown(panel, logical, left, right);
            return;
        }

        if (!left)
            return;

        bool hasCancel = TextPromptHasCancel(_uiTextPrompt.Buttons);
        bool hasAbort = TextPromptHasAbort(_uiTextPrompt.Buttons);
        GetTextPromptLayout(panel, hasCancel, hasAbort, out DrawingRectangle rect, out _, out DrawingRectangle inputRect, out DrawingRectangle btnOk, out DrawingRectangle btnCancel, out DrawingRectangle btnAbort);

        if (!RectContains(rect, logical))
            return;

        if (RectContains(inputRect, logical))
        {
            FocusField(_uiTextPrompt.Input);
            return;
        }

        if (RectContains(btnOk, logical))
        {
            ResolveTextPrompt(UiTextPromptResult.Ok);
            return;
        }

        if (hasCancel && RectContains(btnCancel, logical))
        {
            ResolveTextPrompt(UiTextPromptResult.Cancel);
            return;
        }

        if (hasAbort && RectContains(btnAbort, logical))
            ResolveTextPrompt(UiTextPromptResult.Abort);
    }

    private void HandleLegacyTextPromptMouseDown(DrawingRectangle panel, Vector2 logical, bool left, bool right)
    {
        if (_uiTextPrompt == null || !IsLegacyTextPrompt(_uiTextPrompt))
            return;

        _uiTextPromptPressedResult = null;
        _uiTextPromptDownResult = null;
        _uiTextPromptThrottledResult = null;
        ReleaseTextPromptPointerCapture();

        if (!_uiTextPromptFrameRendered)
            return;

        if (IsLegacyGuildEditNoticeTextPrompt(_uiTextPrompt))
        {
            HandleLegacyGuildEditNoticeTextPromptMouseDown(logical);
            return;
        }

        if (!TryGetLegacyTextPromptLayout(panel, out DrawingRectangle rect, out DrawingRectangle inputRect, out LegacyDMessageDialogLayout legacy))
            return;

        if (TryGetVisibleLegacyTextPromptEditContextMenu(out MirLegacyHint contextMenuHint, out DrawingRectangle contextMenuRect))
        {
            if (left)
            {
                int itemIndex = RectContains(contextMenuRect, logical)
                    ? LegacyDMessageTextRules.GetEditContextMenuItemIndex(contextMenuRect.Top, (int)MathF.Floor(logical.Y))
                    : -1;
                _uiTextPromptEditContextMenuSelected = itemIndex;
                contextMenuHint.ItemSelected = itemIndex;
                if (RectContains(contextMenuRect, logical))
                {
                    _uiTextPromptEditContextMenuPressed = Math.Max(itemIndex, 0);
                    _uiTextPromptEditContextMenuManager?.MouseDown(
                        MirLegacyMouseButton.Left,
                        BuildChatLegacyMouseShift(left: true, right: false, ctrl: false),
                        (int)MathF.Floor(logical.X),
                        (int)MathF.Floor(logical.Y));
                    CaptureTextPromptPointer();
                    return;
                }

                ClearTextPromptEditContextMenu();
            }
            else if (right)
            {
                return;
            }
        }

        if (right)
        {
            if (RectContains(inputRect, logical))
            {
                FocusField(_uiTextPrompt.Input);
            }
            return;
        }

        if (!left)
            return;

        if (RectContains(inputRect, logical))
        {
            ClearTextPromptEditContextMenu();
            FocusField(_uiTextPrompt.Input);
            SetLegacyTextPromptEditCaretFromPoint(inputRect, logical, extendSelection: false);
            _uiTextPromptLegacyEditSelecting = true;
            CaptureTextPromptPointer();
            return;
        }

        ClearTextPromptEditContextMenu();
        foreach (LegacyDMessageButton button in BuildLegacyTextPromptButtons(_uiTextPrompt.Buttons, rect, legacy))
        {
            UiTextPromptResult textResult = ToTextPromptResult(button.Result);
            if (IsLegacyDMessageButtonRealHit(button, logical))
            {
                if (IsLegacyDMessageButtonClickThrottled(button.Result, Environment.TickCount64))
                {
                    _uiTextPromptThrottledResult = textResult;
                    break;
                }

                _uiTextPromptPressedResult = textResult;
                _uiTextPromptDownResult = textResult;
                CaptureTextPromptPointer();
                break;
            }
        }
    }

    private void HandleLegacyGuildEditNoticeTextPromptMouseDown(Vector2 logical)
    {
        if (_uiTextPrompt == null)
            return;

        SyncLegacyGuildEditNoticeUiFromDraw();

        if (_uiTextPromptGuildMemoRect is { } memoRect && RectContains(memoRect, logical))
        {
            _legacyGuildEditNoticeUiManager?.MouseDown(
                MirLegacyMouseButton.Left,
                BuildChatLegacyMouseShift(left: true, right: false, ctrl: false),
                (int)MathF.Floor(logical.X),
                (int)MathF.Floor(logical.Y));
            FocusField(_uiTextPrompt.Input);
            SetLegacyGuildEditNoticeMemoCaretFromPoint(logical, extendSelection: false);
            _uiTextPromptGuildMemoSelecting = true;
            CaptureTextPromptPointer();
            return;
        }

        if (TryGetLegacyGuildEditNoticeButtonAt(logical, out UiTextPromptResult textResult))
        {
            _legacyGuildEditNoticeUiManager?.MouseDown(
                MirLegacyMouseButton.Left,
                BuildChatLegacyMouseShift(left: true, right: false, ctrl: false),
                (int)MathF.Floor(logical.X),
                (int)MathF.Floor(logical.Y));
            if (_legacyGuildEditNoticeUiManager?.MouseCaptureControl is MirLegacyButton)
            {
                _uiTextPromptPressedResult = textResult;
                _uiTextPromptDownResult = IsLegacyGuildEditNoticeButtonDowned(textResult) ? textResult : null;
                CaptureTextPromptPointer();
            }
            else
            {
                _uiTextPromptThrottledResult = textResult;
            }
        }
    }

    private void HandleTextPromptMouseUp(Vector2 logical)
    {
        if (_uiTextPrompt == null || !IsLegacyTextPrompt(_uiTextPrompt))
        {
            _uiTextPromptPressedResult = null;
            _uiTextPromptThrottledResult = null;
            ReleaseTextPromptPointerCapture();
            return;
        }

        UiTextPrompt prompt = _uiTextPrompt;
        UiTextPromptResult? pressedResult = _uiTextPromptPressedResult;
        UiTextPromptResult? throttledResult = _uiTextPromptThrottledResult;
        _uiTextPromptPressedResult = null;
        _uiTextPromptThrottledResult = null;
        ReleaseTextPromptPointerCapture();

        if (!_uiTextPromptFrameRendered)
            return;

        if (IsLegacyGuildEditNoticeTextPrompt(prompt))
        {
            HandleLegacyGuildEditNoticeTextPromptMouseUp(logical, pressedResult, throttledResult);
            return;
        }

        DrawingSize logicalSize = GetLoginUiLogicalSizeFallback();
        DrawingRectangle full = new(0, 0, logicalSize.Width, logicalSize.Height);
        bool legacyPrompt = _uiTextPrompt != null && IsLegacyTextPrompt(_uiTextPrompt);
        bool classic = ((legacyPrompt && _loginUiScreen == LoginUiScreen.None) || IsClassicLoginUiScreen(_loginUiScreen)) && TryEnsureLoginUiArchives();
        DrawingRectangle panel = classic || _loginUiScreen == LoginUiScreen.None
            ? full
            : GetLoginUiPanelRect(logicalSize);

        if (!TryGetLegacyTextPromptLayout(panel, out DrawingRectangle rect, out _, out LegacyDMessageDialogLayout legacy))
            return;

        foreach (LegacyDMessageButton button in BuildLegacyTextPromptButtons(prompt.Buttons, rect, legacy))
        {
            UiTextPromptResult textResult = ToTextPromptResult(button.Result);
            if (throttledResult == textResult && IsLegacyDMessageButtonRealHit(button, logical))
            {
                SetLegacyDMessageButtonClickInv(button.Result, 0);
                return;
            }

            if (pressedResult == textResult && IsLegacyDMessageButtonRealHit(button, logical))
            {
                long nowMs = Environment.TickCount64;
                if (IsLegacyDMessageButtonClickThrottled(button.Result, nowMs))
                {
                    SetLegacyDMessageButtonClickInv(button.Result, 0);
                    return;
                }

                SetLegacyDMessageButtonClickInv(button.Result, nowMs);
                TryPlayLegacyClickSound(MirLegacyClickSound.Stone);
                ResolveTextPrompt(textResult);
                break;
            }
        }
    }

    private void HandleLegacyGuildEditNoticeTextPromptMouseUp(
        Vector2 logical,
        UiTextPromptResult? pressedResult,
        UiTextPromptResult? throttledResult)
    {
        SyncLegacyGuildEditNoticeUiFromDraw();
        if (_legacyGuildEditNoticeUiManager?.MouseCaptureControl is MirLegacyButton)
        {
            _legacyGuildEditNoticeUiManager.MouseUp(
                MirLegacyMouseButton.Left,
                BuildChatLegacyMouseShift(left: true, right: false, ctrl: false),
                (int)MathF.Floor(logical.X),
                (int)MathF.Floor(logical.Y));
            return;
        }

        if (_legacyGuildEditNoticeUiManager?.MouseCaptureControl is MirLegacyTextEdit)
            _legacyGuildEditNoticeUiManager.ReleaseCapture();
    }

    private bool TryGetLegacyGuildEditNoticeButtonAt(Vector2 logical, out UiTextPromptResult result)
    {
        if (_uiTextPromptGuildOkRect is { } okRect &&
            IsLegacyGuildEditNoticeButtonRealHit(UiTextPromptResult.Ok, okRect, logical))
        {
            result = UiTextPromptResult.Ok;
            return true;
        }

        if (_uiTextPromptGuildCloseRect is { } closeRect &&
            IsLegacyGuildEditNoticeButtonRealHit(UiTextPromptResult.Cancel, closeRect, logical))
        {
            result = UiTextPromptResult.Cancel;
            return true;
        }

        result = UiTextPromptResult.Cancel;
        return false;
    }

    private UiTextPromptResult? GetLegacyGuildEditNoticeCapturedResult()
    {
        if (ReferenceEquals(_legacyGuildEditNoticeUiManager?.MouseCaptureControl, _legacyGuildEditNoticeOkButton))
            return UiTextPromptResult.Ok;
        if (ReferenceEquals(_legacyGuildEditNoticeUiManager?.MouseCaptureControl, _legacyGuildEditNoticeCloseButton))
            return UiTextPromptResult.Cancel;

        return null;
    }

    private bool IsLegacyGuildEditNoticeButtonDowned(UiTextPromptResult result) =>
        result == UiTextPromptResult.Ok
            ? _legacyGuildEditNoticeOkButton?.Downed == true
            : _legacyGuildEditNoticeCloseButton?.Downed == true;

    private string? GetSelectedCharacterNameForUi()
    {
        if (_uiCharacters.Count == 0)
            return null;

        int idx = Math.Clamp(_uiCharacterSelectedIndex, 0, _uiCharacters.Count - 1);
        string name = _uiCharacters[idx].Name;
        return string.IsNullOrWhiteSpace(name) ? null : name.Trim();
    }

    private bool TryGetClassicDeleteCharacterName(out string name)
    {
        int slotIndex = MirLegacySelectCharacterRules.ResolveDeleteCharacterSlot(
            slot0Valid: LoginUiCharSlots[0].Info != null,
            slot0Selected: LoginUiCharSlots[0].Selected,
            slot0FreezeState: LoginUiCharSlots[0].FreezeState,
            slot0Name: LoginUiCharSlots[0].Name,
            slot1Valid: LoginUiCharSlots[1].Info != null,
            slot1Selected: LoginUiCharSlots[1].Selected,
            slot1FreezeState: LoginUiCharSlots[1].FreezeState,
            slot1Name: LoginUiCharSlots[1].Name);

        if ((uint)slotIndex > 1u)
        {
            name = string.Empty;
            return false;
        }

        name = LoginUiCharSlots[slotIndex].Name.Trim();
        return true;
    }

    private void CloseRestoreDeletedCharacterList()
    {
        _uiDeletedCharacters = Array.Empty<MirDeletedCharacterInfo>();
        _uiDeletedSelectedIndex = -1;
        ShowLoginUi(LoginUiScreen.SelectCharacter);
    }

    private async Task LoginUiOpenDeletedListAsync()
    {
        if (_loginFlowInProgress)
            return;

        long nowMs = Environment.TickCount64;
        if (!MirLegacySelectCharacterRules.CanSendRestoreDeletedQuery(nowMs, _uiDeletedCharactersQueryLastMs))
            return;

        _uiDeletedCharactersQueryLastMs = nowMs;

        CancellationToken token = _loginCts?.Token ?? CancellationToken.None;
        try
        {
            MirDeletedCharacterListResult list = await _session.QueryDeletedCharactersAsync(token).ConfigureAwait(true);
            if (list.Characters.Count == 0)
            {
                ShowModal("恢复角色", MirLegacySelectCharacterRules.QueryDeletedCharactersFailureMessage, UiModalButtons.Ok, _ => { });
                return;
            }

            _uiDeletedCharacters = list.Characters;
            _uiDeletedSelectedIndex = 0;
            ShowLoginUi(LoginUiScreen.RestoreDeletedCharacter);
        }
        catch (Exception ex)
        {
            ShowModal("恢复失败", ex.Message, UiModalButtons.Ok, _ => { });
        }
    }

    private async Task LoginUiDeleteSelectedCharacterAsync()
    {
        if (_loginFlowInProgress)
            return;

        string? name = GetSelectedCharacterNameForUi();
        if (string.IsNullOrWhiteSpace(name))
            return;

        if (string.IsNullOrWhiteSpace(_loginAccount) || _loginCertification == 0)
        {
            ShowModal("删除角色", "登录信息已失效，请返回重新登录。", UiModalButtons.Ok, __ => { _ = DisconnectAsync(DisconnectBehavior.PromptLogin); });
            return;
        }

        CancellationToken token = _loginCts?.Token ?? CancellationToken.None;
        try
        {
            MirCharacterListResult deleted = await _session.DeleteCharacterAsync(_loginAccount, _loginCertification, name, token).ConfigureAwait(true);
            ApplyCharacterListToUi(deleted.Characters);
            LoginUiSetCharacterList(deleted.Characters);
            SelectCharacterForLoginFlow(string.Empty);
            ShowLoginUi(LoginUiScreen.SelectCharacter);
        }
        catch (Exception ex)
        {
            ShowModal("删除失败", ex.Message, UiModalButtons.Ok, _ => { });
        }
    }

    // Vulkan login UI fully implemented; next patch wires it into Main.cs.
}

