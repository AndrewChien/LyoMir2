using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using GameSvr.Configs;
using GameSvr.Scripting;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class UnMasterFunctionTriggerCompatibilityTests
{
    private static readonly object GlobalStateLock = new();

    private static readonly MethodInfo QuestActionParser =
        typeof(ScriptSystem).GetMethod(
            "LoadScriptFile_QuestAction",
            BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("TXT action parser was not found.");

    private static readonly MethodInfo UnMasterAction =
        typeof(NormNpc).GetMethod(
            "ActionOfUnMaster",
            BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("UNMASTER action handler was not found.");

    private static readonly MethodInfo TriggerUnMasterFunctionNpcMethod =
        typeof(TPlayObject).GetMethod(
            "TriggerUnMasterFunctionNpc",
            BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("UNMASTER function NPC helper was not found.");

    private static readonly FieldInfo ScriptLabelListField =
        typeof(TPlayObject).GetField("m_CanJmpScriptLableList", BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("TPlayObject script label list field was not found.");

    private static readonly FieldInfo UserEnginePlayerListField =
        typeof(UserEngine).GetField("m_PlayObjectList", BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("UserEngine player list field was not found.");

    [Fact]
    public void ConfirmedUnMasterRunsApprenticeAndMasterFunctionLabels()
    {
        lock (GlobalStateLock)
        {
            var previousFunctionNpc = M2Share.g_FunctionNPC;
            var previousUserEngine = M2Share.UserEngine;
            var previousConfig = M2Share.g_Config;

            try
            {
                M2Share.g_Config = new GameSvrConfig { ScriptMode = ScriptModePolicy.TxtConfigValue };
                M2Share.UserEngine = new UserEngine();
                var npc = CreateActionNpc();
                var master = CreateScriptPlayer("UnMasterQfMaster");
                var apprentice = CreateScriptPlayer("UnMasterQfApprentice");
                LinkMasterAndApprentice(master, apprentice);
                PlaceFacingEachOther(master, apprentice);
                master.m_boStartUnMaster = true;
                apprentice.m_boStartUnMaster = true;
                M2Share.g_FunctionNPC = CreateFunctionNpc(
                    ("@UnMasterEnd", new[] { ParseAction("MOV N1 1") }),
                    ("@UnMasterEnd1", new[] { ParseAction("MOV N2 1") }));

                RunUnMaster(npc, master, "REQUESTUNMASTER");

                Assert.Equal("", apprentice.m_sMasterName);
                Assert.Equal("", master.m_sMasterName);
                Assert.Equal("1", M2Share.g_FunctionNPC.GetLineVariableText(apprentice, "<$STR(N1)>"));
                Assert.Equal("1", M2Share.g_FunctionNPC.GetLineVariableText(master, "<$STR(N2)>"));
                Assert.Equal("0", M2Share.g_FunctionNPC.GetLineVariableText(master, "<$STR(N1)>"));
                Assert.Equal("0", M2Share.g_FunctionNPC.GetLineVariableText(apprentice, "<$STR(N2)>"));
                Assert.Equal(0, apprentice.m_nScriptUnMasterTriggerDepth);
                Assert.Equal(0, master.m_nScriptUnMasterTriggerDepth);
            }
            finally
            {
                M2Share.g_Config = previousConfig;
                M2Share.UserEngine = previousUserEngine;
                M2Share.g_FunctionNPC = previousFunctionNpc;
            }
        }
    }

    [Fact]
    public void ForceUnMasterRunsMasterLabelOnlyWhenMasterIsOnline()
    {
        lock (GlobalStateLock)
        {
            var previousFunctionNpc = M2Share.g_FunctionNPC;
            var previousUserEngine = M2Share.UserEngine;
            var previousConfig = M2Share.g_Config;

            try
            {
                M2Share.g_Config = new GameSvrConfig { ScriptMode = ScriptModePolicy.TxtConfigValue };
                var userEngine = new UserEngine();
                M2Share.UserEngine = userEngine;
                var npc = CreateActionNpc();
                var master = CreateScriptPlayer("ForceUnMasterQfMaster");
                var apprentice = CreateScriptPlayer("ForceUnMasterQfApprentice");
                LinkMasterAndApprentice(master, apprentice);
                PlaceFacingEachOther(master, apprentice);
                AddOnlinePlayers(userEngine, master);
                M2Share.g_FunctionNPC = CreateFunctionNpc(
                    ("@UnMasterEnd", new[] { ParseAction("MOV N3 1") }),
                    ("@UnMasterEnd1", new[] { ParseAction("MOV N4 1") }));

                RunUnMaster(npc, apprentice, "REQUESTUNMASTER", "FORCE");

                Assert.Equal("", apprentice.m_sMasterName);
                Assert.Equal("", master.m_sMasterName);
                Assert.Equal("1", M2Share.g_FunctionNPC.GetLineVariableText(apprentice, "<$STR(N3)>"));
                Assert.Equal("1", M2Share.g_FunctionNPC.GetLineVariableText(master, "<$STR(N4)>"));
            }
            finally
            {
                M2Share.g_Config = previousConfig;
                M2Share.UserEngine = previousUserEngine;
                M2Share.g_FunctionNPC = previousFunctionNpc;
            }
        }
    }

    [Fact]
    public void UnMasterFunctionLabelSkipsMissingLabelAndReentry()
    {
        lock (GlobalStateLock)
        {
            var previousFunctionNpc = M2Share.g_FunctionNPC;
            var previousConfig = M2Share.g_Config;

            try
            {
                M2Share.g_Config = new GameSvrConfig { ScriptMode = ScriptModePolicy.TxtConfigValue };
                var player = CreateScriptPlayer("UnMasterSkipPlayer");
                M2Share.g_FunctionNPC = CreateFunctionNpc();

                Assert.False(RunUnMasterFunctionNpc(player, "@UnMasterEnd"));

                M2Share.g_FunctionNPC = CreateFunctionNpc(
                    ("@UnMasterEnd", new[] { ParseAction("MOV N5 1") }));
                player.m_nScriptUnMasterTriggerDepth = 1;

                Assert.False(RunUnMasterFunctionNpc(player, "@UnMasterEnd"));
                Assert.Equal("0", M2Share.g_FunctionNPC.GetLineVariableText(player, "<$STR(N5)>"));
            }
            finally
            {
                M2Share.g_Config = previousConfig;
                M2Share.g_FunctionNPC = previousFunctionNpc;
            }
        }
    }

    private static void RunUnMaster(NormNpc npc, TPlayObject player, string param1, string param2 = "")
    {
        var actionInfo = new TQuestActionInfo
        {
            sParam1 = param1,
            sParam2 = param2
        };

        UnMasterAction.Invoke(npc, new object[] { player, actionInfo });
    }

    private static bool RunUnMasterFunctionNpc(TPlayObject player, string label)
    {
        return (bool)TriggerUnMasterFunctionNpcMethod.Invoke(player, new object[] { label })!;
    }

    private static void LinkMasterAndApprentice(TPlayObject master, TPlayObject apprentice)
    {
        master.m_boMaster = true;
        master.m_sMasterName = apprentice.m_sCharName;
        master.m_MasterList.Add(apprentice);
        master.m_PoseBaseObject = apprentice;
        apprentice.m_boMaster = false;
        apprentice.m_sMasterName = master.m_sCharName;
        apprentice.m_PoseBaseObject = master;
    }

    private static void PlaceFacingEachOther(TPlayObject master, TPlayObject apprentice)
    {
        var envir = CreateInitializedTestEnvironment(8, 8);
        master.m_PEnvir = envir;
        master.m_nCurrX = 2;
        master.m_nCurrY = 2;
        master.m_btDirection = Grobal2.DR_RIGHT;
        apprentice.m_PEnvir = envir;
        apprentice.m_nCurrX = 3;
        apprentice.m_nCurrY = 2;
        apprentice.m_btDirection = Grobal2.DR_LEFT;
        Assert.NotNull(envir.AddToMap(master.m_nCurrX, master.m_nCurrY, CellType.OS_MOVINGOBJECT, master));
        Assert.NotNull(envir.AddToMap(apprentice.m_nCurrX, apprentice.m_nCurrY, CellType.OS_MOVINGOBJECT, apprentice));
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

    private static NormNpc CreateActionNpc()
    {
        var npc = (NormNpc)RuntimeHelpers.GetUninitializedObject(typeof(NormNpc));
        npc.m_sCharName = "UnMasterTrainer";
        npc.m_sFilePath = M2Share.sNpc_def;
        npc.m_ScriptList = new List<TScript>();
        return npc;
    }

    private static TPlayObject CreateScriptPlayer(string name)
    {
        var player = (TPlayObject)RuntimeHelpers.GetUninitializedObject(typeof(TPlayObject));
        player.m_sCharName = name;
        player.m_btRaceServer = Grobal2.RC_PLAYOBJECT;
        player.bo2B9 = true;
        player.m_nVal = new int[1000];
        player.m_nMval = new int[1000];
        player.m_DyVal = new int[1000];
        player.m_nSval = new string[100];
        player.m_nInteger = new int[1000];
        player.m_sString = new string[1000];
        player.m_ServerStrVal = new string[100];
        player.m_ServerIntVal = new int[100];
        player.m_MasterList = new List<TPlayObject>();
        player.m_VisibleHumanList = new List<TBaseObject>();
        player.m_MsgList = new List<SendMessage>();
        player.m_DynamicVarList = new Dictionary<string, TDynamicVar>(StringComparer.OrdinalIgnoreCase);
        player.m_ScriptListVars = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        player.m_ScriptDictVars = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        ScriptLabelListField.SetValue(player, new Hashtable(StringComparer.OrdinalIgnoreCase));
        return player;
    }

    private static void AddOnlinePlayers(UserEngine userEngine, params TPlayObject[] players)
    {
        var list = (IList<TPlayObject>)UserEnginePlayerListField.GetValue(userEngine)!;
        foreach (var player in players)
        {
            list.Add(player);
        }
    }

    private static Envirnoment CreateInitializedTestEnvironment(short width, short height)
    {
        var envir = new Envirnoment
        {
            sMapName = "unmaster-test",
            sMapDesc = "unmaster-test",
            wWidth = width,
            wHeight = height
        };
        var cells = new MapCellinfo[width * height];
        for (var i = 0; i < cells.Length; i++)
        {
            cells[i] = new MapCellinfo();
        }

        typeof(Envirnoment).GetField("MapCellArray", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(envir, cells);
        return envir;
    }
}
