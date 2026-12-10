using DrawingRectangle = System.Drawing.Rectangle;
using DrawingSize = System.Drawing.Size;
using System.Numerics;
using MirClient.Assets.PackData;
using MirClient.Assets.Wil;
using MirClient.Core;
using MirClient.Core.LegacyUi;
using MirClient.Core.Systems;
using MirClient.Protocol.Startup;
using MirClient.Rendering.Vulkan;
using System.Windows.Forms;

namespace MirClient;

internal partial class Main
{
    private enum LoginUiClassicClickKind
    {
        None = 0,

        FocusAccount = 1,
        FocusPassword = 2,
        LoginOk = 3,
        LoginNewAccount = 4,
        LoginChangePassword = 5,
        LoginClose = 6,

        ChangePwdFocusField = 50, // Index
        ChangePwdOk = 51,
        ChangePwdCancel = 52,

        NewAccountFocusField = 60, // Index
        NewAccountOk = 61,
        NewAccountCancel = 62,
        NewAccountClose = 63,

        ServerClose = 10,
        ServerSelect = 11, // Index

        CharSelect0 = 20,
        CharSelect1 = 21,
        CharStart = 22,
        CharNew = 23,
        CharErase = 24,
        CharRestoreDeleted = 25,
        CharExit = 26,

        RestoreClose = 30,
        RestoreConfirm = 31,
        RestoreSelectRow = 32, // Index

        CreateFocusName = 40,
        CreateClose = 41,
        CreateOk = 42,
        CreateJob = 43, // Index 0..2
        CreateSex = 44, // Index 0..1
        CreateHairPrev = 45,
        CreateHairNext = 46
    }

    private readonly struct LoginUiClassicClickPoint(LoginUiClassicClickKind kind, DrawingRectangle rect, int index = 0)
    {
        public LoginUiClassicClickKind Kind { get; } = kind;
        public DrawingRectangle Rect { get; } = rect;
        public int Index { get; } = index;
    }

    private readonly record struct ClassicLegacyEditPaintInfo(
        MirLegacyTextEdit Edit,
        DrawingRectangle Bounds,
        string DisplayText,
        int StartTextX,
        int WidthBeforeCaret,
        int? SelectionStartWidth,
        int? SelectionEndWidth,
        int CaretColor,
        int SelectionColor,
        int SelectionTextColor,
        bool Focused);

    private const int PressFlashMs = 120;

    private readonly List<LoginUiClassicClickPoint> _loginUiClassicClickPoints = new(96);
    private LoginUiClassicClickKind _loginUiClassicPressedKind;
    private int _loginUiClassicPressedIndex;
    private long _loginUiClassicPressedMs;
    private bool _loginUiClassicFrameRendered;
    private readonly Dictionary<MirLegacyButton, (string ArchivePath, int FaceImageIndex)> _classicLegacyButtonHitMaskKeys = new();
    private MirLegacyUiManager? _classicLoginLegacyUiManager;
    private MirLegacyUiControl? _classicLoginLegacyWindow;
    private MirLegacyTextEdit? _classicLoginAccountEdit;
    private MirLegacyTextEdit? _classicLoginPasswordEdit;
    private MirLegacyButton? _classicLoginNewButton;
    private MirLegacyButton? _classicLoginOkButton;
    private MirLegacyButton? _classicLoginChangePasswordButton;
    private MirLegacyButton? _classicLoginCloseButton;
    private MirLegacyUiManager? _classicChangePasswordLegacyUiManager;
    private MirLegacyUiControl? _classicChangePasswordLegacyWindow;
    private MirLegacyTextEdit[]? _classicChangePasswordEdits;
    private MirLegacyButton? _classicChangePasswordOkButton;
    private MirLegacyButton? _classicChangePasswordCancelButton;
    private MirLegacyUiManager? _classicNewAccountLegacyUiManager;
    private MirLegacyUiControl? _classicNewAccountLegacyWindow;
    private MirLegacyTextEdit[]? _classicNewAccountEdits;
    private MirLegacyButton? _classicNewAccountOkButton;
    private MirLegacyButton? _classicNewAccountCancelButton;
    private MirLegacyButton? _classicNewAccountCloseButton;
    private MirLegacyUiManager? _classicSelectServerLegacyUiManager;
    private MirLegacyUiControl? _classicSelectServerLegacyWindow;
    private MirLegacyButton? _classicSelectServerCloseButton;
    private MirLegacyButton[]? _classicSelectServerButtons;
    private MirLegacyUiManager? _classicSelectCharacterLegacyUiManager;
    private MirLegacyUiControl? _classicSelectCharacterLegacyWindow;
    private MirLegacyCustomControl? _classicCharSlot0Area;
    private MirLegacyCustomControl? _classicCharSlot1Area;
    private MirLegacyButton? _classicCharSelect0Button;
    private MirLegacyButton? _classicCharSelect1Button;
    private MirLegacyButton? _classicCharStartButton;
    private MirLegacyButton? _classicCharNewButton;
    private MirLegacyButton? _classicCharEraseButton;
    private MirLegacyButton? _classicCharRestoreDeletedButton;
    private MirLegacyButton? _classicCharExitButton;
    private MirLegacyUiManager? _classicCreateCharacterLegacyUiManager;
    private MirLegacyUiControl? _classicCreateCharacterLegacyWindow;
    private MirLegacyTextEdit? _classicCreateCharacterNameEdit;
    private MirLegacyButton? _classicCreateCharacterCloseButton;
    private MirLegacyButton? _classicCreateCharacterOkButton;
    private MirLegacyButton[]? _classicCreateCharacterJobButtons;
    private MirLegacyButton[]? _classicCreateCharacterSexButtons;
    private MirLegacyButton? _classicCreateCharacterHairPrevButton;
    private MirLegacyButton? _classicCreateCharacterHairNextButton;
    private MirLegacyUiManager? _classicRestoreDeletedLegacyUiManager;
    private MirLegacyUiControl? _classicRestoreDeletedLegacyWindow;
    private MirLegacyButton? _classicRestoreDeletedCloseButton;
    private MirLegacyButton? _classicRestoreDeletedConfirmButton;
    private MirLegacyListBox? _classicRestoreDeletedListBox;

    private void ResetClassicLoginLegacyUi()
    {
        _classicLoginLegacyUiManager = null;
        _classicLoginLegacyWindow = null;
        _classicLoginAccountEdit = null;
        _classicLoginPasswordEdit = null;
        _classicLoginNewButton = null;
        _classicLoginOkButton = null;
        _classicLoginChangePasswordButton = null;
        _classicLoginCloseButton = null;
        _classicChangePasswordLegacyUiManager = null;
        _classicChangePasswordLegacyWindow = null;
        _classicChangePasswordEdits = null;
        _classicChangePasswordOkButton = null;
        _classicChangePasswordCancelButton = null;
        _classicNewAccountLegacyUiManager = null;
        _classicNewAccountLegacyWindow = null;
        _classicNewAccountEdits = null;
        _classicNewAccountOkButton = null;
        _classicNewAccountCancelButton = null;
        _classicNewAccountCloseButton = null;
        _classicSelectServerLegacyUiManager = null;
        _classicSelectServerLegacyWindow = null;
        _classicSelectServerCloseButton = null;
        _classicSelectServerButtons = null;
        _classicSelectCharacterLegacyUiManager = null;
        _classicSelectCharacterLegacyWindow = null;
        _classicCharSlot0Area = null;
        _classicCharSlot1Area = null;
        _classicCharSelect0Button = null;
        _classicCharSelect1Button = null;
        _classicCharStartButton = null;
        _classicCharNewButton = null;
        _classicCharEraseButton = null;
        _classicCharRestoreDeletedButton = null;
        _classicCharExitButton = null;
        _selectCharacterScene.ResetStartButtonReveal();
        _classicCreateCharacterLegacyUiManager = null;
        _classicCreateCharacterLegacyWindow = null;
        _classicCreateCharacterNameEdit = null;
        _classicCreateCharacterCloseButton = null;
        _classicCreateCharacterOkButton = null;
        _classicCreateCharacterJobButtons = null;
        _classicCreateCharacterSexButtons = null;
        _classicCreateCharacterHairPrevButton = null;
        _classicCreateCharacterHairNextButton = null;
        _classicRestoreDeletedLegacyUiManager = null;
        _classicRestoreDeletedLegacyWindow = null;
        _classicRestoreDeletedCloseButton = null;
        _classicRestoreDeletedConfirmButton = null;
        _classicRestoreDeletedListBox = null;
        _classicLegacyButtonHitMaskKeys.Clear();
    }

    private void EnsureActiveClassicLegacyUi(DrawingSize logicalSize)
    {
        switch (_loginUiScreen)
        {
            case LoginUiScreen.Login:
                EnsureClassicLoginLegacyUi(logicalSize);
                break;
            case LoginUiScreen.ChangePassword:
                EnsureClassicChangePasswordLegacyUi(logicalSize);
                break;
            case LoginUiScreen.Register:
            case LoginUiScreen.UpdateAccount:
                EnsureClassicNewAccountLegacyUi(logicalSize);
                break;
            case LoginUiScreen.SelectServer:
                EnsureClassicSelectServerLegacyUi(logicalSize);
                break;
            case LoginUiScreen.SelectCharacter:
                EnsureClassicSelectCharacterLegacyUi(logicalSize);
                break;
            case LoginUiScreen.CreateCharacter:
                EnsureClassicCreateCharacterLegacyUi(logicalSize);
                break;
            case LoginUiScreen.RestoreDeletedCharacter:
                EnsureClassicRestoreDeletedLegacyUi(logicalSize);
                break;
        }
    }

    private void SyncActiveClassicLegacyFocusFromUi()
    {
        switch (_loginUiScreen)
        {
            case LoginUiScreen.Login:
                SyncClassicLoginFocusFromUi();
                break;
            case LoginUiScreen.ChangePassword:
                SyncClassicChangePasswordFocusFromUi();
                break;
            case LoginUiScreen.Register:
            case LoginUiScreen.UpdateAccount:
                SyncClassicNewAccountFocusFromUi();
                break;
            case LoginUiScreen.CreateCharacter:
                SyncClassicCreateCharacterFocusFromUi();
                break;
            case LoginUiScreen.RestoreDeletedCharacter:
                SyncClassicRestoreDeletedFocusFromUi();
                break;
        }
    }

    private MirLegacyTextEdit CreateClassicLegacyEdit(UiTextInput field, int left, int top, int width, int height)
    {
        var edit = new MirLegacyTextEdit(left, top, width, height)
        {
            MaxLength = field.MaxGbkBytes > 0 ? field.MaxGbkBytes : MirLegacyTextEdit.DefaultMaxLengthBytes,
            PasswordChar = field.IsPassword ? '*' : '\0',
            NumberOnly = field.IsNumberOnly,
            InputCharMapper = field.IsPassword ? MirLegacyLoginInputRules.RemapPasswordChar : null
        };

        edit.ClipboardGetText = TryGetLegacyClipboardText;
        edit.ClipboardSetText = TrySetLegacyClipboardText;
        edit.TextChanged += (_, _) =>
        {
            if (ReferenceEquals(field, _uiNewCharName) && _loginImeSyncing)
                return;

            field.Set(edit.Text);
            if (ReferenceEquals(field, _uiNewCharName) && _loginImeTextBox.Enabled)
                SyncLoginImeProxyFromCreateCharacterEdit();
        };
        edit.Entered += (_, _) => SetClassicLoginFocusedField(field);
        edit.MouseUpped += (_, args) =>
        {
            if (args.Button != MirLegacyMouseButton.Right)
                return;

            ShowLoginUiLegacyEditContextMenu(
                edit,
                field,
                new Vector2(edit.SurfaceX(args.X), edit.SurfaceY(args.Y)),
                fromRightMouseUp: true);
        };
        return edit;
    }

    private void EnsureClassicLoginLegacyUi(DrawingSize logicalSize)
    {
        if (_classicLoginLegacyUiManager == null ||
            _classicLoginLegacyWindow == null ||
            _classicLoginAccountEdit == null ||
            _classicLoginPasswordEdit == null ||
            _classicLoginNewButton == null ||
            _classicLoginOkButton == null ||
            _classicLoginChangePasswordButton == null ||
            _classicLoginCloseButton == null)
        {
            BuildClassicLoginLegacyUi();
        }

        int dlgX = (logicalSize.Width - 296) / 2;
        int dlgY = (logicalSize.Height - 314) / 2;
        UpdateClassicLoginDialogLayout(dlgX, dlgY, 296, 314);
        SyncClassicLoginEditsFromUi();
        SyncClassicLoginFocusFromUi();
    }

    private void BuildClassicLoginLegacyUi()
    {
        var manager = new MirLegacyUiManager();
        var window = new MirLegacyUiControl(0, 0, 296, 314);
        var account = CreateClassicLegacyEdit(_uiLoginAccount, 125, 75, 136, 16);
        var password = CreateClassicLegacyEdit(_uiLoginPassword, 125, 107, 136, 16);

        var newButton = CreateClassicLegacyButton(LoginUiClassicClickKind.LoginNewAccount, 32, 172);
        var okButton = CreateClassicLegacyButton(LoginUiClassicClickKind.LoginOk, 164, 172);
        var changePasswordButton = CreateClassicLegacyButton(LoginUiClassicClickKind.LoginChangePassword, 164, 215);
        var closeButton = CreateClassicLegacyButton(LoginUiClassicClickKind.LoginClose, 258, 24);

        AttachClassicLoginButtonSound(newButton, MirLegacyClickSound.Stone);
        AttachClassicLoginButtonSound(okButton, MirLegacyClickSound.Stone);
        AttachClassicLoginButtonSound(changePasswordButton, MirLegacyClickSound.Stone);
        AttachClassicLoginButtonSound(closeButton, MirLegacyClickSound.Normal);

        window.AddChild(account);
        window.AddChild(password);
        window.AddChild(newButton);
        window.AddChild(okButton);
        window.AddChild(changePasswordButton);
        window.AddChild(closeButton);
        manager.AddWindow(window);

        _classicLoginLegacyUiManager = manager;
        _classicLoginLegacyWindow = window;
        _classicLoginAccountEdit = account;
        _classicLoginPasswordEdit = password;
        _classicLoginNewButton = newButton;
        _classicLoginOkButton = okButton;
        _classicLoginChangePasswordButton = changePasswordButton;
        _classicLoginCloseButton = closeButton;

        if (_loginUiLegacyEditContextMenuHint != null && !ReferenceEquals(_loginUiLegacyEditContextMenuHint.Parent, window))
            window.AddChild(_loginUiLegacyEditContextMenuHint);
    }

    private MirLegacyButton CreateClassicLegacyButton(LoginUiClassicClickKind kind, int left, int top, int index = 0)
    {
        var button = new MirLegacyButton(left, top, 80, 28)
        {
            EnableFocus = false,
            ClickSound = MirLegacyClickSound.None
        };
        button.Clicked += (_, _) => HandleClassicLegacyButtonClicked(kind, index);
        return button;
    }

    private void AttachClassicLoginButtonSound(MirLegacyButton button, MirLegacyClickSound clickSound)
    {
        button.ClickSound = clickSound;
        button.ClickSoundRequested += (_, args) =>
        {
            if (args.Sound != MirLegacyClickSound.None)
                TryPlayLegacyClickSound(args.Sound);
        };
    }

    private void ConfigureClassicLoginButton(
        MirLegacyButton button,
        string archivePath,
        int faceImageIndex,
        MirLegacyClickSound clickSound,
        int? pressedImageIndex = null)
    {
        ConfigureClassicLegacyButton(button, archivePath, faceImageIndex, clickSound, pressedImageIndex);
    }

    private void ConfigureClassicLegacyButton(
        MirLegacyButton button,
        string archivePath,
        int faceImageIndex,
        MirLegacyClickSound clickSound,
        int? pressedImageIndex = null)
    {
        bool shouldRefreshHitMask =
            !_classicLegacyButtonHitMaskKeys.TryGetValue(button, out (string ArchivePath, int FaceImageIndex) current) ||
            current.FaceImageIndex != faceImageIndex ||
            !string.Equals(current.ArchivePath, archivePath, StringComparison.OrdinalIgnoreCase) ||
            button.HitMask == null;

        button.FaceIndex = faceImageIndex;
        button.DownIndex = pressedImageIndex ?? faceImageIndex;
        button.ClickThrottleMs = MirLegacyButton.DefaultClickThrottleMs;
        button.ClickSound = clickSound;

        if (shouldRefreshHitMask)
        {
            button.HitMask = TryCreateArchiveHitMask(archivePath, faceImageIndex);
            if (button.HitMask != null)
                _classicLegacyButtonHitMaskKeys[button] = (archivePath, faceImageIndex);
            else
                _classicLegacyButtonHitMaskKeys.Remove(button);
        }

        button.DisableTransparent = button.HitMask == null;
    }

