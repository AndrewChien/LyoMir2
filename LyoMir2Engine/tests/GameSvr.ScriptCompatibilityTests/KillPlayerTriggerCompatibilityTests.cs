using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using GameSvr.Configs;
using GameSvr.Scripting;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class KillPlayerTriggerCompatibilityTests
{
    private static readonly object GlobalStateLock = new();

    private static readonly MethodInfo QuestActionParser =
        typeof(ScriptSystem).GetMethod(
            "LoadScriptFile_QuestAction",
            BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("TXT action parser was not found.");

    private static readonly MethodInfo RunPlayerKillPlayerFunctionLabels =
        typeof(TBaseObject).GetMethod(
            "RunPlayerKillPlayerFunctionLabels",
            BindingFlags.Static | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("kill player function label helper was not found.");

    private static readonly FieldInfo ScriptLabelListField =
        typeof(TPlayObject).GetField("m_CanJmpScriptLableList", BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("TPlayObject script label list field was not found.");

    [Fact]
    public void KillPlayRunsTxtQFunctionOnPlayerKiller()
    {
        lock (GlobalStateLock)
        {
            var previousFunctionNpc = M2Share.g_FunctionNPC;
            var previousConfig = M2Share.g_Config;
            var previousScriptManager = M2Share.CSharpScriptManager;

            try
            {
                M2Share.g_Config = new GameSvrConfig { ScriptMode = ScriptModePolicy.TxtConfigValue };
                M2Share.CSharpScriptManager = null;
                var killer = CreateScriptPlayer("KillPlayKiller");
                var victim = CreateScriptPlayer("KillPlayVictim");
                victim.m_LastHiter = killer;
                var functionNpc = CreateFunctionNpc(
                    ("@KillPlay", new[] { ParseAction("MOV N1 1") }));
                M2Share.g_FunctionNPC = functionNpc;

                var triggeredCount = RunKillPlay(victim);

                Assert.Equal(1, triggeredCount);
                Assert.Equal("1", functionNpc.GetLineVariableText(killer, "<$STR(N1)>"));
                Assert.Equal("0", functionNpc.GetLineVariableText(victim, "<$STR(N1)>"));
                Assert.Equal(0, killer.m_nScriptKillPlayTriggerDepth);
            }
            finally
            {
                M2Share.CSharpScriptManager = previousScriptManager;
                M2Share.g_Config = previousConfig;
                M2Share.g_FunctionNPC = previousFunctionNpc;
            }
        }
    }

    [Fact]
    public void KillPlayResolvesPlayerOwnedKiller()
    {
        lock (GlobalStateLock)
        {
            var previousFunctionNpc = M2Share.g_FunctionNPC;
            var previousConfig = M2Share.g_Config;
            var previousScriptManager = M2Share.CSharpScriptManager;

            try
            {
                M2Share.g_Config = new GameSvrConfig { ScriptMode = ScriptModePolicy.TxtConfigValue };
                M2Share.CSharpScriptManager = null;
                var owner = CreateScriptPlayer("KillPlayOwner");
                var victim = CreateScriptPlayer("KillPlayPetVictim");
                var pet = CreateBaseObject("KillPlayPet");
                pet.m_Master = owner;
                victim.m_LastHiter = pet;
                var functionNpc = CreateFunctionNpc(
                    ("@KillPlay", new[] { ParseAction("MOV N2 1") }));
                M2Share.g_FunctionNPC = functionNpc;

                var triggeredCount = RunKillPlay(victim);

                Assert.Equal(1, triggeredCount);
                Assert.Equal("1", functionNpc.GetLineVariableText(owner, "<$STR(N2)>"));
                Assert.Equal("0", functionNpc.GetLineVariableText(victim, "<$STR(N2)>"));
            }
            finally
            {
                M2Share.CSharpScriptManager = previousScriptManager;
                M2Share.g_Config = previousConfig;
                M2Share.g_FunctionNPC = previousFunctionNpc;
            }
        }
    }

    [Fact]
    public void KillPlayRunsCSharpQFunctionPageWhenRegistered()
    {
        lock (GlobalStateLock)
        {
            var previousFunctionNpc = M2Share.g_FunctionNPC;
            var previousConfig = M2Share.g_Config;
            var previousScriptManager = M2Share.CSharpScriptManager;
            var hits = new List<string>();

            try
            {
                M2Share.g_Config = new GameSvrConfig { ScriptMode = ScriptModePolicy.CSharpConfigValue };
                M2Share.CSharpScriptManager = CreateCSharpScriptManager(
                    ("Market_Def/QFunction-0", "@KillPlay", (_, player, _, _) =>
                    {
                        hits.Add(player.m_sCharName);
                        return true;
                    }));
                M2Share.g_FunctionNPC = CreateFunctionNpc();
                var killer = CreateScriptPlayer("CSharpKillPlayKiller");
                var victim = CreateScriptPlayer("CSharpKillPlayVictim");
                victim.m_LastHiter = killer;

                Assert.True(M2Share.CSharpScriptManager.HasRegisteredKey("NPCs/Market_Def/QFunction-0/[@KillPlay]"));

                var triggeredCount = RunKillPlay(victim);

                Assert.Equal(1, triggeredCount);
                Assert.Equal(new[] { "CSharpKillPlayKiller" }, hits);
                Assert.Equal(0, killer.m_nScriptKillPlayTriggerDepth);
            }
            finally
            {
                M2Share.CSharpScriptManager = previousScriptManager;
                M2Share.g_Config = previousConfig;
                M2Share.g_FunctionNPC = previousFunctionNpc;
            }
        }
    }

    [Fact]
    public void KillPlaySkipsMissingLabelNonPlayerKillerAndReentry()
    {
        lock (GlobalStateLock)
        {
            var previousFunctionNpc = M2Share.g_FunctionNPC;
            var previousConfig = M2Share.g_Config;
            var previousScriptManager = M2Share.CSharpScriptManager;

            try
            {
                M2Share.g_Config = new GameSvrConfig { ScriptMode = ScriptModePolicy.TxtConfigValue };
                M2Share.CSharpScriptManager = null;
                var killer = CreateScriptPlayer("SkipKillPlayKiller");
                var victim = CreateScriptPlayer("SkipKillPlayVictim");
                victim.m_LastHiter = killer;
                M2Share.g_FunctionNPC = CreateFunctionNpc();

                Assert.Equal(0, RunKillPlay(victim));

                var functionNpc = CreateFunctionNpc(
                    ("@KillPlay", new[] { ParseAction("MOV N3 1") }));
                M2Share.g_FunctionNPC = functionNpc;
                killer.m_nScriptKillPlayTriggerDepth = 1;
                Assert.Equal(0, RunKillPlay(victim));
                killer.m_nScriptKillPlayTriggerDepth = 0;

                var monsterKiller = CreateBaseObject("MonsterKiller");
                victim.m_LastHiter = monsterKiller;
                Assert.Equal(0, RunKillPlay(victim));
                Assert.Equal("0", functionNpc.GetLineVariableText(killer, "<$STR(N3)>"));
            }
            finally
            {
                M2Share.CSharpScriptManager = previousScriptManager;
                M2Share.g_Config = previousConfig;
                M2Share.g_FunctionNPC = previousFunctionNpc;
            }
        }
    }

    private static int RunKillPlay(TPlayObject victim)
    {
        return (int)RunPlayerKillPlayerFunctionLabels.Invoke(null, new object[] { victim })!;
    }

    private static TQuestActionInfo ParseAction(string script)
    {
        var parser = new ScriptSystem();
        var info = new TQuestActionInfo();
        var success = (bool)QuestActionParser.Invoke(parser, new object[] { script, info })!;
        Assert.True(success);
        return info;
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

    private static TPlayObject CreateScriptPlayer(string name)
    {
        var player = (TPlayObject)RuntimeHelpers.GetUninitializedObject(typeof(TPlayObject));
        player.m_sCharName = name;
        player.m_btRaceServer = Grobal2.RC_PLAYOBJECT;
        player.m_nVal = new int[1000];
        player.m_nMval = new int[1000];
        player.m_DyVal = new int[1000];
        player.m_nSval = new string[100];
        player.m_nInteger = new int[1000];
        player.m_sString = new string[1000];
        player.m_ServerStrVal = new string[100];
        player.m_ServerIntVal = new int[100];
        player.m_DynamicVarList = new Dictionary<string, TDynamicVar>(StringComparer.OrdinalIgnoreCase);
        player.m_ScriptListVars = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        player.m_ScriptDictVars = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        ScriptLabelListField.SetValue(player, new Hashtable(StringComparer.OrdinalIgnoreCase));
        return player;
    }

    private static TBaseObject CreateBaseObject(string name)
    {
        var baseObject = (TBaseObject)RuntimeHelpers.GetUninitializedObject(typeof(TBaseObject));
        baseObject.m_sCharName = name;
        baseObject.m_btRaceServer = Grobal2.RC_ANIMAL;
        return baseObject;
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
}
