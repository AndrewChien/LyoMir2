namespace GameSvr.Simulation;

public enum TBaseObjectEcsKind : byte
{
    Player = 1,
    Monster = 2
}

public enum TBaseObjectAuthorityOwner : byte
{
    DomainObject = 1,
    EcsWorld = 2
}

public enum TBaseObjectWriteRoute : byte
{
    DomainApi = 1,
    EcsCommandBuffer = 2
}

public readonly record struct TBaseObjectEcsHandle(
    TBaseObjectEcsKind Kind,
    long AuthorityScopeId,
    int ExternalObjectId,
    EntityId Entity)
{
    public static TBaseObjectEcsHandle Invalid => default;

    public bool IsValid =>
        Kind is TBaseObjectEcsKind.Player or TBaseObjectEcsKind.Monster &&
        AuthorityScopeId != 0 &&
        ExternalObjectId > 0 &&
        Entity.IsValid;
}

public readonly record struct TBaseObjectEcsSnapshot(
    TBaseObjectEcsHandle Handle,
    TBaseObjectAuthorityOwner AuthorityOwner,
    TBaseObjectWriteRoute WriteRoute,
    TransformComponent Transform,
    int CurrentHealth,
    int MaximumHealth,
    int CurrentMana,
    int MaximumMana,
    int TargetExternalObjectId,
    uint StatusFlags);

/// <summary>
/// Executable ownership contract for legacy object facades. No valid pair permits two write authorities.
/// </summary>
public static class TBaseObjectEcsFacadePolicy
{
    public static bool IsValid(TBaseObjectAuthorityOwner authorityOwner, TBaseObjectWriteRoute writeRoute) =>
        (authorityOwner == TBaseObjectAuthorityOwner.DomainObject &&
         writeRoute == TBaseObjectWriteRoute.DomainApi) ||
        (authorityOwner == TBaseObjectAuthorityOwner.EcsWorld &&
         writeRoute == TBaseObjectWriteRoute.EcsCommandBuffer);

    public static void EnsureValid(
        TBaseObjectAuthorityOwner authorityOwner,
        TBaseObjectWriteRoute writeRoute)
    {
        if (!IsValid(authorityOwner, writeRoute))
        {
            throw new InvalidOperationException(
                $"Invalid TBaseObject facade ownership: authority={authorityOwner}, writeRoute={writeRoute}.");
        }
    }
}

internal static class EcsAuthorityScopeId
{
    private static long s_lastScopeId;

    public static long Allocate()
    {
        long scopeId = Interlocked.Increment(ref s_lastScopeId);
        return scopeId != 0 ? scopeId : Interlocked.Increment(ref s_lastScopeId);
    }
}