    private void UpdateClassicLoginDialogLayout(int dlgX, int dlgY, int dlgWidth, int dlgHeight)
    {
        if (_classicLoginLegacyWindow == null ||
            _classicLoginAccountEdit == null ||
            _classicLoginPasswordEdit == null ||
            _classicLoginNewButton == null ||
            _classicLoginOkButton == null ||
            _classicLoginChangePasswordButton == null ||
            _classicLoginCloseButton == null)
        {
            return;
        }

        _classicLoginLegacyWindow.Left = dlgX;
        _classicLoginLegacyWindow.Top = dlgY;
        _classicLoginLegacyWindow.Width = dlgWidth;
        _classicLoginLegacyWindow.Height = dlgHeight;

        _classicLoginAccountEdit.Left = 125;
        _classicLoginAccountEdit.Top = 75;
        _classicLoginAccountEdit.Width = 136;
        _classicLoginAccountEdit.Height = 16;

        _classicLoginPasswordEdit.Left = 125;
        _classicLoginPasswordEdit.Top = 107;
        _classicLoginPasswordEdit.Width = 136;
        _classicLoginPasswordEdit.Height = 16;

        _classicLoginNewButton.Left = 32;
        _classicLoginNewButton.Top = 172;
        _classicLoginOkButton.Left = 164;
        _classicLoginOkButton.Top = 172;
        _classicLoginChangePasswordButton.Left = 164;
        _classicLoginChangePasswordButton.Top = 215;
        _classicLoginCloseButton.Left = 258;
        _classicLoginCloseButton.Top = 24;
    }

    private void SyncClassicLoginEditsFromUi()
    {
        if (_classicLoginAccountEdit != null)
        {
            string account = _uiLoginAccount.GetTrimmed();
            if (!string.Equals(_classicLoginAccountEdit.Text, account, StringComparison.Ordinal))
                _classicLoginAccountEdit.Text = account;
        }

        if (_classicLoginPasswordEdit != null)
        {
            string password = _uiLoginPassword.GetTrimmed();
            if (!string.Equals(_classicLoginPasswordEdit.Text, password, StringComparison.Ordinal))
                _classicLoginPasswordEdit.Text = password;
        }
    }

    private void SyncClassicLoginFocusFromUi()
    {
        if (_classicLoginLegacyUiManager == null)
            return;

        if (ReferenceEquals(_uiFocusedInput, _uiLoginAccount))
        {
            if (_classicLoginAccountEdit != null && !ReferenceEquals(_classicLoginLegacyUiManager.FocusedControl, _classicLoginAccountEdit))
                _classicLoginLegacyUiManager.SetFocus(_classicLoginAccountEdit);
            return;
        }

        if (ReferenceEquals(_uiFocusedInput, _uiLoginPassword))
        {
            if (_classicLoginPasswordEdit != null && !ReferenceEquals(_classicLoginLegacyUiManager.FocusedControl, _classicLoginPasswordEdit))
                _classicLoginLegacyUiManager.SetFocus(_classicLoginPasswordEdit);
            return;
        }

        if (_classicLoginLegacyUiManager.FocusedControl != null)
            _classicLoginLegacyUiManager.ReleaseFocus();
    }

    private void EnsureClassicChangePasswordLegacyUi(DrawingSize logicalSize)
    {
        if (_classicChangePasswordLegacyUiManager == null ||
            _classicChangePasswordLegacyWindow == null ||
            _classicChangePasswordEdits == null ||
            _classicChangePasswordEdits.Length != 4 ||
            _classicChangePasswordOkButton == null ||
            _classicChangePasswordCancelButton == null)
        {
            BuildClassicChangePasswordLegacyUi();
        }

        int dlgX = (logicalSize.Width - 420) / 2;
        int dlgY = (logicalSize.Height - 300) / 2;
        UpdateClassicChangePasswordDialogLayout(dlgX, dlgY, 420, 300);
        SyncClassicLegacyEditsFromUi(_classicChangePasswordEdits, GetClassicChangePasswordField);
        SyncClassicChangePasswordFocusFromUi();
    }

    private void BuildClassicChangePasswordLegacyUi()
    {
        var manager = new MirLegacyUiManager();
        var window = new MirLegacyUiControl(0, 0, 420, 300);
        var edits = new MirLegacyTextEdit[4];
        for (int i = 0; i < edits.Length; i++)
        {
            UiTextInput? field = GetClassicChangePasswordField(i);
            if (field == null)
                throw new InvalidOperationException($"Classic change-password field {i} is missing.");

            edits[i] = CreateClassicLegacyEdit(field, 0, 0, 0, 0);
            window.AddChild(edits[i]);
        }

        var okButton = CreateClassicLegacyButton(LoginUiClassicClickKind.ChangePwdOk, 181, 253);
        var cancelButton = CreateClassicLegacyButton(LoginUiClassicClickKind.ChangePwdCancel, 276, 252);
        window.AddChild(okButton);
        window.AddChild(cancelButton);
        manager.AddWindow(window);

        _classicChangePasswordLegacyUiManager = manager;
        _classicChangePasswordLegacyWindow = window;
        _classicChangePasswordEdits = edits;
        _classicChangePasswordOkButton = okButton;
        _classicChangePasswordCancelButton = cancelButton;
    }

    private void UpdateClassicChangePasswordDialogLayout(int dlgX, int dlgY, int dlgWidth, int dlgHeight)
    {
        if (_classicChangePasswordLegacyWindow == null ||
            _classicChangePasswordEdits == null ||
            _classicChangePasswordEdits.Length != 4 ||
            _classicChangePasswordOkButton == null ||
            _classicChangePasswordCancelButton == null)
        {
            return;
        }

        _classicChangePasswordLegacyWindow.Left = dlgX;
        _classicChangePasswordLegacyWindow.Top = dlgY;
        _classicChangePasswordLegacyWindow.Width = dlgWidth;
        _classicChangePasswordLegacyWindow.Height = dlgHeight;

        for (int i = 0; i < _classicChangePasswordEdits.Length; i++)
        {
            if (!LegacyLoginAccountDialogRules.TryGetChangePasswordFieldSpec(i, out LegacyLoginEditSpec spec))
                continue;

            _classicChangePasswordEdits[i].Left = spec.Left;
            _classicChangePasswordEdits[i].Top = spec.Top;
            _classicChangePasswordEdits[i].Width = spec.Width;
            _classicChangePasswordEdits[i].Height = spec.Height;
            _classicChangePasswordEdits[i].MaxLength = spec.MaxGbkBytes;
            _classicChangePasswordEdits[i].PasswordChar = spec.Password ? '*' : '\0';
            _classicChangePasswordEdits[i].InputCharMapper = spec.Password ? MirLegacyLoginInputRules.RemapPasswordChar : null;
            _classicChangePasswordEdits[i].Visible = spec.Visible;
        }

        _classicChangePasswordOkButton.Left = 181;
        _classicChangePasswordOkButton.Top = 253;
        _classicChangePasswordCancelButton.Left = 276;
        _classicChangePasswordCancelButton.Top = 252;
    }

    private void SyncClassicChangePasswordFocusFromUi()
    {
        if (_classicChangePasswordLegacyUiManager == null || _classicChangePasswordEdits == null)
            return;

        for (int i = 0; i < _classicChangePasswordEdits.Length; i++)
        {
            UiTextInput? field = GetClassicChangePasswordField(i);
            if (field != null && ReferenceEquals(_uiFocusedInput, field))
            {
                if (!ReferenceEquals(_classicChangePasswordLegacyUiManager.FocusedControl, _classicChangePasswordEdits[i]))
                    _classicChangePasswordLegacyUiManager.SetFocus(_classicChangePasswordEdits[i]);
                return;
            }
        }

        if (_classicChangePasswordLegacyUiManager.FocusedControl != null)
            _classicChangePasswordLegacyUiManager.ReleaseFocus();
    }

    private void EnsureClassicNewAccountLegacyUi(DrawingSize logicalSize)
    {
        if (_classicNewAccountLegacyUiManager == null ||
            _classicNewAccountLegacyWindow == null ||
            _classicNewAccountEdits == null ||
            _classicNewAccountEdits.Length != 13 ||
            _classicNewAccountOkButton == null ||
            _classicNewAccountCancelButton == null ||
            _classicNewAccountCloseButton == null)
        {
            BuildClassicNewAccountLegacyUi();
        }

        int dlgX = (logicalSize.Width - 640) / 2;
        int dlgY = (logicalSize.Height - 470) / 2;
        UpdateClassicNewAccountDialogLayout(dlgX, dlgY, 640, 470);
        SyncClassicLegacyEditsFromUi(_classicNewAccountEdits, GetClassicNewAccountField);
        SyncClassicNewAccountFocusFromUi();
    }

    private void BuildClassicNewAccountLegacyUi()
    {
        var manager = new MirLegacyUiManager();
        var window = new MirLegacyUiControl(0, 0, 640, 470);
        var edits = new MirLegacyTextEdit[13];
        for (int i = 0; i < edits.Length; i++)
        {
            UiTextInput? field = GetClassicNewAccountField(i);
            if (field == null)
                throw new InvalidOperationException($"Classic new-account field {i} is missing.");

            edits[i] = CreateClassicLegacyEdit(field, 0, 0, 0, 0);
            window.AddChild(edits[i]);
        }

        var okButton = CreateClassicLegacyButton(LoginUiClassicClickKind.NewAccountOk, 158, 416);
        var cancelButton = CreateClassicLegacyButton(LoginUiClassicClickKind.NewAccountCancel, 446, 419);
        var closeButton = CreateClassicLegacyButton(LoginUiClassicClickKind.NewAccountClose, 587, 33);
        window.AddChild(okButton);
        window.AddChild(cancelButton);
        window.AddChild(closeButton);
        manager.AddWindow(window);

        _classicNewAccountLegacyUiManager = manager;
        _classicNewAccountLegacyWindow = window;
        _classicNewAccountEdits = edits;
        _classicNewAccountOkButton = okButton;
        _classicNewAccountCancelButton = cancelButton;
        _classicNewAccountCloseButton = closeButton;
    }

    private void UpdateClassicNewAccountDialogLayout(int dlgX, int dlgY, int dlgWidth, int dlgHeight)
    {
        if (_classicNewAccountLegacyWindow == null ||
            _classicNewAccountEdits == null ||
            _classicNewAccountEdits.Length != 13 ||
            _classicNewAccountOkButton == null ||
            _classicNewAccountCancelButton == null ||
            _classicNewAccountCloseButton == null)
        {
            return;
        }

        _classicNewAccountLegacyWindow.Left = dlgX;
        _classicNewAccountLegacyWindow.Top = dlgY;
        _classicNewAccountLegacyWindow.Width = dlgWidth;
        _classicNewAccountLegacyWindow.Height = dlgHeight;

        for (int i = 0; i < _classicNewAccountEdits.Length; i++)
        {
            if (!LegacyLoginAccountDialogRules.TryGetNewAccountFieldSpec(i, LoginUiLegacyEnglishVersion, out LegacyLoginEditSpec spec))
                continue;

            _classicNewAccountEdits[i].Left = spec.Left;
            _classicNewAccountEdits[i].Top = spec.Top;
            _classicNewAccountEdits[i].Width = spec.Width;
            _classicNewAccountEdits[i].Height = spec.Height;
            _classicNewAccountEdits[i].MaxLength = spec.MaxGbkBytes;
            _classicNewAccountEdits[i].PasswordChar = spec.Password ? '*' : '\0';
            _classicNewAccountEdits[i].InputCharMapper = spec.Password ? MirLegacyLoginInputRules.RemapPasswordChar : null;
            _classicNewAccountEdits[i].Visible = spec.Visible;
        }

        _classicNewAccountOkButton.Left = 158;
        _classicNewAccountOkButton.Top = 416;
        _classicNewAccountCancelButton.Left = 446;
        _classicNewAccountCancelButton.Top = 419;
        _classicNewAccountCloseButton.Left = 587;
        _classicNewAccountCloseButton.Top = 33;
    }

    private void SyncClassicNewAccountFocusFromUi()
    {
        if (_classicNewAccountLegacyUiManager == null || _classicNewAccountEdits == null)
            return;

        for (int i = 0; i < _classicNewAccountEdits.Length; i++)
        {
            UiTextInput? field = GetClassicNewAccountField(i);
            if (field != null && ReferenceEquals(_uiFocusedInput, field))
            {
                if (!ReferenceEquals(_classicNewAccountLegacyUiManager.FocusedControl, _classicNewAccountEdits[i]))
                    _classicNewAccountLegacyUiManager.SetFocus(_classicNewAccountEdits[i]);
                return;
            }
        }

        if (_classicNewAccountLegacyUiManager.FocusedControl != null)
            _classicNewAccountLegacyUiManager.ReleaseFocus();
    }

    private static DrawingRectangle GetClassicLegacyEditBounds(MirLegacyTextEdit edit) =>
        new(edit.SurfaceX(edit.Left), edit.SurfaceY(edit.Top), edit.Width, edit.Height);

    private void AddClassicLegacyEditClickPoint(LoginUiClassicClickKind kind, MirLegacyTextEdit[]? edits, int index)
    {
        if (edits == null || index < 0 || index >= edits.Length || !edits[index].Visible)
            return;

        _loginUiClassicClickPoints.Add(new LoginUiClassicClickPoint(kind, GetClassicLegacyEditBounds(edits[index]), index));
    }

    private void DrawClassicLegacyEditSelectionBackgrounds(MirLegacyUiManager? manager, MirLegacyTextEdit[]? edits)
    {
        if (_spriteBatch == null || _whiteTexture == null || manager == null || edits == null)
            return;

        foreach (MirLegacyTextEdit edit in edits)
        {
            if (!TryBuildClassicLegacyEditPaintInfo(manager, edit, out ClassicLegacyEditPaintInfo paint) ||
                !paint.Focused ||
                paint.SelectionStartWidth is not int selectionStartWidth ||
                paint.SelectionEndWidth is not int selectionEndWidth)
            {
                continue;
            }

            if (!LegacyDMessageTextRules.TryGetEditSelectionSpan(
                    paint.Bounds.Left,
                    paint.Bounds.Top,
                    paint.Bounds.Width,
                    selectionStartWidth,
                    selectionEndWidth,
                    paint.StartTextX,
                    out LegacyDMessageEditSpan span))
            {
                continue;
            }

            _spriteBatch.Draw(
                _whiteTexture,
                new DrawingRectangle(span.Left, span.Top, span.Width, span.Height),
                color: ToColor4(((uint)LegacyDMessageTextRules.EditSelectionAlpha << 24) | ((uint)paint.SelectionColor & 0x00FFFFFFu)));
        }
    }

    private bool TryBuildClassicLegacyEditPaintInfo(
        MirLegacyUiManager manager,
        MirLegacyTextEdit edit,
        out ClassicLegacyEditPaintInfo paint)
    {
        paint = default;

        if (!edit.Visible)
            return false;

        DrawingRectangle bounds = GetClassicLegacyEditBounds(edit);
        if (bounds.Width <= 0 || bounds.Height <= 0)
            return false;

        string displayText = edit.DisplayText;
        int caretBytePosition = Math.Clamp(edit.CaretBytePosition, 0, MirLegacyAnsiText.ByteCount(edit.Text));
        int widthBeforeCaret = MirLegacyDMessageTextRulesMeasureDisplayPrefixWidth(edit, caretBytePosition);
        int startTextX = LegacyDMessageTextRules.UpdateEditStartTextX(bounds.Width, widthBeforeCaret, edit.StartTextX);
        edit.StartTextX = startTextX;

        bool focused = ReferenceEquals(manager.FocusedControl, edit);
        int? selectionStartWidth = null;
        int? selectionEndWidth = null;
        if (focused && edit.HasSelection)
        {
            int start = Math.Min(edit.SelectionStart, edit.SelectionEnd);
            int end = Math.Max(edit.SelectionStart, edit.SelectionEnd);
            selectionStartWidth = MirLegacyDMessageTextRulesMeasureDisplayPrefixWidth(edit, start);
            selectionEndWidth = MirLegacyDMessageTextRulesMeasureDisplayPrefixWidth(edit, end);
        }

        paint = new ClassicLegacyEditPaintInfo(
            edit,
            bounds,
            displayText,
            startTextX,
            widthBeforeCaret,
            selectionStartWidth,
            selectionEndWidth,
            edit.CaretColor,
            LegacyDMessageTextRules.EditSelectionRgb,
            edit.FontSelectionColor,
            focused);
        return true;
    }

    private static int MirLegacyDMessageTextRulesMeasureDisplayPrefixWidth(MirLegacyTextEdit edit, int byteIndex) =>
        LegacyDMessageTextRules.MeasureEditDisplayPrefixWidth(
            edit.Text,
            LegacyDMessageTextRules.GetEditCharIndexFromByteIndex(edit.Text, byteIndex),
            edit.PasswordChar != '\0' && !edit.IsHotKey);

    private void EnsureClassicSelectServerLegacyUi(DrawingSize logicalSize)
    {
        if (_classicSelectServerLegacyUiManager == null ||
            _classicSelectServerLegacyWindow == null ||
            _classicSelectServerButtons == null ||
            _classicSelectServerButtons.Length != 6 ||
            _classicSelectServerCloseButton == null)
        {
            BuildClassicSelectServerLegacyUi();
        }

        int dlgX = (logicalSize.Width - 308) / 2;
        int dlgY = (logicalSize.Height - 450) / 2;
        UpdateClassicSelectServerDialogLayout(dlgX, dlgY, 308, 450);
    }

