using System.Collections.ObjectModel;

namespace MirClient.Core.LegacyUi;

public sealed class MirLegacyUiManager
{
    private readonly List<MirLegacyUiControl> _windows = new();

    public IReadOnlyList<MirLegacyUiControl> Windows => new ReadOnlyCollection<MirLegacyUiControl>(_windows);
    public MirLegacyUiControl? FocusedControl { get; private set; }
    public MirLegacyUiControl? MouseCaptureControl { get; private set; }
    public MirLegacyUiControl? ModalWindow { get; private set; }

    public void AddWindow(MirLegacyUiControl control)
    {
        ArgumentNullException.ThrowIfNull(control);
        if (_windows.Contains(control))
            return;

        _windows.Add(control);
        control.AssignManagerRecursive(this);
    }

    public bool RemoveWindow(MirLegacyUiControl control)
    {
        ArgumentNullException.ThrowIfNull(control);
        if (!_windows.Remove(control))
            return false;

        if (ReferenceEquals(ModalWindow, control))
            ModalWindow = null;
        if (IsControlOrDescendant(control, FocusedControl))
            ReleaseFocus();
        if (IsControlOrDescendant(control, MouseCaptureControl))
            ReleaseCapture();

        control.AssignManagerRecursive(null);
        return true;
    }

    public void SetFocus(MirLegacyUiControl? control)
    {
        if (control == null)
        {
            ReleaseFocus();
            return;
        }

        if (!control.EnableFocus)
        {
            FocusedControl = control;
            return;
        }

        if (ReferenceEquals(FocusedControl, control))
            return;

        FocusedControl?.RaiseLeave();
        control.RaiseEnter();
        FocusedControl = control;
    }

    public void ReleaseFocus()
    {
        FocusedControl?.RaiseLeave();
        FocusedControl = null;
    }

    public void SetCapture(MirLegacyUiControl? control)
    {
        if (control == null)
        {
            ReleaseFocus();
            return;
        }

        MouseCaptureControl = control;
    }

    public void ReleaseCapture() => MouseCaptureControl = null;

    public void Show(MirLegacyUiControl control)
    {
        ArgumentNullException.ThrowIfNull(control);
        control.Visible = true;
        control.Parent?.ChangeChildOrder(control);
        if (control.EnableFocus)
            SetFocus(control);
    }

    public int ShowModal(MirLegacyUiControl control)
    {
        ArgumentNullException.ThrowIfNull(control);
        control.Visible = true;
        ModalWindow = control;
        if (control.EnableFocus)
            SetFocus(control);
        return 0;
    }

    public void CloseModal(MirLegacyUiControl control)
    {
        if (ReferenceEquals(ModalWindow, control))
            ModalWindow = null;
    }

    public bool KeyPress(MirLegacyKeyPressEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        try
        {
            if (TryDispatchModalKeyPress(e, out bool modalResult))
                return modalResult;

            if (FocusedControl == null)
                return false;

            if (FocusedControl.Visible)
                return DispatchKeyPressWithBubble(FocusedControl, e);

            ReleaseFocus();
            return false;
        }
        finally
        {
            RestoreHiddenFloatingOrders();
        }
    }

    public bool KeyDown(MirLegacyKeyDownEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        try
        {
            if (TryDispatchModalKeyDown(e, out bool modalResult))
                return modalResult;

            if (FocusedControl == null)
                return false;

            if (FocusedControl.Visible)
                return DispatchKeyDownWithBubble(FocusedControl, e);

            ReleaseFocus();
            return false;
        }
        finally
        {
            RestoreHiddenFloatingOrders();
        }
    }

