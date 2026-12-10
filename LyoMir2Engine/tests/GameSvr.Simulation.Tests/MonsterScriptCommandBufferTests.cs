using System.Reflection;
using System.Runtime.CompilerServices;
using GameSvr.Simulation;

namespace GameSvr.Simulation.Tests;

public sealed class MonsterScriptCommandBufferTests
{
    [Fact]
    public void CommandsAreDeferredAndAppliedInGlobalFifoOrderWithinBudget()
    {
        using var world = CreateWorld(scriptCapacity: 4);
        EntityId entity = Spawn(world, 1001);

        Assert.True(world.ScriptCommands.TryEnqueue(entity, MonsterScriptCommandData.Health(10, 100)));
        Assert.True(world.ScriptCommands.TryEnqueue(entity, MonsterScriptCommandData.HealthDelta(5)));
        Assert.True(world.ScriptCommands.TryEnqueue(entity, MonsterScriptCommandData.HealthDelta(-3)));
        Assert.Equal(500, Snapshot(world, entity).Health.Current);

        MonsterScriptCommandPlaybackResult first = world.ApplyScriptCommands(2);
        Assert.Equal(new MonsterScriptCommandPlaybackResult(2, 0, 0, 1, 1, 2), first);
        Assert.Equal(15, Snapshot(world, entity).Health.Current);

        MonsterScriptCommandPlaybackResult second = world.ApplyScriptCommands(2);
        Assert.Equal(new MonsterScriptCommandPlaybackResult(1, 0, 0, 0, 3, 3), second);
        Assert.Equal(12, Snapshot(world, entity).Health.Current);
    }

    [Fact]
    public void CapacityIsHardBoundAndStopRejectsFutureSubmissions()
    {
        var buffer = new MonsterScriptCommandBuffer(2);
        var entity = new EntityId(0, 1);

        Assert.True(buffer.TryEnqueue(entity, MonsterScriptCommandData.Status(1)));
        Assert.True(buffer.TryEnqueue(entity, MonsterScriptCommandData.Status(2)));
        Assert.False(buffer.TryEnqueue(entity, MonsterScriptCommandData.Status(3)));
        Assert.Equal(2, buffer.Count);
        Assert.Equal(2, buffer.Stop());
        Assert.Equal(0, buffer.Count);
        Assert.False(buffer.TryEnqueue(entity, MonsterScriptCommandData.Status(4)));

        MonsterScriptCommandBufferMetrics metrics = buffer.Metrics;
        Assert.Equal(2, metrics.Capacity);
        Assert.Equal(2, metrics.Enqueued);
        Assert.Equal(2, metrics.Rejected);
        Assert.Equal(2, metrics.Cleared);
    }

    [Fact]
    public void ClearReleasesAllSlotsWithoutResettingMonotonicSequence()
    {
        using var world = CreateWorld(scriptCapacity: 2);
        EntityId entity = Spawn(world, 1001);
        Assert.True(world.ScriptCommands.TryEnqueue(entity, MonsterScriptCommandData.Status(1)));
        Assert.True(world.ScriptCommands.TryEnqueue(entity, MonsterScriptCommandData.Status(2)));
        Assert.Equal(2, world.ScriptCommands.Clear());
        Assert.True(world.ScriptCommands.TryEnqueue(entity, MonsterScriptCommandData.Status(3)));

        MonsterScriptCommandPlaybackResult result = world.ApplyScriptCommands(1);
        Assert.Equal(3, result.FirstSequence);
        Assert.Equal(3, result.LastSequence);
        Assert.Equal(3U, Snapshot(world, entity).Status.Flags);
    }

    [Fact]
    public void StaleGenerationCannotMutateReusedEntitySlot()
    {
        using var world = new DefaultEcsMonsterWorld(maxEntities: 1, structuralCapacity: 4, scriptCommandCapacity: 4);
        EntityId oldHandle = Spawn(world, 7);
        Assert.True(world.ScriptCommands.TryEnqueue(oldHandle, MonsterScriptCommandData.Health(1, 1)));

        Assert.True(world.StructuralChanges.TryDestroy(oldHandle));
        Assert.Equal(new StructuralPlaybackResult(1, 0), world.ApplyStructuralChanges());
        EntityId replacement = Spawn(world, 8);
        Assert.Equal(oldHandle.Index, replacement.Index);
        Assert.NotEqual(oldHandle.Generation, replacement.Generation);

        MonsterScriptCommandPlaybackResult result = world.ApplyScriptCommands(4);
        Assert.Equal(0, result.Applied);
        Assert.Equal(1, result.Stale);
        Assert.Equal(500, Snapshot(world, replacement).Health.Current);
    }

