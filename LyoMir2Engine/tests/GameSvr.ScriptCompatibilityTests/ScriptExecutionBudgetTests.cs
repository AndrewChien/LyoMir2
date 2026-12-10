using System.Text;
using GameSvr.Scripting;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class ScriptExecutionBudgetTests
{
    [Fact]
    public void InstructionBudget_AllowsConfiguredCountAndRejectsNextBoundary()
    {
        var previousConfig = M2Share.g_Config;
        try
        {
            M2Share.g_Config = CreateBudgetConfig(maxInstructions: 4);
            ScriptExecutionBudget.ResetForTests();

            Assert.True(ScriptExecutionBudget.TryEnterInvocation("test-root", out var invocation));
            using (invocation)
            {
                Assert.True(ScriptExecutionBudget.TryConsumeInstruction("step-2"));
                Assert.True(ScriptExecutionBudget.TryConsumeInstruction("step-3"));
                Assert.True(ScriptExecutionBudget.TryConsumeInstruction("step-4"));
                Assert.False(ScriptExecutionBudget.TryConsumeInstruction("step-5"));
                Assert.False(ScriptExecutionBudget.TryConsumeInstruction("step-6"));
            }

            var snapshot = ScriptExecutionBudget.Snapshot();
            Assert.Equal(1, snapshot.InstructionLimitRejected);
            Assert.Equal(4, snapshot.MaxObservedInstructionsPerInvocation);
        }
        finally
        {
            ScriptExecutionBudget.ResetForTests();
            M2Share.g_Config = previousConfig;
        }
    }

    [Fact]
    public void WorldTickTimeBudget_StopsCurrentInvocationAtCooperativeBoundaryAndFutureDispatch()
    {
        var previousConfig = M2Share.g_Config;
        try
        {
            M2Share.g_Config = CreateBudgetConfig(maxWorldTickMilliseconds: 1);
            ScriptExecutionBudget.ResetForTests();

            using (ScriptExecutionBudget.EnterWorldTick())
            {
                Assert.True(ScriptExecutionBudget.TryEnterInvocation("slow-root", out var invocation));
                using (invocation)
                {
                    Thread.Sleep(15);
                    Assert.False(ScriptExecutionBudget.TryConsumeInstruction("after-delay"));
                }

                Assert.False(ScriptExecutionBudget.TryEnterInvocation("late-root", out _));
            }

            var snapshot = ScriptExecutionBudget.Snapshot();
            Assert.True(snapshot.WorldTickTimeLimitRejected >= 2);
            Assert.Equal(1, snapshot.WorldTicksObserved);
            Assert.True(snapshot.MaxObservedScriptMillisecondsPerWorldTick >= 1d);
        }
        finally
        {
            ScriptExecutionBudget.ResetForTests();
            M2Share.g_Config = previousConfig;
        }
    }

    [Fact]
    public async Task SharedMapShardContextConsumesOneConcurrentWorldTickBudget()
    {
        var previousConfig = M2Share.g_Config;
        try
        {
            M2Share.g_Config = CreateBudgetConfig(
                maxWorldTickMilliseconds: 1,
                eventQueueCapacity: 4,
                maxEventsPerWorldTick: 1);
            ScriptExecutionBudget.ResetForTests();

            var shared = new ScriptExecutionBudget.WorldTickState();
            await Task.Run(() =>
            {
                using var shard = ScriptExecutionBudget.EnterSharedWorldTick(shared);
                Assert.True(ScriptExecutionBudget.TryEnterInvocation("map-a", out var invocation));
                using (invocation)
                {
                    Thread.Sleep(15);
                }
                Assert.True(ScriptExecutionBudget.TryEnterEventQueue(out var eventSlot));
                eventSlot.Dispose();
            });
            await Task.Run(() =>
            {
                using var shard = ScriptExecutionBudget.EnterSharedWorldTick(shared);
                Assert.False(ScriptExecutionBudget.TryEnterInvocation("map-b", out _));
                Assert.False(ScriptExecutionBudget.TryEnterEventQueue(out _));
            });
            using (ScriptExecutionBudget.EnterWorldTick())
            {
            }

            ScriptExecutionBudgetSnapshot snapshot = ScriptExecutionBudget.Snapshot();
            Assert.Equal(1, snapshot.WorldTicksObserved);
            Assert.True(snapshot.WorldTickTimeLimitRejected >= 1);
            Assert.Equal(1, snapshot.EventTickLimitRejected);
            Assert.True(Volatile.Read(ref shared.ConsumedTimestampTicks) > 0);
        }
        finally
        {
            ScriptExecutionBudget.ResetForTests();
            M2Share.g_Config = previousConfig;
        }
    }

    [Fact]
    public void UnifiedRecursionBudget_BoundsNestedCSharpHooksAndRestoresDepth()
    {
        var previousConfig = M2Share.g_Config;
        ScriptManager? manager = null;
        try
        {
            M2Share.g_Config = CreateBudgetConfig(maxRecursionDepth: 2, csharpMode: true);
            ScriptExecutionBudget.ResetForTests();

            var calls = 0;
            var registry = new ScriptRegistry();
            manager = new ScriptManager
            {
                LogDiagnostics = false,
                RefreshRuntimeDataOnReload = false
            };
            registry.RegisterOnPlayerLogin((_, player) =>
            {
                calls++;
                manager.TryHandlePlayerLogin(player);
                return ScriptHookResult.Continue;
            });
            manager.ReplaceRegistryForValidation(registry);

            Assert.Equal(ScriptHookResult.Continue, manager.TryHandlePlayerLogin(new TPlayObject()));
            Assert.Equal(2, calls);
            Assert.Equal(1, ScriptExecutionBudget.Snapshot().RecursionDepthLimitRejected);

            calls = 0;
            Assert.Equal(ScriptHookResult.Continue, manager.TryHandlePlayerLogin(new TPlayObject()));
            Assert.Equal(2, calls);
            Assert.Equal(2, ScriptExecutionBudget.Snapshot().RecursionDepthLimitRejected);
            Assert.Equal(2, ScriptExecutionBudget.Snapshot().MaxObservedRecursionDepth);
        }
        finally
        {
            manager?.Dispose();
            ScriptExecutionBudget.ResetForTests();
            M2Share.g_Config = previousConfig;
        }
    }

    [Fact]
    public void EventBudgets_EnforceCapacityAndPerTickAdmissionWithoutChangingSynchronousOrder()
    {
        var previousConfig = M2Share.g_Config;
        ScriptManager? manager = null;
        try
        {
            M2Share.g_Config = CreateBudgetConfig(eventQueueCapacity: 1, maxEventsPerWorldTick: 1, csharpMode: true);
            ScriptExecutionBudget.ResetForTests();

            Assert.True(ScriptExecutionBudget.TryEnterEventQueue(out var firstSlot));
            using (firstSlot)
            {
                Assert.False(ScriptExecutionBudget.TryEnterEventQueue(out _));
                Assert.Equal(1, ScriptExecutionBudget.Snapshot().CurrentEventQueueDepth);
            }
            Assert.Equal(0, ScriptExecutionBudget.Snapshot().CurrentEventQueueDepth);

            var order = new List<int>();
            var registry = new ScriptRegistry();
            registry.RegisterEvent(new ScriptEventDefinition("Events/Budget")
                .On("@main", (_, _, _, _) =>
                {
                    order.Add(1);
                    order.Add(2);
                    return ScriptHookResult.Continue;
                }));
            manager = new ScriptManager
            {
                LogDiagnostics = false,
                RefreshRuntimeDataOnReload = false
            };
            manager.ReplaceRegistryForValidation(registry);

            using (ScriptExecutionBudget.EnterWorldTick())
            {
                Assert.Equal(ScriptHookResult.Continue, manager.TryHandleScriptEvent(new TPlayObject(), "Events/Budget"));
                Assert.Equal(ScriptHookResult.Handled, manager.TryHandleScriptEvent(new TPlayObject(), "Events/Budget"));
            }

            Assert.Equal(new[] { 1, 2 }, order);
            var snapshot = ScriptExecutionBudget.Snapshot();
            Assert.Equal(1, snapshot.EventQueueCapacityRejected);
            Assert.Equal(1, snapshot.EventTickLimitRejected);
            Assert.Equal(1, snapshot.MaxObservedEventQueueDepth);
            Assert.Equal(0, snapshot.CurrentEventQueueDepth);
        }
        finally
        {
            manager?.Dispose();
            ScriptExecutionBudget.ResetForTests();
            M2Share.g_Config = previousConfig;
        }
    }

    [Fact]
    public void DisabledFeatureFlag_RestoresLegacyUnlimitedDispatch()
    {
        var previousConfig = M2Share.g_Config;
        try
        {
            var config = CreateBudgetConfig(
                maxInstructions: 1,
                maxRecursionDepth: 1,
                eventQueueCapacity: 1,
                maxEventsPerWorldTick: 1);
            config.ScriptsExecutionBudgetEnabled = false;
            M2Share.g_Config = config;
            ScriptExecutionBudget.ResetForTests();

            using (ScriptExecutionBudget.EnterWorldTick())
            {
                Assert.True(ScriptExecutionBudget.TryEnterInvocation("root", out var root));
                using (root)
                {
                    Assert.True(ScriptExecutionBudget.TryEnterInvocation("nested", out var nested));
                    using (nested)
                    {
                        for (var i = 0; i < 10; i++)
                        {
                            Assert.True(ScriptExecutionBudget.TryConsumeInstruction("disabled"));
                        }
                    }
                }

                Assert.True(ScriptExecutionBudget.TryEnterEventQueue(out var first));
                using (first)
                {
                    Assert.True(ScriptExecutionBudget.TryEnterEventQueue(out var second));
                    second.Dispose();
                }
            }

            var snapshot = ScriptExecutionBudget.Snapshot();
            Assert.Equal(0, snapshot.InstructionLimitRejected);
            Assert.Equal(0, snapshot.RecursionDepthLimitRejected);
            Assert.Equal(0, snapshot.EventQueueCapacityRejected);
            Assert.Equal(0, snapshot.EventTickLimitRejected);
        }
        finally
        {
            ScriptExecutionBudget.ResetForTests();
            M2Share.g_Config = previousConfig;
        }
    }

    [Fact]
    public void ProductionSource_WiresAllBudgetsAtWorldTickAndScriptBoundaries()
    {
        var root = FindRepositoryRoot();
        var configSource = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Configs", "GameSvrConfig.cs"), Encoding.UTF8);
        var serverConfigSource = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Configs", "ServerConfig.cs"), Encoding.UTF8);
        var userEngineSource = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "UsrSystem", "UsrEngn.cs"), Encoding.UTF8);
        var managerSource = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Scripting", "ScriptManager.cs"), Encoding.UTF8);
        var scriptEngineSource = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "ScriptSystem", "ScriptEngine.cs"), Encoding.UTF8);
        var legacyNpcSource = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Npcs", "NormNpc.GotoLable.cs"), Encoding.UTF8);

        Assert.Contains("ScriptsExecutionBudgetEnabled", configSource, StringComparison.Ordinal);
        Assert.Contains("ScriptsMaxInstructionsPerInvocation", configSource, StringComparison.Ordinal);
        Assert.Contains("ScriptsMaxWorldTickMilliseconds", configSource, StringComparison.Ordinal);
        Assert.Contains("ScriptsMaxRecursionDepth", configSource, StringComparison.Ordinal);
        Assert.Contains("ScriptsEventQueueCapacity", configSource, StringComparison.Ordinal);
        Assert.Contains("ScriptsMaxEventsPerWorldTick", configSource, StringComparison.Ordinal);
        Assert.Contains("const string budgetSection = \"ScriptBudgets\";", serverConfigSource, StringComparison.Ordinal);

        Assert.Contains("ScriptExecutionBudget.EnterWorldTick()", userEngineSource, StringComparison.Ordinal);
        Assert.Contains("csharp-hook:", managerSource, StringComparison.Ordinal);
        Assert.Contains("TryEnterEventQueue", managerSource, StringComparison.Ordinal);
        Assert.Contains("csharp-npc-page:", managerSource, StringComparison.Ordinal);
        Assert.Contains("csharp-legacy-condition:", scriptEngineSource, StringComparison.Ordinal);
        Assert.Contains("csharp-legacy-action:", scriptEngineSource, StringComparison.Ordinal);
        Assert.Contains("txt-npc-page:", legacyNpcSource, StringComparison.Ordinal);
        Assert.Contains("TryConsumeInstruction(\"txt-condition\")", legacyNpcSource, StringComparison.Ordinal);
        Assert.Contains("TryConsumeInstruction(\"txt-action\")", legacyNpcSource, StringComparison.Ordinal);
    }

    private static GameSvrConfig CreateBudgetConfig(
        int maxInstructions = 4096,
        int maxWorldTickMilliseconds = 1000,
        int maxRecursionDepth = 32,
        int eventQueueCapacity = 1024,
        int maxEventsPerWorldTick = 256,
        bool csharpMode = false)
    {
        return new GameSvrConfig
        {
            ScriptMode = csharpMode ? ScriptModePolicy.CSharpConfigValue : ScriptModePolicy.TxtConfigValue,
            ScriptsExecutionBudgetEnabled = true,
            ScriptsMaxInstructionsPerInvocation = maxInstructions,
            ScriptsMaxWorldTickMilliseconds = maxWorldTickMilliseconds,
            ScriptsMaxRecursionDepth = maxRecursionDepth,
            ScriptsEventQueueCapacity = eventQueueCapacity,
            ScriptsMaxEventsPerWorldTick = maxEventsPerWorldTick,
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
