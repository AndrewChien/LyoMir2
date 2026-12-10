using System.Collections.ObjectModel;

namespace MirClient.Core.LegacyUi;

public sealed class MirLegacyListItem(string text, int tag = 0, bool disabled = false)
{
    public string Text { get; set; } = text;
    public int Tag { get; set; } = tag;
    public bool Disabled { get; set; } = disabled;
}

public readonly record struct MirLegacyHintFillSpan(
    int Left,
    int Top,
    int Width,
    int Height,
    int Color);

public readonly record struct MirLegacyHintTextRun(
    string Text,
    int X,
    int Y,
    int Color,
    bool Disabled,
    bool Selected);

public readonly record struct MirLegacyHintPaintLayout(
    MirLegacyHintFillSpan Background,
    MirLegacyHintFillSpan? Selection,
    IReadOnlyList<MirLegacyHintTextRun> TextRuns);

public sealed class MirLegacyListSelectEventArgs(
    int selectedIndex,
    MirLegacyMouseButton button,
    MirLegacyShiftState shift,
    int x,
    int y) : EventArgs
{
    public int SelectedIndex { get; } = selectedIndex;
    public MirLegacyMouseButton Button { get; } = button;
    public MirLegacyShiftState Shift { get; } = shift;
    public int X { get; } = x;
    public int Y { get; } = y;
}

public class MirLegacyListBox : MirLegacyCustomControl
{
    private readonly List<MirLegacyListItem> _items = new();
    private int _selected = -1;
    private int _topIndex;

    public MirLegacyListBox(int left = 0, int top = 0, int width = 120, int height = 100)
        : base(left, top, width, height)
    {
        Items = new Collection<MirLegacyListItem>(_items);
    }

    public Collection<MirLegacyListItem> Items { get; }
    public int BackColor { get; set; } = unchecked((int)0x00FFFFFF);
    public int SelectionColor { get; set; } = 0x00C0C0C0;
    public int LineSpace { get; set; } = 2;
    public int ItemTextHeight { get; set; } = 12;
    public bool ChangingHero { get; set; }
    public MirLegacyUiControl? ParentComboBox { get; set; }
    public bool UpdateSelectionOnMouseMove { get; set; } = true;
    public bool CloseOnMouseUp { get; set; } = true;
    public bool ClearSelectionWhenMouseUpMisses { get; set; } = true;
    public int TopIndex
    {
        get => _topIndex;
        set => _topIndex = ClampTopIndex(value);
    }

    public int VisibleRowCount => Math.Max(1, Height / Math.Max(1, ItemTextHeight + LineSpace));

    public int ItemSelected
    {
        get => _selected >= 0 && _selected < _items.Count ? _selected : -1;
        set
        {
            _selected = value >= 0 && value < _items.Count ? value : -1;
            EnsureSelectionVisible();
        }
    }

    public event EventHandler<MirLegacyListSelectEventArgs>? ChangeSelected;
    public event EventHandler<MirLegacyMouseMoveEventArgs>? MouseMoveSelected;

    public override bool MouseMove(MirLegacyShiftState shift, int x, int y)
    {
        bool result = base.MouseMove(shift, x, y);
        if (!UpdateSelectionOnMouseMove)
            return result;

        _selected = -1;
        if (result && Enabled && !Background)
        {
            _selected = ResolveItemIndex(x, y);
            EnsureSelectionVisible();
            OnMouseMoveSelected(new MirLegacyMouseMoveEventArgs(shift, x, y));
        }

        return result;
    }

    public override bool MouseUp(MirLegacyMouseButton button, MirLegacyShiftState shift, int x, int y)
    {
        bool result = base.MouseUp(button, shift, x, y);
        if (result)
        {
            int selected = ResolveItemIndex(x, y);
            if (selected != -1)
            {
                _selected = selected;
                EnsureSelectionVisible();
                ApplyParentComboBoxSelection();
                OnChangeSelected(new MirLegacyListSelectEventArgs(_selected, button, shift, x, y));
            }
            else if (ClearSelectionWhenMouseUpMisses)
            {
                _selected = -1;
                _topIndex = ClampTopIndex(_topIndex);
                OnChangeSelected(new MirLegacyListSelectEventArgs(_selected, button, shift, x, y));
            }

            if (CloseOnMouseUp)
                Visible = false;
            return true;
        }

        return false;
    }

