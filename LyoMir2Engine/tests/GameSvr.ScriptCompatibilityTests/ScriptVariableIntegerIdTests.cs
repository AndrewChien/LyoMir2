using System.Reflection;
using GameSvr.Scripting;

namespace GameSvr.ScriptCompatibilityTests;

[Collection(ScriptMainTickIsolationCollection.Name)]
public sealed class ScriptVariableIntegerIdTests
{
    private static readonly MethodInfo QuestActionParser =
        typeof(ScriptSystem).GetMethod(
            "LoadScriptFile_QuestAction",
            BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("TXT action parser was not found.");

    private static readonly MethodInfo QuestConditionParser =
        typeof(ScriptSystem).GetMethod(
            "LoadScriptFile_QuestCondition",
            BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("TXT condition parser was not found.");

    private static readonly MethodInfo MovDataAction =
        typeof(NormNpc).GetMethod("MovData", BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("MOV action was not found.");

    private static readonly MethodInfo IncIntegerAction =
        typeof(NormNpc).GetMethod("IncInteger", BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("INC action was not found.");

    private static readonly MethodInfo CheckVarNameNoCondition =
        typeof(NormNpc).GetMethod("CheckVarNameNo", BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("fixed-variable condition helper was not found.");

    [Theory]
    [InlineData("P01", 1)]
    [InlineData("G01", 101)]
    [InlineData("M01", 301)]
    [InlineData("A01", 701)]
    [InlineData("T123", 8623)]
    [InlineData("U123", 9223)]
    [InlineData("J123", 9823)]
    [InlineData("Z123", 10323)]
    public void VariableId_ParsesStableEncodedIndexes(string name, int expected)
    {
        var id = ScriptVariableId.Parse(name);

        Assert.True(id.IsValid);
        Assert.Equal(expected, id.Value);
        Assert.Equal(expected, M2Share.ParseValNameNo(name));
    }

    [Fact]
    public void Parser_PreparesActionAndConditionIdsWithoutTouchingStringLookupCache()
    {
        var previousConfig = M2Share.g_Config;
        try
        {
            M2Share.g_Config = CreateEnabledConfig();
            ScriptVariableLookupCache.ResetForTests();
            ScriptCacheMetrics.ResetForTests();
            ScriptVariableAccess.ResetForTests();

            var action = ParseAction("MOV P01 G01");
            var condition = ParseCondition("NOT EQUAL M01 5");

            Assert.Equal(1, action.VariableIds.Get(1).Id.Value);
            Assert.Equal(101, action.VariableIds.Get(2).Id.Value);
            Assert.Equal(301, condition.VariableIds.Get(1).Id.Value);
            Assert.Equal(1, ScriptVariableAccess.Resolve(action, 1, action.sParam1));
            Assert.Equal(101, ScriptVariableAccess.Resolve(action, 2, action.sParam2));
            Assert.Equal(301, ScriptVariableAccess.Resolve(condition, 1, condition.sParam1));

            var cache = ScriptCacheMetrics.Snapshot().Areas[nameof(ScriptCacheArea.Variable)];
            Assert.Equal(0, cache.Hits);
            Assert.Equal(0, cache.Misses);
            var access = ScriptVariableAccess.Snapshot();
            Assert.Equal(3, access.PreparedIds);
            Assert.Equal(3, access.IndexedResolutions);
            Assert.Equal(0, access.FallbackResolutions);
        }
        finally
        {
            ScriptVariableLookupCache.ResetForTests();
            ScriptVariableAccess.ResetForTests();
            M2Share.g_Config = previousConfig;
        }
    }

    [Fact]
    public void Resolve_UsesFallbackForChangedOrUnpreparedParameters()
    {
        var previousConfig = M2Share.g_Config;
        try
        {
            M2Share.g_Config = CreateEnabledConfig();
            ScriptVariableLookupCache.ResetForTests();
            ScriptCacheMetrics.ResetForTests();
            ScriptVariableAccess.ResetForTests();

            var prepared = new TQuestActionInfo { sParam1 = "P01" };
            ScriptVariableAccess.Prepare(prepared);
            Assert.Equal(1, ScriptVariableAccess.Resolve(prepared, 1, "p01"));
            Assert.Equal(101, ScriptVariableAccess.Resolve(prepared, 1, "G01"));

            var unprepared = new TQuestActionInfo { sParam1 = "M01" };
            Assert.Equal(301, ScriptVariableAccess.Resolve(unprepared, 1, unprepared.sParam1));

            var access = ScriptVariableAccess.Snapshot();
            Assert.Equal(1, access.IndexedResolutions);
            Assert.Equal(2, access.FallbackResolutions);
            var cache = ScriptCacheMetrics.Snapshot().Areas[nameof(ScriptCacheArea.Variable)];
            Assert.Equal(2, cache.Misses);
        }
        finally
        {
            ScriptVariableLookupCache.ResetForTests();
            ScriptVariableAccess.ResetForTests();
            M2Share.g_Config = previousConfig;
        }
    }

    [Fact]
    public void FeatureFlag_DisablesIndexedResolutionAndRestoresLegacyLookup()
    {
        var previousConfig = M2Share.g_Config;
        try
        {
            M2Share.g_Config = CreateEnabledConfig();
            var action = new TQuestActionInfo { sParam1 = "P01" };
            ScriptVariableAccess.Prepare(action);
            M2Share.g_Config.TxtScriptsVariableIntegerIdsEnabled = false;
            ScriptVariableLookupCache.ResetForTests();
            ScriptCacheMetrics.ResetForTests();
            ScriptVariableAccess.ResetForTests();

            Assert.Equal(1, ScriptVariableAccess.Resolve(action, 1, action.sParam1));

            var access = ScriptVariableAccess.Snapshot();
            Assert.Equal(0, access.IndexedResolutions);
            Assert.Equal(1, access.FallbackResolutions);
            var cache = ScriptCacheMetrics.Snapshot().Areas[nameof(ScriptCacheArea.Variable)];
            Assert.Equal(1, cache.Misses);
        }
        finally
        {
            ScriptVariableLookupCache.ResetForTests();
            ScriptVariableAccess.ResetForTests();
            M2Share.g_Config = previousConfig;
        }
    }

    [Fact]
    public void HotMovIncAndConditionPaths_UsePreparedIdsWithoutStringDictionaryLookup()
    {
        var previousConfig = M2Share.g_Config;
        try
        {
            M2Share.g_Config = CreateEnabledConfig();
            var mov = ParseAction("MOV P01 10");
            var inc = ParseAction("INC P01 5");
            var condition = ParseCondition("NOT EQUAL P01 5");
            var npc = new NormNpc();
            var player = new TPlayObject();
            ScriptVariableLookupCache.ResetForTests();
            ScriptCacheMetrics.ResetForTests();
            ScriptVariableAccess.ResetForTests();

            MovDataAction.Invoke(npc, new object[] { player, mov });
            IncIntegerAction.Invoke(npc, new object[] { player, inc });
            var conditionArgs = new object[] { player, condition, -1, -1 };
            Assert.True((bool)CheckVarNameNoCondition.Invoke(npc, conditionArgs)!);

            Assert.Equal(15, player.m_nVal[1]);
            Assert.Equal(15, conditionArgs[2]);
            Assert.Equal(5, conditionArgs[3]);
            var cache = ScriptCacheMetrics.Snapshot().Areas[nameof(ScriptCacheArea.Variable)];
            Assert.Equal(0, cache.Hits);
            Assert.Equal(0, cache.Misses);
            var access = ScriptVariableAccess.Snapshot();
            Assert.True(access.IndexedResolutions >= 3);
            Assert.Equal(0, access.FallbackResolutions);
        }
        finally
        {
            ScriptVariableLookupCache.ResetForTests();
            ScriptVariableAccess.ResetForTests();
            M2Share.g_Config = previousConfig;
        }
    }

    [Fact]
    public void ProductionSource_PrecompilesIdsAndKeepsPerCommandStorageAllocationFree()
    {
        var root = FindRepositoryRoot();
        var access = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Scripting", "ScriptVariableId.cs"));
        var parser = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "ScriptSystem", "ScriptSystem.cs"));
        var hotPath = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Npcs", "NormNpc.Var.cs"));
        var condition = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Npcs", "NormNpc.Condition.cs"));
        var config = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Configs", "GameSvrConfig.cs"));

        Assert.Contains("ScriptVariableAccess.Prepare(QuestActionInfo)", parser, StringComparison.Ordinal);
        Assert.Contains("ScriptVariableAccess.Prepare(QuestConditionInfo)", parser, StringComparison.Ordinal);
        Assert.Contains("TxtScriptsVariableIntegerIdsEnabled", config, StringComparison.Ordinal);
        Assert.Contains("ScriptVariableAccess.Resolve(QuestActionInfo", hotPath, StringComparison.Ordinal);
        Assert.Contains("ScriptVariableAccess.Resolve(conditionInfo", condition, StringComparison.Ordinal);
        Assert.DoesNotContain("int[]", access, StringComparison.Ordinal);
        Assert.DoesNotContain("Dictionary<", access, StringComparison.Ordinal);
    }

    private static TQuestActionInfo ParseAction(string script)
    {
        var parser = new ScriptSystem();
        var info = new TQuestActionInfo();
        Assert.True((bool)QuestActionParser.Invoke(parser, new object[] { script, info })!);
        return info;
    }

    private static TQuestConditionInfo ParseCondition(string script)
    {
        var parser = new ScriptSystem();
        var info = new TQuestConditionInfo();
        Assert.True((bool)QuestConditionParser.Invoke(parser, new object[] { script, info })!);
        return info;
    }

    private static GameSvrConfig CreateEnabledConfig()
    {
        return new GameSvrConfig
        {
            TxtScriptsVariableIntegerIdsEnabled = true,
            TxtScriptsLookupCacheEnabled = true,
            TxtScriptsVariableCacheMaxEntries = 32
        };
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