    [Fact]
    public void AllNineScalarCommandKindsUpdateOnlyTheirOwnedComponents()
    {
        using var world = new DefaultEcsMonsterWorld(maxEntities: 2, structuralCapacity: 4, scriptCommandCapacity: 16);
        EntityId actor = Spawn(world, 1001);
        EntityId target = Spawn(world, 1002);

        Assert.True(world.ScriptCommands.TryEnqueue(actor, MonsterScriptCommandData.Position(7, 8, 6)));
        Assert.True(world.ScriptCommands.TryEnqueue(actor, MonsterScriptCommandData.Movement(9, 10, 125, 777)));
        Assert.True(world.ScriptCommands.TryEnqueue(actor, MonsterScriptCommandData.Health(40, 80)));
        Assert.True(world.ScriptCommands.TryEnqueue(actor, MonsterScriptCommandData.HealthDelta(-5)));
        Assert.True(world.ScriptCommands.TryEnqueue(actor, MonsterScriptCommandData.Combat(31, 21, 16, 11, 9)));
        Assert.True(world.ScriptCommands.TryEnqueue(actor, MonsterScriptCommandData.Target(1002)));
        Assert.True(world.ScriptCommands.TryEnqueue(actor, MonsterScriptCommandData.AiState(333, 44, 5, 99)));
        Assert.True(world.ScriptCommands.TryEnqueue(actor, MonsterScriptCommandData.Cooldown(600, 700, 3)));
        Assert.True(world.ScriptCommands.TryEnqueue(actor, MonsterScriptCommandData.Status(0x55AA)));

        MonsterScriptCommandPlaybackResult result = world.ApplyScriptCommands(16);
        Assert.Equal(9, result.Applied);
        Assert.Equal(0, result.Rejected);
        Assert.Equal(0, result.Stale);

        MonsterSnapshot snapshot = Snapshot(world, actor);
        Assert.Equal((1, 7, 8, (byte)6), (snapshot.Transform.MapId, snapshot.Transform.X, snapshot.Transform.Y, snapshot.Transform.Direction));
        Assert.Equal((9, 10, 125, 777), (snapshot.Movement.DestinationX, snapshot.Movement.DestinationY, snapshot.Movement.Speed, snapshot.Movement.NextMoveTick));
        Assert.Equal((35, 80), (snapshot.Health.Current, snapshot.Health.Maximum));
        Assert.Equal((31, 21, 16, 11, 9), (snapshot.Combat.Attack, snapshot.Combat.Defense, snapshot.Combat.MagicDefense, snapshot.Combat.Accuracy, snapshot.Combat.Agility));
        Assert.Equal(target, snapshot.Target.Target);
        Assert.Equal(1002, snapshot.Target.ExternalObjectId);
        Assert.Equal((333, 44, 5, 99U), (snapshot.AiState.NextThinkTick, snapshot.AiState.ThinkInterval, snapshot.AiState.Flags, snapshot.AiState.RandomState));
        Assert.Equal((600, 700, (byte)3), (snapshot.Cooldown.AttackRemainingMilliseconds, snapshot.Cooldown.SkillRemainingMilliseconds, snapshot.Cooldown.ReadyFlags));
        Assert.Equal(0x55AAU, snapshot.Status.Flags);
    }

    [Fact]
    public void InvalidScalarPayloadsAreRejectedWithoutPartialMutation()
    {
        using var world = CreateWorld(scriptCapacity: 16);
        EntityId entity = Spawn(world, 1001);
        MonsterSnapshot before = Snapshot(world, entity);

        Assert.True(world.ScriptCommands.TryEnqueue(entity, MonsterScriptCommandData.Movement(1, 2, -1, 3)));
        Assert.True(world.ScriptCommands.TryEnqueue(entity, MonsterScriptCommandData.Health(1, -1)));
        Assert.True(world.ScriptCommands.TryEnqueue(entity, MonsterScriptCommandData.Combat(1, 2, 3, 256, 1)));
        Assert.True(world.ScriptCommands.TryEnqueue(entity, MonsterScriptCommandData.Target(-1)));
        Assert.True(world.ScriptCommands.TryEnqueue(entity, MonsterScriptCommandData.Target(9999)));
        Assert.True(world.ScriptCommands.TryEnqueue(entity, MonsterScriptCommandData.AiState(1, -1, 0, 0)));
        Assert.True(world.ScriptCommands.TryEnqueue(entity, MonsterScriptCommandData.Cooldown(-1, 0, 0)));
        Assert.True(world.ScriptCommands.TryEnqueue(entity, new MonsterScriptCommandData((MonsterScriptCommandKind)255, 0, 0, 0, 0, 0, 0, 0)));

        MonsterScriptCommandPlaybackResult result = world.ApplyScriptCommands(16);
        Assert.Equal(0, result.Applied);
        Assert.Equal(8, result.Rejected);
        Assert.Equal(before, Snapshot(world, entity));
    }