    private void BuildClassicSelectServerLegacyUi()
    {
        var manager = new MirLegacyUiManager();
        var window = new MirLegacyUiControl(0, 0, 308, 450);
        var buttons = new MirLegacyButton[6];
        for (int i = 0; i < buttons.Length; i++)
        {
            buttons[i] = CreateClassicLegacyButton(LoginUiClassicClickKind.ServerSelect, 65, 100 + (i * 45), i);
            window.AddChild(buttons[i]);
        }

        var closeButton = CreateClassicLegacyButton(LoginUiClassicClickKind.ServerClose, 245, 31);
        window.AddChild(closeButton);
        manager.AddWindow(window);

        _classicSelectServerLegacyUiManager = manager;
        _classicSelectServerLegacyWindow = window;
        _classicSelectServerCloseButton = closeButton;
        _classicSelectServerButtons = buttons;
    }

    private void UpdateClassicSelectServerDialogLayout(int dlgX, int dlgY, int dlgWidth, int dlgHeight)
    {
        if (_classicSelectServerLegacyWindow == null ||
            _classicSelectServerButtons == null ||
            _classicSelectServerButtons.Length != 6 ||
            _classicSelectServerCloseButton == null)
        {
            return;
        }

        _classicSelectServerLegacyWindow.Left = dlgX;
        _classicSelectServerLegacyWindow.Top = dlgY;
        _classicSelectServerLegacyWindow.Width = dlgWidth;
        _classicSelectServerLegacyWindow.Height = dlgHeight;

        int[] tops = [100, 145, 190, 235, 280, 325];
        if (_uiServers.Count == 1)
        {
            tops[0] = 204;
        }
        else if (_uiServers.Count == 2)
        {
            tops[0] = 190;
            tops[1] = 235;
        }

        for (int i = 0; i < _classicSelectServerButtons.Length; i++)
        {
            _classicSelectServerButtons[i].Left = 65;
            _classicSelectServerButtons[i].Top = tops[i];
            _classicSelectServerButtons[i].Visible = i < _uiServers.Count && i < 6;
        }

        _classicSelectServerCloseButton.Left = 245;
        _classicSelectServerCloseButton.Top = 31;
    }

    private void SyncClassicLegacyEditsFromUi(MirLegacyTextEdit[]? edits, Func<int, UiTextInput?> fieldSelector)
    {
        if (edits == null)
            return;

        for (int i = 0; i < edits.Length; i++)
        {
            UiTextInput? field = fieldSelector(i);
            if (field == null)
                continue;

            string text = field.GetTrimmed();
            if (!string.Equals(edits[i].Text, text, StringComparison.Ordinal))
                edits[i].Text = text;
        }
    }

    private void EnsureClassicSelectCharacterLegacyUi(DrawingSize logicalSize)
    {
        if (_classicSelectCharacterLegacyUiManager == null ||
            _classicSelectCharacterLegacyWindow == null ||
            _classicCharSlot0Area == null ||
            _classicCharSlot1Area == null ||
            _classicCharSelect0Button == null ||
            _classicCharSelect1Button == null ||
            _classicCharStartButton == null ||
            _classicCharNewButton == null ||
            _classicCharEraseButton == null ||
            _classicCharRestoreDeletedButton == null ||
            _classicCharExitButton == null)
        {
            BuildClassicSelectCharacterLegacyUi();
        }

        (int baseX, int baseY) = GetClassicUiBaseOrigin(logicalSize);
        UpdateClassicSelectCharacterLayout(baseX, baseY, logicalSize.Width);
    }

    private void BuildClassicSelectCharacterLegacyUi()
    {
        var manager = new MirLegacyUiManager();
        var window = new MirLegacyUiControl(0, 0, 800, 600);
        var slot0 = new MirLegacyCustomControl(40, 40, 240, 360)
        {
            EnableFocus = false,
            ClickSound = MirLegacyClickSound.None
        };
        slot0.Clicked += (_, _) => LoginUiClassicSelectCharacter(0);
        slot0.DoubleClicked += (_, _) => LoginUiClassicSelectCharacterAndEnter(0);
        var slot1 = new MirLegacyCustomControl(520, 40, 240, 360)
        {
            EnableFocus = false,
            ClickSound = MirLegacyClickSound.None
        };
        slot1.Clicked += (_, _) => LoginUiClassicSelectCharacter(1);
        slot1.DoubleClicked += (_, _) => LoginUiClassicSelectCharacterAndEnter(1);
        var select0 = CreateClassicLegacyButton(LoginUiClassicClickKind.CharSelect0, 134, 454);
        var select1 = CreateClassicLegacyButton(LoginUiClassicClickKind.CharSelect1, 685, 454);
        var start = CreateClassicLegacyButton(LoginUiClassicClickKind.CharStart, 0, 455);
        var create = CreateClassicLegacyButton(LoginUiClassicClickKind.CharNew, 348, 486);
        var erase = CreateClassicLegacyButton(LoginUiClassicClickKind.CharErase, 347, 506);
        var restore = CreateClassicLegacyButton(LoginUiClassicClickKind.CharRestoreDeleted, 346, 527);
        var exit = CreateClassicLegacyButton(LoginUiClassicClickKind.CharExit, 379, 547);

        window.AddChild(slot0);
        window.AddChild(slot1);
        window.AddChild(select0);
        window.AddChild(select1);
        window.AddChild(start);
        window.AddChild(create);
        window.AddChild(erase);
        window.AddChild(restore);
        window.AddChild(exit);
        manager.AddWindow(window);

        _classicSelectCharacterLegacyUiManager = manager;
        _classicSelectCharacterLegacyWindow = window;
        _classicCharSlot0Area = slot0;
        _classicCharSlot1Area = slot1;
        _classicCharSelect0Button = select0;
        _classicCharSelect1Button = select1;
        _classicCharStartButton = start;
        _classicCharNewButton = create;
        _classicCharEraseButton = erase;
        _classicCharRestoreDeletedButton = restore;
        _classicCharExitButton = exit;
        _classicCharStartButton.Tag = _selectCharacterScene.StartButtonTag;
    }

    private void UpdateClassicSelectCharacterLayout(int baseX, int baseY, int logicalWidth)
    {
        if (_classicSelectCharacterLegacyWindow == null ||
            _classicCharSlot0Area == null ||
            _classicCharSlot1Area == null ||
            _classicCharSelect0Button == null ||
            _classicCharSelect1Button == null ||
            _classicCharStartButton == null ||
            _classicCharNewButton == null ||
            _classicCharEraseButton == null ||
            _classicCharRestoreDeletedButton == null ||
            _classicCharExitButton == null)
        {
            return;
        }

        _classicSelectCharacterLegacyWindow.Left = baseX;
        _classicSelectCharacterLegacyWindow.Top = baseY;
        _classicSelectCharacterLegacyWindow.Width = 800;
        _classicSelectCharacterLegacyWindow.Height = 600;

        _classicCharSlot0Area.Left = 40;
        _classicCharSlot0Area.Top = 40;
        _classicCharSlot0Area.Width = 240;
        _classicCharSlot0Area.Height = 360;
        _classicCharSlot1Area.Left = 520;
        _classicCharSlot1Area.Top = 40;
        _classicCharSlot1Area.Width = 240;
        _classicCharSlot1Area.Height = 360;

        _classicCharSelect0Button.Left = 134;
        _classicCharSelect0Button.Top = 454;
        _classicCharSelect1Button.Left = 685;
        _classicCharSelect1Button.Top = 454;
        _classicCharStartButton.Left = ((logicalWidth - 68) / 2) + 5 - baseX;
        _classicCharStartButton.Top = 455;
        _classicCharNewButton.Left = 348;
        _classicCharNewButton.Top = 486;
        _classicCharEraseButton.Left = 347;
        _classicCharEraseButton.Top = 506;
        _classicCharRestoreDeletedButton.Left = 346;
        _classicCharRestoreDeletedButton.Top = 527;
        _classicCharExitButton.Left = 379;
        _classicCharExitButton.Top = 547;
    }

    private void BeginClassicSelectCharacterStartReveal()
    {
        _selectCharacterScene.BeginStartButtonReveal();

        if (_classicCharStartButton != null)
        {
            _classicCharStartButton.Tag = 0;
            _classicCharStartButton.ButtonState = MirLegacyButtonState.Disabled;
        }
    }

    private bool IsClassicSelectCharacterStartButtonLocked() =>
        _selectCharacterScene.StartButtonLocked;

    private int ResolveClassicSelectCharacterStartSlot()
    {
        return MirLegacySelectCharacterRules.ResolveStartCharacterSlot(
            LoginUiCharSlots[0].Valid,
            LoginUiCharSlots[0].Selected,
            LoginUiCharSlots[1].Valid,
            LoginUiCharSlots[1].Selected,
            IsClassicSelectCharacterStartButtonLocked());
    }

    private bool TryGetClassicSelectCharacterStartName(out string name)
    {
        name = string.Empty;

        int slotIndex = ResolveClassicSelectCharacterStartSlot();
        if ((uint)slotIndex > 1u)
            return false;

        name = LoginUiCharSlots[slotIndex].Name.Trim();
        return !string.IsNullOrWhiteSpace(name);
    }

    private bool CanClassicSelectCharacterStartSlot(int slotIndex)
    {
        if ((uint)slotIndex > 1u)
            return false;

        MirLegacySelectCharacterSlotState slot = LoginUiCharSlots[slotIndex];
        return MirLegacySelectCharacterRules.CanStartCharacterSlot(
            slot.Valid,
            slot.Selected,
            IsClassicSelectCharacterStartButtonLocked());
    }

    private void EnsureClassicCreateCharacterLegacyUi(DrawingSize logicalSize)
    {
        if (_classicCreateCharacterLegacyUiManager == null ||
            _classicCreateCharacterLegacyWindow == null ||
            _classicCreateCharacterNameEdit == null ||
            _classicCreateCharacterCloseButton == null ||
            _classicCreateCharacterOkButton == null ||
            _classicCreateCharacterJobButtons == null ||
            _classicCreateCharacterJobButtons.Length != 3 ||
            _classicCreateCharacterSexButtons == null ||
            _classicCreateCharacterSexButtons.Length != 2 ||
            _classicCreateCharacterHairPrevButton == null ||
            _classicCreateCharacterHairNextButton == null)
        {
            BuildClassicCreateCharacterLegacyUi();
        }

        (int baseX, int baseY) = GetClassicUiBaseOrigin(logicalSize);
        UpdateClassicCreateCharacterLayout(baseX, baseY);
        SyncClassicCreateCharacterEditFromUi();
        SyncClassicCreateCharacterChoiceButtons();
        SyncClassicCreateCharacterFocusFromUi();
        UpdateLoginImeProxyState(focusRequested: false);
    }

    private void BuildClassicCreateCharacterLegacyUi()
    {
        var manager = new MirLegacyUiManager();
        var window = new MirLegacyUiControl(0, 0, 285, 400);
        var nameEdit = CreateClassicLegacyEdit(_uiNewCharName, 73, 109, 135, 15);
        var closeButton = CreateClassicLegacyButton(LoginUiClassicClickKind.CreateClose, 248, 31);
        var okButton = CreateClassicLegacyButton(LoginUiClassicClickKind.CreateOk, 103, 360);
        var jobButtons = new[]
        {
            CreateClassicLegacyButton(LoginUiClassicClickKind.CreateJob, 48, 157, 0),
            CreateClassicLegacyButton(LoginUiClassicClickKind.CreateJob, 93, 157, 1),
            CreateClassicLegacyButton(LoginUiClassicClickKind.CreateJob, 138, 157, 2)
        };
        var sexButtons = new[]
        {
            CreateClassicLegacyButton(LoginUiClassicClickKind.CreateSex, 93, 231, 0),
            CreateClassicLegacyButton(LoginUiClassicClickKind.CreateSex, 138, 231, 1)
        };
        jobButtons[0].FaceIndex = 74;
        jobButtons[0].CheckedIndex = 55;
        jobButtons[1].FaceIndex = 75;
        jobButtons[1].CheckedIndex = 56;
        jobButtons[2].FaceIndex = 76;
        jobButtons[2].CheckedIndex = 57;
        sexButtons[0].FaceIndex = 77;
        sexButtons[0].CheckedIndex = 58;
        sexButtons[1].FaceIndex = 78;
        sexButtons[1].CheckedIndex = 59;

        var hairPrev = CreateClassicLegacyButton(LoginUiClassicClickKind.CreateHairPrev, 76, 308);
        var hairNext = CreateClassicLegacyButton(LoginUiClassicClickKind.CreateHairNext, 170, 308);

        window.AddChild(nameEdit);
        window.AddChild(closeButton);
        window.AddChild(okButton);
        foreach (MirLegacyButton button in jobButtons)
            window.AddChild(button);
        foreach (MirLegacyButton button in sexButtons)
            window.AddChild(button);
        window.AddChild(hairPrev);
        window.AddChild(hairNext);
        manager.AddWindow(window);

        _classicCreateCharacterLegacyUiManager = manager;
        _classicCreateCharacterLegacyWindow = window;
        _classicCreateCharacterNameEdit = nameEdit;
        _classicCreateCharacterCloseButton = closeButton;
        _classicCreateCharacterOkButton = okButton;
        _classicCreateCharacterJobButtons = jobButtons;
        _classicCreateCharacterSexButtons = sexButtons;
        _classicCreateCharacterHairPrevButton = hairPrev;
        _classicCreateCharacterHairNextButton = hairNext;
    }

    private void UpdateClassicCreateCharacterLayout(int baseX, int baseY)
    {
        if (_classicCreateCharacterLegacyWindow == null ||
            _classicCreateCharacterNameEdit == null ||
            _classicCreateCharacterCloseButton == null ||
            _classicCreateCharacterOkButton == null ||
            _classicCreateCharacterJobButtons == null ||
            _classicCreateCharacterSexButtons == null ||
            _classicCreateCharacterHairPrevButton == null ||
            _classicCreateCharacterHairNextButton == null)
        {
            return;
        }

        (int dlgX, int dlgY) = MirLegacySelectCharacterLayoutRules.GetCreateCharacterDialogPosition(_loginUiCreateSlotIndex, baseX, baseY);

        _classicCreateCharacterLegacyWindow.Left = dlgX;
        _classicCreateCharacterLegacyWindow.Top = dlgY;
        _classicCreateCharacterLegacyWindow.Width = 285;
        _classicCreateCharacterLegacyWindow.Height = 400;

        _classicCreateCharacterNameEdit.Left = 73;
        _classicCreateCharacterNameEdit.Top = 109;
        _classicCreateCharacterNameEdit.Width = 135;
        _classicCreateCharacterNameEdit.Height = 15;
        _classicCreateCharacterCloseButton.Left = 248;
        _classicCreateCharacterCloseButton.Top = 31;
        _classicCreateCharacterOkButton.Left = 103;
        _classicCreateCharacterOkButton.Top = 360;

        int[] jobLefts = [48, 93, 138];
        for (int i = 0; i < _classicCreateCharacterJobButtons.Length; i++)
        {
            _classicCreateCharacterJobButtons[i].Left = jobLefts[i];
            _classicCreateCharacterJobButtons[i].Top = 157;
        }

        int[] sexLefts = [93, 138];
        for (int i = 0; i < _classicCreateCharacterSexButtons.Length; i++)
        {
            _classicCreateCharacterSexButtons[i].Left = sexLefts[i];
            _classicCreateCharacterSexButtons[i].Top = 231;
        }

        _classicCreateCharacterHairPrevButton.Left = 76;
        _classicCreateCharacterHairPrevButton.Top = 308;
        _classicCreateCharacterHairNextButton.Left = 170;
        _classicCreateCharacterHairNextButton.Top = 308;
    }

    private void SyncClassicCreateCharacterEditFromUi()
    {
        if (_classicCreateCharacterNameEdit == null)
            return;

        string text = _uiNewCharName.GetTrimmed();
        if (!string.Equals(_classicCreateCharacterNameEdit.Text, text, StringComparison.Ordinal))
            _classicCreateCharacterNameEdit.Text = text;
    }

    private void SyncClassicCreateCharacterFocusFromUi()
    {
        if (_classicCreateCharacterLegacyUiManager == null || _classicCreateCharacterNameEdit == null)
            return;

        if (ReferenceEquals(_uiFocusedInput, _uiNewCharName))
        {
            if (!ReferenceEquals(_classicCreateCharacterLegacyUiManager.FocusedControl, _classicCreateCharacterNameEdit))
                _classicCreateCharacterLegacyUiManager.SetFocus(_classicCreateCharacterNameEdit);
            return;
        }

        if (_classicCreateCharacterLegacyUiManager.FocusedControl != null)
            _classicCreateCharacterLegacyUiManager.ReleaseFocus();
    }

    private void SyncClassicCreateCharacterChoiceButtons()
    {
        if (_classicCreateCharacterJobButtons != null)
        {
            for (int i = 0; i < _classicCreateCharacterJobButtons.Length; i++)
                _classicCreateCharacterJobButtons[i].Checked = _uiNewCharJob == i;
        }

        if (_classicCreateCharacterSexButtons != null)
        {
            for (int i = 0; i < _classicCreateCharacterSexButtons.Length; i++)
                _classicCreateCharacterSexButtons[i].Checked = _uiNewCharSex == i;
        }
    }

    private void EnsureClassicRestoreDeletedLegacyUi(DrawingSize logicalSize)
    {
        if (_classicRestoreDeletedLegacyUiManager == null ||
            _classicRestoreDeletedLegacyWindow == null ||
            _classicRestoreDeletedCloseButton == null ||
            _classicRestoreDeletedConfirmButton == null ||
            _classicRestoreDeletedListBox == null)
        {
            BuildClassicRestoreDeletedLegacyUi();
        }

        (int baseX, int baseY) = GetClassicUiBaseOrigin(logicalSize);
        UpdateClassicRestoreDeletedLayout(baseX, baseY);
        SyncClassicRestoreDeletedListBoxFromUi();
    }

