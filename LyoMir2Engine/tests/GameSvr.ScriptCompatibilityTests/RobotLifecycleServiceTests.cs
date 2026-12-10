using System.Reflection;
using System.Text;
using GameSvr.Configs;
using GameSvr.Scripting;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class RobotLifecycleServiceTests
{
    [Theory]
    [InlineData(null, true)]
    [InlineData("1", true)]
    [InlineData("0", false)]
    [InlineData("false", false)]
    [InlineData("off", false)]
    public void FeatureFlagControlsUnifiedCoordinationWithoutRemovingFacade(string? value, bool expected)
    {
        string? previous = Environment.GetEnvironmentVariable(RobotLifecycleFeature.EnvironmentVariable);
        try
        {
            Environment.SetEnvironmentVariable(RobotLifecycleFeature.EnvironmentVariable, value);
            var engine = new UserEngine();
            try
            {
                Assert.Equal(expected, engine.RobotLifecycle.UnifiedServiceEnabled);
                Assert.Equal(expected, engine.RobotLifecycle.Snapshot().UnifiedServiceEnabled);
                Assert.Equal(0, engine.RobotLifecycle.QueueConfiguredRobots(new AutoLoginRobotQueueOptions()).ConfiguredCount);
            }
            finally
            {
                engine.RobotLifecycle.Dispose();
            }
        }
        finally
        {
            Environment.SetEnvironmentVariable(RobotLifecycleFeature.EnvironmentVariable, previous);
        }
    }

    [Fact]
    public void QueueConfiguredRobotsPreservesDeduplicationLimitsAndMappingThroughLifecycleFacade()
    {
        IList<AutoLoginEntry>? previousEntries = M2Share.g_AutoLoginList;
        IList<TStartPoint>? previousStartPoints = M2Share.StartPointList;
        GameSvrConfig? previousConfig = M2Share.g_Config;
        string previousConfigPath = M2Share.sConfigPath;
        string previousDummyConfig = M2Share.g_DummyConfigFileName;
        string directory = CreateTemporaryDirectory();
        var engine = new UserEngine();
        try
        {
            M2Share.StartPointList = new List<TStartPoint>();
            M2Share.g_Config = new GameSvrConfig
            {
                sHomeMap = "LifecycleMap",
                nHomeX = 31,
                nHomeY = 42,
                sEnvirDir = "Envir",
                sAIConfigListFileName = "AIList.txt",
                sHeroAIConfigListFileName = "HeroAIList.txt"
            };
            M2Share.sConfigPath = directory;
            M2Share.g_DummyConfigFileName = "RobotConfig.txt";
            M2Share.g_AutoLoginList = new List<AutoLoginEntry>
            {
                new() { CharacterName = "Alpha" },
                new() { CharacterName = "alpha" },
                new() { CharacterName = "Beta" },
                new() { CharacterName = "Gamma" }
            };

            AutoLoginRobotQueueResult result = engine.RobotLifecycle.QueueConfiguredRobots(new AutoLoginRobotQueueOptions
            {
                StartAiThread = false,
                RequireMapExists = false,
                ValidateMapCoordinates = false,
                SkipExistingOnlineCharacters = false,
                SuppressExistingRobotWarnings = true,
                MaxQueueAdds = 2
            });

            Assert.True(result.Success);
            Assert.Equal(2, result.QueuedCount);
            Assert.Equal(1, result.DuplicateCount);
            Assert.Empty(result.Warnings);
            IReadOnlyList<TAILogon> queued = engine.SnapshotQueuedAILogons();
            Assert.Equal(new[] { "Alpha", "Beta" }, queued.Select(item => item.sCharName));
            Assert.All(queued, item =>
            {
                Assert.Equal("LifecycleMap", item.sMapName);
                Assert.Equal((short)31, item.nX);
                Assert.Equal((short)42, item.nY);
                Assert.Equal("RobotConfig.txt", item.sConfigFileName);
            });
            Assert.Equal(1, engine.RobotLifecycle.Snapshot().QueueOperations);
        }
        finally
        {
            engine.RobotLifecycle.Dispose();
            M2Share.g_AutoLoginList = previousEntries;
            M2Share.StartPointList = previousStartPoints;
            M2Share.g_Config = previousConfig;
            M2Share.sConfigPath = previousConfigPath;
            M2Share.g_DummyConfigFileName = previousDummyConfig;
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void RuntimeSaveAndRestorePreserveEveryTAILogonFieldThroughLifecycleFacade()
    {
        string directory = CreateTemporaryDirectory();
        string stateFile = Path.Combine(directory, "runtime.json");
        var source = new UserEngine();
        var target = new UserEngine();
        try
        {
            TAILogon expected = CreateFullAILogon("LifecycleRobot", 7);
            source.AddAILogon(expected);

            RobotPlayerRuntimeStateResult saved = source.RobotLifecycle.SaveRuntimeState(stateFile);
            Assert.True(saved.Success, saved.GetSummary());
            Assert.Equal(1, saved.CapturedQueuedCount);

            RobotPlayerRuntimeStateResult restored = target.RobotLifecycle.RestoreRuntimeState(stateFile, new RobotPlayerRuntimeStateOptions
            {
                StartAiThread = false,
                RequireMapExists = false,
                ValidateMapCoordinates = false,
                SkipExistingOnlineCharacters = false
            });

            Assert.True(restored.Success, restored.GetSummary());
            Assert.Equal(1, restored.QueuedCount);
            TAILogon actual = Assert.Single(target.SnapshotQueuedAILogons());
            AssertTAILogonEqual(expected, actual);
            Assert.Equal(1, source.RobotLifecycle.Snapshot().RuntimeSaveOperations);
            Assert.Equal(1, target.RobotLifecycle.Snapshot().RuntimeRestoreOperations);
        }
        finally
        {
            source.RobotLifecycle.Dispose();
            target.RobotLifecycle.Dispose();
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void DirtyThrottleAndForcedFlushAreOwnedByLifecycleService()
    {
        string directory = CreateTemporaryDirectory();
        string previousConfigPath = M2Share.sConfigPath;
        GameSvrConfig? previousConfig = M2Share.g_Config;
        var engine = new UserEngine();
        try
        {
            M2Share.sConfigPath = directory;
            M2Share.g_Config = new GameSvrConfig { sEnvirDir = "Envir" };

            RobotPlayerRuntimeStateResult first = engine.RobotLifecycle.FlushRuntimeStateSnapshot(force: true);
            Assert.NotNull(first);
            engine.RobotLifecycle.MarkRuntimeStateDirty();
            Assert.True(engine.RobotLifecycle.Snapshot().RuntimeStateDirty);
            Assert.Null(engine.RobotLifecycle.FlushRuntimeStateSnapshot(force: false));
            Assert.True(engine.RobotLifecycle.Snapshot().RuntimeStateDirty);

            RobotPlayerRuntimeStateResult forced = engine.RobotLifecycle.FlushRuntimeStateSnapshot(force: true);
            Assert.NotNull(forced);
            RobotLifecycleSnapshot snapshot = engine.RobotLifecycle.Snapshot();
            Assert.False(snapshot.RuntimeStateDirty);
            Assert.Equal(2, snapshot.RuntimeSaveOperations);
            Assert.True(snapshot.LastRuntimeSaveTick > 0);
        }
        finally
        {
            engine.RobotLifecycle.Dispose();
            M2Share.sConfigPath = previousConfigPath;
            M2Share.g_Config = previousConfig;
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void HotReloadWatcherLifecycleIsOwnedByLifecycleService()
    {
        string directory = CreateTemporaryDirectory();
        string configuredPath = Path.Combine(directory, "RobotConfig.txt");
        File.WriteAllText(configuredPath, string.Empty, new UTF8Encoding(false));
        var engine = new UserEngine();
        try
        {
            engine.AddAIPlayObjectForValidation(new RobotPlayObject
            {
                m_sCharName = "LifecycleRobot",
                m_sFilePath = directory,
                m_sConfigFileName = "RobotConfig.txt"
            });

            engine.RobotLifecycle.StartOrRefreshHotReload();
            RobotLifecycleSnapshot running = engine.RobotLifecycle.Snapshot();
            Assert.True(running.HotReload.Running);
            Assert.True(engine.RobotLifecycle.IsWatchedPathForValidation(configuredPath));
            Assert.True(engine.RobotLifecycle.NotifyChangedForValidation(configuredPath));

            engine.RobotLifecycle.StopHotReload();
            RobotPlayerConfigHotReloadStatus stopped = engine.RobotLifecycle.GetHotReloadStatus();
            Assert.False(stopped.Running);
            Assert.Equal(0, stopped.WatchedFileCount);
        }
        finally
        {
            engine.RobotLifecycle.Dispose();
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void UnavailablePersistenceReturnsStructuredErrorsInsteadOfThrowing()
    {
        RobotLifecyclePersistenceResult result = RobotLifecycleService.CreateUnavailablePersistenceResult();

        Assert.False(result.RuntimeState.Success);
        Assert.False(result.CharacterState.Success);
        Assert.NotEmpty(result.RuntimeState.StateFilePath);
        Assert.NotEmpty(result.CharacterState.StateFilePath);
        Assert.Contains("UserEngine", Assert.Single(result.RuntimeState.Errors));
        Assert.Contains("RobotLifecycleService", Assert.Single(result.CharacterState.Errors));
    }

    [Fact]
    public void ProductionEntrypointsUseLifecycleFacadeAndUserEngineNoLongerOwnsLegacyStateFields()
    {
        string root = FindRepositoryRoot();
        string gameApp = Read(root, "GameSvr", "GameApp.cs");
        string appService = Read(root, "GameSvr", "AppService.cs");
        string admin = Read(root, "GameSvr", "GameAdminRobotControlService.cs");
        string command = Read(root, "GameSvr", "Command", "Commands", "CreateAIUserCommand.cs");
        string npc = Read(root, "GameSvr", "Npcs", "NormNpc.Action.cs");
        string userEngine = Read(root, "GameSvr", "UsrSystem", "UsrEngn.cs");

        Assert.Contains("RobotLifecycle.RestoreRuntimeState", gameApp);
        Assert.Contains("RobotLifecycle.QueueConfiguredRobots", gameApp);
        Assert.Contains("RobotLifecycle.SaveRuntimeAndCharacterState", appService);
        Assert.Contains("RobotLifecycle.QueueConfiguredRobots", admin);
        Assert.Contains("RobotLifecycle.RestoreRuntimeState", admin);
        Assert.Contains("RobotLifecycle.SaveRuntimeState", admin);
        Assert.Contains("RobotLifecycle.QueueDummyRobots", command);
        Assert.Contains("RobotLifecycle.QueueDummyRobots", npc);

        Assert.DoesNotContain("m_dwAIRuntimeStateSaveTick", userEngine);
        Assert.DoesNotContain("m_boAIRuntimeStateDirty", userEngine);
        Assert.DoesNotContain("_aiConfigHotReloadService", userEngine);
        Assert.DoesNotContain("RobotPlayerRuntimeStateService.", gameApp + appService + admin + command + npc);
        Assert.DoesNotContain("AutoLoginRobotService.", gameApp + appService + admin + command + npc);
    }

    [Fact]
    public void RetiredCompatibilityServicesAreAbsentAndPersistenceAdaptersStayInternal()
    {
        Assembly gameAssembly = typeof(UserEngine).Assembly;
        string[] retiredTypes =
        {
            "GameSvr.Scripting.AutoLoginRobotService",
            "GameSvr.Scripting.RobotPlayerRuntimeStateService",
            "GameSvr.Scripting.RobotPlayerCharacterStateService",
            "GameSvr.Scripting.RobotPlayerConfigHotReloadService"
        };

        Assert.All(retiredTypes, typeName => Assert.Null(gameAssembly.GetType(typeName)));

        Type runtimeStore = gameAssembly.GetType("GameSvr.Scripting.RobotRuntimeStateStore")!;
        Type characterStore = gameAssembly.GetType("GameSvr.Scripting.RobotCharacterStateStore")!;
        Type reloadMonitor = gameAssembly.GetType("GameSvr.Scripting.RobotConfigHotReloadMonitor")!;
        Assert.NotNull(runtimeStore);
        Assert.NotNull(characterStore);
        Assert.NotNull(reloadMonitor);
        Assert.False(runtimeStore.IsPublic);
        Assert.False(characterStore.IsPublic);
        Assert.False(reloadMonitor.IsPublic);
    }

    [Fact]
    public void LifecycleFacadeIsTheOnlyProductionOwnerOfQueuePersistenceAndHotReload()
    {
        string root = FindRepositoryRoot();
        string scriptingRoot = Path.Combine(root, "src", "GameSvr", "Scripting");
        string[] retiredFiles =
        {
            "AutoLoginRobotService.cs",
            "RobotPlayerRuntimeStateService.cs",
            "RobotPlayerCharacterStateService.cs",
            "RobotPlayerConfigHotReloadService.cs"
        };
        Assert.All(retiredFiles, fileName => Assert.False(File.Exists(Path.Combine(scriptingRoot, fileName)), fileName));

        string lifecycle = Read(root, "GameSvr", "Scripting", "RobotLifecycleService.cs")
            + Read(root, "GameSvr", "Scripting", "RobotLifecycle.AutoLogin.cs");
        Assert.Contains("QueueDummyRobotsCore", lifecycle);
        Assert.Contains("QueueConfiguredRobotsCore", lifecycle);
        Assert.Contains("RobotRuntimeStateStore", lifecycle);
        Assert.Contains("RobotCharacterStateStore", lifecycle);
        Assert.Contains("RobotConfigHotReloadMonitor", lifecycle);

        string[] retiredTypeNames = retiredFiles.Select(path => Path.GetFileNameWithoutExtension(path)!).ToArray();
        string productionSource = string.Join(
            "\n",
            Directory.GetFiles(Path.Combine(root, "src", "GameSvr"), "*.cs", SearchOption.AllDirectories)
                .Select(path => File.ReadAllText(path, Encoding.UTF8)));
        Assert.All(retiredTypeNames, typeName => Assert.DoesNotContain(typeName, productionSource, StringComparison.Ordinal));
    }

    [Fact]
    public void LifecycleDataContractsHaveExactlyOneSourceDefinition()
    {
        string root = FindRepositoryRoot();
        string scriptingRoot = Path.Combine(root, "src", "GameSvr", "Scripting");
        string[] sources = Directory.GetFiles(scriptingRoot, "*.cs", SearchOption.TopDirectoryOnly);
        string[] contractTypes =
        {
            nameof(AutoLoginRobotQueueOptions),
            nameof(AutoLoginRobotQueueResult),
            nameof(RobotPlayerRuntimeStateOptions),
            nameof(RobotPlayerRuntimeStateResult),
            nameof(RobotPlayerCharacterStateResult),
            nameof(RobotPlayerConfigHotReloadStatus)
        };

        foreach (string typeName in contractTypes)
        {
            int definitions = sources.Sum(path => CountOccurrences(
                File.ReadAllText(path, Encoding.UTF8),
                "class " + typeName));
            Assert.Equal(1, definitions);
        }

        string models = Read(root, "GameSvr", "Scripting", "RobotLifecycleModels.cs");
        Assert.All(contractTypes, typeName => Assert.Contains("class " + typeName, models, StringComparison.Ordinal));
    }

    [Fact]
    public void AutomaticRuntimeFlushDoesNotRebuildTheFullCharacterSnapshot()
    {
        string root = FindRepositoryRoot();
        string lifecycle = Read(root, "GameSvr", "Scripting", "RobotLifecycleService.cs");
        int methodStart = lifecycle.IndexOf(
            "internal RobotPlayerRuntimeStateResult FlushRuntimeStateSnapshot",
            StringComparison.Ordinal);
        int methodEnd = lifecycle.IndexOf(
            "internal void MarkRuntimeStateDirty",
            methodStart,
            StringComparison.Ordinal);
        Assert.True(methodStart >= 0 && methodEnd > methodStart);
        string flushMethod = lifecycle[methodStart..methodEnd];

        Assert.Contains("RobotRuntimeStateStore.Save", flushMethod, StringComparison.Ordinal);
        Assert.DoesNotContain("SaveRuntimeAndCharacterState", flushMethod, StringComparison.Ordinal);
        Assert.DoesNotContain("RobotCharacterStateStore.Save", flushMethod, StringComparison.Ordinal);
        Assert.Contains("RobotLifecycle.SaveRuntimeAndCharacterState", Read(root, "GameSvr", "AppService.cs"), StringComparison.Ordinal);
    }

    private static int CountOccurrences(string source, string value)
    {
        int count = 0;
        int offset = 0;
        while ((offset = source.IndexOf(value, offset, StringComparison.Ordinal)) >= 0)
        {
            count++;
            offset += value.Length;
        }

        return count;
    }

    private static string Read(string root, params string[] segments)
    {
        return File.ReadAllText(Path.Combine(new[] { root }.Concat(segments).ToArray()), Encoding.UTF8);
    }

    private static TAILogon CreateFullAILogon(string characterName, int seed)
    {
        return new TAILogon
        {
            sCharName = characterName,
            sMapName = "Map" + seed,
            sConfigFileName = "Config" + seed + ".txt",
            sHeroConfigFileName = "Hero" + seed + ".txt",
            sFilePath = "Root" + seed,
            sConfigListFileName = "ConfigList" + seed + ".txt",
            sHeroConfigListFileName = "HeroList" + seed + ".txt",
            nX = (short)(10 + seed),
            nY = (short)(20 + seed),
            boHasRuntimeState = true,
            sHomeMap = "Home" + seed,
            nHomeX = (short)(30 + seed),
            nHomeY = (short)(40 + seed),
            boProtectStatus = true,
            sManagedMapName = "Managed" + seed,
            nProtectTargetX = (short)(50 + seed),
            nProtectTargetY = (short)(60 + seed),
            boProtectOK = true,
            nGotoProtectXYCount = 70 + seed,
            nAutoReviveCount = 80 + seed
        };
    }

    private static void AssertTAILogonEqual(TAILogon expected, TAILogon actual)
    {
        foreach (FieldInfo field in typeof(TAILogon).GetFields(BindingFlags.Instance | BindingFlags.Public))
        {
            Assert.Equal(field.GetValue(expected), field.GetValue(actual));
        }
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Repository root was not found.");
    }

    private static string CreateTemporaryDirectory()
    {
        string path = Path.Combine(Path.GetTempPath(), "LyoMir2-RobotLifecycle-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }
}
