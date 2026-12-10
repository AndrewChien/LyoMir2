using GameSvr.Simulation;

namespace GameSvr;

internal static class TBaseObjectEcsFacadeBridge
{
    private static PlayerEcsProjectionHost _playerHost;
    private static MonsterEcsShadowHost _monsterHost;

    public static void InstallPlayer(PlayerEcsProjectionHost host) => Volatile.Write(ref _playerHost, host);

    public static void UninstallPlayer(PlayerEcsProjectionHost host) =>
        Interlocked.CompareExchange(ref _playerHost, null, host);

    public static void InstallMonster(MonsterEcsShadowHost host) => Volatile.Write(ref _monsterHost, host);

    public static void UninstallMonster(MonsterEcsShadowHost host) =>
        Interlocked.CompareExchange(ref _monsterHost, null, host);

    public static bool TryGetHandle(TBaseObject actor, out TBaseObjectEcsHandle handle)
    {
        if (actor is TPlayObject player)
        {
            PlayerEcsProjectionHost host = Volatile.Read(ref _playerHost);
            if (host != null) return host.TryGetFacadeHandle(player, out handle);
        }
        else if (actor is AnimalObject monster)
        {
            MonsterEcsShadowHost host = Volatile.Read(ref _monsterHost);
            if (host != null) return host.TryGetFacadeHandle(monster, out handle);
        }

        handle = TBaseObjectEcsHandle.Invalid;
        return false;
    }

    public static bool TryGetSnapshot(TBaseObjectEcsHandle handle, out TBaseObjectEcsSnapshot snapshot)
    {
        if (handle.Kind == TBaseObjectEcsKind.Player)
        {
            PlayerEcsProjectionHost host = Volatile.Read(ref _playerHost);
            if (host != null) return host.TryGetFacadeSnapshot(handle, out snapshot);
        }
        else if (handle.Kind == TBaseObjectEcsKind.Monster)
        {
            MonsterEcsShadowHost host = Volatile.Read(ref _monsterHost);
            if (host != null) return host.TryGetFacadeSnapshot(handle, out snapshot);
        }

        snapshot = default;
        return false;
    }
}
