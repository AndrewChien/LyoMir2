namespace MirClient.Core.LegacyUi;

public class MirLegacyWindow : MirLegacyButton
{
    public MirLegacyWindow(int left = 0, int top = 0, int width = 120, int height = 120)
        : base(left, top, width, height)
    {
        MoveRange = false;
    }

    public bool MoveRange { get; set; }
    public int DialogResult { get; set; }

    public void Show()
    {
        Visible = true;
        if (Floating)
            Parent?.ChangeChildOrder(this);

        if (EnableFocus)
            Manager?.SetFocus(this);
    }

    public int ShowModal()
    {
        if (Manager == null)
        {
            Visible = true;
            return 0;
        }

        return Manager.ShowModal(this);
    }
}
