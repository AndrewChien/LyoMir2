using System.Reflection;
using System.Collections;
using System.Runtime.CompilerServices;
using GameSvr.Configs;
using GameSvr.Scripting;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class KillMonsterTriggerCompatibilityTests
{
    private static readonly object GlobalStateLock = new();

    private static readonly MethodInfo QuestActionParser =
        typeof(ScriptSystem).GetMethod(
            "LoadScriptFile_QuestAction",
            BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("TXT action parser was not found.");

    private static readonly MethodInfo RunPlayerKillMonsterFunctionLabels =
        typeof(TBaseObject).GetMethod(
            "RunPlayerKillMonsterFunctionLabels",
            BindingFlags.Static | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("kill monster function label helper was not found.");

    private static readonly MethodInfo TryRunAttachedHeroKillMonsterFunction =
        typeof(TBaseObject).GetMethod(
            "TryRunAttachedHeroKillMonsterFunction",
            BindingFlags.Static | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("hero kill monster function label helper was not found.");

    private static readonly MethodInfo RunGroupKillMonsterFunctionLabel =
        typeof(TBaseObject).GetMethod(
            "RunGroupKillMonsterFunctionLabel",
            BindingFlags.Static | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("group kill monster function label helper was not found.");

    private static readonly MethodInfo TriggerKillSlaveScript =
        typeof(TBaseObject).GetMethod(
            "TriggerKillSlaveScript",
            BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("kill slave function label helper was not found.");

    private static readonly MethodInfo TriggerOwnedSlaveDieScript =
        typeof(TBaseObject).GetMethod(
            "TriggerOwnedSlaveDieScript",
            BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("owned slave die function label helper was not found.");

    private static readonly FieldInfo ScriptLabelListField =
        typeof(TPlayObject).GetField("m_CanJmpScriptLableList", BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("TPlayObject script label list field was not found.");

    [Fact]
    public void PlayerKillMonsterRunsLegacyAndFourEngineQFunctionLabels()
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
                var player = CreateScriptPlayer("KillMonsterTriggerPlayer");
                var functionNpc = CreateFunctionNpc(
                    ("@PlayKillMob", new[] { ParseAction("MOV N1 1").Info }),
                    ("@KillMon", new[] { ParseAction("MOV N2 1").Info }),
                    ("@OnKillMob", new[] { ParseAction("MOV N3 1").Info }));
                M2Share.g_FunctionNPC = functionNpc;

                RunPlayerKillMonsterFunctionLabels.Invoke(null, new object[] { player });

                Assert.Equal("1", functionNpc.GetLineVariableText(player, "<$STR(N1)>"));
                Assert.Equal("1", functionNpc.GetLineVariableText(player, "<$STR(N2)>"));
                Assert.Equal("1", functionNpc.GetLineVariableText(player, "<$STR(N3)>"));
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
    public void PlayerKillMonsterRunsCSharpQFunctionAliasPagesWhenRegistered()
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
                    ("Market_Def/QFunction-0", "@PlayKillMob", (_, _, _, _) =>
                    {
                        hits.Add("@PlayKillMob");
                        return true;
                    }),
                    ("Market_Def/QFunction-0", "@KillMon", (_, _, _, _) =>
                    {
                        hits.Add("@KillMon");
                        return true;
                    }),
                    ("Market_Def/QFunction-0", "@OnKillMob", (_, _, _, _) =>
                    {
                        hits.Add("@OnKillMob");
                        return true;
                    }));
                M2Share.g_FunctionNPC = CreateFunctionNpc();
                Assert.True(ScriptModePolicy.ShouldRunCSharp());
                Assert.True(M2Share.CSharpScriptManager.Enabled);
                Assert.True(M2Share.CSharpScriptManager.HasRegisteredKey("NPCs/Market_Def/QFunction-0/[@PlayKillMob]"));
                Assert.Equal("Market_Def/QFunction-0", GetCSharpNpcFileName(M2Share.g_FunctionNPC));

                RunPlayerKillMonsterFunctionLabels.Invoke(null, new object[] { CreateScriptPlayer("CSharpKillMonsterTriggerPlayer") });

                Assert.Equal(new[] { "@PlayKillMob", "@KillMon", "@OnKillMob" }, hits);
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
    public void AttachedHeroKillMonsterRunsHeroQFunctionOnOwnerWithHeroVariables()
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
                var owner = CreateScriptPlayer("HeroKillMonsterOwner");
                var hero = CreateAttachedHero(owner, "HeroKillMonsterHero");
                var monster = CreateMonster("HeroKillMonsterBoar", 21, 34);
                var functionNpc = CreateFunctionNpc(
                    ("@HeroKillMon", new[]
                    {
                        ParseAction("MOV N4 1").Info,
                        ParseAction("MOV S4 <$H.KILLMONNAME>").Info
                    }));
                M2Share.g_FunctionNPC = functionNpc;

                var handled = (bool)TryRunAttachedHeroKillMonsterFunction.Invoke(null, new object[] { hero, monster })!;

                Assert.True(handled);
                Assert.Equal("HeroKillMonsterBoar", hero.LastKillMonName);
                Assert.Equal(21, hero.LastKillMonX);
                Assert.Equal(34, hero.LastKillMonY);
                Assert.Equal(string.Empty, owner.LastKillMonName);
                Assert.Equal("1", functionNpc.GetLineVariableText(owner, "<$STR(N4)>"));
                Assert.Equal("HeroKillMonsterBoar", functionNpc.GetLineVariableText(owner, "<$STR(S4)>"));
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
    public void AttachedHeroKillMonsterRunsCSharpHeroQFunctionPageWhenRegistered()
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
                    ("Market_Def/QFunction-0", "@HeroKillMon", (_, player, _, _) =>
                    {
                        hits.Add(player.m_sCharName);
                        return true;
                    }));
                M2Share.g_FunctionNPC = CreateFunctionNpc();
                var owner = CreateScriptPlayer("CSharpHeroKillOwner");
                var hero = CreateAttachedHero(owner, "CSharpHeroKillHero");
                var monster = CreateMonster("CSharpHeroKillBoar", 45, 67);

                Assert.True(M2Share.CSharpScriptManager.HasRegisteredKey("NPCs/Market_Def/QFunction-0/[@HeroKillMon]"));

                var handled = (bool)TryRunAttachedHeroKillMonsterFunction.Invoke(null, new object[] { hero, monster })!;

                Assert.True(handled);
                Assert.Equal(new[] { "CSharpHeroKillOwner" }, hits);
                Assert.Equal("CSharpHeroKillBoar", hero.LastKillMonName);
                Assert.Equal(45, hero.LastKillMonX);
                Assert.Equal(67, hero.LastKillMonY);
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
    public void GroupKillMonsterRunsQFunctionForNearbyGroupMembersWithKillContext()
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
                var envir = CreateTestEnvironment("GroupKillMonsterMap");
                var leader = CreateScriptPlayer("GroupKillMonsterLeader");
                var killer = CreateScriptPlayer("GroupKillMonsterKiller");
                var distantMember = CreateScriptPlayer("GroupKillMonsterDistant");
                PlacePlayer(leader, envir, 10, 10);
                PlacePlayer(killer, envir, 12, 11);
                PlacePlayer(distantMember, envir, 40, 40);
                ArrangeGroup(leader, killer, distantMember);
                var monster = CreateMonster("GroupKillMonsterBoar", 13, 14);
                monster.m_PEnvir = envir;
                var functionNpc = CreateFunctionNpc(
                    ("@GroupKillMon", new[]
                    {
                        ParseAction("MOV N5 1").Info,
                        ParseAction("MOV S5 <$KILLMONNAME>").Info
                    }));
                M2Share.g_FunctionNPC = functionNpc;

                var triggeredCount = (int)RunGroupKillMonsterFunctionLabel.Invoke(null, new object[] { killer, monster })!;

                Assert.Equal(2, triggeredCount);
                Assert.Equal("1", functionNpc.GetLineVariableText(leader, "<$STR(N5)>"));
                Assert.Equal("1", functionNpc.GetLineVariableText(killer, "<$STR(N5)>"));
                Assert.Equal("GroupKillMonsterBoar", functionNpc.GetLineVariableText(leader, "<$STR(S5)>"));
                Assert.Equal("GroupKillMonsterBoar", functionNpc.GetLineVariableText(killer, "<$STR(S5)>"));
                Assert.Equal("GroupKillMonsterBoar", leader.LastKillMonName);
                Assert.Equal("GroupKillMonsterBoar", killer.LastKillMonName);
                Assert.Equal(string.Empty, distantMember.LastKillMonName);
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
    public void GroupKillMonsterSkipsWhenQFunctionLabelIsMissing()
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
                var envir = CreateTestEnvironment("GroupKillMissingLabelMap");
                var leader = CreateScriptPlayer("GroupKillMissingLabelLeader");
                var killer = CreateScriptPlayer("GroupKillMissingLabelKiller");
                PlacePlayer(leader, envir, 10, 10);
                PlacePlayer(killer, envir, 11, 11);
                ArrangeGroup(leader, killer);
                var monster = CreateMonster("GroupKillMissingLabelBoar", 11, 12);
                M2Share.g_FunctionNPC = CreateFunctionNpc();

                var triggeredCount = (int)RunGroupKillMonsterFunctionLabel.Invoke(null, new object[] { killer, monster })!;

                Assert.Equal(0, triggeredCount);
                Assert.Equal(string.Empty, leader.LastKillMonName);
                Assert.Equal(string.Empty, killer.LastKillMonName);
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
    public void GroupKillMonsterRunsCSharpQFunctionPageWhenRegistered()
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
                    ("Market_Def/QFunction-0", "@GroupKillMon", (_, player, _, _) =>
                    {
                        hits.Add(player.m_sCharName);
                        return true;
                    }));
                M2Share.g_FunctionNPC = CreateFunctionNpc();
                var envir = CreateTestEnvironment("CSharpGroupKillMap");
                var leader = CreateScriptPlayer("CSharpGroupKillLeader");
                var killer = CreateScriptPlayer("CSharpGroupKillKiller");
                PlacePlayer(leader, envir, 20, 20);
                PlacePlayer(killer, envir, 21, 21);
                ArrangeGroup(leader, killer);
                var monster = CreateMonster("CSharpGroupKillBoar", 22, 23);

                Assert.True(M2Share.CSharpScriptManager.HasRegisteredKey("NPCs/Market_Def/QFunction-0/[@GroupKillMon]"));

                var triggeredCount = (int)RunGroupKillMonsterFunctionLabel.Invoke(null, new object[] { killer, monster })!;

                Assert.Equal(2, triggeredCount);
                Assert.Equal(new[] { "CSharpGroupKillLeader", "CSharpGroupKillKiller" }, hits);
                Assert.Equal("CSharpGroupKillBoar", leader.LastKillMonName);
                Assert.Equal("CSharpGroupKillBoar", killer.LastKillMonName);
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
    public void KillSlaveRunsQFunctionLabelsWithDiedSlaveNameContext()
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
                var owner = CreateScriptPlayer("KillSlaveOwner");
                var killer = CreateScriptPlayer("KillSlaveKiller");
                var slave = CreateMonster("KillSlaveMoonSpirit", 1, 2);
                slave.m_Master = owner;
                slave.m_ExpHitter = killer;
                slave.m_PEnvir = CreateTestEnvironment("KillSlaveMap");
                slave.m_PEnvir.Flag.boKILLFUNC = true;
                slave.m_PEnvir.Flag.nKILLFUNCNO = 3;
                var functionNpc = CreateFunctionNpc(
                    ("@KillSlave", new[]
                    {
                        ParseAction("MOV N6 1").Info,
                        ParseAction("MOV S6 <$DIESLAVENAME>").Info
                    }),
                    ("@KillSlave3", new[] { ParseAction("MOV N7 1").Info }));
                M2Share.g_FunctionNPC = functionNpc;

                var triggeredCount = (int)TriggerKillSlaveScript.Invoke(slave, Array.Empty<object>())!;

                Assert.Equal(2, triggeredCount);
                Assert.Equal("KillSlaveMoonSpirit", killer.LastKillSlaveName);
                Assert.Equal("1", functionNpc.GetLineVariableText(killer, "<$STR(N6)>"));
                Assert.Equal("1", functionNpc.GetLineVariableText(killer, "<$STR(N7)>"));
                Assert.Equal("KillSlaveMoonSpirit", functionNpc.GetLineVariableText(killer, "<$STR(S6)>"));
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
    public void KillSlaveRunsCSharpQFunctionPageWhenRegistered()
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
                    ("Market_Def/QFunction-0", "@KillSlave", (_, player, _, _) =>
                    {
                        hits.Add(player.m_sCharName + ":" + player.LastKillSlaveName);
                        return true;
                    }));
                M2Share.g_FunctionNPC = CreateFunctionNpc();
                var owner = CreateScriptPlayer("CSharpKillSlaveOwner");
                var killer = CreateScriptPlayer("CSharpKillSlaveKiller");
                var slave = CreateMonster("CSharpKillSlaveMoonSpirit", 3, 4);
                slave.m_Master = owner;
                slave.m_ExpHitter = killer;

                Assert.True(M2Share.CSharpScriptManager.HasRegisteredKey("NPCs/Market_Def/QFunction-0/[@KillSlave]"));

                var triggeredCount = (int)TriggerKillSlaveScript.Invoke(slave, Array.Empty<object>())!;

                Assert.Equal(1, triggeredCount);
                Assert.Equal(new[] { "CSharpKillSlaveKiller:CSharpKillSlaveMoonSpirit" }, hits);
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
    public void KillSlaveRecordsNameButSkipsMissingQFunctionLabels()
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
                M2Share.g_FunctionNPC = CreateFunctionNpc();
                var owner = CreateScriptPlayer("MissingKillSlaveOwner");
                var killer = CreateScriptPlayer("MissingKillSlaveKiller");
                var slave = CreateMonster("MissingKillSlaveMoonSpirit", 5, 6);
                slave.m_Master = owner;
                slave.m_ExpHitter = killer;
                slave.m_PEnvir = CreateTestEnvironment("MissingKillSlaveMap");
                slave.m_PEnvir.Flag.boKILLFUNC = true;
                slave.m_PEnvir.Flag.nKILLFUNCNO = 9;

                var triggeredCount = (int)TriggerKillSlaveScript.Invoke(slave, Array.Empty<object>())!;

                Assert.Equal(0, triggeredCount);
                Assert.Equal("MissingKillSlaveMoonSpirit", killer.LastKillSlaveName);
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
    public void KillSlaveDoesNotRunWhenOwnerKillsOwnSlave()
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
                    ("@KillSlave", new[] { ParseAction("MOV N8 1").Info }));
                var owner = CreateScriptPlayer("OwnKillSlaveOwner");
                var slave = CreateMonster("OwnKillSlaveMoonSpirit", 7, 8);
                slave.m_Master = owner;
                slave.m_ExpHitter = owner;

                var triggeredCount = (int)TriggerKillSlaveScript.Invoke(slave, Array.Empty<object>())!;

                Assert.Equal(0, triggeredCount);
                Assert.Null(owner.LastKillSlaveName);
                Assert.Equal("0", M2Share.g_FunctionNPC.GetLineVariableText(owner, "<$STR(N8)>"));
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
    public void OnSlaveDieRunsOnOwnerWithDiedSlaveNameContext()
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
                var owner = CreateScriptPlayer("OnSlaveDieOwner");
                var slave = CreateMonster("OnSlaveDieMoonSpirit", 11, 12);
                slave.m_Master = owner;
                var functionNpc = CreateFunctionNpc(
                    ("@OnSlaveDie", new[]
                    {
                        ParseAction("MOV N9 1").Info,
                        ParseAction("MOV S9 <$DIESLAVENAME>").Info
                    }),
                    ("@OnCloneDie", new[] { ParseAction("MOV N10 1").Info }));
                M2Share.g_FunctionNPC = functionNpc;

                var triggeredCount = (int)TriggerOwnedSlaveDieScript.Invoke(slave, Array.Empty<object>())!;

                Assert.Equal(1, triggeredCount);
                Assert.Equal("OnSlaveDieMoonSpirit", owner.LastKillSlaveName);
                Assert.Equal("1", functionNpc.GetLineVariableText(owner, "<$STR(N9)>"));
                Assert.Equal("0", functionNpc.GetLineVariableText(owner, "<$STR(N10)>"));
                Assert.Equal("OnSlaveDieMoonSpirit", functionNpc.GetLineVariableText(owner, "<$STR(S9)>"));
                Assert.Equal(0, owner.m_nScriptSlaveDieTriggerDepth);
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
    public void OnCloneDieRunsOnOwnerForPlayCloneDeath()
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
                var owner = CreateScriptPlayer("OnCloneDieOwner");
                var clone = CreatePlayClone("OnCloneDieShadow", owner);
                var functionNpc = CreateFunctionNpc(
                    ("@OnSlaveDie", new[] { ParseAction("MOV N11 1").Info }),
                    ("@OnCloneDie", new[]
                    {
                        ParseAction("MOV N12 1").Info,
                        ParseAction("MOV S12 <$DIESLAVENAME>").Info
                    }));
                M2Share.g_FunctionNPC = functionNpc;

                var triggeredCount = (int)TriggerOwnedSlaveDieScript.Invoke(clone, Array.Empty<object>())!;

                Assert.Equal(1, triggeredCount);
                Assert.Equal("OnCloneDieShadow", owner.LastKillSlaveName);
                Assert.Equal("0", functionNpc.GetLineVariableText(owner, "<$STR(N11)>"));
                Assert.Equal("1", functionNpc.GetLineVariableText(owner, "<$STR(N12)>"));
                Assert.Equal("OnCloneDieShadow", functionNpc.GetLineVariableText(owner, "<$STR(S12)>"));
                Assert.Equal(0, owner.m_nScriptSlaveDieTriggerDepth);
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
    public void OnSlaveDieRecordsNameButSkipsMissingLabelsAndRecursion()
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
                M2Share.g_FunctionNPC = CreateFunctionNpc();
                var owner = CreateScriptPlayer("MissingOnSlaveDieOwner");
                var slave = CreateMonster("MissingOnSlaveDiePet", 13, 14);
                slave.m_Master = owner;

                var triggeredCount = (int)TriggerOwnedSlaveDieScript.Invoke(slave, Array.Empty<object>())!;

                Assert.Equal(0, triggeredCount);
                Assert.Equal("MissingOnSlaveDiePet", owner.LastKillSlaveName);

                M2Share.g_FunctionNPC = CreateFunctionNpc(
                    ("@OnSlaveDie", new[] { ParseAction("MOV N13 1").Info }));
                owner.m_nScriptSlaveDieTriggerDepth = 1;

                triggeredCount = (int)TriggerOwnedSlaveDieScript.Invoke(slave, Array.Empty<object>())!;

                Assert.Equal(0, triggeredCount);
                Assert.Equal("0", M2Share.g_FunctionNPC.GetLineVariableText(owner, "<$STR(N13)>"));
                Assert.Equal(1, owner.m_nScriptSlaveDieTriggerDepth);
            }
            finally
            {
                M2Share.CSharpScriptManager = previousScriptManager;
                M2Share.g_Config = previousConfig;
                M2Share.g_FunctionNPC = previousFunctionNpc;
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
        player.LastKillMonName = string.Empty;
        player.LastKillMonX = 0;
        player.LastKillMonY = 0;
        player.m_DynamicVarList = new Dictionary<string, TDynamicVar>(StringComparer.OrdinalIgnoreCase);
        player.m_ScriptListVars = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        player.m_ScriptDictVars = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        ScriptLabelListField.SetValue(player, new Hashtable(StringComparer.OrdinalIgnoreCase));
        return player;
    }

    private static TPlayObject CreateAttachedHero(TPlayObject owner, string name)
    {
        var hero = CreateScriptPlayer(name);
        hero.m_Master = owner;
        owner.m_SlaveList = new List<TBaseObject> { hero };
        return hero;
    }

    private static TBaseObject CreateMonster(string name, int x, int y)
    {
        var monster = (TBaseObject)RuntimeHelpers.GetUninitializedObject(typeof(TBaseObject));
        monster.m_sCharName = name;
        monster.m_btRaceServer = Grobal2.RC_ANIMAL;
        monster.m_nCurrX = (short)x;
        monster.m_nCurrY = (short)y;
        return monster;
    }

    private static TPlayCloneObject CreatePlayClone(string name, TPlayObject owner)
    {
        var clone = (TPlayCloneObject)RuntimeHelpers.GetUninitializedObject(typeof(TPlayCloneObject));
        clone.m_sCharName = name;
        clone.m_btRaceServer = Grobal2.RC_PLAYCLONE;
        clone.m_Master = owner;
        clone.m_nCurrX = 15;
        clone.m_nCurrY = 16;
        return clone;
    }

    private static Envirnoment CreateTestEnvironment(string mapName)
    {
        return new Envirnoment
        {
            sMapName = mapName,
            m_sMapFileName = mapName
        };
    }

    private static void PlacePlayer(TPlayObject player, Envirnoment envir, int x, int y)
    {
        player.m_PEnvir = envir;
        player.m_sMapName = envir.sMapName;
        player.m_nCurrX = (short)x;
        player.m_nCurrY = (short)y;
    }

    private static void ArrangeGroup(TPlayObject leader, params TPlayObject[] members)
    {
        var groupMembers = new List<TPlayObject> { leader };
        groupMembers.AddRange(members);
        leader.m_GroupMembers = groupMembers;
        for (var i = 0; i < groupMembers.Count; i++)
        {
            groupMembers[i].m_GroupOwner = leader;
        }
    }

    private static string GetCSharpNpcFileName(Merchant npc)
    {
        var method = typeof(Merchant).GetMethod(
            "GetCSharpNpcFileName",
            BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Merchant C# NPC file name resolver was not found.");
        return (string)method.Invoke(npc, Array.Empty<object>())!;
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
