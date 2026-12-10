using GameSvr.Simulation;
using SystemModule;

namespace GameSvr;

internal enum PlayerEcsProjectionMode : byte
{
    Disabled = 0,
    Shadow = 1,
    Projection = 2
}

internal sealed record PlayerEcsProjectionOptions(PlayerEcsProjectionMode Mode, int MaxPlayers)
{
    private const int DefaultMaxPlayers = 4096;

    public static PlayerEcsProjectionOptions FromEnvironment()
    {
        string value = Environment.GetEnvironmentVariable("LYOMIR_PLAYER_ECS_PROJECTION_MODE") ?? string.Empty;
        PlayerEcsProjectionMode mode = value.Trim().ToUpperInvariant() switch
        {
            "SHADOW" => PlayerEcsProjectionMode.Shadow,
            "PROJECTION" => PlayerEcsProjectionMode.Projection,
            _ => PlayerEcsProjectionMode.Disabled
        };
        return new PlayerEcsProjectionOptions(
            mode,
            ReadBoundedInt("LYOMIR_PLAYER_ECS_MAX_PLAYERS", DefaultMaxPlayers, 16, 65_536));
    }

    private static int ReadBoundedInt(string name, int fallback, int minimum, int maximum)
    {
        string value = Environment.GetEnvironmentVariable(name);
        return int.TryParse(value, out int parsed) && parsed >= minimum && parsed <= maximum
            ? parsed
            : fallback;
    }
}

internal readonly record struct PlayerEcsProjectionTickResult(
    int Observed,
    int Upserted,
    int Removed,
    int Rejected,
    int Mismatches,
    int Alive);

/// <summary>
/// Projects player hot state into ECS once per world tick. TPlayObject remains the only authoritative owner.
/// </summary>
internal sealed class PlayerEcsProjectionHost : IDisposable
{
    private readonly PlayerEcsProjectionOptions _options;
    private readonly DefaultEcsPlayerProjectionWorld _world;
    private readonly Dictionary<Envirnoment, int> _mapIds;
    private readonly Dictionary<int, int> _lastSeenTick;
    private readonly int[] _staleObjectIds;
    private int _nextMapId = 1;
    private int _tick;
    private bool _disposed;

    public PlayerEcsProjectionHost(PlayerEcsProjectionOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.Mode == PlayerEcsProjectionMode.Disabled)
        {
            throw new ArgumentException("Disabled player projection does not create a host.", nameof(options));
        }

