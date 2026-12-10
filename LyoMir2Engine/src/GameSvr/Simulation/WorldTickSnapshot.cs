using SystemModule;

namespace GameSvr;

internal readonly struct WorldTickSnapshot
{
    private const int DefaultReloadApplyLimit = 64;
    private const int DefaultDeferredEventLimit = 64;

    private WorldTickSnapshot(
        long worldTick,
        int tickCount,
        DateTime utcNow,
        int txtScriptsReloadMaxApplyPerTick,
        int scriptsDeferredEventsMaxPerWorldTick,
        int showLineNoticeTime,
        int lineNoticeColor,
        int saveHumanRecordTime,
        int humanFreeDelayTime,
        int regenMonstersTime,
        int processMonsterInterval,
        bool ventureServer,
        int monsterGenerationRate,
        int consoleShowUserCountTime,
        int clearDropOnFloorItemTime)
    {
        WorldTick = worldTick;
        TickCount = tickCount;
        UtcNow = utcNow;
        TxtScriptsReloadMaxApplyPerTick = txtScriptsReloadMaxApplyPerTick;
        ScriptsDeferredEventsMaxPerWorldTick = scriptsDeferredEventsMaxPerWorldTick;
        ShowLineNoticeTime = showLineNoticeTime;
        LineNoticeColor = lineNoticeColor;
        SaveHumanRecordTime = saveHumanRecordTime;
        HumanFreeDelayTime = humanFreeDelayTime;
        RegenMonstersTime = regenMonstersTime;
        ProcessMonsterInterval = processMonsterInterval;
        VentureServer = ventureServer;
        MonsterGenerationRate = monsterGenerationRate;
        ConsoleShowUserCountTime = consoleShowUserCountTime;
        ClearDropOnFloorItemTime = clearDropOnFloorItemTime;
    }

    public long WorldTick { get; }

    public int TickCount { get; }

    public DateTime UtcNow { get; }

    public int TxtScriptsReloadMaxApplyPerTick { get; }

    public int ScriptsDeferredEventsMaxPerWorldTick { get; }

    public int ShowLineNoticeTime { get; }

    public int LineNoticeColor { get; }

    public int SaveHumanRecordTime { get; }

    public int HumanFreeDelayTime { get; }

    public int RegenMonstersTime { get; }

    public int ProcessMonsterInterval { get; }

    public bool VentureServer { get; }

    public int MonsterGenerationRate { get; }

    public int ConsoleShowUserCountTime { get; }

    public int ClearDropOnFloorItemTime { get; }

    public static WorldTickSnapshot Capture(long worldTick, GameSvrConfig config)
    {
        return Create(worldTick, HUtil32.GetTickCount(), DateTime.UtcNow, config);
    }

    internal static WorldTickSnapshot Create(
        long worldTick,
        int tickCount,
        DateTime utcNow,
        GameSvrConfig config)
    {
        return new WorldTickSnapshot(
            worldTick,
            tickCount,
            utcNow,
            Math.Max(1, config?.TxtScriptsReloadMaxApplyPerTick ?? DefaultReloadApplyLimit),
            Math.Max(1, config?.ScriptsDeferredEventsMaxPerWorldTick ?? DefaultDeferredEventLimit),
            config?.dwShowLineNoticeTime ?? 0,
            config?.nLineNoticeColor ?? 0,
            config?.dwSaveHumanRcdTime ?? 0,
            config?.dwHumanFreeDelayTime ?? 0,
            config?.dwRegenMonstersTime ?? 0,
            config?.nProcessMonsterInterval ?? 0,
            config?.boVentureServer ?? false,
            config?.nMonGenRate ?? 0,
            config?.dwConsoleShowUserCountTime ?? 0,
            config?.dwClearDropOnFloorItemTime ?? 0);
    }
}

internal static class WorldTickSnapshotContext
{
    [ThreadStatic]
    private static WorldTickSnapshot _current;

    [ThreadStatic]
    private static int _depth;

    public static bool IsActive => _depth > 0;

    public static WorldTickSnapshot Current => _depth > 0
        ? _current
        : throw new InvalidOperationException("A world tick snapshot is not active on the current thread.");

    public static int BusinessTickCount => _depth > 0
        ? _current.TickCount
        : HUtil32.GetTickCount();

    public static DateTime BusinessUtcNow => _depth > 0
        ? _current.UtcNow
        : DateTime.UtcNow;

    public static Scope Enter(WorldTickSnapshot snapshot)
    {
        WorldTickSnapshot previous = _current;
        int previousDepth = _depth;
        _current = snapshot;
        _depth = previousDepth + 1;
        return new Scope(previous, previousDepth);
    }

    private static void Restore(WorldTickSnapshot previous, int previousDepth)
    {
        _current = previous;
        _depth = previousDepth;
    }

    internal readonly struct Scope : IDisposable
    {
        private readonly WorldTickSnapshot _previous;
        private readonly int _previousDepth;

        internal Scope(WorldTickSnapshot previous, int previousDepth)
        {
            _previous = previous;
            _previousDepth = previousDepth;
        }

        public void Dispose()
        {
            Restore(_previous, _previousDepth);
        }
    }
}
