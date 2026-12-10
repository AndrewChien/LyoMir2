namespace MirClient.Core.LegacyUi;

public class MirLegacyUiControl
{
    private readonly List<MirLegacyUiControl> _children = new();
    private bool _visible = true;

    public MirLegacyUiControl(int left = 0, int top = 0, int width = 0, int height = 0)
    {
        Left = left;
        Top = top;
        Width = width;
        Height = height;
    }

    public MirLegacyUiControl? Parent { get; private set; }
    public IReadOnlyList<MirLegacyUiControl> Children => _children;
    protected IReadOnlyList<MirLegacyUiControl> ChildControls => _children;

    public int Left { get; set; }
    public int Top { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public int FaceIndex { get; set; }
    public int MoveIndex { get; set; }
    public int DownIndex { get; set; }
    public int DisabledIndex { get; set; }
    public int CheckedIndex { get; set; }
    public int Tag { get; set; }
    public virtual string Caption { get; set; } = string.Empty;
    public string Hint { get; set; } = string.Empty;
    public bool Background { get; set; }
    public bool EnableFocus { get; set; }
    public bool RightClick { get; set; }
    public bool DisableTransparent { get; set; }
    public bool IsFloatingWindow { get; set; }
    public bool IsHintControl { get; set; }
    public bool SuppressMouseMove { get; set; }
    public IMirLegacyHitMask? HitMask { get; set; }

    public virtual bool Visible
    {
        get => _visible;
        set
        {
            bool wasVisible = _visible;
            _visible = value;
            if (IsFloatingWindow && value && !wasVisible)
                _floatingOrderRestoreIndex = null;

            if (IsFloatingWindow && value)
                Parent?.ChangeChildOrder(this);
        }
    }

    public event EventHandler? Entered;
    public event EventHandler? LeftFocus;
    public event EventHandler? MouseEntered;
    public event EventHandler? MouseLeft;
    public event EventHandler<MirLegacyMouseMoveEventArgs>? MouseMoved;
    public event EventHandler<MirLegacyMouseEventArgs>? MouseDowned;
    public event EventHandler<MirLegacyMouseEventArgs>? MouseUpped;
    public event EventHandler<MirLegacyMouseEventArgs>? RightMouseDowned;
    public event EventHandler? DoubleClicked;
    public event EventHandler<MirLegacyClickEventArgs>? Clicked;
    public event EventHandler<MirLegacyKeyPressEventArgs>? KeyPressed;
    public event EventHandler<MirLegacyKeyDownEventArgs>? KeyDowned;
    public event EventHandler<MirLegacyBackgroundClickEventArgs>? BackgroundClicked;
    public event Func<MirLegacyUiControl, int, int, bool>? InRealArea;

    internal MirLegacyUiManager? Manager { get; set; }
    private bool IsMouseEntered { get; set; }
    private int? _floatingOrderRestoreIndex;

    public void AddChild(MirLegacyUiControl child)
    {
        ArgumentNullException.ThrowIfNull(child);
        if (ReferenceEquals(child, this))
            throw new InvalidOperationException("A legacy UI control cannot be its own child.");

        child.Parent?._children.Remove(child);
        child.Parent = this;
        child._floatingOrderRestoreIndex = null;
        child.AssignManagerRecursive(Manager);
        _children.Add(child);
    }

    public bool RemoveChild(MirLegacyUiControl child)
    {
        ArgumentNullException.ThrowIfNull(child);
        if (!_children.Remove(child))
            return false;

        child.Parent = null;
        child._floatingOrderRestoreIndex = null;
        child.AssignManagerRecursive(null);
        return true;
    }

    public void ChangeChildOrder(MirLegacyUiControl child)
    {
        ArgumentNullException.ThrowIfNull(child);
        if (!child.IsFloatingWindow)
            return;

        int index = _children.IndexOf(child);
        if (index < 0)
            return;

        if (child._floatingOrderRestoreIndex == null)
            child._floatingOrderRestoreIndex = index;

        _children.RemoveAt(index);
        _children.Add(child);
    }

    public int SurfaceX(int x)
    {
        for (MirLegacyUiControl? control = this; control?.Parent != null; control = control.Parent)
            x += control.Parent.Left;

        return x;
    }

    public int SurfaceY(int y)
    {
        for (MirLegacyUiControl? control = this; control?.Parent != null; control = control.Parent)
            y += control.Parent.Top;

        return y;
    }

    public int LocalX(int x)
    {
        for (MirLegacyUiControl? control = this; control?.Parent != null; control = control.Parent)
            x -= control.Parent.Left;

        return x;
    }

    public int LocalY(int y)
    {
        for (MirLegacyUiControl? control = this; control?.Parent != null; control = control.Parent)
            y -= control.Parent.Top;

        return y;
    }

    public virtual bool InRange(int x, int y, MirLegacyShiftState shift)
    {
        bool right = shift.HasFlag(MirLegacyShiftState.Right);
        if (x < Left || x >= Left + Width || y < Top || y >= Top + Height || (right && !RightClick))
            return false;

        int localX = x - Left;
        int localY = y - Top;
        if (InRealArea is { } inRealArea)
            return inRealArea(this, localX, localY);

        if (!DisableTransparent && HitMask is { } hitMask)
            return hitMask.IsOpaque(localX, localY);

        return true;
    }

    public virtual bool KeyPress(MirLegacyKeyPressEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (Background)
            return false;

        for (int i = _children.Count - 1; i >= 0; i--)
        {
            MirLegacyUiControl child = _children[i];
            if (child.Visible && child.KeyPress(e))
                return true;
        }

        if (!ReferenceEquals(Manager?.FocusedControl, this))
            return false;

        KeyPressed?.Invoke(this, e);
        return true;
    }

    public virtual bool KeyDown(MirLegacyKeyDownEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (Background)
            return false;

        for (int i = _children.Count - 1; i >= 0; i--)
        {
            MirLegacyUiControl child = _children[i];
            if (child.Visible && child.KeyDown(e))
                return true;
        }

        if (!ReferenceEquals(Manager?.FocusedControl, this))
            return false;

        KeyDowned?.Invoke(this, e);
        return true;
    }

    internal bool RaiseKeyPressFromBubble(MirLegacyKeyPressEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (Background || !Visible || KeyPressed == null)
            return false;

        KeyPressed.Invoke(this, e);
        return true;
    }

    internal bool RaiseKeyDownFromBubble(MirLegacyKeyDownEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (Background || !Visible || KeyDowned == null)
            return false;

        KeyDowned.Invoke(this, e);
        return true;
    }

    public virtual bool MouseMove(MirLegacyShiftState shift, int x, int y)
    {
        for (int i = _children.Count - 1; i >= 0; i--)
        {
            MirLegacyUiControl child = _children[i];
            if (!child.Visible)
                continue;

            if (shift.HasFlag(MirLegacyShiftState.Right) && !child.RightClick)
                continue;

            if (child.MouseMove(shift, x - Left, y - Top))
                return true;
        }

        MirLegacyUiControl? capture = Manager?.MouseCaptureControl;
        if (capture != null)
        {
            if (ReferenceEquals(capture, this))
            {
                if (shift.HasFlag(MirLegacyShiftState.Right) && !RightClick)
                    return false;

                if (!SuppressMouseMove)
                    OnMouseMoved(new MirLegacyMouseMoveEventArgs(shift, x, y));

                return true;
            }

            return false;
        }

        if (Background)
            return false;

        if (InRange(x, y, shift))
        {
            if (!SuppressMouseMove)
            {
                if (!IsMouseEntered)
                {
                    IsMouseEntered = true;
                    MouseEntered?.Invoke(this, EventArgs.Empty);
                }

                OnMouseMoved(new MirLegacyMouseMoveEventArgs(shift, x, y));
            }

            return true;
        }

        if (IsMouseEntered)
        {
            IsMouseEntered = false;
            MouseLeft?.Invoke(this, EventArgs.Empty);
        }

        return false;
    }

    public virtual bool MouseDown(MirLegacyMouseButton button, MirLegacyShiftState shift, int x, int y)
    {
        if (button == MirLegacyMouseButton.Right && RightMouseDowned != null)
        {
            RightMouseDowned.Invoke(this, new MirLegacyMouseEventArgs(button, shift, x, y));
            return false;
        }

        for (int i = _children.Count - 1; i >= 0; i--)
        {
            MirLegacyUiControl child = _children[i];
            if (child.Visible && child.MouseDown(button, shift, x - Left, y - Top))
                return true;
        }

        if (Background)
        {
            var args = new MirLegacyBackgroundClickEventArgs();
            BackgroundClicked?.Invoke(this, args);
            Manager?.ReleaseFocus();
            return args.WantReturn;
        }

        if (!CanFocusMessage())
            return false;

        if (!InRange(x, y, shift) && !ReferenceEquals(Manager?.MouseCaptureControl, this))
            return false;

        if (button == MirLegacyMouseButton.Right && !RightClick)
            return false;

        MouseDowned?.Invoke(this, new MirLegacyMouseEventArgs(button, shift, x, y));
        if (EnableFocus)
            Manager?.SetFocus(GetMouseDownFocusTarget());

        return true;
    }

    public virtual bool MouseUp(MirLegacyMouseButton button, MirLegacyShiftState shift, int x, int y)
    {
        for (int i = _children.Count - 1; i >= 0; i--)
        {
            MirLegacyUiControl child = _children[i];
            if (!child.Visible)
                continue;

            if (child.IsHintControl)
                child.Visible = false;

            if (button == MirLegacyMouseButton.Right && !child.RightClick)
                continue;

            if (child.MouseUp(button, shift, x - Left, y - Top))
                return true;
        }

        MirLegacyUiControl? capture = Manager?.MouseCaptureControl;
        if (capture != null)
        {
            if (ReferenceEquals(capture, this))
            {
                if (button == MirLegacyMouseButton.Right && !RightClick)
                    return false;

                MouseUpped?.Invoke(this, new MirLegacyMouseEventArgs(button, shift, x, y));
                return true;
            }

            return false;
        }

        if (Background || !InRange(x, y, shift))
            return false;

        MouseUpped?.Invoke(this, new MirLegacyMouseEventArgs(button, shift, x, y));
        return true;
    }

    public virtual bool DblClick(int x, int y)
    {
        MirLegacyUiControl? capture = Manager?.MouseCaptureControl;
        if (capture != null)
        {
            if (ReferenceEquals(capture, this))
            {
                DoubleClicked?.Invoke(this, EventArgs.Empty);
                return true;
            }

            return false;
        }

        for (int i = _children.Count - 1; i >= 0; i--)
        {
            MirLegacyUiControl child = _children[i];
            if (child.Visible && child.DblClick(x - Left, y - Top))
                return true;
        }

        if (Background || !InRange(x, y, MirLegacyShiftState.Double))
            return false;

        DoubleClicked?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public virtual bool Click(int x, int y)
    {
        MirLegacyUiControl? capture = Manager?.MouseCaptureControl;
        if (capture != null)
        {
            if (ReferenceEquals(capture, this))
            {
                OnClicked(new MirLegacyClickEventArgs(x, y));
                return true;
            }

            return false;
        }

        for (int i = _children.Count - 1; i >= 0; i--)
        {
            MirLegacyUiControl child = _children[i];
            if (child.Visible && child.Click(x - Left, y - Top))
                return true;
        }

        if (Background || !InRange(x, y, MirLegacyShiftState.Double))
            return false;

        OnClicked(new MirLegacyClickEventArgs(x, y));
        return true;
    }

    public virtual IEnumerable<MirLegacyDirectPaintEntry> DirectPaint()
    {
        foreach (MirLegacyDirectPaintEntry entry in EnumerateDirectPaintEntries(depth: 0, childIndex: -1))
            yield return entry;
    }

    public IEnumerable<MirLegacyDirectPaintEntry> EnumerateDirectPaintOrder() => DirectPaint();

    public virtual IEnumerable<MirLegacyUiControl> EnumeratePaintOrder()
    {
        yield return this;
        for (int i = 0; i < _children.Count; i++)
        {
            MirLegacyUiControl child = _children[i];
            if (!child.Visible)
                continue;

            foreach (MirLegacyUiControl descendant in child.EnumeratePaintOrder())
                yield return descendant;
        }
    }

    protected virtual void OnEnter() => Entered?.Invoke(this, EventArgs.Empty);
    protected virtual void OnLeave() => LeftFocus?.Invoke(this, EventArgs.Empty);
    protected virtual void OnMouseMoved(MirLegacyMouseMoveEventArgs e) => MouseMoved?.Invoke(this, e);
    protected virtual void OnClicked(MirLegacyClickEventArgs e) => Clicked?.Invoke(this, e);
    protected virtual MirLegacyUiControl GetMouseDownFocusTarget() => this;
    protected virtual int GetDirectPaintImageIndex() => FaceIndex;

    internal void RaiseEnter() => OnEnter();
    internal void RaiseLeave()
    {
        IsMouseEntered = false;
        OnLeave();
    }

    internal void AssignManagerRecursive(MirLegacyUiManager? manager)
    {
        Manager = manager;
        for (int i = 0; i < _children.Count; i++)
            _children[i].AssignManagerRecursive(manager);
    }

    internal void RestoreHiddenFloatingOrderRecursive()
    {
        MirLegacyUiControl[] children = _children.ToArray();
        for (int i = 0; i < children.Length; i++)
            children[i].RestoreHiddenFloatingOrderRecursive();

        if (Visible || !IsFloatingWindow || Parent == null || _floatingOrderRestoreIndex is not int restoreIndex)
            return;

        Parent.RestoreChildOrder(this, restoreIndex);
        _floatingOrderRestoreIndex = null;
    }

    private bool CanFocusMessage()
    {
        MirLegacyUiControl? capture = Manager?.MouseCaptureControl;
        return capture == null || ReferenceEquals(capture, this) || ReferenceEquals(capture, Parent);
    }

    private void RestoreChildOrder(MirLegacyUiControl child, int restoreIndex)
    {
        int currentIndex = _children.IndexOf(child);
        if (currentIndex < 0)
            return;

        if (currentIndex == restoreIndex)
        {
            child._floatingOrderRestoreIndex = null;
            return;
        }

        _children.RemoveAt(currentIndex);
        restoreIndex = Math.Clamp(restoreIndex, 0, _children.Count);
        _children.Insert(restoreIndex, child);
        child._floatingOrderRestoreIndex = null;
    }

    private IEnumerable<MirLegacyDirectPaintEntry> EnumerateDirectPaintEntries(int depth, int childIndex)
    {
        yield return new MirLegacyDirectPaintEntry(
            this,
            Parent,
            childIndex,
            depth,
            SurfaceX(Left),
            SurfaceY(Top),
            Width,
            Height,
            GetDirectPaintImageIndex(),
            Background);

        for (int i = 0; i < _children.Count; i++)
        {
            MirLegacyUiControl child = _children[i];
            if (!child.Visible)
                continue;

            foreach (MirLegacyDirectPaintEntry descendant in child.EnumerateDirectPaintEntries(depth + 1, i))
                yield return descendant;
        }
    }
}
