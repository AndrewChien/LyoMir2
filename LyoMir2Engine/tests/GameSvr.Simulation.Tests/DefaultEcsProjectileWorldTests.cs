using System.Runtime.CompilerServices;

namespace GameSvr.Simulation.Tests;

public sealed class DefaultEcsProjectileWorldTests
{
    [Fact]
    public void ProjectileMovesExpiresInSequenceAndInvalidatesGeneration()
    {
        using var world = new DefaultEcsProjectileWorld(4);
        var caster = new EntityId(7, 2);
        var target = new EntityId(9, 3);
        Assert.True(world.TrySpawn(CreateSpawn(2, caster, target, 100, 200), out EntityId second));
        Assert.True(world.TrySpawn(CreateSpawn(1, caster, target, 100, 200), out EntityId first));
        Span<ProjectileImpact> impacts = stackalloc ProjectileImpact[4];

        ProjectileAdvanceResult moving = world.Advance(ProjectileExecutionPhase.Human, 150, impacts);

        Assert.Equal(2, moving.Scanned);
        Assert.Equal(2, moving.Moved);
        Assert.Equal(0, moving.Expired);
        Assert.True(world.TryGetSnapshot(first, out ProjectileSnapshot snapshot));
        Assert.Equal(5, snapshot.Transform.X);
        Assert.Equal(10, snapshot.Transform.Y);
        Assert.Equal(7, snapshot.Projectile.ScriptMagicId);
        Assert.True(world.SpatialIndex.TryGet(first, out SpatialEntry spatial));
        Assert.Equal(SpatialLayer.Projectile, spatial.Layer);
        Assert.Equal(5, spatial.X);

        ProjectileAdvanceResult expired = world.Advance(ProjectileExecutionPhase.Human, 200, impacts);

        Assert.Equal(2, expired.Expired);
        Assert.Equal((uint)1, impacts[0].Sequence);
        Assert.Equal((uint)2, impacts[1].Sequence);
        Assert.Equal(0, world.AliveCount);
        Assert.False(world.TryGetSnapshot(first, out _));
        Assert.False(world.TryGetSnapshot(second, out _));
        Assert.True(world.TrySpawn(CreateSpawn(3, caster, target, 200, 300), out EntityId replacement));
        Assert.NotEqual(first, replacement);
        Assert.False(world.TryGetSnapshot(first, out _));
    }

    [Fact]
    public void CapacityPhaseAndOutputBoundsAreHard()
    {
        using var world = new DefaultEcsProjectileWorld(2);
        var caster = new EntityId(1, 1);
        var target = new EntityId(2, 1);
        ProjectileSpawn human = CreateSpawn(1, caster, target, 100, 120);
        ProjectileSpawn monster = CreateSpawn(2, caster, target, 100, 120) with
        {
            Phase = ProjectileExecutionPhase.Monster
        };
        Assert.True(world.TrySpawn(human, out _));
        Assert.True(world.TrySpawn(monster, out _));
        Assert.False(world.TrySpawn(CreateSpawn(3, caster, target, 100, 120), out _));
        Span<ProjectileImpact> impacts = stackalloc ProjectileImpact[1];

        ProjectileAdvanceResult humanResult = world.Advance(ProjectileExecutionPhase.Human, 120, impacts);
        Assert.Equal(1, humanResult.Expired);
        Assert.False(humanResult.OutputTruncated);
        Assert.Equal(1, world.AliveCount);

        ProjectileAdvanceResult monsterResult = world.Advance(ProjectileExecutionPhase.Monster, 120, Span<ProjectileImpact>.Empty);
        Assert.Equal(0, monsterResult.Expired);
        Assert.True(monsterResult.OutputTruncated);
        Assert.Equal(1, world.AliveCount);
    }

