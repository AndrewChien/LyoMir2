using System.Reflection;
using System.Runtime.CompilerServices;
using SystemModule;
using SystemModule.Common;

namespace GameSvr.Scripting
{
    public sealed class ScriptManager : IDisposable
    {
        private readonly BoundedSerialExecutor _gate = new BoundedSerialExecutor(16);
        private readonly ScriptCompiler _compiler = new ScriptCompiler();
        private ScriptRegistry _currentRegistry = new ScriptRegistry();
        private ScriptLoadContext _currentLoadContext;
        private ScriptWatcher _watcher;
        private string _scriptsRootPath = string.Empty;
        private long _compileCounter;
        private string _activeCompileFingerprint = string.Empty;
        private readonly object _playerRegionGate = new object();
        private readonly Dictionary<int, PlayerRegionPlayerState> _playerRegionStates = new Dictionary<int, PlayerRegionPlayerState>();
        private readonly object _deferredEventGate = new object();
        private readonly LinkedList<DeferredScriptEvent> _deferredEvents = new LinkedList<DeferredScriptEvent>();
        private bool _deferredEventsAccepting;
        private int _deferredEventDrainActive;
        private long _deferredEventsEnqueued;
        private long _deferredEventsExecuted;
        private long _deferredEventsRejected;
        private long _deferredEventsDroppedStalePlayer;
        private long _deferredEventsDroppedMissingHandler;
        private long _deferredEventsDroppedOnStop;
        private int _deferredEventsHighWatermark;

        public bool Enabled { get; private set; }
        public long Version { get; private set; }
        public DateTime? LastSuccessUtc { get; private set; }
        public DateTime? LastFailureUtc { get; private set; }
        public string LastError { get; private set; } = string.Empty;
        public IReadOnlyList<ScriptDiagnostic> LastDiagnostics { get; private set; } = Array.Empty<ScriptDiagnostic>();
        public int LastRegisteredHandlerCount { get; private set; }
        public int LastScriptFileCount { get; private set; }
        public bool LogDiagnostics { get; set; } = true;
        public bool RefreshRuntimeDataOnReload { get; set; } = true;
        public string RuntimeStateFilePath { get; set; } = string.Empty;

        public ScriptRegistry CurrentRegistry => Volatile.Read(ref _currentRegistry);

