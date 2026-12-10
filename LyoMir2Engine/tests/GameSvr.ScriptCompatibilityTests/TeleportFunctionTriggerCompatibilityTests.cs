using System.Reflection;
using System.Runtime.CompilerServices;
using GameSvr.Scripting;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class TeleportFunctionTriggerCompatibilityTests
{
    private static readonly object GlobalStateLock = new();

    private static readonly MethodInfo QuestActionParser =
        typeof(ScriptSystem).GetMethod(
            "LoadScriptFile_QuestAction",
            BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("TXT action parser was not found.");

    private static readonly MethodInfo StopTeleportAction =
        typeof(NormNpc).GetMethod(
            "ActionOfStopTeleport",
            BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("STOPTELEPORT action handler was not found.");

    private static readonly MethodInfo TryHandleTeleportBefore =
        typeof(TBaseObject).GetMethod(
            "TryHandlePlayerMapTeleportBeforeHook",
            BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("player map teleport before hook was not found.");

    [Fact]
    public void StopTeleportParsesAndRequiresBeginTeleportContext()
    {
        var action = ParseAction("StopTeleport");

        Assert.True(action.Success);
        Assert.Equal(M2Share.nSC_STOPTELEPORT, action.Info.nCmdCode);
        Assert.Equal(M2Share.sSC_STOPTELEPORT, action.Info.CommandName);
        AssertMetadata(M2Share.sSC_STOPTELEPORT, TxtEngineCommandKind.Execution, "M2Share.nSC_STOPTELEPORT", 0, 0);

        var npc = CreateOfflineNpcWithScriptErrorContext();
        var player = CreateScriptPlayer();
        StopTeleportAction.Invoke(npc, new object[] { player, action.Info });

        Assert.False(player.m_boScriptStopTeleport);
        Assert.Contains(M2Share.sSC_STOPTELEPORT, GetScriptErrorContextText(npc, player));

        player.m_boTeleportScriptContext = true;
        StopTeleportAction.Invoke(npc, new object[] { player, action.Info });

        Assert.True(player.m_boScriptStopTeleport);
    }

    [Fact]
    public void BeginTeleportFunctionNpcCanStopPendingTeleportAndRestoresContext()
    {
        lock (GlobalStateLock)
        {
            var previousFunctionNpc = M2Share.g_FunctionNPC;
            var previousScriptManager = M2Share.CSharpScriptManager;
            try
            {
                M2Share.CSharpScriptManager = null;
                M2Share.g_FunctionNPC = CreateOfflineFunctionNpc(
                    "@BeginTeleport",
                    ParseAction("MOV N1 1").Info,
                    ParseAction("STOPTELEPORT").Info);
                var player = CreateScriptPlayer();

                var allowed = InvokeTeleportBefore(player, "1", 100, 101, 0);

                Assert.False(allowed);
                Assert.Equal(1, player.m_nInteger[1]);
                Assert.False(player.m_boTeleportScriptContext);
                Assert.False(player.m_boScriptStopTeleport);
                Assert.Equal(0, player.m_nScriptTeleportTriggerDepth);
            }
            finally
            {
                M2Share.g_FunctionNPC = previousFunctionNpc;
                M2Share.CSharpScriptManager = previousScriptManager;
            }
        }
    }

    [Fact]
    public void BeginTeleportMissingLabelLeavesPendingTeleportUnchanged()
    {
        lock (GlobalStateLock)
        {
            var previousFunctionNpc = M2Share.g_FunctionNPC;
            var previousScriptManager = M2Share.CSharpScriptManager;
            try
            {
                M2Share.CSharpScriptManager = null;
                M2Share.g_FunctionNPC = CreateOfflineFunctionNpc("@Other", ParseAction("MOV N1 1").Info);
                var player = CreateScriptPlayer();

                var allowed = InvokeTeleportBefore(player, "1", 100, 101, 0);

                Assert.True(allowed);
                Assert.Equal(0, player.m_nInteger[1]);
                Assert.False(player.m_boTeleportScriptContext);
                Assert.False(player.m_boScriptStopTeleport);
                Assert.Equal(0, player.m_nScriptTeleportTriggerDepth);
            }
            finally
            {
                M2Share.g_FunctionNPC = previousFunctionNpc;
                M2Share.CSharpScriptManager = previousScriptManager;
            }
        }
    }

    private static bool InvokeTeleportBefore(TPlayObject player, string mapName, short x, short y, int moveMode)
    {
        var args = new object[] { mapName, x, y, moveMode };
        return (bool)TryHandleTeleportBefore.Invoke(player, args)!;
    }

    private static (bool Success, TQuestActionInfo Info) ParseAction(string script)
    {
        var parser = new ScriptSystem();
        var info = new TQuestActionInfo();
        var success = (bool)QuestActionParser.Invoke(parser, new object[] { script, info })!;
        return (success, info);
    }

    private static void AssertMetadata(
        string commandName,
        TxtEngineCommandKind kind,
        string targetHandler,
        int minArgs,
        int maxArgs)
    {
        var command = commandName;
        var normalized = TxtEngineCommandRegistry.TryNormalizeCommandToken(
            ref command,
            kind,
            out _,
            out _,
            out var metadata);

        Assert.True(normalized);
        Assert.Equal(commandName, command);
        Assert.Equal(TxtEngineCommandImplementationStatus.Implemented, metadata.ImplementationStatus);
        Assert.Equal(targetHandler, metadata.TargetHandler);
        Assert.Equal(minArgs, metadata.MinimumParameterCount);
        Assert.Equal(maxArgs, metadata.MaximumParameterCount);
    }

    private static TPlayObject CreateScriptPlayer()
    {
        var player = (TPlayObject)RuntimeHelpers.GetUninitializedObject(typeof(TPlayObject));
        player.m_sCharName = "TeleportTester";
        player.m_sMapName = "0";
        player.m_sMapFileName = "0";
        player.m_nCurrX = 10;
        player.m_nCurrY = 11;
        player.m_btRaceServer = Grobal2.RC_PLAYOBJECT;
        player.m_boDeath = false;
        player.m_boGhost = false;
        player.m_boOffLineFlag = true;
        player.m_Abil = new TAbility();
        player.m_WAbil = new TAbility();
        player.m_BonusAbil = new TNakedAbility();
        player.m_AddAbil = new TAddAbility();
        player.m_nVal = new int[1000];
        player.m_DyVal = new int[1000];
        player.m_nMval = new int[1000];
        player.m_nInteger = new int[1000];
        player.m_sString = new string[1000];
        Array.Fill(player.m_sString, string.Empty);
        player.m_ServerStrVal = new string[100];
        Array.Fill(player.m_ServerStrVal, string.Empty);
        player.m_ServerIntVal = new int[100];
        player.m_DynamicVarList = new Dictionary<string, TDynamicVar>(StringComparer.OrdinalIgnoreCase);
        player.m_MsgList = new List<SendMessage>();
        return player;
    }

    private static NormNpc CreateOfflineNpcWithScriptErrorContext()
    {
        var npc = (NormNpc)RuntimeHelpers.GetUninitializedObject(typeof(NormNpc));
        InitializeScriptErrorContext(npc);
        return npc;
    }

    private static Merchant CreateOfflineFunctionNpc(string label, params TQuestActionInfo[] actions)
    {
        var npc = (Merchant)RuntimeHelpers.GetUninitializedObject(typeof(Merchant));
        npc.m_sCharName = "QFunction";
        npc.m_sFilePath = "QFunction";
        npc.m_sScript = "QFunction";
        npc.m_sMapName = "0";
        InitializeScriptErrorContext(npc);

        var procedure = new TSayingProcedure
        {
            ConditionList = new List<TQuestConditionInfo>(),
            ActionList = new List<TQuestActionInfo>(actions),
            ElseActionList = new List<TQuestActionInfo>(),
            sSayMsg = string.Empty,
            sElseSayMsg = string.Empty
        };
        var recordList = new Dictionary<string, TSayingRecord>(StringComparer.OrdinalIgnoreCase)
        {
            [label] = new()
            {
                sLabel = label,
                boExtJmp = false,
                ProcedureList = new List<TSayingProcedure> { procedure }
            }
        };
        npc.m_ScriptList = new List<TScript>
        {
            new()
            {
                boQuest = false,
                RecordList = recordList
            }
        };

        return npc;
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

    private static string GetScriptErrorContextText(NormNpc npc, TPlayObject player)
    {
        var tryGetContext = typeof(NormNpc).GetMethod("TryGetScriptErrorContext", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("script error context reader was not found.");
        var args = new object?[] { player, "*", null };
        if (!(bool)tryGetContext.Invoke(npc, args)!)
        {
            return string.Empty;
        }

        var context = args[2];
        return context?.GetType().GetMethod("ToScriptText", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            ?.Invoke(context, Array.Empty<object>()) as string ?? string.Empty;
    }
}