    private void BuildClassicRestoreDeletedLegacyUi()
    {
        var manager = new MirLegacyUiManager();
        var window = new MirLegacyUiControl(0, 0, 300, 417);
        var closeButton = CreateClassicLegacyButton(LoginUiClassicClickKind.RestoreClose, 247, 30);
        var confirmButton = CreateClassicLegacyButton(LoginUiClassicClickKind.RestoreConfirm, 100, 362);
        var list = new MirLegacyListBox(35, 125, 183, MirLegacySelectCharacterRules.DeletedCharacterListLineHeight * MirLegacySelectCharacterRules.DeletedCharacterListMaxVisibleRows)
        {
            EnableFocus = false,
            ItemTextHeight = MirLegacySelectCharacterRules.DeletedCharacterListLineHeight,
            LineSpace = 0,
            ClickSound = MirLegacyClickSound.None,
            UpdateSelectionOnMouseMove = false,
            CloseOnMouseUp = false,
            ClearSelectionWhenMouseUpMisses = false
        };
        list.ChangeSelected += (_, e) =>
        {
            if (e.SelectedIndex < 0 || e.SelectedIndex >= _uiDeletedCharacters.Count)
                return;

            _uiDeletedSelectedIndex = e.SelectedIndex;
            TryPlayLegacyClickSound(MirLegacyClickSound.Glass, volume: 0.7f);
        };

        window.AddChild(list);
        window.AddChild(closeButton);
        window.AddChild(confirmButton);
        manager.AddWindow(window);

        _classicRestoreDeletedLegacyUiManager = manager;
        _classicRestoreDeletedLegacyWindow = window;
        _classicRestoreDeletedCloseButton = closeButton;
        _classicRestoreDeletedConfirmButton = confirmButton;
        _classicRestoreDeletedListBox = list;
    }

    private void UpdateClassicRestoreDeletedLayout(int baseX, int baseY)
    {
        if (_classicRestoreDeletedLegacyWindow == null ||
            _classicRestoreDeletedCloseButton == null ||
            _classicRestoreDeletedConfirmButton == null ||
            _classicRestoreDeletedListBox == null)
        {
            return;
        }

        (int dlgX, int dlgY) = MirLegacySelectCharacterLayoutRules.GetRestoreDeletedDialogPosition(baseX, baseY);
        _classicRestoreDeletedLegacyWindow.Left = dlgX;
        _classicRestoreDeletedLegacyWindow.Top = dlgY;
        _classicRestoreDeletedLegacyWindow.Width = 300;
        _classicRestoreDeletedLegacyWindow.Height = 417;
        _classicRestoreDeletedCloseButton.Left = 247;
        _classicRestoreDeletedCloseButton.Top = 30;
        _classicRestoreDeletedConfirmButton.Left = (300 / 2) - 50;
        _classicRestoreDeletedConfirmButton.Top = 362;
        (int x, int y, int w, int h) = MirLegacySelectCharacterLayoutRules.GetRestoreDeletedListBounds(_uiDeletedCharacters.Count);
        _classicRestoreDeletedListBox.Left = x;
        _classicRestoreDeletedListBox.Top = y;
        _classicRestoreDeletedListBox.Width = w;
        _classicRestoreDeletedListBox.Height = h;
        _classicRestoreDeletedListBox.Visible = _uiDeletedCharacters.Count > 0;
    }

    private void SyncClassicRestoreDeletedListBoxFromUi()
    {
        if (_classicRestoreDeletedListBox == null)
            return;

        _classicRestoreDeletedListBox.SetItems(_uiDeletedCharacters.Select(info => new MirLegacyListItem(info.Name)));
        _classicRestoreDeletedListBox.ItemSelected = _uiDeletedSelectedIndex;
    }

    private void SyncClassicRestoreDeletedFocusFromUi()
    {
        if (_classicRestoreDeletedLegacyUiManager == null || _classicRestoreDeletedListBox == null)
            return;

        if (_uiDeletedCharacters.Count == 0)
        {
            if (_classicRestoreDeletedLegacyUiManager.FocusedControl != null)
                _classicRestoreDeletedLegacyUiManager.ReleaseFocus();
            return;
        }

        if (!ReferenceEquals(_classicRestoreDeletedLegacyUiManager.FocusedControl, _classicRestoreDeletedListBox))
            _classicRestoreDeletedLegacyUiManager.SetFocus(_classicRestoreDeletedListBox);
    }

    private void SetClassicLoginFocusedField(UiTextInput field)
    {
        _uiFocusedInput = field;
        _uiFocusStartMs = Environment.TickCount64;
        UpdateLoginImeProxyState(focusRequested: ReferenceEquals(field, _uiNewCharName));
        AppendLoginInputDebug($"focus field={field.Label} screen={_loginUiScreen}");
    }

    private static string TryGetLegacyClipboardText()
    {
        try
        {
            return Clipboard.GetText();
        }
        catch
        {
            return string.Empty;
        }
    }

    private static void TrySetLegacyClipboardText(string text)
    {
        if (string.IsNullOrEmpty(text))
            return;

        try
        {
            Clipboard.SetText(text);
        }
        catch
        {
            // ignore clipboard failures
        }
    }

    private void HandleClassicLegacyButtonClicked(LoginUiClassicClickKind kind, int index)
    {
        switch (kind)
        {
            case LoginUiClassicClickKind.LoginNewAccount:
                PrefillAndShowRegister();
                break;
            case LoginUiClassicClickKind.LoginOk:
                NormalizeClassicLoginAccountText();
                BeginLoginUiPrimaryAction();
                break;
            case LoginUiClassicClickKind.LoginChangePassword:
                PrefillAndShowChangePassword();
                break;
            case LoginUiClassicClickKind.LoginClose:
                Close();
                break;
            case LoginUiClassicClickKind.ChangePwdOk:
                TryPlayLegacyClickSound(MirLegacyClickSound.Normal);
                BeginLoginUiPrimaryAction();
                break;
            case LoginUiClassicClickKind.ChangePwdCancel:
                TryPlayLegacyClickSound(MirLegacyClickSound.Normal);
                ShowLoginUi(LoginUiScreen.Login);
                break;
            case LoginUiClassicClickKind.NewAccountOk:
                TryPlayLegacyClickSound(MirLegacyClickSound.Normal);
                BeginLoginUiPrimaryAction();
                break;
            case LoginUiClassicClickKind.NewAccountCancel:
            case LoginUiClassicClickKind.NewAccountClose:
                TryPlayLegacyClickSound(MirLegacyClickSound.Normal);
                ShowLoginUi(LoginUiScreen.Login);
                break;
            case LoginUiClassicClickKind.ServerClose:
                TryPlayLegacyClickSound(MirLegacyClickSound.Normal);
                Close();
                break;
            case LoginUiClassicClickKind.ServerSelect:
            {
                int selectedIndex = Math.Clamp(index, 0, Math.Max(0, _uiServers.Count - 1));
                _uiServerSelectedIndex = selectedIndex;

                if (selectedIndex >= 0 && selectedIndex < _uiServers.Count)
                {
                    string serverName = _uiServers[selectedIndex].Name.Trim();
                    if (!string.IsNullOrWhiteSpace(serverName))
                    {
                        MirStartupInfo current = EnsureStartupInfo("select-server-classic");
                        _startup = current with { ServerName = serverName };
                        _selectedServerName = serverName;
                        _lblStartup.Text = $"登录网关: {_startup.ServerAddress}:{_startup.ServerPort}  服务器名: {_startup.ServerName}  资源目录: {_startup.ResourceDir}";
                        SelectServerInUi(serverName);
                        _selectServerScene.SelectServer(serverName);
                    }
                }

                TryPlayLegacyClickSound(MirLegacyClickSound.Normal);
                BeginLoginUiPrimaryAction();
                break;
            }
            case LoginUiClassicClickKind.CharSelect0:
                LoginUiClassicSelectCharacter(0);
                break;
            case LoginUiClassicClickKind.CharSelect1:
                LoginUiClassicSelectCharacter(1);
                break;
            case LoginUiClassicClickKind.CharStart:
                if (IsClassicSelectCharacterStartButtonLocked())
                    return;
                TryPlayLegacyClickSound(MirLegacyClickSound.Normal);
                BeginLoginUiPrimaryAction();
                break;
            case LoginUiClassicClickKind.CharNew:
                TryPlayLegacyClickSound(MirLegacyClickSound.Normal);
                LoginUiClassicBeginCreateCharacter();
                break;
            case LoginUiClassicClickKind.CharErase:
                TryPlayLegacyClickSound(MirLegacyClickSound.Normal);
                HandleClassicCharacterErase();
                break;
            case LoginUiClassicClickKind.CharRestoreDeleted:
                TryPlayLegacyClickSound(MirLegacyClickSound.Normal);
                BeginInvoke(async () =>
                {
                    try { await LoginUiOpenDeletedListAsync().ConfigureAwait(true); } catch { /* ignore */ }
                });
                break;
            case LoginUiClassicClickKind.CharExit:
                TryPlayLegacyClickSound(MirLegacyClickSound.Normal);
                Close();
                break;
            case LoginUiClassicClickKind.RestoreClose:
                TryPlayLegacyClickSound(MirLegacyClickSound.Normal);
                CloseRestoreDeletedCharacterList();
                break;
            case LoginUiClassicClickKind.RestoreConfirm:
                TryPlayLegacyClickSound(MirLegacyClickSound.Normal);
                BeginLoginUiPrimaryAction();
                break;
            case LoginUiClassicClickKind.CreateClose:
                TryPlayLegacyClickSound(MirLegacyClickSound.Normal);
                LoginUiClassicCancelCreateCharacter();
                break;
            case LoginUiClassicClickKind.CreateOk:
                TryPlayLegacyClickSound(MirLegacyClickSound.Normal);
                BeginLoginUiPrimaryAction();
                break;
            case LoginUiClassicClickKind.CreateJob:
            {
                TryPlayLegacyClickSound(MirLegacyClickSound.Normal);
                if (MirLegacySelectCharacterRules.TrySelectCreateCharacterJob(index, _uiNewCharJob, out byte selectedJob))
                {
                    _uiNewCharJob = selectedJob;
                    LoginUiClassicUpdateCreatePreview();
                }
                break;
            }
            case LoginUiClassicClickKind.CreateSex:
            {
                TryPlayLegacyClickSound(MirLegacyClickSound.Normal);
                if (MirLegacySelectCharacterRules.TrySelectCreateCharacterSex(index, _uiNewCharSex, out byte selectedSex))
                {
                    _uiNewCharSex = selectedSex;
                    LoginUiClassicUpdateCreatePreview();
                }
                break;
            }
            case LoginUiClassicClickKind.CreateHairPrev:
            case LoginUiClassicClickKind.CreateHairNext:
                TryPlayLegacyClickSound(MirLegacyClickSound.Normal);
                break;
        }
    }

    private void HandleClassicCharacterErase()
    {
        if (!TryGetClassicDeleteCharacterName(out string name))
            return;

        ShowModal(
            "确认删除",
            MirLegacySelectCharacterRules.FormatDeleteCharacterConfirmMessage(name),
            UiModalButtons.YesNo,
            result =>
            {
                if (result == UiModalResult.Yes)
                {
                    BeginInvoke(async () =>
                    {
                        try { await LoginUiDeleteSelectedCharacterAsync().ConfigureAwait(true); } catch { /* ignore */ }
                    });
                }
            });
    }

    private void NormalizeClassicLoginAccountText()
    {
        if (_classicLoginAccountEdit == null)
            return;

        string normalized = _classicLoginAccountEdit.Text.Trim().ToLowerInvariant();
        if (!string.Equals(_classicLoginAccountEdit.Text, normalized, StringComparison.Ordinal))
            _classicLoginAccountEdit.Text = normalized;

        _uiLoginAccount.Set(normalized);
    }

    private bool TryHandleClassicLoginMouseDown(Vector2 logical, bool left, bool right)
    {
        if (_loginUiModal != null || _uiTextPrompt != null)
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

        MirLegacyMouseButton button = left ? MirLegacyMouseButton.Left : MirLegacyMouseButton.Right;
        return manager.MouseDown(button, GetLegacyMouseShiftState(left, right), (int)logical.X, (int)logical.Y);
    }

    private bool TryHandleClassicLoginMouseMove(Vector2 logical)
    {
        if (_uiTextPrompt != null || _loginUiModal != null)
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

        manager.MouseMove(GetLegacyMouseShiftState(
            (Control.MouseButtons & MouseButtons.Left) != 0,
            (Control.MouseButtons & MouseButtons.Right) != 0), (int)logical.X, (int)logical.Y);
        return true;
    }

    private bool TryHandleClassicLoginMouseUp(Vector2 logical, bool left, bool right)
    {
        if ((!left && !right) || _loginUiModal != null || _uiTextPrompt != null)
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

        MirLegacyMouseButton button = left ? MirLegacyMouseButton.Left : MirLegacyMouseButton.Right;
        bool handled = manager.MouseUp(button, GetLegacyMouseShiftState(left, right), (int)logical.X, (int)logical.Y);
        if (right && !LoginUiLegacyEditContextMenuVisible)
            ClearLoginUiLegacyEditContextMenu();

        return handled || right;
    }

    private bool TryHandleClassicLoginCmdKey(Keys keyData)
    {
        if (_loginUiModal != null || _uiTextPrompt != null)
            return false;

        EnsureActiveClassicLegacyUi(GetLoginUiLogicalSizeFallback());

        Keys keyCode = keyData & Keys.KeyCode;
        MirLegacyShiftState shift = GetLegacyKeyShiftState(keyData);
        bool ctrl = (keyData & Keys.Control) != 0;
        bool alt = (keyData & Keys.Alt) != 0;

        if (_loginUiScreen == LoginUiScreen.Login &&
            !ctrl &&
            !alt &&
            keyCode == Keys.Enter)
        {
            NormalizeClassicLoginAccountText();
            BeginLoginUiPrimaryAction();
            return true;
        }

        if (_loginUiScreen == LoginUiScreen.Login &&
            _classicLoginLegacyUiManager != null &&
            _classicLoginAccountEdit != null &&
            _classicLoginPasswordEdit != null &&
            !ctrl &&
            !alt &&
            ReferenceEquals(_classicLoginLegacyUiManager.FocusedControl, _classicLoginAccountEdit))
        {
            MirLegacyLoginInputDecision decision = MirLegacyLoginInputRules.HandleAccountKeyDown(
                (int)keyCode,
                hasAccount: !string.IsNullOrWhiteSpace(_classicLoginAccountEdit.Text));
            if (decision.Consumed)
            {
                NormalizeClassicLoginAccountText();
                ApplyClassicLoginInputDecision(decision);
                return true;
            }
        }

        if (_loginUiScreen == LoginUiScreen.Login &&
            _classicLoginLegacyUiManager != null &&
            _classicLoginAccountEdit != null &&
            _classicLoginPasswordEdit != null &&
            !ctrl &&
            !alt &&
            ReferenceEquals(_classicLoginLegacyUiManager.FocusedControl, _classicLoginPasswordEdit))
        {
            MirLegacyLoginInputDecision decision = MirLegacyLoginInputRules.HandlePasswordKeyDown(
                (int)keyCode,
                accountEmpty: string.IsNullOrWhiteSpace(_classicLoginAccountEdit.Text),
                passwordEmpty: string.IsNullOrEmpty(_classicLoginPasswordEdit.Text));
            if (decision.Consumed)
            {
                NormalizeClassicLoginAccountText();
                ApplyClassicLoginInputDecision(decision);
                return true;
            }
        }

        if (!ctrl && !alt && keyCode == Keys.Enter)
        {
            if (TryHandleClassicNewAccountEnterKey() || TryHandleClassicChangePasswordEnterKey())
                return true;
        }

        if (!ctrl && !alt && keyCode == Keys.Tab && TryHandleClassicAccountDialogTabKey(backward: (keyData & Keys.Shift) != 0))
            return true;

        MirLegacyUiManager? editManager = _loginUiScreen switch
        {
            LoginUiScreen.Login => _classicLoginLegacyUiManager,
            LoginUiScreen.ChangePassword => _classicChangePasswordLegacyUiManager,
            LoginUiScreen.Register or LoginUiScreen.UpdateAccount => _classicNewAccountLegacyUiManager,
            LoginUiScreen.CreateCharacter => _classicCreateCharacterLegacyUiManager,
            _ => null
        };
        if (editManager == null)
            return false;

        if (!alt && ctrl)
        {
            char ctrlKey = keyCode switch
            {
                Keys.A => (char)1,
                Keys.C => (char)3,
                Keys.V => (char)22,
                Keys.X => (char)24,
                _ => '\0'
            };

            if (ctrlKey != '\0')
                return editManager.KeyPress(new MirLegacyKeyPressEventArgs(ctrlKey, shift));
        }

        if (!ctrl && !alt && keyCode == Keys.Back)
            return editManager.KeyPress(new MirLegacyKeyPressEventArgs((char)MirLegacyKeys.Backspace, shift));

        if (!ctrl && !alt && keyCode is Keys.Left or Keys.Right or Keys.Home or Keys.End or Keys.Delete)
            return editManager.KeyDown(new MirLegacyKeyDownEventArgs((int)keyCode, shift));

        return false;
    }