        _options = options;
        _world = new DefaultEcsPlayerProjectionWorld(options.MaxPlayers);
        _mapIds = new Dictionary<Envirnoment, int>(Math.Min(options.MaxPlayers, 256));
        _lastSeenTick = new Dictionary<int, int>(options.MaxPlayers);
        _staleObjectIds = new int[options.MaxPlayers];
    }

    public PlayerEcsProjectionMode Mode => _options.Mode;

    public int AliveCount => _world.AliveCount;

    public PlayerEcsProjectionTickResult ProcessTick(IList<TPlayObject> players)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(players);
        int tick = NextTick();
        int observed = 0;
        int upserted = 0;
        int rejected = 0;
        int mismatches = 0;

        for (var index = 0; index < players.Count; index++)
        {
            TPlayObject player = players[index];
            if (player == null || player.ObjectId <= 0)
            {
                rejected++;
                continue;
            }

            observed++;
            PlayerProjectionUpdate update = Project(player);
            if (!_world.TryUpsert(update, out EntityId entity))
            {
                rejected++;
                continue;
            }

            _lastSeenTick[player.ObjectId] = tick;
            upserted++;
            if (!_world.TryGetSnapshot(entity, out PlayerProjectionSnapshot snapshot) || !Matches(snapshot, update))
            {
                mismatches++;
            }
        }

        int staleCount = 0;
        foreach (KeyValuePair<int, int> tracked in _lastSeenTick)
        {
            if (tracked.Value != tick)
            {
                _staleObjectIds[staleCount++] = tracked.Key;
            }
        }

        int removed = 0;
        for (var index = 0; index < staleCount; index++)
        {
            int objectId = _staleObjectIds[index];
            if (_world.TryRemove(objectId)) removed++;
            _lastSeenTick.Remove(objectId);
        }

        return new PlayerEcsProjectionTickResult(
            observed,
            upserted,
            removed,
            rejected,
            mismatches,
            _world.AliveCount);
    }

    public bool TryGetSnapshot(TPlayObject player, out PlayerProjectionSnapshot snapshot)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (TryGetHandle(player, out PlayerProjectionHandle handle))
        {
            return _world.TryGetSnapshot(handle, out snapshot);
        }

        snapshot = default;
        return false;
    }

    public bool TryGetHandle(TPlayObject player, out PlayerProjectionHandle handle)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (player != null)
        {
            return _world.TryGetHandle(player.ObjectId, out handle);
        }

        handle = PlayerProjectionHandle.Invalid;
        return false;
    }

    public bool TryGetSnapshot(PlayerProjectionHandle handle, out PlayerProjectionSnapshot snapshot)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return _world.TryGetSnapshot(handle, out snapshot);
    }

    public bool TryGetFacadeHandle(TPlayObject player, out TBaseObjectEcsHandle handle)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (player != null)
        {
            return _world.TryGetFacadeHandle(player.ObjectId, out handle);
        }

        handle = TBaseObjectEcsHandle.Invalid;
        return false;
    }

    public bool TryGetFacadeSnapshot(TBaseObjectEcsHandle handle, out TBaseObjectEcsSnapshot snapshot)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return _world.TryGetFacadeSnapshot(handle, out snapshot);
    }

    public void Dispose()
    {
        if (_disposed) return;
        PlayerEcsProjectionBridge.Uninstall(this);
        TBaseObjectEcsFacadeBridge.UninstallPlayer(this);
        _world.Dispose();
        _disposed = true;
    }

    private PlayerProjectionUpdate Project(TPlayObject player)
    {
        TAbility ability = player.m_WAbil;
        return new PlayerProjectionUpdate(
            player.ObjectId,
            new TransformComponent
            {
                MapId = GetMapId(player.m_PEnvir),
                X = player.m_nCurrX,
                Y = player.m_nCurrY,
                Direction = player.m_btDirection
            },
            new PlayerVisibilityComponent
            {
                ViewRange = player.m_nViewRange,
                VisibleActors = player.m_VisibleActors?.Count ?? 0,
                VisibleItems = player.m_VisibleItems?.Count ?? 0,
                VisibleEvents = player.m_VisibleEvents?.Count ?? 0,
                IsVisibilityActive = player.m_boIsVisibleActive ? (byte)1 : (byte)0
            },
            new PlayerMovementComponent
            {
                DestinationX = player.m_nTargetX,
                DestinationY = player.m_nTargetY,
                WalkSpeed = player.m_nWalkSpeed,
                WalkStep = player.m_nWalkStep,
                WalkCount = player.m_nWalkCount,
                LastWalkTick = player.m_dwWalkTick
            },
            new PlayerVitalsComponent
            {
                Health = ability?.HP ?? 0,
                MaxHealth = ability?.MaxHP ?? 0,
                Mana = ability?.MP ?? 0,
                MaxMana = ability?.MaxMP ?? 0
            },
            new PlayerCombatHotComponent
            {
                Attack = ability?.DC ?? 0,
                Magic = ability?.MC ?? 0,
                Taoism = ability?.SC ?? 0,
                Defense = ability?.AC ?? 0,
                MagicDefense = ability?.MAC ?? 0,
                TargetExternalObjectId = player.m_TargetCret?.ObjectId ?? 0,
                LastAttackTick = player.m_dwHitTick,
                NextAttackDelay = player.m_nNextHitTime,
                AttackSpeed = player.GetCurrentAttackSpeedValue(),
                Accuracy = player.m_btHitPoint,
                Agility = player.m_btSpeedPoint
            },
            new PlayerRuntimeFlagsComponent
            {
                IsDead = player.m_boDeath ? (byte)1 : (byte)0,
                IsGhost = player.m_boGhost ? (byte)1 : (byte)0
            });
    }

    private int GetMapId(Envirnoment environment)
    {
        if (environment == null) return 0;
        if (_mapIds.TryGetValue(environment, out int mapId)) return mapId;
        mapId = _nextMapId++;
        _mapIds.Add(environment, mapId);
        return mapId;
    }

    private int NextTick()
    {
        _tick++;
        if (_tick != 0) return _tick;
        _lastSeenTick.Clear();
        _tick = 1;
        return _tick;
    }

    private static bool Matches(in PlayerProjectionSnapshot snapshot, in PlayerProjectionUpdate update) =>
        snapshot.Identity.ExternalObjectId == update.ExternalObjectId &&
        snapshot.Transform.MapId == update.Transform.MapId &&
        snapshot.Transform.X == update.Transform.X &&
        snapshot.Transform.Y == update.Transform.Y &&
        snapshot.Transform.Direction == update.Transform.Direction &&
        snapshot.Visibility == update.Visibility &&
        snapshot.Movement == update.Movement &&
        snapshot.Vitals == update.Vitals &&
        snapshot.Combat == update.Combat &&
        snapshot.RuntimeFlags == update.RuntimeFlags;
}

internal static class PlayerEcsProjectionBridge
{
    private static PlayerEcsProjectionHost _host;

    public static void Install(PlayerEcsProjectionHost host) => Volatile.Write(ref _host, host);

    public static void Uninstall(PlayerEcsProjectionHost host) =>
        Interlocked.CompareExchange(ref _host, null, host);

    public static bool TryGetSnapshot(TPlayObject player, out PlayerProjectionSnapshot snapshot)
    {
        PlayerEcsProjectionHost host = Volatile.Read(ref _host);
        if (host != null) return host.TryGetSnapshot(player, out snapshot);
        snapshot = default;
        return false;
    }

    public static bool TryGetHandle(TPlayObject player, out PlayerProjectionHandle handle)
    {
        PlayerEcsProjectionHost host = Volatile.Read(ref _host);
        if (host != null) return host.TryGetHandle(player, out handle);
        handle = PlayerProjectionHandle.Invalid;
        return false;
    }

    public static bool TryGetSnapshot(PlayerProjectionHandle handle, out PlayerProjectionSnapshot snapshot)
    {
        PlayerEcsProjectionHost host = Volatile.Read(ref _host);
        if (host != null) return host.TryGetSnapshot(handle, out snapshot);
        snapshot = default;
        return false;
    }
}
