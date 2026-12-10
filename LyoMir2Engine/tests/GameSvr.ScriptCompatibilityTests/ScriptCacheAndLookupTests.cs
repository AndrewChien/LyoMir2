using GameSvr.Scripting;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class ScriptCacheAndLookupTests
{
    [Fact]
    public void CompilerCache_UsesContentChecksumAndReusesUnchangedResult()
    {
        ScriptCacheMetrics.ResetForTests();
        var root = CreateTemporaryDirectory();
        try
        {
            var scriptPath = Path.Combine(root, "Probe.cs");
            File.WriteAllText(scriptPath, "public sealed class Probe { public int Value => 1; }");
            var originalWriteTime = File.GetLastWriteTimeUtc(scriptPath);
            var compiler = CreateCompiler();

            var first = compiler.CompileFromDirectory(root, "CacheProbe", debugBuild: false);
            var second = compiler.CompileFromDirectory(root, "CacheProbe", debugBuild: false);

            Assert.True(first.Success);
            Assert.False(first.FromCache);
            Assert.True(second.Success);
            Assert.True(second.FromCache);
            Assert.Equal(first.Fingerprint, second.Fingerprint);
            Assert.Equal(first.AssemblyBytes, second.AssemblyBytes);

            File.WriteAllText(scriptPath, "public sealed class Probe { public int Value => 2; }");
            File.SetLastWriteTimeUtc(scriptPath, originalWriteTime);
            var changed = compiler.CompileFromDirectory(root, "CacheProbe", debugBuild: false);

            Assert.True(changed.Success);
            Assert.False(changed.FromCache);
            Assert.NotEqual(first.Fingerprint, changed.Fingerprint);

            compiler.CompileResultCacheMaxEntries = 0;
            compiler.SymbolCacheMaxEntries = 0;
            compiler.SyntaxTreeCacheMaxEntries = 0;
            var uncachedFirst = compiler.CompileFromDirectory(root, "CacheProbe", debugBuild: false);
            var uncachedSecond = compiler.CompileFromDirectory(root, "CacheProbe", debugBuild: false);
            Assert.False(uncachedFirst.FromCache);
            Assert.False(uncachedSecond.FromCache);

            var snapshot = ScriptCacheMetrics.Snapshot();
            Assert.True(snapshot.Areas[nameof(ScriptCacheArea.CompileResult)].Hits >= 1);
            Assert.True(snapshot.Areas[nameof(ScriptCacheArea.SyntaxTree)].Invalidations >= 1);
            Assert.True(snapshot.CompileSkipped >= 1);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void CompilerCache_ReusesBoundSymbolsAcrossAssemblyNamesAndKeepsHardCapacity()
    {
        ScriptCacheMetrics.ResetForTests();
        var root = CreateTemporaryDirectory();
        try
        {
            var scriptPath = Path.Combine(root, "Probe.cs");
            File.WriteAllText(scriptPath, "public sealed class Probe { public int Value => 1; }");
            var compiler = CreateCompiler();
            compiler.CompileResultCacheMaxEntries = 1;
            compiler.SymbolCacheMaxEntries = 1;

            var first = compiler.CompileFromDirectory(root, "CacheProbeA", debugBuild: false);
            var rebound = compiler.CompileFromDirectory(root, "CacheProbeB", debugBuild: false);
            Assert.True(first.Success);
            Assert.True(rebound.Success);
            Assert.False(rebound.FromCache);

            File.WriteAllText(scriptPath, "public sealed class Probe { public int Value => 2; }");
            Assert.True(compiler.CompileFromDirectory(root, "CacheProbeB", debugBuild: false).Success);
            File.WriteAllText(scriptPath, "public sealed class Probe { public int Value => 1; }");
            var evicted = compiler.CompileFromDirectory(root, "CacheProbeA", debugBuild: false);

            Assert.True(evicted.Success);
            Assert.False(evicted.FromCache);
            var snapshot = ScriptCacheMetrics.Snapshot();
            Assert.True(snapshot.Areas[nameof(ScriptCacheArea.Symbol)].Hits >= 1);
            Assert.True(snapshot.Areas[nameof(ScriptCacheArea.Symbol)].Evictions >= 1);
            Assert.True(snapshot.Areas[nameof(ScriptCacheArea.CompileResult)].Evictions >= 1);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void CompilerCache_CachesFailedResultWithoutPublishingItThroughManager()
    {
        ScriptCacheMetrics.ResetForTests();
        var root = CreateTemporaryDirectory();
        try
        {
            File.WriteAllText(Path.Combine(root, "Broken.cs"), "public sealed class Broken {");
            var compiler = CreateCompiler();

            var first = compiler.CompileFromDirectory(root, "BrokenProbe", debugBuild: false);
            var second = compiler.CompileFromDirectory(root, "BrokenProbe", debugBuild: false);

            Assert.False(first.Success);
            Assert.False(first.FromCache);
            Assert.False(second.Success);
            Assert.True(second.FromCache);
            Assert.NotEmpty(second.Diagnostics);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void ScriptManager_UnchangedReloadKeepsActiveRegistryAndVersion()
    {
        var previousConfig = M2Share.g_Config;
        var root = CreateTemporaryDirectory();
        try
        {
            M2Share.g_Config = CreateCacheEnabledConfig();
            File.WriteAllText(
                Path.Combine(root, "Module.cs"),
                "[ScriptModule(\"cache/probe\")] public sealed class CacheProbeModule : IScriptModule { public void Register(ScriptRegistry registry) { } }");

            using var manager = new ScriptManager
            {
                RefreshRuntimeDataOnReload = false,
                RuntimeStateFilePath = Path.Combine(root, "runtime-state.json")
            };
            manager.Start(root, hotReloadEnabled: false, debounceMs: 0);
            var registry = manager.CurrentRegistry;
            var version = manager.Version;

            manager.Reload();

            Assert.True(manager.Enabled);
            Assert.Same(registry, manager.CurrentRegistry);
            Assert.Equal(version, manager.Version);
            Assert.True(manager.LastSuccessUtc.HasValue);
        }
        finally
        {
            M2Share.g_Config = previousConfig;
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void LegacyLabelIndex_RebuildsAndFeatureFlagFallsBackToLinearLookup()
    {
        var previousConfig = M2Share.g_Config;
        try
        {
            M2Share.g_Config = CreateCacheEnabledConfig();
            ScriptCacheMetrics.ResetForTests();
            var npc = new NormNpc();
            var first = CreateScript("@main");
            var second = CreateScript("@quest");
            npc.m_ScriptList.Add(first);
            npc.m_ScriptList.Add(second);
            npc.RebuildLegacyScriptLookup();

            Assert.True(npc.HasGotoLabel("@MAIN"));
            Assert.True(npc.HasGotoLabel("@quest"));
            Assert.False(npc.HasGotoLabel("@missing"));

            first.RecordList["@added"] = new TSayingRecord { sLabel = "@added" };
            Assert.False(npc.HasGotoLabel("@added"));
            npc.RebuildLegacyScriptLookup();
            Assert.True(npc.HasGotoLabel("@added"));

            M2Share.g_Config.TxtScriptsLookupCacheEnabled = false;
            first.RecordList["@linear"] = new TSayingRecord { sLabel = "@linear" };
            Assert.True(npc.HasGotoLabel("@linear"));

            var snapshot = ScriptCacheMetrics.Snapshot();
            Assert.True(snapshot.Areas[nameof(ScriptCacheArea.Label)].Hits >= 3);
            Assert.True(snapshot.Areas[nameof(ScriptCacheArea.Label)].Misses >= 2);
            Assert.True(snapshot.Areas[nameof(ScriptCacheArea.Label)].Invalidations >= 1);
        }
        finally
        {
            M2Share.g_Config = previousConfig;
        }
    }

    [Fact]
    public void VariablePlanCache_CachesParsingButAlwaysReadsCurrentPlayerValue()
    {
        var previousConfig = M2Share.g_Config;
        try
        {
            M2Share.g_Config = CreateCacheEnabledConfig();
            M2Share.g_Config.TxtScriptsVariableCacheMaxEntries = 2;
            ScriptVariableLookupCache.ResetForTests();
            ScriptCacheMetrics.ResetForTests();

            Assert.Equal(1, M2Share.GetValNameNo("P01"));
            Assert.Equal(1, M2Share.GetValNameNo("p01"));

            var npc = new NormNpc();
            var player = new TPlayObject
            {
                m_DynamicVarList = new Dictionary<string, TDynamicVar>(StringComparer.OrdinalIgnoreCase)
            };
            player.m_DynamicVarList["S$Quest"] = new TDynamicVar
            {
                sName = "S$Quest",
                VarType = VarType.String,
                sString = "alpha"
            };

            Assert.Equal("alpha", npc.GetLineVariableText(player, "<$STR(S$Quest)>"));
            player.m_DynamicVarList["S$Quest"].sString = "beta";
            Assert.Equal("beta", npc.GetLineVariableText(player, "<$STR(s$quest)>"));

            M2Share.GetValNameNo("G01");
            M2Share.GetValNameNo("M01");
            var snapshot = ScriptCacheMetrics.Snapshot();
            Assert.True(snapshot.Areas[nameof(ScriptCacheArea.Variable)].Hits >= 2);
            Assert.True(snapshot.Areas[nameof(ScriptCacheArea.Variable)].Evictions >= 1);

            M2Share.g_Config.TxtScriptsVariableCacheMaxEntries = 0;
            Assert.Equal(1, M2Share.GetValNameNo("P01"));
            var disabledSnapshot = ScriptCacheMetrics.Snapshot();
            Assert.Equal(
                snapshot.Areas[nameof(ScriptCacheArea.Variable)].Hits,
                disabledSnapshot.Areas[nameof(ScriptCacheArea.Variable)].Hits);
            Assert.True(
                disabledSnapshot.Areas[nameof(ScriptCacheArea.Variable)].Evictions
                > snapshot.Areas[nameof(ScriptCacheArea.Variable)].Evictions);
        }
        finally
        {
            ScriptVariableLookupCache.ResetForTests();
            M2Share.g_Config = previousConfig;
        }
    }

    [Fact]
    public void ProductionSource_KeepsCachesBoundedAndDoesNotRetainReloadedTypes()
    {
        var root = FindRepositoryRoot();
        var compiler = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Scripting", "ScriptCompiler.cs"));
        var manager = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Scripting", "ScriptManager.cs"));
        var lookup = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Npcs", "NormNpc.ScriptLookupCache.cs"));
        var variables = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Scripting", "ScriptVariableLookupCache.cs"));
        var config = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Configs", "GameSvrConfig.cs"));

        Assert.Contains("BoundedLruCache<string, CSharpCompilation>", compiler, StringComparison.Ordinal);
        Assert.Contains("CompileResultCacheMaxEntries", compiler, StringComparison.Ordinal);
        Assert.Contains("SyntaxTreeCacheMaxEntries", compiler, StringComparison.Ordinal);
        Assert.DoesNotContain("BoundedLruCache<string, Type>", compiler, StringComparison.Ordinal);
        Assert.Contains("_activeCompileFingerprint", manager, StringComparison.Ordinal);
        Assert.Contains("ReferenceEqualityComparer.Instance", lookup, StringComparison.Ordinal);
        Assert.Contains("GetValNameNumber", variables, StringComparison.Ordinal);
        Assert.Contains("CSharpScriptsCacheEnabled = true", config, StringComparison.Ordinal);
        Assert.Contains("TxtScriptsLookupCacheEnabled = true", config, StringComparison.Ordinal);
    }

    private static ScriptCompiler CreateCompiler()
    {
        return new ScriptCompiler
        {
            CacheEnabled = true,
            CompileResultCacheMaxEntries = 4,
            SymbolCacheMaxEntries = 4,
            SyntaxTreeCacheMaxEntries = 16
        };
    }

    private static GameSvrConfig CreateCacheEnabledConfig()
    {
        return new GameSvrConfig
        {
            CSharpScriptsCacheEnabled = true,
            CSharpScriptsCompileCacheMaxEntries = 4,
            CSharpScriptsSymbolCacheMaxEntries = 4,
            CSharpScriptsSyntaxTreeCacheMaxEntries = 32,
            TxtScriptsLookupCacheEnabled = true,
            TxtScriptsVariableCacheMaxEntries = 16
        };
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

    private static string CreateTemporaryDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "LyoMir2-ScriptCacheTests", Guid.NewGuid().ToString("N"));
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
}
