using GameSvr.Simulation;
using SystemModule;

namespace GameSvr
{
    public partial class UserEngine
    {
        private readonly record struct MonsterAiBinding(
            AnimalObject Monster,
            MonGenInfo Spawn,
            MonsterAiScheduleHandle Handle);

        private readonly object _monsterAiSchedulerSync = new();
        private MonsterAiSchedulerRollout _monsterAiSchedulerRollout;
        private MonsterAiFrequencyScheduler _monsterAiScheduler;
        private Dictionary<int, MonsterAiBinding> _monsterAiBindings;
        private bool _monsterAiSchedulerBootstrapped;
        private bool _monsterAiSchedulerFallback;
        private string _monsterAiSchedulerFallbackReason = string.Empty;
        private uint _monsterAiLastRawTick;
        private long _monsterAiNowMilliseconds;
        private bool _monsterAiHasRawTick;
        private long _monsterAiDispatches;
        private long _monsterAiEventWakes;
        private long _monsterAiFallbacks;

        public MonsterAiSchedulerMode EffectiveMonsterAiSchedulerMode =>
            _monsterAiSchedulerFallback ? MonsterAiSchedulerMode.Disabled : _monsterAiSchedulerRollout.Mode;

        public int MonsterAiScheduledMonsters => _monsterAiScheduler?.Count ?? 0;
        public long MonsterAiDispatches => Interlocked.Read(ref _monsterAiDispatches);
        public long MonsterAiEventWakes => Interlocked.Read(ref _monsterAiEventWakes);
        public long MonsterAiSchedulerFallbacks => Interlocked.Read(ref _monsterAiFallbacks);
        public string MonsterAiSchedulerFallbackReason => _monsterAiSchedulerFallbackReason;

        private void InitializeMonsterAiScheduler()
        {
            _monsterAiSchedulerRollout = MonsterAiSchedulerRollout.FromEnvironment();
            if (_monsterAiSchedulerRollout.Mode == MonsterAiSchedulerMode.Disabled) return;
            _monsterAiScheduler = new MonsterAiFrequencyScheduler(_monsterAiSchedulerRollout.MaxMonsters);
            _monsterAiBindings = new Dictionary<int, MonsterAiBinding>(_monsterAiSchedulerRollout.MaxMonsters);
        }

        private bool TryProcessScheduledMonsters(int runTick, int currentTick, int processStartTick)
        {
            if (EffectiveMonsterAiSchedulerMode != MonsterAiSchedulerMode.Authority || _monsterAiScheduler == null)
                return false;

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_monsterAiSchedulerSync, 75, "GameSvr/UsrSystem/UsrEngn.MonsterAiScheduler.cs :: _monsterAiSchedulerSync"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    ExtendMonsterAiTick(currentTick);
                    if (!EnsureMonsterAiSchedulerBootstrapped(currentTick)) return false;
                }
            }

