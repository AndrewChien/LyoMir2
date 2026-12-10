using System.Reflection;
using System.Text;
using System.Text.Json;
using GameSvr.Configs;
using GameSvr.Scripting;
using SystemModule;
using SystemModule.Common;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class RobotLegacyBehaviorContractTests
{
    private static readonly MethodInfo QuestActionParser =
        typeof(ScriptSystem).GetMethod(
            "LoadScriptFile_QuestAction",
            BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("TXT action parser was not found.");

    [Fact]
    public void VersionedContractMatchesRobotPlayObjectAndTAILogonPublicSurface()
    {
        using JsonDocument contract = LoadContract();
        JsonElement root = contract.RootElement;
        Assert.Equal(2, root.GetProperty("version").GetInt32());
        Assert.Equal("2026-07-14", root.GetProperty("effectiveDate").GetString());
        Assert.Equal(typeof(TPlayObject), typeof(RobotPlayObject).BaseType);

        foreach (JsonElement methodName in root.GetProperty("robotPlayObject").GetProperty("lifecycleMethods").EnumerateArray())
        {
            Assert.NotNull(typeof(RobotPlayObject).GetMethod(methodName.GetString()!, BindingFlags.Instance | BindingFlags.Public));
        }

        foreach (JsonElement methodName in root.GetProperty("robotPlayObject").GetProperty("configurationMethods").EnumerateArray())
        {
            Assert.NotNull(typeof(RobotPlayObject).GetMethod(methodName.GetString()!, BindingFlags.Instance | BindingFlags.Public));
        }

        ParameterInfo keepPrevious = typeof(RobotPlayObject)
            .GetMethod(nameof(RobotPlayObject.ReloadAIObjectConfig), new[] { typeof(bool) })!
            .GetParameters()
            .Single();
        Assert.True(keepPrevious.HasDefaultValue);
        Assert.Equal(true, keepPrevious.DefaultValue);

        string[] expectedFields = root.GetProperty("aiLogon").GetProperty("fields")
            .EnumerateArray()
            .Select(item => item.GetString()!)
            .OrderBy(item => item, StringComparer.Ordinal)
            .ToArray();
        string[] actualFields = typeof(TAILogon).GetFields(BindingFlags.Instance | BindingFlags.Public)
            .Select(field => field.Name)
            .OrderBy(item => item, StringComparer.Ordinal)
            .ToArray();
        Assert.Equal(expectedFields, actualFields);
    }

    [Fact]
    public void RobotPlayObjectStartStopAndFailedReloadKeepObservableLegacyState()
    {
        string directory = CreateTemporaryDirectory();
        string configPath = Path.Combine(directory, "RobotConfig.txt");
        File.WriteAllText(configPath, "[Info]`r`n", new UTF8Encoding(false));
        try
        {
            var robot = new RobotPlayObject
            {
                m_sCharName = "LifecycleRobot",
                m_sFilePath = directory,
                m_sConfigFileName = "RobotConfig.txt",
                m_nCurrX = 123,
                m_nCurrY = 234
            };

            robot.Start(TPathType.t_Fixed);
            Assert.True(robot.m_boAIStart);
            Assert.Equal((short)123, robot.m_nProtectTargetX);
            Assert.Equal((short)234, robot.m_nProtectTargetY);
            Assert.False(robot.m_boProtectOK);
            robot.Stop();
            Assert.False(robot.m_boAIStart);

            robot.LoadAIObjectConfig();
            Assert.True(robot.m_boAIConfigLoaded);
            Assert.Equal(Path.GetFullPath(configPath), Path.GetFullPath(robot.m_sAIConfigResolvedFileName));
            File.Delete(configPath);

            RobotAIConfigReloadResult reload = robot.ReloadAIObjectConfig();
            Assert.False(reload.Success);
            Assert.True(reload.KeptPrevious);
            Assert.True(robot.m_boAIConfigLoaded);
            Assert.Equal(Path.GetFullPath(configPath), Path.GetFullPath(robot.m_sAIConfigResolvedFileName));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void RobotLogonResolvesMapFileAndNeverUsesARealGatewayTransport()
    {
        var map = new Envirnoment
        {
            sMapName = "RobotMap",
            m_sMapFileName = "RobotMapFile"
        };
        var robot = new RobotPlayObject
        {
            m_PEnvir = map,
            m_sMapName = map.sMapName,
            m_sMapFileName = null!
        };

        Assert.Equal("RobotMapFile", robot.ResolveCurrentMapFileName());
        map.m_sMapFileName = string.Empty;
        Assert.Equal("RobotMap", robot.ResolveCurrentMapFileName());

        string root = FindRepositoryRoot();
        string player = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Players", "TPlayObject.cs"), Encoding.UTF8);
        string engine = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "UsrSystem", "UsrEngn.cs"), Encoding.UTF8);
        Assert.Contains("if (m_boAI || m_boOffLineFlag)", player, StringComparison.Ordinal);
        Assert.Contains("if (m_boAI)", player, StringComparison.Ordinal);
        Assert.Contains("Cert.m_sMapFileName = Map.m_sMapFileName;", engine, StringComparison.Ordinal);
    }

    [Fact]
    public void MissingRobotDatabaseCharacterStopsAfterTheFirstAttemptWithoutSleeping()
    {
        var previousLoader = HumDataService.RobotLoadOverrideForValidation;
        var previousStatus = HumDataService.RobotLoadStatusOverrideForValidation;
        var engine = new UserEngine();
        int attempts = 0;
        try
        {
            HumDataService.RobotLoadOverrideForValidation = (_, _, _, _) =>
            {
                Interlocked.Increment(ref attempts);
                return new THumDataInfo();
            };
            HumDataService.RobotLoadStatusOverrideForValidation = (_, _, _, _) =>
                RobotHumDataLoadStatus.CharacterNotFound;
            var robot = new RobotPlayObject
            {
                m_sCharName = "MissingDatabaseRobot",
                m_sMapName = "0"
            };

            Assert.False(engine.RestoreAICharacterStateFromDatabaseForValidation(robot));
            Assert.Equal(1, attempts);

            string source = File.ReadAllText(
                Path.Combine(FindRepositoryRoot(), "src", "GameSvr", "UsrSystem", "UsrEngn.cs"),
                Encoding.UTF8);
            Assert.DoesNotContain("Thread.Sleep(100)", source, StringComparison.Ordinal);
            Assert.Contains("loadStatus.IsTransient()", source, StringComparison.Ordinal);
        }
        finally
        {
            HumDataService.RobotLoadOverrideForValidation = previousLoader;
            HumDataService.RobotLoadStatusOverrideForValidation = previousStatus;
            engine.RobotLifecycle.Dispose();
        }
    }
    [Fact]
    public void TAILogonQueuePreservesFifoAndReturnsDeepSnapshots()
    {
        var engine = new UserEngine();
        TAILogon first = CreateFullAILogon("  Alpha  ", 1);
        TAILogon second = CreateFullAILogon("Beta", 2);
        engine.AddAILogon(first);
        engine.AddAILogon(second);

        Assert.Equal(new[] { "Alpha", "Beta" }, engine.SnapshotQueuedAICharacterNames());
        IReadOnlyList<TAILogon> snapshot = engine.SnapshotQueuedAILogons();
        Assert.Equal(2, snapshot.Count);
        AssertAILogonEqual(first, snapshot[0]);
        AssertAILogonEqual(second, snapshot[1]);

        snapshot[0].sMapName = "mutated";
        snapshot[0].nProtectTargetX = 999;
        IReadOnlyList<TAILogon> freshSnapshot = engine.SnapshotQueuedAILogons();
        Assert.Equal(first.sMapName, freshSnapshot[0].sMapName);
        Assert.Equal(first.nProtectTargetX, freshSnapshot[0].nProtectTargetX);

        Assert.Equal(1, engine.RemoveQueuedAILogon(" alpha "));
        Assert.Equal(new[] { "Beta" }, engine.SnapshotQueuedAICharacterNames());
        Assert.Equal(1, engine.ClearQueuedAILogons());
    }

    [Fact]
    public void RuntimeStateRoundTripsEveryTAILogonFieldAndRejectsDuplicatesCaseInsensitively()
    {
        string directory = CreateTemporaryDirectory();
        string path = Path.Combine(directory, "runtime-state.json");
        try
        {
            var engine = new UserEngine();
            TAILogon expected = CreateFullAILogon("RuntimeRobot", 7);
            engine.AddAILogon(expected);

            RobotPlayerRuntimeStateResult save = engine.RobotLifecycle.SaveRuntimeState(path);
            Assert.True(save.Success);
            Assert.Equal(1, save.CapturedQueuedCount);
            Assert.True(save.StateFileExists);
            using (JsonDocument document = JsonDocument.Parse(File.ReadAllText(path, Encoding.UTF8)))
            {
                Assert.Equal(1, document.RootElement.GetProperty("Version").GetInt32());
            }

            Assert.Equal(1, engine.ClearQueuedAILogons());
            var options = new RobotPlayerRuntimeStateOptions
            {
                StartAiThread = false,
                RequireMapExists = false,
                ValidateMapCoordinates = false,
                SkipExistingOnlineCharacters = false
            };
            RobotPlayerRuntimeStateResult restore = engine.RobotLifecycle.RestoreRuntimeState(path, options);
            Assert.True(restore.Success);
            Assert.Equal(1, restore.QueuedCount);
            AssertAILogonEqual(expected, Assert.Single(engine.SnapshotQueuedAILogons()));

            RobotPlayerRuntimeStateResult duplicate = engine.RobotLifecycle.RestoreRuntimeState(path, options);
            Assert.True(duplicate.Success);
            Assert.Equal(0, duplicate.QueuedCount);
            Assert.Equal(1, duplicate.DuplicateCount);
            Assert.Single(engine.SnapshotQueuedAILogons());
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void CorruptRuntimeAndCharacterStateReturnStructuredErrorsWithoutQueueMutation()
    {
        string directory = CreateTemporaryDirectory();
        string runtimePath = Path.Combine(directory, "runtime.json");
        string characterPath = Path.Combine(directory, "character.json");
        File.WriteAllText(runtimePath, "{not-json", new UTF8Encoding(false));
        File.WriteAllText(characterPath, "{not-json", new UTF8Encoding(false));
        try
        {
            var engine = new UserEngine();
            RobotPlayerRuntimeStateResult runtime = engine.RobotLifecycle.RestoreRuntimeState(
                runtimePath,
                new RobotPlayerRuntimeStateOptions { StartAiThread = false, RequireMapExists = false });
            Assert.False(runtime.Success);
            Assert.NotEmpty(runtime.Errors);
            Assert.Equal(0, engine.AILogonQueueCount);

            RobotPlayerCharacterStateResult character = engine.RobotLifecycle.TryLoadCharacterState(
                "Robot",
                out THumDataInfo? humanData,
                characterPath);
            Assert.False(character.Success);
            Assert.NotEmpty(character.Errors);
            Assert.Null(humanData);
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void AutoLoginKeepsCaseInsensitiveDeduplicationLimitsAndTAILogonMapping()
    {
        UserEngine? previousEngine = M2Share.UserEngine;
        IList<AutoLoginEntry>? previousEntries = M2Share.g_AutoLoginList;
        IList<TStartPoint>? previousStartPoints = M2Share.StartPointList;
        GameSvrConfig? previousConfig = M2Share.g_Config;
        string previousConfigPath = M2Share.sConfigPath;
        string previousDummyConfig = M2Share.g_DummyConfigFileName;
        string directory = CreateTemporaryDirectory();
        try
        {
            var engine = new UserEngine();
            M2Share.UserEngine = engine;
            M2Share.StartPointList = new List<TStartPoint>();
            M2Share.g_Config = new GameSvrConfig
            {
                sHomeMap = "ContractMap",
                nHomeX = 11,
                nHomeY = 22,
                sEnvirDir = "Envir",
                sAIConfigListFileName = "AIList.txt",
                sHeroAIConfigListFileName = "HeroAIList.txt"
            };
            M2Share.sConfigPath = directory;
            M2Share.g_DummyConfigFileName = "RobotConfig.txt";
            M2Share.g_AutoLoginList = new List<AutoLoginEntry>
            {
                new() { CharacterName = " " },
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
                MaxQueueAdds = 2
            });

            Assert.True(result.Success);
            Assert.Equal(5, result.ConfiguredCount);
            Assert.Equal(2, result.QueuedCount);
            Assert.Equal(2, result.SkippedCount);
            Assert.Equal(1, result.DuplicateCount);
            IReadOnlyList<TAILogon> queued = engine.SnapshotQueuedAILogons();
            Assert.Equal(new[] { "Alpha", "Beta" }, queued.Select(item => item.sCharName));
            Assert.All(queued, item =>
            {
                Assert.Equal("ContractMap", item.sMapName);
                Assert.Equal((short)11, item.nX);
                Assert.Equal((short)22, item.nY);
                Assert.Equal("RobotConfig.txt", item.sConfigFileName);
                Assert.Equal("Envir", item.sFilePath);
                Assert.Equal("AIList.txt", item.sConfigListFileName);
                Assert.Equal("HeroAIList.txt", item.sHeroConfigListFileName);
            });
        }
        finally
        {
            M2Share.UserEngine = previousEngine;
            M2Share.g_AutoLoginList = previousEntries;
            M2Share.StartPointList = previousStartPoints;
            M2Share.g_Config = previousConfig;
            M2Share.sConfigPath = previousConfigPath;
            M2Share.g_DummyConfigFileName = previousDummyConfig;
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void HotReloadWatchesConfiguredTxtPathIgnoresUnknownPathAndClearsOnStop()
    {
        string directory = CreateTemporaryDirectory();
        string configuredPath = Path.Combine(directory, "RobotConfig.txt");
        File.WriteAllText(configuredPath, string.Empty, new UTF8Encoding(false));
        var engine = new UserEngine();
        try
        {
            var robot = new RobotPlayObject
            {
                m_sCharName = "ContractRobot",
                m_sFilePath = directory,
                m_sConfigFileName = "RobotConfig.txt"
            };
            engine.AddAIPlayObjectForValidation(robot);
            engine.StartAIConfigHotReloadWatcher();

            RobotPlayerConfigHotReloadStatus status = engine.GetAIConfigHotReloadStatusForValidation();
            Assert.True(status.Running);
            Assert.True(status.WatchedFileCount >= 1);
            Assert.True(engine.IsAIConfigHotReloadWatchedPathForValidation(configuredPath));
            Assert.False(engine.NotifyAIConfigHotReloadChangedForValidation(Path.Combine(directory, "Unknown.txt")));
            Assert.True(engine.NotifyAIConfigHotReloadChangedForValidation(configuredPath));

            engine.StopAIConfigHotReloadWatcher();
            status = engine.GetAIConfigHotReloadStatusForValidation();
            Assert.False(status.Running);
            Assert.Equal(0, status.WatchedFileCount);
            Assert.Equal(0, status.WatchedDirectoryCount);
            Assert.False(engine.NotifyAIConfigHotReloadChangedForValidation(configuredPath));
        }
        finally
        {
            engine.StopAIConfigHotReloadWatcher();
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void ContractScriptCommandsKeepNamesCodesAndLegacyParserMappings()
    {
        using JsonDocument contract = LoadContract();
        foreach (JsonElement command in contract.RootElement.GetProperty("scriptCommands").EnumerateArray())
        {
            string name = command.GetProperty("name").GetString()!;
            int code = command.GetProperty("code").GetInt32();
            string sample = command.GetProperty("sample").GetString()!;
            FieldInfo nameField = typeof(M2Share).GetField("sSC_" + name, BindingFlags.Public | BindingFlags.Static)!;
            FieldInfo codeField = typeof(M2Share).GetField("nSC_" + name, BindingFlags.Public | BindingFlags.Static)!;
            Assert.NotNull(nameField);
            Assert.NotNull(codeField);
            Assert.Equal(name, nameField.GetRawConstantValue());
            Assert.Equal(code, codeField.GetRawConstantValue());

            (bool success, TQuestActionInfo info) = ParseAction(sample);
            Assert.True(success, sample);
            Assert.Equal(code, info.nCmdCode);
            Assert.Equal(name, info.CommandName);
        }
    }

    private static (bool Success, TQuestActionInfo Info) ParseAction(string script)
    {
        var parser = new ScriptSystem();
        var info = new TQuestActionInfo();
        bool success = (bool)QuestActionParser.Invoke(parser, new object[] { script, info })!;
        return (success, info);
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
            boHasRuntimeState = seed % 2 != 0,
            sHomeMap = "Home" + seed,
            nHomeX = (short)(30 + seed),
            nHomeY = (short)(40 + seed),
            boProtectStatus = seed % 2 == 0,
            sManagedMapName = "Managed" + seed,
            nProtectTargetX = (short)(50 + seed),
            nProtectTargetY = (short)(60 + seed),
            boProtectOK = seed % 3 == 0,
            nGotoProtectXYCount = 70 + seed,
            nAutoReviveCount = 80 + seed
        };
    }

    private static void AssertAILogonEqual(TAILogon expected, TAILogon actual)
    {
        foreach (FieldInfo field in typeof(TAILogon).GetFields(BindingFlags.Instance | BindingFlags.Public))
        {
            Assert.Equal(field.GetValue(expected), field.GetValue(actual));
        }
    }

    private static JsonDocument LoadContract()
    {
        string path = Path.Combine(FindRepositoryRoot(), "docs", "Architecture", "Contracts", "RobotLegacyBehaviorContract.json");
        return JsonDocument.Parse(File.ReadAllText(path, Encoding.UTF8));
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
        string path = Path.Combine(Path.GetTempPath(), "LyoMir2-RobotContract-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }
}