    public override bool KeyDown(MirLegacyKeyDownEventArgs e)
    {
        bool result = base.KeyDown(e);
        if (!result)
            return false;

        bool handled = false;
        switch (e.Key)
        {
            case MirLegacyKeys.PageUp:
                PageUpSelection(GetPageStep());
                handled = true;
                break;
            case MirLegacyKeys.PageDown:
                PageDownSelection(GetPageStep());
                handled = true;
                break;
            case MirLegacyKeys.Up:
                MoveUpSelection();
                handled = true;
                break;
            case MirLegacyKeys.Down:
                MoveDownSelection();
                handled = true;
                break;
        }

        return handled;
    }

    public void SetItems(IEnumerable<MirLegacyListItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        _items.Clear();
        _items.AddRange(items);
        ItemSelected = _selected;
        EnsureSelectionVisible();
    }

    protected int ResolveItemIndex(int x, int y)
    {
        if (_items.Count == 0)
            return -1;

        int rowHeight = Math.Max(1, ItemTextHeight + LineSpace);
        int selected = (-Top + y) / rowHeight;
        if (selected < 0 || selected >= VisibleRowCount)
            return -1;

        selected += _topIndex;
        return selected >= 0 && selected < _items.Count ? selected : -1;
    }

    protected virtual void OnChangeSelected(MirLegacyListSelectEventArgs e)
    {
        ChangeSelected?.Invoke(this, e);
    }

    protected virtual void OnMouseMoveSelected(MirLegacyMouseMoveEventArgs e)
    {
        MouseMoveSelected?.Invoke(this, e);
    }

    private void ApplyParentComboBoxSelection()
    {
        if (ParentComboBox == null || _selected < 0 || _selected >= _items.Count)
            return;

        MirLegacyListItem item = _items[_selected];
        if (!string.Equals(ParentComboBox.Caption, item.Text, StringComparison.Ordinal))
        {
            if (string.Equals(Caption, "SelectHeroList", StringComparison.Ordinal))
                ChangingHero = true;
            else
                ParentComboBox.Caption = item.Text;
        }

        if (item.Tag > 0)
            ParentComboBox.Tag = item.Tag;
    }

    private void PageUpSelection(int step)
    {
        if (_items.Count == 0)
            return;

        ItemSelected -= step;
        if (ItemSelected == -1)
            ItemSelected = 0;
    }

    private void PageDownSelection(int step)
    {
        if (_items.Count == 0)
            return;

        ItemSelected += step;
        if (ItemSelected == -1)
            ItemSelected = _items.Count - 1;
    }

    private void MoveUpSelection()
    {
        if (ItemSelected - 1 > -1)
            ItemSelected -= 1;
    }

    private void MoveDownSelection()
    {
        if (ItemSelected + 1 < _items.Count)
            ItemSelected += 1;
    }

    private int GetPageStep()
    {
        return Math.Max(1, Height / Math.Max(1, ItemTextHeight));
    }

    private void EnsureSelectionVisible()
    {
        _topIndex = ClampTopIndex(_topIndex);

        if (_selected < 0 || _items.Count == 0)
            return;

        if (_selected < _topIndex)
            _topIndex = _selected;
        else if (_selected >= _topIndex + VisibleRowCount)
            _topIndex = _selected - VisibleRowCount + 1;

        _topIndex = ClampTopIndex(_topIndex);
    }

    private int ClampTopIndex(int value)
    {
        int maxTopIndex = Math.Max(0, _items.Count - VisibleRowCount);
        return Math.Clamp(value, 0, maxTopIndex);
    }
}

public class MirLegacyHint : MirLegacyCustomControl
{
    private readonly List<MirLegacyListItem> _items = new();
    private int _selected = -1;

    public MirLegacyHint(int left = 0, int top = 0, int width = 120, int height = 100)
        : base(left, top, width, height)
    {
        Items = new Collection<MirLegacyListItem>(_items);
        IsHintControl = true;
    }

