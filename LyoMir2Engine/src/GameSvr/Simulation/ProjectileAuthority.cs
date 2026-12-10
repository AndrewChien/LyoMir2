using GameSvr.Simulation;
using SystemModule;

namespace GameSvr;

internal enum ProjectileAuthorityMode : byte
{
    Disabled = 0,
    Shadow = 1,
    Authority = 2
}

internal sealed record ProjectileAuthorityOptions(
    ProjectileAuthorityMode Mode,
    int MaxProjectiles,
    int SubmissionCapacity,
    int MaxSpawnsPerStage)
{
    private const int DefaultMaxProjectiles = 65_536;
    private const int DefaultSubmissionCapacity = 16_384;
    private const int DefaultMaxSpawnsPerStage = 16_384;

    public static ProjectileAuthorityOptions Disabled { get; } = new(
        ProjectileAuthorityMode.Disabled,
        DefaultMaxProjectiles,
        DefaultSubmissionCapacity,
        DefaultMaxSpawnsPerStage);

    public static ProjectileAuthorityOptions FromEnvironment()
    {
        string value = Environment.GetEnvironmentVariable("LYOMIR_PROJECTILE_MODE") ?? string.Empty;
        ProjectileAuthorityMode mode = value.Trim().ToUpperInvariant() switch
        {
            "SHADOW" => ProjectileAuthorityMode.Shadow,
            "AUTHORITY" => ProjectileAuthorityMode.Authority,
            _ => ProjectileAuthorityMode.Disabled
        };
        return new ProjectileAuthorityOptions(
            mode,
            ReadBoundedInt("LYOMIR_PROJECTILE_MAX_ENTITIES", DefaultMaxProjectiles, 64, 262_144),
            ReadBoundedInt("LYOMIR_PROJECTILE_SUBMISSION_CAPACITY", DefaultSubmissionCapacity, 64, 262_144),
            ReadBoundedInt("LYOMIR_PROJECTILE_MAX_SPAWNS_PER_STAGE", DefaultMaxSpawnsPerStage, 64, 262_144));
    }

    private static int ReadBoundedInt(string name, int fallback, int minimum, int maximum)
    {
        string value = Environment.GetEnvironmentVariable(name);
        return int.TryParse(value, out int parsed) && parsed >= minimum && parsed <= maximum
            ? parsed
            : fallback;
    }
}

internal readonly record struct ProjectileAuthorityMetrics(
    long Submitted,
    long Spawned,
    long Moved,
    long Expired,
    long AuthorityApplied,
    long ShadowProjected,
    long CapacityFallbacks,
    long IdentityRejections,
    long OutputTruncations,
    int Pending,
    int Alive,
    bool Degraded,
    ulong StateHash);

internal sealed partial class VisibilityGridShadowHost
{
    private ProjectileAuthorityOptions _projectileOptions = ProjectileAuthorityOptions.Disabled;
    private DefaultEcsProjectileWorld _projectileWorld;
    private ProjectileSpawn[] _projectileSubmissions;
    private ProjectileImpact[] _projectileImpacts;
    private int _projectileSubmissionHead;
    private int _projectileSubmissionTail;
    private int _projectileSubmissionCount;
    private uint _nextProjectileSequence;
    private bool _projectileAuthorityDegraded;
    private long _projectilesSubmitted;
    private long _projectilesSpawned;
    private long _projectilesMoved;
    private long _projectilesExpired;
    private long _projectileAuthorityApplied;
    private long _projectileShadowProjected;
    private long _projectileCapacityFallbacks;
    private long _projectileIdentityRejections;
    private long _projectileOutputTruncations;
    private ulong _projectileStateHash;

    internal ProjectileAuthorityMetrics ProjectileMetrics => new(
        Interlocked.Read(ref _projectilesSubmitted),
        Interlocked.Read(ref _projectilesSpawned),
        Interlocked.Read(ref _projectilesMoved),
        Interlocked.Read(ref _projectilesExpired),
        Interlocked.Read(ref _projectileAuthorityApplied),
        Interlocked.Read(ref _projectileShadowProjected),
        Interlocked.Read(ref _projectileCapacityFallbacks),
        Interlocked.Read(ref _projectileIdentityRejections),
        Interlocked.Read(ref _projectileOutputTruncations),
        _projectileSubmissionCount,
        _projectileWorld?.AliveCount ?? 0,
        _projectileAuthorityDegraded,
        _projectileStateHash);

