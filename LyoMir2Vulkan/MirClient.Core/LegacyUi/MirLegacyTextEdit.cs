namespace MirClient.Core.LegacyUi;

public sealed class MirLegacyTextChangedEventArgs(string oldText, string newText) : EventArgs
{
    public string OldText { get; } = oldText;
    public string NewText { get; } = newText;
}

public class MirLegacyTextEdit : MirLegacyCustomControl
{
    public const int DefaultMaxLengthBytes = 255;

    private bool _secondChineseChar;
    private int _selectionStart = -1;
    private int _selectionEnd = -1;

    public MirLegacyTextEdit(int left = 0, int top = 0, int width = 80, int height = 24)
        : base(left, top, width, height)
    {
        RightClick = true;
    }

    public override string Caption
    {
        get => base.Caption;
        set => SetText(value);
    }

    public string Text
    {
        get => base.Caption;
        set => SetText(value);
    }

    public MirLegacyTextAlignment Alignment { get; set; } = MirLegacyTextAlignment.Left;
    public bool NumberOnly { get; set; }
    public bool IsHotKey { get; set; }
    public int HotKey { get; set; }
    public ushort Atom { get; set; }
    public int MaxLength { get; set; }
    public char PasswordChar { get; set; }
    public Func<char, char>? InputCharMapper { get; set; }
    public bool ShowCaretFlag { get; private set; } = true;
    public long ShowCaretTick { get; private set; } = Environment.TickCount64;
    public int CaretBytePosition { get; private set; }
    public int StartTextX { get; set; }
    public int ClickX { get; private set; }
    public bool ClickSelecting { get; private set; }
    public byte MiniCaret { get; set; }
    public int CaretColor { get; set; } = unchecked((int)0x00FFFFFF);
    public int FontSelectionColor { get; set; } = unchecked((int)0x00FFFFFF);
    public string InputHint { get; set; } = string.Empty;
    public Func<string>? ClipboardGetText { get; set; }
    public Action<string>? ClipboardSetText { get; set; }
    public Func<MirLegacyTextEdit, int, int, int>? HitTestByteIndex { get; set; }

    public int SelectionStart
    {
        get => _selectionStart;
        set => _selectionStart = NormalizeSelectionEndpoint(value);
    }

    public int SelectionEnd
    {
        get => _selectionEnd;
        set => _selectionEnd = NormalizeSelectionEndpoint(value);
    }

    public int SelectionLength
    {
        get => HasSelection ? Math.Abs(_selectionStart - _selectionEnd) : 0;
        set
        {
            int end = Math.Max(0, value - 1);
            SelectionStart = end;
            SelectionEnd = end;
        }
    }

    public bool HasSelection => _selectionStart > -1 && _selectionEnd > -1 && _selectionStart != _selectionEnd;

    public string SelectedText
    {
        get
        {
            if (!HasSelection)
                return string.Empty;

            (int start, int end) = GetSelectionBounds();
            return MirLegacyAnsiText.SliceByBytes(Text, start, end);
        }
    }

    public string DisplayText
    {
        get
        {
            if (PasswordChar == '\0' || IsHotKey)
                return Text;

            int count = MirLegacyAnsiText.ByteCount(Text);
            return count == 0 ? string.Empty : new string(PasswordChar, count);
        }
    }

    public string GetDisplayTextBeforeCaret() =>
        MirLegacyAnsiText.SliceByBytes(DisplayText, 0, CaretBytePosition);

    public event EventHandler<MirLegacyTextChangedEventArgs>? TextChanged;

    public void ShowCaret()
    {
        ShowCaretFlag = true;
        ShowCaretTick = Environment.TickCount64;
    }

    public void SetFocus()
    {
        MirLegacyUiManager? manager = Manager;
        if (manager == null)
            return;

        if (EnableFocus && Visible)
            manager.SetFocus(this);

        if (manager.FocusedControl != null || !Visible)
            return;

        for (int i = 0; i < Children.Count; i++)
        {
            if (manager.FocusedControl != null)
                break;

            if (Children[i] is MirLegacyTextEdit edit)
                edit.SetFocus();
        }
    }

    public void ChangeCurPos(int byteDelta, bool last = false)
    {
        if (Text.Length == 0)
            return;

        CaretBytePosition = last
            ? MirLegacyAnsiText.ByteCount(Text)
            : MirLegacyAnsiText.MoveByteIndex(Text, CaretBytePosition, byteDelta);
    }

    public void SelectAll()
    {
        if (Text.Length == 0)
            return;

        SelectionStart = 0;
        SelectionEnd = MirLegacyAnsiText.ByteCount(Text);
        CaretBytePosition = SelectionEnd;
    }

