using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using GameSvr.Configs;
using GameSvr.Scripting;
using SystemModule;
using SystemModule.Common;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class RecalcAbilityFunctionTriggerCompatibilityTests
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

    static RecalcAbilityFunctionTriggerCompatibilityTests()
    {
        M2Share.RandomNumber ??= RandomNumber.GetInstance();
    }

    [Fact]
    public void PlayerRecalcAbilityRunsTxtQFunction()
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
                M2Share.g_FunctionNPC = CreateFunctionNpc(
                    ("@RecalcAbilitys", new[] { ParseAction("MOV S0 PlayerRecalc") }));

                var player = CreatePlayer("PlayerRecalcSubject");

                player.RecalcAbilitys();

                Assert.Equal("PlayerRecalc", player.m_sString[0]);
                Assert.Equal(0, player.m_nScriptRecalcAbilityTriggerDepth);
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
    public void AttachedHeroRecalcAbilityRunsTxtQFunctionOnOwner()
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
                M2Share.g_FunctionNPC = CreateFunctionNpc(
                    ("@HeroRecalcAbilitys", new[] { ParseAction("MOV S1 HeroRecalc") }));

                var owner = CreatePlayer("HeroRecalcOwner");
                var hero = AttachHero(owner, "HeroRecalcSubject");

                hero.RecalcAbilitys();

                Assert.Equal("HeroRecalc", owner.m_sString[1]);
                Assert.Equal(string.Empty, hero.m_sString[1]);
                Assert.Equal(0, hero.m_nScriptRecalcAbilityTriggerDepth);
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
    public void PlayerRecalcAbilityRunsCSharpQFunctionPageWhenRegistered()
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
                    ("Market_Def/QFunction-0", "@RecalcAbilitys", (_, player, _, _) =>
                    {
                        hits.Add(player.m_sCharName);
                        player.m_sString[2] = "CSharpRecalc";
                        return true;
                    }));
                M2Share.g_FunctionNPC = CreateFunctionNpc();
                var player = CreatePlayer("CSharpRecalcSubject");

                Assert.True(M2Share.CSharpScriptManager.HasRegisteredKey("NPCs/Market_Def/QFunction-0/[@RecalcAbilitys]"));

                player.RecalcAbilitys();

                Assert.Equal(new[] { "CSharpRecalcSubject" }, hits);
                Assert.Equal("CSharpRecalc", player.m_sString[2]);
                Assert.Equal(0, player.m_nScriptRecalcAbilityTriggerDepth);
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
    public void AttachedHeroRecalcAbilityRunsCSharpQFunctionPageOnOwner()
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
                    ("Market_Def/QFunction-0", "@HeroRecalcAbilitys", (_, player, _, _) =>
                    {
                        hits.Add(player.m_sCharName);
                        player.m_sString[3] = "CSharpHeroRecalc";
                        return true;
                    }));
                M2Share.g_FunctionNPC = CreateFunctionNpc();
                var owner = CreatePlayer("CSharpHeroRecalcOwner");
                var hero = AttachHero(owner, "CSharpHeroRecalcSubject");

                Assert.True(M2Share.CSharpScriptManager.HasRegisteredKey("NPCs/Market_Def/QFunction-0/[@HeroRecalcAbilitys]"));

                hero.RecalcAbilitys();

                Assert.Equal(new[] { "CSharpHeroRecalcOwner" }, hits);
                Assert.Equal("CSharpHeroRecalc", owner.m_sString[3]);
                Assert.Equal(string.Empty, hero.m_sString[3]);
                Assert.Equal(0, hero.m_nScriptRecalcAbilityTriggerDepth);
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
    public void RecalcAbilityTriggerSkipsMissingLabelsAndReentry()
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
                var player = CreatePlayer("RecalcSkipSubject");

                M2Share.g_FunctionNPC = CreateFunctionNpc();
                player.RecalcAbilitys();
                Assert.Equal(string.Empty, player.m_sString[0]);
                Assert.Equal(0, player.m_nScriptRecalcAbilityTriggerDepth);

                M2Share.g_FunctionNPC = CreateFunctionNpc(
                    ("@RecalcAbilitys", new[]
                    {
                        ParseAction("MOV S0 First"),
                        ParseAction("CHANGEHUMABILITY 11 + 1 0")
                    }));

                player.RecalcAbilitys();

                Assert.Equal("First", player.m_sString[0]);
                Assert.Equal(1, player.m_ScriptTemporaryHumAbilityValues[10]);
                Assert.Equal(101, player.m_WAbil.MaxHP);
                Assert.Equal(0, player.m_nScriptRecalcAbilityTriggerDepth);
            }
            finally
            {
                M2Share.CSharpScriptManager = previousScriptManager;
                M2Share.g_Config = previousConfig;
                M2Share.g_FunctionNPC = previousFunctionNpc;
            }
        }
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

    private static TPlayObject CreatePlayer(string name)
    {
        var player = (TPlayObject)RuntimeHelpers.GetUninitializedObject(typeof(TPlayObject));
        player.m_sCharName = name;
        player.m_btRaceServer = Grobal2.RC_PLAYOBJECT;
        player.m_boOffLineFlag = true;
        player.m_boDeath = false;
        player.m_boGhost = false;
        player.m_Abil = new TAbility
        {
            Level = 50,
            HP = 100,
            MP = 100,
            MaxHP = 100,
            MaxMP = 100,
            MaxWeight = 100,
            MaxWearWeight = 100,
            MaxHandWeight = 100
        };
        player.m_WAbil = new TAbility
        {
            Level = 50,
            HP = 100,
            MP = 100,
            MaxHP = 100,
            MaxMP = 100,
            MaxWeight = 100,
            MaxWearWeight = 100,
            MaxHandWeight = 100
        };
        player.m_BonusAbil = new TNakedAbility();
        player.m_CurBonusAbil = new TNakedAbility();
        player.m_AddAbil = new TAddAbility();
        player.m_nPowerRate = 100;
        player.m_nAttackMonPowerRate = 100;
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
        ScriptLabelListField.SetValue(player, new Hashtable(StringComparer.OrdinalIgnoreCase));
        player.m_ItemList = new List<TUserItem>();
        player.m_StorageItemList = new List<TUserItem>();
        player.m_UseItems = new TUserItem[13];
        player.m_MagicList = new List<TUserMagic>();
        player.m_MagicArr = new TUserMagic[100];
        player.m_MsgList = new List<SendMessage>();
        player.m_SlaveList = new List<TBaseObject>();
        player.m_LimitedHeroSnapshots = new List<TLimitedHeroData>();
        player.m_wStatusTimeArr = new ushort[12];
        player.m_dwStatusArrTick = new int[12];
        player.m_wStatusArrValue = new ushort[6];
        player.m_dwStatusArrTimeOutTick = new int[6];
        player.m_ScriptTemporaryHumAbilityValues = new int[TPlayObject.ScriptTemporaryHumAbilityCount];
        player.m_ScriptTemporaryHumAbilityTimes = new int[TPlayObject.ScriptTemporaryHumAbilityCount];
        player.m_ScriptTemporaryHumAbilityPercentValues = new int[TPlayObject.ScriptTemporaryHumAbilityCount];
        player.m_ScriptTemporaryHumAbilityPercentTimes = new int[TPlayObject.ScriptTemporaryHumAbilityCount];
        player.m_ScriptTemporaryHumAbilityPercentageValues = new int[TPlayObject.ScriptTemporaryHumAbilityPercentageCount];
        player.m_ScriptTemporaryHumAbilityPercentageTimes = new int[TPlayObject.ScriptTemporaryHumAbilityPercentageCount];
        return player;
    }

    private static TPlayObject AttachHero(TPlayObject owner, string heroName)
    {
        var hero = CreatePlayer(heroName);
        hero.m_Master = owner;
        owner.m_SlaveList.Add(hero);
        return hero;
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