            var processed = 0;
            while (processed < _monsterAiSchedulerRollout.MaxDispatchesPerTick)
            {
                MonsterAiDispatch dispatch;
                MonsterAiBinding binding;
                using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_monsterAiSchedulerSync, 75, "GameSvr/UsrSystem/UsrEngn.MonsterAiScheduler.cs :: _monsterAiSchedulerSync"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        if (!_monsterAiScheduler.TryDequeueDue(_monsterAiNowMilliseconds, out dispatch)) break;
                        if (!_monsterAiBindings.TryGetValue(dispatch.Handle.ObjectId, out binding) ||
                            binding.Handle != dispatch.Handle)
                        {
                            FallBackMonsterAiScheduler("AI scheduler binding validation failed.");
                            return true;
                        }
                    }
                }

                bool removed = ProcessScheduledMonster(binding.Monster, binding.Spawn, runTick, currentTick);
                using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_monsterAiSchedulerSync, 75, "GameSvr/UsrSystem/UsrEngn.MonsterAiScheduler.cs :: _monsterAiSchedulerSync"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        if (removed)
                        {
                            RemoveMonsterAiBinding(binding);
                        }
                        else
                        {
                            MonsterAiFrequency frequency = ClassifyMonsterAi(binding.Monster);
                            long delay = ComputeMonsterAiDelay(binding.Monster, currentTick, frequency);
                            if (!_monsterAiScheduler.Complete(binding.Handle, _monsterAiNowMilliseconds, frequency, delay))
                            {
                                FallBackMonsterAiScheduler("AI scheduler completion validation failed.");
                                return true;
                            }
                        }
                    }
                }

                processed++;
                Interlocked.Increment(ref _monsterAiDispatches);
                if (unchecked(HUtil32.GetTickCount() - processStartTick) > M2Share.g_dwMonLimit) break;
            }

            nMonsterCount = _monsterAiBindings.Count;
            nMonsterProcessPostion = 0;
            m_nMonGenListPosition = 0;
            m_nMonGenCertListPosition = 0;
            return true;
        }

        private void ProcessMonsterAiSchedulerShadow()
        {
            if (EffectiveMonsterAiSchedulerMode != MonsterAiSchedulerMode.Shadow || _monsterAiScheduler == null) return;
            int currentTick = WorldTickSnapshotContext.Current.TickCount;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_monsterAiSchedulerSync, 75, "GameSvr/UsrSystem/UsrEngn.MonsterAiScheduler.cs :: _monsterAiSchedulerSync"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    ExtendMonsterAiTick(currentTick);
                    if (!EnsureMonsterAiSchedulerBootstrapped(currentTick)) return;
                    for (var spawnIndex = 0; spawnIndex < m_MonGenList.Count; spawnIndex++)
                    {
                        MonGenInfo spawn = m_MonGenList[spawnIndex];
                        if (spawn?.CertList == null) continue;
                        for (var monsterIndex = 0; monsterIndex < spawn.CertList.Count; monsterIndex++)
                        {
                            if (spawn.CertList[monsterIndex] is AnimalObject monster)
                                RegisterMonsterAiCore(monster, spawn, currentTick);
                        }
                    }

                    var dispatched = 0;
                    while (dispatched < _monsterAiSchedulerRollout.MaxDispatchesPerTick &&
                           _monsterAiScheduler.TryDequeueDue(_monsterAiNowMilliseconds, out MonsterAiDispatch dispatch))
                    {
                        if (!_monsterAiBindings.TryGetValue(dispatch.Handle.ObjectId, out MonsterAiBinding binding))
                        {
                            FallBackMonsterAiScheduler("AI scheduler shadow binding was missing.");
                            return;
                        }
                        MonsterAiFrequency frequency = ClassifyMonsterAi(binding.Monster);
                        long delay = ComputeMonsterAiDelay(binding.Monster, currentTick, frequency);
                        if (!_monsterAiScheduler.Complete(dispatch.Handle, _monsterAiNowMilliseconds, frequency, delay))
                        {
                            FallBackMonsterAiScheduler("AI scheduler shadow completion failed.");
                            return;
                        }
                        dispatched++;
                    }
                }
            }
        }

        private bool EnsureMonsterAiSchedulerBootstrapped(int currentTick)
        {
            if (_monsterAiSchedulerBootstrapped) return true;
            for (var spawnIndex = 0; spawnIndex < m_MonGenList.Count; spawnIndex++)
            {
                MonGenInfo spawn = m_MonGenList[spawnIndex];
                if (spawn?.CertList == null) continue;
                for (var monsterIndex = 0; monsterIndex < spawn.CertList.Count; monsterIndex++)
                {
                    if (spawn.CertList[monsterIndex] is not AnimalObject monster) continue;
                    if (!RegisterMonsterAiCore(monster, spawn, currentTick))
                    {
                        FallBackMonsterAiScheduler("AI scheduler capacity was exhausted during bootstrap.");
                        return false;
                    }
                }
            }
            _monsterAiSchedulerBootstrapped = true;
            return true;
        }

        private void RegisterMonsterAi(TBaseObject actor, MonGenInfo spawn)
        {
            if (actor is not AnimalObject monster || _monsterAiScheduler == null || _monsterAiSchedulerFallback) return;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_monsterAiSchedulerSync, 75, "GameSvr/UsrSystem/UsrEngn.MonsterAiScheduler.cs :: _monsterAiSchedulerSync"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    int currentTick = WorldTickSnapshotContext.BusinessTickCount;
                    ExtendMonsterAiTick(currentTick);
                    if (!RegisterMonsterAiCore(monster, spawn, currentTick))
                        FallBackMonsterAiScheduler("AI scheduler capacity was exhausted while registering a monster.");
                }
            }
        }

        private bool RegisterMonsterAiCore(AnimalObject monster, MonGenInfo spawn, int currentTick)
        {
            if (monster == null || monster.ObjectId <= 0) return false;
            if (_monsterAiBindings.TryGetValue(monster.ObjectId, out MonsterAiBinding existing))
                return ReferenceEquals(existing.Monster, monster) && ReferenceEquals(existing.Spawn, spawn);

            MonsterAiFrequency frequency = ClassifyMonsterAi(monster);
            long delay = ComputeMonsterAiDelay(monster, currentTick, frequency);
            if (!_monsterAiScheduler.TryRegister(
                    monster.ObjectId,
                    _monsterAiNowMilliseconds,
                    frequency,
                    delay,
                    out MonsterAiScheduleHandle handle))
                return false;
            _monsterAiBindings.Add(monster.ObjectId, new MonsterAiBinding(monster, spawn, handle));
            return true;
        }

        internal void WakeMonsterAi(TBaseObject actor)
        {
            if (actor is not AnimalObject monster || _monsterAiScheduler == null || _monsterAiSchedulerFallback) return;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_monsterAiSchedulerSync, 75, "GameSvr/UsrSystem/UsrEngn.MonsterAiScheduler.cs :: _monsterAiSchedulerSync"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (!_monsterAiBindings.TryGetValue(monster.ObjectId, out MonsterAiBinding binding)) return;
                    if (_monsterAiScheduler.Wake(binding.Handle, _monsterAiNowMilliseconds))
                        Interlocked.Increment(ref _monsterAiEventWakes);
                }
            }
        }

        private bool ProcessScheduledMonster(
            AnimalObject monster,
            MonGenInfo spawn,
            int runTick,
            int currentTick)
        {
            if (monster.m_boGhost)
            {
                if (unchecked(currentTick - monster.m_dwGhostTick) <= 5 * 60 * 1000) return false;
                int index = spawn?.CertList?.IndexOf(monster) ?? -1;
                if (index >= 0)
                {
                    spawn.CertList.RemoveAt(index);
                    spawn.CertCount--;
                }
                return true;
            }

            if (unchecked(currentTick - monster.m_dwRunTick) <= monster.m_nRunTime) return false;
            monster.m_dwRunTick = runTick;
            if (monster.m_boDeath && monster.m_boCanReAlive && monster.m_boInvisible && monster.m_pMonGen != null &&
                unchecked(currentTick - monster.m_dwReAliveTick) > ProcessMonsters_GetZenTime(monster.m_pMonGen.dwZenTime) &&
                monster.ReAliveEx(monster.m_pMonGen))
            {
                monster.m_dwReAliveTick = currentTick;
            }

            int processMonsterInterval = WorldTickSnapshotContext.IsActive
                ? WorldTickSnapshotContext.Current.ProcessMonsterInterval
                : M2Share.g_Config.nProcessMonsterInterval;
            if (!monster.m_boIsVisibleActive &&
                monster.m_nProcessRunCount < processMonsterInterval)
            {
                monster.m_nProcessRunCount++;
                return false;
            }

            if (unchecked(currentTick - monster.m_dwSearchTick) > monster.m_dwSearchTime)
            {
                monster.m_dwSearchTick = currentTick;
                if (!monster.m_boDeath)
                    monster.SearchViewRange();
                else
                    monster.SearchViewRange_Death();
            }
            monster.m_nProcessRunCount = 0;
            monster.Run();
            return false;
        }

        private static MonsterAiFrequency ClassifyMonsterAi(AnimalObject monster)
        {
            if (monster.m_boGhost) return MonsterAiFrequency.OneSecond;
            if (monster.m_boDeath) return MonsterAiFrequency.OneSecond;
            if ((monster.m_MsgList?.Count ?? 0) > 0 || monster.m_boRunAwayMode)
                return MonsterAiFrequency.EveryTick;
            if (monster.m_TargetCret != null)
                return monster.m_boIsVisibleActive ? MonsterAiFrequency.EveryTick : MonsterAiFrequency.HundredMilliseconds;
            return monster.m_boIsVisibleActive
                ? MonsterAiFrequency.FiveHundredMilliseconds
                : MonsterAiFrequency.EventDriven;
        }

        private long ComputeMonsterAiDelay(AnimalObject monster, int currentTick, MonsterAiFrequency frequency)
        {
            int cadence = frequency == MonsterAiFrequency.EventDriven
                ? 1000
                : MonsterAiFrequencyScheduler.CadenceMilliseconds(
                    frequency,
                    _monsterAiSchedulerRollout.WorldTickMilliseconds);
            cadence = Math.Max(cadence, GetMinimumMonsterAiCadenceForMap(monster));
            int elapsed = unchecked(currentTick - monster.m_dwRunTick);
            int remaining = elapsed > monster.m_nRunTime ? 0 : Math.Max(0, monster.m_nRunTime - elapsed + 1);
            return Math.Max(cadence, remaining);
        }

        private void RemoveMonsterAiBinding(MonsterAiBinding binding)
        {
            _monsterAiScheduler.Unregister(binding.Handle);
            _monsterAiBindings.Remove(binding.Monster.ObjectId);
        }

        private void ExtendMonsterAiTick(int rawTick)
        {
            uint current = unchecked((uint)rawTick);
            if (!_monsterAiHasRawTick)
            {
                _monsterAiHasRawTick = true;
                _monsterAiLastRawTick = current;
                _monsterAiNowMilliseconds = current;
                return;
            }
            uint delta = unchecked(current - _monsterAiLastRawTick);
            if (delta > int.MaxValue) return;
            _monsterAiNowMilliseconds = checked(_monsterAiNowMilliseconds + delta);
            _monsterAiLastRawTick = current;
        }

        private void FallBackMonsterAiScheduler(string reason)
        {
            if (_monsterAiSchedulerFallback) return;
            _monsterAiSchedulerFallback = true;
            _monsterAiSchedulerFallbackReason = reason;
            Interlocked.Increment(ref _monsterAiFallbacks);
            M2Share.ErrorMessage($"Monster AI scheduler fell back to legacy scan: {reason}");
        }
    }
}