    [Fact]
    public async Task ConcurrentProducersNeverExceedCapacityOrLoseAcceptedCommands()
    {
        const int capacity = 128;
        using var world = CreateWorld(scriptCapacity: capacity);
        EntityId entity = Spawn(world, 1001);
        var gates = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        Task<bool>[] producers = Enumerable.Range(0, capacity * 2)
            .Select(index => Task.Run(async () =>
            {
                await gates.Task;
                return world.ScriptCommands.TryEnqueue(entity, MonsterScriptCommandData.Status((uint)index));
            }))
            .ToArray();

        gates.SetResult(true);
        bool[] outcomes = await Task.WhenAll(producers);
        int accepted = outcomes.Count(static value => value);
        Assert.Equal(capacity, accepted);
        Assert.Equal(capacity, world.ScriptCommands.Count);

        MonsterScriptCommandPlaybackResult result = world.ApplyScriptCommands(capacity);
        Assert.Equal(capacity, result.Applied);
        Assert.Equal(1, result.FirstSequence);
        Assert.Equal(capacity, result.LastSequence);
        Assert.Equal(0, result.Remaining);
        MonsterScriptCommandBufferMetrics metrics = world.ScriptCommands.Metrics;
        Assert.Equal(capacity, metrics.Enqueued);
        Assert.Equal(capacity, metrics.Rejected);
        Assert.Equal(capacity, metrics.Dequeued);
    }

    [Fact]
    public void CommandStorageContainsNoManagedReferences()
    {
        Assert.False(RuntimeHelpers.IsReferenceOrContainsReferences<EntityId>());
        Assert.False(RuntimeHelpers.IsReferenceOrContainsReferences<MonsterScriptCommandData>());
        Type commandType = typeof(MonsterScriptCommandBuffer).Assembly.GetType(
            "GameSvr.Simulation.MonsterScriptCommand",
            throwOnError: true)!;
        MethodInfo check = typeof(RuntimeHelpers).GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Single(method => method.Name == nameof(RuntimeHelpers.IsReferenceOrContainsReferences));
        Assert.False((bool)check.MakeGenericMethod(commandType).Invoke(null, null)!);
    }

    private static DefaultEcsMonsterWorld CreateWorld(int scriptCapacity) =>
        new(maxEntities: 4, structuralCapacity: 8, scriptCommandCapacity: scriptCapacity);

    private static EntityId Spawn(DefaultEcsMonsterWorld world, int externalObjectId)
    {
        Assert.True(world.StructuralChanges.TrySpawn(CreateSpawn(externalObjectId)));
        Assert.Equal(new StructuralPlaybackResult(1, 0), world.ApplyStructuralChanges());
        Assert.True(world.TryGetEntity(externalObjectId, out EntityId entity));
        return entity;
    }

    private static MonsterSnapshot Snapshot(DefaultEcsMonsterWorld world, EntityId entity)
    {
        Assert.True(world.TryGetSnapshot(entity, out MonsterSnapshot snapshot));
        return snapshot;
    }

    private static MonsterSpawn CreateSpawn(int externalObjectId) => new(
        externalObjectId,
        TemplateId: 10,
        new TransformComponent { MapId = 1, X = 10, Y = 20, Direction = 3 },
        new MovementComponent { DestinationX = 30, DestinationY = 40, Speed = 100, NextMoveTick = 5 },
        new HealthComponent { Current = 500, Maximum = 500 },
        new CombatComponent { Attack = 30, Defense = 20, MagicDefense = 15, Accuracy = 10, Agility = 8 },
        new TargetComponent { Target = EntityId.Invalid },
        new MonsterAiStateComponent { NextThinkTick = 10, ThinkInterval = 100, Flags = 1, RandomState = 42 },
        new CooldownComponent { AttackRemainingMilliseconds = 500, SkillRemainingMilliseconds = 750 },
        new SpawnLinkComponent { SpawnDefinitionId = 2, HomeX = 10, HomeY = 20, HomeRange = 12 },
        new MonsterStatusComponent { Flags = 4 });
}
