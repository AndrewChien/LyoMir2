namespace MirClient.Core.LegacyUi;

public sealed class MirLegacyRowSelectedEventArgs(
    int x,
    int y,
    int row,
    int absoluteIndex,
    MirLegacyShiftState shift,
    MirLegacyMouseButton button) : EventArgs
{
    public int X { get; } = x;
    public int Y { get; } = y;
    public int Row { get; } = row;
    public int AbsoluteIndex { get; } = absoluteIndex;
    public MirLegacyShiftState Shift { get; } = shift;
    public MirLegacyMouseButton Button { get; } = button;
}

public class MirLegacyRowSelector : MirLegacyUiControl
{
    private int _pressedRow = -1;
    private int _pressedIndex = -1;

    public MirLegacyRowSelector(int left = 0, int top = 0, int width = 100, int height = 100)
        : base(left, top, width, height)
    {
    }

    public int RowCount { get; set; }
    public int RowHeight { get; set; } = 20;
    public int RowBaseTop { get; set; }
    public int TopIndex { get; set; }
    public int ItemCount { get; set; }
    public int RowHitHeightInclusive { get; set; } = -1;
    public bool RequireRowHitOnMouseDown { get; set; }
    public Func<int, int>? ItemHitWidthProvider { get; set; }
    public MirLegacyMouseButton TriggerButton { get; private set; } = MirLegacyMouseButton.Left;

    public event EventHandler<MirLegacyRowSelectedEventArgs>? RowSelected;

    public bool TryGetRowIndex(int x, int y, out int row, out int absoluteIndex)
    {
        row = -1;
        absoluteIndex = -1;

        if (RowHeight <= 0 || RowCount <= 0 || !InRange(x, y, MirLegacyShiftState.Double))
            return false;

        int localY = y - Top;
        int candidateRow = (localY - RowBaseTop) / RowHeight;
        if ((uint)candidateRow >= (uint)RowCount)
            return false;

        int rowLocalY = localY - RowBaseTop - (candidateRow * RowHeight);
        if (RowHitHeightInclusive >= 0 && rowLocalY > RowHitHeightInclusive)
            return false;

        int candidateIndex = Math.Max(0, TopIndex) + candidateRow;
        if ((uint)candidateIndex >= (uint)Math.Max(0, ItemCount))
            return false;

        if (ItemHitWidthProvider is { } widthProvider)
        {
            int hitWidth = widthProvider(candidateIndex);
            int localX = x - Left;
            if (hitWidth <= 0 || localX < 0 || localX > hitWidth)
                return false;
        }

        row = candidateRow;
        absoluteIndex = candidateIndex;
        return true;
    }

    public override bool MouseDown(MirLegacyMouseButton button, MirLegacyShiftState shift, int x, int y)
    {
        if (button is not (MirLegacyMouseButton.Left or MirLegacyMouseButton.Right))
            return false;

        if (!InRange(x, y, shift))
            return false;

        TriggerButton = button;
        if (TryGetRowIndex(x, y, out int row, out int absoluteIndex))
        {
            _pressedRow = row;
            _pressedIndex = absoluteIndex;
        }
        else
        {
            _pressedRow = -1;
            _pressedIndex = -1;
            if (RequireRowHitOnMouseDown)
                return false;
        }

        Manager?.SetCapture(this);
        return true;
    }

    public override bool MouseMove(MirLegacyShiftState shift, int x, int y)
    {
        if (ReferenceEquals(Manager?.MouseCaptureControl, this))
            return true;

        return InRange(x, y, shift);
    }

    public override bool MouseUp(MirLegacyMouseButton button, MirLegacyShiftState shift, int x, int y)
    {
        if (button is not (MirLegacyMouseButton.Left or MirLegacyMouseButton.Right))
            return false;

        bool captured = ReferenceEquals(Manager?.MouseCaptureControl, this);
        if (!captured && !InRange(x, y, shift))
            return false;

        bool selected = false;
        if (TryGetRowIndex(x, y, out int row, out int absoluteIndex) &&
            row == _pressedRow &&
            absoluteIndex == _pressedIndex)
        {
            OnRowSelected(new MirLegacyRowSelectedEventArgs(x, y, row, absoluteIndex, shift, button));
            selected = true;
        }

        _pressedRow = -1;
        _pressedIndex = -1;
        if (captured)
            Manager?.ReleaseCapture();

        return captured || selected;
    }

    public override bool DblClick(int x, int y)
    {
        if (RequireRowHitOnMouseDown && !TryGetRowIndex(x, y, out _, out _))
            return false;

        return base.DblClick(x, y);
    }

    public override bool Click(int x, int y)
    {
        if (RequireRowHitOnMouseDown && !TryGetRowIndex(x, y, out _, out _))
            return false;

        return base.Click(x, y);
    }

    protected virtual void OnRowSelected(MirLegacyRowSelectedEventArgs e)
    {
        RowSelected?.Invoke(this, e);
    }
}
