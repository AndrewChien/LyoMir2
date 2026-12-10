using System.Runtime.CompilerServices;
using GameSvr.Simulation;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class PlayerEcsProjectionProductionTests
{
    [Fact]
    public void HostProjectsPositionVisibilityMovementAndCombatHotState()
    {
        using var host = new PlayerEcsProjectionHost(
            new PlayerEcsProjectionOptions(PlayerEcsProjectionMode.Projection, MaxPlayers: 4));
        TPlayObject player = CreatePlayer();
        var players = new List<TPlayObject> { player };

        PlayerEcsProjectionTickResult first = host.ProcessTick(players);

        Assert.Equal(new PlayerEcsProjectionTickResult(1, 1, 0, 0, 0, 1), first);
        Assert.True(host.TryGetHandle(player, out PlayerProjectionHandle handle));
        Assert.True(handle.IsValid);
        Assert.Equal(player.ObjectId, handle.ExternalObjectId);
        Assert.True(host.TryGetSnapshot(handle, out PlayerProjectionSnapshot handledSnapshot));
        Assert.Equal(player.ObjectId, handledSnapshot.Identity.ExternalObjectId);
        Assert.True(host.TryGetSnapshot(player, out PlayerProjectionSnapshot snapshot));
        Assert.Equal(player.ObjectId, snapshot.Identity.ExternalObjectId);
        Assert.Equal(11, snapshot.Transform.X);
        Assert.Equal(12, snapshot.Transform.Y);
        Assert.Equal(3, snapshot.Transform.Direction);
        Assert.Equal(13, snapshot.Visibility.ViewRange);
        Assert.Equal(2, snapshot.Visibility.VisibleActors);
        Assert.Equal(1, snapshot.Visibility.VisibleItems);
        Assert.Equal(1, snapshot.Visibility.VisibleEvents);
        Assert.Equal(21, snapshot.Movement.DestinationX);
        Assert.Equal(22, snapshot.Movement.DestinationY);
        Assert.Equal(500, snapshot.Vitals.Health);
        Assert.Equal(220, snapshot.Vitals.Mana);
        Assert.Equal(0x00280010, snapshot.Combat.Attack);
        Assert.Equal(0x00120009, snapshot.Combat.Defense);
        Assert.Equal(12, snapshot.Combat.Accuracy);
        Assert.Equal(15, snapshot.Combat.Agility);

        player.m_nCurrX = 15;
        player.m_WAbil.HP = 475;
        player.m_nTargetX = 25;
        PlayerEcsProjectionTickResult refreshed = host.ProcessTick(players);
        Assert.Equal(1, refreshed.Alive);
        Assert.True(host.TryGetSnapshot(player, out snapshot));
        Assert.Equal(15, snapshot.Transform.X);
        Assert.Equal(475, snapshot.Vitals.Health);
        Assert.Equal(25, snapshot.Movement.DestinationX);
        Assert.True(host.TryGetSnapshot(handle, out snapshot));
        Assert.Equal(15, snapshot.Transform.X);

        players.Clear();
        PlayerEcsProjectionTickResult removed = host.ProcessTick(players);
        Assert.Equal(1, removed.Removed);
        Assert.Equal(0, removed.Alive);
        Assert.False(host.TryGetSnapshot(player, out _));
        Assert.False(host.TryGetSnapshot(handle, out _));
    }

    [Fact]
    public void HandleCannotCrossHostLifetimeEvenWhenPlayerIdentityIsUnchanged()
    {
        TPlayObject player = CreatePlayer();
        PlayerProjectionHandle stale;
        using (var firstHost = new PlayerEcsProjectionHost(
                   new PlayerEcsProjectionOptions(PlayerEcsProjectionMode.Projection, MaxPlayers: 2)))
        {
            firstHost.ProcessTick(new List<TPlayObject> { player });
            Assert.True(firstHost.TryGetHandle(player, out stale));
            Assert.True(firstHost.TryGetSnapshot(stale, out _));
        }

        using var replacementHost = new PlayerEcsProjectionHost(
            new PlayerEcsProjectionOptions(PlayerEcsProjectionMode.Projection, MaxPlayers: 2));
        replacementHost.ProcessTick(new List<TPlayObject> { player });
        Assert.True(replacementHost.TryGetHandle(player, out PlayerProjectionHandle current));
        Assert.NotEqual(stale.WorldInstanceId, current.WorldInstanceId);
        Assert.False(replacementHost.TryGetSnapshot(stale, out _));
        Assert.True(replacementHost.TryGetSnapshot(current, out _));
    }

    [Fact]
    public void ProjectionDoesNotMoveDomainCollectionsIntoEcs()
    {
        using var host = new PlayerEcsProjectionHost(
            new PlayerEcsProjectionOptions(PlayerEcsProjectionMode.Shadow, MaxPlayers: 2));
        TPlayObject player = CreatePlayer();
        IList<TUserItem> bag = player.m_ItemList;
        IList<TUserItem> storage = player.m_StorageItemList;
        IList<TUserItem> deal = player.m_DealItemList;

        host.ProcessTick(new List<TPlayObject> { player });

        Assert.Same(bag, player.m_ItemList);
        Assert.Same(storage, player.m_StorageItemList);
        Assert.Same(deal, player.m_DealItemList);
        Assert.True(host.TryGetSnapshot(player, out PlayerProjectionSnapshot snapshot));
        Assert.False(RuntimeHelpers.IsReferenceOrContainsReferences<PlayerProjectionSnapshot>());
        Assert.Equal(player.ObjectId, snapshot.Identity.ExternalObjectId);
    }

    [Fact]
    public void SteadyStateProjectionIsAllocationFreeAfterWarmup()
    {
        using var host = new PlayerEcsProjectionHost(
            new PlayerEcsProjectionOptions(PlayerEcsProjectionMode.Projection, MaxPlayers: 2));
        var players = new List<TPlayObject> { CreatePlayer() };
        for (var index = 0; index < 32; index++) host.ProcessTick(players);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < 1_000; index++) host.ProcessTick(players);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0, allocated);
    }

    [Fact]
    public void EnvironmentOptionsAreBoundedAndDoNotCreateDisabledHost()
    {
        const string modeName = "LYOMIR_PLAYER_ECS_PROJECTION_MODE";
        const string capacityName = "LYOMIR_PLAYER_ECS_MAX_PLAYERS";
        string? previousMode = Environment.GetEnvironmentVariable(modeName);
        string? previousCapacity = Environment.GetEnvironmentVariable(capacityName);
        try
        {
            Environment.SetEnvironmentVariable(modeName, "projection");
            Environment.SetEnvironmentVariable(capacityName, "65536");
            Assert.Equal(
                new PlayerEcsProjectionOptions(PlayerEcsProjectionMode.Projection, 65_536),
                PlayerEcsProjectionOptions.FromEnvironment());

            Environment.SetEnvironmentVariable(modeName, "invalid");
            Environment.SetEnvironmentVariable(capacityName, "2");
            Assert.Equal(
                new PlayerEcsProjectionOptions(PlayerEcsProjectionMode.Disabled, 4096),
                PlayerEcsProjectionOptions.FromEnvironment());
        }
        finally
        {
            Environment.SetEnvironmentVariable(modeName, previousMode);
            Environment.SetEnvironmentVariable(capacityName, previousCapacity);
        }
    }

    private static TPlayObject CreatePlayer()
    {
        var player = new TPlayObject
        {
            m_PEnvir = new Envirnoment { sMapName = "player-projection-map" },
            m_nCurrX = 11,
            m_nCurrY = 12,
            m_btDirection = 3,
            m_nViewRange = 13,
            m_boIsVisibleActive = true,
            m_nTargetX = 21,
            m_nTargetY = 22,
            m_nWalkSpeed = 600,
            m_nWalkStep = 2,
            m_nWalkCount = 4,
            m_dwWalkTick = 1234,
            m_dwHitTick = 1220,
            m_nNextHitTime = 700,
            m_btHitPoint = 12,
            m_btSpeedPoint = 15,
            m_WAbil = new TAbility
            {
                HP = 500,
                MaxHP = 800,
                MP = 220,
                MaxMP = 300,
                DC = 0x00280010,
                MC = 0x00140008,
                SC = 0x00100006,
                AC = 0x00120009,
                MAC = 0x00110008
            },
            m_VisibleActors = new List<TVisibleBaseObject> { new(), new() },
            m_VisibleItems = new List<VisibleMapItem> { new() },
            m_VisibleEvents = new List<Event> { new Event(null, 0, 0, 0, 0, false) }
        };
        return player;
    }
}
