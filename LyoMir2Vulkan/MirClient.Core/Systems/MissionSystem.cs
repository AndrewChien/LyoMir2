namespace MirClient.Core.Systems;

public sealed class MissionSystem
{
    public bool Visible { get; private set; }
    public int MissionClass { get; private set; } = 1;
    public int TopIndex { get; private set; }
    public int SelectedIndex { get; private set; } = -1;
    public int DetailTopIndex { get; private set; }
    public int SelectedMissionId { get; private set; } = -1;
    public string PressedCommand { get; private set; } = string.Empty;

    public void Open(int missionClass)
    {
        Visible = true;
        MissionClass = Math.Clamp(missionClass, 1, 4);
        ResetPageState(autoSelectFirst: false);
    }

    public void Close()
    {
        Visible = false;
        ResetPageState(autoSelectFirst: false);
    }

    public void Toggle()
    {
        if (Visible)
        {
            Close();
            return;
        }

        Open(MissionClass);
    }

    public void SetClass(int missionClass)
    {
        MissionClass = Math.Clamp(missionClass, 1, 4);
        ResetPageState(autoSelectFirst: false);
    }

    public void Navigate(MissionNavigation navigation, int missionCount, int pageSize)
    {
        missionCount = Math.Max(0, missionCount);
        if (missionCount <= 0)
        {
            SelectedIndex = -1;
            SelectedMissionId = -1;
            TopIndex = 0;
            DetailTopIndex = 0;
            return;
        }

        if (SelectedIndex < 0)
            SelectedIndex = 0;

        pageSize = Math.Max(1, pageSize);

        switch (navigation)
        {
            case MissionNavigation.Up:
                SelectedIndex = Math.Max(0, SelectedIndex - 1);
                SelectedMissionId = -1;
                DetailTopIndex = 0;
                break;
            case MissionNavigation.Down:
                SelectedIndex = Math.Min(missionCount - 1, SelectedIndex + 1);
                SelectedMissionId = -1;
                DetailTopIndex = 0;
                break;
            case MissionNavigation.PageUp:
                SelectedIndex = Math.Max(0, SelectedIndex - pageSize);
                TopIndex = Math.Max(0, TopIndex - pageSize);
                SelectedMissionId = -1;
                DetailTopIndex = 0;
                break;
            case MissionNavigation.PageDown:
                SelectedIndex = Math.Min(missionCount - 1, SelectedIndex + pageSize);
                TopIndex = Math.Max(0, TopIndex + pageSize);
                SelectedMissionId = -1;
                DetailTopIndex = 0;
                break;
            case MissionNavigation.Home:
                SelectedIndex = 0;
                TopIndex = 0;
                SelectedMissionId = -1;
                DetailTopIndex = 0;
                break;
            case MissionNavigation.End:
                SelectedIndex = missionCount - 1;
                TopIndex = Math.Max(0, missionCount - 1);
                SelectedMissionId = -1;
                DetailTopIndex = 0;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(navigation), navigation, null);
        }
    }

    public void EnsureListWindow(int total, int listLines)
    {
        MissionClass = Math.Clamp(MissionClass, 1, 4);
        listLines = Math.Max(1, listLines);

        if (total <= 0)
        {
            SelectedIndex = -1;
            SelectedMissionId = -1;
            TopIndex = 0;
            DetailTopIndex = 0;
            return;
        }

        if (SelectedIndex >= 0)
            SelectedIndex = Math.Clamp(SelectedIndex, 0, total - 1);

        int maxTop = Math.Max(0, total - listLines);
        TopIndex = Math.Clamp(TopIndex, 0, maxTop);

        if (SelectedIndex >= 0)
        {
            if (SelectedIndex < TopIndex)
                TopIndex = SelectedIndex;
            else if (SelectedIndex >= TopIndex + listLines)
                TopIndex = SelectedIndex - listLines + 1;
        }

        TopIndex = Math.Clamp(TopIndex, 0, maxTop);
    }

    public void EnsureLegacySelection(IReadOnlyList<int> missionIds, int listLines)
    {
        ArgumentNullException.ThrowIfNull(missionIds);

        EnsureListWindow(missionIds.Count, listLines);

        if (missionIds.Count <= 0)
            return;

        if (SelectedMissionId >= 0)
        {
            for (int i = 0; i < missionIds.Count; i++)
            {
                if (missionIds[i] != SelectedMissionId)
                    continue;

                SelectedIndex = i;
                return;
            }
        }

        if (SelectedIndex >= 0 && SelectedIndex < missionIds.Count)
        {
            SelectedMissionId = missionIds[SelectedIndex];
            return;
        }

        if (missionIds.Count == 1)
        {
            SelectedIndex = 0;
            SelectedMissionId = missionIds[0];
        }
        else
        {
            SelectedIndex = -1;
            SelectedMissionId = -1;
            DetailTopIndex = 0;
        }
    }

    public void PressMissionTitle(int missionId, int missionIndex)
    {
        SelectedMissionId = missionId;
        SelectedIndex = Math.Max(0, missionIndex);
        PressedCommand = string.Empty;
    }

    public void SelectMission(int missionId, int missionIndex)
    {
        PressMissionTitle(missionId, missionIndex);
    }

    public bool CanClick(long nowMs, long blockedUntilMs) => nowMs >= blockedUntilMs;

    public long BlockClicksUntil(long nowMs) => nowMs + LegacyMissionWindowRules.ClickThrottleMs;

    public void ScrollTitlesUp()
    {
        if (TopIndex > 0)
            TopIndex--;
    }

    public void ScrollTitlesDown(int total, int visibleLines)
    {
        total = Math.Max(0, total);
        visibleLines = Math.Max(1, visibleLines);

        if (TopIndex + total <= visibleLines)
            return;

        TopIndex = Math.Min(TopIndex + 1, Math.Max(0, total - visibleLines));
    }

    public void ScrollDetailsUp()
    {
        if (DetailTopIndex > 0)
            DetailTopIndex--;
    }

    public void ScrollDetailsDown(int detailLineCount, int visibleLines)
    {
        detailLineCount = Math.Max(0, detailLineCount);
        visibleLines = Math.Max(1, visibleLines);

        if (detailLineCount > 0 && DetailTopIndex + visibleLines < detailLineCount)
            DetailTopIndex++;
    }

    public void PressCommand(string command) =>
        PressedCommand = command ?? string.Empty;

    public void ReleaseCommand() =>
        PressedCommand = string.Empty;

    private void ResetPageState(bool autoSelectFirst)
    {
        TopIndex = 0;
        DetailTopIndex = 0;
        SelectedIndex = autoSelectFirst ? 0 : -1;
        SelectedMissionId = -1;
        PressedCommand = string.Empty;
    }

    public enum MissionNavigation
    {
        Up = 1,
        Down = 2,
        PageUp = 3,
        PageDown = 4,
        Home = 5,
        End = 6
    }
}
