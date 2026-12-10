using System.Reflection;
using GameSvr.Simulation;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class MonsterAiSchedulerProductionTests
{
    private static readonly MethodInfo ProcessScheduled = typeof(UserEngine).GetMethod(
        "TryProcessScheduledMonsters",
        BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("Monster AI scheduled production entry was not found.");

    [Fact]
    public void AuthorityPathDispatchesOnlyDueBandsAndEventWakeIsDeduplicated()
    {
        WithAuthorityEnvironment(() =>
        {
            var previousEngine = M2Share.UserEngine;
            try
            {
                var engine = new UserEngine();
                M2Share.UserEngine = engine;
                int now = HUtil32.GetTickCount();
                var target = new CountingAnimalObject();
                var active = Monster(now, visible: true, target);
                var hiddenTarget = Monster(now, visible: false, target);
                var idle = Monster(now, visible: false, null);
                var sleepingDead = Monster(now, visible: false, null);
                sleepingDead.m_boDeath = true;
                var spawn = Spawn(active, hiddenTarget, idle, sleepingDead);
                engine.m_MonGenList.Add(spawn);

                Assert.True(Process(engine, now));
                Assert.True(Process(engine, unchecked(now + 21)));
                Assert.Equal(1, active.RunCount);
                Assert.Equal(0, hiddenTarget.RunCount);
                Assert.Equal(0, idle.RunCount);
                Assert.Equal(0, sleepingDead.RunCount);
                long beforeWake = engine.MonsterAiDispatches;

                idle.SendMsg(active, Grobal2.RM_STRUCK, 1, 1, 1, active.ObjectId, string.Empty);
                idle.SendMsg(active, Grobal2.RM_STRUCK, 1, 1, 1, active.ObjectId, string.Empty);
                Assert.True(Process(engine, unchecked(now + 22)));
                Assert.Equal(beforeWake + 1, engine.MonsterAiDispatches);
                Assert.True(engine.MonsterAiEventWakes >= 2);
                Assert.True(Process(engine, unchecked(now + 100)));
                Assert.Equal(1, hiddenTarget.m_nProcessRunCount);
                Assert.Equal(MonsterAiSchedulerMode.Authority, engine.EffectiveMonsterAiSchedulerMode);
            }
            finally
            {
                M2Share.UserEngine = previousEngine;
            }
        });
    }

    [Fact]
    public void AuthorityPathRunsFiveHundredAndOneSecondBandsAtTheirBoundaries()
    {
        WithAuthorityEnvironment(() =>
        {
            var engine = new UserEngine();
            int now = HUtil32.GetTickCount();
            var visible = Monster(now, visible: true, null);
            var idle = Monster(now, visible: false, null);
            var dead = Monster(now, visible: false, null);
            dead.m_boDeath = true;
            engine.m_MonGenList.Add(Spawn(visible, idle, dead));

            Assert.True(Process(engine, now));
            Assert.True(Process(engine, unchecked(now + 499)));
            Assert.Equal(0, visible.RunCount);
            Assert.Equal(0, idle.RunCount);
            Assert.True(Process(engine, unchecked(now + 500)));
            Assert.Equal(1, visible.RunCount);
            Assert.Equal(0, idle.RunCount);
            Assert.True(Process(engine, unchecked(now + 1000)));
            Assert.Equal(1, idle.m_nProcessRunCount);
            Assert.Equal(1, dead.m_nProcessRunCount);
        });
    }

    [Fact]
    public void GhostMaintenanceRemovesExpiredMonsterWithoutFullListSweep()
    {
        WithAuthorityEnvironment(() =>
        {
            var engine = new UserEngine();
            int now = HUtil32.GetTickCount();
            var ghost = Monster(now, visible: false, null);
            ghost.m_boGhost = true;
            ghost.m_dwGhostTick = unchecked(now - 5 * 60 * 1000 - 1);
            var spawn = Spawn(ghost);
            spawn.CertCount = 1;
            engine.m_MonGenList.Add(spawn);

            Assert.True(Process(engine, now));
            Assert.True(Process(engine, unchecked(now + 1000)));
            Assert.Empty(spawn.CertList);
            Assert.Equal(0, spawn.CertCount);
            Assert.Equal(0, engine.MonsterAiScheduledMonsters);
        });
    }

    [Fact]
    public void BootstrapCapacityFailureFallsBackBeforeAnyScheduledDispatch()
    {
        WithAuthorityEnvironment(() =>
        {
            Environment.SetEnvironmentVariable(MonsterAiSchedulerRollout.MaxMonstersEnvironmentVariable, "1024");
            var engine = new UserEngine();
            int now = HUtil32.GetTickCount();
            var monsters = new TBaseObject[1025];
            for (var index = 0; index < monsters.Length; index++)
                monsters[index] = Monster(now, visible: true, new CountingAnimalObject());
            engine.m_MonGenList.Add(new MonGenInfo { CertList = monsters.ToList(), CertCount = monsters.Length });

            Assert.False(Process(engine, now));
            Assert.Equal(MonsterAiSchedulerMode.Disabled, engine.EffectiveMonsterAiSchedulerMode);
            Assert.Equal(1, engine.MonsterAiSchedulerFallbacks);
            Assert.Contains("capacity", engine.MonsterAiSchedulerFallbackReason, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(0, engine.MonsterAiDispatches);
        });
    }

    private static CountingAnimalObject Monster(int now, bool visible, TBaseObject? target)
    {
        return new CountingAnimalObject
        {
            m_WAbil = new TAbility { HP = 100, MaxHP = 100 },
            m_boIsVisibleActive = visible,
            m_TargetCret = target,
            m_nRunTime = 0,
            m_dwRunTick = unchecked(now - 1),
            m_dwSearchTime = int.MaxValue,
            m_dwSearchTick = now,
            m_nProcessRunCount = 0
        };
    }

    private static MonGenInfo Spawn(params TBaseObject[] monsters) => new()
    {
        CertList = monsters.ToList(),
        CertCount = monsters.Length
    };

    private static bool Process(UserEngine engine, int currentTick)
    {
        return (bool)(ProcessScheduled.Invoke(engine, new object[] { currentTick, currentTick, currentTick }) ?? false);
    }

    private static void WithAuthorityEnvironment(Action action)
    {
        string modeName = MonsterAiSchedulerRollout.ModeEnvironmentVariable;
        string maxName = MonsterAiSchedulerRollout.MaxMonstersEnvironmentVariable;
        string dispatchName = MonsterAiSchedulerRollout.MaxDispatchesEnvironmentVariable;
        string? previousMode = Environment.GetEnvironmentVariable(modeName);
        string? previousMax = Environment.GetEnvironmentVariable(maxName);
        string? previousDispatch = Environment.GetEnvironmentVariable(dispatchName);
        try
        {
            Environment.SetEnvironmentVariable(modeName, "Authority");
            Environment.SetEnvironmentVariable(maxName, null);
            Environment.SetEnvironmentVariable(dispatchName, "8192");
            action();
        }
        finally
        {
            Environment.SetEnvironmentVariable(modeName, previousMode);
            Environment.SetEnvironmentVariable(maxName, previousMax);
            Environment.SetEnvironmentVariable(dispatchName, previousDispatch);
        }
    }

    private sealed class CountingAnimalObject : AnimalObject
    {
        public int RunCount { get; private set; }

        public override void Run()
        {
            RunCount++;
        }

        public override void SearchViewRange()
        {
        }

        public override void SearchViewRange_Death()
        {
        }
    }
}
