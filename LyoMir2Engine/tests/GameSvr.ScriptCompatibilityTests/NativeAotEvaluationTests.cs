using System.Text;
using System.Text.Json;
using System.Xml.Linq;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class NativeAotEvaluationTests
{
    private static readonly string[] ApprovedCandidates =
    [
        "LoginGate",
        "SelGate",
        "RobotSvr"
    ];

    [Fact]
    public void CandidateProjectsImportOnlyTheExplicitOptInProfile()
    {
        string root = FindRepositoryRoot();
        string[] projects = ["LoginGate", "SelGate", "GameGate", "RobotSvr"];

        foreach (string project in projects)
        {
            XDocument document = XDocument.Load(Path.Combine(root, project, $"{project}.csproj"));
            XElement import = Assert.Single(document.Root!.Elements("Import"), element =>
                string.Equals(
                    element.Attribute("Project")?.Value.Replace('\\', '/'),
                    "../Performance/AotEvaluation/NativeAotEvaluation.props",
                    StringComparison.Ordinal));

            Assert.Equal(
                "'$(LyoMir2NativeAotEvaluation)' == 'true'",
                import.Attribute("Condition")?.Value);
        }
    }

    [Fact]
    public void OptInProfileKeepsGlobalizationAndDeploymentPolicyExplicit()
    {
        XElement propertyGroup = XDocument.Load(RepositoryPath(
            "Performance",
            "AotEvaluation",
            "NativeAotEvaluation.props")).Root!.Element("PropertyGroup")!;

        Assert.Equal("true", propertyGroup.Element("PublishAot")?.Value);
        Assert.Equal("12.0", propertyGroup.Element("LangVersion")?.Value);
        Assert.Equal("true", propertyGroup.Element("SelfContained")?.Value);
        Assert.Equal("win-x64", propertyGroup.Element("RuntimeIdentifier")?.Value);
        Assert.Equal("true", propertyGroup.Element("StripSymbols")?.Value);
        Assert.Equal("false", propertyGroup.Element("InvariantGlobalization")?.Value);
        Assert.Equal("Speed", propertyGroup.Element("IlcOptimizationPreference")?.Value);
    }

    [Fact]
    public void GameServerAotGuardMatchesItsDynamicCodeRequirements()
    {
        XDocument project = XDocument.Load(RepositoryPath("GameSvr", "GameSvr.csproj"));
        Assert.Contains(project.Descendants("PackageReference"), element =>
            element.Attribute("Include")?.Value == "Microsoft.CodeAnalysis.CSharp");

        XElement target = Assert.Single(project.Root!.Elements("Target"), element =>
            element.Attribute("Name")?.Value == "RejectNativeAotForDynamicScripts");
        Assert.Equal("'$(PublishAot)' == 'true'", target.Attribute("Condition")?.Value);
        Assert.Equal("LYOAOT001", Assert.Single(target.Elements("Error")).Attribute("Code")?.Value);

        string compiler = File.ReadAllText(RepositoryPath("GameSvr", "Scripting", "ScriptCompiler.cs"));
        string loadContext = File.ReadAllText(RepositoryPath("GameSvr", "Scripting", "ScriptLoadContext.cs"));
        Assert.Contains("CSharpCompilation.Create", compiler, StringComparison.Ordinal);
        Assert.Contains("AssemblyLoadContext", loadContext, StringComparison.Ordinal);
        Assert.Contains("isCollectible: true", loadContext, StringComparison.Ordinal);
    }

    [Fact]
    public void CombinedLoadRunnerCannotBypassTheGameServerBoundary()
    {
        XDocument project = XDocument.Load(RepositoryPath(
            "Performance",
            "LoadTests",
            "Performance.LoadTests.csproj"));
        Assert.Contains(project.Descendants("ProjectReference"), element =>
            element.Attribute("Include")?.Value.Replace('\\', '/') == "../../GameSvr/GameSvr.csproj");

        XElement target = Assert.Single(project.Root!.Elements("Target"), element =>
            element.Attribute("Name")?.Value == "RejectNativeAotForCombinedLoadRunner");
        Assert.Equal("'$(PublishAot)' == 'true'", target.Attribute("Condition")?.Value);
        Assert.Equal("LYOAOT002", Assert.Single(target.Elements("Error")).Attribute("Code")?.Value);
    }

    [Fact]
    public void SystemModuleDoesNotInheritExecutableAotProperties()
    {
        string path = RepositoryPath("SystemModule", "SystemModule.csproj");
        byte[] bytes = File.ReadAllBytes(path);
        Assert.True(bytes.AsSpan().StartsWith(Encoding.UTF8.Preamble));

        XDocument project = XDocument.Load(path);
        Assert.Contains("PublishAot", project.Root!.Attribute("TreatAsLocalProperty")?.Value);
        Assert.Equal("net11.0", project.Descendants("TargetFramework").Single().Value);
        Assert.Equal("false", project.Descendants("PublishAot").Single().Value);
    }

    [Fact]
    public void AotSensitiveCodeUsesStaticMetadataInsteadOfRuntimeReflection()
    {
        string context = File.ReadAllText(RepositoryPath("RobotSvr", "Host", "RobotSvrJsonContext.cs"));
        Assert.Contains("JsonSerializerContext", context, StringComparison.Ordinal);
        Assert.Contains("JsonStringEnumConverter<RobotDecisionKind>", context, StringComparison.Ordinal);
        Assert.Contains("JsonSerializable(typeof(ProtocolRobotTelemetryDocument))", context, StringComparison.Ordinal);
        Assert.Contains("JsonSerializable(typeof(RobotReplayFrame))", context, StringComparison.Ordinal);
        Assert.Contains("JsonSerializable(typeof(RobotCommandFrame))", context, StringComparison.Ordinal);

        foreach (string project in new[] { "LoginGate", "SelGate", "GameGate" })
        {
            string logQueue = File.ReadAllText(RepositoryPath(project, "LogQueue.cs"));
            Assert.DoesNotContain(".TargetSite", logQueue, StringComparison.Ordinal);
            Assert.Contains("_pipeline.WriteException", logQueue, StringComparison.Ordinal);
        }

        string sharedLogging = File.ReadAllText(RepositoryPath("SystemModule", "Common", "StructuredLogging.cs"));
        Assert.DoesNotContain(".TargetSite", sharedLogging, StringComparison.Ordinal);
        Assert.Contains("exception.GetType().FullName", sharedLogging, StringComparison.Ordinal);
    }

    [Fact]
    public void CommittedEvaluationKeepsWarningsSizesAndBoundariesAuditable()
    {
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(RepositoryPath(
            "Performance",
            "Results",
            "native-aot-evaluation-20260714.json")));
        JsonElement root = document.RootElement;

        Assert.Equal(1, root.GetProperty("SchemaVersion").GetInt32());
        Assert.True(root.GetProperty("OverallPassed").GetBoolean());
        Assert.False(root.GetProperty("Environment").GetProperty("GlobalJsonPresent").GetBoolean());
        Assert.Contains("preview", root.GetProperty("Environment").GetProperty("SdkVersion").GetString());
        Assert.Equal("LyoMir2NativeAotEvaluation", root.GetProperty("Policy").GetProperty("OptInProperty").GetString());
        Assert.False(root.GetProperty("Policy").GetProperty("InvariantGlobalization").GetBoolean());

        Dictionary<string, JsonElement> targets = root.GetProperty("Targets")
            .EnumerateArray()
            .ToDictionary(target => target.GetProperty("Project").GetString()!, StringComparer.Ordinal);
        Assert.Equal(6, targets.Count);

        Assert.Equal(ApprovedCandidates, targets.Values
            .Where(target => target.GetProperty("Classification").GetString() == "Approved")
            .Select(target => target.GetProperty("Project").GetString()!)
            .ToArray());
        foreach (string project in ApprovedCandidates)
        {
            JsonElement target = targets[project];
            Assert.Equal(0, target.GetProperty("PublishExitCode").GetInt32());
            Assert.True(target.GetProperty("NativeExecutableBytes").GetInt64() > 4_000_000);
            Assert.Equal(0, target.GetProperty("AotOrTrimWarningIds").GetArrayLength());
            Assert.True(target.GetProperty("StartupProbe").GetProperty("Passed").GetBoolean());
            Assert.Equal(0, target.GetProperty("StartupProbe").GetProperty("StderrBytes").GetInt32());
        }

        JsonElement gameGate = targets["GameGate"];
        Assert.Equal("Conditional", gameGate.GetProperty("Classification").GetString());
        Assert.Equal(["IL2104", "IL3053"], gameGate.GetProperty("AotOrTrimWarningIds")
            .EnumerateArray()
            .Select(static warning => warning.GetString()!)
            .ToArray());
        Assert.True(gameGate.GetProperty("StartupProbe").GetProperty("Passed").GetBoolean());

        Assert.Equal("Blocked", targets["Performance.LoadTests"].GetProperty("Classification").GetString());
        Assert.Equal("LYOAOT002", targets["Performance.LoadTests"].GetProperty("GuardDiagnostic").GetString());
        Assert.Equal("Prohibited", targets["GameSvr"].GetProperty("Classification").GetString());
        Assert.Equal("LYOAOT001", targets["GameSvr"].GetProperty("GuardDiagnostic").GetString());
        Assert.NotEmpty(root.GetProperty("Limitations").EnumerateArray());
    }

    private static string RepositoryPath(params string[] segments) =>
        Path.Combine(new[] { FindRepositoryRoot() }.Concat(segments).ToArray());

    private static string FindRepositoryRoot()
    {
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("Unable to locate the repository root.");
    }
}