    public void ClearSelection()
    {
        SelectionStart = -1;
        SelectionEnd = -1;
    }

    public void RestoreCaretAndSelection(int caretBytePosition, int selectionStart, int selectionLength)
    {
        int totalBytes = MirLegacyAnsiText.ByteCount(Text);
        int clampedCaret = Math.Clamp(caretBytePosition, 0, totalBytes);
        int clampedSelectionStart = Math.Clamp(selectionStart, 0, totalBytes);
        int clampedSelectionEnd = Math.Clamp(clampedSelectionStart + selectionLength, 0, totalBytes);

        CaretBytePosition = clampedCaret;
        if (clampedSelectionEnd > clampedSelectionStart)
        {
            SelectionStart = clampedSelectionStart;
            SelectionEnd = clampedSelectionEnd;
            return;
        }

        ClearSelection();
    }

    public bool KeyPressEx(char key)
    {
        if (!Enabled || IsHotKey || !Visible)
            return false;
        if (Parent is { Visible: false })
            return false;
        if (NumberOnly || key is < (char)1 or > (char)27)
            return false;

        return TryHandleControlKeyPress(key);
    }

    public override bool KeyPress(MirLegacyKeyPressEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (!Enabled || IsHotKey || !Visible)
            return false;
        if (Parent is { Visible: false })
            return false;

        if (e.Key is '\0' or (char)MirLegacyKeys.Enter or (char)MirLegacyKeys.Escape)
            return base.KeyPress(e);

        if (e.Shift.HasFlag(MirLegacyShiftState.Ctrl) && e.Key is >= (char)1 and <= (char)27)
        {
            if (NumberOnly && e.Key != (char)22)
                return base.KeyPress(e);

            TryHandleControlKeyPress(e.Key);
            return base.KeyPress(e);
        }

        if (InputCharMapper is { } inputCharMapper && e.Key >= (char)32)
            e.Key = inputCharMapper(e.Key);

        bool result = base.KeyPress(e);
        if (!result)
            return false;

        ShowCaret();
        if (e.Key == (char)MirLegacyKeys.Backspace)
            Backspace();
        else
            InsertKeyChar(e.Key);

        return true;
    }

    public override bool KeyDown(MirLegacyKeyDownEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (!Enabled)
            return false;
        if (Parent is { Visible: false })
            return false;

        bool result = base.KeyDown(e);
        if (!result)
            return false;

        if (IsHotKey)
        {
            HandleHotKeyDown(e);
            return true;
        }

        if (IsAsciiDigitOrLetter(e.Key))
            ShowCaret();

        bool shift = e.Shift.HasFlag(MirLegacyShiftState.Shift);
        switch (e.Key)
        {
            case MirLegacyKeys.Left:
                MoveCaretWithOptionalSelection(-1, shift);
                break;
            case MirLegacyKeys.Right:
                MoveCaretWithOptionalSelection(1, shift);
                break;
            case MirLegacyKeys.Home:
                MoveCaretHomeEnd(0, shift);
                break;
            case MirLegacyKeys.End:
                MoveCaretHomeEnd(MirLegacyAnsiText.ByteCount(Text), shift);
                break;
            case MirLegacyKeys.Delete:
                DeleteForward();
                break;
        }

        return true;
    }

    public override bool MouseMove(MirLegacyShiftState shift, int x, int y)
    {
        bool result = base.MouseMove(shift, x, y);
        if (result && shift == MirLegacyShiftState.Left && Enabled && !IsHotKey && ReferenceEquals(Manager?.MouseCaptureControl, this) && Text.Length > 0)
        {
            ClickSelecting = true;
            ClickX = x - Left + StartTextX;
            SelectionEnd = ResolveMouseByteIndex(x, y);
            CaretBytePosition = SelectionEnd;
        }

        return result;
    }

    public override bool MouseDown(MirLegacyMouseButton button, MirLegacyShiftState shift, int x, int y)
    {
        if (!base.MouseDown(button, shift, x, y))
            return false;

        if (Enabled && !IsHotKey && ReferenceEquals(Manager?.MouseCaptureControl, this) && button == MirLegacyMouseButton.Left)
        {
            ClearSelection();
            ClickSelecting = true;
            ClickX = x - Left + StartTextX;
            SelectionStart = ResolveMouseByteIndex(x, y);
            CaretBytePosition = SelectionStart;
        }

        return true;
    }

