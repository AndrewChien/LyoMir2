using GameSvr.Scripting;

namespace GameSvr.ScriptCompatibilityTests;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class ScriptMainTickIsolationCollection
{
    public const string Name = "ScriptMainTickIsolation";
}

[Collection(ScriptMainTickIsolationCollection.Name)]
public sealed class ScriptMainTickIsolationTests
{
    [Fact]
    public void CompilerPublicEntrypoints_RejectBeforeDirectoryOrSourceEnumerationInsideTick()
    {
        var previousConfig = M2Share.g_Config;
        var root = CreateTemporaryRoot();
        try
        {
            M2Share.g_Config = CreateConfig();
            ScriptMainTickIsolationMetrics.ResetForTests();
            var compiler = new ScriptCompiler
            {
                CacheEnabled = true,
                CompileResultCacheMaxEntries = 2,
                SymbolCacheMaxEntries = 2,
                SyntaxTreeCacheMaxEntries = 4
            };
            var missingDirectory = Path.Combine(root, "missing");

            using (ScriptMainTickIsolation.EnterWorldTick())
            {
                Assert.Throws<ScriptMainTickIsolationException>(() =>
                    compiler.CompileFromDirectory(missingDirectory, "TickProbe", debugBuild: false));
                Assert.Throws<ScriptMainTickIsolationException>(() =>
                    compiler.CompileInstrumentedFromDirectory(missingDirectory, "TickProbe", debugBuild: false));
                Assert.Throws<ScriptMainTickIsolationException>(() =>
                    compiler.CompileFromFiles(missingDirectory, null!, "TickProbe", debugBuild: false));
                Assert.Throws<ScriptMainTickIsolationException>(() =>
                    compiler.CompileInstrumentedFromFiles(missingDirectory, null!, "TickProbe", debugBuild: false));
            }

            Assert.Equal(4, ScriptMainTickIsolationMetrics.Snapshot().DynamicCompilationRejected);
        }
        finally
        {
            M2Share.g_Config = previousConfig;
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void LegacyTemplate_ParsesOutsideTickAndLoadsAfterSourceDeletionWithoutDiskAccess()
    {
        var state = CaptureGlobals();
        var root = CreateTemporaryRoot();
        try
        {
            ConfigureTxtRoot(root);
            LegacyScriptTemplateCache.ResetForTests();
            ScriptMainTickIsolationMetrics.ResetForTests();
            var scriptPath = WriteNpcScript(root, "TemplateProbe", "@main", "first");
            var parser = new ScriptSystem();
            var parsed = new NormNpc();

            Assert.Equal(1, parser.LoadScriptFile(parsed, M2Share.sNpc_def, "TemplateProbe", false));
            Assert.True(parsed.HasGotoLabel("@main"));
            File.Delete(scriptPath);

            var loadedFromTemplate = new NormNpc();
            using (ScriptMainTickIsolation.EnterWorldTick())
            {
                Assert.Equal(1, parser.LoadScriptFile(loadedFromTemplate, M2Share.sNpc_def, "TemplateProbe", false));
                Assert.True(loadedFromTemplate.HasGotoLabel("@main"));
            }

            var snapshot = ScriptMainTickIsolationMetrics.Snapshot();
            Assert.Equal(1, snapshot.TemplateHits);
            Assert.Equal(0, snapshot.LegacyTextScanRejected);
        }
        finally
        {
            RestoreGlobals(state);
            LegacyScriptTemplateCache.ResetForTests();
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void LegacyTemplateMiss_RejectsInsideTickAndCacheCapacityIsStrict()
    {
        var state = CaptureGlobals();
        var root = CreateTemporaryRoot();
        try
        {
            ConfigureTxtRoot(root);
            M2Share.g_Config.TxtScriptsTemplateCacheMaxEntries = 1;
            LegacyScriptTemplateCache.ResetForTests();
            ScriptMainTickIsolationMetrics.ResetForTests();
            WriteNpcScript(root, "One", "@one", "one");
            WriteNpcScript(root, "Two", "@two", "two");
            var parser = new ScriptSystem();

            Assert.Equal(1, parser.LoadScriptFile(new NormNpc(), M2Share.sNpc_def, "One", false));
            Assert.Equal(1, parser.LoadScriptFile(new NormNpc(), M2Share.sNpc_def, "Two", false));
            Assert.Equal(1, LegacyScriptTemplateCache.Count);

            using (ScriptMainTickIsolation.EnterWorldTick())
            {
                Assert.Equal(0, parser.LoadScriptFile(new NormNpc(), M2Share.sNpc_def, "One", false));
                Assert.Equal(1, parser.LoadScriptFile(new NormNpc(), M2Share.sNpc_def, "Two", false));
            }

            var snapshot = ScriptMainTickIsolationMetrics.Snapshot();
            Assert.Equal(1, snapshot.LegacyTextScanRejected);
            Assert.True(snapshot.TemplateEvictions >= 1);
            Assert.Equal(1, snapshot.TemplateMisses);
            Assert.Equal(1, snapshot.TemplateHits);
        }
        finally
        {
            RestoreGlobals(state);
            LegacyScriptTemplateCache.ResetForTests();
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void LabelLookup_DoesNotLazilyScanOrRebuildInsideTick()
    {
        var previousConfig = M2Share.g_Config;
        try
        {
            M2Share.g_Config = CreateConfig();
            var npc = new NormNpc();
            npc.m_ScriptList.Add(CreateScript("@main"));
            npc.RebuildLegacyScriptLookup();
            npc.m_ScriptList.Add(CreateScript("@late"));
            M2Share.g_Config.TxtScriptsLookupCacheEnabled = false;

            using (ScriptMainTickIsolation.EnterWorldTick())
            {
                Assert.False(npc.HasGotoLabel("@late"));
            }

            Assert.True(npc.HasGotoLabel("@late"));
        }
        finally
        {
            M2Share.g_Config = previousConfig;
        }
    }

    [Fact]
    public void ReloadCoordinator_ParsesOffTickAndAppliesOnlyWhenWorldTickDrains()
    {
        var state = CaptureGlobals();
        var root = CreateTemporaryRoot();
        LegacyScriptReloadCoordinator? coordinator = null;
        try
        {
            ConfigureTxtRoot(root);
            LegacyScriptTemplateCache.ResetForTests();
            M2Share.ScriptSystem = new ScriptSystem();
            var scriptPath = WriteNpcScript(root, "ReloadProbe", "@old", "old");
            var target = new NormNpc
            {
                m_boIsQuest = false,
                m_sFilePath = M2Share.sNpc_def,
                m_sCharName = "ReloadProbe"
            };
            Assert.True(target.LoadNPCScript());
            Assert.True(target.HasGotoLabel("@old"));

            File.WriteAllText(scriptPath, "[@new]\r\n#SAY\r\nnew\r\n");
            coordinator = new LegacyScriptReloadCoordinator(requestCapacity: 2, completionCapacity: 2);
            Assert.True(coordinator.TryQueue(target, requester: null, displayName: "ReloadProbe"));
            Assert.True(SpinWait.SpinUntil(() => coordinator.CompletionCount > 0, TimeSpan.FromSeconds(5)));
            Assert.True(target.HasGotoLabel("@old"));
            Assert.False(target.HasGotoLabel("@new"));

            using (ScriptMainTickIsolation.EnterWorldTick())
            {
                Assert.Equal(1, coordinator.Drain(1));
                Assert.True(target.HasGotoLabel("@new"));
                Assert.False(target.HasGotoLabel("@old"));
            }
        }
        finally
        {
            coordinator?.Dispose();
            RestoreGlobals(state);
            LegacyScriptTemplateCache.ResetForTests();
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void ProductionSource_EnforcesTickScopePreloadTransactionalCreateAndAsyncReload()
    {
        var root = FindRepositoryRoot();
        var userEngine = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "UsrSystem", "UsrEngn.cs"));
        var compiler = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Scripting", "ScriptCompiler.cs"));
        var scriptSystem = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "ScriptSystem", "ScriptSystem.cs"));
        var createNpc = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Npcs", "NormNpc.Action.cs"));
        var lookup = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Npcs", "NormNpc.ScriptLookupCache.cs"));
        var reloadNpc = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Command", "Commands", "ReloadNpcCommand.cs"));

        Assert.Contains("ScriptMainTickIsolation.EnterWorldTick()", userEngine, StringComparison.Ordinal);
        Assert.Contains("PreloadMarketScriptTemplates();", userEngine, StringComparison.Ordinal);
        Assert.Contains("_legacyScriptReloadCoordinator.Drain", userEngine, StringComparison.Ordinal);
        Assert.Equal(4, CountOccurrences(compiler, "ScriptMainTickIsolation.RejectDynamicCompilation"));
        var loadScriptFile = scriptSystem.IndexOf("public int LoadScriptFile", StringComparison.Ordinal);
        Assert.True(loadScriptFile >= 0);
        Assert.True(
            scriptSystem.IndexOf("ScriptMainTickIsolation.ShouldIsolateCurrentTick", loadScriptFile, StringComparison.Ordinal)
            < scriptSystem.IndexOf("LegacyScriptKey.BuildFilePath", loadScriptFile, StringComparison.Ordinal));
        Assert.True(
            createNpc.IndexOf("if (!merchant.LoadMerchantScript())", StringComparison.Ordinal)
            < createNpc.IndexOf("merchant.Initialize();", StringComparison.Ordinal));
        Assert.True(
            createNpc.IndexOf("merchant.Initialize();", StringComparison.Ordinal)
            < createNpc.IndexOf("M2Share.UserEngine.AddMerchant(merchant);", StringComparison.Ordinal));
        Assert.Contains("return snapshot.Matches(m_ScriptList) ? snapshot : LegacyScriptLookup.Empty", lookup, StringComparison.Ordinal);
        Assert.DoesNotContain("ClearScript();", reloadNpc, StringComparison.Ordinal);
        Assert.Contains("QueueLegacyScriptReload", reloadNpc, StringComparison.Ordinal);
    }

    private static GameSvrConfig CreateConfig()
    {
        return new GameSvrConfig
        {
            ScriptMode = ScriptModePolicy.TxtConfigValue,
            sEnvirDir = "Envir",
            ScriptsMainTickIsolationEnabled = true,
            TxtScriptsLookupCacheEnabled = true,
            TxtScriptsTemplateCacheMaxEntries = 16,
            TxtScriptsReloadRequestCapacity = 4,
            TxtScriptsReloadCompletionCapacity = 4,
            TxtScriptsReloadMaxApplyPerTick = 4
        };
    }

    private static GlobalState CaptureGlobals()
    {
        return new GlobalState(M2Share.g_Config, M2Share.sConfigPath, M2Share.ScriptSystem);
    }

    private static void ConfigureTxtRoot(string root)
    {
        M2Share.g_Config = CreateConfig();
        M2Share.sConfigPath = root;
        M2Share.ScriptSystem = new ScriptSystem();
    }

    private static void RestoreGlobals(GlobalState state)
    {
        M2Share.g_Config = state.Config;
        M2Share.sConfigPath = state.ConfigPath;
        M2Share.ScriptSystem = state.ScriptSystem;
    }

    private static string WriteNpcScript(string root, string name, string label, string message)
    {
        var directory = Path.Combine(root, "Envir", M2Share.sNpc_def);
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, name + ".txt");
        File.WriteAllText(path, "[" + label + "]\r\n#SAY\r\n" + message + "\r\n");
        return path;
    }

    private static TScript CreateScript(string label)
    {
        return new TScript
        {
            RecordList = new Dictionary<string, TSayingRecord>(StringComparer.OrdinalIgnoreCase)
            {
                [label] = new TSayingRecord { sLabel = label }
            }
        };
    }

    private static int CountOccurrences(string text, string value)
    {
        var count = 0;
        var start = 0;
        while ((start = text.IndexOf(value, start, StringComparison.Ordinal)) >= 0)
        {
            count++;
            start += value.Length;
        }

        return count;
    }

    private static string CreateTemporaryRoot()
    {
        var path = Path.Combine(Path.GetTempPath(), "LyoMir2-MainTickScriptTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private static string FindRepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current != null)
        {
            if (File.Exists(Path.Combine(current.FullName, "LyoMir2.sln")))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        throw new DirectoryNotFoundException("Repository root was not found.");
    }

    private sealed record GlobalState(GameSvrConfig Config, string ConfigPath, ScriptSystem ScriptSystem);
}