    public bool MouseMove(MirLegacyShiftState shift, int x, int y)
    {
        try
        {
            if (TryDispatchModal(modal => modal.MouseMove(shift, modal.LocalX(x), modal.LocalY(y)), out _))
                return true;

            if (MouseCaptureControl != null)
                return MouseCaptureControl.MouseMove(shift, MouseCaptureControl.LocalX(x), MouseCaptureControl.LocalY(y));

            for (int i = 0; i < _windows.Count; i++)
            {
                MirLegacyUiControl window = _windows[i];
                if (window.Visible && window.MouseMove(shift, x, y))
                    return true;
            }

            return false;
        }
        finally
        {
            RestoreHiddenFloatingOrders();
        }
    }

    public bool MouseDown(MirLegacyMouseButton button, MirLegacyShiftState shift, int x, int y)
    {
        try
        {
            if (TryDispatchModal(modal => modal.MouseDown(button, shift, modal.LocalX(x), modal.LocalY(y)), out _))
                return true;

            if (MouseCaptureControl != null)
                return MouseCaptureControl.MouseDown(button, shift, MouseCaptureControl.LocalX(x), MouseCaptureControl.LocalY(y));

            for (int i = 0; i < _windows.Count; i++)
            {
                MirLegacyUiControl window = _windows[i];
                if (window.Visible && window.MouseDown(button, shift, x, y))
                    return true;
            }

            return false;
        }
        finally
        {
            RestoreHiddenFloatingOrders();
        }
    }

    public bool MouseUp(MirLegacyMouseButton button, MirLegacyShiftState shift, int x, int y)
    {
        try
        {
            if (TryDispatchModal(modal => modal.MouseUp(button, shift, modal.LocalX(x), modal.LocalY(y)), out _))
                return true;

            if (MouseCaptureControl != null)
                return MouseCaptureControl.MouseUp(button, shift, MouseCaptureControl.LocalX(x), MouseCaptureControl.LocalY(y));

            bool result = true;
            for (int i = 0; i < _windows.Count; i++)
            {
                MirLegacyUiControl window = _windows[i];
                if (window.Visible && window.MouseUp(button, shift, x, y))
                {
                    result = true;
                    break;
                }
            }

            return result;
        }
        finally
        {
            RestoreHiddenFloatingOrders();
        }
    }

    public bool DblClick(int x, int y)
    {
        try
        {
            if (TryDispatchModal(modal => modal.DblClick(modal.LocalX(x), modal.LocalY(y)), out _))
                return true;

            if (MouseCaptureControl != null)
                return MouseCaptureControl.DblClick(MouseCaptureControl.LocalX(x), MouseCaptureControl.LocalY(y));

            bool result = true;
            for (int i = 0; i < _windows.Count; i++)
            {
                MirLegacyUiControl window = _windows[i];
                if (window.Visible && window.DblClick(x, y))
                {
                    result = true;
                    break;
                }
            }

            return result;
        }
        finally
        {
            RestoreHiddenFloatingOrders();
        }
    }

    public bool Click(int x, int y)
    {
        try
        {
            if (TryDispatchModal(modal => modal.Click(modal.LocalX(x), modal.LocalY(y)), out _))
                return true;

            if (MouseCaptureControl != null)
                return MouseCaptureControl.Click(MouseCaptureControl.LocalX(x), MouseCaptureControl.LocalY(y));

            bool result = true;
            for (int i = 0; i < _windows.Count; i++)
            {
                MirLegacyUiControl window = _windows[i];
                if (window.Visible && window.Click(x, y))
                {
                    result = true;
                    break;
                }
            }

            return result;
        }
        finally
        {
            RestoreHiddenFloatingOrders();
        }
    }

    public IEnumerable<MirLegacyDirectPaintEntry> DirectPaint()
    {
        for (int i = 0; i < _windows.Count; i++)
        {
            MirLegacyUiControl window = _windows[i];
            if (!window.Visible)
                continue;

            foreach (MirLegacyDirectPaintEntry entry in window.DirectPaint())
                yield return entry;
        }

        if (ModalWindow is { Visible: true } modal)
        {
            foreach (MirLegacyDirectPaintEntry entry in modal.DirectPaint())
                yield return entry;
        }
    }