    public override bool MouseUp(MirLegacyMouseButton button, MirLegacyShiftState shift, int x, int y)
    {
        if (!base.MouseUp(button, shift, x, y))
            return false;

        if (Enabled && !IsHotKey && button == MirLegacyMouseButton.Left)
        {
            ClickSelecting = true;
            ClickX = x - Left + StartTextX;
            SelectionEnd = ResolveMouseByteIndex(x, y);
            CaretBytePosition = SelectionEnd;
            if (SelectionStart == SelectionEnd)
                ClearSelection();
        }

        return true;
    }

    protected override void OnLeave()
    {
        ClearSelection();
        base.OnLeave();
    }

    protected virtual int EffectiveMaxLength()
    {
        return MaxLength <= 0 || MaxLength > DefaultMaxLengthBytes ? DefaultMaxLengthBytes : MaxLength;
    }

    protected virtual void OnTextChanged(MirLegacyTextChangedEventArgs e)
    {
        TextChanged?.Invoke(this, e);
    }

    private void SetText(string? value)
    {
        string oldText = base.Caption;
        base.Caption = value ?? string.Empty;
        CaretBytePosition = MirLegacyAnsiText.ClampByteIndex(base.Caption, Math.Min(CaretBytePosition, MirLegacyAnsiText.ByteCount(base.Caption)));
        SelectionStart = NormalizeSelectionEndpoint(SelectionStart);
        SelectionEnd = NormalizeSelectionEndpoint(SelectionEnd);
        RaiseTextChangedIfNeeded(oldText);
    }

    private bool TryHandleControlKeyPress(char key)
    {
        switch ((int)key)
        {
            case 1:
                if (Text.Length == 0)
                    return false;
                SelectAll();
                return true;
            case 3:
                if (PasswordChar != '\0' || !HasSelection)
                    return false;
                CopySelection();
                return true;
            case 8:
                if (!HasSelection)
                    return false;
                DeleteSelection();
                return true;
            case 22:
                string clipboard = ClipboardGetText?.Invoke() ?? string.Empty;
                if (string.IsNullOrEmpty(clipboard))
                    return false;
                PasteText(clipboard);
                return true;
            case 24:
                if (PasswordChar != '\0' || !HasSelection)
                    return false;
                CutSelection();
                return true;
            default:
                return false;
        }
    }

    private void InsertKeyChar(char key)
    {
        if (key < (char)32)
            return;
        if (NumberOnly && (key < '0' || key > '9'))
            return;

        string insertion = key.ToString();
        ReplaceSelectionOrInsert(insertion);
        _secondChineseChar = MirLegacyAnsiText.ByteCount(insertion) > 1 && !_secondChineseChar;
    }

    private void PasteText(string text)
    {
        if (string.IsNullOrEmpty(text))
            return;

        if (NumberOnly)
        {
            char[] digits = new char[text.Length];
            int count = 0;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c is >= '0' and <= '9')
                    digits[count++] = c;
            }

            if (count == 0)
                return;

