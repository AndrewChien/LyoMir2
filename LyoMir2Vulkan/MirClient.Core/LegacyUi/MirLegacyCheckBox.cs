namespace MirClient.Core.LegacyUi;

public class MirLegacyCheckBox : MirLegacyUiControl
{
    public MirLegacyCheckBox(int left = 0, int top = 0, int width = 80, int height = 24)
        : base(left, top, width, height)
    {
        EnableFocus = true;
    }

    public bool Checked { get; set; }
    public bool Arrived { get; set; }
    public bool Downed { get; private set; }
    public MirLegacyClickSound ClickSound { get; set; } = MirLegacyClickSound.None;

    public int CurrentImageIndex => GetCurrentImageIndex();

    public event EventHandler<MirLegacyClickSoundEventArgs>? ClickSoundRequested;

    public override bool MouseMove(MirLegacyShiftState shift, int x, int y)
    {
        bool result = base.MouseMove(shift, x, y);
        Arrived = result;

        if (!Background && !result && ReferenceEquals(Manager?.MouseCaptureControl, this))
            Downed = InRange(x, y, shift);

        return result;
    }

    public override bool MouseDown(MirLegacyMouseButton button, MirLegacyShiftState shift, int x, int y)
    {
        if (!base.MouseDown(button, shift, x, y))
            return false;

        if (!Background && Manager?.MouseCaptureControl == null)
        {
            Downed = true;
            Manager?.SetCapture(this);
        }

        return true;
    }

    public override bool MouseUp(MirLegacyMouseButton button, MirLegacyShiftState shift, int x, int y)
    {
        if (base.MouseUp(button, shift, x, y))
        {
            Manager?.ReleaseCapture();
            if (!Background && InRange(x, y, shift))
            {
                Checked = !Checked;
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
        if (!Checked)
            return FaceIndex;

        return CheckedIndex > 0 ? CheckedIndex : FaceIndex + 1;
    }

    protected virtual void OnClickSoundRequested(MirLegacyClickSoundEventArgs e)
    {
        ClickSoundRequested?.Invoke(this, e);
    }

    protected override int GetDirectPaintImageIndex() => CurrentImageIndex;
}
