using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using GameSvr.Configs;
using GameSvr.Scripting;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class GroupItemTriggerCompatibilityTests
{
    private static readonly object GlobalStateLock = new();

    private static readonly MethodInfo QuestActionParser =
        typeof(ScriptSystem).GetMethod(
            "LoadScriptFile_QuestAction",
            BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("TXT action parser was not found.");

    private static readonly Type GroupItemRuntimeType =
        typeof(TPlayObject).Assembly.GetType("GameSvr.ScriptGroupItemRuntimeService")
        ?? throw new InvalidOperationException("group item runtime service was not found.");

    private static readonly MethodInfo RecomputeAndTrigger =
        GroupItemRuntimeType.GetMethod(
            "RecomputeAndTrigger",
            BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("group item recompute helper was not found.");

    private static readonly MethodInfo ComputeActiveGroupIds =
        GroupItemRuntimeType.GetMethod(
            "ComputeActiveGroupIdsForValidation",
            BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("group item compute helper was not found.");

    private static readonly FieldInfo ScriptLabelListField =
        typeof(TPlayObject).GetField("m_CanJmpScriptLableList", BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("TPlayObject script label list field was not found.");

    [Fact]
    public void GroupItemOnOffLabelsRunWhenConfiguredSuitBecomesActiveAndInactive()
    {
        lock (GlobalStateLock)
        {
            var previousFunctionNpc = M2Share.g_FunctionNPC;
            var previousConfig = M2Share.g_Config;
            var previousScriptManager = M2Share.CSharpScriptManager;
            var previousUserEngine = M2Share.UserEngine;

            try
            {
                M2Share.g_Config = new GameSvrConfig { ScriptMode = ScriptModePolicy.TxtConfigValue };
                M2Share.CSharpScriptManager = null;
                M2Share.UserEngine = CreateUserEngine(
                    CreateGroupItem("套装零衣服", 0, 2),
                    CreateGroupItem("套装零武器", 0, 2),
                    CreateGroupItem("套装一项链", 1, 1));
                var player = CreateScriptPlayer("GroupItemPlayer");
                player.m_UseItems = new TUserItem[13];
                M2Share.g_FunctionNPC = CreateFunctionNpc(
                    ("@GroupItemOn0", new[] { ParseAction("INC N1 1") }),
                    ("@GroupItemOff0", new[] { ParseAction("MOV N2 1") }),
                    ("@GroupItemOn1", new[] { ParseAction("MOV N3 1") }),
                    ("@GroupItemOff1", new[] { ParseAction("MOV N4 1") }));

                player.m_UseItems[Grobal2.U_DRESS] = new TUserItem { wIndex = 1, MakeIndex = 1001 };
                RunGroupItemRecompute(player);
                Assert.Equal("0", M2Share.g_FunctionNPC.GetLineVariableText(player, "<$STR(N1)>"));

                player.m_UseItems[Grobal2.U_WEAPON] = new TUserItem { wIndex = 2, MakeIndex = 1002 };
                RunGroupItemRecompute(player);
                Assert.Equal("1", M2Share.g_FunctionNPC.GetLineVariableText(player, "<$STR(N1)>"));

                RunGroupItemRecompute(player);
                Assert.Equal("1", M2Share.g_FunctionNPC.GetLineVariableText(player, "<$STR(N1)>"));

                player.m_UseItems[Grobal2.U_WEAPON] = null;
                RunGroupItemRecompute(player);
                Assert.Equal("1", M2Share.g_FunctionNPC.GetLineVariableText(player, "<$STR(N2)>"));

                player.m_UseItems[Grobal2.U_NECKLACE] = new TUserItem { wIndex = 3, MakeIndex = 1003 };
                Assert.Contains(1, GetActiveGroupIds(player));
                RunGroupItemRecompute(player);
                Assert.Equal("1", M2Share.g_FunctionNPC.GetLineVariableText(player, "<$STR(N3)>"));

                player.m_UseItems[Grobal2.U_NECKLACE] = null;
                RunGroupItemRecompute(player);
                Assert.Equal("1", M2Share.g_FunctionNPC.GetLineVariableText(player, "<$STR(N4)>"));
                Assert.Equal(0, player.m_nScriptGroupItemTriggerDepth);
            }
            finally
            {
                M2Share.UserEngine = previousUserEngine;
                M2Share.CSharpScriptManager = previousScriptManager;
                M2Share.g_Config = previousConfig;
                M2Share.g_FunctionNPC = previousFunctionNpc;
            }
        }
    }

    [Fact]
    public void GroupItemWildcardAndHeroLabelsUseConfiguredGroupNumber()
    {
        lock (GlobalStateLock)
        {
            var previousFunctionNpc = M2Share.g_FunctionNPC;
            var previousConfig = M2Share.g_Config;
            var previousScriptManager = M2Share.CSharpScriptManager;
            var previousUserEngine = M2Share.UserEngine;

            try
            {
                M2Share.g_Config = new GameSvrConfig { ScriptMode = ScriptModePolicy.TxtConfigValue };
                M2Share.CSharpScriptManager = null;
                M2Share.UserEngine = CreateUserEngine(
                    CreateGroupItem("七号套装戒指", 7, 1),
                    CreateGroupItem("英雄二号项链", 2, 1));
                var owner = CreateScriptPlayer("HeroGroupItemOwner");
                var hero = CreateScriptPlayer("HeroGroupItemActor");
                owner.m_UseItems = new TUserItem[13];
                hero.m_UseItems = new TUserItem[13];
                hero.m_Master = owner;
                M2Share.g_FunctionNPC = CreateFunctionNpc(
                    ("@GroupItemOn7", new[] { ParseAction("MOV N3 1") }),
                    ("@GroupItemOff7", new[] { ParseAction("MOV N4 1") }),
                    ("@HeroGroupItemOn2", new[] { ParseAction("MOV N5 1") }),
                    ("@HeroGroupItemOff2", new[] { ParseAction("MOV N6 1") }));

                owner.m_UseItems[Grobal2.U_RINGL] = new TUserItem { wIndex = 1, MakeIndex = 2001 };
                RunGroupItemRecompute(owner);
                Assert.Equal("1", M2Share.g_FunctionNPC.GetLineVariableText(owner, "<$STR(N3)>"));

                owner.m_UseItems[Grobal2.U_RINGL] = null;
                RunGroupItemRecompute(owner);
                Assert.Equal("1", M2Share.g_FunctionNPC.GetLineVariableText(owner, "<$STR(N4)>"));

                hero.m_UseItems[Grobal2.U_NECKLACE] = new TUserItem { wIndex = 2, MakeIndex = 2002 };
                RunGroupItemRecompute(hero);
                Assert.Equal("1", M2Share.g_FunctionNPC.GetLineVariableText(owner, "<$STR(N5)>"));

                hero.m_UseItems[Grobal2.U_NECKLACE] = null;
                RunGroupItemRecompute(hero);
                Assert.Equal("1", M2Share.g_FunctionNPC.GetLineVariableText(owner, "<$STR(N6)>"));
                Assert.Equal(0, hero.m_nScriptGroupItemTriggerDepth);
            }
            finally
            {
                M2Share.UserEngine = previousUserEngine;
                M2Share.CSharpScriptManager = previousScriptManager;
                M2Share.g_Config = previousConfig;
                M2Share.g_FunctionNPC = previousFunctionNpc;
            }
        }
    }

    private static void RunGroupItemRecompute(TPlayObject player)
    {
        RecomputeAndTrigger.Invoke(null, new object[] { player });
    }

    private static HashSet<int> GetActiveGroupIds(TPlayObject player)
    {
        return (HashSet<int>)ComputeActiveGroupIds.Invoke(null, new object[] { player })!;
    }

    private static UserEngine CreateUserEngine(params GoodItem[] items)
    {
        var engine = new UserEngine();
        foreach (var item in items)
        {
            engine.StdItemList.Add(item);
        }

        return engine;
    }

    private static GoodItem CreateGroupItem(string name, int groupId, int requiredCount)
    {
        var item = new GoodItem { Name = name, StdMode = 5, DuraMax = 1000, Weight = 1 };
        item.SetDatabaseNumericField("GroupItemId", groupId);
        item.SetDatabaseNumericField("GroupItemCount", requiredCount);
        return item;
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
}