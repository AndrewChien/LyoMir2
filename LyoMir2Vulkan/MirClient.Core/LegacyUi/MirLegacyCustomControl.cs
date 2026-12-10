namespace MirClient.Core.LegacyUi;

public class MirLegacyCustomControl : MirLegacyUiControl
{
    public MirLegacyCustomControl(int left = 0, int top = 0, int width = 80, int height = 24)
        : base(left, top, width, height)
    {
        EnableFocus = true;
    }

    public bool Downed { get; protected set; }
    public bool Enabled { get; set; } = true;
    public bool Transparent { get; set; } = true;
    public bool FrameVisible { get; set; } = true;
    public bool FrameHot { get; set; }
    public byte FrameSize { get; set; } = 1;
    public int FrameColor { get; set; } = 0x00406F77;
    public int FrameHotColor { get; set; } = 0x00599AA8;
    public MirLegacyClickSound ClickSound { get; set; } = MirLegacyClickSound.None;

    public event EventHandler<MirLegacyClickSoundEventArgs>? ClickSoundRequested;

    public virtual void OnDefaultEnterKey()
    {
        // 旧端 SceneUI/DWinCtl.pas 中 TDCustomControl.OnDefaultEnterKey 为空；
        // Enter 仍由 TDControl.KeyPress/KeyDown 的已绑定回调处理。
    }

    public virtual void OnDefaultTabKey()
    {
        // 旧端 SceneUI/DWinCtl.pas 中 TDCustomControl.OnDefaultTabKey 为空；
        // Tab 焦点跳转由具体输入框/窗口回调自行实现。
    }

    public override bool MouseMove(MirLegacyShiftState shift, int x, int y)
    {
        bool result = base.MouseMove(shift, x, y);
        if (Enabled && !Background)
        {
            if (result)
                FrameHot = true;
            else if (!ReferenceEquals(Manager?.FocusedControl, this))
                FrameHot = false;
        }

        return result;
    }

    public override bool MouseDown(MirLegacyMouseButton button, MirLegacyShiftState shift, int x, int y)
    {
        if (!base.MouseDown(button, shift, x, y))
            return false;

        if (Enabled && !Background && Manager?.MouseCaptureControl == null)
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
            if (Enabled && !Background && InRange(x, y, shift))
            {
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

    protected virtual void OnClickSoundRequested(MirLegacyClickSoundEventArgs e)
    {
        ClickSoundRequested?.Invoke(this, e);
    }
}
