namespace MirClient.Core.LegacyUi;

public readonly record struct MirLegacyGridCell(int Col, int Row)
{
    public static MirLegacyGridCell None { get; } = new(-1, -1);
}

public readonly record struct MirLegacyRect(int Left, int Top, int Right, int Bottom)
{
    public int Width => Right - Left;
    public int Height => Bottom - Top;
}

[Flags]
public enum MirLegacyGridDrawState
{
    None = 0,
    Selected = 1 << 0
}

public sealed class MirLegacyGridSelectEventArgs(
    int x,
    int y,
    int col,
    int row,
    MirLegacyShiftState shift,
    MirLegacyMouseButton button) : EventArgs
{
    public int X { get; } = x;
    public int Y { get; } = y;
    public int Col { get; } = col;
    public int Row { get; } = row;
    public MirLegacyShiftState Shift { get; } = shift;
    public MirLegacyMouseButton Button { get; } = button;
}

public sealed class MirLegacyGridPaintCell(
    int col,
    int row,
    MirLegacyRect rect,
    MirLegacyGridDrawState state)
{
    public int Col { get; } = col;
    public int Row { get; } = row;
    public MirLegacyRect Rect { get; } = rect;
    public MirLegacyGridDrawState State { get; } = state;
}

public class MirLegacyGrid : MirLegacyUiControl
{
    private MirLegacyGridCell _selectCell = MirLegacyGridCell.None;

    public MirLegacyGrid(int left = 0, int top = 0, int width = 36 * 8, int height = 32 * 5)
        : base(left, top, width, height)
    {
    }

    public int ColCount { get; set; } = 8;
    public int RowCount { get; set; } = 5;
    public int ColWidth { get; set; } = 36;
    public int RowHeight { get; set; } = 32;
    public int ViewTopLine { get; set; }
    public int Col { get; private set; }
    public int Row { get; private set; }
    public int DownX { get; private set; }
    public int DownY { get; private set; }
    public MirLegacyMouseButton TriggerButton { get; private set; } = MirLegacyMouseButton.Left;
    public MirLegacyMouseButton OnButton { get; private set; }
    public bool Disabled { get; set; }
    public MirLegacyGridCell SelectCell
    {
        get => _selectCell;
        set => _selectCell = NormalizeCell(value);
    }

    public event EventHandler<MirLegacyGridSelectEventArgs>? GridSelected;
    public event EventHandler<MirLegacyGridSelectEventArgs>? GridMouseMoved;

    public void ResetInteractionState()
    {
        _selectCell = MirLegacyGridCell.None;
        Col = 0;
        Row = 0;
        DownX = 0;
        DownY = 0;
        TriggerButton = MirLegacyMouseButton.Left;
        OnButton = default;
    }

    public bool TryGetColRow(int x, int y, out int col, out int row)
    {
        col = -1;
        row = -1;

        if (ColWidth <= 0 || RowHeight <= 0 || !InRange(x, y, MirLegacyShiftState.Double))
            return false;

        col = (x - Left) / ColWidth;
        row = (y - Top) / RowHeight + ViewTopLine;
        return true;
    }

    public override bool MouseDown(MirLegacyMouseButton button, MirLegacyShiftState shift, int x, int y)
    {
        if (Disabled)
        {
            ReleaseCaptureIfOwned();
            return false;
        }

        if (button is not (MirLegacyMouseButton.Left or MirLegacyMouseButton.Right))
            return false;
        if (button == MirLegacyMouseButton.Right && !RightClick)
            return false;

        if (!TryGetColRow(x, y, out int col, out int row))
            return false;

        _selectCell = new MirLegacyGridCell(col, row);
        DownX = x;
        DownY = y;
        TriggerButton = button;
        Manager?.SetCapture(this);
        return true;
    }

    public override bool MouseMove(MirLegacyShiftState shift, int x, int y)
    {
        if (Disabled)
        {
            ReleaseCaptureIfOwned();
            return false;
        }

        if (!InRange(x, y, shift))
            return false;

        if (TryGetColRow(x, y, out int col, out int row))
            OnGridMouseMoved(new MirLegacyGridSelectEventArgs(x, y, col, row, shift, TriggerButton));

        return true;
    }

    public override bool MouseUp(MirLegacyMouseButton button, MirLegacyShiftState shift, int x, int y)
    {
        if (Disabled)
        {
            ReleaseCaptureIfOwned();
            return false;
        }

        if (button is not (MirLegacyMouseButton.Left or MirLegacyMouseButton.Right))
            return false;
        if (button == MirLegacyMouseButton.Right && !RightClick)
            return false;

        if (TryGetColRow(x, y, out int col, out int row))
        {
            if (_selectCell.Col == col && _selectCell.Row == row)
            {
                Col = col;
                Row = row;
                OnButton = button;
                OnGridSelected(new MirLegacyGridSelectEventArgs(x, y, col, row, shift, button));
            }

            Manager?.ReleaseCapture();
            return true;
        }

        Manager?.ReleaseCapture();
        return false;
    }

    public override bool Click(int x, int y) => false;

    public IEnumerable<MirLegacyGridPaintCell> EnumeratePaintCells()
    {
        for (int row = 0; row < RowCount; row++)
        {
            for (int col = 0; col < ColCount; col++)
            {
                int left = Left + col * ColWidth;
                int top = Top + row * RowHeight;
                var rect = new MirLegacyRect(
                    left,
                    top,
                    Left + col * (ColWidth + 1) - 1,
                    Top + row * (RowHeight + 1) - 1);
                MirLegacyGridDrawState state = _selectCell.Col == col && _selectCell.Row == row + ViewTopLine
                    ? MirLegacyGridDrawState.Selected
                    : MirLegacyGridDrawState.None;

                yield return new MirLegacyGridPaintCell(col, row, rect, state);
            }
        }
    }

    public bool IsPaintCellSelected(int col, int row) => _selectCell.Col == col && _selectCell.Row == row + ViewTopLine;

    protected virtual void OnGridSelected(MirLegacyGridSelectEventArgs e)
    {
        GridSelected?.Invoke(this, e);
    }

    protected virtual void OnGridMouseMoved(MirLegacyGridSelectEventArgs e)
    {
        GridMouseMoved?.Invoke(this, e);
    }

    private void ReleaseCaptureIfOwned()
    {
        if (ReferenceEquals(Manager?.MouseCaptureControl, this))
            Manager.ReleaseCapture();
    }

    private MirLegacyGridCell NormalizeCell(MirLegacyGridCell cell)
    {
        if (cell.Col < 0 || cell.Row < 0)
            return MirLegacyGridCell.None;

        return cell;
    }
}