    private bool TryHandleClassicAccountDialogTabKey(bool backward)
    {
        switch (_loginUiScreen)
        {
            case LoginUiScreen.ChangePassword:
            {
                int current = GetClassicFocusedEditIndex(
                    _classicChangePasswordLegacyUiManager,
                    _classicChangePasswordEdits,
                    GetClassicChangePasswordField,
                    LegacyLoginAccountDialogRules.ChangePasswordFieldCount);
                if (current < 0)
                    current = backward ? 0 : -1;

                int next = LegacyLoginAccountDialogRules.GetNextChangePasswordFieldIndex(current, backward);
                return TryFocusClassicChangePasswordField(next);
            }
            case LoginUiScreen.Register:
            case LoginUiScreen.UpdateAccount:
            {
                int current = GetClassicFocusedEditIndex(
                    _classicNewAccountLegacyUiManager,
                    _classicNewAccountEdits,
                    GetClassicNewAccountField,
                    LegacyLoginAccountDialogRules.NewAccountFieldCount);
                if (current < 0)
                    current = backward ? 0 : -1;

                int next = LegacyLoginAccountDialogRules.GetNextNewAccountFieldIndex(current, LoginUiLegacyEnglishVersion, backward);
                return TryFocusClassicNewAccountField(next);
            }
            default:
                return false;
        }
    }

    private int GetClassicFocusedEditIndex(
        MirLegacyUiManager? manager,
        MirLegacyTextEdit[]? edits,
        Func<int, UiTextInput?> getField,
        int count)
    {
        if (edits != null && manager?.FocusedControl != null)
        {
            for (int i = 0; i < Math.Min(count, edits.Length); i++)
            {
                if (ReferenceEquals(manager.FocusedControl, edits[i]))
                    return i;
            }
        }

        if (_uiFocusedInput == null)
            return -1;

        for (int i = 0; i < count; i++)
        {
            if (ReferenceEquals(getField(i), _uiFocusedInput))
                return i;
        }

        return -1;
    }

    private bool TryFocusClassicChangePasswordField(int index)
    {
        UiTextInput? field = GetClassicChangePasswordField(index);
        if (field == null)
            return false;

        FocusField(field);
        return true;
    }

    private bool TryFocusClassicNewAccountField(int index)
    {
        if (!LegacyLoginAccountDialogRules.IsNewAccountFieldVisible(index, LoginUiLegacyEnglishVersion))
            return false;

        UiTextInput? field = GetClassicNewAccountField(index);
        if (field == null)
            return false;

        FocusField(field);
        return true;
    }

    private bool TryHandleClassicLoginKeyPress(char keyChar)
    {
        if (_loginUiModal != null || _uiTextPrompt != null)
            return false;

        EnsureActiveClassicLegacyUi(GetLoginUiLogicalSizeFallback());

        MirLegacyUiManager? editManager = _loginUiScreen switch
        {
            LoginUiScreen.Login => _classicLoginLegacyUiManager,
            LoginUiScreen.ChangePassword => _classicChangePasswordLegacyUiManager,
            LoginUiScreen.Register or LoginUiScreen.UpdateAccount => _classicNewAccountLegacyUiManager,
            LoginUiScreen.CreateCharacter => _classicCreateCharacterLegacyUiManager,
            _ => null
        };
        if (editManager == null)
            return false;

        bool handled = editManager.KeyPress(new MirLegacyKeyPressEventArgs(keyChar));
        if (!char.IsControl(keyChar))
        {
            string focused = editManager.FocusedControl?.GetType().Name ?? "<none>";
            int accountLen = _uiLoginAccount.Text.Length;
            int passwordLen = _uiLoginPassword.Text.Length;
            AppendLoginInputDebug($"classic manager keypress handled={handled} code={(int)keyChar} screen={_loginUiScreen} managerFocus={focused} uiFocus={_uiFocusedInput?.Label ?? "<none>"} accLen={accountLen} pwdLen={passwordLen}");
        }

        return handled;
    }

    private void ApplyClassicLoginInputDecision(MirLegacyLoginInputDecision decision)
    {
        switch (decision.Action)
        {
            case MirLegacyLoginInputAction.FocusAccount:
                if (_classicLoginLegacyUiManager != null && _classicLoginAccountEdit != null)
                {
                    _classicLoginLegacyUiManager.SetFocus(_classicLoginAccountEdit);
                    SetClassicLoginFocusedField(_uiLoginAccount);
                }
                break;
            case MirLegacyLoginInputAction.FocusPassword:
                if (_classicLoginLegacyUiManager != null && _classicLoginPasswordEdit != null)
                {
                    _classicLoginLegacyUiManager.SetFocus(_classicLoginPasswordEdit);
                    SetClassicLoginFocusedField(_uiLoginPassword);
                }
                break;
            case MirLegacyLoginInputAction.Submit:
                BeginLoginUiPrimaryAction();
                break;
        }
    }

    private static MirLegacyShiftState GetLegacyMouseShiftState(bool left, bool right)
    {
        MirLegacyShiftState shift = MirLegacyShiftState.None;
        if (left)
            shift |= MirLegacyShiftState.Left;
        if (right)
            shift |= MirLegacyShiftState.Right;
        if ((ModifierKeys & Keys.Shift) != 0)
            shift |= MirLegacyShiftState.Shift;
        if ((ModifierKeys & Keys.Control) != 0)
            shift |= MirLegacyShiftState.Ctrl;
        if ((ModifierKeys & Keys.Alt) != 0)
            shift |= MirLegacyShiftState.Alt;
        return shift;
    }

    private static MirLegacyShiftState GetLegacyKeyShiftState(Keys keyData)
    {
        MirLegacyShiftState shift = MirLegacyShiftState.None;
        if ((keyData & Keys.Shift) != 0)
            shift |= MirLegacyShiftState.Shift;
        if ((keyData & Keys.Control) != 0)
            shift |= MirLegacyShiftState.Ctrl;
        if ((keyData & Keys.Alt) != 0)
            shift |= MirLegacyShiftState.Alt;
        return shift;
    }

    private static bool IsClassicLoginUiScreen(LoginUiScreen screen) =>
        screen is LoginUiScreen.Login or
        LoginUiScreen.ChangePassword or
        LoginUiScreen.Register or
        LoginUiScreen.UpdateAccount or
        LoginUiScreen.SelectServer or
        LoginUiScreen.OpeningDoor or
        LoginUiScreen.SelectCharacter or
        LoginUiScreen.CreateCharacter or
        LoginUiScreen.RestoreDeletedCharacter;

    private bool ShouldSuppressLoginUiGenericFallback() =>
        LegacyLoginUiFallbackRules.ShouldSuppressGenericFallback(
            _loginUiScreen != LoginUiScreen.None,
            IsClassicLoginUiScreen(_loginUiScreen),
            _uiTextPrompt != null,
            _loginUiModal != null);

    private bool ShouldSkipLoginUiGenericScreenFallback() =>
        LegacyLoginUiFallbackRules.ShouldSkipGenericScreenFallback(_loginUiScreen != LoginUiScreen.None);

    private bool ShouldConsumeLoginUiGenericInputFallback() =>
        LegacyLoginUiFallbackRules.ShouldConsumeGenericInputFallback(
            IsClassicLoginUiScreen(_loginUiScreen),
            _uiTextPrompt != null,
            _loginUiModal != null);

    private static (int X, int Y) GetClassicUiBaseOrigin(DrawingSize logicalSize)
    {
        const int baseWidth = 800;
        const int baseHeight = 600;
        int x = (logicalSize.Width - baseWidth) / 2;
        int y = (logicalSize.Height - baseHeight) / 2;
        return (x, y);
    }

    private void SetClassicPressed(LoginUiClassicClickKind kind, int index = 0)
    {
        _loginUiClassicPressedKind = kind;
        _loginUiClassicPressedIndex = index;
        _loginUiClassicPressedMs = Environment.TickCount64;
    }

    private bool IsClassicPressed(LoginUiClassicClickKind kind, int index = 0)
    {
        if (_loginUiClassicPressedKind != kind)
            return false;
        if (_loginUiClassicPressedIndex != index)
            return false;

        long age = Environment.TickCount64 - _loginUiClassicPressedMs;
        if (age < 0)
            age = 0;

        return age <= PressFlashMs;
    }

    private bool TryGetLoginUiTexture(VulkanFrame frame, string archivePath, int imageIndex, out VulkanTexture2D texture)
    {
        texture = null!;

        if (_wilTextureCache == null || _dataTextureCache == null)
            return false;

        static bool IsWilLike(string path) =>
            path.EndsWith(".wil", StringComparison.OrdinalIgnoreCase) ||
            path.EndsWith(".wis", StringComparison.OrdinalIgnoreCase) ||
            path.EndsWith(".wix", StringComparison.OrdinalIgnoreCase) ||
            path.EndsWith(".wzl", StringComparison.OrdinalIgnoreCase) ||
            path.EndsWith(".wzx", StringComparison.OrdinalIgnoreCase);

        if (IsWilLike(archivePath))
        {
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

            _ = _wilImageCache.GetImageAsyncFullPath(key.WilPath, key.ImageIndex);
            return false;
        }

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

        _ = _packDataImageCache.GetImageAsyncFullPath(dataKey.DataPath, dataKey.ImageIndex);
        return false;
    }

    private bool TryDrawLoginUiClassic(VulkanFrame frame, VulkanViewTransform view, out SpriteBatchStats stats)
    {
        stats = default;

        if (!LoginUiVisible)
            return false;

        if (_uiTextPrompt != null && !IsLegacyTextPrompt(_uiTextPrompt))
            return false;

        if (_spriteBatch == null || _whiteTexture == null)
            return false;

        if (!IsClassicLoginUiScreen(_loginUiScreen))
            return false;

        if (!TryEnsureLoginUiArchives())
            return false;

        string? chrSelPath = _loginUiChrSelPath;
        string? prgusePath = _loginUiPrgusePath;
        string? prguse3Path = _loginUiPrguse3Path;
        if (chrSelPath == null || prgusePath == null || prguse3Path == null)
            return false;

        int w = view.LogicalSize.Width;
        int h = view.LogicalSize.Height;
        if (w <= 0 || h <= 0)
            return false;

        (int baseX, int baseY) = GetClassicUiBaseOrigin(view.LogicalSize);
        DrawingRectangle full = new(0, 0, w, h);

        long nowMs = Environment.TickCount64;
        if (_loginUiClassicPressedKind != LoginUiClassicClickKind.None &&
            !IsClassicPressed(_loginUiClassicPressedKind, _loginUiClassicPressedIndex))
        {
            _loginUiClassicPressedKind = LoginUiClassicClickKind.None;
        }

        _loginUiClassicClickPoints.Clear();

        bool switchToSelectCharacter = false;

        _spriteBatch.Begin(frame.CommandList, view, SpriteSampler.Point, SpriteBlendMode.AlphaBlend);
        _spriteBatch.Draw(_whiteTexture, full, color: new Color4(0, 0, 0, 1f));

        switch (_loginUiScreen)
        {
            case LoginUiScreen.Login:
                DrawLoginBackground(frame, chrSelPath, baseX, baseY);
                DrawLoginDialog(frame, view, prgusePath, prguse3Path);
                break;
            case LoginUiScreen.ChangePassword:
                DrawLoginBackground(frame, chrSelPath, baseX, baseY);
                DrawChangePasswordDialog(frame, view, prgusePath);
                break;
            case LoginUiScreen.Register:
            case LoginUiScreen.UpdateAccount:
                DrawLoginBackground(frame, chrSelPath, baseX, baseY);
                DrawNewAccountDialog(frame, view, prgusePath);
                break;
            case LoginUiScreen.SelectServer:
                DrawLoginBackground(frame, chrSelPath, baseX, baseY);
                DrawSelectServerDialog(frame, view, prgusePath, prguse3Path);
                break;
            case LoginUiScreen.OpeningDoor:
            {
                DrawLoginBackground(frame, chrSelPath, baseX, baseY);

                if (!_loginUiDoorPlayedSfx)
                {
                    _loginUiDoorPlayedSfx = true;
                    _soundManager.PlaySfxById(soundId: 100, volume: 0.8f);
                }

                if (TryGetLoginUiTexture(frame, chrSelPath, _loginScene.DoorImageIndex, out VulkanTexture2D door))
                    _spriteBatch.Draw(door, new DrawingRectangle(baseX + 152, baseY + 96, door.Width, door.Height));

                if (_loginUiDoorCharactersReady && _loginScene.DoorAnimationComplete)
                    switchToSelectCharacter = true;

                break;
            }
            case LoginUiScreen.SelectCharacter:
            case LoginUiScreen.CreateCharacter:
            case LoginUiScreen.RestoreDeletedCharacter:
                DrawSelectCharacterScene(frame, view, baseX, baseY, nowMs);
                break;
        }

        if (_loginUiModal != null)
            _ = DrawLoginUiModal(frame, full);
        else if (_uiTextPrompt != null)
            _ = TryDrawLegacyTextPrompt(frame, full);

        DrawLoginUiLegacyEditContextMenuBackground();

        _spriteBatch.End();
        stats = _spriteBatch.Stats;
        _loginUiClassicFrameRendered = true;

        if (switchToSelectCharacter && _loginUiScreen == LoginUiScreen.OpeningDoor)
            ShowLoginUi(LoginUiScreen.SelectCharacter);

        return true;
    }

    private void DrawLoginBackground(VulkanFrame frame, string chrSelPath, int baseX, int baseY)
    {
        if (_spriteBatch == null)
            return;

        if (TryGetLoginUiTexture(frame, chrSelPath, imageIndex: 22, out VulkanTexture2D bg))
            _spriteBatch.Draw(bg, new DrawingRectangle(baseX, baseY, bg.Width, bg.Height));
    }

    private void AddClassicClickWithTexture(VulkanFrame frame, string archivePath, int imageIndex, int x, int y, LoginUiClassicClickKind kind, int index = 0)
    {
        if (!TryGetLoginUiTexture(frame, archivePath, imageIndex, out VulkanTexture2D tex))
            return;

        _loginUiClassicClickPoints.Add(new LoginUiClassicClickPoint(kind, new DrawingRectangle(x, y, tex.Width, tex.Height), index));
    }

    // Implemented in later patches (focus: Delphi-like visuals + click layout).
    private void DrawLoginDialog(VulkanFrame frame, VulkanViewTransform view, string prgusePath, string prguse3Path)
    {
        if (_spriteBatch == null)
            return;

        EnsureClassicLoginLegacyUi(view.LogicalSize);

        if (!TryGetLoginUiTexture(frame, prguse3Path, imageIndex: 18, out VulkanTexture2D loginDlg))
            return;

        int w = view.LogicalSize.Width;
        int h = view.LogicalSize.Height;

        int dlgX = (w - loginDlg.Width) / 2;
        int dlgY = (h - loginDlg.Height) / 2;
        UpdateClassicLoginDialogLayout(dlgX, dlgY, loginDlg.Width, loginDlg.Height);
        _spriteBatch.Draw(loginDlg, new DrawingRectangle(dlgX, dlgY, loginDlg.Width, loginDlg.Height));

        DrawingRectangle rAcc = new(dlgX + 125, dlgY + 75, 136, 16);
        DrawingRectangle rPwd = new(dlgX + 125, dlgY + 107, 136, 16);
        _loginUiClassicClickPoints.Add(new LoginUiClassicClickPoint(LoginUiClassicClickKind.FocusAccount, rAcc));
        _loginUiClassicClickPoints.Add(new LoginUiClassicClickPoint(LoginUiClassicClickKind.FocusPassword, rPwd));

        if (_classicLoginNewButton != null)
            ConfigureClassicLoginButton(_classicLoginNewButton, prgusePath, 61, MirLegacyClickSound.Stone);
        if (_classicLoginOkButton != null)
            ConfigureClassicLoginButton(_classicLoginOkButton, prguse3Path, 10, MirLegacyClickSound.Stone);
        if (_classicLoginChangePasswordButton != null)
            ConfigureClassicLoginButton(_classicLoginChangePasswordButton, prguse3Path, 28, MirLegacyClickSound.Stone);
        if (_classicLoginCloseButton != null)
            ConfigureClassicLoginButton(_classicLoginCloseButton, prgusePath, 64, MirLegacyClickSound.Normal);

        DrawClassicLoginOverlayButton(frame, prgusePath, 61, _classicLoginNewButton);
        DrawClassicLoginOverlayButton(frame, prguse3Path, 10, _classicLoginOkButton);
        DrawClassicLoginOverlayButton(frame, prguse3Path, 28, _classicLoginChangePasswordButton);
        DrawClassicLoginOverlayButton(frame, prgusePath, 64, _classicLoginCloseButton);
    }

