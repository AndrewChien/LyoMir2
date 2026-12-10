using GameSvr.Simulation;

namespace GameSvr;

public partial class UserEngine
{
    private readonly HighVolumeEcsRolloutOptions _worldObjectEcsRollout = HighVolumeEcsRolloutOptions.FromEnvironment();
    private WorldObjectEcsShadowHost _worldObjectEcsShadowHost;

    public MonsterEcsRolloutMode WorldObjectEcsMode => _worldObjectEcsRollout.Mode;

    public MonsterEcsRolloutMode EffectiveWorldObjectEcsMode =>
        _worldObjectEcsRollout.Mode == MonsterEcsRolloutMode.Authority &&
        _worldObjectEcsShadowHost?.IsAuthorityActive == false
            ? MonsterEcsRolloutMode.Shadow
            : _worldObjectEcsRollout.Mode;

    public HighVolumeEcsShadowMetrics WorldObjectEcsShadowMetrics => _worldObjectEcsShadowHost?.Metrics ?? default;

    public long WorldObjectEcsHydratedObjects => _worldObjectEcsShadowHost?.HydratedObjects ?? 0;

    public long WorldObjectEcsAuthorityFallbacks => _worldObjectEcsShadowHost?.AuthorityFallbacks ?? 0;

    public string WorldObjectEcsAuthorityFallbackReason =>
        _worldObjectEcsShadowHost?.AuthorityFallbackReason ?? string.Empty;

    private void InitializeWorldObjectEcsShadow()
    {
        if (_worldObjectEcsRollout.Mode == MonsterEcsRolloutMode.Disabled) return;
        _worldObjectEcsShadowHost = new WorldObjectEcsShadowHost(_worldObjectEcsRollout);
        WorldObjectEcsShadowBridge.Install(_worldObjectEcsShadowHost);
    }

    private void BeginWorldObjectEcsAuthority()
    {
        if (_worldObjectEcsRollout.Mode != MonsterEcsRolloutMode.Authority) return;
        _worldObjectEcsShadowHost?.BeginAuthorityTick();
    }

    private void ProcessWorldObjectEcsShadow()
    {
        if (_worldObjectEcsShadowHost == null ||
            (_worldObjectEcsRollout.Mode == MonsterEcsRolloutMode.Authority &&
             _worldObjectEcsShadowHost.IsAuthorityActive))
        {
            return;
        }
        GameServerMetrics.RecordWorldObjectEcsShadow(_worldObjectEcsShadowHost.ProcessTick());
    }

    private void CompleteWorldObjectEcsAuthority()
    {
        if (_worldObjectEcsRollout.Mode != MonsterEcsRolloutMode.Authority ||
            _worldObjectEcsShadowHost?.IsAuthorityActive != true)
        {
            return;
        }
        GameServerMetrics.RecordWorldObjectEcsShadow(_worldObjectEcsShadowHost.ProcessTick());
    }

    private void DisposeWorldObjectEcsShadow()
    {
        _worldObjectEcsShadowHost?.Dispose();
        _worldObjectEcsShadowHost = null;
    }
}