    public Collection<MirLegacyListItem> Items { get; }
    public int BackColor { get; set; } = unchecked((int)0x00FFFFFF);
    public int SelectionColor { get; set; } = 0x00C0C0C0;
    public int TextColor { get; set; } = 0x000000;
    public int SelectedTextColor { get; set; } = 0x00FFFFFF;
    public int DisabledTextColor { get; set; } = 0x00C0C0C0;
    public int LineSpace2 { get; set; } = 8;
    public int FontHeight { get; set; } = -12;
    public int SelectionInsetX { get; set; } = 2;
    public int SelectionOffsetY { get; set; } = 2;
    public int SelectionExtraHeight { get; set; } = 5;
    public MirLegacyUiControl? ParentControl { get; set; }

    public int ItemSelected
    {
        get => _selected >= 0 && _selected < _items.Count ? _selected : -1;
        set => _selected = value >= 0 && value < _items.Count ? value : -1;
    }

    public event EventHandler<MirLegacyListSelectEventArgs>? ChangeSelected;
    public event EventHandler<MirLegacyMouseMoveEventArgs>? MouseMoveSelected;

    public override bool MouseMove(MirLegacyShiftState shift, int x, int y)
    {
        _selected = -1;
        bool result = base.MouseMove(shift, x, y);
        if (result && Enabled && !Background)
        {
            _selected = ResolveItemIndex(x, y);
            OnMouseMoveSelected(new MirLegacyMouseMoveEventArgs(shift, x, y));
        }

        return result;
    }

    public override bool MouseUp(MirLegacyMouseButton button, MirLegacyShiftState shift, int x, int y)
    {
        bool result = base.MouseUp(button, shift, x, y);
        if (!result)
            return false;

        _selected = ResolveItemIndex(x, y);
        return ActivateItem(_selected, button, shift, x, y);
    }

    public override bool KeyDown(MirLegacyKeyDownEventArgs e)
    {
        if (Background)
            return false;

        bool result = base.KeyDown(e);
        if (!result && !ReferenceEquals(Manager?.FocusedControl, ParentControl))
            return false;

        bool handled = false;
        switch (e.Key)
        {
            case MirLegacyKeys.PageUp:
                PageUpSelection(GetPageStep());
                handled = true;
                break;
            case MirLegacyKeys.PageDown:
                PageDownSelection(GetPageStep());
                handled = true;
                break;
            case MirLegacyKeys.Up:
                MoveUpSelection();
                handled = true;
                break;
            case MirLegacyKeys.Down:
                MoveDownSelection();
                handled = true;
                break;
            case MirLegacyKeys.Enter:
                if (ItemSelected >= 0)
                {
                    handled = ActivateSelected(MirLegacyMouseButton.Left, e.Shift);
                    break;
                }

                break;
            case MirLegacyKeys.Escape:
                Visible = false;
                handled = true;
                break;
        }

        return handled;
    }

    public void SetItems(IEnumerable<MirLegacyListItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        _items.Clear();
        _items.AddRange(items);
        ItemSelected = _selected;
    }

    public bool ActivateSelected(
        MirLegacyMouseButton button = MirLegacyMouseButton.Left,
        MirLegacyShiftState shift = MirLegacyShiftState.None)
    {
        int selected = ItemSelected;
        if (selected < 0 || selected >= _items.Count)
            return false;

        int rowHeight = GetRowHeight();
        int x = Left + LineSpace2;
        int y = Top + LineSpace2 + (rowHeight * selected);
        return ActivateItem(selected, button, shift, x, y);
    }

