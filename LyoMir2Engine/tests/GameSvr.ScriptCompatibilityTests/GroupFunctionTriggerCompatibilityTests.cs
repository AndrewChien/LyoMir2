using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using GameSvr.Configs;
using GameSvr.Scripting;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class GroupFunctionTriggerCompatibilityTests
{
    private static readonly object GlobalStateLock = new();

    private static readonly MethodInfo QuestActionParser =
        typeof(ScriptSystem).GetMethod(
            "LoadScriptFile_QuestAction",
            BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("TXT action parser was not found.");

    private static readonly MethodInfo TryRunGroupFunctionLabel =
        typeof(TPlayObject).GetMethod(
            "TryRunGroupFunctionLabel",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("group function label helper was not found.");

    private static readonly MethodInfo LeaveGroup =
        typeof(TBaseObject).GetMethod(
            "LeaveGroup",
            BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("leave group helper was not found.");

    private static readonly FieldInfo ScriptLabelListField =
        typeof(TPlayObject).GetField("m_CanJmpScriptLableList", BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("TPlayObject script label list field was not found.");

    [Fact]
    public void GroupManagementLabelsRunTxtQFunctionWithMemberNameContext()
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
                var leader = CreateScriptPlayer("GroupLabelLeader");
                var member = CreateScriptPlayer("GroupLabelMember");
                var functionNpc = CreateFunctionNpc(
                    ("@StartGroup", new[] { ParseAction("MOV N1 1") }),
                    ("@GroupCreate", new[] { ParseAction("MOV N2 1") }),
                    ("@GroupAddMember", new[] { ParseAction("MOV N3 1") }),
                    ("@GroupDelMember", new[] { ParseAction("MOV N4 1") }));
                M2Share.g_FunctionNPC = functionNpc;

                Assert.True(RunGroupLabel(leader, "@StartGroup", member));
                Assert.True(RunGroupLabel(leader, "@GroupCreate", member));
                Assert.True(RunGroupLabel(leader, "@GroupAddMember", member));
                Assert.True(RunGroupLabel(leader, "@GroupDelMember", member));

                Assert.Equal("1", functionNpc.GetLineVariableText(leader, "<$STR(N1)>"));
                Assert.Equal("1", functionNpc.GetLineVariableText(leader, "<$STR(N2)>"));
                Assert.Equal("1", functionNpc.GetLineVariableText(leader, "<$STR(N3)>"));
                Assert.Equal("1", functionNpc.GetLineVariableText(leader, "<$STR(N4)>"));
                Assert.Equal("GroupLabelMember", leader.m_ServerStrVal[0]);
                Assert.Equal(0, leader.m_nScriptGroupTriggerDepth);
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
    public void StartGroupQFunctionCanSetCreateGroupFail()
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
                var leader = CreateScriptPlayer("StartGroupFailLeader");
                var member = CreateScriptPlayer("StartGroupFailMember");
                M2Share.g_FunctionNPC = CreateFunctionNpc(
                    ("@StartGroup", new[] { ParseAction("CREATEGROUPFAIL") }));

                Assert.True(RunGroupLabel(leader, "@StartGroup", member));

                Assert.True(leader.m_boGroupCreateFail);
                Assert.Equal("StartGroupFailMember", leader.m_ServerStrVal[0]);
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
    public void GroupManagementLabelsRunCSharpQFunctionPagesWhenRegistered()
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
                    ("Market_Def/QFunction-0", "@GroupAddMember", (_, player, _, _) =>
                    {
                        hits.Add(player.m_sCharName + ":" + player.m_ServerStrVal[0]);
                        return true;
                    }));
                M2Share.g_FunctionNPC = CreateFunctionNpc();
                var leader = CreateScriptPlayer("CSharpGroupLabelLeader");
                var member = CreateScriptPlayer("CSharpGroupLabelMember");

                Assert.True(M2Share.CSharpScriptManager.HasRegisteredKey("NPCs/Market_Def/QFunction-0/[@GroupAddMember]"));
                Assert.True(RunGroupLabel(leader, "@GroupAddMember", member));

                Assert.Equal(new[] { "CSharpGroupLabelLeader:CSharpGroupLabelMember" }, hits);
                Assert.Equal(0, leader.m_nScriptGroupTriggerDepth);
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
    public void GroupFunctionLabelSkipsWhenMissingOrAlreadyRunning()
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
                var leader = CreateScriptPlayer("GroupLabelSkipLeader");
                var member = CreateScriptPlayer("GroupLabelSkipMember");
                var functionNpc = CreateFunctionNpc(
                    ("@GroupCreate", new[] { ParseAction("MOV N1 1") }));
                M2Share.g_FunctionNPC = functionNpc;

                Assert.False(RunGroupLabel(leader, "@GroupAddMember", member));
                leader.m_nScriptGroupTriggerDepth = 1;
                Assert.False(RunGroupLabel(leader, "@GroupCreate", member));
                leader.m_nScriptGroupTriggerDepth = 0;

                Assert.Equal("0", functionNpc.GetLineVariableText(leader, "<$STR(N1)>"));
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
    public void LeaveGroupRunsQFunctionBeforeClearingGroupOwner()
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
                var leader = CreateScriptPlayer("LeaveGroupLeader");
                var member = CreateScriptPlayer("LeaveGroupMember");
                ArrangeGroup(leader, member);
                var functionNpc = CreateFunctionNpc(
                    ("@LeaveGroup", new[]
                    {
                        ParseAction("MOV N2 1")
                    }));
                M2Share.g_FunctionNPC = functionNpc;
                member.m_ServerStrVal[0] = "before-leave";

                LeaveGroup.Invoke(member, Array.Empty<object>());

                Assert.Equal("1", functionNpc.GetLineVariableText(member, "<$STR(N2)>"));
                Assert.Equal("before-leave", member.m_ServerStrVal[0]);
                Assert.Null(member.m_GroupOwner);
                Assert.Equal(0, member.m_nScriptGroupTriggerDepth);
            }
            finally
            {
                M2Share.CSharpScriptManager = previousScriptManager;
                M2Share.g_Config = previousConfig;
                M2Share.g_FunctionNPC = previousFunctionNpc;
            }
        }
    }

    private static bool RunGroupLabel(TPlayObject player, string label, TPlayObject member)
    {
        return (bool)TryRunGroupFunctionLabel.Invoke(player, new object[] { label, member })!;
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
        player.m_GroupMembers = new List<TPlayObject>();
        player.m_MsgList = new List<SendMessage>();
        player.m_DynamicVarList = new Dictionary<string, TDynamicVar>(StringComparer.OrdinalIgnoreCase);
        player.m_ScriptListVars = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        player.m_ScriptDictVars = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        ScriptLabelListField.SetValue(player, new Hashtable(StringComparer.OrdinalIgnoreCase));
        return player;
    }

    private static void ArrangeGroup(TPlayObject leader, TPlayObject member)
    {
        leader.m_GroupMembers = new List<TPlayObject> { leader, member };
        leader.m_GroupOwner = leader;
        member.m_GroupOwner = leader;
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
