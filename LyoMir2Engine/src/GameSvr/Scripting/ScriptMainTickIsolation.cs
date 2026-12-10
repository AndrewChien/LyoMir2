using System.Threading;

namespace GameSvr.Scripting
{
    public sealed class ScriptMainTickIsolationException : InvalidOperationException
    {
        public ScriptMainTickIsolationException(string operation)
            : base("主 Tick 禁止动态编译脚本: " + (operation ?? string.Empty))
        {
            Operation = operation ?? string.Empty;
        }

        public string Operation { get; }
    }

    public sealed class WorldDatabaseIoRejectedException : InvalidOperationException
    {
        public WorldDatabaseIoRejectedException(string operation)
            : base("世界 Tick 禁止同步数据库 I/O: " + (operation ?? string.Empty))
        {
            Operation = operation ?? string.Empty;
        }

        public string Operation { get; }
    }

    public static class ScriptMainTickIsolation
    {
        [ThreadStatic]
        private static int _worldTickDepth;

        public static bool IsInWorldTick => _worldTickDepth > 0;

        public static bool IsEnabled => M2Share.g_Config?.ScriptsMainTickIsolationEnabled ?? true;

        public static bool ShouldIsolateCurrentTick => IsEnabled && IsInWorldTick;

        public static Scope EnterWorldTick()
        {
            _worldTickDepth++;
            return new Scope(true);
        }

        public static void RejectDynamicCompilation(string operation)
        {
            if (!ShouldIsolateCurrentTick)
            {
                return;
            }

            ScriptMainTickIsolationMetrics.RecordDynamicCompilationRejected();
            throw new ScriptMainTickIsolationException(operation);
        }

        public static void RejectDatabaseIo(string operation)
        {
            if (!IsInWorldTick)
            {
                return;
            }

            ScriptMainTickIsolationMetrics.RecordDatabaseIoRejected();
            throw new WorldDatabaseIoRejectedException(operation);
        }

        public readonly struct Scope : IDisposable
        {
            private readonly bool _entered;

            internal Scope(bool entered)
            {
                _entered = entered;
            }

            public void Dispose()
            {
                if (!_entered)
                {
                    return;
                }

                if (_worldTickDepth > 0)
                {
                    _worldTickDepth--;
                }
            }
        }
    }

    public sealed class ScriptMainTickIsolationSnapshot
    {
        public long DynamicCompilationRejected { get; init; }
        public long DatabaseIoRejected { get; init; }
        public long LegacyTextScanRejected { get; init; }
        public long TemplateHits { get; init; }
        public long TemplateMisses { get; init; }
        public long TemplatesPublished { get; init; }
        public long TemplateEvictions { get; init; }
        public long ReloadRequestsAccepted { get; init; }
        public long ReloadRequestsRejected { get; init; }
        public long ReloadCompleted { get; init; }
        public long ReloadFailed { get; init; }
        public int TemplateCount { get; init; }
    }

    public static class ScriptMainTickIsolationMetrics
    {
        private static long _dynamicCompilationRejected;
        private static long _databaseIoRejected;
        private static long _legacyTextScanRejected;
        private static long _templateHits;
        private static long _templateMisses;
        private static long _templatesPublished;
        private static long _templateEvictions;
        private static long _reloadRequestsAccepted;
        private static long _reloadRequestsRejected;
        private static long _reloadCompleted;
        private static long _reloadFailed;

        internal static void RecordDynamicCompilationRejected() => Interlocked.Increment(ref _dynamicCompilationRejected);
        internal static void RecordDatabaseIoRejected() => Interlocked.Increment(ref _databaseIoRejected);
        internal static void RecordLegacyTextScanRejected() => Interlocked.Increment(ref _legacyTextScanRejected);
        internal static void RecordTemplateHit() => Interlocked.Increment(ref _templateHits);
        internal static void RecordTemplateMiss() => Interlocked.Increment(ref _templateMisses);
        internal static void RecordTemplatePublished() => Interlocked.Increment(ref _templatesPublished);
        internal static void RecordTemplateEviction() => Interlocked.Increment(ref _templateEvictions);
        internal static void RecordReloadRequestAccepted() => Interlocked.Increment(ref _reloadRequestsAccepted);
        internal static void RecordReloadRequestRejected() => Interlocked.Increment(ref _reloadRequestsRejected);
        internal static void RecordReloadCompleted() => Interlocked.Increment(ref _reloadCompleted);
        internal static void RecordReloadFailed() => Interlocked.Increment(ref _reloadFailed);

        public static ScriptMainTickIsolationSnapshot Snapshot()
        {
            return new ScriptMainTickIsolationSnapshot
            {
                DynamicCompilationRejected = Volatile.Read(ref _dynamicCompilationRejected),
                DatabaseIoRejected = Volatile.Read(ref _databaseIoRejected),
                LegacyTextScanRejected = Volatile.Read(ref _legacyTextScanRejected),
                TemplateHits = Volatile.Read(ref _templateHits),
                TemplateMisses = Volatile.Read(ref _templateMisses),
                TemplatesPublished = Volatile.Read(ref _templatesPublished),
                TemplateEvictions = Volatile.Read(ref _templateEvictions),
                ReloadRequestsAccepted = Volatile.Read(ref _reloadRequestsAccepted),
                ReloadRequestsRejected = Volatile.Read(ref _reloadRequestsRejected),
                ReloadCompleted = Volatile.Read(ref _reloadCompleted),
                ReloadFailed = Volatile.Read(ref _reloadFailed),
                TemplateCount = LegacyScriptTemplateCache.Count
            };
        }

        internal static void ResetForTests()
        {
            Interlocked.Exchange(ref _dynamicCompilationRejected, 0);
            Interlocked.Exchange(ref _databaseIoRejected, 0);
            Interlocked.Exchange(ref _legacyTextScanRejected, 0);
            Interlocked.Exchange(ref _templateHits, 0);
            Interlocked.Exchange(ref _templateMisses, 0);
            Interlocked.Exchange(ref _templatesPublished, 0);
            Interlocked.Exchange(ref _templateEvictions, 0);
            Interlocked.Exchange(ref _reloadRequestsAccepted, 0);
            Interlocked.Exchange(ref _reloadRequestsRejected, 0);
            Interlocked.Exchange(ref _reloadCompleted, 0);
            Interlocked.Exchange(ref _reloadFailed, 0);
        }
    }
}
