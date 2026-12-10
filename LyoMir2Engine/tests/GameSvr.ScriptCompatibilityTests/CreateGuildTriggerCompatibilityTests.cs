using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using GameSvr.Configs;
using GameSvr.Scripting;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class CreateGuildTriggerCompatibilityTests
{
    private static readonly object GlobalStateLock = new();

    private static readonly MethodInfo QuestActionParser =
        typeof(ScriptSystem).GetMethod(
            "LoadScriptFile_QuestAction",
            BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("TXT action parser was not found.");

    private static readonly MethodInfo TryRunCreateGuildFunctionLabel =
        typeof(TPlayObject).Assembly.GetType("GameSvr.GuildCreationScriptService")?.GetMethod(
            "TryRunCreateGuildFunctionLabel",
            BindingFlags.Static | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("create guild function label helper was not found.");

    private static readonly MethodInfo BuildGuildAction =
        typeof(NormNpc).GetMethod(
            "ActionOfBuildGuild",
            BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("BUILDGUILD action handler was not found.");

    private static readonly FieldInfo ScriptLabelListField =
        typeof(TPlayObject).GetField("m_CanJmpScriptLableList", BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("TPlayObject script label list field was not found.");

    [Fact]
    public void CreateGuildRunsTxtQFunctionOnChief()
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
                var player = CreateScriptPlayer("CreateGuildTxtChief");
                var functionNpc = CreateFunctionNpc(
                    ("@CreateGuild", new[] { ParseAction("MOV N1 1") }));
                M2Share.g_FunctionNPC = functionNpc;

                Assert.True(RunCreateGuild(player));

                Assert.Equal("1", functionNpc.GetLineVariableText(player, "<$STR(N1)>"));
                Assert.Equal(0, player.m_nScriptCreateGuildTriggerDepth);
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
    public void CreateGuildRunsCSharpQFunctionPageWhenRegistered()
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
                    ("Market_Def/QFunction-0", "@CreateGuild", (_, player, _, _) =>
                    {
                        hits.Add(player.m_sCharName);
                        return true;
                    }));
                M2Share.g_FunctionNPC = CreateFunctionNpc();
                var player = CreateScriptPlayer("CreateGuildCSharpChief");

                Assert.True(M2Share.CSharpScriptManager.HasRegisteredKey("NPCs/Market_Def/QFunction-0/[@CreateGuild]"));
                Assert.True(RunCreateGuild(player));

                Assert.Equal(new[] { "CreateGuildCSharpChief" }, hits);
                Assert.Equal(0, player.m_nScriptCreateGuildTriggerDepth);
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
    public void CreateGuildSkipsMissingLabelAndReentry()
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
                var player = CreateScriptPlayer("CreateGuildSkipChief");
                M2Share.g_FunctionNPC = CreateFunctionNpc();

                Assert.False(RunCreateGuild(player));

                var functionNpc = CreateFunctionNpc(
                    ("@CreateGuild", new[] { ParseAction("MOV N2 1") }));
                M2Share.g_FunctionNPC = functionNpc;
                player.m_nScriptCreateGuildTriggerDepth = 1;

                Assert.False(RunCreateGuild(player));
                Assert.Equal("0", functionNpc.GetLineVariableText(player, "<$STR(N2)>"));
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
    public void BuildGuildActionRunsCreateGuildTriggerAfterSuccessfulCreation()
    {
        lock (GlobalStateLock)
        {
            var previousFunctionNpc = M2Share.g_FunctionNPC;
            var previousConfig = M2Share.g_Config;
            var previousScriptManager = M2Share.CSharpScriptManager;
            var previousGuildManager = M2Share.GuildManager;
            var previousUserEngine = M2Share.UserEngine;
            var previousSuppressTransport = GetSuppressServerGroupMessageTransportForValidation();
            var tempRoot = Path.Combine(Path.GetTempPath(), "LyoMir2", Guid.NewGuid().ToString("N"));

            try
            {
                Directory.CreateDirectory(tempRoot);
                var guildDir = Path.Combine(tempRoot, "Guilds") + Path.DirectorySeparatorChar;
                Directory.CreateDirectory(guildDir);
                M2Share.g_Config = new GameSvrConfig
                {
                    ScriptMode = ScriptModePolicy.TxtConfigValue,
                    nGuildNameLen = 16,
                    sGuildDir = guildDir,
                    sGuildFile = Path.Combine(tempRoot, "GuildList.txt")
                };
                M2Share.CSharpScriptManager = null;
                SetSuppressServerGroupMessageTransportForValidation(true);

                M2Share.GuildManager = new AssociationManager();
                var userEngine = new UserEngine();
                M2Share.UserEngine = userEngine;

                var chief = CreateScriptPlayer("BuildGuildChief");
                AddOnlinePlayer(userEngine, chief);
                var npc = CreateActionNpc();
                var functionNpc = CreateFunctionNpc(
                    ("@CreateGuild", new[] { ParseAction("MOV N3 1") }));
                M2Share.g_FunctionNPC = functionNpc;

                InvokeBuildGuildAction(npc, chief, ParseAction("BUILDGUILD TestGuild SELF"));

                Assert.NotNull(chief.m_MyGuild);
                Assert.Equal("TestGuild", chief.m_MyGuild.sGuildName);
                Assert.Equal("1", functionNpc.GetLineVariableText(chief, "<$STR(N3)>"));
                Assert.Equal(0, chief.m_nScriptCreateGuildTriggerDepth);
            }
            finally
            {
                SetSuppressServerGroupMessageTransportForValidation(previousSuppressTransport);
                M2Share.UserEngine = previousUserEngine;
                M2Share.GuildManager = previousGuildManager;
                M2Share.CSharpScriptManager = previousScriptManager;
                M2Share.g_Config = previousConfig;
                M2Share.g_FunctionNPC = previousFunctionNpc;
                if (Directory.Exists(tempRoot))
                {
                    Directory.Delete(tempRoot, true);
                }
            }
        }
    }

    [Fact]
    public void ScriptApiCreateGuildRunsCreateGuildTriggerAfterSuccessfulCreation()
    {
        lock (GlobalStateLock)
        {
            var previousFunctionNpc = M2Share.g_FunctionNPC;
            var previousConfig = M2Share.g_Config;
            var previousScriptManager = M2Share.CSharpScriptManager;
            var previousGuildManager = M2Share.GuildManager;
            var previousUserEngine = M2Share.UserEngine;
            var tempRoot = Path.Combine(Path.GetTempPath(), "LyoMir2", Guid.NewGuid().ToString("N"));

            try
            {
                Directory.CreateDirectory(tempRoot);
                var guildDir = Path.Combine(tempRoot, "Guilds") + Path.DirectorySeparatorChar;
                Directory.CreateDirectory(guildDir);
                M2Share.g_Config = new GameSvrConfig
                {
                    ScriptMode = ScriptModePolicy.TxtConfigValue,
                    nGuildNameLen = 16,
                    sGuildDir = guildDir,
                    sGuildFile = Path.Combine(tempRoot, "GuildList.txt")
                };
                M2Share.CSharpScriptManager = null;
                M2Share.GuildManager = new AssociationManager();
                var userEngine = new UserEngine();
                M2Share.UserEngine = userEngine;

                var player = CreateScriptPlayer("ScriptApiCreateGuildChief");
                AddOnlinePlayer(userEngine, player);
                var functionNpc = CreateFunctionNpc(
                    ("@CreateGuild", new[] { ParseAction("MOV N4 1") }));
                M2Share.g_FunctionNPC = functionNpc;
                var api = new ScriptApi();

                Assert.True(api.CreateGuild(player, "ApiGuild"));

                Assert.NotNull(player.m_MyGuild);
                Assert.Equal("ApiGuild", player.m_MyGuild.sGuildName);
                Assert.Equal("1", functionNpc.GetLineVariableText(player, "<$STR(N4)>"));
                Assert.Equal(0, player.m_nScriptCreateGuildTriggerDepth);
            }
            finally
            {
                M2Share.UserEngine = previousUserEngine;
                M2Share.GuildManager = previousGuildManager;
                M2Share.CSharpScriptManager = previousScriptManager;
                M2Share.g_Config = previousConfig;
                M2Share.g_FunctionNPC = previousFunctionNpc;
                if (Directory.Exists(tempRoot))
                {
                    Directory.Delete(tempRoot, true);
                }
            }
        }
    }

    [Fact]
    public void ScriptApiRequestBuildGuildRunsCreateGuildTriggerAfterSuccessfulCreation()
    {
        lock (GlobalStateLock)
        {
            var previousFunctionNpc = M2Share.g_FunctionNPC;
            var previousConfig = M2Share.g_Config;
            var previousScriptManager = M2Share.CSharpScriptManager;
            var previousGuildManager = M2Share.GuildManager;
            var previousUserEngine = M2Share.UserEngine;
            var previousSuppressTransport = GetSuppressServerGroupMessageTransportForValidation();
            var tempRoot = Path.Combine(Path.GetTempPath(), "LyoMir2", Guid.NewGuid().ToString("N"));

            try
            {
                Directory.CreateDirectory(tempRoot);
                var guildDir = Path.Combine(tempRoot, "Guilds") + Path.DirectorySeparatorChar;
                Directory.CreateDirectory(guildDir);
                M2Share.g_Config = new GameSvrConfig
                {
                    ScriptMode = ScriptModePolicy.TxtConfigValue,
                    nGuildNameLen = 16,
                    nBuildGuildPrice = 100,
                    sWomaHorn = "GuildHorn",
                    sGuildDir = guildDir,
                    sGuildFile = Path.Combine(tempRoot, "GuildList.txt")
                };
                M2Share.CSharpScriptManager = null;
                SetSuppressServerGroupMessageTransportForValidation(true);

                M2Share.GuildManager = new AssociationManager();
                var userEngine = new UserEngine();
                userEngine.StdItemList.Add(new GoodItem { Name = "GuildHorn" });
                M2Share.UserEngine = userEngine;

                var player = CreateScriptPlayer("RequestBuildGuildChief");
                player.m_nGold = 100;
                player.m_ItemList.Add(new TUserItem { wIndex = 1, MakeIndex = 88001, Dura = 1000, DuraMax = 1000 });
                AddOnlinePlayer(userEngine, player);
                var functionNpc = CreateFunctionNpc(
                    ("@CreateGuild", new[] { ParseAction("MOV N5 1") }));
                M2Share.g_FunctionNPC = functionNpc;
                var api = new ScriptApi();

                Assert.True(api.RequestBuildGuild(player, "ReqGuild"));

                Assert.NotNull(player.m_MyGuild);
                Assert.Equal("ReqGuild", player.m_MyGuild.sGuildName);
                Assert.Equal("1", functionNpc.GetLineVariableText(player, "<$STR(N5)>"));
                Assert.Equal(0, player.m_nGold);
                Assert.Empty(player.m_ItemList);
                Assert.Equal(0, player.m_nScriptCreateGuildTriggerDepth);
            }
            finally
            {
                SetSuppressServerGroupMessageTransportForValidation(previousSuppressTransport);
                M2Share.UserEngine = previousUserEngine;
                M2Share.GuildManager = previousGuildManager;
                M2Share.CSharpScriptManager = previousScriptManager;
                M2Share.g_Config = previousConfig;
                M2Share.g_FunctionNPC = previousFunctionNpc;
                if (Directory.Exists(tempRoot))
                {
                    Directory.Delete(tempRoot, true);
                }
            }
        }
    }

    private static bool RunCreateGuild(TPlayObject player)
    {
        return (bool)TryRunCreateGuildFunctionLabel.Invoke(null, new object[] { player })!;
    }

    private static void InvokeBuildGuildAction(NormNpc npc, TPlayObject player, TQuestActionInfo actionInfo)
    {
        BuildGuildAction.Invoke(npc, new object[] { player, actionInfo });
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
        InitializeScriptErrorContext(npc);
        return npc;
    }

    private static NormNpc CreateActionNpc()
    {
        var npc = (NormNpc)RuntimeHelpers.GetUninitializedObject(typeof(NormNpc));
        npc.m_sCharName = "CreateGuildActionNpc";
        npc.m_sFilePath = M2Share.sNpc_def;
        npc.m_sMapName = "0";
        npc.m_ScriptList = new List<TScript>();
        InitializeScriptErrorContext(npc);
        return npc;
    }

    private static TPlayObject CreateScriptPlayer(string name)
    {
        var player = (TPlayObject)RuntimeHelpers.GetUninitializedObject(typeof(TPlayObject));
        player.m_sCharName = name;
        player.m_btRaceServer = Grobal2.RC_PLAYOBJECT;
        player.m_boWantRefMsg = false;
        player.m_Abil = new TAbility();
        player.m_WAbil = new TAbility();
        player.m_AddAbil = new TAddAbility();
        player.m_nVal = new int[1000];
        player.m_nMval = new int[1000];
        player.m_DyVal = new int[1000];
        player.m_nSval = new string[100];
        player.m_nInteger = new int[1000];
        player.m_sString = new string[1000];
        player.m_ServerStrVal = new string[100];
        player.m_ServerIntVal = new int[100];
        player.m_ItemList = new List<TUserItem>();
        player.m_MsgList = new List<SendMessage>();
        player.m_DynamicVarList = new Dictionary<string, TDynamicVar>(StringComparer.OrdinalIgnoreCase);
        player.m_ScriptListVars = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        player.m_ScriptDictVars = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        ScriptLabelListField.SetValue(player, new Hashtable(StringComparer.OrdinalIgnoreCase));
        return player;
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

    private static void AddOnlinePlayer(UserEngine userEngine, TPlayObject player)
    {
        Assert.IsAssignableFrom<IList<TPlayObject>>(userEngine.PlayObjects).Add(player);
    }

    private static bool GetSuppressServerGroupMessageTransportForValidation()
    {
        var property = typeof(UserEngine).GetProperty(
            "SuppressServerGroupMessageTransportForValidation",
            BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Server group transport suppression property was not found.");
        return (bool)property.GetValue(null)!;
    }

    private static void SetSuppressServerGroupMessageTransportForValidation(bool value)
    {
        var property = typeof(UserEngine).GetProperty(
            "SuppressServerGroupMessageTransportForValidation",
            BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Server group transport suppression property was not found.");
        property.SetValue(null, value);
    }

    private static void InitializeScriptErrorContext(NormNpc npc)
    {
        var lockField = typeof(NormNpc).GetField("ScriptErrorContextLock", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Script error context lock was not found.");
        var contextsField = typeof(NormNpc).GetField("ScriptErrorContexts", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Script error context dictionary was not found.");

        lockField.SetValue(npc, new object());
        contextsField.SetValue(npc, Activator.CreateInstance(contextsField.FieldType, StringComparer.OrdinalIgnoreCase));
    }
}
