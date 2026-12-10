using System.Reflection;
using System.Runtime.CompilerServices;
using GameSvr.Configs;
using GameSvr.Scripting;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class StartupScriptCompatibilityTests
{
    private static readonly MethodInfo QuestActionParser =
        typeof(ScriptSystem).GetMethod(
            "LoadScriptFile_QuestAction",
            BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("TXT action parser was not found.");

    [Fact]
    public void StartupRunsQFunctionStartupLabelOnce()
    {
        var previousFunctionNpc = M2Share.g_FunctionNPC;
        var previousConfig = M2Share.g_Config;
        var previousScriptManager = M2Share.CSharpScriptManager;
        var previousDummyConfigFileName = M2Share.g_DummyConfigFileName;

        try
        {
            M2Share.g_Config = new GameSvrConfig { ScriptMode = ScriptModePolicy.TxtConfigValue };
            M2Share.CSharpScriptManager = null;
            M2Share.g_DummyConfigFileName = string.Empty;
            M2Share.g_FunctionNPC = CreateFunctionNpc(
                ("@Startup", new[] { ParseAction("SETDUMMYCONFIGFILENAME StartupOnce").Info }));

            var userEngine = new UserEngine();

            Assert.True(userEngine.RunStartupScriptOnce());
            Assert.Equal("StartupOnce", M2Share.g_DummyConfigFileName);

            M2Share.g_DummyConfigFileName = "AfterFirstRun";

            Assert.False(userEngine.RunStartupScriptOnce());
            Assert.Equal("AfterFirstRun", M2Share.g_DummyConfigFileName);
        }
        finally
        {
            M2Share.g_DummyConfigFileName = previousDummyConfigFileName;
            M2Share.CSharpScriptManager = previousScriptManager;
            M2Share.g_Config = previousConfig;
            M2Share.g_FunctionNPC = previousFunctionNpc;
        }
    }

    [Fact]
    public void StartupDoesNotRunWhenQFunctionHasNoStartupLabel()
    {
        var previousFunctionNpc = M2Share.g_FunctionNPC;
        var previousConfig = M2Share.g_Config;
        var previousScriptManager = M2Share.CSharpScriptManager;
        var previousDummyConfigFileName = M2Share.g_DummyConfigFileName;

        try
        {
            M2Share.g_Config = new GameSvrConfig { ScriptMode = ScriptModePolicy.TxtConfigValue };
            M2Share.CSharpScriptManager = null;
            M2Share.g_DummyConfigFileName = "BeforeStartup";
            M2Share.g_FunctionNPC = CreateFunctionNpc(
                ("@Main", new[] { ParseAction("SETDUMMYCONFIGFILENAME MainOnly").Info }));

            var userEngine = new UserEngine();

            Assert.False(userEngine.RunStartupScriptOnce());
            Assert.Equal("BeforeStartup", M2Share.g_DummyConfigFileName);
        }
        finally
        {
            M2Share.g_DummyConfigFileName = previousDummyConfigFileName;
            M2Share.CSharpScriptManager = previousScriptManager;
            M2Share.g_Config = previousConfig;
            M2Share.g_FunctionNPC = previousFunctionNpc;
        }
    }

    [Fact]
    public void StartupRunsCSharpQFunctionStartupPageOnce()
    {
        var previousFunctionNpc = M2Share.g_FunctionNPC;
        var previousConfig = M2Share.g_Config;
        var previousScriptManager = M2Share.CSharpScriptManager;
        var previousDummyConfigFileName = M2Share.g_DummyConfigFileName;

        try
        {
            M2Share.g_Config = new GameSvrConfig { ScriptMode = ScriptModePolicy.CSharpConfigValue };
            M2Share.CSharpScriptManager = CreateCSharpScriptManager(
                ("Market_Def/QFunction-0", "@Startup", (_, _, _, _) =>
                {
                    M2Share.g_DummyConfigFileName = "CSharpStartupOnce";
                    return true;
                }));
            Assert.True(ScriptModePolicy.ShouldRunCSharp());
            Assert.True(M2Share.CSharpScriptManager.Enabled);
            Assert.True(M2Share.CSharpScriptManager.HasRegisteredKey("NPCs/Market_Def/QFunction-0/[@Startup]"));
            M2Share.g_DummyConfigFileName = string.Empty;
            M2Share.g_FunctionNPC = CreateFunctionNpc();

            var userEngine = new UserEngine();

            Assert.True(userEngine.RunStartupScriptOnce());
            Assert.Equal("CSharpStartupOnce", M2Share.g_DummyConfigFileName);

            M2Share.g_DummyConfigFileName = "AfterFirstCSharpRun";

            Assert.False(userEngine.RunStartupScriptOnce());
            Assert.Equal("AfterFirstCSharpRun", M2Share.g_DummyConfigFileName);
        }
        finally
        {
            M2Share.g_DummyConfigFileName = previousDummyConfigFileName;
            M2Share.CSharpScriptManager = previousScriptManager;
            M2Share.g_Config = previousConfig;
            M2Share.g_FunctionNPC = previousFunctionNpc;
        }
    }

    [Fact]
    public void QFunctionNpcIsCreatedWhenOnlyCSharpStartupPageExists()
    {
        var previousFunctionNpc = M2Share.g_FunctionNPC;
        var previousConfig = M2Share.g_Config;
        var previousScriptManager = M2Share.CSharpScriptManager;
        var previousUserEngine = M2Share.UserEngine;
        var previousObjectManager = M2Share.ObjectManager;
        var previousConfigPath = M2Share.sConfigPath;
        var tempRoot = Path.Combine(Path.GetTempPath(), "LyoMir2Startup_" + Guid.NewGuid().ToString("N"));

        try
        {
            M2Share.sConfigPath = tempRoot;
            M2Share.g_Config = new GameSvrConfig
            {
                ScriptMode = ScriptModePolicy.CSharpConfigValue,
                sEnvirDir = "Envir"
            };
            M2Share.CSharpScriptManager = CreateCSharpScriptManager(
                ("Market_Def/QFunction-0", "@Startup", (_, _, _, _) => true));
            Assert.True(M2Share.CSharpScriptManager.HasRegisteredKey("NPCs/Market_Def/QFunction-0/[@Startup]"));
            M2Share.ObjectManager = new ObjectManager();
            M2Share.UserEngine = new UserEngine();
            M2Share.g_FunctionNPC = null;

            InvokeQFunctionNpcCreation();

            Assert.NotNull(M2Share.g_FunctionNPC);
            Assert.Contains(M2Share.g_FunctionNPC, M2Share.UserEngine.m_MerchantList);
            Assert.Equal("QFunction", M2Share.g_FunctionNPC.m_sScript);
        }
        finally
        {
            M2Share.sConfigPath = previousConfigPath;
            M2Share.UserEngine = previousUserEngine;
            M2Share.ObjectManager = previousObjectManager;
            M2Share.CSharpScriptManager = previousScriptManager;
            M2Share.g_Config = previousConfig;
            M2Share.g_FunctionNPC = previousFunctionNpc;
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, true);
            }
        }
    }

    private static (bool Success, TQuestActionInfo Info) ParseAction(string script)
    {
        var parser = new ScriptSystem();
        var info = new TQuestActionInfo();
        var success = (bool)QuestActionParser.Invoke(parser, new object[] { script, info })!;
        Assert.True(success);
        return (success, info);
    }

    private static Merchant CreateFunctionNpc(params (string Label, TQuestActionInfo[] Actions)[] labels)
    {
        var npc = (Merchant)RuntimeHelpers.GetUninitializedObject(typeof(Merchant));
        npc.m_sCharName = "QFunction";
        npc.m_sFilePath = M2Share.sMarket_Def;
        npc.m_sScript = "QFunction";
        npc.m_sMapName = "0";
        npc.m_ScriptList = new List<TScript>
        {
            new()
            {
                boQuest = false,
                RecordList = labels.ToDictionary(
                    label => label.Label,
                    label => new TSayingRecord
                    {
                        sLabel = label.Label,
                        boExtJmp = false,
                        ProcedureList = new List<TSayingProcedure>
                        {
                            new()
                            {
                                ConditionList = new List<TQuestConditionInfo>(),
                                ActionList = new List<TQuestActionInfo>(label.Actions),
                                ElseActionList = new List<TQuestActionInfo>(),
                                sSayMsg = string.Empty,
                                sElseSayMsg = string.Empty
                            }
                        }
                    },
                    StringComparer.OrdinalIgnoreCase)
            }
        };
        return npc;
    }

    private static ScriptManager CreateCSharpScriptManager(
        params (string NpcFileName, string PageKey, OnNpcPageHook Handler)[] pages)
    {
        var registry = new ScriptRegistry();
        foreach (var page in pages)
        {
            registry.Npcs.RegisterPage(page.NpcFileName, page.PageKey, page.Handler);
        }

        var manager = new ScriptManager
        {
            LogDiagnostics = false,
            RefreshRuntimeDataOnReload = false
        };
        var replaceRegistry = typeof(ScriptManager).GetMethod(
            "ReplaceRegistryForValidation",
            BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("C# script validation registry hook was not found.");
        replaceRegistry.Invoke(manager, new object[] { registry });
        return manager;
    }

    private static void InvokeQFunctionNpcCreation()
    {
        var method = typeof(LocalDB).GetMethod("QFunctionNPC", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("QFunction NPC creation method was not found.");
        method.Invoke(new LocalDB(), Array.Empty<object>());
    }
}
