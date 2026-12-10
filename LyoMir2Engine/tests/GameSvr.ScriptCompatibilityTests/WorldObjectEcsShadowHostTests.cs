using System.Reflection;
using GameSvr.Simulation;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class WorldObjectEcsShadowHostTests
{
    [Fact]
    public void MapMutationHooksProjectGroundItemAndMagicEffectWithoutChangingLegacyAuthority()
    {
        var options = new HighVolumeEcsRolloutOptions(
            MonsterEcsRolloutMode.Shadow,
            MaxEntities: 16,
            StructuralCapacity: 16,
            MutationCapacity: 16,
            MaxMutationsPerTick: 16);
        using var host = new WorldObjectEcsShadowHost(options);
        WorldObjectEcsShadowBridge.Install(host);
        Envirnoment environment = CreateEnvironment();
        var item = new MapItem { Name = "ShadowItem", Looks = 22, Count = 3 };

        Assert.Same(item, environment.AddToMap(2, 3, CellType.OS_ITEMOBJECT, item));
        var mapEvent = new Event(environment, 4, 5, 9, 5000, true)
        {
            m_nDamage = 17,
            m_nEventParam = 4
        };

        HighVolumeEcsShadowTickResult added = host.ProcessTick();
        Assert.True(added.Matched);
        Assert.Equal(2, added.Upserted);
        Assert.Equal(2, added.Alive);
        Assert.Equal(item.Id, environment.GetItem(2, 3)?.Id);
        Assert.Same(mapEvent, environment.GetEvent(4, 5));

        item.Count = 9;
        mapEvent.m_nDamage = 23;
        HighVolumeEcsShadowTickResult refreshed = host.ProcessTick();
        Assert.True(refreshed.Matched);
        Assert.Equal(2, refreshed.Upserted);

        Assert.Equal(1, environment.DeleteFromMap(2, 3, CellType.OS_ITEMOBJECT, item));
        mapEvent.Close();
        HighVolumeEcsShadowTickResult removed = host.ProcessTick();
        Assert.True(removed.Matched);
        Assert.Equal(2, removed.Destroyed);
        Assert.Equal(0, removed.Alive);
        Assert.Null(environment.GetItem(2, 3));
        Assert.Null(environment.GetEvent(4, 5));
    }

    [Fact]
    public void MutationQueueIsBoundedAndReportsRejectedWrites()
    {
        var options = new HighVolumeEcsRolloutOptions(
            MonsterEcsRolloutMode.Shadow,
            MaxEntities: 4,
            StructuralCapacity: 4,
            MutationCapacity: 1,
            MaxMutationsPerTick: 1);
        using var host = new WorldObjectEcsShadowHost(options);
        Envirnoment environment = CreateEnvironment();

        Assert.True(host.TryPublishUpsert(environment, 1, 1, new MapItem { Name = "A", Count = 1 }));
        Assert.False(host.TryPublishUpsert(environment, 2, 2, new MapItem { Name = "B", Count = 1 }));
        HighVolumeEcsShadowTickResult result = host.ProcessTick();
        Assert.False(result.Matched);
        Assert.Equal(1, result.Rejected);
        Assert.Equal(1, result.Alive);
    }

    [Fact]
    public void AuthorityModeHydratesGroundItemAndMagicEffectFacadesOnTheNextTick()
    {
        var options = new HighVolumeEcsRolloutOptions(
            MonsterEcsRolloutMode.Authority,
            MaxEntities: 16,
            StructuralCapacity: 16,
            MutationCapacity: 16,
            MaxMutationsPerTick: 16);
        using var host = new WorldObjectEcsShadowHost(options);
        WorldObjectEcsShadowBridge.Install(host);
        Envirnoment environment = CreateEnvironment();
        var item = new MapItem
        {
            Name = "AuthorityItem",
            Looks = 31,
            AniCount = 2,
            Count = 7,
            Reserved = 5,
            CanPickUpTick = 120,
            ScriptPickupMode = MapItem.ScriptPickupModeOwnerOnly,
            ScriptPickupReleaseTick = 240,
            DisableStackMerge = true,
            IsDeathDrop = true,
            NoAutoRangePickItem = true
        };
        Assert.Same(item, environment.AddToMap(2, 3, CellType.OS_ITEMOBJECT, item));
        var mapEvent = new Event(environment, 4, 5, 9, 5000, true)
        {
            m_nEventParam = 4,
            m_nDamage = 17,
            m_dwCloseTick = 300,
            m_dwRunStart = 400,
            m_dwRunTick = 600
        };

        Assert.True(host.ProcessTick().Matched);
        Assert.True(host.IsAuthorityActive);

        item.Looks = 0;
        item.AniCount = 0;
        item.Count = -1;
        item.Reserved = -1;
        item.CanPickUpTick = -1;
        item.ScriptPickupMode = MapItem.ScriptPickupModeUnset;
        item.ScriptPickupReleaseTick = -1;
        item.DisableStackMerge = false;
        item.IsDeathDrop = false;
        item.NoAutoRangePickItem = false;
        mapEvent.m_nEventType = -1;
        mapEvent.m_nEventParam = -1;
        mapEvent.m_nDamage = -1;
        mapEvent.m_dwCloseTick = -1;
        mapEvent.m_dwRunStart = -1;
        mapEvent.m_dwRunTick = -1;
        mapEvent.m_boVisible = false;
        mapEvent.m_boActive = false;
        mapEvent.m_boClosed = true;

        host.BeginAuthorityTick();

        Assert.Equal((ushort)31, item.Looks);
        Assert.Equal((byte)2, item.AniCount);
        Assert.Equal(7, item.Count);
        Assert.Equal(5, item.Reserved);
        Assert.Equal(120, item.CanPickUpTick);
        Assert.Equal(MapItem.ScriptPickupModeOwnerOnly, item.ScriptPickupMode);
        Assert.Equal(240, item.ScriptPickupReleaseTick);
        Assert.True(item.DisableStackMerge);
        Assert.True(item.IsDeathDrop);
        Assert.True(item.NoAutoRangePickItem);
        Assert.Equal(9, mapEvent.m_nEventType);
        Assert.Equal(4, mapEvent.m_nEventParam);
        Assert.Equal(17, mapEvent.m_nDamage);
        Assert.Equal(300, mapEvent.m_dwCloseTick);
        Assert.Equal(400, mapEvent.m_dwRunStart);
        Assert.Equal(600, mapEvent.m_dwRunTick);
        Assert.True(mapEvent.m_boVisible);
        Assert.True(mapEvent.m_boActive);
        Assert.False(mapEvent.m_boClosed);
        Assert.Equal(2, host.HydratedObjects);

        item.Count = 11;
        mapEvent.m_nDamage = 23;
        Assert.True(host.ProcessTick().Matched);
        item.Count = -1;
        mapEvent.m_nDamage = -1;
        host.BeginAuthorityTick();
        Assert.Equal(11, item.Count);
        Assert.Equal(23, mapEvent.m_nDamage);
        Assert.Equal(4, host.HydratedObjects);
        Assert.Equal(0, host.AuthorityFallbacks);
    }

    [Fact]
    public void AuthorityModeFallsBackAtomicallyWhenMutationCapacityIsExceeded()
    {
        var options = new HighVolumeEcsRolloutOptions(
            MonsterEcsRolloutMode.Authority,
            MaxEntities: 4,
            StructuralCapacity: 4,
            MutationCapacity: 1,
            MaxMutationsPerTick: 1);
        using var host = new WorldObjectEcsShadowHost(options);
        Envirnoment environment = CreateEnvironment();

        Assert.True(host.TryPublishUpsert(environment, 1, 1, new MapItem { Name = "A", Count = 1 }));
        Assert.False(host.TryPublishUpsert(environment, 2, 2, new MapItem { Name = "B", Count = 1 }));
        HighVolumeEcsShadowTickResult result = host.ProcessTick();

        Assert.False(result.Matched);
        Assert.False(host.IsAuthorityActive);
        Assert.Equal(1, host.AuthorityFallbacks);
        Assert.Contains("commit diverged", host.AuthorityFallbackReason, StringComparison.Ordinal);
    }

    [Fact]
    public void AuthorityHydrationAndCommitDoNotAllocateAfterWarmup()
    {
        var options = new HighVolumeEcsRolloutOptions(
            MonsterEcsRolloutMode.Authority,
            MaxEntities: 128,
            StructuralCapacity: 128,
            MutationCapacity: 128,
            MaxMutationsPerTick: 128);
        using var host = new WorldObjectEcsShadowHost(options);
        Envirnoment environment = CreateEnvironment();
        for (var index = 0; index < 32; index++)
        {
            Assert.True(host.TryPublishUpsert(
                environment,
                index % 8,
                index / 8,
                new MapItem { Name = $"Item{index}", Count = index + 1 }));
        }
        Assert.True(host.ProcessTick().Matched);

        for (var index = 0; index < 10; index++)
        {
            host.BeginAuthorityTick();
            Assert.True(host.ProcessTick().Matched);
        }

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < 100; index++)
        {
            host.BeginAuthorityTick();
            Assert.True(host.ProcessTick().Matched);
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0, allocated);
        Assert.True(host.IsAuthorityActive);
    }

    private static Envirnoment CreateEnvironment()
    {
        const short width = 8;
        const short height = 8;
        var environment = new Envirnoment
        {
            sMapName = "ecs-world-object-test",
            wWidth = width,
            wHeight = height
        };
        var cells = new MapCellinfo[width * height];
        for (var index = 0; index < cells.Length; index++) cells[index] = new MapCellinfo();
        typeof(Envirnoment).GetField("MapCellArray", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(environment, cells);
        return environment;
    }
}