    private void DrawClassicLoginOverlayButton(
        VulkanFrame frame,
        string archivePath,
        int imageIndex,
        MirLegacyButton? button,
        LoginUiClassicClickKind kind = LoginUiClassicClickKind.None,
        int index = 0,
        int? pressedImageIndex = null)
    {
        if (_spriteBatch == null || button == null)
            return;

        button.FaceIndex = imageIndex;
        button.DownIndex = pressedImageIndex ?? button.FaceIndex;

        if (!TryGetLoginUiTexture(frame, archivePath, imageIndex, out VulkanTexture2D tex))
            return;

        button.Width = tex.Width;
        button.Height = tex.Height;

        if (button.Downed)
        {
            int x = button.SurfaceX(button.Left);
            int y = button.SurfaceY(button.Top);
            DrawingRectangle rect = new(x, y, tex.Width, tex.Height);
            _spriteBatch.Draw(tex, rect);
        }

        if (kind != LoginUiClassicClickKind.None)
            _loginUiClassicClickPoints.Add(new LoginUiClassicClickPoint(kind, new DrawingRectangle(
                button.SurfaceX(button.Left),
                button.SurfaceY(button.Top),
                tex.Width,
                tex.Height), index));
    }

    private void DrawClassicLegacyButton(
        VulkanFrame frame,
        string archivePath,
        int imageIndex,
        MirLegacyButton? button,
        LoginUiClassicClickKind kind = LoginUiClassicClickKind.None,
        int index = 0,
        int? pressedImageIndex = null)
    {
        if (_spriteBatch == null || button == null)
            return;

        ConfigureClassicLegacyButton(button, archivePath, imageIndex, MirLegacyClickSound.Normal, pressedImageIndex);

        int drawIndex = button.CurrentImageIndex;

        if (!TryGetLoginUiTexture(frame, archivePath, drawIndex, out VulkanTexture2D tex) &&
            drawIndex != imageIndex)
        {
            drawIndex = imageIndex;
        }

        if (!TryGetLoginUiTexture(frame, archivePath, drawIndex, out tex))
            return;

        button.Width = tex.Width;
        button.Height = tex.Height;

        int x = button.SurfaceX(button.Left);
        int y = button.SurfaceY(button.Top);
        DrawingRectangle rect = new(x, y, tex.Width, tex.Height);
        _spriteBatch.Draw(tex, rect);

        if (kind != LoginUiClassicClickKind.None)
            _loginUiClassicClickPoints.Add(new LoginUiClassicClickPoint(kind, rect, index));
    }

    private void DrawChangePasswordDialog(VulkanFrame frame, VulkanViewTransform view, string prgusePath)
    {
        if (_spriteBatch == null || _whiteTexture == null)
            return;

        EnsureClassicChangePasswordLegacyUi(view.LogicalSize);

        // Delphi Var_UI=185: DChgPw (Prguse:50), centered; TEdit overlays for input fields.
        if (!TryGetLoginUiTexture(frame, prgusePath, imageIndex: 50, out VulkanTexture2D dlg))
            return;

        int w = view.LogicalSize.Width;
        int h = view.LogicalSize.Height;
        int dlgX = (w - dlg.Width) / 2;
        int dlgY = (h - dlg.Height) / 2;
        UpdateClassicChangePasswordDialogLayout(dlgX, dlgY, dlg.Width, dlg.Height);
        _spriteBatch.Draw(dlg, new DrawingRectangle(dlgX, dlgY, dlg.Width, dlg.Height));

        DrawClassicLegacyEditSelectionBackgrounds(_classicChangePasswordLegacyUiManager, _classicChangePasswordEdits);
        for (int i = 0; i < 4; i++)
            AddClassicLegacyEditClickPoint(LoginUiClassicClickKind.ChangePwdFocusField, _classicChangePasswordEdits, i);

        DrawClassicLegacyButton(frame, prgusePath, 81, _classicChangePasswordOkButton, LoginUiClassicClickKind.ChangePwdOk);
        DrawClassicLegacyButton(frame, prgusePath, 52, _classicChangePasswordCancelButton, LoginUiClassicClickKind.ChangePwdCancel);
    }

    private void DrawNewAccountDialog(VulkanFrame frame, VulkanViewTransform view, string prgusePath)
    {
        if (_spriteBatch == null || _whiteTexture == null)
            return;

        EnsureClassicNewAccountLegacyUi(view.LogicalSize);

        // Delphi Var_UI=185: DNewAccount (Prguse:63), centered; Win32 TEdit overlays for input fields.
        if (!TryGetLoginUiTexture(frame, prgusePath, imageIndex: 63, out VulkanTexture2D dlg))
            return;

        int w = view.LogicalSize.Width;
        int h = view.LogicalSize.Height;
        int dlgX = (w - dlg.Width) / 2;
        int dlgY = (h - dlg.Height) / 2;
        UpdateClassicNewAccountDialogLayout(dlgX, dlgY, dlg.Width, dlg.Height);
        _spriteBatch.Draw(dlg, new DrawingRectangle(dlgX, dlgY, dlg.Width, dlg.Height));

        DrawClassicLegacyEditSelectionBackgrounds(_classicNewAccountLegacyUiManager, _classicNewAccountEdits);
        for (int i = 0; i < 13; i++)
            AddClassicLegacyEditClickPoint(LoginUiClassicClickKind.NewAccountFocusField, _classicNewAccountEdits, i);

        DrawClassicLegacyButton(frame, prgusePath, 62, _classicNewAccountOkButton, LoginUiClassicClickKind.NewAccountOk);
        DrawClassicLegacyButton(frame, prgusePath, 52, _classicNewAccountCancelButton, LoginUiClassicClickKind.NewAccountCancel);
        DrawClassicLegacyButton(frame, prgusePath, 64, _classicNewAccountCloseButton, LoginUiClassicClickKind.NewAccountClose);
    }
    private void DrawSelectServerDialog(VulkanFrame frame, VulkanViewTransform view, string prgusePath, string prguse3Path)
    {
        if (_spriteBatch == null)
            return;

        EnsureClassicSelectServerLegacyUi(view.LogicalSize);

        if (!TryGetLoginUiTexture(frame, prgusePath, imageIndex: 256, out VulkanTexture2D dlg))
            return;

        int w = view.LogicalSize.Width;
        int h = view.LogicalSize.Height;

        int dlgX = (w - dlg.Width) / 2;
        int dlgY = (h - dlg.Height) / 2;
        UpdateClassicSelectServerDialogLayout(dlgX, dlgY, dlg.Width, dlg.Height);
        _spriteBatch.Draw(dlg, new DrawingRectangle(dlgX, dlgY, dlg.Width, dlg.Height));

        // Close button.
        DrawClassicLegacyButton(frame, prgusePath, 64, _classicSelectServerCloseButton, LoginUiClassicClickKind.ServerClose);

        int visible = Math.Min(6, _uiServers.Count);

        for (int i = 0; i < visible; i++)
        {
            if (_classicSelectServerButtons == null || i >= _classicSelectServerButtons.Length)
                continue;

            DrawClassicLegacyButton(frame, prguse3Path, 2, _classicSelectServerButtons[i], LoginUiClassicClickKind.ServerSelect, i, pressedImageIndex: 3);
        }
    }
    private void DrawSelectCharacterScene(VulkanFrame frame, VulkanViewTransform view, int baseX, int baseY, long nowMs)
    {
        if (_spriteBatch == null)
            return;

        EnsureClassicSelectCharacterLegacyUi(view.LogicalSize);

        string? prgusePath = _loginUiPrgusePath;
        string? prguse3Path = _loginUiPrguse3Path;
        string? chrSelPath = _loginUiChrSelPath;
        if (prgusePath == null || prguse3Path == null || chrSelPath == null)
            return;

        if (TryGetLoginUiTexture(frame, prguse3Path, imageIndex: 400, out VulkanTexture2D bg))
        {
            int x = (view.LogicalSize.Width - bg.Width) / 2;
            int y = (view.LogicalSize.Height - bg.Height) / 2;
            _spriteBatch.Draw(bg, new DrawingRectangle(x, y, bg.Width, bg.Height));
        }

        DrawCharacterSlots(frame, chrSelPath, baseX, baseY, nowMs);

        DrawClassicLegacyButton(frame, prgusePath, 66, _classicCharSelect0Button, LoginUiClassicClickKind.CharSelect0);
        DrawClassicLegacyButton(frame, prgusePath, 67, _classicCharSelect1Button, LoginUiClassicClickKind.CharSelect1);

        // Start button:
        // - Var_UI=185: NewopUI index 60 at (center +5, baseY +455)
        // - Var_UI=176: Prguse index 68 at (center +19, baseY +456)
        if (_loginUiOpUiPath != null && TryGetLoginUiTexture(frame, _loginUiOpUiPath, imageIndex: 60, out _))
        {
            if (_classicCharStartButton != null)
            {
                _classicCharStartButton.Left = ((view.LogicalSize.Width - 68) / 2) + 5 - baseX;
                _classicCharStartButton.Top = 455;
                DrawClassicLegacyButton(frame, _loginUiOpUiPath, 60, _classicCharStartButton, LoginUiClassicClickKind.CharStart, pressedImageIndex: 61);
                if (_selectCharacterScene.StartButtonRevealPending && _classicCharStartButton.Height > 0)
                {
                    _selectCharacterScene.StartStartButtonReveal(_classicCharStartButton.Height);
                }

                int startButtonTag = _selectCharacterScene.StartButtonTag;
                if (startButtonTag > 0)
                {
                    if (_whiteTexture != null)
                    {
                        (int x, int y, int w, int h) = MirLegacySelectCharacterAnimationRules.GetStartButtonOverlayBounds(
                            _classicCharStartButton.SurfaceX(_classicCharStartButton.Left),
                            _classicCharStartButton.SurfaceY(_classicCharStartButton.Top),
                            _classicCharStartButton.Width,
                            _classicCharStartButton.Height,
                            startButtonTag);
                        if (h > 0)
                            _spriteBatch.Draw(_whiteTexture, new DrawingRectangle(x, y, w, h), color: new Color4(0, 0, 0, MirLegacySelectCharacterAnimationRules.StartButtonOverlayOpacity));
                    }
                }

                _classicCharStartButton.ButtonState = _selectCharacterScene.StartButtonLocked
                    ? MirLegacyButtonState.Disabled
                    : MirLegacyButtonState.Normal;
                _classicCharStartButton.Tag = startButtonTag;
            }
        }
        else if (TryGetLoginUiTexture(frame, prgusePath, imageIndex: 68, out _))
        {
            if (_classicCharStartButton != null)
            {
                _classicCharStartButton.Left = ((view.LogicalSize.Width - 68) / 2) + 19 - baseX;
                _classicCharStartButton.Top = 456;
                DrawClassicLegacyButton(frame, prgusePath, 68, _classicCharStartButton, LoginUiClassicClickKind.CharStart);
                _selectCharacterScene.ResetStartButtonReveal();
                _classicCharStartButton.ButtonState = MirLegacyButtonState.Normal;
                _classicCharStartButton.Tag = 0;
            }
        }

        // New / Erase / RestoreDeleted / Exit.
        DrawClassicLegacyButton(frame, prgusePath, 69, _classicCharNewButton, LoginUiClassicClickKind.CharNew);
        DrawClassicLegacyButton(frame, prgusePath, 70, _classicCharEraseButton, LoginUiClassicClickKind.CharErase);
        DrawClassicLegacyButton(frame, prgusePath, 405, _classicCharRestoreDeletedButton, LoginUiClassicClickKind.CharRestoreDeleted);
        DrawClassicLegacyButton(frame, prgusePath, 72, _classicCharExitButton, LoginUiClassicClickKind.CharExit);

        if (_loginUiScreen == LoginUiScreen.CreateCharacter)
            DrawCreateCharacterDialog(frame, prgusePath, baseX, baseY);

        if (_loginUiScreen == LoginUiScreen.RestoreDeletedCharacter)
            DrawRestoreDeletedDialog(frame, baseX, baseY);
    }

    private void DrawClassicButton(VulkanFrame frame, string archivePath, int imageIndex, int x, int y, LoginUiClassicClickKind kind)
    {
        if (_spriteBatch == null)
            return;

        int drawIndex = imageIndex;
        if (IsClassicPressed(kind) && TryGetLoginUiTexture(frame, archivePath, imageIndex + 1, out _))
            drawIndex = imageIndex + 1;

        if (!TryGetLoginUiTexture(frame, archivePath, drawIndex, out VulkanTexture2D tex))
            return;

        _spriteBatch.Draw(tex, new DrawingRectangle(x, y, tex.Width, tex.Height));
        _loginUiClassicClickPoints.Add(new LoginUiClassicClickPoint(kind, new DrawingRectangle(x, y, tex.Width, tex.Height)));
    }

    private void DrawCreateCharacterDialog(VulkanFrame frame, string prgusePath, int baseX, int baseY)
    {
        if (_spriteBatch == null)
            return;

        EnsureClassicCreateCharacterLegacyUi(new DrawingSize(baseX + 800, baseY + 600));

        if (!TryGetLoginUiTexture(frame, prgusePath, imageIndex: 73, out VulkanTexture2D dlg))
            return;

        int dlgX = _loginUiCreateSlotIndex == 0 ? baseX + 415 : baseX + 75;
        int dlgY = baseY + 15;
        UpdateClassicCreateCharacterLayout(baseX, baseY);
        _spriteBatch.Draw(dlg, new DrawingRectangle(dlgX, dlgY, dlg.Width, dlg.Height));

        DrawingRectangle name = new(dlgX + 73, dlgY + 109, 135, 15);
        _loginUiClassicClickPoints.Add(new LoginUiClassicClickPoint(LoginUiClassicClickKind.CreateFocusName, name));

        DrawClassicLegacyButton(frame, prgusePath, 64, _classicCreateCharacterCloseButton, LoginUiClassicClickKind.CreateClose);
        DrawClassicLegacyButton(frame, prgusePath, 62, _classicCreateCharacterOkButton, LoginUiClassicClickKind.CreateOk);
        if (_classicCreateCharacterJobButtons != null)
        {
            DrawClassicLegacyButton(frame, prgusePath, 74, _classicCreateCharacterJobButtons[0], LoginUiClassicClickKind.CreateJob, 0);
            DrawClassicLegacyButton(frame, prgusePath, 75, _classicCreateCharacterJobButtons[1], LoginUiClassicClickKind.CreateJob, 1);
            DrawClassicLegacyButton(frame, prgusePath, 76, _classicCreateCharacterJobButtons[2], LoginUiClassicClickKind.CreateJob, 2);
        }

        if (_classicCreateCharacterSexButtons != null)
        {
            DrawClassicLegacyButton(frame, prgusePath, 77, _classicCreateCharacterSexButtons[0], LoginUiClassicClickKind.CreateSex, 0);
            DrawClassicLegacyButton(frame, prgusePath, 78, _classicCreateCharacterSexButtons[1], LoginUiClassicClickKind.CreateSex, 1);
        }

        DrawClassicLegacyButton(frame, prgusePath, 79, _classicCreateCharacterHairPrevButton, LoginUiClassicClickKind.CreateHairPrev);
        DrawClassicLegacyButton(frame, prgusePath, 80, _classicCreateCharacterHairNextButton, LoginUiClassicClickKind.CreateHairNext);

    }
    private void DrawRestoreDeletedDialog(VulkanFrame frame, int baseX, int baseY)
    {
        if (_spriteBatch == null)
            return;

        string? prgusePath = _loginUiPrgusePath;
        string? prguse3Path = _loginUiPrguse3Path;
        if (prgusePath == null || prguse3Path == null)
            return;

        EnsureClassicRestoreDeletedLegacyUi(new DrawingSize(baseX + 800, baseY + 600));

        if (!TryGetLoginUiTexture(frame, prguse3Path, imageIndex: 406, out VulkanTexture2D dlg))
            return;

        int dlgX = baseX + 120;
        int dlgY = baseY + 88;
        UpdateClassicRestoreDeletedLayout(baseX, baseY);
        _spriteBatch.Draw(dlg, new DrawingRectangle(dlgX, dlgY, dlg.Width, dlg.Height));

        DrawClassicLegacyButton(frame, prgusePath, 64, _classicRestoreDeletedCloseButton, LoginUiClassicClickKind.RestoreClose);
        DrawClassicLegacyButton(frame, prguse3Path, 407, _classicRestoreDeletedConfirmButton, LoginUiClassicClickKind.RestoreConfirm);

        // Row click points.
        int topIndex = _classicRestoreDeletedListBox?.TopIndex ?? 0;
        int visible = MirLegacySelectCharacterRules.GetDeletedCharacterVisibleRowCount(_uiDeletedCharacters.Count, topIndex);
        for (int i = 0; i < visible; i++)
        {
            int index = topIndex + i;
            DrawingRectangle row = new(dlgX + 35, dlgY + 125 + (i * 13), 218 - 35, 13);
            _loginUiClassicClickPoints.Add(new LoginUiClassicClickPoint(LoginUiClassicClickKind.RestoreSelectRow, row, index: index));
        }
    }
    private void DrawCharacterSlots(VulkanFrame frame, string chrSelPath, int baseX, int baseY, long nowMs)
    {
        if (_spriteBatch == null)
            return;

        for (int n = 0; n < 2; n++)
        {
            MirLegacySelectCharacterSlotState slot = LoginUiCharSlots[n];
            if (!slot.Valid)
                continue;

            byte job = slot.Job;
            byte sex = slot.Sex;

            MirLegacySelectCharacterLayoutRules.GetCharacterSlotPositions(job, sex, n, baseX, baseY, out int bx, out int by, out int fx, out int fy, out int ex, out int ey);

            if (slot.Unfreezing)
            {
                int idx = MirLegacySelectCharacterAnimationRules.GetUnfreezingFrameIndex(job, sex, slot.AniIndex);
                if (TryGetLoginUiTexture(frame, chrSelPath, idx, out VulkanTexture2D tex))
                    _spriteBatch.Draw(tex, new DrawingRectangle(bx, by, tex.Width, tex.Height));

                int effIdx = MirLegacySelectCharacterAnimationRules.GetEffectFrameIndex(slot.EffIndex);
                if (TryGetLoginUiTexture(frame, chrSelPath, effIdx, out VulkanTexture2D eff))
                    _spriteBatch.Draw(eff, new DrawingRectangle(ex, ey, eff.Width, eff.Height));

                continue;
            }

            if (slot.Freezing)
            {
                int idx = MirLegacySelectCharacterAnimationRules.GetFreezingFrameIndex(job, sex, slot.AniIndex);
                if (TryGetLoginUiTexture(frame, chrSelPath, idx, out VulkanTexture2D tex))
                    _spriteBatch.Draw(tex, new DrawingRectangle(bx, by, tex.Width, tex.Height));

                continue;
            }

            if (!slot.FreezeState)
            {
                int idx = MirLegacySelectCharacterAnimationRules.GetSelectedFrameIndex(job, sex, slot.AniIndex);
                if (TryGetLoginUiTexture(frame, chrSelPath, idx, out VulkanTexture2D tex))
                    _spriteBatch.Draw(tex, new DrawingRectangle(fx, fy, tex.Width, tex.Height));
            }
            else
            {
                int idx = MirLegacySelectCharacterAnimationRules.GetFreezingFrameIndex(job, sex, MirLegacySelectCharacterAnimationRules.FreezeFrameCount - 1);
                if (TryGetLoginUiTexture(frame, chrSelPath, idx, out VulkanTexture2D tex))
                    _spriteBatch.Draw(tex, new DrawingRectangle(bx, by, tex.Width, tex.Height));
            }

        }
    }

