namespace GameSvr;

public partial class UserEngine
{
    private readonly BuffSchedulerOptions _buffSchedulerOptions = BuffSchedulerOptions.FromEnvironment();
    private CompactBuffSchedulerHost _buffSchedulerHost;

    internal BuffSchedulerRolloutMode EffectiveBuffSchedulerMode =>
        _buffSchedulerHost?.EffectiveMode ?? BuffSchedulerRolloutMode.Disabled;

    internal BuffSchedulerMetrics CurrentBuffSchedulerMetrics =>
        _buffSchedulerHost?.Metrics ?? default;

    private void InitializeBuffScheduler()
    {
        if (_buffSchedulerOptions.Mode == BuffSchedulerRolloutMode.Disabled) return;
        _buffSchedulerHost = new CompactBuffSchedulerHost(_buffSchedulerOptions);
        BuffSchedulerBridge.Install(_buffSchedulerHost);
    }

    private void AdvanceBuffScheduler()
    {
        if (_buffSchedulerHost == null) return;
        _buffSchedulerHost.Advance(WorldTickSnapshotContext.Current.TickCount);
        GameServerMetrics.PublishBuffScheduler(_buffSchedulerHost.Metrics);
    }

    private void CompleteBuffSchedulerAuthority()
    {
        if (_buffSchedulerHost == null) return;
        _buffSchedulerHost.CompleteAuthorityTick(WorldTickSnapshotContext.Current.TickCount);
    }

    private void DisposeBuffScheduler()
    {
        CompactBuffSchedulerHost host = _buffSchedulerHost;
        _buffSchedulerHost = null;
        if (host == null) return;
        BuffSchedulerBridge.Uninstall(host);
        host.Dispose();
    }
}
