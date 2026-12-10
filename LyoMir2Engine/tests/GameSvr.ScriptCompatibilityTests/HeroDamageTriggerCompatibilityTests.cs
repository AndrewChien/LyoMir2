using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using GameSvr.Configs;
using GameSvr.Scripting;
using SystemModule;
using SystemModule.Common;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class HeroDamageTriggerCompatibilityTests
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

    static HeroDamageTriggerCompatibilityTests()
    {
        M2Share.RandomNumber ??= RandomNumber.GetInstance();
    }

    [Fact]
    public void HeroPhysicalDamageTriggersRunTxtQFunctionOnOwner()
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
                    ("@HeroAttack", new[]
                    {
                        ParseAction("MOV S0 <$H.CURRRTARGETNAME>"),
                        ParseAction("MOV S1 <$H.CurSlaveName>"),
                        ParseAction("ChangeDamageValue 0 - 25")
                    }),
                    ("@HeroStruck", new[]
                    {
                        ParseAction("MOV S2 <$H.CURRRTARGETNAME>"),
                        ParseAction("MOV S3 <$H.CURTARGETMASTERNAME>"),
                        ParseAction("ChangeDamageValue 0 - 5")
                    }));

                var attackOwner = CreatePlayer("AttackOwner");
                var attackHero = AttachHero(attackOwner, "AttackHero");
                var struckOwner = CreatePlayer("StruckOwner");
                var struckHero = AttachHero(struckOwner, "StruckHero");
                var oldAttackTarget = CreateBaseObject("OldAttackTarget");
                var oldStruckHiter = CreateBaseObject("OldStruckHiter");
                attackHero.m_TargetCret = oldAttackTarget;
                struckHero.m_LastHiter = oldStruckHiter;

                var damage = struckHero.GetHitStruckDamage(attackHero, 100);

                Assert.Equal(70, damage);
                Assert.Equal("StruckHero", attackOwner.m_sString[0]);
                Assert.Equal(string.Empty, attackOwner.m_sString[1]);
                Assert.Equal("AttackHero", struckOwner.m_sString[2]);
                Assert.Equal("AttackOwner", struckOwner.m_sString[3]);
                Assert.Equal(0, attackOwner.m_btScriptSlaveDamageContext);
                Assert.Null(attackOwner.m_ScriptSlaveDamageHero);
                Assert.Null(attackOwner.m_ScriptSlaveDamageSlave);
                Assert.Null(attackOwner.m_ScriptSlaveDamageTarget);
                Assert.Equal(0, attackOwner.m_nScriptSlaveDamageValue);
                Assert.Same(oldAttackTarget, attackHero.m_TargetCret);
                Assert.Same(oldStruckHiter, struckHero.m_LastHiter);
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
    public void HeroMagicDamageTriggersRunCSharpQFunctionPages()
    {
        lock (GlobalStateLock)
        {
            var previousFunctionNpc = M2Share.g_FunctionNPC;
            var previousConfig = M2Share.g_Config;
            var previousScriptManager = M2Share.CSharpScriptManager;
            var hits = new List<string>();
            TPlayObject attackHero = null!;
            TPlayObject struckHero = null!;

            try
            {
                M2Share.g_Config = new GameSvrConfig { ScriptMode = ScriptModePolicy.CSharpConfigValue };
                M2Share.CSharpScriptManager = CreateCSharpScriptManager(
                    ("Market_Def/QFunction-0", "@HeroMagicAttack", (_, player, _, _) =>
                    {
                        hits.Add("attack:" + player.m_sCharName + ":" + player.m_ScriptSlaveDamageHero?.m_sCharName);
                        if (ReferenceEquals(player.m_ScriptSlaveDamageHero, attackHero))
                        {
                            player.m_nScriptSlaveDamageValue = Math.Max(0, player.m_nScriptSlaveDamageValue - 20);
                        }

                        return true;
                    }),
                    ("Market_Def/QFunction-0", "@HeroMagicStruck", (_, player, _, _) =>
                    {
                        hits.Add("struck:" + player.m_sCharName + ":" + player.m_ScriptSlaveDamageHero?.m_sCharName);
                        if (ReferenceEquals(player.m_ScriptSlaveDamageHero, struckHero))
                        {
                            player.m_nScriptSlaveDamageValue = Math.Max(0, player.m_nScriptSlaveDamageValue - 10);
                        }

                        return true;
                    }));
                M2Share.g_FunctionNPC = CreateFunctionNpc();

                var attackOwner = CreatePlayer("MagicAttackOwner");
                attackHero = AttachHero(attackOwner, "MagicAttackHero");
                var struckOwner = CreatePlayer("MagicStruckOwner");
                struckHero = AttachHero(struckOwner, "MagicStruckHero");

                var damage = struckHero.GetMagStruckDamage(attackHero, 100);

                Assert.Equal(70, damage);
                Assert.Equal(
                    new[]
                    {
                        "attack:MagicAttackOwner:MagicAttackHero",
                        "struck:MagicStruckOwner:MagicStruckHero"
                    },
                    hits);
                Assert.Equal(0, attackOwner.m_btScriptSlaveDamageContext);
                Assert.Null(attackOwner.m_ScriptSlaveDamageHero);
                Assert.Equal(0, struckOwner.m_btScriptSlaveDamageContext);
                Assert.Null(struckOwner.m_ScriptSlaveDamageHero);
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
    public void HeroDamageTriggersSkipMissingLabelsAndReentry()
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
                var owner = CreatePlayer("SkipOwner");
                var hero = AttachHero(owner, "SkipHero");
                var target = CreateBaseObject("SkipTarget");

                M2Share.g_FunctionNPC = CreateFunctionNpc();
                Assert.Equal(100, target.GetHitStruckDamage(hero, 100));
                Assert.Equal(0, owner.m_btScriptSlaveDamageContext);
                Assert.Null(owner.m_ScriptSlaveDamageHero);

                M2Share.g_FunctionNPC = CreateFunctionNpc(
                    ("@HeroAttack", new[] { ParseAction("ChangeDamageValue 0 - 50") }));
                owner.m_btScriptSlaveDamageContext = 1;

                Assert.Equal(100, target.GetHitStruckDamage(hero, 100));
                Assert.Equal(1, owner.m_btScriptSlaveDamageContext);
                Assert.Null(owner.m_ScriptSlaveDamageHero);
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
    public void PlayerPhysicalDamageTriggersRunTxtQFunction()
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
                    ("@Attack", new[]
                    {
                        ParseAction("MOV S0 <$CURRRTARGETNAME>"),
                        ParseAction("MOV S1 <$CURSLAVENAME>"),
                        ParseAction("MOV S4 <$DAMAGEVALUE>"),
                        ParseAction("ChangeDamageValue 0 - 30")
                    }),
                    ("@Struck", new[]
                    {
                        ParseAction("MOV S2 <$CURRRTARGETNAME>"),
                        ParseAction("MOV S3 <$CURTARGETMASTERNAME>"),
                        ParseAction("ChangeDamageValue 0 - 10")
                    }));

                var attacker = CreatePlayer("AttackPlayer");
                var victim = CreatePlayer("StruckPlayer");
                var oldAttackTarget = CreateBaseObject("OldAttackTarget");
                var oldVictimHiter = CreateBaseObject("OldVictimHiter");
                attacker.m_TargetCret = oldAttackTarget;
                victim.m_LastHiter = oldVictimHiter;

                var damage = victim.GetHitStruckDamage(attacker, 100);

                Assert.Equal(60, damage);
                Assert.Equal("StruckPlayer", attacker.m_sString[0]);
                Assert.Equal("AttackPlayer", attacker.m_sString[1]);
                Assert.Equal("100", attacker.m_sString[4]);
                Assert.Equal("AttackPlayer", victim.m_sString[2]);
                Assert.Equal(string.Empty, victim.m_sString[3]);
                Assert.Equal(0, attacker.m_btScriptSlaveDamageContext);
                Assert.Null(attacker.m_ScriptSlaveDamageSlave);
                Assert.Null(attacker.m_ScriptSlaveDamageTarget);
                Assert.Equal(0, attacker.m_nScriptSlaveDamageValue);
                Assert.Equal(0, victim.m_btScriptSlaveDamageContext);
                Assert.Null(victim.m_ScriptSlaveDamageSlave);
                Assert.Null(victim.m_ScriptSlaveDamageTarget);
                Assert.Equal(0, victim.m_nScriptSlaveDamageValue);
                Assert.Same(oldAttackTarget, attacker.m_TargetCret);
                Assert.Same(oldVictimHiter, victim.m_LastHiter);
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
    public void PlayerMagicDamageTriggersRunCSharpQFunctionPages()
    {
        lock (GlobalStateLock)
        {
            var previousFunctionNpc = M2Share.g_FunctionNPC;
            var previousConfig = M2Share.g_Config;
            var previousScriptManager = M2Share.CSharpScriptManager;
            var hits = new List<string>();
            TPlayObject attacker = null!;
            TPlayObject victim = null!;

            try
            {
                M2Share.g_Config = new GameSvrConfig { ScriptMode = ScriptModePolicy.CSharpConfigValue };
                M2Share.CSharpScriptManager = CreateCSharpScriptManager(
                    ("Market_Def/QFunction-0", "@MagicAttack", (_, player, _, _) =>
                    {
                        hits.Add("attack:" + player.m_sCharName + ":" + player.m_ScriptSlaveDamageSlave?.m_sCharName);
                        if (ReferenceEquals(player.m_ScriptSlaveDamageSlave, attacker))
                        {
                            player.m_nScriptSlaveDamageValue = Math.Max(0, player.m_nScriptSlaveDamageValue - 20);
                        }

                        return true;
                    }),
                    ("Market_Def/QFunction-0", "@MagicStruck", (_, player, _, _) =>
                    {
                        hits.Add("struck:" + player.m_sCharName + ":" + player.m_ScriptSlaveDamageSlave?.m_sCharName);
                        if (ReferenceEquals(player.m_ScriptSlaveDamageSlave, victim))
                        {
                            player.m_nScriptSlaveDamageValue = Math.Max(0, player.m_nScriptSlaveDamageValue - 10);
                        }

                        return true;
                    }));
                M2Share.g_FunctionNPC = CreateFunctionNpc();

                attacker = CreatePlayer("MagicAttackPlayer");
                victim = CreatePlayer("MagicStruckPlayer");

                var damage = victim.GetMagStruckDamage(attacker, 100);

                Assert.Equal(70, damage);
                Assert.Equal(
                    new[]
                    {
                        "attack:MagicAttackPlayer:MagicAttackPlayer",
                        "struck:MagicStruckPlayer:MagicStruckPlayer"
                    },
                    hits);
                Assert.Equal(0, attacker.m_btScriptSlaveDamageContext);
                Assert.Null(attacker.m_ScriptSlaveDamageSlave);
                Assert.Equal(0, victim.m_btScriptSlaveDamageContext);
                Assert.Null(victim.m_ScriptSlaveDamageSlave);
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
    public void PlayerDamageTriggersSkipMissingLabelsAndReentry()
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
                var attacker = CreatePlayer("SkipAttackPlayer");
                var target = CreateBaseObject("SkipTarget");

                M2Share.g_FunctionNPC = CreateFunctionNpc();
                Assert.Equal(100, target.GetHitStruckDamage(attacker, 100));
                Assert.Equal(0, attacker.m_btScriptSlaveDamageContext);
                Assert.Null(attacker.m_ScriptSlaveDamageSlave);

                M2Share.g_FunctionNPC = CreateFunctionNpc(
                    ("@Attack", new[] { ParseAction("ChangeDamageValue 0 - 50") }));
                attacker.m_btScriptSlaveDamageContext = 1;

                Assert.Equal(100, target.GetHitStruckDamage(attacker, 100));
                Assert.Equal(1, attacker.m_btScriptSlaveDamageContext);
                Assert.Null(attacker.m_ScriptSlaveDamageSlave);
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
    public void GamePetStruckDamageRunsBeforeSlaveStruckDamageAndCanChangeDamage()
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
                    ("@GamePetStruckDamage", new[]
                    {
                        ParseAction("MOV S0 <$CURSLAVENAME>"),
                        ParseAction("MOV S1 <$DAMAGEVALUE>"),
                        ParseAction("ChangeDamageValue 0 - 15")
                    }),
                    ("@SlaveStruckDamage", new[]
                    {
                        ParseAction("MOV S2 <$CURSLAVENAME>"),
                        ParseAction("MOV S3 <$DAMAGEVALUE>"),
                        ParseAction("ChangeDamageValue 0 - 5")
                    }),
                    ("@SlaveStruck", new[]
                    {
                        ParseAction("MOV S4 <$DAMAGEVALUE>")
                    }));

                var owner = CreatePlayer("PetOwner");
                var pet = CreateBaseObject("PetAlpha");
                pet.m_Master = owner;
                owner.m_SlaveList.Add(pet);
                var attacker = CreatePlayer("PetAttacker");

                var damage = pet.GetHitStruckDamage(attacker, 100);

                Assert.Equal(80, damage);
                Assert.Equal("PetAlpha", owner.m_sString[0]);
                Assert.Equal("100", owner.m_sString[1]);
                Assert.Equal("PetAlpha", owner.m_sString[2]);
                Assert.Equal("85", owner.m_sString[3]);
                Assert.Equal("80", owner.m_sString[4]);
                Assert.Equal(0, owner.m_btScriptSlaveDamageContext);
                Assert.Null(owner.m_ScriptSlaveDamageHero);
                Assert.Null(owner.m_ScriptSlaveDamageSlave);
                Assert.Null(owner.m_ScriptSlaveDamageTarget);
                Assert.Equal(0, owner.m_nScriptSlaveDamageValue);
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
            MaxMP = 100
        };
        player.m_WAbil = new TAbility
        {
            Level = 50,
            HP = 100,
            MP = 100,
            MaxHP = 100,
            MaxMP = 100
        };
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
        player.m_MsgList = new List<SendMessage>();
        player.m_SlaveList = new List<TBaseObject>();
        player.m_LimitedHeroSnapshots = new List<TLimitedHeroData>();
        return player;
    }

    private static TPlayObject AttachHero(TPlayObject owner, string heroName)
    {
        var hero = CreatePlayer(heroName);
        hero.m_Master = owner;
        owner.m_SlaveList.Add(hero);
        return hero;
    }

    private static TBaseObject CreateBaseObject(string name)
    {
        var baseObject = (TBaseObject)RuntimeHelpers.GetUninitializedObject(typeof(TBaseObject));
        baseObject.m_sCharName = name;
        baseObject.m_btRaceServer = Grobal2.RC_MONSTER;
        baseObject.m_boDeath = false;
        baseObject.m_boGhost = false;
        baseObject.m_Abil = new TAbility
        {
            HP = 100,
            MaxHP = 100
        };
        baseObject.m_WAbil = new TAbility
        {
            HP = 100,
            MaxHP = 100
        };
        baseObject.m_AddAbil = new TAddAbility();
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
