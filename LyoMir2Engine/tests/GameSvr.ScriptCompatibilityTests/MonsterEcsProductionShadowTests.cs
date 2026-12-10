using GameSvr.Simulation;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class MonsterEcsProductionShadowTests
{
    [Fact]
    public void ProductionHostProjectsLegacyMonsterWithoutWritingBack()
    {
        var definitions = new List<TMonInfo>
        {
            new()
            {
                sName = "稻草人",
                wLevel = 1,
                wHP = 100,
                wDC = 10,
                wAC = 5,
                wWalkWait = 500,
                wWalkSpeed = 250,
                wAttackSpeed = 1000,
                wCoolEye = 12
            }
        };
        using var host = new MonsterEcsShadowHost(
            definitions,
            new MonsterEcsRolloutOptions(MonsterEcsRolloutMode.Shadow, 32, 32));
        var spawn = new MonGenInfo { nX = 10, nY = 20, nRange = 8 };
        var monster = new AnimalObject
        {
            m_sCharName = "稻草人",
            m_sMapName = "0",
            m_nCurrX = 11,
            m_nCurrY = 21,
            m_nTargetX = 12,
            m_nTargetY = 21,
            m_WAbil = new TAbility { HP = 88, MaxHP = 100, DC = 10, AC = 5 }
        };

        host.BeginTick();
        Assert.True(host.Observe(monster, spawn, 1));
        MonsterEcsShadowTickResult result = host.CompleteTick();

        Assert.True(result.Matched);
        Assert.Equal(1, result.Spawned);
        Assert.Equal(11, monster.m_nCurrX);
        Assert.Equal((ushort)88, monster.m_WAbil.HP);
        Assert.Equal(1, host.Metrics.MatchedTicks);
    }


    [Fact]
    public void AuthorityModeHydratesAllEightHotStateGroupsOnTheNextTick()
    {
        var definitions = Definitions();
        using var host = new MonsterEcsShadowHost(
            definitions,
            new MonsterEcsRolloutOptions(MonsterEcsRolloutMode.Authority, 32, 32));
        var spawn = new MonGenInfo
        {
            nX = 10,
            nY = 20,
            nRange = 8,
            CertList = new List<TBaseObject>()
        };
        var target = Monster("稻草人", 20, 21);
        var monster = Monster("稻草人", 11, 21);
        monster.m_btDirection = 3;
        monster.m_nTargetX = 12;
        monster.m_nTargetY = 22;
        monster.m_nRunTime = 250;
        monster.m_dwRunTick = 700;
        monster.m_WAbil = new TAbility { HP = 88, MaxHP = 100, DC = 10, AC = 5, MAC = 4 };
        monster.m_btHitPoint = 9;
        monster.m_btSpeedPoint = 7;
        monster.m_TargetCret = target;
        monster.m_dwSearchTick = 600;
        monster.m_dwSearchTime = 500;
        monster.m_nProcessRunCount = 4;
        monster.m_boIsVisibleActive = true;
        monster.m_dwHitTick = 900;
        monster.m_nNextHitTime = 500;
        monster.m_boRunAwayMode = true;
        monster.m_boInvisible = true;
        monster.m_boCanReAlive = true;
        spawn.CertList.Add(monster);
        spawn.CertList.Add(target);
        var spawns = new List<MonGenInfo> { spawn };

        Assert.True(host.BeginAuthorityTick(spawns, 1_000));
        MonsterEcsShadowTickResult first = host.CompleteAuthorityTick(spawns, 1_000);
        Assert.True(first.Matched);
        Assert.Equal(2, first.Spawned);

        monster.m_nCurrX = 99;
        monster.m_nCurrY = 98;
        monster.m_btDirection = 0;
        monster.m_nTargetX = 97;
        monster.m_nTargetY = 96;
        monster.m_nRunTime = 1;
        monster.m_dwRunTick = 2;
        monster.m_WAbil.HP = 1;
        monster.m_WAbil.MaxHP = 2;
        monster.m_WAbil.DC = 3;
        monster.m_WAbil.AC = 4;
        monster.m_WAbil.MAC = 5;
        monster.m_btHitPoint = 1;
        monster.m_btSpeedPoint = 2;
        monster.m_TargetCret = null;
        monster.m_dwSearchTick = 1;
        monster.m_dwSearchTime = 2;
        monster.m_nProcessRunCount = 0;
        monster.m_boIsVisibleActive = false;
        monster.m_dwHitTick = 1;
        monster.m_nNextHitTime = 500;
        monster.m_boRunAwayMode = false;
        monster.m_boInvisible = false;
        monster.m_boCanReAlive = false;

        Assert.True(host.BeginAuthorityTick(spawns, 1_100));
        Assert.Equal(11, monster.m_nCurrX);
        Assert.Equal(21, monster.m_nCurrY);
        Assert.Equal(3, monster.m_btDirection);
        Assert.Equal(12, monster.m_nTargetX);
        Assert.Equal(22, monster.m_nTargetY);
        Assert.Equal(250, monster.m_nRunTime);
        Assert.Equal(700, monster.m_dwRunTick);
        Assert.Equal((ushort)88, monster.m_WAbil.HP);
        Assert.Equal((ushort)100, monster.m_WAbil.MaxHP);
        Assert.Equal(10, monster.m_WAbil.DC);
        Assert.Equal(5, monster.m_WAbil.AC);
        Assert.Equal(4, monster.m_WAbil.MAC);
        Assert.Equal(9, monster.m_btHitPoint);
        Assert.Equal(7, monster.m_btSpeedPoint);
        Assert.Same(target, monster.m_TargetCret);
        Assert.Equal(600, monster.m_dwSearchTick);
        Assert.Equal(500, monster.m_dwSearchTime);
        Assert.Equal(4, monster.m_nProcessRunCount);
        Assert.True(monster.m_boIsVisibleActive);
        Assert.Equal(900, monster.m_dwHitTick);
        Assert.True(monster.m_boRunAwayMode);
        Assert.True(monster.m_boInvisible);
        Assert.True(monster.m_boCanReAlive);
        Assert.True(host.IsAuthorityActive);
        Assert.Equal(2, host.HydratedMonsters);
        Assert.True(host.CompleteAuthorityTick(spawns, 1_100).Matched);
    }

    [Fact]
    public void AuthorityModeKeepsSummonOwnershipAndLifecycleStateInEcsAcrossTicks()
    {
        using var host = new MonsterEcsShadowHost(
            Definitions(),
            new MonsterEcsRolloutOptions(MonsterEcsRolloutMode.Authority, 8, 8));
        var owner = new TPlayObject();
        var summon = Monster("稻草人", 11, 21);
        summon.m_Master = owner;
        summon.m_dwMasterRoyaltyTick = 5_000;
        summon.m_dwMasterTick = 900;
        summon.m_nKillMonCount = 13;
        summon.m_btSlaveExpLevel = 4;
        summon.m_btSlaveMakeLevel = 2;
        summon.m_btAttatckMode = 3;
        summon.m_boHideMasterName = true;
        summon.m_boNoSlaveLevelUp = true;
        summon.m_boSlaveRelax = true;
        owner.m_SlaveList.Add(summon);
        var spawn = new MonGenInfo
        {
            nX = 10,
            nY = 20,
            nRange = 8,
            CertList = new List<TBaseObject> { summon }
        };
        var spawns = new List<MonGenInfo> { spawn };

        Assert.True(host.BeginAuthorityTick(spawns, 1_000));
        Assert.True(host.CompleteAuthorityTick(spawns, 1_000).Matched);

        summon.m_Master = null;
        summon.m_dwMasterRoyaltyTick = 1;
        summon.m_dwMasterTick = 2;
        summon.m_nKillMonCount = 0;
        summon.m_btSlaveExpLevel = 0;
        summon.m_btSlaveMakeLevel = 0;
        summon.m_btAttatckMode = 0;
        summon.m_boHideMasterName = false;
        summon.m_boNoSlaveLevelUp = false;
        summon.m_boSlaveRelax = false;

        Assert.True(host.BeginAuthorityTick(spawns, 1_020));
        Assert.Same(owner, summon.m_Master);
        Assert.Equal(5_000, summon.m_dwMasterRoyaltyTick);
        Assert.Equal(900, summon.m_dwMasterTick);
        Assert.Equal(13, summon.m_nKillMonCount);
        Assert.Equal(4, summon.m_btSlaveExpLevel);
        Assert.Equal(2, summon.m_btSlaveMakeLevel);
        Assert.Equal(3, summon.m_btAttatckMode);
        Assert.True(summon.m_boHideMasterName);
        Assert.True(summon.m_boNoSlaveLevelUp);
        Assert.True(summon.m_boSlaveRelax);
        Assert.True(host.CompleteAuthorityTick(spawns, 1_020).Matched);
    }

    [Fact]
    public void AuthorityModeFallsBackAtomicallyWhenSpawnLinkDiverges()
    {
        using var host = new MonsterEcsShadowHost(
            Definitions(),
            new MonsterEcsRolloutOptions(MonsterEcsRolloutMode.Authority, 8, 8));
        var spawn = new MonGenInfo
        {
            nX = 10,
            nY = 20,
            nRange = 8,
            CertList = new List<TBaseObject>()
        };
        var monster = Monster("稻草人", 11, 21);
        spawn.CertList.Add(monster);
        var spawns = new List<MonGenInfo> { spawn };
        host.BeginAuthorityTick(spawns, 100);
        Assert.True(host.CompleteAuthorityTick(spawns, 100).Matched);

        monster.m_nCurrX = 99;
        spawn.nX = 12;
        Assert.False(host.BeginAuthorityTick(spawns, 200));
        Assert.Equal(99, monster.m_nCurrX);
        Assert.False(host.IsAuthorityActive);
        Assert.Equal(1, host.AuthorityFallbacks);
        Assert.NotEmpty(host.AuthorityFallbackReason);
        host.CompleteAuthorityTick(spawns, 200);
    }

    [Fact]
    public void AuthoritySteadyStateDoesNotAllocatePerMonsterPerTick()
    {
        using var host = new MonsterEcsShadowHost(
            Definitions(),
            new MonsterEcsRolloutOptions(MonsterEcsRolloutMode.Authority, 8, 8));
        var owner = new TPlayObject();
        AnimalObject summon = Monster("稻草人", 11, 21);
        summon.m_Master = owner;
        summon.m_dwMasterRoyaltyTick = 60_000;
        summon.m_btSlaveExpLevel = 3;
        owner.m_SlaveList.Add(summon);
        var spawn = new MonGenInfo
        {
            nX = 10,
            nY = 20,
            nRange = 8,
            CertList = new List<TBaseObject> { summon }
        };
        var spawns = new List<MonGenInfo> { spawn };
        for (var tick = 1; tick <= 16; tick++)
        {
            host.BeginAuthorityTick(spawns, tick * 20);
            Assert.True(host.CompleteAuthorityTick(spawns, tick * 20).Matched);
        }

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (var tick = 17; tick <= 116; tick++)
        {
            host.BeginAuthorityTick(spawns, tick * 20);
            host.CompleteAuthorityTick(spawns, tick * 20);
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.InRange(allocated, 0, 4_096);
        Assert.True(host.IsAuthorityActive);
    }

    [Fact]
    public void AuthorityModeFallsBackWhenEntityCapacityIsExceeded()
    {
        using var host = new MonsterEcsShadowHost(
            Definitions(),
            new MonsterEcsRolloutOptions(MonsterEcsRolloutMode.Authority, 1, 4));
        var spawn = new MonGenInfo
        {
            nX = 10,
            nY = 20,
            nRange = 8,
            CertList = new List<TBaseObject>
            {
                Monster("稻草人", 11, 21),
                Monster("稻草人", 12, 21)
            }
        };

        host.BeginAuthorityTick(new List<MonGenInfo> { spawn }, 100);
        MonsterEcsShadowTickResult result = host.CompleteAuthorityTick(new List<MonGenInfo> { spawn }, 100);
        Assert.False(result.Matched);
        Assert.True(result.Rejected > 0);
        Assert.False(host.IsAuthorityActive);
        Assert.Equal(1, host.AuthorityFallbacks);
    }

    private static List<TMonInfo> Definitions() => new()
    {
        new TMonInfo
        {
            sName = "稻草人",
            wLevel = 1,
            wHP = 100,
            wDC = 10,
            wAC = 5,
            wWalkWait = 500,
            wWalkSpeed = 250,
            wAttackSpeed = 1000,
            wCoolEye = 12
        }
    };

    private static AnimalObject Monster(string name, short x, short y) => new()
    {
        m_sCharName = name,
        m_sMapName = "0",
        m_nCurrX = x,
        m_nCurrY = y,
        m_nTargetX = x,
        m_nTargetY = y,
        m_nRunTime = 250,
        m_dwSearchTime = 500,
        m_nNextHitTime = 500,
        m_WAbil = new TAbility { HP = 100, MaxHP = 100, DC = 10, AC = 5, MAC = 4 }
    };

    [Fact]
    public void StableMapIdIsRepeatableAndCaseInsensitive()
    {
        Assert.Equal(MonsterEcsShadowHost.StableMapId("3"), MonsterEcsShadowHost.StableMapId("3"));
        Assert.Equal(MonsterEcsShadowHost.StableMapId("abc"), MonsterEcsShadowHost.StableMapId("ABC"));
        Assert.NotEqual(MonsterEcsShadowHost.StableMapId("0"), MonsterEcsShadowHost.StableMapId("1"));
    }
}