    public IEnumerable<MirLegacyDirectPaintEntry> EnumerateDirectPaintOrder() => DirectPaint();

    public IEnumerable<MirLegacyUiControl> EnumeratePaintOrder()
    {
        for (int i = 0; i < _windows.Count; i++)
        {
            MirLegacyUiControl window = _windows[i];
            if (!window.Visible)
                continue;

            foreach (MirLegacyUiControl control in window.EnumeratePaintOrder())
                yield return control;
        }

        if (ModalWindow is { Visible: true } modal)
        {
            foreach (MirLegacyUiControl control in modal.EnumeratePaintOrder())
                yield return control;
        }
    }

    private bool TryDispatchModal(Func<MirLegacyUiControl, bool> dispatch, out bool result)
    {
        if (ModalWindow == null)
        {
            result = false;
            return false;
        }

        if (ModalWindow.Visible)
        {
            result = dispatch(ModalWindow);
            return true;
        }

        ModalWindow = null;
        result = false;
        return false;
    }

    private bool TryDispatchModalKeyPress(MirLegacyKeyPressEventArgs e, out bool result)
    {
        if (ModalWindow == null)
        {
            result = false;
            return false;
        }

        if (ModalWindow.Visible)
        {
            if (FocusedControl != null && IsControlOrDescendant(ModalWindow, FocusedControl))
                result = DispatchKeyPressWithBubble(FocusedControl, e, ModalWindow);
            else
                result = ModalWindow.KeyPress(e);

            return true;
        }

        ModalWindow = null;
        e.Key = '\0';
        result = false;
        return false;
    }

    private bool TryDispatchModalKeyDown(MirLegacyKeyDownEventArgs e, out bool result)
    {
        if (ModalWindow == null)
        {
            result = false;
            return false;
        }

        if (ModalWindow.Visible)
        {
            if (FocusedControl != null && IsControlOrDescendant(ModalWindow, FocusedControl))
                result = DispatchKeyDownWithBubble(FocusedControl, e, ModalWindow);
            else
                result = ModalWindow.KeyDown(e);

            return true;
        }

        ModalWindow = null;
        result = false;
        return false;
    }

    private bool DispatchKeyPressWithBubble(MirLegacyUiControl control, MirLegacyKeyPressEventArgs e, MirLegacyUiControl? stopAtAncestor = null)
    {
        if (control.KeyPress(e))
            return true;

        for (MirLegacyUiControl? current = control.Parent; current != null; current = current.Parent)
        {
            if (!current.Visible || current.Background)
                return false;

            if (current.RaiseKeyPressFromBubble(e))
                return true;

            if (ReferenceEquals(current, stopAtAncestor))
                break;
        }

        return false;
    }

    private bool DispatchKeyDownWithBubble(MirLegacyUiControl control, MirLegacyKeyDownEventArgs e, MirLegacyUiControl? stopAtAncestor = null)
    {
        if (control.KeyDown(e))
            return true;

        for (MirLegacyUiControl? current = control.Parent; current != null; current = current.Parent)
        {
            if (!current.Visible || current.Background)
                return false;

            if (current.RaiseKeyDownFromBubble(e))
                return true;

            if (ReferenceEquals(current, stopAtAncestor))
                break;
        }

        return false;
    }

    private static bool IsControlOrDescendant(MirLegacyUiControl root, MirLegacyUiControl? maybeDescendant)
    {
        for (MirLegacyUiControl? control = maybeDescendant; control != null; control = control.Parent)
        {
            if (ReferenceEquals(control, root))
                return true;
        }

        return false;
    }

    private void RestoreHiddenFloatingOrders()
    {
        for (int i = 0; i < _windows.Count; i++)
            _windows[i].RestoreHiddenFloatingOrderRecursive();

        if (ModalWindow != null && !_windows.Contains(ModalWindow))
            ModalWindow.RestoreHiddenFloatingOrderRecursive();
    }
}