            text = new string(digits, 0, count);
        }

        ReplaceSelectionOrInsert(text);
    }

    private void Backspace()
    {
        if (DeleteSelection())
            return;

        if (CaretBytePosition <= 0)
            return;

        int previous = MirLegacyAnsiText.MoveByteIndex(Text, CaretBytePosition, -1);
        Text = MirLegacyAnsiText.RemoveRange(Text, previous, CaretBytePosition);
        CaretBytePosition = previous;
    }

    private void DeleteForward()
    {
        if (DeleteSelection())
            return;

        int total = MirLegacyAnsiText.ByteCount(Text);
        if (CaretBytePosition >= total)
            return;

        int next = MirLegacyAnsiText.MoveByteIndex(Text, CaretBytePosition, 1);
        Text = MirLegacyAnsiText.RemoveRange(Text, CaretBytePosition, next);
    }

    private bool DeleteSelection()
    {
        if (!HasSelection)
            return false;

        (int start, int end) = GetSelectionBounds();
        Text = MirLegacyAnsiText.RemoveRange(Text, start, end);
        CaretBytePosition = start;
        ClearSelection();
        return true;
    }

    private void CopySelection()
    {
        if (PasswordChar != '\0' || !HasSelection)
            return;

        ClipboardSetText?.Invoke(SelectedText);
    }

    private void CutSelection()
    {
        if (PasswordChar != '\0' || !HasSelection)
            return;

        ClipboardSetText?.Invoke(SelectedText);
        DeleteSelection();
    }

    private void ReplaceSelectionOrInsert(string insertion)
    {
        int max = EffectiveMaxLength();
        int selectedBytes = SelectionLength;
        int available = max - MirLegacyAnsiText.ByteCount(Text) + selectedBytes;
        if (available <= 0)
            return;

        insertion = MirLegacyAnsiText.Truncate(insertion, available);
        if (insertion.Length == 0)
            return;

        if (HasSelection)
            DeleteSelection();

        Text = MirLegacyAnsiText.InsertAt(Text, CaretBytePosition, insertion);
        CaretBytePosition += MirLegacyAnsiText.ByteCount(insertion);
        ClearSelection();
    }

    private void MoveCaretWithOptionalSelection(int direction, bool shift)
    {
        if (shift)
        {
            if (!HasSelection)
                SelectionStart = CaretBytePosition;
            CaretBytePosition = MirLegacyAnsiText.MoveByteIndex(Text, CaretBytePosition, direction);
            SelectionEnd = CaretBytePosition;
            return;
        }

        ClearSelection();
        CaretBytePosition = MirLegacyAnsiText.MoveByteIndex(Text, CaretBytePosition, direction);
    }

    private void MoveCaretHomeEnd(int target, bool shift)
    {
        target = MirLegacyAnsiText.ClampByteIndex(Text, target);
        if (shift)
        {
            if (target <= CaretBytePosition)
            {
                SelectionStart = target;
                SelectionEnd = CaretBytePosition;
            }
            else
            {
                SelectionStart = CaretBytePosition;
                SelectionEnd = target;
            }

            return;
        }

        ClearSelection();
        CaretBytePosition = target;
    }

    private void HandleHotKeyDown(MirLegacyKeyDownEventArgs e)
    {
        if (e.Key is MirLegacyKeys.Backspace or MirLegacyKeys.Delete)
        {
            HotKey = 0;
            Atom = 0;
            Text = string.Empty;
            return;
        }

        if (e.Key == MirLegacyKeys.Tab || IsAsciiLetter(e.Key))
        {
            int modifiers = 0;
            if (e.Shift.HasFlag(MirLegacyShiftState.Ctrl))
                modifiers |= 0x4000;
            if (e.Shift.HasFlag(MirLegacyShiftState.Shift))
                modifiers |= 0x2000;
            if (e.Shift.HasFlag(MirLegacyShiftState.Alt))
                modifiers |= 0x8000;

            HotKey = modifiers | (e.Key & 0xFF);
            Text = FormatHotKeyCaption(HotKey);
        }
    }

    private int ResolveMouseByteIndex(int x, int y)
    {
        int total = MirLegacyAnsiText.ByteCount(Text);
        if (HitTestByteIndex is { } hitTest)
            return MirLegacyAnsiText.ClampByteIndex(Text, hitTest(this, x, y));

        int approx = Math.Max(0, x - Left + StartTextX);
        return MirLegacyAnsiText.ClampByteIndex(Text, Math.Min(approx, total));
    }

    private (int Start, int End) GetSelectionBounds()
    {
        int start = Math.Min(_selectionStart, _selectionEnd);
        int end = Math.Max(_selectionStart, _selectionEnd);
        return (MirLegacyAnsiText.ClampByteIndex(Text, start), MirLegacyAnsiText.ClampByteIndex(Text, end));
    }

    private int NormalizeSelectionEndpoint(int value)
    {
        return value < 0 ? -1 : MirLegacyAnsiText.ClampByteIndex(Text, value);
    }

    private void RaiseTextChangedIfNeeded(string oldText)
    {
        if (!string.Equals(oldText, Text, StringComparison.Ordinal))
            OnTextChanged(new MirLegacyTextChangedEventArgs(oldText, Text));
    }

    private static bool IsAsciiLetter(int key)
    {
        return key is >= 'A' and <= 'Z' or >= 'a' and <= 'z';
    }

    private static bool IsAsciiDigitOrLetter(int key)
    {
        return key is >= '0' and <= '9' || IsAsciiLetter(key);
    }

    private static string FormatHotKeyCaption(int hotKey)
    {
        if (hotKey == 0)
            return string.Empty;

        int keyCode = hotKey & 0xFF;
        var parts = new List<string>(5);
        if ((hotKey & 0x4000) != 0)
            parts.Add("Ctrl");
        if ((hotKey & 0x2000) != 0)
            parts.Add("Shift");
        if ((hotKey & 0x8000) != 0)
            parts.Add("Alt");
        if ((hotKey & 0x10000) != 0)
            parts.Add("Win");

        parts.Add(FormatHotKeyKeyName(keyCode));
        return string.Join("+", parts);
    }

    private static string FormatHotKeyKeyName(int keyCode)
    {
        int key = keyCode & 0xFF;
        if (key is >= 'A' and <= 'Z' or >= 'a' and <= 'z')
            return char.ToUpperInvariant((char)key).ToString();
        if (key == MirLegacyKeys.Tab)
            return "Tab";

        return key.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
}