    private void InitializeProjectileAuthority(ProjectileAuthorityOptions options)
    {
        _projectileOptions = options;
        if (options.Mode == ProjectileAuthorityMode.Disabled) return;
        _projectileWorld = new DefaultEcsProjectileWorld(options.MaxProjectiles);
        _projectileSubmissions = new ProjectileSpawn[options.SubmissionCapacity];
        _projectileImpacts = new ProjectileImpact[options.MaxProjectiles];
    }

    private bool TrySubmitProjectileLocked(
        TBaseObject receiver,
        TBaseObject caster,
        int power,
        int packedTarget,
        int range,
        int targetObjectId,
        int scriptMagicId,
        int delayMilliseconds)
    {
        if (_projectileOptions.Mode == ProjectileAuthorityMode.Disabled || _projectileWorld == null)
        {
            return false;
        }
        bool authority = _projectileOptions.Mode == ProjectileAuthorityMode.Authority;
        if (_projectileAuthorityDegraded || receiver == null || caster == null ||
            !ReferenceEquals(receiver, caster) || caster.ObjectId <= 0 || targetObjectId <= 0 ||
            delayMilliseconds <= 0 || range < 0 || power < 0)
        {
            Interlocked.Increment(ref _projectileIdentityRejections);
            GameServerMetrics.RecordProjectileSubmission(false);
            return false;
        }

        TBaseObject target = M2Share.ObjectManager?.Get(targetObjectId);
        if (target == null || target.ObjectId != targetObjectId ||
            !_handles.TryGetValue(caster, out EntityId casterEntity) || !_registry.IsAlive(casterEntity) ||
            !_handles.TryGetValue(target, out EntityId targetEntity) || !_registry.IsAlive(targetEntity) ||
            !_grid.TryGetEntity(casterEntity, out SpatialEntry casterSpatial))
        {
            Interlocked.Increment(ref _projectileIdentityRejections);
            GameServerMetrics.RecordProjectileSubmission(false);
            return false;
        }

        if (_projectileSubmissionCount >= _projectileSubmissions.Length ||
            _projectileWorld.AliveCount + _projectileSubmissionCount >= _projectileOptions.MaxProjectiles)
        {
            Interlocked.Increment(ref _projectileCapacityFallbacks);
            if (authority) _projectileAuthorityDegraded = true;
            GameServerMetrics.RecordProjectileSubmission(false);
            return false;
        }

        int now = HUtil32.GetTickCount();
        uint sequence = NextProjectileSequence();
        _projectileSubmissions[_projectileSubmissionTail] = new ProjectileSpawn(
            sequence,
            casterEntity,
            caster.ObjectId,
            targetEntity,
            targetObjectId,
            casterSpatial.MapId,
            caster.m_nCurrX,
            caster.m_nCurrY,
            HUtil32.LoWord(packedTarget),
            HUtil32.HiWord(packedTarget),
            now,
            unchecked(now + delayMilliseconds),
            delayMilliseconds,
            range,
            power,
            scriptMagicId,
            caster is TPlayObject ? ProjectileExecutionPhase.Human : ProjectileExecutionPhase.Monster);
        _projectileSubmissionTail = Next(_projectileSubmissionTail, _projectileSubmissions.Length);
        _projectileSubmissionCount++;
        Interlocked.Increment(ref _projectilesSubmitted);
        GameServerMetrics.RecordProjectileSubmission(true);
        return authority;
    }

