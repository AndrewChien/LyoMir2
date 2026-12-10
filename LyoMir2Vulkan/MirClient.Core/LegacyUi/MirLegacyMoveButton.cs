namespace MirClient.Core.LegacyUi;

public class MirLegacyMoveButton : MirLegacyButton
{
    public MirLegacyMoveButton(int left = 0, int top = 0, int width = 30, int height = 30)
        : base(left, top, width, height)
    {
        Floating = true;
        EnableFocus = false;
        LeftToRight = true;
        SuppressMouseMove = true;
    }

    public int SlotLen { get; set; }
    public int RLeft { get; set; }
    public int RTop { get; set; }
    public int Position { get; private set; }
    public int OutHeight { get; set; }
    public int Max { get; set; }
    public bool Reverse { get; set; }
    public bool LeftToRight { get; set; }

    protected override bool ShouldMoveWhenCaptured => false;
    protected override bool ShouldBringToFrontOnMouseDown => false;

    public override bool MouseMove(MirLegacyShiftState shift, int x, int y)
    {
        bool result = base.MouseMove(shift, x, y);
        if (Max <= 0 || !shift.HasFlag(MirLegacyShiftState.Left))
            return result;

        if (result && Floating && ReferenceEquals(Manager?.MouseCaptureControl, this) && (SpotX != x || SpotY != y))
        {
            int oldPosition = Position;
            MoveCapturedThumb(x, y);
            if (oldPosition != Position)
                OnMouseMoved(new MirLegacyMouseMoveEventArgs(shift, x, y));
        }

        return result;
    }

    public override bool MouseDown(MirLegacyMouseButton button, MirLegacyShiftState shift, int x, int y)
    {
        bool result = base.MouseDown(button, shift, x, y);
        if (result)
        {
            if (Floating)
                Parent?.ChangeChildOrder(this);

            SpotX = x;
            SpotY = y;
        }

        return result;
    }

    public void UpdatePosition(int position, bool force = false)
    {
        if (Max <= 0)
            return;

        Position = position;
        if (Position < 0)
            Position = 0;
        if (Position > Max)
            Position = Max;
        if (LeftToRight)
        {
            Left = RLeft + RoundLegacy((SlotLen - Width) / (double)Max * Position);
            if (Left < RLeft)
                Left = RLeft;
            if (Left > RLeft + SlotLen - Width)
                Left = RLeft + SlotLen - Width;
        }
        else
        {
            Top = RTop + RoundLegacy((SlotLen - Height) / (double)Max * Position);
            if (Top < RTop)
                Top = RTop;
            if (Top > RTop + SlotLen - Height)
                Top = RTop + SlotLen - Height;
        }
    }

    private void MoveCapturedThumb(int x, int y)
    {
        if (LeftToRight)
        {
            if (!Reverse)
                MoveHorizontalForward(x, y);
            else
                MoveHorizontalReverse(x, y);
        }
        else
        {
            if (!Reverse)
                MoveVerticalForward(x, y);
            else
                MoveVerticalReverse(x, y);
        }
    }

    private void MoveHorizontalForward(int x, int y)
    {
        int travel = SlotLen - Width;
        if (travel <= 0)
            return;

        int at = Left + (x - SpotX);
        at = Math.Clamp(at, RLeft, RLeft + SlotLen - Width);
        Position = ClampPosition(RoundLegacy((at - RLeft) / (travel / (double)Max)));
        Left = at;
        Top = RTop;
        SpotX = x;
        SpotY = y;
    }

    private void MoveHorizontalReverse(int x, int y)
    {
        if (SlotLen <= 0)
            return;

        int at = Left + (x - SpotX);
        at = Math.Clamp(at, RLeft - SlotLen, RLeft);
        Position = ClampPosition(RoundLegacy((at - RLeft) / (SlotLen / (double)Max)));
        Left = at;
        Top = RTop;
        SpotX = x;
        SpotY = y;
    }

    private void MoveVerticalForward(int x, int y)
    {
        int travel = SlotLen - Height;
        if (travel <= 0)
            return;

        int at = Top + (y - SpotY);
        at = Math.Clamp(at, RTop, RTop + SlotLen - Height);
        Position = ClampPosition(RoundLegacy((at - RTop) / (travel / (double)Max)));
        Left = RLeft;
        Top = at;
        SpotX = x;
        SpotY = y;
    }

    private void MoveVerticalReverse(int x, int y)
    {
        if (SlotLen <= 0)
            return;

        int at = Top + (y - SpotY);
        at = Math.Clamp(at, RTop - SlotLen, RTop);
        Position = ClampPosition(RoundLegacy((at - RTop) / (SlotLen / (double)Max)));
        Left = RLeft;
        Top = at;
        SpotX = x;
        SpotY = y;
    }

    private int ClampPosition(int position) => Math.Clamp(position, 0, Max);

    private static int RoundLegacy(double value) => (int)Math.Round(value, MidpointRounding.ToEven);
}