        public void Start(string scriptsRootPath, bool hotReloadEnabled, int debounceMs)
        {
            _gate.Execute(() =>
            {
                StopInternal();

                if (!RuntimeFeature.IsDynamicCodeSupported)
                {
                    Enabled = false;
                    LastError = "当前运行环境不支持动态代码，已禁用 C# 脚本系统。";
                    LastFailureUtc = DateTime.UtcNow;
                    M2Share.MainOutMessage("[CSharpScripts] " + LastError);
                    return;
                }

                _scriptsRootPath = scriptsRootPath;
                Directory.CreateDirectory(_scriptsRootPath);
                Enabled = true;
                using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_deferredEventGate, 45, "GameSvr/Scripting/ScriptManager.cs :: _deferredEventGate"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        _deferredEventsAccepting = true;
                    }
                }
                LastError = string.Empty;

                if (hotReloadEnabled)
                {
                    _watcher = new ScriptWatcher(_scriptsRootPath, debounceMs);
                    _watcher.ScriptsChanged += Reload;
                    _watcher.Start();
                }

                Reload();

            });
        }

        public void Reload()
        {
            _gate.Execute(() =>
            {
                if (!Enabled)
                {
                    return;
                }

                try
                {
                    var attempt = Interlocked.Increment(ref _compileCounter);
                    var cacheEnabled = M2Share.g_Config?.CSharpScriptsCacheEnabled ?? true;
                    _compiler.CacheEnabled = cacheEnabled;
                    _compiler.CompileResultCacheMaxEntries = M2Share.g_Config?.CSharpScriptsCompileCacheMaxEntries ?? 8;
                    _compiler.SymbolCacheMaxEntries = M2Share.g_Config?.CSharpScriptsSymbolCacheMaxEntries ?? 8;
                    _compiler.SyntaxTreeCacheMaxEntries = M2Share.g_Config?.CSharpScriptsSyntaxTreeCacheMaxEntries ?? 2048;
                    var assemblyName = cacheEnabled ? "LyoMir2Scripts" : "LyoMir2Scripts_" + attempt;
                    M2Share.MainOutMessage("[CSharpScripts] 编译开始: " + _scriptsRootPath);

                    var compileResult = _compiler.CompileFromDirectory(_scriptsRootPath, assemblyName, debugBuild: true);
                    LastDiagnostics = compileResult.Diagnostics;
                    LastScriptFileCount = compileResult.ScriptFileCount;

                    if (!compileResult.Success)
                    {
                        LastFailureUtc = DateTime.UtcNow;
                        LastError = $"脚本编译失败（{compileResult.ElapsedMilliseconds}ms，files={compileResult.ScriptFileCount}）";
                        M2Share.MainOutMessage("[CSharpScripts] " + LastError);

                        if (LogDiagnostics)
                        {
                            foreach (var diagnostic in compileResult.Diagnostics)
                            {
                                M2Share.MainOutMessage("[CSharpScripts] " + diagnostic);
                            }
                        }

                        return;
                    }

                    if (compileResult.FromCache
                        && !string.IsNullOrEmpty(compileResult.Fingerprint)
                        && string.Equals(compileResult.Fingerprint, _activeCompileFingerprint, StringComparison.Ordinal))
                    {
                        LastSuccessUtc = DateTime.UtcNow;
                        LastError = string.Empty;
                        M2Share.MainOutMessage($"[CSharpScripts] source unchanged; reused active registry ({compileResult.ElapsedMilliseconds}ms, files={compileResult.ScriptFileCount}, fingerprint={compileResult.Fingerprint[..12]})");
                        return;
                    }

                    if (!compileResult.HasScripts)
                    {
                        var emptyRegistry = new ScriptRegistry();
                        LoadPersistedRuntimeStateInto(emptyRegistry);
                        emptyRegistry.MergeRuntimeStateFrom(CurrentRegistry);
                        ReplaceRegistry(emptyRegistry, null);
                        _activeCompileFingerprint = string.Empty;
                        Version++;
                        LastRegisteredHandlerCount = emptyRegistry.Count;
                        LastSuccessUtc = DateTime.UtcNow;
                        LastError = string.Empty;
                        if (RefreshRuntimeDataOnReload)
                        {
                            RefreshRuntimeScriptData();
                        }

                        M2Share.MainOutMessage($"[CSharpScripts] 未发现 .cs 脚本，已保留运行期脚本状态（{compileResult.ElapsedMilliseconds}ms，files=0，{emptyRegistry.FormatRegistrationSummary()}）");
                        return;
                    }

                    ScriptLoadContext newContext = null;
                    ScriptRegistry newRegistry = null;

                    try
                    {
                        newContext = new ScriptLoadContext();
                        Assembly scriptAssembly;
                        using (var peStream = new MemoryStream(compileResult.AssemblyBytes))
                        using (var pdbStream = new MemoryStream(compileResult.PdbBytes))
                        {
                            scriptAssembly = newContext.LoadFromStream(peStream, pdbStream);
                        }

                        newRegistry = new ScriptRegistry();
                        RegisterModules(scriptAssembly, newRegistry);
                        LoadPersistedRuntimeStateInto(newRegistry);
                        newRegistry.MergeRuntimeStateFrom(CurrentRegistry);
                        SyncValueTableSourceFiles(newRegistry);
                    }
                    catch
                    {
                        TryUnload(newContext);
                        throw;
                    }

                    ReplaceRegistry(newRegistry, newContext);
                    _activeCompileFingerprint = compileResult.Fingerprint;
                    Version++;
                    LastRegisteredHandlerCount = newRegistry.Count;
                    LastSuccessUtc = DateTime.UtcNow;
                    LastError = string.Empty;
                    if (RefreshRuntimeDataOnReload)
                    {
                        RefreshRuntimeScriptData();
                    }

                    M2Share.MainOutMessage($"[CSharpScripts] 编译并加载成功 v{Version}（{compileResult.ElapsedMilliseconds}ms，files={compileResult.ScriptFileCount}，{newRegistry.FormatRegistrationSummary()}）");
                }
                catch (Exception ex)
                {
                    LastFailureUtc = DateTime.UtcNow;
                    LastError = ex.ToString();
                    M2Share.MainOutMessage("[CSharpScripts] " + ex);
                }

            });
        }

        public void SaveRuntimeState()
        {
            try
            {
                RuntimeScriptStateStore.Save(CurrentRegistry, ResolveRuntimeStateFilePath());
            }
            catch (Exception ex)
            {
                M2Share.MainOutMessage("[CSharpScripts] 运行期脚本状态保存失败: " + ex.Message);
            }
        }

        private void LoadPersistedRuntimeStateInto(ScriptRegistry registry)
        {
            try
            {
                var result = RuntimeScriptStateStore.LoadInto(registry, ResolveRuntimeStateFilePath());
                if (result.Loaded)
                {
                    M2Share.MainOutMessage("[CSharpScripts] 已恢复运行期脚本状态: nameLists="
                        + result.NameListCount
                        + ", values="
                        + result.ValueTableCount);
                }
            }
            catch (Exception ex)
            {
                M2Share.MainOutMessage("[CSharpScripts] 运行期脚本状态恢复失败: " + ex.Message);
            }
        }

        private string ResolveRuntimeStateFilePath()
        {
            return string.IsNullOrWhiteSpace(RuntimeStateFilePath)
                ? RuntimeScriptStateStore.ResolveDefaultFilePath(_scriptsRootPath)
                : Path.GetFullPath(RuntimeStateFilePath);
        }

        private static void RefreshRuntimeScriptData()
        {
            M2Share.UserEngine?.ReloadMonsterDropLists();
            if (M2Share.MapManager != null && M2Share.MapManager.Maps.Count > 0)
            {
                M2Share.LocalDB?.LoadMapQuest();
            }

            M2Share.LocalDB?.LoadQuestDiary();
            M2Share.LocalDB?.LoadMakeItem();

            var noticeFile = Path.Combine(
                M2Share.sConfigPath ?? AppContext.BaseDirectory,
                M2Share.g_Config?.sNoticeDir ?? string.Empty,
                "LineNotice.txt");
            M2Share.LoadLineNotice(noticeFile);

            M2Share.LoadGameLogItemNameList();
            M2Share.LoadDenyIPAddrList();
            M2Share.LoadDenyAccountList();
            M2Share.LoadDenyChrNameList();
            M2Share.LoadDisabledChars();
            M2Share.LoadNoClearMonList();
            M2Share.LoadNoHptoexpMonList();
            M2Share.LoadDisableMakeItem();
            M2Share.LoadEnableMakeItem();
            M2Share.LoadAllowSellOffItem();
            M2Share.LoadDisableMoveMap();
            M2Share.LoadDisableSendMsgList();
            M2Share.LoadUnMasterList();
            M2Share.LoadUnForceMasterList();
        }

        private static void SyncValueTableSourceFiles(ScriptRegistry registry)
        {
            try
            {
                var added = ValueTableSourceFileSync.EnsureDefaults(registry?.Values.Definitions.Values);
                if (added > 0)
                {
                    M2Share.MainOutMessage("[CSharpScripts] synced ValueTable txt defaults: " + added);
                }
            }
            catch (Exception ex)
            {
                M2Share.MainOutMessage("[CSharpScripts] sync ValueTable txt defaults failed: " + ex.Message);
            }
        }

        private void ReplaceRegistry(ScriptRegistry newRegistry, ScriptLoadContext newContext)
        {
            var oldRegistry = Interlocked.Exchange(ref _currentRegistry, newRegistry);
            oldRegistry = null;
            ClearPlayerRegionStates();

            var oldContext = _currentLoadContext;
            _currentLoadContext = newContext;
            TryUnload(oldContext);
        }

        internal void ReplaceRegistryForValidation(ScriptRegistry registry)
        {
            if (registry == null)
            {
                throw new ArgumentNullException(nameof(registry));
            }

            Enabled = true;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_deferredEventGate, 45, "GameSvr/Scripting/ScriptManager.cs :: _deferredEventGate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    _deferredEventsAccepting = true;
                }
            }
            Interlocked.Exchange(ref _currentRegistry, registry);
            ClearPlayerRegionStates();
        }

        internal static void RegisterModules(Assembly scriptAssembly, ScriptRegistry registry)
        {
            if (scriptAssembly == null)
            {
                throw new ArgumentNullException(nameof(scriptAssembly));
            }

            if (registry == null)
            {
                throw new ArgumentNullException(nameof(registry));
            }

            var modules = scriptAssembly.GetTypes()
                .Where(type => typeof(IScriptModule).IsAssignableFrom(type) && type.IsClass && !type.IsAbstract)
                .Select(type => new
                {
                    Type = type,
                    Attribute = type.GetCustomAttribute<ScriptModuleAttribute>()
                })
                .OrderBy(module => module.Attribute?.Order ?? 0)
                .ThenBy(module => module.Attribute?.Key ?? string.Empty, StringComparer.Ordinal)
                .ThenBy(module => module.Type.FullName ?? module.Type.Name, StringComparer.Ordinal)
                .ToArray();

            var catalog = new Dictionary<string, ScriptRegistry.ScriptModuleCatalogEntry>(StringComparer.Ordinal);
            foreach (var module in modules)
            {
                var key = module.Attribute?.Key;
                if (string.IsNullOrWhiteSpace(key))
                {
                    key = module.Type.FullName ?? module.Type.Name;
                }

                if (!LogicKey.TryNormalize(key, out var normalizedKey))
                {
                    normalizedKey = module.Type.FullName?.ToLowerInvariant() ?? module.Type.Name.ToLowerInvariant();
                }

                catalog[normalizedKey] = new ScriptRegistry.ScriptModuleCatalogEntry(
                    module.Type,
                    module.Attribute?.AutoRegister ?? true);
            }

            registry.SetModuleCatalog(catalog);

            foreach (var module in modules)
            {
                if (module.Attribute != null && !module.Attribute.AutoRegister)
                {
                    continue;
                }

                var instance = (IScriptModule)Activator.CreateInstance(module.Type);
                instance.Register(registry);
            }
        }

        public void Stop()
        {
            _gate.Execute(() =>
            {
                StopInternal();

            });
        }

        private void StopInternal()
        {
            _watcher?.Dispose();
            _watcher = null;
            ClearDeferredScriptEvents();
            ReplaceRegistry(new ScriptRegistry(), null);
            _activeCompileFingerprint = string.Empty;
            Enabled = false;
        }

        internal static void TryUnload(ScriptLoadContext context)
        {
            if (context == null)
            {
                return;
            }

            try
            {
                context.Unload();
            }
            catch
            {
            }
        }

        private ScriptHookResult TryInvokeHook<TDelegate>(
            string hookKey,
            TPlayObject player,
            Func<TDelegate, ScriptHookResult> invoke,
            bool requirePlayer = true) where TDelegate : Delegate
        {
            if (!Enabled || (requirePlayer && player == null) || string.IsNullOrWhiteSpace(hookKey))
            {
                return ScriptHookResult.Continue;
            }

            if (!ScriptDispatchPolicy.ShouldTryCSharp(hookKey))
            {
                return ScriptHookResult.Continue;
            }

            var registry = CurrentRegistry;
            if (!registry.TryGetHandler<TDelegate>(hookKey, out var handler))
            {
                return ScriptHookResult.Continue;
            }

            if (!ScriptExecutionBudget.TryEnterInvocation("csharp-hook:" + hookKey, out var executionBudgetScope))
            {
                return ScriptHookResult.Continue;
            }

            using var scriptExecutionBudget = executionBudgetScope;
            var normalizedHookKey = LogicKey.NormalizeOrThrow(hookKey);
            var metricsEnabled = M2Share.g_Config?.ScriptsRuntimeMetricsEnabled ?? false;
            var startTicks = metricsEnabled ? ScriptRuntimeMetrics.GetTimestamp() : 0;
            var startAllocatedBytes = metricsEnabled ? ScriptRuntimeMetrics.GetAllocatedBytesForCurrentThread() : 0;
            var scriptException = false;

            try
            {
                if (ScriptTrace.IsEnabled(player))
                {
                    ScriptTrace.Record(player, "[C#] HOOK " + normalizedHookKey);
                }

                var result = invoke(handler);
                if (ScriptTrace.IsEnabled(player))
                {
                    ScriptTrace.Record(player, "[C#] HOOK_DONE " + normalizedHookKey + " -> " + result);
                }

                return result;
            }
            catch (Exception ex)
            {
                scriptException = true;
                if (ScriptTrace.IsEnabled(player))
                {
                    ScriptTrace.Record(player, "[C#] HOOK_FAIL " + normalizedHookKey + " " + ex.GetType().Name);
                }

                M2Share.MainOutMessage("[CSharpScripts] 玩家 Hook 执行失败 key=" + normalizedHookKey + " player=" + (player?.m_sCharName ?? string.Empty) + " " + ex);
                return ScriptHookResult.Continue;
            }
            finally
            {
                if (metricsEnabled)
                {
                    ScriptRuntimeMetrics.RecordCSharpHandler(
                        normalizedHookKey,
                        ScriptRuntimeMetrics.GetTimestamp() - startTicks,
                        ScriptRuntimeMetrics.GetAllocatedBytesForCurrentThread() - startAllocatedBytes,
                        scriptException);
                }
            }
        }

        public ScriptHookResult TryHandlePlayerLogin(TPlayObject player)
        {
            return TryInvokeHook<OnPlayerLoginHook>(
                ScriptHookKeys.OnPlayerLogin,
                player,
                handler => handler(new ScriptContext(player), player));
        }

        public ScriptHookResult TryHandlePlayerLevelUp(TPlayObject player, int previousLevel, int currentLevel)
        {
            return TryInvokeHook<OnPlayerLevelUpHook>(
                ScriptHookKeys.OnPlayerLevelUp,
                player,
                handler => handler(new ScriptContext(player), player, previousLevel, currentLevel));
        }

        public ScriptHookResult TryHandlePlayerDie(TPlayObject player, TBaseObject lastHitter)
        {
            return TryInvokeHook<OnPlayerDieHook>(
                ScriptHookKeys.OnPlayerDie,
                player,
                handler => handler(new ScriptContext(player), player, lastHitter));
        }

        public ScriptHookResult TryHandlePlayerRevive(TPlayObject player)
        {
            return TryInvokeHook<OnPlayerReviveHook>(
                ScriptHookKeys.OnPlayerRevive,
                player,
                handler => handler(new ScriptContext(player), player));
        }

        public ScriptHookResult TryHandlePlayerUseItem(TPlayObject player, TUserItem userItem, GoodItem stdItem)
        {
            if (!Enabled || player == null || stdItem == null)
            {
                return ScriptHookResult.Continue;
            }

            if (stdItem.AniCount > 0)
            {
                var stdModeFuncResult = TryInvokeHook<OnPlayerUseItemHook>(
                    ScriptHookKeys.OnPlayerUseItemStdModeFunc(stdItem.AniCount),
                    player,
                    handler => handler(new ScriptContext(player), player, userItem, stdItem));

                if (stdModeFuncResult != ScriptHookResult.Continue)
                {
                    return stdModeFuncResult;
                }
            }

            var useItemShape = stdItem.GetUseItemShape();
            var result = TryInvokeHook<OnPlayerUseItemHook>(
                ScriptHookKeys.OnPlayerUseItemShape(useItemShape),
                player,
                handler => handler(new ScriptContext(player), player, userItem, stdItem));

            if (result != ScriptHookResult.Continue)
            {
                return result;
            }

            return TryInvokeHook<OnPlayerUseItemHook>(
                ScriptHookKeys.OnPlayerUseItem,
                player,
                handler => handler(new ScriptContext(player), player, userItem, stdItem));
        }

        public ScriptHookResult TryHandlePlayerOffline(TPlayObject player)
        {
            return TryInvokeHook<OnPlayerOfflineHook>(
                ScriptHookKeys.OnPlayerOffline,
                player,
                handler => handler(new ScriptContext(player), player));
        }

        public ScriptHookResult TryHandlePlayerDaily(TPlayObject player)
        {
            return TryInvokeHook<OnPlayerDailyHook>(
                ScriptHookKeys.OnPlayerDaily,
                player,
                handler => handler(new ScriptContext(player), player));
        }

        public ScriptHookResult TryHandlePlayerTimer(TPlayObject player, int timerIndex)
        {
            var result = TryInvokeHook<OnPlayerTimerHook>(
                ScriptHookKeys.OnPlayerTimerIndex(timerIndex),
                player,
                handler => handler(new ScriptContext(player), player, timerIndex));

            if (result != ScriptHookResult.Continue)
            {
                return result;
            }

            return TryInvokeHook<OnPlayerTimerHook>(
                ScriptHookKeys.OnPlayerTimer,
                player,
                handler => handler(new ScriptContext(player), player, timerIndex));
        }

        public ScriptHookResult TryHandlePlayerCustomCommand(TPlayObject player, string commandName, string[] args)
        {
            if (!Enabled || player == null || string.IsNullOrWhiteSpace(commandName))
            {
                return ScriptHookResult.Continue;
            }

            var result = TryInvokeHook<OnPlayerCustomCommandHook>(
                ScriptHookKeys.OnPlayerCustomCommandName(commandName),
                player,
                handler => handler(new ScriptContext(player), player, commandName, args ?? Array.Empty<string>()));

            if (result != ScriptHookResult.Continue)
            {
                return result;
            }

            var registry = CurrentRegistry;
            if (registry.CustomCommandCount > 0 && !registry.ContainsCustomCommand(commandName))
            {
                return ScriptHookResult.Continue;
            }

            return TryInvokeHook<OnPlayerCustomCommandHook>(
                ScriptHookKeys.OnPlayerCustomCommand,
                player,
                handler => handler(new ScriptContext(player), player, commandName, args ?? Array.Empty<string>()));
        }

        public ScriptHookResult TryHandleRobotTick(TPlayObject robot, string label, DateTime now)
        {
            if (!Enabled || robot == null || string.IsNullOrWhiteSpace(label))
            {
                return ScriptHookResult.Continue;
            }

            return TryInvokeHook<OnRobotTickHook>(
                ScriptHookKeys.OnRobotTick,
                robot,
                handler => handler(new ScriptContext(robot), robot, label, now));
        }

        public ScriptHookResult TryHandlePlayerMapEnter(TPlayObject player, string mapFileName)
        {
            if (!Enabled || player == null || string.IsNullOrWhiteSpace(mapFileName))
            {
                return ScriptHookResult.Continue;
            }

            var hookResult = TryInvokeHook<OnPlayerMapEnterHook>(
                ScriptHookKeys.OnPlayerMapEnter,
                player,
                handler => handler(new ScriptContext(player), player, mapFileName));

            if (hookResult == ScriptHookResult.Cancel)
            {
                return hookResult;
            }

            var regionResult = TryHandlePlayerRegionTransition(
                player,
                mapFileName,
                player.m_nCurrX,
                player.m_nCurrY,
                PlayerRegionTransitionReason.StartGame);
            return regionResult != ScriptHookResult.Continue ? regionResult : hookResult;
        }

        public ScriptHookResult TryHandlePlayerMapCoord(TPlayObject player, string mapFileName, int x, int y)
        {
            if (!Enabled || player == null || string.IsNullOrWhiteSpace(mapFileName))
            {
                return ScriptHookResult.Continue;
            }

            var hookResult = ScriptHookResult.Continue;
            if (CurrentRegistry.ContainsActiveMapCoord(mapFileName, x, y))
            {
                hookResult = TryInvokeHook<OnPlayerMapCoordHook>(
                    ScriptHookKeys.OnPlayerMapCoord,
                    player,
                    handler => handler(new ScriptContext(player), player, mapFileName, x, y));
            }

            if (hookResult == ScriptHookResult.Cancel)
            {
                return hookResult;
            }

            var regionResult = TryHandlePlayerRegionTransition(
                player,
                mapFileName,
                x,
                y,
                PlayerRegionTransitionReason.MapMovement);
            return regionResult != ScriptHookResult.Continue ? regionResult : hookResult;
        }

        public ScriptHookResult TryHandlePlayerMapTeleportBefore(TPlayObject player, PlayerMapTeleportRequest request)
        {
            if (!Enabled || player == null || request == null)
            {
                return ScriptHookResult.Continue;
            }

            var result = TryInvokeHook<OnPlayerMapTeleportBeforeHook>(
                ScriptHookKeys.OnPlayerMapTeleportBefore,
                player,
                handler => handler(new ScriptContext(player), player, request));
            return result == ScriptHookResult.Continue ? request.Decision : result;
        }

        public ScriptHookResult TryHandlePlayerMapTeleportAfter(TPlayObject player, PlayerMapTeleportResult result)
        {
            if (!Enabled || player == null || result == null)
            {
                return ScriptHookResult.Continue;
            }

            var hookResult = TryInvokeHook<OnPlayerMapTeleportAfterHook>(
                ScriptHookKeys.OnPlayerMapTeleportAfter,
                player,
                handler => handler(new ScriptContext(player), player, result));

            if (hookResult == ScriptHookResult.Cancel || !result.Success)
            {
                return hookResult;
            }

            var targetMapFileName = string.IsNullOrWhiteSpace(result.TargetMapFileName)
                ? result.TargetMapName
                : result.TargetMapFileName;
            var sourceMapFileName = string.IsNullOrWhiteSpace(result.SourceMapFileName)
                ? result.SourceMapName
                : result.SourceMapFileName;
            var regionResult = TryHandlePlayerRegionTransition(
                player,
                targetMapFileName,
                result.TargetX,
                result.TargetY,
                PlayerRegionTransitionReason.Teleport,
                sourceMapFileName,
                result.SourceX,
                result.SourceY);
            return regionResult != ScriptHookResult.Continue ? regionResult : hookResult;
        }

        public ScriptHookResult TryHandlePlayerRegionTransition(
            TPlayObject player,
            string mapFileName,
            int x,
            int y,
            PlayerRegionTransitionReason reason)
        {
            return TryHandlePlayerRegionTransition(player, mapFileName, x, y, reason, null, null, null);
        }

        public ScriptHookResult TryHandlePlayerRegionTransition(
            TPlayObject player,
            string mapFileName,
            int x,
            int y,
            PlayerRegionTransitionReason reason,
            string fromMapFileName,
            int? fromX,
            int? fromY)
        {
            if (!Enabled || player == null || string.IsNullOrWhiteSpace(mapFileName) || x < 0 || y < 0)
            {
                return ScriptHookResult.Continue;
            }

            if (!LogicKey.TryNormalize(mapFileName, out var normalizedMap))
            {
                return ScriptHookResult.Continue;
            }

            var registry = CurrentRegistry;
            if (registry.Regions.Count == 0)
            {
                return ScriptHookResult.Continue;
            }

            var activeRegions = FindActivePlayerRegions(registry, normalizedMap, x, y);
            var events = BuildPlayerRegionEvents(
                player,
                registry,
                normalizedMap,
                x,
                y,
                reason,
                fromMapFileName,
                fromX,
                fromY,
                activeRegions);

            var result = ScriptHookResult.Continue;
            foreach (var regionEvent in events)
            {
                var hookResult = regionEvent.EventType == PlayerRegionEventType.Enter
                    ? TryHandlePlayerRegionEnter(player, regionEvent)
                    : TryHandlePlayerRegionLeave(player, regionEvent);
                if (hookResult != ScriptHookResult.Continue)
                {
                    result = hookResult;
                    break;
                }
            }

            return result;
        }

        public ScriptHookResult TryHandlePlayerRegionEnter(TPlayObject player, PlayerRegionEvent regionEvent)
        {
            if (!Enabled || player == null || regionEvent == null || regionEvent.Region == null)
            {
                return ScriptHookResult.Continue;
            }

            var result = TryInvokeHook<OnPlayerRegionEnterHook>(
                ScriptHookKeys.OnPlayerRegionEnterKey(regionEvent.Region.MapFileName, regionEvent.Region.RegionKey),
                player,
                handler => handler(new ScriptContext(player), player, regionEvent));
            if (result != ScriptHookResult.Continue)
            {
                return result;
            }

            return TryInvokeHook<OnPlayerRegionEnterHook>(
                ScriptHookKeys.OnPlayerRegionEnter,
                player,
                handler => handler(new ScriptContext(player), player, regionEvent));
        }

        public ScriptHookResult TryHandlePlayerRegionLeave(TPlayObject player, PlayerRegionEvent regionEvent)
        {
            if (!Enabled || player == null || regionEvent == null || regionEvent.Region == null)
            {
                return ScriptHookResult.Continue;
            }

            var result = TryInvokeHook<OnPlayerRegionLeaveHook>(
                ScriptHookKeys.OnPlayerRegionLeaveKey(regionEvent.Region.MapFileName, regionEvent.Region.RegionKey),
                player,
                handler => handler(new ScriptContext(player), player, regionEvent));
            if (result != ScriptHookResult.Continue)
            {
                return result;
            }

            return TryInvokeHook<OnPlayerRegionLeaveHook>(
                ScriptHookKeys.OnPlayerRegionLeave,
                player,
                handler => handler(new ScriptContext(player), player, regionEvent));
        }

        public ScriptHookResult TryHandlePlayerDeathPenaltyBefore(TPlayObject player, PlayerDeathPenaltyRequest request)
        {
            if (!Enabled || player == null || request == null)
            {
                return ScriptHookResult.Continue;
            }

            request.DropMode = PlayerDeathPenaltyRequest.NormalizeDropMode(request.DropMode);
            var result = TryInvokeHook<OnPlayerDeathPenaltyBeforeHook>(
                ScriptHookKeys.OnPlayerDeathPenaltyBefore,
                player,
                handler => handler(new ScriptContext(player), player, request));

            request.DropMode = PlayerDeathPenaltyRequest.NormalizeDropMode(request.DropMode);
            if (result != ScriptHookResult.Continue)
            {
                request.Decision = result;
                return result;
            }

            return request.Decision;
        }

        public ScriptHookResult TryHandlePlayerDeathPenaltyAfter(TPlayObject player, PlayerDeathPenaltyResult result)
        {
            if (!Enabled || player == null || result == null)
            {
                return ScriptHookResult.Continue;
            }

            return TryInvokeHook<OnPlayerDeathPenaltyAfterHook>(
                ScriptHookKeys.OnPlayerDeathPenaltyAfter,
                player,
                handler => handler(new ScriptContext(player), player, result));
        }

        public ScriptHookResult TryHandlePlayerKillPlayer(TPlayObject killer, TPlayObject victim)
        {
            if (!Enabled || killer == null || victim == null)
            {
                return ScriptHookResult.Continue;
            }

            return TryInvokeHook<OnPlayerKillPlayerHook>(
                ScriptHookKeys.OnPlayerKillPlayer,
                killer,
                handler => handler(new ScriptContext(killer), killer, victim));
        }

        public ScriptHookResult TryHandlePlayerKillMonster(TPlayObject killer, TBaseObject monster)
        {
            if (!Enabled || killer == null || monster == null)
            {
                return ScriptHookResult.Continue;
            }

            return TryInvokeHook<OnPlayerKillMonsterHook>(
                ScriptHookKeys.OnPlayerKillMonster,
                killer,
                handler => handler(new ScriptContext(killer), killer, monster));
        }

        public ScriptHookResult TryHandlePlayerDamageBefore(TPlayObject player, PlayerDamageRequest request)
        {
            if (!Enabled || player == null || request == null)
            {
                return ScriptHookResult.Continue;
            }

            return TryInvokeHook<OnPlayerDamageBeforeHook>(
                ScriptHookKeys.OnPlayerDamageBefore,
                player,
                handler => handler(new ScriptContext(player), player, request));
        }

        public ScriptHookResult TryHandlePlayerDamageAfter(TPlayObject player, PlayerDamageResult result)
        {
            if (!Enabled || player == null || result == null)
            {
                return ScriptHookResult.Continue;
            }

            return TryInvokeHook<OnPlayerDamageAfterHook>(
                ScriptHookKeys.OnPlayerDamageAfter,
                player,
                handler => handler(new ScriptContext(player), player, result));
        }

        public ScriptHookResult TryHandlePlayerMagicCastBefore(TPlayObject player, PlayerMagicCastRequest request)
        {
            if (!Enabled || player == null || request == null || request.Magic == null)
            {
                return ScriptHookResult.Continue;
            }

            var magicId = request.Magic.wMagIdx;
            var result = TryInvokeHook<OnPlayerMagicCastBeforeHook>(
                ScriptHookKeys.OnPlayerMagicCastBeforeId(magicId),
                player,
                handler => handler(new ScriptContext(player), player, request));

            if (result != ScriptHookResult.Continue)
            {
                return result;
            }

            return TryInvokeHook<OnPlayerMagicCastBeforeHook>(
                ScriptHookKeys.OnPlayerMagicCastBefore,
                player,
                handler => handler(new ScriptContext(player), player, request));
        }

        public ScriptHookResult TryHandlePlayerMagicCastAfter(TPlayObject player, PlayerMagicCastResult result)
        {
            if (!Enabled || player == null || result == null || result.Magic == null)
            {
                return ScriptHookResult.Continue;
            }

            var magicId = result.Magic.wMagIdx;
            var hookResult = TryInvokeHook<OnPlayerMagicCastAfterHook>(
                ScriptHookKeys.OnPlayerMagicCastAfterId(magicId),
                player,
                handler => handler(new ScriptContext(player), player, result));

            if (hookResult != ScriptHookResult.Continue)
            {
                return hookResult;
            }

            return TryInvokeHook<OnPlayerMagicCastAfterHook>(
                ScriptHookKeys.OnPlayerMagicCastAfter,
                player,
                handler => handler(new ScriptContext(player), player, result));
        }

        public ScriptHookResult TryHandlePlayerItemPickupCheck(TPlayObject player, PlayerItemPickupCheckRequest request)
        {
            if (!Enabled || player == null || request == null)
            {
                return ScriptHookResult.Continue;
            }

            var itemIndex = request.MapItem?.UserItem?.wIndex ?? -1;
            if (itemIndex >= 0)
            {
                var result = TryInvokeHook<OnPlayerItemPickupCheckHook>(
                    ScriptHookKeys.OnPlayerItemPickupCheckIndex(itemIndex),
                    player,
                    handler => handler(new ScriptContext(player), player, request));

                if (result != ScriptHookResult.Continue)
                {
                    return result;
                }
            }

            return TryInvokeHook<OnPlayerItemPickupCheckHook>(
                ScriptHookKeys.OnPlayerItemPickupCheck,
                player,
                handler => handler(new ScriptContext(player), player, request));
        }

        public ScriptHookResult TryHandlePlayerItemUseCheck(TPlayObject player, PlayerItemUseCheckRequest request)
        {
            if (!Enabled || player == null || request == null || request.Item == null)
            {
                return ScriptHookResult.Continue;
            }

            var itemIndex = request.Item.wIndex;
            if (itemIndex >= 0)
            {
                var result = TryInvokeHook<OnPlayerItemUseCheckHook>(
                    ScriptHookKeys.OnPlayerItemUseCheckIndex(itemIndex),
                    player,
                    handler => handler(new ScriptContext(player), player, request));

                if (result != ScriptHookResult.Continue)
                {
                    return result;
                }
            }

            return TryInvokeHook<OnPlayerItemUseCheckHook>(
                ScriptHookKeys.OnPlayerItemUseCheck,
                player,
                handler => handler(new ScriptContext(player), player, request));
        }

        public ScriptHookResult TryHandlePlayerAcceptQuest(TPlayObject player, int questIndex)
        {
            if (!Enabled || player == null || questIndex <= 0)
            {
                return ScriptHookResult.Continue;
            }

            return TryInvokeHook<OnPlayerAcceptQuestHook>(
                ScriptHookKeys.OnPlayerAcceptQuest,
                player,
                handler => handler(new ScriptContext(player), player, questIndex));
        }

        public ScriptHookResult TryHandlePlayerFinishQuest(TPlayObject player, int questIndex)
        {
            if (!Enabled || player == null || questIndex <= 0)
            {
                return ScriptHookResult.Continue;
            }

            return TryInvokeHook<OnPlayerFinishQuestHook>(
                ScriptHookKeys.OnPlayerFinishQuest,
                player,
                handler => handler(new ScriptContext(player), player, questIndex));
        }

        public ScriptHookResult TryHandlePlayerTrigger(TPlayObject player, string triggerKey)
        {
            if (!Enabled || player == null || string.IsNullOrWhiteSpace(triggerKey))
            {
                return ScriptHookResult.Continue;
            }

            return TryInvokeHook<OnPlayerTriggerHook>(
                ScriptHookKeys.OnPlayerTrigger,
                player,
                handler => handler(new ScriptContext(player), player, triggerKey));
        }

        public ScriptHookResult TryHandleClientEvent(TPlayObject player, object payload)
        {
            if (!Enabled || player == null)
            {
                return ScriptHookResult.Continue;
            }

            return TryInvokeHook<OnClientEventHook>(
                ScriptHookKeys.OnClientEvent,
                player,
                handler => handler(new ScriptContext(player), player, payload));
        }

        public ScriptHookResult TryHandleScriptEvent(TPlayObject player, string eventKey, string label = "@main")
        {
            if (!Enabled || player == null || string.IsNullOrWhiteSpace(eventKey))
            {
                return ScriptHookResult.Continue;
            }

            var registry = CurrentRegistry;
            if (!registry.Events.TryGet(eventKey, out var definition))
            {
                return ScriptHookResult.Continue;
            }

            var normalizedLabel = string.IsNullOrWhiteSpace(label) ? "@main" : label.Trim();
            if (!definition.TryGetHandler(normalizedLabel, out var handler))
            {
                return ScriptHookResult.Handled;
            }

            if ((M2Share.g_Config?.ScriptsDeferredEventsEnabled ?? true)
                && ScriptExecutionBudget.IsEnabled
                && definition.DispatchMode == ScriptEventDispatchMode.Deferred)
            {
                return EnqueueDeferredScriptEvent(player, definition.Key, normalizedLabel);
            }

            if (!ScriptExecutionBudget.TryEnterEventQueue(out var eventQueueScope))
            {
                return ScriptHookResult.Handled;
            }

            using var scriptEventQueueBudget = eventQueueScope;
            return TryExecuteScriptEvent(player, definition, handler, normalizedLabel, out _);
        }

        internal int DrainDeferredScriptEvents(int maxCount)
        {
            if (maxCount <= 0 || Interlocked.CompareExchange(ref _deferredEventDrainActive, 1, 0) != 0)
            {
                return 0;
            }

            var configuredMaxPerWorldTick = Math.Max(
                1,
                M2Share.g_Config?.ScriptsDeferredEventsMaxPerWorldTick ?? 64);
            var batchLimit = Math.Min(maxCount, configuredMaxPerWorldTick);
            var processed = 0;
            try
            {
                while (processed < batchLimit)
                {
                    DeferredScriptEvent pending;
                    using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_deferredEventGate, 45, "GameSvr/Scripting/ScriptManager.cs :: _deferredEventGate"))
                    {
                        lock (__lyoLockScope.Target)
                        {
                            __lyoLockScope.MarkAcquired();
                            if (_deferredEvents.First == null
                                || !ScriptExecutionBudget.TryConsumeDeferredEventExecutionSlot(configuredMaxPerWorldTick))
                            {
                                break;
                            }

                            pending = _deferredEvents.First.Value;
                            _deferredEvents.RemoveFirst();
                        }
                    }

                    var completed = false;
                    try
                    {
                        if (pending.Player == null
                            || pending.Player.m_boOffLineFlag
                            || pending.Player.m_nSessionID != pending.SessionId)
                        {
                            Interlocked.Increment(ref _deferredEventsDroppedStalePlayer);
                            completed = true;
                        }
                        else
                        {
                            var registry = CurrentRegistry;
                            if (!registry.Events.TryGet(pending.EventKey, out var definition)
                                || !definition.TryGetHandler(pending.Label, out var handler))
                            {
                                Interlocked.Increment(ref _deferredEventsDroppedMissingHandler);
                                completed = true;
                            }
                            else
                            {
                                TryExecuteScriptEvent(
                                    pending.Player,
                                    definition,
                                    handler,
                                    pending.Label,
                                    out var executionStarted);
                                if (!executionStarted)
                                {
                                    if (!TryReturnDeferredScriptEventToFront(pending))
                                    {
                                        pending.EventQueueScope.Dispose();
                                        Interlocked.Increment(ref _deferredEventsDroppedOnStop);
                                    }

                                    break;
                                }

                                Interlocked.Increment(ref _deferredEventsExecuted);
                                completed = true;
                            }
                        }
                    }
                    finally
                    {
                        if (completed)
                        {
                            pending.EventQueueScope.Dispose();
                            processed++;
                        }
                    }
                }

                return processed;
            }
            finally
            {
                Volatile.Write(ref _deferredEventDrainActive, 0);
            }
        }

        public DeferredScriptEventQueueSnapshot GetDeferredScriptEventQueueSnapshot()
        {
            int pending;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_deferredEventGate, 45, "GameSvr/Scripting/ScriptManager.cs :: _deferredEventGate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    pending = _deferredEvents.Count;
                }
            }

            return new DeferredScriptEventQueueSnapshot
            {
                Pending = pending,
                HighWatermark = Volatile.Read(ref _deferredEventsHighWatermark),
                Enqueued = Volatile.Read(ref _deferredEventsEnqueued),
                Executed = Volatile.Read(ref _deferredEventsExecuted),
                Rejected = Volatile.Read(ref _deferredEventsRejected),
                DroppedStalePlayer = Volatile.Read(ref _deferredEventsDroppedStalePlayer),
                DroppedMissingHandler = Volatile.Read(ref _deferredEventsDroppedMissingHandler),
                DroppedOnStop = Volatile.Read(ref _deferredEventsDroppedOnStop)
            };
        }

        private ScriptHookResult EnqueueDeferredScriptEvent(TPlayObject player, string eventKey, string label)
        {
            if (!ScriptExecutionBudget.TryEnterEventQueue(out var eventQueueScope))
            {
                Interlocked.Increment(ref _deferredEventsRejected);
                return ScriptHookResult.Handled;
            }

            var accepted = false;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_deferredEventGate, 45, "GameSvr/Scripting/ScriptManager.cs :: _deferredEventGate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (_deferredEventsAccepting && Enabled)
                    {
                        _deferredEvents.AddLast(new DeferredScriptEvent(
                            player,
                            player.m_nSessionID,
                            eventKey,
                            label,
                            eventQueueScope));
                        Interlocked.Increment(ref _deferredEventsEnqueued);
                        UpdateDeferredEventHighWatermark(_deferredEvents.Count);
                        accepted = true;
                    }
                }
            }

            if (!accepted)
            {
                eventQueueScope.Dispose();
                Interlocked.Increment(ref _deferredEventsRejected);
            }

            return ScriptHookResult.Handled;
        }

        private ScriptHookResult TryExecuteScriptEvent(
            TPlayObject player,
            ScriptEventDefinition definition,
            ScriptEventHandler handler,
            string normalizedLabel,
            out bool executionStarted)
        {
            executionStarted = false;
            if (!ScriptExecutionBudget.TryEnterInvocation(
                "csharp-event:" + definition.Key + "/" + normalizedLabel,
                out var executionBudgetScope))
            {
                return ScriptHookResult.Handled;
            }

            executionStarted = true;
            using var scriptExecutionBudget = executionBudgetScope;
            var metricsEnabled = M2Share.g_Config?.ScriptsRuntimeMetricsEnabled ?? false;
            var startTicks = metricsEnabled ? ScriptRuntimeMetrics.GetTimestamp() : 0;
            var startAllocatedBytes = metricsEnabled ? ScriptRuntimeMetrics.GetAllocatedBytesForCurrentThread() : 0;
            var scriptException = false;

            try
            {
                if (ScriptTrace.IsEnabled(player))
                {
                    ScriptTrace.Record(player, "[C#] EVENT " + definition.Key + "/" + normalizedLabel);
                }

                return handler(new ScriptContext(player), player, definition.Key, normalizedLabel);
            }
            catch (Exception ex)
            {
                scriptException = true;
                M2Share.MainOutMessage("[CSharpScripts] 事件执行异常: key="
                    + definition.Key
                    + " label="
                    + normalizedLabel
                    + " player="
                    + (player?.m_sCharName ?? string.Empty)
                    + " error="
                    + ex);
                return ScriptHookResult.Handled;
            }
            finally
            {
                if (metricsEnabled)
                {
                    ScriptRuntimeMetrics.RecordCSharpHandler(
                        definition.Key + "/" + normalizedLabel,
                        ScriptRuntimeMetrics.GetTimestamp() - startTicks,
                        ScriptRuntimeMetrics.GetAllocatedBytesForCurrentThread() - startAllocatedBytes,
                        scriptException);
                }
            }
        }

        private bool TryReturnDeferredScriptEventToFront(DeferredScriptEvent pending)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_deferredEventGate, 45, "GameSvr/Scripting/ScriptManager.cs :: _deferredEventGate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (!_deferredEventsAccepting || !Enabled)
                    {
                        return false;
                    }

                    _deferredEvents.AddFirst(pending);
                    return true;
                }
            }
        }

        private void ClearDeferredScriptEvents()
        {
            List<DeferredScriptEvent> pendingToDispose = new List<DeferredScriptEvent>();
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_deferredEventGate, 45, "GameSvr/Scripting/ScriptManager.cs :: _deferredEventGate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    _deferredEventsAccepting = false;
                    while (_deferredEvents.First != null)
                    {
                        pendingToDispose.Add(_deferredEvents.First.Value);
                        _deferredEvents.RemoveFirst();
                    }
                }
            }

            foreach (var pending in pendingToDispose)
            {
                pending.EventQueueScope.Dispose();
                Interlocked.Increment(ref _deferredEventsDroppedOnStop);
            }
        }

        private void UpdateDeferredEventHighWatermark(int candidate)
        {
            var current = Volatile.Read(ref _deferredEventsHighWatermark);
            while (candidate > current)
            {
                var observed = Interlocked.CompareExchange(ref _deferredEventsHighWatermark, candidate, current);
                if (observed == current)
                {
                    return;
                }

                current = observed;
            }
        }

        private sealed class DeferredScriptEvent
        {
            public DeferredScriptEvent(
                TPlayObject player,
                int sessionId,
                string eventKey,
                string label,
                ScriptExecutionBudget.EventQueueScope eventQueueScope)
            {
                Player = player;
                SessionId = sessionId;
                EventKey = eventKey;
                Label = label;
                EventQueueScope = eventQueueScope;
            }

            public TPlayObject Player { get; }
            public int SessionId { get; }
            public string EventKey { get; }
            public string Label { get; }
            public ScriptExecutionBudget.EventQueueScope EventQueueScope { get; }
        }

        public ScriptHookResult TryHandleMonsterSpawn(TBaseObject monster, MonGenInfo monGen)
        {
            if (!Enabled || monster == null)
            {
                return ScriptHookResult.Continue;
            }

            var player = monster.m_Master as TPlayObject;
            return TryInvokeHook<OnMonsterSpawnHook>(
                ScriptHookKeys.OnMonsterSpawn,
                player,
                handler => handler(new ScriptContext(), monster, monGen),
                requirePlayer: false);
        }

        public ScriptHookResult TryHandleMonsterDie(TBaseObject monster, TBaseObject lastHitter)
        {
            if (!Enabled || monster == null)
            {
                return ScriptHookResult.Continue;
            }

            var player = lastHitter as TPlayObject ?? lastHitter?.m_Master as TPlayObject;
            return TryInvokeHook<OnMonsterDieHook>(
                ScriptHookKeys.OnMonsterDie,
                player,
                handler => handler(new ScriptContext(), monster, lastHitter),
                requirePlayer: false);
        }

        public ScriptHookResult TryHandleMonsterDrop(TBaseObject monster, TBaseObject dropOwner)
        {
            if (!Enabled || monster == null)
            {
                return ScriptHookResult.Continue;
            }

            var player = dropOwner as TPlayObject ?? dropOwner?.m_Master as TPlayObject;
            return TryInvokeHook<OnMonsterDropHook>(
                ScriptHookKeys.OnMonsterDrop,
                player,
                handler => handler(new ScriptContext(), monster, dropOwner),
                requirePlayer: false);
        }

        public ScriptHookResult TryHandleMonsterRespawnBefore(MonsterRespawnRequest request)
        {
            if (!Enabled || request == null)
            {
                return ScriptHookResult.Continue;
            }

            request.Normalize();
            var result = TryInvokeHook<OnMonsterRespawnBeforeHook>(
                ScriptHookKeys.OnMonsterRespawnBefore,
                null,
                handler => handler(new ScriptContext(), request),
                requirePlayer: false);

            request.Normalize();
            if (result != ScriptHookResult.Continue)
            {
                request.Decision = result;
                return result;
            }

            return request.Decision;
        }

        public ScriptHookResult TryHandleMonsterRespawnAfter(MonsterRespawnResult result)
        {
            if (!Enabled || result == null)
            {
                return ScriptHookResult.Continue;
            }

            return TryInvokeHook<OnMonsterRespawnAfterHook>(
                ScriptHookKeys.OnMonsterRespawnAfter,
                null,
                handler => handler(new ScriptContext(), result),
                requirePlayer: false);
        }

        public ScriptHookResult TryHandleMonsterAiTarget(TBaseObject monster, TBaseObject currentTarget, TBaseObject candidateTarget, out TBaseObject selectedTarget)
        {
            selectedTarget = candidateTarget;
            if (!Enabled || monster == null)
            {
                return ScriptHookResult.Continue;
            }

            var request = new MonsterAiTargetSelectRequest(monster, currentTarget, candidateTarget);
            var player = monster.m_Master as TPlayObject;
            var result = TryInvokeHook<OnMonsterAiTargetHook>(
                ScriptHookKeys.OnMonsterAiTarget,
                player,
                handler => handler(new ScriptContext(), monster, request),
                requirePlayer: false);
            selectedTarget = request.Target;
            return result;
        }

        public ScriptHookResult TryHandleMonsterAiSkill(TBaseObject monster, TBaseObject target, string actionName)
        {
            if (!Enabled || monster == null)
            {
                return ScriptHookResult.Continue;
            }

            var request = new MonsterAiSkillSelectRequest(monster, target, actionName);
            var player = monster.m_Master as TPlayObject;
            return TryInvokeHook<OnMonsterAiSkillHook>(
                ScriptHookKeys.OnMonsterAiSkill,
                player,
                handler => handler(new ScriptContext(), monster, request),
                requirePlayer: false);
        }

        public ScriptHookResult TryHandleMonsterAiMove(TBaseObject monster, TBaseObject target, int requestedX, int requestedY, out int locationX, out int locationY)
        {
            locationX = requestedX;
            locationY = requestedY;
            if (!Enabled || monster == null)
            {
                return ScriptHookResult.Continue;
            }

            var request = new MonsterAiMoveRequest(monster, target, requestedX, requestedY);
            var player = monster.m_Master as TPlayObject;
            var result = TryInvokeHook<OnMonsterAiMoveHook>(
                ScriptHookKeys.OnMonsterAiMove,
                player,
                handler => handler(new ScriptContext(), monster, request),
                requirePlayer: false);
            locationX = request.LocationX;
            locationY = request.LocationY;
            return result;
        }

        public ScriptHookResult TryHandleShopPriceBefore(ShopPriceRequest request)
        {
            if (!Enabled || request == null)
            {
                return ScriptHookResult.Continue;
            }

            if (request.NPC != null)
            {
                var hookResult = TryInvokeHook<OnShopPriceBeforeHook>(
                    ScriptHookKeys.OnShopPriceBeforeNpc(request.Operation, request.NPC.ObjectId),
                    request.Player,
                    handler => handler(new ScriptContext(), request),
                    requirePlayer: false);
                if (hookResult != ScriptHookResult.Continue)
                {
                    request.Decision = hookResult;
                    return hookResult;
                }

                if (request.Decision != ScriptHookResult.Continue)
                {
                    return request.Decision;
                }
            }

            var result = TryInvokeHook<OnShopPriceBeforeHook>(
                ScriptHookKeys.OnShopPriceBeforeOperation(request.Operation),
                request.Player,
                handler => handler(new ScriptContext(), request),
                requirePlayer: false);
            if (result != ScriptHookResult.Continue)
            {
                request.Decision = result;
                return result;
            }

            if (request.Decision != ScriptHookResult.Continue)
            {
                return request.Decision;
            }

            result = TryInvokeHook<OnShopPriceBeforeHook>(
                ScriptHookKeys.OnShopPriceBefore,
                request.Player,
                handler => handler(new ScriptContext(), request),
                requirePlayer: false);
            if (result != ScriptHookResult.Continue)
            {
                request.Decision = result;
                return result;
            }

            return request.Decision;
        }

        public ScriptHookResult TryHandleShopPriceAfter(ShopPriceResult result)
        {
            if (!Enabled || result == null)
            {
                return ScriptHookResult.Continue;
            }

            if (result.NPC != null)
            {
                var hookResult = TryInvokeHook<OnShopPriceAfterHook>(
                    ScriptHookKeys.OnShopPriceAfterNpc(result.Operation, result.NPC.ObjectId),
                    result.Player,
                    handler => handler(new ScriptContext(), result),
                    requirePlayer: false);
                if (hookResult != ScriptHookResult.Continue)
                {
                    return hookResult;
                }
            }

            var operationResult = TryInvokeHook<OnShopPriceAfterHook>(
                ScriptHookKeys.OnShopPriceAfterOperation(result.Operation),
                result.Player,
                handler => handler(new ScriptContext(), result),
                requirePlayer: false);
            if (operationResult != ScriptHookResult.Continue)
            {
                return operationResult;
            }

            return TryInvokeHook<OnShopPriceAfterHook>(
                ScriptHookKeys.OnShopPriceAfter,
                result.Player,
                handler => handler(new ScriptContext(), result),
                requirePlayer: false);
        }

        public ScriptHookResult TryHandleMarketFeeBefore(MarketFeeRequest request)
        {
            if (!Enabled || request == null)
            {
                return ScriptHookResult.Continue;
            }

            if (request.NPC != null)
            {
                var hookResult = TryInvokeHook<OnMarketFeeBeforeHook>(
                    ScriptHookKeys.OnMarketFeeBeforeNpc(request.Operation, request.NPC.ObjectId),
                    request.Player,
                    handler => handler(new ScriptContext(), request),
                    requirePlayer: false);
                if (hookResult != ScriptHookResult.Continue)
                {
                    request.Decision = hookResult;
                    return hookResult;
                }

                if (request.Decision != ScriptHookResult.Continue)
                {
                    return request.Decision;
                }
            }

            var result = TryInvokeHook<OnMarketFeeBeforeHook>(
                ScriptHookKeys.OnMarketFeeBeforeOperation(request.Operation),
                request.Player,
                handler => handler(new ScriptContext(), request),
                requirePlayer: false);
            if (result != ScriptHookResult.Continue)
            {
                request.Decision = result;
                return result;
            }

            if (request.Decision != ScriptHookResult.Continue)
            {
                return request.Decision;
            }

            result = TryInvokeHook<OnMarketFeeBeforeHook>(
                ScriptHookKeys.OnMarketFeeBefore,
                request.Player,
                handler => handler(new ScriptContext(), request),
                requirePlayer: false);
            if (result != ScriptHookResult.Continue)
            {
                request.Decision = result;
                return result;
            }

            return request.Decision;
        }

        public ScriptHookResult TryHandleMarketFeeAfter(MarketFeeResult result)
        {
            if (!Enabled || result == null)
            {
                return ScriptHookResult.Continue;
            }

            if (result.NPC != null)
            {
                var hookResult = TryInvokeHook<OnMarketFeeAfterHook>(
                    ScriptHookKeys.OnMarketFeeAfterNpc(result.Operation, result.NPC.ObjectId),
                    result.Player,
                    handler => handler(new ScriptContext(), result),
                    requirePlayer: false);
                if (hookResult != ScriptHookResult.Continue)
                {
                    return hookResult;
                }
            }

            var operationResult = TryInvokeHook<OnMarketFeeAfterHook>(
                ScriptHookKeys.OnMarketFeeAfterOperation(result.Operation),
                result.Player,
                handler => handler(new ScriptContext(), result),
                requirePlayer: false);
            if (operationResult != ScriptHookResult.Continue)
            {
                return operationResult;
            }

            return TryInvokeHook<OnMarketFeeAfterHook>(
                ScriptHookKeys.OnMarketFeeAfter,
                result.Player,
                handler => handler(new ScriptContext(), result),
                requirePlayer: false);
        }

        public ScriptHookResult TryHandleMailCostBefore(MailCostRequest request)
        {
            if (!Enabled || request == null)
            {
                return ScriptHookResult.Continue;
            }

            var result = TryInvokeHook<OnMailCostBeforeHook>(
                ScriptHookKeys.OnMailCostBeforeOperation(request.Operation),
                request.Player,
                handler => handler(new ScriptContext(), request),
                requirePlayer: false);
            if (result != ScriptHookResult.Continue)
            {
                request.Decision = result;
                return result;
            }

            if (request.Decision != ScriptHookResult.Continue)
            {
                return request.Decision;
            }

            result = TryInvokeHook<OnMailCostBeforeHook>(
                ScriptHookKeys.OnMailCostBefore,
                request.Player,
                handler => handler(new ScriptContext(), request),
                requirePlayer: false);
            if (result != ScriptHookResult.Continue)
            {
                request.Decision = result;
                return result;
            }

            return request.Decision;
        }

        public ScriptHookResult TryHandleMailCostAfter(MailCostResult result)
        {
            if (!Enabled || result == null)
            {
                return ScriptHookResult.Continue;
            }

            var operationResult = TryInvokeHook<OnMailCostAfterHook>(
                ScriptHookKeys.OnMailCostAfterOperation(result.Operation),
                result.Player,
                handler => handler(new ScriptContext(), result),
                requirePlayer: false);
            if (operationResult != ScriptHookResult.Continue)
            {
                return operationResult;
            }

            return TryInvokeHook<OnMailCostAfterHook>(
                ScriptHookKeys.OnMailCostAfter,
                result.Player,
                handler => handler(new ScriptContext(), result),
                requirePlayer: false);
        }

        public ScriptHookResult TryHandleEconomyRateBefore(EconomyRateRequest request)
        {
            if (!Enabled || request == null)
            {
                return ScriptHookResult.Continue;
            }

            var result = TryInvokeHook<OnEconomyRateBeforeHook>(
                ScriptHookKeys.OnEconomyRateBeforeType(request.Type),
                request.Player,
                handler => handler(new ScriptContext(), request),
                requirePlayer: false);

            if (result != ScriptHookResult.Continue)
            {
                request.Decision = result;
                return result;
            }

            result = TryInvokeHook<OnEconomyRateBeforeHook>(
                ScriptHookKeys.OnEconomyRateBefore,
                request.Player,
                handler => handler(new ScriptContext(), request),
                requirePlayer: false);

            if (result != ScriptHookResult.Continue)
            {
                request.Decision = result;
                return result;
            }

            return request.Decision;
        }

        public ScriptHookResult TryHandleEconomyRateAfter(EconomyRateResult result)
        {
            if (!Enabled || result == null)
            {
                return ScriptHookResult.Continue;
            }

            var hookResult = TryInvokeHook<OnEconomyRateAfterHook>(
                ScriptHookKeys.OnEconomyRateAfterType(result.Type),
                result.Player,
                handler => handler(new ScriptContext(), result),
                requirePlayer: false);

            if (hookResult != ScriptHookResult.Continue)
            {
                return hookResult;
            }

            return TryInvokeHook<OnEconomyRateAfterHook>(
                ScriptHookKeys.OnEconomyRateAfter,
                result.Player,
                handler => handler(new ScriptContext(), result),
                requirePlayer: false);
        }

        public ScriptHookResult TryHandleActivityProgressBefore(ActivityProgressRequest request)
        {
            if (!Enabled || request == null)
            {
                return ScriptHookResult.Continue;
            }

            var hookResult = TryInvokeHook<OnActivityProgressBeforeHook>(
                ScriptHookKeys.OnActivityProgressBeforeKey(request.Descriptor.SourceType, request.Descriptor.ActivityKey),
                null,
                handler => handler(new ScriptContext(), request),
                requirePlayer: false);
            if (hookResult != ScriptHookResult.Continue)
            {
                request.Decision = hookResult;
                return hookResult;
            }

            if (request.Decision != ScriptHookResult.Continue)
            {
                return request.Decision;
            }

            hookResult = TryInvokeHook<OnActivityProgressBeforeHook>(
                ScriptHookKeys.OnActivityProgressBefore,
                null,
                handler => handler(new ScriptContext(), request),
                requirePlayer: false);
            if (hookResult != ScriptHookResult.Continue)
            {
                request.Decision = hookResult;
                return hookResult;
            }

            return request.Decision;
        }

        public ScriptHookResult TryHandleActivityProgressAfter(ActivityProgressResult result)
        {
            if (!Enabled || result == null)
            {
                return ScriptHookResult.Continue;
            }

            var hookResult = TryInvokeHook<OnActivityProgressAfterHook>(
                ScriptHookKeys.OnActivityProgressAfterKey(result.Descriptor.SourceType, result.Descriptor.ActivityKey),
                null,
                handler => handler(new ScriptContext(), result),
                requirePlayer: false);
            if (hookResult != ScriptHookResult.Continue)
            {
                return hookResult;
            }

            return TryInvokeHook<OnActivityProgressAfterHook>(
                ScriptHookKeys.OnActivityProgressAfter,
                null,
                handler => handler(new ScriptContext(), result),
                requirePlayer: false);
        }

        public ScriptHookResult TryHandleActivityResultBefore(ActivityResultRequest request)
        {
            if (!Enabled || request == null)
            {
                return ScriptHookResult.Continue;
            }

            var hookResult = TryInvokeHook<OnActivityResultBeforeHook>(
                ScriptHookKeys.OnActivityResultBeforeKey(request.Descriptor.SourceType, request.Descriptor.ActivityKey),
                null,
                handler => handler(new ScriptContext(), request),
                requirePlayer: false);
            if (hookResult != ScriptHookResult.Continue)
            {
                request.Decision = hookResult;
                return hookResult;
            }

            if (request.Decision != ScriptHookResult.Continue)
            {
                return request.Decision;
            }

            hookResult = TryInvokeHook<OnActivityResultBeforeHook>(
                ScriptHookKeys.OnActivityResultBefore,
                null,
                handler => handler(new ScriptContext(), request),
                requirePlayer: false);
            if (hookResult != ScriptHookResult.Continue)
            {
                request.Decision = hookResult;
                return hookResult;
            }

            return request.Decision;
        }

        public ScriptHookResult TryHandleActivityResultAfter(ActivityResult result)
        {
            if (!Enabled || result == null)
            {
                return ScriptHookResult.Continue;
            }

            var hookResult = TryInvokeHook<OnActivityResultAfterHook>(
                ScriptHookKeys.OnActivityResultAfterKey(result.Descriptor.SourceType, result.Descriptor.ActivityKey),
                null,
                handler => handler(new ScriptContext(), result),
                requirePlayer: false);
            if (hookResult != ScriptHookResult.Continue)
            {
                return hookResult;
            }

            return TryInvokeHook<OnActivityResultAfterHook>(
                ScriptHookKeys.OnActivityResultAfter,
                null,
                handler => handler(new ScriptContext(), result),
                requirePlayer: false);
        }

        public ScriptHookResult TryHandleActivityRewardBefore(ActivityRewardRequest request)
        {
            if (!Enabled || request == null)
            {
                return ScriptHookResult.Continue;
            }

            var hookResult = TryInvokeHook<OnActivityRewardBeforeHook>(
                ScriptHookKeys.OnActivityRewardBeforeKey(request.Descriptor.SourceType, request.Descriptor.ActivityKey),
                null,
                handler => handler(new ScriptContext(), request),
                requirePlayer: false);
            if (hookResult != ScriptHookResult.Continue)
            {
                request.Decision = hookResult;
                return hookResult;
            }

            if (request.Decision != ScriptHookResult.Continue)
            {
                return request.Decision;
            }

            hookResult = TryInvokeHook<OnActivityRewardBeforeHook>(
                ScriptHookKeys.OnActivityRewardBefore,
                null,
                handler => handler(new ScriptContext(), request),
                requirePlayer: false);
            if (hookResult != ScriptHookResult.Continue)
            {
                request.Decision = hookResult;
                return hookResult;
            }

            return request.Decision;
        }

        public ScriptHookResult TryHandleActivityRewardAfter(ActivityRewardResult result)
        {
            if (!Enabled || result == null)
            {
                return ScriptHookResult.Continue;
            }

            var hookResult = TryInvokeHook<OnActivityRewardAfterHook>(
                ScriptHookKeys.OnActivityRewardAfterKey(result.Descriptor.SourceType, result.Descriptor.ActivityKey),
                null,
                handler => handler(new ScriptContext(), result),
                requirePlayer: false);
            if (hookResult != ScriptHookResult.Continue)
            {
                return hookResult;
            }

            return TryInvokeHook<OnActivityRewardAfterHook>(
                ScriptHookKeys.OnActivityRewardAfter,
                null,
                handler => handler(new ScriptContext(), result),
                requirePlayer: false);
        }

        private List<PlayerRegionDefinition> FindActivePlayerRegions(
            ScriptRegistry registry,
            string mapFileName,
            int x,
            int y)
        {
            var active = new List<PlayerRegionDefinition>();
            foreach (var definition in registry.Regions.GetByMap(mapFileName))
            {
                if (definition.Contains(x, y))
                {
                    active.Add(definition);
                }
            }

            return active;
        }

        private List<PlayerRegionEvent> BuildPlayerRegionEvents(
            TPlayObject player,
            ScriptRegistry registry,
            string toMapFileName,
            int toX,
            int toY,
            PlayerRegionTransitionReason reason,
            string fromMapFileName,
            int? fromX,
            int? fromY,
            IReadOnlyList<PlayerRegionDefinition> activeRegions)
        {
            var events = new List<PlayerRegionEvent>();
            var activeIds = new HashSet<string>(activeRegions.Select(region => region.Id), StringComparer.Ordinal);
            PlayerRegionPlayerState previousState = null;
            var stateKey = GetPlayerRegionStateKey(player);

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_playerRegionGate, 46, "GameSvr/Scripting/ScriptManager.cs :: _playerRegionGate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    _playerRegionStates.TryGetValue(stateKey, out previousState);

                    var resolvedFromMap = ResolveFromMapFileName(player, previousState, fromMapFileName);
                    var resolvedFromX = fromX ?? previousState?.X ?? player.m_nCurrX;
                    var resolvedFromY = fromY ?? previousState?.Y ?? player.m_nCurrY;

                    if (previousState != null)
                    {
                        foreach (var previousRegionId in previousState.ActiveRegionIds)
                        {
                            if (activeIds.Contains(previousRegionId))
                            {
                                continue;
                            }

                            if (registry.Regions.TryGet(previousRegionId, out var previousRegion))
                            {
                                events.Add(new PlayerRegionEvent(
                                    player,
                                    resolvedFromMap,
                                    resolvedFromX,
                                    resolvedFromY,
                                    toMapFileName,
                                    toX,
                                    toY,
                                    previousRegion,
                                    PlayerRegionEventType.Leave,
                                    reason));
                            }
                        }
                    }

                    var previousIds = previousState?.ActiveRegionIds ?? EmptyRegionIds;
                    foreach (var activeRegion in activeRegions)
                    {
                        if (previousIds.Contains(activeRegion.Id))
                        {
                            continue;
                        }

                        events.Add(new PlayerRegionEvent(
                            player,
                            resolvedFromMap,
                            resolvedFromX,
                            resolvedFromY,
                            toMapFileName,
                            toX,
                            toY,
                            activeRegion,
                            PlayerRegionEventType.Enter,
                            reason));
                    }

                    _playerRegionStates[stateKey] = new PlayerRegionPlayerState(
                        toMapFileName,
                        toX,
                        toY,
                        activeIds);
                }
            }

            return events;
        }

        private static readonly HashSet<string> EmptyRegionIds = new HashSet<string>(StringComparer.Ordinal);

        private static string ResolveFromMapFileName(
            TPlayObject player,
            PlayerRegionPlayerState previousState,
            string explicitFromMapFileName)
        {
            if (LogicKey.TryNormalize(explicitFromMapFileName, out var normalizedExplicit))
            {
                return normalizedExplicit;
            }

            if (previousState != null)
            {
                return previousState.MapFileName;
            }

            if (LogicKey.TryNormalize(player?.m_sMapFileName, out var normalizedPlayerMapFileName))
            {
                return normalizedPlayerMapFileName;
            }

            if (LogicKey.TryNormalize(player?.m_sMapName, out var normalizedPlayerMapName))
            {
                return normalizedPlayerMapName;
            }

            return string.Empty;
        }

        private static int GetPlayerRegionStateKey(TPlayObject player)
        {
            return player.ObjectId != 0 ? player.ObjectId : RuntimeHelpers.GetHashCode(player);
        }

        private void ClearPlayerRegionStates()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_playerRegionGate, 46, "GameSvr/Scripting/ScriptManager.cs :: _playerRegionGate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    _playerRegionStates.Clear();
                }
            }
        }

        private sealed class PlayerRegionPlayerState
        {
            public PlayerRegionPlayerState(string mapFileName, int x, int y, HashSet<string> activeRegionIds)
            {
                MapFileName = mapFileName ?? string.Empty;
                X = x;
                Y = y;
                ActiveRegionIds = activeRegionIds ?? new HashSet<string>(StringComparer.Ordinal);
            }

            public string MapFileName { get; }
            public int X { get; }
            public int Y { get; }
            public HashSet<string> ActiveRegionIds { get; }
        }

        public bool HasRegisteredKey(string hookKey)
        {
            return !string.IsNullOrWhiteSpace(hookKey) && CurrentRegistry.Contains(hookKey);
        }

        public bool TryHandleNpcPage(
            TPlayObject player,
            string npcFileName,
            int npcObjectId,
            string pageKey,
            string input,
            out NpcPageCall call,
            out NpcDialog dialog)
        {
            call = null;
            dialog = null;

            if (!Enabled || player == null || string.IsNullOrWhiteSpace(npcFileName) || string.IsNullOrWhiteSpace(pageKey))
            {
                return false;
            }

            var keyParts = NpcPageKeys.Parse(pageKey);
            if (string.IsNullOrEmpty(keyParts.PageKey))
            {
                return false;
            }

            var registry = CurrentRegistry;
            foreach (var alias in NpcFileNameAliases.Enumerate(npcFileName))
            {
                if (TryHandleNpcPageCore(registry, player, alias, npcObjectId, keyParts.PageKey, keyParts, input, out call, out dialog))
                {
                    return true;
                }

                if (!string.Equals(keyParts.PageKey, keyParts.DefinitionKey, StringComparison.OrdinalIgnoreCase)
                    && TryHandleNpcPageCore(registry, player, alias, npcObjectId, keyParts.DefinitionKey, keyParts, input, out call, out dialog))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool TryHandleNpcPageCore(
            ScriptRegistry registry,
            TPlayObject player,
            string npcFileName,
            int npcObjectId,
            string handlerPageKey,
            NpcPageKeyParts keyParts,
            string input,
            out NpcPageCall call,
            out NpcDialog dialog)
        {
            call = null;
            dialog = null;

            var hookKey = ScriptHookKeys.OnNpcPage(npcFileName, handlerPageKey);
            if (!ScriptDispatchPolicy.ShouldTryCSharp(hookKey))
            {
                return false;
            }

            if (!registry.TryGetHandler<OnNpcPageHook>(hookKey, out var handler))
            {
                return false;
            }

            if (!ScriptExecutionBudget.TryEnterInvocation("csharp-npc-page:" + hookKey, out var executionBudgetScope))
            {
                return false;
            }

            using var scriptExecutionBudget = executionBudgetScope;
            call = new NpcPageCall(
                npcFileName,
                npcObjectId,
                keyParts.PageKey,
                keyParts.DefinitionKey,
                keyParts.Args,
                input);
            dialog = new NpcDialog();

            var metricsEnabled = M2Share.g_Config?.ScriptsRuntimeMetricsEnabled ?? false;
            var startTicks = metricsEnabled ? ScriptRuntimeMetrics.GetTimestamp() : 0;
            var startAllocatedBytes = metricsEnabled ? ScriptRuntimeMetrics.GetAllocatedBytesForCurrentThread() : 0;
            var scriptException = false;

            try
            {
                if (ScriptTrace.IsEnabled(player))
                {
                    ScriptTrace.Record(player, "[C#] NPC_PAGE " + LogicKey.NormalizeOrThrow(hookKey));
                }

                var handled = handler(new ScriptContext(player), player, call, dialog);
                if (ScriptTrace.IsEnabled(player))
                {
                    ScriptTrace.Record(player, "[C#] NPC_PAGE_DONE " + LogicKey.NormalizeOrThrow(hookKey) + " -> " + handled);
                }

                return handled;
            }
            catch (Exception ex)
            {
                scriptException = true;
                dialog.Clear();
                dialog.Say("C# NPC脚本执行失败。");
                dialog.Close();
                M2Share.MainOutMessage("[CSharpScripts] NPC页面执行失败 key="
                    + LogicKey.NormalizeOrThrow(hookKey)
                    + " player="
                    + (player?.m_sCharName ?? string.Empty)
                    + " npcFile="
                    + (npcFileName ?? string.Empty)
                    + " npcObjectId="
                    + npcObjectId
                    + " page="
                    + (keyParts?.PageKey ?? string.Empty)
                    + " definition="
                    + (keyParts?.DefinitionKey ?? string.Empty)
                    + " inputLength="
                    + (input?.Length ?? 0)
                    + " error="
                    + ex);
                return true;
            }
            finally
            {
                if (metricsEnabled)
                {
                    ScriptRuntimeMetrics.RecordCSharpHandler(
                        hookKey,
                        ScriptRuntimeMetrics.GetTimestamp() - startTicks,
                        ScriptRuntimeMetrics.GetAllocatedBytesForCurrentThread() - startAllocatedBytes,
                        scriptException);
                }
            }
        }

        public void Dispose()
        {
            Stop();
        }
    }
}
