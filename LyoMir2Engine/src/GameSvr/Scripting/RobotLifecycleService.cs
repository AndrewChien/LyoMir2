using SystemModule;
using SystemModule.Common;

namespace GameSvr.Scripting;

internal static class RobotLifecycleFeature
{
    internal const string EnvironmentVariable = "LYOMIR2_ROBOT_LIFECYCLE_SERVICE";

    internal static bool IsEnabled => Environment.GetEnvironmentVariable(EnvironmentVariable)?.Trim().ToLowerInvariant() switch
    {
        "0" => false,
        "false" => false,
        "off" => false,
        _ => true
    };
}

internal sealed record RobotLifecyclePersistenceResult(
    RobotPlayerRuntimeStateResult RuntimeState,
    RobotPlayerCharacterStateResult CharacterState)
{
    internal RobotPlayerRuntimeStateResult MergeCharacterResult()
    {
        foreach (string warning in CharacterState.Warnings)
        {
            RuntimeState.AddWarning(warning);
        }

        foreach (string error in CharacterState.Errors)
        {
            RuntimeState.AddError(error);
        }

        return RuntimeState;
    }
}

internal readonly record struct RobotLifecycleSnapshot(
    bool UnifiedServiceEnabled,
    bool RuntimeStateDirty,
    long LastRuntimeSaveTick,
    long QueueOperations,
    long RuntimeRestoreOperations,
    long RuntimeSaveOperations,
    long CharacterLoadOperations,
    RobotPlayerConfigHotReloadStatus HotReload);

/// <summary>
/// 进程内假人的生命周期编排边界。自动登录、配置热重载、运行态/完整角色快照的生产入口
/// 统一通过本服务协调；旧静态服务继续作为兼容实现内核，待后续稳定阶段删除重复外壳。
/// </summary>
internal sealed partial class RobotLifecycleService : IDisposable
{
    private const int RuntimeStateAutoSaveIntervalMilliseconds = 30_000;
    private const int RuntimeStateDirtySaveIntervalMilliseconds = 5_000;

    private readonly UserEngine _engine;
    private readonly bool _unifiedServiceEnabled;
    private readonly BoundedSerialExecutor _operationExecutor = new(64);
    private readonly RobotConfigHotReloadMonitor _configHotReloadMonitor;
    private long _lastRuntimeStateSaveTick;
    private int _runtimeStateDirty;
    private long _queueOperations;
    private long _runtimeRestoreOperations;
    private long _runtimeSaveOperations;
    private long _characterLoadOperations;
    private int _disposed;

    internal RobotLifecycleService(UserEngine engine)
    {
        _engine = engine ?? throw new ArgumentNullException(nameof(engine));
        _unifiedServiceEnabled = RobotLifecycleFeature.IsEnabled;
        _configHotReloadMonitor = new RobotConfigHotReloadMonitor(engine);
    }

    internal bool UnifiedServiceEnabled => _unifiedServiceEnabled;

    internal int QueueDummyRobots(string mapName, short x, short y, int count, bool startAiThread = true)
    {
        return Execute(() =>
        {
            int queued = QueueDummyRobotsCore(mapName, x, y, count, startAiThread);
            Interlocked.Increment(ref _queueOperations);
            return queued;
        });
    }

    internal AutoLoginRobotQueueResult QueueConfiguredRobots(AutoLoginRobotQueueOptions options = null)
    {
        return Execute(() =>
        {
            AutoLoginRobotQueueResult result = QueueConfiguredRobotsCore(options ?? new AutoLoginRobotQueueOptions());
            Interlocked.Increment(ref _queueOperations);
            return result;
        });
    }

    internal RobotPlayerRuntimeStateResult RestoreRuntimeState(
        string filePath = null,
        RobotPlayerRuntimeStateOptions options = null)
    {
        return Execute(() =>
        {
            RobotPlayerRuntimeStateResult result = RobotRuntimeStateStore.RestoreToQueue(filePath, options, _engine);
            Interlocked.Increment(ref _runtimeRestoreOperations);
            return result;
        });
    }

    internal RobotPlayerRuntimeStateResult SaveRuntimeState(string filePath = null)
    {
        return Execute(() =>
        {
            RobotPlayerRuntimeStateResult result = RobotRuntimeStateStore.Save(filePath, _engine);
            Interlocked.Increment(ref _runtimeSaveOperations);
            return result;
        });
    }

    internal RobotLifecyclePersistenceResult SaveRuntimeAndCharacterState(
        string runtimeStateFilePath = null,
        string characterStateFilePath = null)
    {
        return Execute(() =>
        {
            RobotPlayerRuntimeStateResult runtime = RobotRuntimeStateStore.Save(runtimeStateFilePath, _engine);
            RobotPlayerCharacterStateResult character = RobotCharacterStateStore.Save(characterStateFilePath, _engine);
            Interlocked.Increment(ref _runtimeSaveOperations);
            return new RobotLifecyclePersistenceResult(runtime, character);
        });
    }