    private IReadOnlyList<string> GetClassicNewAccountHelpLines(UiTextInput? focus)
    {
        if (focus == null)
            return Array.Empty<string>();

        var lines = new List<string>(20);

        if (ReferenceEquals(focus, _uiAccAccount))
        {
            lines.Add("您的帐号名称可以包括：");
            lines.Add("字符、数字的组合。");
            lines.Add("帐号名称长度必须为4或以上。");
            lines.Add("登陆帐号并游戏中的人物名称。");
            lines.Add("请仔细输入创建帐号所需信息。");
            lines.Add("您的登陆帐号可以登陆游戏");
            lines.Add("及我们网站，以取得一些相关信息。");
            lines.Add(string.Empty);
            lines.Add("建议您的登陆帐号不要与游戏中的角");
            lines.Add("色名相同，");
            lines.Add("以确保你的密码不会被爆力破解。");
        }

        if (ReferenceEquals(focus, _uiAccPassword))
        {
            lines.Add("您的密码可以是字符及数字的组合，");
            lines.Add("但密码长度必须至少4位。");
            lines.Add("建议您的密码内容不要过于简单，");
            lines.Add("以防被人猜到。");
            lines.Add("请记住您输入的密码，如果丢失密码");
            lines.Add("将无法登录游戏。");
            lines.Add(string.Empty);
            lines.Add(string.Empty);
            lines.Add(string.Empty);
            lines.Add(string.Empty);
            lines.Add(string.Empty);
        }

        if (ReferenceEquals(focus, _uiAccConfirm))
        {
            lines.Add("再次输入密码");
            lines.Add("以确认。");
            lines.Add(string.Empty);
        }

        if (ReferenceEquals(focus, _uiAccUserName))
        {
            lines.Add("请输入您的全名.");
            lines.Add(string.Empty);
        }

        if (ReferenceEquals(focus, _uiAccSsNo))
        {
            lines.Add("请输入你的身份证号");
            lines.Add("例如： 720101-146720");
            lines.Add(string.Empty);
        }

        if (ReferenceEquals(focus, _uiAccBirthDay))
        {
            lines.Add("请输入您的生日");
            lines.Add("例如：1977/10/15");
            lines.Add(string.Empty);
        }

        if (ReferenceEquals(focus, _uiAccQuiz1))
        {
            lines.Add("请输入第一个密码提示问题");
            lines.Add("这个提示将用于密码丢失后找");
            lines.Add("回密码用。");
            lines.Add(string.Empty);
        }

        if (ReferenceEquals(focus, _uiAccAnswer1))
        {
            lines.Add("请输入上面问题的");
            lines.Add("答案。");
            lines.Add(string.Empty);
        }

        if (ReferenceEquals(focus, _uiAccQuiz2))
        {
            lines.Add("请输入第二个密码提示问题");
            lines.Add("这个提示将用于密码丢失后找");
            lines.Add("回密码用。");
            lines.Add(string.Empty);
        }

        if (ReferenceEquals(focus, _uiAccAnswer2))
        {
            lines.Add("请输入上面问题的");
            lines.Add("答案。");
            lines.Add(string.Empty);
        }

        if (ReferenceEquals(focus, _uiAccUserName) ||
            ReferenceEquals(focus, _uiAccSsNo) ||
            ReferenceEquals(focus, _uiAccQuiz1) ||
            ReferenceEquals(focus, _uiAccQuiz2) ||
            ReferenceEquals(focus, _uiAccAnswer1) ||
            ReferenceEquals(focus, _uiAccAnswer2))
        {
            lines.Add("您输入的信息必须真实正确的信息");
            lines.Add("如果使用了虚假的注册信息");
            lines.Add("您的帐号将被取消。");
            lines.Add(string.Empty);
        }

        if (ReferenceEquals(focus, _uiAccPhone))
        {
            lines.Add("请输入您的电话");
            lines.Add("号码。");
            lines.Add(string.Empty);
        }

        if (ReferenceEquals(focus, _uiAccMobilePhone))
        {
            lines.Add("请输入您的手机号码。");
            lines.Add(string.Empty);
        }

        if (ReferenceEquals(focus, _uiAccEmail))
        {
            lines.Add("请输入您的邮件地址。您的邮件将被");
            lines.Add("接收最近更新的一些信息");
            lines.Add(string.Empty);
        }

        return lines;
    }

    private bool AppendLoginUiTextClassic(VulkanViewTransform view)
    {
        if (!LoginUiVisible || _textRenderer == null)
            return false;

        if (!IsClassicLoginUiScreen(_loginUiScreen))
            return false;

        DrawingRectangle full = new(0, 0, view.LogicalSize.Width, view.LogicalSize.Height);

        if (_loginUiModal != null)
        {
            AppendLoginUiModalText(full, view);
            return true;
        }

        if (_uiTextPrompt != null)
        {
            AppendTextPromptText(full, view);
            return true;
        }

        (int baseX, int baseY) = GetClassicUiBaseOrigin(view.LogicalSize);

        bool caretOn = ((Environment.TickCount64 - _uiFocusStartMs) / 500) % 2 == 0;
        float scale = Math.Max(1f, view.Scale.X);
        float fontSmall = 12f * scale;

        void DrawShadowText(string text, int logicalX, int logicalY, Color4 color, bool bold)
        {
            if (string.IsNullOrEmpty(text))
                return;

            Vector2 p = view.ToBackBuffer(new Vector2(logicalX, logicalY));
            _textRenderer.DrawText(text, p.X + 1, p.Y + 1, new Color4(0, 0, 0, 0.75f), fontSmall, bold);
            _textRenderer.DrawText(text, p.X, p.Y, color, fontSmall, bold);
        }

        void DrawShadowTextInRect(string text, DrawingRectangle logicalRect, Color4 color, bool bold, int offsetX = 0, int offsetY = 0)
        {
            if (string.IsNullOrWhiteSpace(text))
                return;

            var back = view.ToBackBuffer(logicalRect);
            (float tw, float th) = _textRenderer.MeasureText(text, fontSmall, bold);
            float x = back.Left + ((back.Width - tw) * 0.5f) + offsetX;
            float y = back.Top + ((back.Height - th) * 0.5f) + offsetY;
            _textRenderer.DrawText(text, x + 1, y + 1, new Color4(0, 0, 0, 0.75f), fontSmall, bold);
            _textRenderer.DrawText(text, x, y, color, fontSmall, bold);
        }

        void DrawClassicLegacyEditText(MirLegacyUiManager? manager, MirLegacyTextEdit? edit)
        {
            if (manager == null || edit == null)
                return;

            if (!TryBuildClassicLegacyEditPaintInfo(manager, edit, out ClassicLegacyEditPaintInfo paint))
                return;

            LegacyDMessageEditSpan clipSpan = LegacyDMessageTextRules.GetEditTextClipSpan(
                paint.Bounds.Left,
                paint.Bounds.Top,
                paint.Bounds.Width,
                paint.Bounds.Height);
            Vector2 textPoint = view.ToBackBuffer(new Vector2(
                LegacyDMessageTextRules.GetEditTextDrawLeft(paint.Bounds.Left, paint.StartTextX),
                paint.Bounds.Top));
            DrawingRectangle clip = view.ToBackBuffer(new DrawingRectangle(
                clipSpan.Left,
                clipSpan.Top,
                clipSpan.Width,
                clipSpan.Height));
            _textRenderer.DrawTextInRect(
                paint.DisplayText,
                textPoint.X,
                textPoint.Y,
                clip,
                ToColor4(0xFF000000u | (uint)LegacyDMessageTextRules.ForegroundRgb),
                LegacyDMessageTextRules.FontSizeDip,
                bold: false);

            if (paint.Focused &&
                paint.SelectionStartWidth is int selectionStartWidth &&
                paint.SelectionEndWidth is int selectionEndWidth &&
                LegacyDMessageTextRules.TryGetEditSelectionSpan(
                    paint.Bounds.Left,
                    paint.Bounds.Top,
                    paint.Bounds.Width,
                    selectionStartWidth,
                    selectionEndWidth,
                    paint.StartTextX,
                    out LegacyDMessageEditSpan selectedTextSpan))
            {
                DrawingRectangle selectedTextClip = view.ToBackBuffer(new DrawingRectangle(
                    selectedTextSpan.Left,
                    selectedTextSpan.Top,
                    selectedTextSpan.Width,
                    selectedTextSpan.Height));
                _textRenderer.DrawTextInRect(
                    paint.DisplayText,
                    textPoint.X,
                    textPoint.Y,
                    selectedTextClip,
                    ToColor4(0xFF000000u | ((uint)paint.SelectionTextColor & 0x00FFFFFFu)),
                    LegacyDMessageTextRules.FontSizeDip,
                    bold: false);
            }

            if (!paint.Focused)
                return;

            bool directPaintCaretOn = ((Environment.TickCount64 - edit.ShowCaretTick) / LegacyDMessageTextRules.EditCaretBlinkMs) % 2 == 0;
            if (!directPaintCaretOn)
                return;

            LegacyDMessageEditSpan caretSpan = LegacyDMessageTextRules.GetEditCaretSpan(
                paint.Bounds.Left,
                paint.Bounds.Top,
                paint.WidthBeforeCaret,
                paint.StartTextX);
            _uiTextDrawList.Add(new NameDrawInfo(
                "|",
                caretSpan.Left,
                caretSpan.Top,
                ToColor4(0xFF000000u | ((uint)paint.CaretColor & 0x00FFFFFFu)),
                ToColor4FromLegacyTColor(LegacyTextRenderingRules.ClBlack),
                LegacyDMessageTextRules.FontSizeDip,
                FontBold: false,
                LegacyTextDrawMode.Plain));
        }

        void DrawClassicLegacyEditTexts(MirLegacyUiManager? manager, MirLegacyTextEdit[]? edits)
        {
            if (edits == null)
                return;

            for (int i = 0; i < edits.Length; i++)
                DrawClassicLegacyEditText(manager, edits[i]);
        }

        bool TryGetClassicRect(LoginUiClassicClickKind kind, int index, out DrawingRectangle rect)
        {
            foreach (LoginUiClassicClickPoint p in _loginUiClassicClickPoints)
            {
                if (p.Kind == kind && p.Index == index)
                {
                    rect = p.Rect;
                    return true;
                }
            }

            rect = default;
            return false;
        }

        switch (_loginUiScreen)
        {
            case LoginUiScreen.Login:
            {
                // DLogin window placement (centered), Delphi Var_UI=185: size 296x314.
                int dlgX = (view.LogicalSize.Width - 296) / 2;
                int dlgY = (view.LogicalSize.Height - 314) / 2;

                string acc = _uiLoginAccount.GetTrimmed();
                string pwd = _uiLoginPassword.GetDisplayText();

                if (caretOn && ReferenceEquals(_uiFocusedInput, _uiLoginAccount))
                    acc += "_";
                if (caretOn && ReferenceEquals(_uiFocusedInput, _uiLoginPassword))
                    pwd += "_";

                DrawShadowText(acc, dlgX + 125, dlgY + 75, new Color4(1, 1, 1, 1), bold: false);
                DrawShadowText(pwd, dlgX + 125, dlgY + 107, new Color4(1, 1, 1, 1), bold: false);
                break;
            }
            case LoginUiScreen.ChangePassword:
            {
                DrawClassicLegacyEditTexts(_classicChangePasswordLegacyUiManager, _classicChangePasswordEdits);
                break;
            }
            case LoginUiScreen.Register:
            case LoginUiScreen.UpdateAccount:
            {
                DrawClassicLegacyEditTexts(_classicNewAccountLegacyUiManager, _classicNewAccountEdits);

                if (TryGetClassicRect(LoginUiClassicClickKind.NewAccountFocusField, 0, out DrawingRectangle r0))
                {
                    int dlgX = r0.X - 161;
                    int dlgY = r0.Y - 116;

                    string title = _loginUiScreen == LoginUiScreen.UpdateAccount ? "(请填写帐号相关信息)" : string.Empty;
                    if (!string.IsNullOrWhiteSpace(title))
                        DrawShadowText(title, dlgX + 283, dlgY + 57, new Color4(1, 1, 1, 1), bold: true);

                    IReadOnlyList<string> helps = GetClassicNewAccountHelpLines(_uiFocusedInput);
                    for (int i = 0; i < helps.Count; i++)
                        DrawShadowText(helps[i], dlgX + 396, dlgY + 124 + (i * 14), new Color4(0.75f, 0.75f, 0.75f, 1f), bold: false);
                }

                break;
            }
            case LoginUiScreen.SelectServer:
            {
                Color4 nameColor = new(242f / 255f, 244f / 255f, 147f / 255f, 1f); // Delphi: $0093F4F2 (BGR)
                foreach (LoginUiClassicClickPoint p in _loginUiClassicClickPoints)
                {
                    if (p.Kind != LoginUiClassicClickKind.ServerSelect)
                        continue;

                    int idx = p.Index;
                    if (idx < 0 || idx >= _uiServers.Count)
                        continue;

                    string name = _uiServers[idx].Name;
                    bool pressed = _classicSelectServerButtons != null &&
                                   idx >= 0 &&
                                   idx < _classicSelectServerButtons.Length &&
                                   _classicSelectServerButtons[idx].Downed;
                    DrawShadowTextInRect(name, p.Rect, nameColor, bold: true, offsetX: pressed ? 2 : 0, offsetY: pressed ? 2 : 0);
                }

                break;
            }
            case LoginUiScreen.SelectCharacter:
            case LoginUiScreen.CreateCharacter:
            case LoginUiScreen.RestoreDeletedCharacter:
            {
                if (LoginUiCharSlots[0].Info != null)
                {
                    var namePos0 = MirLegacySelectCharacterLayoutRules.GetCharacterTextPosition(0, baseX, baseY, MirLegacySelectCharacterTextLine.Name);
                    var levelPos0 = MirLegacySelectCharacterLayoutRules.GetCharacterTextPosition(0, baseX, baseY, MirLegacySelectCharacterTextLine.Level);
                    var jobPos0 = MirLegacySelectCharacterLayoutRules.GetCharacterTextPosition(0, baseX, baseY, MirLegacySelectCharacterTextLine.Job);
                    DrawShadowText(LoginUiCharSlots[0].Name, namePos0.X, namePos0.Y, new Color4(1, 1, 1, 1), bold: true);
                    DrawShadowText(LoginUiCharSlots[0].Level.ToString(), levelPos0.X, levelPos0.Y, new Color4(1, 1, 1, 1), bold: true);
                    DrawShadowText(GetJobName(LoginUiCharSlots[0].Job), jobPos0.X, jobPos0.Y, new Color4(1, 1, 1, 1), bold: true);
                }

                if (LoginUiCharSlots[1].Info != null)
                {
                    var namePos1 = MirLegacySelectCharacterLayoutRules.GetCharacterTextPosition(1, baseX, baseY, MirLegacySelectCharacterTextLine.Name);
                    var levelPos1 = MirLegacySelectCharacterLayoutRules.GetCharacterTextPosition(1, baseX, baseY, MirLegacySelectCharacterTextLine.Level);
                    var jobPos1 = MirLegacySelectCharacterLayoutRules.GetCharacterTextPosition(1, baseX, baseY, MirLegacySelectCharacterTextLine.Job);
                    DrawShadowText(LoginUiCharSlots[1].Name, namePos1.X, namePos1.Y, new Color4(1, 1, 1, 1), bold: true);
                    DrawShadowText(LoginUiCharSlots[1].Level.ToString(), levelPos1.X, levelPos1.Y, new Color4(1, 1, 1, 1), bold: true);
                    DrawShadowText(GetJobName(LoginUiCharSlots[1].Job), jobPos1.X, jobPos1.Y, new Color4(1, 1, 1, 1), bold: true);
                }

                string serverName = (_startup?.ServerName ?? string.Empty).Trim();
                if (!string.IsNullOrWhiteSpace(serverName))
                {
                    (float tw, _) = _textRenderer.MeasureText(serverName, fontSmall, bold: true);
                    Vector2 p = view.ToBackBuffer(new Vector2((view.LogicalSize.Width / 2f) - (tw / 2f), baseY + 8));
                    _textRenderer.DrawText(serverName, p.X + 1, p.Y + 1, new Color4(0, 0, 0, 0.75f), fontSmall, bold: true);
                    _textRenderer.DrawText(serverName, p.X, p.Y, new Color4(1, 1, 1, 1), fontSmall, bold: true);
                }

                if (_loginUiScreen == LoginUiScreen.CreateCharacter)
                {
                    (int dlgX, int dlgY) = MirLegacySelectCharacterLayoutRules.GetCreateCharacterDialogPosition(_loginUiCreateSlotIndex, baseX, baseY);
                    string name = _uiNewCharName.GetTrimmed();
                    if (caretOn && ReferenceEquals(_uiFocusedInput, _uiNewCharName))
                        name += "_";
                    DrawShadowText(name, dlgX + 73, dlgY + 109, new Color4(1, 1, 1, 1), bold: false);
                }

                if (_loginUiScreen == LoginUiScreen.RestoreDeletedCharacter)
                {
                    (int dlgX, int dlgY) = MirLegacySelectCharacterLayoutRules.GetRestoreDeletedDialogPosition(baseX, baseY);
                    int topIndex = _classicRestoreDeletedListBox?.TopIndex ?? 0;
                    int visible = MirLegacySelectCharacterRules.GetDeletedCharacterVisibleRowCount(_uiDeletedCharacters.Count, topIndex);
                    for (int i = 0; i < visible; i++)
                    {
                        int index = topIndex + i;
                        MirDeletedCharacterInfo info = _uiDeletedCharacters[index];
                        bool selected = index == _uiDeletedSelectedIndex;
                        Color4 c = ToColor4FromLegacyTColor(MirLegacySelectCharacterRules.GetDeletedCharacterTextTColor(selected));
                        int y = dlgY + 125 + (i * 13);
                        if (selected)
                            DrawShadowText(MirLegacySelectCharacterRules.DeletedCharacterSelectedMarker, dlgX + MirLegacySelectCharacterRules.DeletedCharacterSelectedMarkerLeft, y, c, bold: false);
                        DrawShadowText(info.Name, dlgX + MirLegacySelectCharacterRules.DeletedCharacterNameTextLeft, y, c, bold: false);
                        DrawShadowText(info.Level.ToString(), dlgX + MirLegacySelectCharacterRules.DeletedCharacterLevelTextLeft, y, c, bold: false);
                        DrawShadowText(GetJobName(info.Job), dlgX + MirLegacySelectCharacterRules.DeletedCharacterJobTextLeft, y, c, bold: false);
                        DrawShadowText(GetSexName(info.Sex), dlgX + MirLegacySelectCharacterRules.DeletedCharacterSexTextLeft, y, c, bold: false);
                    }
                }

                break;
            }
            default:
                break;
        }

        AppendLoginUiLegacyEditContextMenuText(view);
        return true;
    }

