using System.Runtime.CompilerServices;
using GameSvr.Simulation;

namespace GameSvr.Simulation.Tests;

public sealed class TBaseObjectEcsFacadeTests
{
    [Fact]
    public void FacadeContractsAreValueOnlyAndDefaultHandlesAreInvalid()
    {
        Assert.False(RuntimeHelpers.IsReferenceOrContainsReferences<TBaseObjectEcsHandle>());
        Assert.False(RuntimeHelpers.IsReferenceOrContainsReferences<TBaseObjectEcsSnapshot>());
        Assert.False(TBaseObjectEcsHandle.Invalid.IsValid);
        Assert.True(new TBaseObjectEcsHandle(
            TBaseObjectEcsKind.Player, 1, 7, new EntityId(0, 1)).IsValid);
    }

    [Fact]
    public void OwnershipPolicyPermitsExactlyOneWriteRoutePerAuthorityOwner()
    {
        Assert.True(TBaseObjectEcsFacadePolicy.IsValid(
            TBaseObjectAuthorityOwner.DomainObject, TBaseObjectWriteRoute.DomainApi));
        Assert.True(TBaseObjectEcsFacadePolicy.IsValid(
            TBaseObjectAuthorityOwner.EcsWorld, TBaseObjectWriteRoute.EcsCommandBuffer));
        Assert.False(TBaseObjectEcsFacadePolicy.IsValid(
            TBaseObjectAuthorityOwner.DomainObject, TBaseObjectWriteRoute.EcsCommandBuffer));
        Assert.False(TBaseObjectEcsFacadePolicy.IsValid(
            TBaseObjectAuthorityOwner.EcsWorld, TBaseObjectWriteRoute.DomainApi));
        Assert.False(TBaseObjectEcsFacadePolicy.IsValid(default, default));
        Assert.Throws<InvalidOperationException>(() => TBaseObjectEcsFacadePolicy.EnsureValid(
            TBaseObjectAuthorityOwner.EcsWorld, TBaseObjectWriteRoute.DomainApi));
    }

    [Fact]
    public void PlayerFacadeIsDomainOwnedAndRejectsForeignScopeOrGeneration()
    {
        using var world = new DefaultEcsPlayerProjectionWorld(2);
        var update = new PlayerProjectionUpdate(
            1001,
            new TransformComponent { MapId = 1, X = 10, Y = 20, Direction = 3 },
            default,
            default,
            new PlayerVitalsComponent { Health = 500, MaxHealth = 800, Mana = 200, MaxMana = 300 },
            new PlayerCombatHotComponent { TargetExternalObjectId = 1002 },
            new PlayerRuntimeFlagsComponent { IsDead = 1, IsGhost = 1 });
        Assert.True(world.TryUpsert(update, out _));
        Assert.True(world.TryGetFacadeHandle(1001, out TBaseObjectEcsHandle handle));
        Assert.True(world.TryGetFacadeSnapshot(handle, out TBaseObjectEcsSnapshot snapshot));

        Assert.Equal(TBaseObjectAuthorityOwner.DomainObject, snapshot.AuthorityOwner);
        Assert.Equal(TBaseObjectWriteRoute.DomainApi, snapshot.WriteRoute);
        Assert.Equal(500, snapshot.CurrentHealth);
        Assert.Equal(200, snapshot.CurrentMana);
        Assert.Equal(1002, snapshot.TargetExternalObjectId);
        Assert.Equal(3U, snapshot.StatusFlags);
        Assert.False(world.TryGetFacadeSnapshot(
            handle with { AuthorityScopeId = handle.AuthorityScopeId + 1 }, out _));
        Assert.False(world.TryGetFacadeSnapshot(
            handle with { Entity = new EntityId(handle.Entity.Index, handle.Entity.Generation + 1) }, out _));
    }

    [Fact]
    public void MonsterFacadeRequiresMatchingIdentityAndSingleAuthorityPair()
    {
        using var runner = new MonsterEcsShadowRunner(new DefaultEcsMonsterWorld(2, 2));
        runner.BeginTick();
        Assert.True(runner.Observe(new LegacyMonsterProjection(
            2001, 1, 2, 11, 12, 3, 13, 14, 250, 1000,
            90, 100, 10, 5, 4, 9, 7, 0, 1200, 500, 0, 0, 1, 10, 20, 8, 0)));
        Assert.True(runner.CompleteTick().Matched);
        Assert.True(runner.TryGetFacadeHandle(2001, out TBaseObjectEcsHandle handle));
        Assert.True(runner.TryGetFacadeSnapshot(
            handle,
            TBaseObjectAuthorityOwner.EcsWorld,
            TBaseObjectWriteRoute.EcsCommandBuffer,
            out TBaseObjectEcsSnapshot snapshot));

        Assert.Equal(90, snapshot.CurrentHealth);
        Assert.Equal(11, snapshot.Transform.X);
        Assert.False(runner.TryGetFacadeSnapshot(
            handle,
            TBaseObjectAuthorityOwner.EcsWorld,
            TBaseObjectWriteRoute.DomainApi,
            out _));
        Assert.False(runner.TryGetFacadeSnapshot(handle with { ExternalObjectId = 2002 },
            TBaseObjectAuthorityOwner.EcsWorld, TBaseObjectWriteRoute.EcsCommandBuffer, out _));

        using var replacement = new MonsterEcsShadowRunner(new DefaultEcsMonsterWorld(2, 2));
        replacement.BeginTick();
        Assert.True(replacement.Observe(new LegacyMonsterProjection(
            2001, 1, 2, 11, 12, 3, 13, 14, 250, 1000,
            90, 100, 10, 5, 4, 9, 7, 0, 1200, 500, 0, 0, 1, 10, 20, 8, 0)));
        Assert.True(replacement.CompleteTick().Matched);
        Assert.False(replacement.TryGetFacadeSnapshot(
            handle,
            TBaseObjectAuthorityOwner.EcsWorld,
            TBaseObjectWriteRoute.EcsCommandBuffer,
            out _));
    }
}
