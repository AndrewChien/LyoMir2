using System.Text;
using GameSvr.Scripting;
using SystemModule;
using Xunit;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class DeferredScriptEventTests
{
    [Fact]
    public void CriticalEvents_DefaultAndExplicitModesRemainSynchronousInCallOrder()
    {
        var previousConfig = M2Share.g_Config;
        ScriptManager? manager = null;
        try
        {
            M2Share.g_Config = CreateConfig();
            ScriptExecutionBudget.ResetForTests();

            var order = new List<string>();
            var defaultDefinition = new ScriptEventDefinition("Events/DefaultCritical");
            Assert.Equal(ScriptEventDispatchMode.CriticalSynchronous, defaultDefinition.DispatchMode);

            var registry = new ScriptRegistry();
            registry.RegisterEvent(defaultDefinition
                .AsCriticalSynchronous()
                .On("@main", (_, _, _, _) =>
                {
                    order.Add("handler");
                    return ScriptHookResult.Continue;
                }));
            manager = CreateManager(registry);
            var player = new TPlayObject { m_nSessionID = 41 };

            order.Add("before");
            Assert.Equal(ScriptHookResult.Continue, manager.TryHandleScriptEvent(player, "Events/DefaultCritical"));
            order.Add("after");

            Assert.Equal(new[] { "before", "handler", "after" }, order);
            var queue = manager.GetDeferredScriptEventQueueSnapshot();
            Assert.Equal(0, queue.Pending);
            Assert.Equal(0, queue.Enqueued);
            Assert.Equal(0, ScriptExecutionBudget.Snapshot().CurrentEventQueueDepth);
        }
        finally
        {
            manager?.Dispose();
            ScriptExecutionBudget.ResetForTests();
            M2Share.g_Config = previousConfig;
        }
    }

    [Fact]
    public void DeferredEvents_EnqueueAndDrainInGlobalFifoBatches()
    {
        var previousConfig = M2Share.g_Config;
        ScriptManager? manager = null;
        try
        {
            M2Share.g_Config = CreateConfig(eventQueueCapacity: 8, maxDeferredPerWorldTick: 2);
            ScriptExecutionBudget.ResetForTests();

            var order = new List<int>();
            var registry = new ScriptRegistry();
            registry.RegisterEvent(new ScriptEventDefinition("Events/Fifo")
                .AsDeferred()
                .On("@one", (_, _, _, _) => Record(order, 1))
                .On("@two", (_, _, _, _) => Record(order, 2))
                .On("@three", (_, _, _, _) => Record(order, 3)));
            manager = CreateManager(registry);
            var player = new TPlayObject { m_nSessionID = 42 };

            Assert.Equal(ScriptHookResult.Handled, manager.TryHandleScriptEvent(player, "Events/Fifo", "@one"));
            Assert.Equal(ScriptHookResult.Handled, manager.TryHandleScriptEvent(player, "Events/Fifo", "@two"));
            Assert.Equal(ScriptHookResult.Handled, manager.TryHandleScriptEvent(player, "Events/Fifo", "@three"));
            Assert.Empty(order);
            Assert.Equal(3, manager.GetDeferredScriptEventQueueSnapshot().Pending);
            Assert.Equal(3, ScriptExecutionBudget.Snapshot().CurrentEventQueueDepth);

            using (ScriptExecutionBudget.EnterWorldTick())
            {
                Assert.Equal(2, manager.DrainDeferredScriptEvents(2));
                Assert.Equal(0, manager.DrainDeferredScriptEvents(2));
            }

            Assert.Equal(new[] { 1, 2 }, order);
            Assert.Equal(1, manager.GetDeferredScriptEventQueueSnapshot().Pending);
            Assert.Equal(1, ScriptExecutionBudget.Snapshot().CurrentEventQueueDepth);

            using (ScriptExecutionBudget.EnterWorldTick())
            {
                Assert.Equal(1, manager.DrainDeferredScriptEvents(2));
            }

            Assert.Equal(new[] { 1, 2, 3 }, order);
            var queue = manager.GetDeferredScriptEventQueueSnapshot();
            Assert.Equal(0, queue.Pending);
            Assert.Equal(3, queue.Enqueued);
            Assert.Equal(3, queue.Executed);
            Assert.Equal(3, queue.HighWatermark);
            Assert.Equal(0, ScriptExecutionBudget.Snapshot().CurrentEventQueueDepth);
        }
        finally
        {
            manager?.Dispose();
            ScriptExecutionBudget.ResetForTests();
            M2Share.g_Config = previousConfig;
        }
    }

    [Fact]
    public void DeferredQueue_RejectsAtHardCapacityAndStopReleasesOwnedSlots()
    {
        var previousConfig = M2Share.g_Config;
        ScriptManager? manager = null;
        try
        {
            M2Share.g_Config = CreateConfig(eventQueueCapacity: 2);
            ScriptExecutionBudget.ResetForTests();

            var registry = new ScriptRegistry();
            registry.RegisterEvent(new ScriptEventDefinition("Events/Capacity")
                .AsDeferred()
                .On("@main", (_, _, _, _) => ScriptHookResult.Continue));
            manager = CreateManager(registry);
            var player = new TPlayObject { m_nSessionID = 43 };

            Assert.Equal(ScriptHookResult.Handled, manager.TryHandleScriptEvent(player, "Events/Capacity"));
            Assert.Equal(ScriptHookResult.Handled, manager.TryHandleScriptEvent(player, "Events/Capacity"));
            Assert.Equal(ScriptHookResult.Handled, manager.TryHandleScriptEvent(player, "Events/Capacity"));

            var queue = manager.GetDeferredScriptEventQueueSnapshot();
            Assert.Equal(2, queue.Pending);
            Assert.Equal(2, queue.Enqueued);
            Assert.Equal(1, queue.Rejected);
            Assert.Equal(2, ScriptExecutionBudget.Snapshot().CurrentEventQueueDepth);
            Assert.Equal(1, ScriptExecutionBudget.Snapshot().EventQueueCapacityRejected);

            manager.Stop();

            queue = manager.GetDeferredScriptEventQueueSnapshot();
            Assert.Equal(0, queue.Pending);
            Assert.Equal(2, queue.DroppedOnStop);
            Assert.Equal(0, ScriptExecutionBudget.Snapshot().CurrentEventQueueDepth);
        }
        finally
        {
            manager?.Dispose();
            ScriptExecutionBudget.ResetForTests();
            M2Share.g_Config = previousConfig;
        }
    }

    [Fact]
    public void DeferredDrain_DropsStaleSessionsAndMissingHandlersWithinTheBatchLimit()
    {
        var previousConfig = M2Share.g_Config;
        ScriptManager? manager = null;
        try
        {
            M2Share.g_Config = CreateConfig();
            ScriptExecutionBudget.ResetForTests();

            var calls = 0;
            var registry = new ScriptRegistry();
            registry.RegisterEvent(new ScriptEventDefinition("Events/Drop")
                .AsDeferred()
                .On("@main", (_, _, _, _) =>
                {
                    calls++;
                    return ScriptHookResult.Continue;
                }));
            manager = CreateManager(registry);
            var stalePlayer = new TPlayObject { m_nSessionID = 51 };
            var missingPlayer = new TPlayObject { m_nSessionID = 52 };

            manager.TryHandleScriptEvent(stalePlayer, "Events/Drop");
            manager.TryHandleScriptEvent(missingPlayer, "Events/Drop");
            stalePlayer.m_nSessionID = 53;
            manager.ReplaceRegistryForValidation(new ScriptRegistry());

            using (ScriptExecutionBudget.EnterWorldTick())
            {
                Assert.Equal(2, manager.DrainDeferredScriptEvents(2));
            }

            Assert.Equal(0, calls);
            var queue = manager.GetDeferredScriptEventQueueSnapshot();
            Assert.Equal(0, queue.Pending);
            Assert.Equal(1, queue.DroppedStalePlayer);
            Assert.Equal(1, queue.DroppedMissingHandler);
            Assert.Equal(0, ScriptExecutionBudget.Snapshot().CurrentEventQueueDepth);
        }
        finally
        {
            manager?.Dispose();
            ScriptExecutionBudget.ResetForTests();
            M2Share.g_Config = previousConfig;
        }
    }

    [Fact]
    public void DeferredDrain_ResolvesCurrentRegistryInsteadOfRetainingOldHandler()
    {
        var previousConfig = M2Share.g_Config;
        ScriptManager? manager = null;
        try
        {
            M2Share.g_Config = CreateConfig();
            ScriptExecutionBudget.ResetForTests();

            var oldCalls = 0;
            var newCalls = 0;
            var oldRegistry = new ScriptRegistry();
            oldRegistry.RegisterEvent(new ScriptEventDefinition("Events/Reload")
                .AsDeferred()
                .On("@main", (_, _, _, _) =>
                {
                    oldCalls++;
                    return ScriptHookResult.Continue;
                }));
            manager = CreateManager(oldRegistry);
            var player = new TPlayObject { m_nSessionID = 61 };
            manager.TryHandleScriptEvent(player, "Events/Reload");

            var newRegistry = new ScriptRegistry();
            newRegistry.RegisterEvent(new ScriptEventDefinition("Events/Reload")
                .AsCriticalSynchronous()
                .On("@main", (_, _, _, _) =>
                {
                    newCalls++;
                    return ScriptHookResult.Continue;
                }));
            manager.ReplaceRegistryForValidation(newRegistry);

            using (ScriptExecutionBudget.EnterWorldTick())
            {
                Assert.Equal(1, manager.DrainDeferredScriptEvents(1));
            }

            Assert.Equal(0, oldCalls);
            Assert.Equal(1, newCalls);
            Assert.Equal(1, manager.GetDeferredScriptEventQueueSnapshot().Executed);
        }
        finally
        {
            manager?.Dispose();
            ScriptExecutionBudget.ResetForTests();
            M2Share.g_Config = previousConfig;
        }
    }

    [Fact]
    public void ExhaustedTickBudget_RequeuesFrontItemForTheNextWorldTick()
    {
        var previousConfig = M2Share.g_Config;
        ScriptManager? manager = null;
        try
        {
            M2Share.g_Config = CreateConfig(maxWorldTickMilliseconds: 1);
            ScriptExecutionBudget.ResetForTests();

            var calls = 0;
            var registry = new ScriptRegistry();
            registry.RegisterEvent(new ScriptEventDefinition("Events/Time")
                .AsDeferred()
                .On("@main", (_, _, _, _) =>
                {
                    calls++;
                    return ScriptHookResult.Continue;
                }));
            manager = CreateManager(registry);
            var player = new TPlayObject { m_nSessionID = 71 };
            manager.TryHandleScriptEvent(player, "Events/Time");

            using (ScriptExecutionBudget.EnterWorldTick())
            {
                Assert.True(ScriptExecutionBudget.TryEnterInvocation("consume-tick", out var scope));
                using (scope)
                {
                    Thread.Sleep(15);
                }

                Assert.Equal(0, manager.DrainDeferredScriptEvents(1));
            }

            Assert.Equal(0, calls);
            Assert.Equal(1, manager.GetDeferredScriptEventQueueSnapshot().Pending);
            Assert.Equal(1, ScriptExecutionBudget.Snapshot().CurrentEventQueueDepth);

            using (ScriptExecutionBudget.EnterWorldTick())
            {
                Assert.Equal(1, manager.DrainDeferredScriptEvents(1));
            }

            Assert.Equal(1, calls);
            Assert.Equal(0, manager.GetDeferredScriptEventQueueSnapshot().Pending);
            Assert.Equal(0, ScriptExecutionBudget.Snapshot().CurrentEventQueueDepth);
        }
        finally
        {
            manager?.Dispose();
            ScriptExecutionBudget.ResetForTests();
            M2Share.g_Config = previousConfig;
        }
    }

    [Fact]
    public void DisabledDeferredFlag_RestoresImmediateLegacyExecution()
    {
        var previousConfig = M2Share.g_Config;
        ScriptManager? manager = null;
        try
        {
            M2Share.g_Config = CreateConfig(deferredEnabled: false);
            ScriptExecutionBudget.ResetForTests();

            var calls = 0;
            var registry = new ScriptRegistry();
            registry.RegisterEvent(new ScriptEventDefinition("Events/Rollback")
                .AsDeferred()
                .On("@main", (_, _, _, _) =>
                {
                    calls++;
                    return ScriptHookResult.Continue;
                }));
            manager = CreateManager(registry);
            var player = new TPlayObject { m_nSessionID = 81 };

            Assert.Equal(ScriptHookResult.Continue, manager.TryHandleScriptEvent(player, "Events/Rollback"));
            Assert.Equal(1, calls);
            Assert.Equal(0, manager.GetDeferredScriptEventQueueSnapshot().Pending);
            Assert.Equal(0, manager.GetDeferredScriptEventQueueSnapshot().Enqueued);
            Assert.Equal(0, ScriptExecutionBudget.Snapshot().CurrentEventQueueDepth);
        }
        finally
        {
            manager?.Dispose();
            ScriptExecutionBudget.ResetForTests();
            M2Share.g_Config = previousConfig;
        }
    }

    [Fact]
    public void DisabledExecutionBudgetAlsoFallsBackToImmediateDispatchInsteadOfAnUnboundedQueue()
    {
        var previousConfig = M2Share.g_Config;
        ScriptManager? manager = null;
        try
        {
            var config = CreateConfig();
            config.ScriptsExecutionBudgetEnabled = false;
            M2Share.g_Config = config;
            ScriptExecutionBudget.ResetForTests();

            var calls = 0;
            var registry = new ScriptRegistry();
            registry.RegisterEvent(new ScriptEventDefinition("Events/BudgetRollback")
                .AsDeferred()
                .On("@main", (_, _, _, _) =>
                {
                    calls++;
                    return ScriptHookResult.Continue;
                }));
            manager = CreateManager(registry);
            var player = new TPlayObject { m_nSessionID = 82 };

            Assert.Equal(ScriptHookResult.Continue, manager.TryHandleScriptEvent(player, "Events/BudgetRollback"));
            Assert.Equal(1, calls);
            Assert.Equal(0, manager.GetDeferredScriptEventQueueSnapshot().Pending);
            Assert.Equal(0, manager.GetDeferredScriptEventQueueSnapshot().Enqueued);
        }
        finally
        {
            manager?.Dispose();
            ScriptExecutionBudget.ResetForTests();
            M2Share.g_Config = previousConfig;
        }
    }
    [Fact]
    public void ProductionSource_WiresDeferredClassificationQueueDrainAndRollbackConfig()
    {
        var root = FindRepositoryRoot();
        var definitionSource = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Scripting", "ScriptEventDefinition.cs"), Encoding.UTF8);
        var managerSource = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Scripting", "ScriptManager.cs"), Encoding.UTF8);
        var userEngineSource = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "UsrSystem", "UsrEngn.cs"), Encoding.UTF8);
        var configSource = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Configs", "GameSvrConfig.cs"), Encoding.UTF8);
        var serverConfigSource = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Configs", "ServerConfig.cs"), Encoding.UTF8);
        var runtimeEvents = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "CSharpScripts", "Events", "LegacyEventDefinitions.cs"), Encoding.UTF8);
        var dataAssetEvents = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "DataAssets", "Envir", "CSharpScripts", "Events", "LegacyEventDefinitions.cs"), Encoding.UTF8);

        Assert.Contains("ScriptEventDispatchMode.CriticalSynchronous", definitionSource, StringComparison.Ordinal);
        Assert.Contains("ScriptEventDispatchMode.Deferred", definitionSource, StringComparison.Ordinal);
        Assert.Contains("LinkedList<DeferredScriptEvent>", managerSource, StringComparison.Ordinal);
        Assert.Contains("DrainDeferredScriptEvents", managerSource, StringComparison.Ordinal);
        Assert.Contains("pending.EventQueueScope.Dispose()", managerSource, StringComparison.Ordinal);
        Assert.DoesNotContain("ScriptEventHandler Handler", managerSource, StringComparison.Ordinal);
        Assert.Contains("DrainDeferredScriptEvents", userEngineSource, StringComparison.Ordinal);
        Assert.Contains("ScriptsDeferredEventsEnabled", configSource, StringComparison.Ordinal);
        Assert.Contains("ScriptsDeferredEventsMaxPerWorldTick", configSource, StringComparison.Ordinal);
        Assert.Contains("const string deferredEventSection = \"ScriptEvents\";", serverConfigSource, StringComparison.Ordinal);
        Assert.Contains(".AsCriticalSynchronous()", runtimeEvents, StringComparison.Ordinal);
        Assert.Equal(runtimeEvents, dataAssetEvents);
    }

    private static ScriptHookResult Record(List<int> order, int value)
    {
        order.Add(value);
        return ScriptHookResult.Continue;
    }

    private static ScriptManager CreateManager(ScriptRegistry registry)
    {
        var manager = new ScriptManager
        {
            LogDiagnostics = false,
            RefreshRuntimeDataOnReload = false
        };
        manager.ReplaceRegistryForValidation(registry);
        return manager;
    }

    private static GameSvrConfig CreateConfig(
        int eventQueueCapacity = 1024,
        int maxDeferredPerWorldTick = 64,
        int maxWorldTickMilliseconds = 1000,
        bool deferredEnabled = true)
    {
        return new GameSvrConfig
        {
            ScriptMode = ScriptModePolicy.CSharpConfigValue,
            ScriptsExecutionBudgetEnabled = true,
            ScriptsMaxInstructionsPerInvocation = 4096,
            ScriptsMaxWorldTickMilliseconds = maxWorldTickMilliseconds,
            ScriptsMaxRecursionDepth = 32,
            ScriptsEventQueueCapacity = eventQueueCapacity,
            ScriptsMaxEventsPerWorldTick = 256,
            ScriptsDeferredEventsEnabled = deferredEnabled,
            ScriptsDeferredEventsMaxPerWorldTick = maxDeferredPerWorldTick,
            ScriptsRuntimeMetricsEnabled = false
        };
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory != null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Repository root was not found.");
    }
}