    private void DrawLoginUiLegacyEditContextMenuBackground()
    {
        if (_spriteBatch == null || _whiteTexture == null)
            return;

        if (_loginUiLegacyEditContextMenuHint?.Visible != true)
            return;

        MirLegacyHintPaintLayout paint = _loginUiLegacyEditContextMenuHint.BuildPaintLayout();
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

    private void AppendLoginUiLegacyEditContextMenuText(VulkanViewTransform view)
    {
        if (_textRenderer == null || !LoginUiLegacyEditContextMenuVisible)
            return;

        MirLegacyHintPaintLayout paint = _loginUiLegacyEditContextMenuHint!.BuildPaintLayout();
        foreach (MirLegacyHintTextRun run in paint.TextRuns)
        {
            Color4 color = ToColor4(0xFF000000u | ((uint)run.Color & 0x00FFFFFFu));
            _textRenderer.DrawText(
                run.Text,
                view.ToBackBuffer(new Vector2(run.X, run.Y)).X,
                view.ToBackBuffer(new Vector2(run.X, run.Y)).Y,
                color,
                LegacyDMessageTextRules.FontSizeDip,
                bold: false);
        }
    }
    private async Task<bool> TryHandleLoginUiMouseDownClassicAsync(Vector2 logical, bool left, bool right)
    {
        if (!LoginUiVisible)
            return false;

        if (!IsClassicLoginUiScreen(_loginUiScreen))
            return false;

        if (!TryEnsureLoginUiArchives())
            return false;

        if (_loginUiModal != null || _uiTextPrompt != null)
            return false;

        if (!left && !right)
            return true;

        if (_loginUiScreen is LoginUiScreen.Login or
            LoginUiScreen.ChangePassword or
            LoginUiScreen.Register or
            LoginUiScreen.UpdateAccount or
            LoginUiScreen.SelectServer or
            LoginUiScreen.SelectCharacter or
            LoginUiScreen.CreateCharacter or
            LoginUiScreen.RestoreDeletedCharacter)
            return TryHandleClassicLoginMouseDown(logical, left, right);

        if (right)
            return true;

        for (int i = _loginUiClassicClickPoints.Count - 1; i >= 0; i--)
        {
            LoginUiClassicClickPoint point = _loginUiClassicClickPoints[i];
            if (!RectContains(point.Rect, logical))
                continue;

            switch (point.Kind)
            {
                case LoginUiClassicClickKind.FocusAccount:
                    FocusField(_uiLoginAccount);
                    SetClassicPressed(point.Kind, point.Index);
                    return true;
                case LoginUiClassicClickKind.FocusPassword:
                    FocusField(_uiLoginPassword);
                    SetClassicPressed(point.Kind, point.Index);
                    return true;
                case LoginUiClassicClickKind.LoginOk:
                    SetClassicPressed(point.Kind, point.Index);
                    TryPlayUiSfx();
                    BeginLoginUiPrimaryAction();
                    return true;
                case LoginUiClassicClickKind.LoginNewAccount:
                    SetClassicPressed(point.Kind, point.Index);
                    TryPlayUiSfx();
                    PrefillAndShowRegister();
                    return true;
                case LoginUiClassicClickKind.LoginChangePassword:
                    SetClassicPressed(point.Kind, point.Index);
                    TryPlayUiSfx();
                    PrefillAndShowChangePassword();
                    return true;
                case LoginUiClassicClickKind.LoginClose:
                    SetClassicPressed(point.Kind, point.Index);
                    TryPlayUiSfx();
                    Close();
                    return true;
                case LoginUiClassicClickKind.ChangePwdFocusField:
                {
                    UiTextInput? field = GetClassicChangePasswordField(point.Index);
                    if (field != null)
                        FocusField(field);
                    return true;
                }
                case LoginUiClassicClickKind.ChangePwdOk:
                    SetClassicPressed(point.Kind, point.Index);
                    TryPlayUiSfx();
                    BeginLoginUiPrimaryAction();
                    return true;
                case LoginUiClassicClickKind.ChangePwdCancel:
                    SetClassicPressed(point.Kind, point.Index);
                    TryPlayUiSfx();
                    ShowLoginUi(LoginUiScreen.Login);
                    return true;
                case LoginUiClassicClickKind.NewAccountFocusField:
                {
                    UiTextInput? field = GetClassicNewAccountField(point.Index);
                    if (field != null)
                        FocusField(field);
                    return true;
                }
                case LoginUiClassicClickKind.NewAccountOk:
                    SetClassicPressed(point.Kind, point.Index);
                    TryPlayUiSfx();
                    BeginLoginUiPrimaryAction();
                    return true;
                case LoginUiClassicClickKind.NewAccountCancel:
                case LoginUiClassicClickKind.NewAccountClose:
                    SetClassicPressed(point.Kind, point.Index);
                    TryPlayUiSfx();
                    ShowLoginUi(LoginUiScreen.Login);
                    return true;
                case LoginUiClassicClickKind.ServerClose:
                    SetClassicPressed(point.Kind, point.Index);
                    TryPlayUiSfx();
                    Close();
                    return true;
                case LoginUiClassicClickKind.ServerSelect:
                {
                    int idx = Math.Clamp(point.Index, 0, Math.Max(0, _uiServers.Count - 1));
                    _uiServerSelectedIndex = idx;
                    SetClassicPressed(point.Kind, point.Index);
                    TryPlayUiSfx();
                    BeginLoginUiPrimaryAction();
                    return true;
                }
                case LoginUiClassicClickKind.CharSelect0:
                    TryPlayUiSfx();
                    LoginUiClassicSelectCharacter(0);
                    SetClassicPressed(point.Kind, point.Index);
                    return true;
                case LoginUiClassicClickKind.CharSelect1:
                    TryPlayUiSfx();
                    LoginUiClassicSelectCharacter(1);
                    SetClassicPressed(point.Kind, point.Index);
                    return true;
                case LoginUiClassicClickKind.CharStart:
                    if (IsClassicSelectCharacterStartButtonLocked())
                        return true;

                    SetClassicPressed(point.Kind, point.Index);
                    TryPlayUiSfx();
                    BeginLoginUiPrimaryAction();
                    return true;
                case LoginUiClassicClickKind.CharNew:
                    SetClassicPressed(point.Kind, point.Index);
                    TryPlayUiSfx();
                    LoginUiClassicBeginCreateCharacter();
                    return true;
                case LoginUiClassicClickKind.CharErase:
                {
                    SetClassicPressed(point.Kind, point.Index);
                    TryPlayUiSfx();
                    HandleClassicCharacterErase();
                    return true;
                }
                case LoginUiClassicClickKind.CharRestoreDeleted:
                    SetClassicPressed(point.Kind, point.Index);
                    TryPlayUiSfx();
                    await LoginUiOpenDeletedListAsync().ConfigureAwait(true);
                    return true;
                case LoginUiClassicClickKind.CharExit:
                    SetClassicPressed(point.Kind, point.Index);
                    TryPlayUiSfx();
                    Close();
                    return true;
                case LoginUiClassicClickKind.RestoreClose:
                    SetClassicPressed(point.Kind, point.Index);
                    TryPlayUiSfx();
                    CloseRestoreDeletedCharacterList();
                    return true;
                case LoginUiClassicClickKind.RestoreConfirm:
                    SetClassicPressed(point.Kind, point.Index);
                    TryPlayUiSfx();
                    BeginLoginUiPrimaryAction();
                    return true;
                case LoginUiClassicClickKind.RestoreSelectRow:
                {
                    int idx = Math.Clamp(point.Index, 0, Math.Max(0, _uiDeletedCharacters.Count - 1));
                    _uiDeletedSelectedIndex = idx;
                    _soundManager.PlaySfxById(soundId: 105, volume: 0.7f);
                    return true;
                }
                case LoginUiClassicClickKind.CreateFocusName:
                    FocusField(_uiNewCharName);
                    return true;
                case LoginUiClassicClickKind.CreateClose:
                    SetClassicPressed(point.Kind, point.Index);
                    TryPlayUiSfx();
                    LoginUiClassicCancelCreateCharacter();
                    return true;
                case LoginUiClassicClickKind.CreateOk:
                    SetClassicPressed(point.Kind, point.Index);
                    TryPlayUiSfx();
                    BeginLoginUiPrimaryAction();
                    return true;
                case LoginUiClassicClickKind.CreateJob:
                {
                    SetClassicPressed(point.Kind, point.Index);
                    TryPlayUiSfx();
                    if (MirLegacySelectCharacterRules.TrySelectCreateCharacterJob(point.Index, _uiNewCharJob, out byte selectedJob))
                    {
                        _uiNewCharJob = selectedJob;
                        LoginUiClassicUpdateCreatePreview();
                    }
                    return true;
                }
                case LoginUiClassicClickKind.CreateSex:
                {
                    SetClassicPressed(point.Kind, point.Index);
                    TryPlayUiSfx();
                    if (MirLegacySelectCharacterRules.TrySelectCreateCharacterSex(point.Index, _uiNewCharSex, out byte selectedSex))
                    {
                        _uiNewCharSex = selectedSex;
                        LoginUiClassicUpdateCreatePreview();
                    }
                    return true;
                }
                case LoginUiClassicClickKind.CreateHairPrev:
                case LoginUiClassicClickKind.CreateHairNext:
                    SetClassicPressed(point.Kind, point.Index);
                    TryPlayUiSfx();
                    // Delphi Var_UI=185: PrevHair/NextHair are empty; keep no-op.
                    return true;
            }

            return true;
        }

        return true;
    }

    private UiTextInput? GetClassicChangePasswordField(int index) =>
        index switch
        {
            0 => _uiChangePwdAccount,
            1 => _uiChangePwdOld,
            2 => _uiChangePwdNew,
            3 => _uiChangePwdConfirm,
            _ => null
        };

    private UiTextInput? GetClassicNewAccountField(int index) =>
        index switch
        {
            0 => _uiAccAccount,
            1 => _uiAccPassword,
            2 => _uiAccConfirm,
            3 => _uiAccUserName,
            4 => _uiAccSsNo,
            5 => _uiAccBirthDay,
            6 => _uiAccQuiz1,
            7 => _uiAccAnswer1,
            8 => _uiAccQuiz2,
            9 => _uiAccAnswer2,
            10 => _uiAccPhone,
            11 => _uiAccMobilePhone,
            12 => _uiAccEmail,
            _ => null
        };

    private void LoginUiClassicSelectCharacter(int slotIndex)
    {
        if ((uint)slotIndex > 1u)
            return;

        if (!_selectCharacterScene.TrySelectCharacterSlot(slotIndex, Environment.TickCount64, out string name))
            return;

        _uiCharacterSelectedIndex = slotIndex;
        if (!string.IsNullOrWhiteSpace(name))
            SelectCharacterForLoginFlow(name);

        _soundManager.PlaySfxById(soundId: 101, volume: 0.8f);
    }

    private void LoginUiClassicSelectCharacterAndEnter(int slotIndex)
    {
        LoginUiClassicSelectCharacter(slotIndex);
        if (!CanClassicSelectCharacterStartSlot(slotIndex))
            return;

        BeginLoginUiPrimaryAction();
    }

    private void LoginUiClassicBeginCreateCharacter()
    {
        int slotIndex = MirLegacySelectCharacterRules.ResolveCreateCharacterSlot(
            slot0Valid: LoginUiCharSlots[0].Info != null,
            slot1Valid: LoginUiCharSlots[1].Info != null);
        if (slotIndex < 0)
        {
            ShowModal("创建角色", MirLegacySelectCharacterRules.CreateCharacterFullMessage, UiModalButtons.Ok, _ => { });
            return;
        }

        _loginUiCreateSlotIndex = slotIndex;
        _uiNewCharName.Clear();
        _uiNewCharJob = MirLegacySelectCharacterRules.CreateCharacterDefaultJob;
        _uiNewCharSex = MirLegacySelectCharacterRules.CreateCharacterDefaultSex;
        _uiNewCharHair = MirLegacySelectCharacterRules.CreateCharacterPreviewHair;

        LoginUiClassicUpdateCreatePreview();
        ShowLoginUi(LoginUiScreen.CreateCharacter);
    }

    private bool TryHandleClassicSelectCharacterKeyboard(Keys keyCode)
    {
        if (_loginUiScreen is not LoginUiScreen.SelectCharacter and not LoginUiScreen.RestoreDeletedCharacter)
            return false;

        if (_loginUiScreen == LoginUiScreen.RestoreDeletedCharacter &&
            _classicRestoreDeletedLegacyUiManager != null &&
            _classicRestoreDeletedListBox != null &&
            ReferenceEquals(_classicRestoreDeletedLegacyUiManager.FocusedControl, _classicRestoreDeletedListBox))
        {
            MirLegacyShiftState shift = GetLegacyKeyShiftState(keyCode);
            if (keyCode is Keys.PageUp or Keys.PageDown or Keys.Up or Keys.Down)
            {
                bool handled = _classicRestoreDeletedLegacyUiManager.KeyDown(new MirLegacyKeyDownEventArgs((int)keyCode, shift));
                if (handled)
                    SyncClassicRestoreDeletedSelectionToUi();

                return handled;
            }
        }

        return false;
    }

    private void SyncClassicRestoreDeletedSelectionToUi()
    {
        if (_classicRestoreDeletedListBox == null)
            return;

        int selected = _classicRestoreDeletedListBox.ItemSelected;
        if ((uint)selected < (uint)_uiDeletedCharacters.Count)
            _uiDeletedSelectedIndex = selected;
    }

    private void LoginUiClassicCancelCreateCharacter()
    {
        ShowLoginUi(LoginUiScreen.SelectCharacter);
        InitializeLoginUiCharacterSlots();
    }

    private void LoginUiClassicUpdateCreatePreview()
    {
        int slotIndex = Math.Clamp(_loginUiCreateSlotIndex, 0, 1);
        _selectCharacterScene.BeginCreateCharacterPreview(
            slotIndex,
            _uiNewCharJob,
            _uiNewCharSex,
            _uiNewCharHair,
            Environment.TickCount64);

        SyncClassicCreateCharacterChoiceButtons();
    }
}