    [Fact]
    public void WarmAdvanceAndHashAllocateZeroBytes()
    {
        using var world = new DefaultEcsProjectileWorld(8);
        Assert.True(world.TrySpawn(
            CreateSpawn(1, new EntityId(1, 1), new EntityId(2, 1), 100, 1_000_000), out _));
        Span<ProjectileImpact> impacts = stackalloc ProjectileImpact[8];
        for (var index = 0; index < 64; index++)
        {
            world.Advance(ProjectileExecutionPhase.Human, 100 + index, impacts);
            world.ComputeStateHash();
        }

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < 10_000; index++)
        {
            world.Advance(ProjectileExecutionPhase.Human, 200 + index, impacts);
            world.ComputeStateHash();
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0, allocated);
        Assert.False(RuntimeHelpers.IsReferenceOrContainsReferences<ProjectileComponent>());
    }

    [Fact]
    public void IdenticalSpawnAndAdvanceSequenceProducesIdenticalHashesAndImpacts()
    {
        using var first = new DefaultEcsProjectileWorld(8);
        using var second = new DefaultEcsProjectileWorld(8);
        var caster = new EntityId(1, 1);
        var target = new EntityId(2, 1);
        for (uint sequence = 1; sequence <= 4; sequence++)
        {
            ProjectileSpawn spawn = CreateSpawn(sequence, caster, target, 100, 200 + (int)sequence * 20);
            Assert.True(first.TrySpawn(spawn, out _));
            Assert.True(second.TrySpawn(spawn, out _));
        }
        Span<ProjectileImpact> firstImpacts = stackalloc ProjectileImpact[8];
        Span<ProjectileImpact> secondImpacts = stackalloc ProjectileImpact[8];

        for (int tick = 100; tick <= 300; tick += 20)
        {
            ProjectileAdvanceResult firstResult = first.Advance(ProjectileExecutionPhase.Human, tick, firstImpacts);
            ProjectileAdvanceResult secondResult = second.Advance(ProjectileExecutionPhase.Human, tick, secondImpacts);
            Assert.Equal(firstResult, secondResult);
            Assert.Equal(first.ComputeStateHash(), second.ComputeStateHash());
            Assert.True(firstImpacts[..firstResult.Expired].SequenceEqual(secondImpacts[..secondResult.Expired]));
        }
    }

    [Fact]
    public void ChunkedSoaStaysPackedAcrossChunkBoundaryAndGenerationReuse()
    {
        using var world = new DefaultEcsProjectileWorld(513);
        var caster = new EntityId(1, 1);
        var target = new EntityId(2, 1);
        EntityId first = default;
        EntityId last = default;
        for (uint sequence = 1; sequence <= 513; sequence++)
        {
            int dueTick = sequence == 1 ? 101 : 1_000;
            Assert.True(world.TrySpawn(CreateSpawn(sequence, caster, target, 100, dueTick), out EntityId entity));
            if (sequence == 1) first = entity;
            if (sequence == 513) last = entity;
        }

        Assert.Equal(new ChunkedSoaLayout(513, 513, 512, 2, 2, 3, true), world.Layout);
        Span<ProjectileImpact> impacts = stackalloc ProjectileImpact[1];
        ProjectileAdvanceResult result = world.Advance(ProjectileExecutionPhase.Human, 101, impacts);

        Assert.Equal(513, result.Scanned);
        Assert.Equal(1, result.Expired);
        Assert.Equal(first, impacts[0].Projectile);
        Assert.False(world.TryGetSnapshot(first, out _));
        Assert.True(world.TryGetSnapshot(last, out ProjectileSnapshot moved));
        Assert.Equal((uint)513, moved.Identity.Sequence);
        Assert.True(world.SpatialIndex.TryGet(last, out _));
        Assert.Equal(new ChunkedSoaLayout(512, 513, 512, 2, 1, 3, true), world.Layout);

        Assert.True(world.TrySpawn(CreateSpawn(514, caster, target, 101, 1_000), out EntityId replacement));
        Assert.Equal(first.Index, replacement.Index);
        Assert.NotEqual(first.Generation, replacement.Generation);
        Assert.False(world.TryGetSnapshot(first, out _));
        Assert.Equal(new ChunkedSoaLayout(513, 513, 512, 2, 2, 3, true), world.Layout);
    }

    private static ProjectileSpawn CreateSpawn(
        uint sequence,
        EntityId caster,
        EntityId target,
        int spawnTick,
        int dueTick) => new(
        sequence,
        caster,
        101,
        target,
        202,
        1,
        0,
        0,
        10,
        20,
        spawnTick,
        dueTick,
        unchecked(dueTick - spawnTick),
        2,
        30,
        7,
        ProjectileExecutionPhase.Human);
}
