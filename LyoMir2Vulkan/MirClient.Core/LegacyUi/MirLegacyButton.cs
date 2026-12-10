namespace MirClient.Core.LegacyUi;

public class MirLegacyButton : MirLegacyUiControl
{
    public const long DefaultClickThrottleMs = 150;

    public MirLegacyButton(int left = 0, int top = 0, int width = 80, int height = 24)
        : base(left, top, width, height)
    {
        EnableFocus = true;
    }

    public string CaptionEx { get; set; } = string.Empty;
    public bool Downed { get; private set; }
    public bool Arrived { get; private set; }
    public bool ClickedFlag { get; set; } = true;
    public int SpotX { get; protected set; }
    public int SpotY { get; protected set; }
    public long ClickInv { get; private set; }
    public long ClickThrottleMs { get; set; } = DefaultClickThrottleMs;
    public MirLegacyButtonState ButtonState { get; set; } = MirLegacyButtonState.Normal;
    public MirLegacyClickSound ClickSound { get; set; } = MirLegacyClickSound.None;
    public bool Checked { get; set; }

    public bool Floating
    {
        get => IsFloatingWindow;
        set => IsFloatingWindow = value;
    }

    public int CurrentImageIndex => GetCurrentImageIndex();

    public event EventHandler<MirLegacyClickSoundEventArgs>? ClickSoundRequested;

    public void ResetInteractionState(bool resetClickInv = true)
    {
        Downed = false;
        Arrived = false;
        ClickedFlag = true;
        SpotX = 0;
        SpotY = 0;
        if (resetClickInv)
            ClickInv = 0;
    }

    public override bool MouseMove(MirLegacyShiftState shift, int x, int y)
    {
        if (ButtonState == MirLegacyButtonState.Disabled)
            return false;

        ButtonState = MirLegacyButtonState.Normal;
        bool result = base.MouseMove(shift, x, y);
        Arrived = result;

        if (!Background && !result && ReferenceEquals(Manager?.MouseCaptureControl, this))
            Downed = InRange(x, y, shift);

        if (result && ShouldMoveWhenCaptured && ReferenceEquals(Manager?.MouseCaptureControl, this))
        {
            if (SpotX != x || SpotY != y)
            {
                Left += x - SpotX;
                Top += y - SpotY;
                SpotX = x;
                SpotY = y;
            }
        }

        return result;
    }

    public override bool MouseDown(MirLegacyMouseButton button, MirLegacyShiftState shift, int x, int y)
    {
        if (ButtonState == MirLegacyButtonState.Disabled)
            return false;

        if (!base.MouseDown(button, shift, x, y))
            return false;

        long now = GetTickCount();
        if (now - ClickInv <= ClickThrottleMs)
            return true;

        if (!Background && Manager?.MouseCaptureControl == null)
        {
            Downed = true;
            Manager?.SetCapture(this);
        }

        if (ShouldBringToFrontOnMouseDown)
            Parent?.ChangeChildOrder(this);

        SpotX = x;
        SpotY = y;
        return true;
    }

    public override bool MouseUp(MirLegacyMouseButton button, MirLegacyShiftState shift, int x, int y)
    {
        if (ButtonState == MirLegacyButtonState.Disabled)
            return false;

        if (base.MouseUp(button, shift, x, y))
        {
            if (!Downed)
            {
                Manager?.ReleaseCapture();
                ClickInv = 0;
                return true;
            }

            Manager?.ReleaseCapture();
            if (!Background && InRange(x, y, shift))
            {
                long now = GetTickCount();
                if (now - ClickInv <= ClickThrottleMs)
                {
                    Downed = false;
                    return false;
                }

                ClickInv = now;
                OnClickSoundRequested(new MirLegacyClickSoundEventArgs(ClickSound));
                OnClicked(new MirLegacyClickEventArgs(x, y));
            }

            Downed = false;
            return true;
        }

        Manager?.ReleaseCapture();
        Downed = false;
        return false;
    }

    public virtual int GetCurrentImageIndex()
    {
        return ButtonState switch
        {
            MirLegacyButtonState.Disabled => ResolveStateImageIndex(DisabledIndex),
            MirLegacyButtonState.Down => ResolveStateImageIndex(DownIndex),
            MirLegacyButtonState.Move => ResolveStateImageIndex(MoveIndex),
            _ when Downed => ResolveStateImageIndex(DownIndex),
            _ when Checked => ResolveStateImageIndex(CheckedIndex),
            _ when Arrived => ResolveStateImageIndex(MoveIndex),
            _ => FaceIndex
        };
    }

    protected virtual long GetTickCount() => Environment.TickCount64;
    protected virtual bool ShouldMoveWhenCaptured => Floating;
    protected virtual bool ShouldBringToFrontOnMouseDown => Floating;
    protected override int GetDirectPaintImageIndex() => CurrentImageIndex;

    protected virtual void OnClickSoundRequested(MirLegacyClickSoundEventArgs e)
    {
        ClickSoundRequested?.Invoke(this, e);
    }

    private int ResolveStateImageIndex(int stateImageIndex)
    {
        return stateImageIndex > 0 ? stateImageIndex : FaceIndex;
    }
}
