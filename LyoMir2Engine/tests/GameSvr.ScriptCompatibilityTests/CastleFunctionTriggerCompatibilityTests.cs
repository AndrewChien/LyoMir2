
using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using GameSvr.Configs;
using GameSvr.Scripting;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class CastleFunctionTriggerCompatibilityTests
{
    private static readonly object GlobalStateLock = new();

    private static readonly MethodInfo QuestActionParser =
        typeof(ScriptSystem).GetMethod(
            "LoadScriptFile_QuestAction",
            BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("TXT action parser was not found.");

    private static readonly FieldInfo ScriptLabelListField =
        typeof(TPlayObject).GetField("m_CanJmpScriptLableList", BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("TPlayObject script label list field was not found.");

    private static readonly FieldInfo PlayObjectListField =
        typeof(UserEngine).GetField("m_PlayObjectList", BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("UserEngine play object list field was not found.");

    [Fact]
    public void CastleOwnerChangeRunsGetAndLostCastleFunctionLabelsForOnlineGuildMembers()
    {
        lock (GlobalStateLock)
        {
            var previousFunctionNpc = M2Share.g_FunctionNPC;
            var previousConfig = M2Share.g_Config;
            var previousConfigPath = M2Share.sConfigPath;
            var previousUserEngine = M2Share.UserEngine;
            var previousCastleManager = M2Share.CastleManager;
            var previousMapManager = M2Share.MapManager;
            var previousScriptManager = M2Share.CSharpScriptManager;
            var tempRoot = Path.Combine(Path.GetTempPath(), "lyomir2-castle-trigger-" + Guid.NewGuid().ToString("N"));

            try
            {
                M2Share.g_Config = CreateTestConfig(tempRoot);
                M2Share.sConfigPath = tempRoot;
                M2Share.CSharpScriptManager = null;
                M2Share.UserEngine = new UserEngine();
                M2Share.MapManager = new MapManager();
                M2Share.CastleManager = new CastleManager();
                var oldGuild = new Association("OldCastleGuild");
                var newGuild = new Association("NewCastleGuild");
                var oldMember = CreateScriptPlayer("OldCastleMember", oldGuild);
                var newMember = CreateScriptPlayer("NewCastleMember", newGuild);
                var outsider = CreateScriptPlayer("Outsider", new Association("OtherGuild"));
                SetOnlinePlayers(M2Share.UserEngine, oldMember, newMember, outsider);
                var functionNpc = CreateFunctionNpc(
                    ("@LostCastle", new[] { ParseAction("MOV N1 1").Info }),
                    ("@LostCastleEx", new[] { ParseAction("MOV N2 1").Info }),
                    ("@LostCastle0", new[] { ParseAction("MOV N3 1").Info }),
                    ("@GetCastle", new[] { ParseAction("MOV N4 1").Info }),
                    ("@GetCastleEx", new[] { ParseAction("MOV N5 1").Info }),
                    ("@GetCastle0", new[] { ParseAction("MOV N6 1").Info }));
                M2Share.g_FunctionNPC = functionNpc;
                var castle = CreateTestCastle("0", oldGuild);

                castle.GetCastle(newGuild);

                Assert.Equal("1", functionNpc.GetLineVariableText(oldMember, "<$STR(N1)>"));
                Assert.Equal("1", functionNpc.GetLineVariableText(oldMember, "<$STR(N2)>"));
                Assert.Equal("1", functionNpc.GetLineVariableText(oldMember, "<$STR(N3)>"));
                Assert.Equal("1", functionNpc.GetLineVariableText(newMember, "<$STR(N4)>"));
                Assert.Equal("1", functionNpc.GetLineVariableText(newMember, "<$STR(N5)>"));
                Assert.Equal("1", functionNpc.GetLineVariableText(newMember, "<$STR(N6)>"));
                Assert.Equal("0", functionNpc.GetLineVariableText(outsider, "<$STR(N1)>"));
                Assert.Equal("0", functionNpc.GetLineVariableText(outsider, "<$STR(N4)>"));
            }
            finally
            {
                M2Share.CSharpScriptManager = previousScriptManager;
                M2Share.CastleManager = previousCastleManager;
                M2Share.MapManager = previousMapManager;
                M2Share.UserEngine = previousUserEngine;
                M2Share.sConfigPath = previousConfigPath;
                M2Share.g_Config = previousConfig;
                M2Share.g_FunctionNPC = previousFunctionNpc;
                if (Directory.Exists(tempRoot))
                {
                    Directory.Delete(tempRoot, recursive: true);
                }
            }
        }
    }

    [Fact]
    public void ClearCastleOwnerRunsLostCastleLabelsOnlyForPreviousOwner()
    {
        lock (GlobalStateLock)
        {
            var previousFunctionNpc = M2Share.g_FunctionNPC;
            var previousConfig = M2Share.g_Config;
            var previousConfigPath = M2Share.sConfigPath;
            var previousUserEngine = M2Share.UserEngine;
            var previousMapManager = M2Share.MapManager;
            var previousScriptManager = M2Share.CSharpScriptManager;
            var tempRoot = Path.Combine(Path.GetTempPath(), "lyomir2-castle-clear-" + Guid.NewGuid().ToString("N"));

            try
            {
                M2Share.g_Config = CreateTestConfig(tempRoot);
                M2Share.sConfigPath = tempRoot;
                M2Share.CSharpScriptManager = null;
                M2Share.UserEngine = new UserEngine();
                M2Share.MapManager = new MapManager();
                var ownerGuild = new Association("ClearCastleGuild");
                var ownerMember = CreateScriptPlayer("ClearCastleMember", ownerGuild);
                SetOnlinePlayers(M2Share.UserEngine, ownerMember);
                var functionNpc = CreateFunctionNpc(
                    ("@LostCastle", new[] { ParseAction("MOV N1 1").Info }),
                    ("@LostCastleEx", new[] { ParseAction("MOV N2 1").Info }),
                    ("@LostCastle0", new[] { ParseAction("MOV N3 1").Info }),
                    ("@GetCastle", new[] { ParseAction("MOV N4 1").Info }));
                M2Share.g_FunctionNPC = functionNpc;
                var castle = CreateTestCastle("0", ownerGuild);

                castle.ClearCastleOwner();

                Assert.Equal("1", functionNpc.GetLineVariableText(ownerMember, "<$STR(N1)>"));
                Assert.Equal("1", functionNpc.GetLineVariableText(ownerMember, "<$STR(N2)>"));
                Assert.Equal("1", functionNpc.GetLineVariableText(ownerMember, "<$STR(N3)>"));
                Assert.Equal("0", functionNpc.GetLineVariableText(ownerMember, "<$STR(N4)>"));
            }
            finally
            {
                M2Share.CSharpScriptManager = previousScriptManager;
                M2Share.MapManager = previousMapManager;
                M2Share.UserEngine = previousUserEngine;
                M2Share.sConfigPath = previousConfigPath;
                M2Share.g_Config = previousConfig;
                M2Share.g_FunctionNPC = previousFunctionNpc;
                if (Directory.Exists(tempRoot))
                {
                    Directory.Delete(tempRoot, recursive: true);
                }
            }
        }
    }

    private static GameSvrConfig CreateTestConfig(string tempRoot)
    {
        var guildDir = Path.Combine(tempRoot, "GuildBase", "Guilds");
        Directory.CreateDirectory(guildDir);
        return new GameSvrConfig
        {
            ScriptMode = ScriptModePolicy.TxtConfigValue,
            sGuildDir = guildDir + Path.DirectorySeparatorChar
        };
    }

    private static TUserCastle CreateTestCastle(string castleDir, Association ownerGuild)
    {
        var castle = new TUserCastle(castleDir);
        castle.SetOwnershipForValidation(
            ownerGuild,
            ownerGuild?.sGuildName ?? string.Empty,
            DateTime.Now);
        return castle;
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

    private static TPlayObject CreateScriptPlayer(string name, Association guild)
    {
        var player = (TPlayObject)RuntimeHelpers.GetUninitializedObject(typeof(TPlayObject));
        player.m_sCharName = name;
        player.m_btRaceServer = Grobal2.RC_PLAYOBJECT;
        player.m_MyGuild = guild;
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

    private static void SetOnlinePlayers(UserEngine userEngine, params TPlayObject[] players)
    {
        var list = (IList<TPlayObject>)PlayObjectListField.GetValue(userEngine)!;
        list.Clear();
        foreach (var player in players)
        {
            list.Add(player);
        }
    }
}