    public MirLegacyHintPaintLayout BuildPaintLayout()
    {
        int surfaceLeft = SurfaceX(Left);
        int surfaceTop = SurfaceY(Top);
        var background = new MirLegacyHintFillSpan(
            surfaceLeft,
            surfaceTop + 1,
            Math.Max(0, Width),
            Math.Max(0, Height - 1),
            BackColor);

        MirLegacyHintFillSpan? selection = null;
        int selected = ItemSelected;
        int rowHeight = GetRowHeight();
        if (selected >= 0 && selected < _items.Count && !_items[selected].Disabled)
        {
            int selectionTop = surfaceTop + (rowHeight * selected) + SelectionOffsetY;
            int selectionHeight = Math.Min(rowHeight + SelectionExtraHeight, surfaceTop + Height - selectionTop);
            if (selectionHeight > 0)
            {
                selection = new MirLegacyHintFillSpan(
                    surfaceLeft + SelectionInsetX,
                    selectionTop,
                    Math.Max(0, Width - (SelectionInsetX * 2)),
                    selectionHeight,
                    SelectionColor);
            }
        }

        var textRuns = new List<MirLegacyHintTextRun>(_items.Count);
        for (int i = 0; i < _items.Count; i++)
        {
            MirLegacyListItem item = _items[i];
            bool itemSelected = selected == i && !item.Disabled;
            int color = itemSelected ? SelectedTextColor : item.Disabled ? DisabledTextColor : TextColor;
            textRuns.Add(new MirLegacyHintTextRun(
                item.Text,
                surfaceLeft + LineSpace2,
                surfaceTop + LineSpace2 + (rowHeight * i),
                color,
                item.Disabled,
                itemSelected));
        }

        return new MirLegacyHintPaintLayout(background, selection, textRuns);
    }

    protected int ResolveItemIndex(int x, int y)
    {
        if (_items.Count == 0)
            return -1;

        int rowHeight = GetRowHeight();
        int selected = (-Top + y - LineSpace2 + 2) / rowHeight;
        return selected >= 0 && selected < _items.Count ? selected : -1;
    }

    private int GetRowHeight() => Math.Max(1, -FontHeight + LineSpace2);

    protected virtual void OnChangeSelected(MirLegacyListSelectEventArgs e)
    {
        ChangeSelected?.Invoke(this, e);
    }

    protected virtual void OnMouseMoveSelected(MirLegacyMouseMoveEventArgs e)
    {
        MouseMoveSelected?.Invoke(this, e);
    }

    protected override MirLegacyUiControl GetMouseDownFocusTarget() => ParentControl ?? this;

    private bool ActivateItem(int selected, MirLegacyMouseButton button, MirLegacyShiftState shift, int x, int y)
    {
        _selected = selected >= 0 && selected < _items.Count ? selected : -1;
        if (_selected > -1 && _items[_selected].Disabled)
            return true;

        if (_selected > -1 && _items[_selected].Tag != 0)
            return true;

        if (_selected > -1 && ParentControl is MirLegacyTextEdit edit)
        {
            if (_items[_selected].Disabled)
                return true;

            ApplyTextEditCommand(edit, _selected);
        }

        OnChangeSelected(new MirLegacyListSelectEventArgs(_selected, button, shift, x, y));
        Visible = false;
        return true;
    }

    private void ApplyTextEditCommand(MirLegacyTextEdit edit, int selected)
    {
        if (Tag != 0)
            return;

        switch (selected)
        {
            case 0:
                edit.KeyPressEx((char)24);
                break;
            case 1:
                edit.KeyPressEx((char)3);
                break;
            case 2:
                edit.KeyPressEx((char)22);
                break;
            case 3:
                edit.KeyPressEx((char)8);
                break;
            case 4:
                edit.SelectAll();
                break;
        }
    }

    private void PageUpSelection(int step)
    {
        if (_items.Count == 0)
            return;

        ItemSelected -= step;
        if (ItemSelected == -1)
            ItemSelected = 0;
    }

    private void PageDownSelection(int step)
    {
        if (_items.Count == 0)
            return;

        ItemSelected += step;
        if (ItemSelected == -1)
            ItemSelected = _items.Count - 1;
    }

    private void MoveUpSelection()
    {
        if (ItemSelected - 1 > -1)
            ItemSelected -= 1;
    }

    private void MoveDownSelection()
    {
        if (ItemSelected + 1 < _items.Count)
            ItemSelected += 1;
    }

    private int GetPageStep()
    {
        int rowHeight = Math.Max(1, -FontHeight);
        return Math.Max(1, Height / rowHeight);
    }
}
