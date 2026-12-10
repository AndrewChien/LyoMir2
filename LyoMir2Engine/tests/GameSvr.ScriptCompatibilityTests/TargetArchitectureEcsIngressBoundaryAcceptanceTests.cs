using System.Reflection;
using System.Text.Json;
using GameSvr.Runtime;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class TargetArchitectureEcsIngressBoundaryAcceptanceTests
{
    private static readonly string[] ForbiddenCallbackTokens =
    [
        "DefaultEcsMonsterWorld",
        "DefaultEcsHighVolumeEntityWorld",
        "DefaultEcsProjectileWorld",
        "WorldObjectEcsShadowHost",
        "CompactBuffSchedulerHost",
        "VisibilityGridShadowHost",
        "ApplyStructuralChanges(",
        "BeginAuthorityTick(",
        "CompleteAuthorityTick(",
        "TrySynchronize("
    ];

    [Fact]
    public void InventoryDeclaresEveryCallbackIngressAsBoundedCommandSubmission()
    {
        using JsonDocument document = JsonDocument.Parse(Read(
            "docs", "Architecture", "Inventories", "EcsMutationIngressBoundary.json"));
        JsonElement root = document.RootElement;
        Assert.Equal(1, root.GetProperty("schemaVersion").GetInt32());
        Assert.True(root.GetProperty("complete").GetBoolean());
        Assert.Equal(
            ["network-gameplay", "database-completion", "script-ecs-command", "script-reload-completion"],
            root.GetProperty("ingress").EnumerateArray()
                .Select(item => item.GetProperty("id").GetString()!)
                .ToArray());
        Assert.All(root.GetProperty("ingress").EnumerateArray(), item =>
        {
            Assert.True(item.GetProperty("bounded").GetBoolean());
            Assert.False(item.GetProperty("directEcsMutation").GetBoolean());
            Assert.False(string.IsNullOrWhiteSpace(item.GetProperty("submission").GetString()));
            Assert.False(string.IsNullOrWhiteSpace(item.GetProperty("application").GetString()));
        });
    }

    [Fact]
    public void NetworkAndDatabaseCallbacksHaveNoDirectWorldOrWorkerCompletionBypass()
    {
        string gate = Read("src", "GameSvr", "GameGate", "GateService.cs");
        string engine = Read("src", "GameSvr", "UsrSystem", "UsrEngn.cs");
        string database = Read("src", "GameSvr", "Runtime", "ScriptDatabaseRuntimeService.cs");
        string accountProfile = Read("src", "GameSvr", "Scripting", "ScriptAccountProfileService.cs");

        Assert.Contains("UserEngine.EnqueueUserMessage", gate, StringComparison.Ordinal);
        Assert.DoesNotContain("ProcessUserMessage", gate, StringComparison.Ordinal);
        Assert.Contains("_worldCommandBuffer.TryEnqueueInput", engine, StringComparison.Ordinal);
        Assert.Contains("DrainWorldInputs();", engine, StringComparison.Ordinal);

        Assert.Contains("_completionDispatcher(", database, StringComparison.Ordinal);
        Assert.Contains("EnqueueWorldDomainCommand", database, StringComparison.Ordinal);
        Assert.DoesNotContain("CompletionRequiresWorld", database, StringComparison.Ordinal);
        Assert.DoesNotContain("completionRequiresWorld", database, StringComparison.Ordinal);
        Assert.DoesNotContain("item.Completion(result);", database, StringComparison.Ordinal);
        Assert.DoesNotContain("completionRequiresWorld", accountProfile, StringComparison.Ordinal);

        MethodInfo enqueue = typeof(ScriptDatabaseRuntimeService).GetMethod(
            "TryEnqueue",
            BindingFlags.Instance | BindingFlags.NonPublic)!;
        Assert.DoesNotContain(enqueue.GetParameters(), parameter => parameter.ParameterType == typeof(bool));
    }

    [Fact]
    public void ScriptFacadeOnlySubmitsScalarCommandsForWorldPlayback()
    {
        string facade = Read("src", "GameSvr", "Scripting", "ScriptEcsCommandFacade.cs");
        string host = Read("src", "GameSvr", "Simulation", "MonsterEcsShadowHost.cs");
        string buffer = Read("src", "GameSvr.Simulation", "MonsterScriptCommandBuffer.cs");
        string compiler = Read("src", "GameSvr", "Scripting", "ScriptCompiler.cs");

        Assert.Contains("MonsterScriptCommandBridge.TrySubmit", facade, StringComparison.Ordinal);
        Assert.Contains("host.TrySubmitScriptCommand", facade, StringComparison.Ordinal);
        Assert.DoesNotContain("BeginAuthorityTick", facade, StringComparison.Ordinal);
        Assert.DoesNotContain("CompleteAuthorityTick", facade, StringComparison.Ordinal);
        Assert.DoesNotContain("ApplyStructuralChanges", facade, StringComparison.Ordinal);
        Assert.Contains("_runner.ApplyScriptCommands", host, StringComparison.Ordinal);
        Assert.Contains("new MonsterScriptCommand[capacity]", buffer, StringComparison.Ordinal);
        Assert.Contains("LYOSCRIPT001", compiler, StringComparison.Ordinal);
    }

    [Fact]
    public void CallbackSourceRootsCannotReferenceEcsMutationInternals()
    {
        string root = FindRepositoryRoot();
        string[] callbackRoots =
        [
            Path.Combine(root, "src", "GameSvr", "GameGate"),
            Path.Combine(root, "src", "GameSvr", "Runtime"),
            Path.Combine(root, "src", "GameSvr", "Scripting"),
            Path.Combine(root, "src", "GameSvr", "ScriptSystem")
        ];
        var violations = new List<string>();
        foreach (string callbackRoot in callbackRoots)
        {
            foreach (string path in Directory.EnumerateFiles(callbackRoot, "*.cs", SearchOption.AllDirectories))
            {
                string source = File.ReadAllText(path);
                foreach (string token in ForbiddenCallbackTokens)
                {
                    if (source.Contains(token, StringComparison.Ordinal))
                    {
                        violations.Add(Path.GetRelativePath(root, path) + ": " + token);
                    }
                }

            }
        }
        Assert.Empty(violations);
    }

    [Fact]
    public void AcceptanceEvidenceRecordsCostRollbackAndUnfinishedShardBoundary()
    {
        string todo = Read("\u6781\u81f4\u6027\u80fd\u4e0e\u7edf\u4e00\u5047\u4eba\u67b6\u6784\u6539\u9020TODO.md");
        string adr = Read("docs", "Architecture", "ADR", "ADR-0164-target-ecs-ingress-boundary.md");
        string report = Read("tests", "Performance", "Baselines", "target-ecs-ingress-boundary-20260716.md");

        Assert.Contains(
            "- [x] \u7f51\u7edc\u56de\u8c03\u3001\u6570\u636e\u5e93\u56de\u8c03\u3001\u811a\u672c\u540e\u53f0\u4efb\u52a1\u4e0d\u5f97\u76f4\u63a5\u4fee\u6539 ECS \u4e16\u754c\uff0c\u53ea\u80fd\u63d0\u4ea4\u547d\u4ee4\u3002",
            todo,
            StringComparison.Ordinal);
        Assert.Contains("250.499 ns", report, StringComparison.Ordinal);
        Assert.Contains("0 B", report, StringComparison.Ordinal);
        Assert.Contains("\u6570\u636e\u5e93 completion", adr, StringComparison.Ordinal);
        Assert.Contains("\u4e0d\u5b8c\u6210\u5730\u56fe/\u533a\u57df\u5206\u7247", adr, StringComparison.Ordinal);
    }

    private static string Read(params string[] segments) =>
        File.ReadAllText(Path.Combine([FindRepositoryRoot(), .. segments]));

    private static string FindRepositoryRoot()
    {
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln"))) return directory.FullName;
        }
        throw new DirectoryNotFoundException("LyoMir2.sln was not found.");
    }
}
