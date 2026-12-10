using GameSvr.Simulation;

namespace GameSvr;

public partial class UserEngine
{
    private readonly PlayerEcsProjectionOptions _playerEcsProjectionOptions = PlayerEcsProjectionOptions.FromEnvironment();
    private PlayerEcsProjectionHost _playerEcsProjectionHost;

    internal PlayerEcsProjectionMode PlayerEcsProjectionMode => _playerEcsProjectionOptions.Mode;

    internal int PlayerEcsProjectionAliveCount => _playerEcsProjectionHost?.AliveCount ?? 0;

    private void InitializePlayerEcsProjection()
    {
        if (_playerEcsProjectionOptions.Mode == PlayerEcsProjectionMode.Disabled) return;
        _playerEcsProjectionHost = new PlayerEcsProjectionHost(_playerEcsProjectionOptions);
        PlayerEcsProjectionBridge.Install(_playerEcsProjectionHost);
        TBaseObjectEcsFacadeBridge.InstallPlayer(_playerEcsProjectionHost);
    }

    private void ProcessPlayerEcsProjection()
    {
        if (_playerEcsProjectionHost == null) return;
        GameServerMetrics.RecordPlayerEcsProjection(_playerEcsProjectionHost.ProcessTick(m_PlayObjectList));
    }

    internal bool TryGetPlayerProjection(TPlayObject player, out PlayerProjectionSnapshot snapshot)
    {
        if (_playerEcsProjectionHost != null)
        {
            return _playerEcsProjectionHost.TryGetSnapshot(player, out snapshot);
        }

        snapshot = default;
        return false;
    }

    internal bool TryGetPlayerProjectionHandle(TPlayObject player, out PlayerProjectionHandle handle)
    {
        if (_playerEcsProjectionHost != null)
        {
            return _playerEcsProjectionHost.TryGetHandle(player, out handle);
        }

        handle = PlayerProjectionHandle.Invalid;
        return false;
    }

    internal bool TryGetPlayerProjection(PlayerProjectionHandle handle, out PlayerProjectionSnapshot snapshot)
    {
        if (_playerEcsProjectionHost != null)
        {
            return _playerEcsProjectionHost.TryGetSnapshot(handle, out snapshot);
        }

        snapshot = default;
        return false;
    }

    private void DisposePlayerEcsProjection()
    {
        _playerEcsProjectionHost?.Dispose();
        _playerEcsProjectionHost = null;
    }
}
