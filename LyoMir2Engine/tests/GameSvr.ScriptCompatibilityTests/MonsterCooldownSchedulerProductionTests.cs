﻿using GameSvr.Simulation;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class MonsterCooldownSchedulerProductionTests
{
    [Fact]
    public void AuthorityHostHydratesAttackCooldownFromTimerWheelWithoutLegacyCooldownSweep()
    {
        string modeName = MonsterCooldownSchedulerRollout.ModeEnvironmentVariable;
        string bucketsName = MonsterCooldownSchedulerRollout.BucketCountEnvironmentVariable;
        string resolutionName = MonsterCooldownSchedulerRollout.ResolutionEnvironmentVariable;
        string? previousMode = Environment.GetEnvironmentVariable(modeName);
        string? previousBuckets = Environment.GetEnvironmentVariable(bucketsName);
        string? previousResolution = Environment.GetEnvironmentVariable(resolutionName);
        try
        {
            Environment.SetEnvironmentVariable(modeName, "Authority");
            Environment.SetEnvironmentVariable(bucketsName, "64");
            Environment.SetEnvironmentVariable(resolutionName, "20");
            using var host = new MonsterEcsShadowHost(
                new List<TMonInfo>
                {
                    new()
                    {
                        sName = "稻草人",
                        wLevel = 1,
                        wHP = 100,
                        wAttackSpeed = 500,
                        wWalkWait = 500,
                        wWalkSpeed = 250,
                        wCoolEye = 12
                    }
                },
                new MonsterEcsRolloutOptions(MonsterEcsRolloutMode.Authority, 8, 8));
            var monster = new AnimalObject
            {
                m_sCharName = "稻草人",
                m_sMapName = "0",
                m_nCurrX = 10,
                m_nCurrY = 10,
                m_nTargetX = 10,
                m_nTargetY = 10,
                m_WAbil = new TAbility { HP = 100, MaxHP = 100 },
                m_nNextHitTime = 500,
                m_dwHitTick = 900
            };
            var spawn = new MonGenInfo
            {
                nX = 10,
                nY = 10,
                nRange = 8,
                CertList = new List<TBaseObject> { monster }
            };
            var spawns = new List<MonGenInfo> { spawn };

            Assert.True(host.BeginAuthorityTick(spawns, 1_000));
            Assert.True(host.CompleteAuthorityTick(spawns, 1_000).Matched);
            Assert.Equal(MonsterCooldownSchedulerMode.Authority, host.EffectiveCooldownSchedulerMode);
            Assert.Equal(1, host.CooldownSchedulerMetrics.Scheduled);

            monster.m_dwHitTick = 1;
            Assert.True(host.BeginAuthorityTick(spawns, 1_100));
            Assert.Equal(900, monster.m_dwHitTick);
            Assert.Equal(0, host.CooldownSchedulerMetrics.LegacyEntitiesScanned);
            Assert.True(host.CooldownSchedulerMetrics.BucketsVisited > 0);
            Assert.True(host.CompleteAuthorityTick(spawns, 1_100).Matched);

            monster.m_dwHitTick = 1;
            Assert.True(host.BeginAuthorityTick(spawns, 1_400));
            Assert.Equal(900, monster.m_dwHitTick);
            Assert.Equal(0, host.CooldownSchedulerMetrics.Expired);
            Assert.Equal(0, host.CooldownSchedulerMetrics.LegacyEntitiesScanned);
            Assert.True(host.CompleteAuthorityTick(spawns, 1_400).Matched);

            monster.m_dwHitTick = 1;
            Assert.True(host.BeginAuthorityTick(spawns, 1_401));
            Assert.Equal(900, monster.m_dwHitTick);
            Assert.Equal(1, host.CooldownSchedulerMetrics.Expired);
            Assert.Equal(0, host.CooldownSchedulerMetrics.LegacyEntitiesScanned);
            Assert.True(host.CompleteAuthorityTick(spawns, 1_401).Matched);
        }
        finally
        {
            Environment.SetEnvironmentVariable(modeName, previousMode);
            Environment.SetEnvironmentVariable(bucketsName, previousBuckets);
            Environment.SetEnvironmentVariable(resolutionName, previousResolution);
        }
    }
}