    private void AdvanceProjectilesLocked(ProjectileExecutionPhase phase, int currentTick)
    {
        if (_projectileWorld == null) return;
        int spawned = 0;
        while (_projectileSubmissionCount > 0 && spawned < _projectileOptions.MaxSpawnsPerStage)
        {
            ProjectileSpawn spawn = _projectileSubmissions[_projectileSubmissionHead];
            if (!_projectileWorld.TrySpawn(spawn, out _))
            {
                Interlocked.Increment(ref _projectileCapacityFallbacks);
                if (_projectileOptions.Mode == ProjectileAuthorityMode.Authority)
                {
                    _projectileAuthorityDegraded = true;
                }
                break;
            }
            _projectileSubmissions[_projectileSubmissionHead] = default;
            _projectileSubmissionHead = Next(_projectileSubmissionHead, _projectileSubmissions.Length);
            _projectileSubmissionCount--;
            spawned++;
        }
        Interlocked.Add(ref _projectilesSpawned, spawned);

        ProjectileAdvanceResult result = _projectileWorld.Advance(phase, currentTick, _projectileImpacts);
        Interlocked.Add(ref _projectilesMoved, result.Moved);
        Interlocked.Add(ref _projectilesExpired, result.Expired);
        if (result.OutputTruncated) Interlocked.Increment(ref _projectileOutputTruncations);
        int authorityApplied = 0;
        int shadowProjected = 0;
        for (var index = 0; index < result.Expired; index++)
        {
            ref readonly ProjectileImpact impact = ref _projectileImpacts[index];
            if (_projectileOptions.Mode == ProjectileAuthorityMode.Shadow)
            {
                Interlocked.Increment(ref _projectileShadowProjected);
                shadowProjected++;
                continue;
            }
            if (!TryResolveProjectileActor(impact.Caster, impact.CasterObjectId, out TBaseObject caster) ||
                !TryResolveProjectileActor(impact.Target, impact.TargetObjectId, out TBaseObject target))
            {
                Interlocked.Increment(ref _projectileIdentityRejections);
                continue;
            }
            caster.ApplyDelayedMagicProjectileImpact(
                target,
                impact.Power,
                impact.TargetX,
                impact.TargetY,
                impact.Range,
                impact.ScriptMagicId);
            Interlocked.Increment(ref _projectileAuthorityApplied);
            authorityApplied++;
        }
        _projectileImpacts.AsSpan(0, result.Expired).Clear();
        _projectileStateHash = _projectileWorld.ComputeStateHash();
        GameServerMetrics.RecordProjectileAdvance(
            result,
            authorityApplied,
            shadowProjected,
            _projectileWorld.AliveCount,
            _projectileSubmissionCount);
    }

    private bool TryResolveProjectileActor(EntityId entity, int objectId, out TBaseObject actor)
    {
        if (_registry.IsAlive(entity) && TryResolve(entity, out object value) &&
            value is TBaseObject resolved && resolved.ObjectId == objectId)
        {
            actor = resolved;
            return true;
        }
        actor = null;
        return false;
    }

    private void DisposeProjectileAuthorityLocked()
    {
        ProjectileAuthorityBridge.Uninstall(this);
        _projectileWorld?.Dispose();
        _projectileWorld = null;
        _projectileSubmissions = null;
        _projectileImpacts = null;
        _projectileSubmissionHead = 0;
        _projectileSubmissionTail = 0;
        _projectileSubmissionCount = 0;
        _projectileStateHash = 0;
    }

    private uint NextProjectileSequence()
    {
        _nextProjectileSequence++;
        if (_nextProjectileSequence == 0) _nextProjectileSequence = 1;
        return _nextProjectileSequence;
    }

    private static int Next(int index, int length) => ++index == length ? 0 : index;
}

internal static class ProjectileAuthorityBridge
{
    private static VisibilityGridShadowHost _host;

    public static void Install(VisibilityGridShadowHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        Volatile.Write(ref _host, host);
    }

    public static void Uninstall(VisibilityGridShadowHost host) =>
        Interlocked.CompareExchange(ref _host, null, host);

    public static bool TrySubmit(
        TBaseObject receiver,
        TBaseObject caster,
        int power,
        int packedTarget,
        int range,
        int targetObjectId,
        int scriptMagicId,
        int delayMilliseconds) =>
        Volatile.Read(ref _host)?.TrySubmitDelayedMagicProjectile(
            receiver,
            caster,
            power,
            packedTarget,
            range,
            targetObjectId,
            scriptMagicId,
            delayMilliseconds) == true;
}