    internal RobotPlayerRuntimeStateResult FlushRuntimeStateSnapshot(bool force = false)
    {
        return Execute(() =>
        {
            long now = HUtil32.GetTickCount();
            long elapsed = unchecked(now - Volatile.Read(ref _lastRuntimeStateSaveTick));
            bool hasRobots = _engine.AILogonQueueCount + _engine.AIPlayObjectCount > 0;
            bool dirty = Volatile.Read(ref _runtimeStateDirty) != 0;
            if (!force)
            {
                if (!dirty && (!hasRobots || elapsed < RuntimeStateAutoSaveIntervalMilliseconds))
                {
                    return null;
                }

                if (dirty && elapsed < RuntimeStateDirtySaveIntervalMilliseconds)
                {
                    return null;
                }
            }

            Volatile.Write(ref _lastRuntimeStateSaveTick, now);
            Volatile.Write(ref _runtimeStateDirty, 0);
            RobotPlayerRuntimeStateResult runtime = RobotRuntimeStateStore.Save(null, _engine);
            Interlocked.Increment(ref _runtimeSaveOperations);
            return runtime;
        });
    }

    internal void MarkRuntimeStateDirty()
    {
        Volatile.Write(ref _runtimeStateDirty, 1);
    }

    internal RobotPlayerCharacterStateResult TryLoadCharacterState(
        string characterName,
        out THumDataInfo humanData,
        string filePath = null)
    {
        RobotPlayerCharacterStateResult result = null;
        THumDataInfo loaded = null;
        Execute(() =>
        {
            result = RobotCharacterStateStore.TryLoad(characterName, out loaded, filePath);
            Interlocked.Increment(ref _characterLoadOperations);
            return 0;
        });
        humanData = loaded;
        return result;
    }

    internal static string ResolveDefaultRuntimeStateFilePath()
    {
        return RobotRuntimeStateStore.ResolveDefaultFilePath();
    }

    internal static RobotLifecyclePersistenceResult CreateUnavailablePersistenceResult()
    {
        const string error = "UserEngine 未初始化，无法通过 RobotLifecycleService 保存假人状态。";
        var runtime = new RobotPlayerRuntimeStateResult
        {
            StateFilePath = ResolveDefaultRuntimeStateFilePath()
        };
        runtime.AddError(error);

        var character = new RobotPlayerCharacterStateResult
        {
            StateFilePath = RobotCharacterStateStore.ResolveDefaultFilePath()
        };
        character.AddError(error);
        return new RobotLifecyclePersistenceResult(runtime, character);
    }

    internal void StartOrRefreshHotReload()
    {
        Execute(() =>
        {
            _configHotReloadMonitor.StartOrRefresh();
            return 0;
        });
    }

    internal void RefreshHotReload()
    {
        Execute(() =>
        {
            _configHotReloadMonitor.Refresh();
            return 0;
        });
    }

    internal void StopHotReload()
    {
        Execute(() =>
        {
            _configHotReloadMonitor.Stop();
            return 0;
        });
    }

    internal RobotPlayerConfigHotReloadStatus GetHotReloadStatus()
    {
        return _configHotReloadMonitor.GetStatus();
    }

    internal bool IsWatchedPathForValidation(string path)
    {
        return _configHotReloadMonitor.IsWatchedPathForValidation(path);
    }

    internal RobotAIConfigBatchReloadResult TriggerReloadForValidation(string changedPath)
    {
        return _configHotReloadMonitor.TriggerReloadForValidation(changedPath);
    }

    internal bool NotifyChangedForValidation(string changedPath)
    {
        return _configHotReloadMonitor.NotifyChangedForValidation(changedPath);
    }

    internal RobotLifecycleSnapshot Snapshot()
    {
        return new RobotLifecycleSnapshot(
            _unifiedServiceEnabled,
            Volatile.Read(ref _runtimeStateDirty) != 0,
            Volatile.Read(ref _lastRuntimeStateSaveTick),
            Interlocked.Read(ref _queueOperations),
            Interlocked.Read(ref _runtimeRestoreOperations),
            Interlocked.Read(ref _runtimeSaveOperations),
            Interlocked.Read(ref _characterLoadOperations),
            _configHotReloadMonitor.GetStatus());
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        _configHotReloadMonitor.Dispose();
    }

    private T Execute<T>(Func<T> action)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        if (!_unifiedServiceEnabled)
        {
            return action();
        }

        return _operationExecutor.Execute(action);
    }
}
