namespace GameSvr.Scripting
{
    public sealed class MonsterRespawnRequest
    {
        public MonsterRespawnRequest(
            Envirnoment map,
            MonGenInfo monGen,
            int currentTick,
            int desiredCount,
            int spawnCount,
            int delayMilliseconds)
        {
            Map = map;
            MonGen = monGen ?? throw new ArgumentNullException(nameof(monGen));
            CurrentTick = currentTick;
            DesiredCount = Math.Max(0, desiredCount);
            SpawnCount = Math.Max(0, spawnCount);
            DelayMilliseconds = Math.Max(0, delayMilliseconds);
        }

        public Envirnoment Map { get; }
        public MonGenInfo MonGen { get; }
        public string MapName => MonGen.sMapName ?? string.Empty;
        public string MonsterName => MonGen.sMonName ?? string.Empty;
        public int CurrentTick { get; }
        public int CurrentCount => Math.Max(0, MonGen.nActiveCount);
        public int DesiredCount { get; set; }
        public int SpawnCount { get; set; }
        public int DelayMilliseconds { get; set; }
        public ScriptHookResult Decision { get; set; } = ScriptHookResult.Continue;

        internal void Normalize()
        {
            DesiredCount = Math.Max(0, DesiredCount);
            SpawnCount = Math.Max(0, SpawnCount);
            DelayMilliseconds = Math.Max(0, DelayMilliseconds);
        }
    }

    public sealed class MonsterRespawnResult
    {
        public MonsterRespawnResult(
            Envirnoment map,
            MonGenInfo monGen,
            int currentTick,
            int desiredCount,
            int spawnRequestedCount,
            int spawnedCount,
            int delayMilliseconds,
            int nextStartTick,
            int countBefore,
            int countAfter,
            bool success,
            bool executedLegacy,
            ScriptHookResult decision)
        {
            Map = map;
            MonGen = monGen ?? throw new ArgumentNullException(nameof(monGen));
            CurrentTick = currentTick;
            DesiredCount = Math.Max(0, desiredCount);
            SpawnRequestedCount = Math.Max(0, spawnRequestedCount);
            SpawnedCount = Math.Max(0, spawnedCount);
            DelayMilliseconds = Math.Max(0, delayMilliseconds);
            NextStartTick = nextStartTick;
            CountBefore = Math.Max(0, countBefore);
            CountAfter = Math.Max(0, countAfter);
            Success = success;
            ExecutedLegacy = executedLegacy;
            Decision = decision;
        }

        public Envirnoment Map { get; }
        public MonGenInfo MonGen { get; }
        public string MapName => MonGen.sMapName ?? string.Empty;
        public string MonsterName => MonGen.sMonName ?? string.Empty;
        public int CurrentTick { get; }
        public int DesiredCount { get; }
        public int SpawnRequestedCount { get; }
        public int SpawnedCount { get; }
        public int DelayMilliseconds { get; }
        public int NextStartTick { get; }
        public int CountBefore { get; }
        public int CountAfter { get; }
        public bool Success { get; }
        public bool ExecutedLegacy { get; }
        public ScriptHookResult Decision { get; }
    }
}
