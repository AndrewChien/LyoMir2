using System.Reflection;
using GameSvr.Runtime;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class Phase3GuildDynamicVariablesWriterAcceptanceTests
{
    [Fact]
    public async Task DynamicVariableCommandsPublishDetachedReadOnlySnapshots()
    {
        using var service = new GlobalDomainRuntimeService(
            new GlobalDomainRuntimeOptions(256, TimeSpan.FromHours(1), 256),
            maintenanceAction: () => { },
            stateWriterEnabled: true);
        var guild = new Association("dynamic-variable-validation", service);
        await service.StartAsync(CancellationToken.None);

        Parallel.For(0, 32, index => Assert.True(guild.TryDeclareDynamicVariable(
            "integer-" + index,
            VarType.Integer,
            index,
            index.ToString())));
        int duplicateSuccesses = 0;
        Parallel.For(0, 16, _ =>
        {
            if (guild.TryDeclareDynamicVariable("duplicate", VarType.Integer, 0, "0"))
            {
                Interlocked.Increment(ref duplicateSuccesses);
            }
        });
        Assert.Equal(1, duplicateSuccesses);
        Assert.True(guild.TryDeclareDynamicVariable("counter", VarType.Integer, 0, "0"));
        Assert.True(guild.TryDeclareDynamicVariable("text", VarType.String, 0, "alpha"));
        GuildDynamicVariablesSnapshot beforeCalculations = guild.GetDynamicVariablesSnapshot();

        Parallel.For(0, 64, _ => Assert.Equal(
            GuildDynamicVariableCalculationResult.Updated,
            guild.CalculateDynamicVariable("counter", '+', 1, "1")));
        Assert.Equal(
            GuildDynamicVariableCalculationResult.DivisionByZero,
            guild.CalculateDynamicVariable("counter", '/', 0, "0"));
        Assert.Equal(
            GuildDynamicVariableCalculationResult.Updated,
            guild.CalculateDynamicVariable("text", '+', 0, "-beta"));
        Assert.Equal(
            GuildDynamicVariableCalculationResult.Updated,
            guild.CalculateDynamicVariable("text", '-', 0, "alpha"));
        Assert.Equal(
            GuildDynamicVariableLoadResult.Updated,
            guild.LoadDynamicVariable("counter", VarType.Integer, 99, "99"));
        Assert.Equal(
            GuildDynamicVariableLoadResult.TypeMismatch,
            guild.LoadDynamicVariable("counter", VarType.String, 0, "wrong-type"));
        Assert.Equal(
            GuildDynamicVariableLoadResult.Added,
            guild.LoadDynamicVariable("loaded", VarType.String, 7, "7"));

        GuildDynamicVariablesSnapshot published = guild.GetDynamicVariablesSnapshot();
        Assert.Equal(36, published.Variables.Count);
        Assert.True(published.TryGetValue("COUNTER", out GuildDynamicVariableSnapshot counter));
        Assert.Equal(VarType.Integer, counter.VariableType);
        Assert.Equal(99, counter.IntegerValue);
        Assert.Equal("99", counter.StringValue);
        Assert.Equal("-beta", published.Variables["text"].StringValue);
        Assert.Equal(0, beforeCalculations.Variables["counter"].IntegerValue);
        Assert.Equal("alpha", beforeCalculations.Variables["text"].StringValue);
        Assert.Throws<NotSupportedException>(() =>
            ((IDictionary<string, GuildDynamicVariableSnapshot>)published.Variables).Clear());
        Assert.Equal(0, service.Metrics.Pending);

        await service.StopAsync(CancellationToken.None);
    }

    [Fact]
    public void ProductionSourcesCannotAccessMutableGuildDynamicVariableDictionary()
    {
        string root = FindRepositoryRoot();
        string associationPath = Path.Combine(root, "src", "GameSvr", "Associations", "Association.cs");
        string association = File.ReadAllText(associationPath);
        string snapshot = File.ReadAllText(Path.Combine(
            root,
            "src", "GameSvr",
            "Associations",
            "GuildDynamicVariablesSnapshot.cs"));

        Assert.Null(typeof(Association).GetField("m_DynamicVarList"));
        FieldInfo core = typeof(Association).GetField(
            "_dynamicVariables",
            BindingFlags.Instance | BindingFlags.NonPublic)!;
        Assert.NotNull(core);
        Assert.True(core.IsPrivate);
        Assert.Equal(typeof(Dictionary<string, TDynamicVar>), core.FieldType);
        Assert.Contains("\"declare-dynamic-variable\"", association, StringComparison.Ordinal);
        Assert.Contains("\"calculate-dynamic-variable\"", association, StringComparison.Ordinal);
        Assert.Contains("\"load-dynamic-variable\"", association, StringComparison.Ordinal);
        Assert.Contains("ReadOnlyDictionary<string, GuildDynamicVariableSnapshot>", snapshot, StringComparison.Ordinal);

        string[] mutableGuildPatterns =
        {
            "m_MyGuild.m_DynamicVarList",
            "m_MyGuild?.m_DynamicVarList",
            "Guild.m_DynamicVarList",
            "guild.m_DynamicVarList"
        };
        string[] externalReferences = Directory
            .EnumerateFiles(Path.Combine(root, "src", "GameSvr"), "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Equals(associationPath, StringComparison.OrdinalIgnoreCase))
            .Where(path => !path.Contains(Path.Combine("ScriptSystem", "ReferenceOpenMir2"), StringComparison.OrdinalIgnoreCase))
            .Where(path => mutableGuildPatterns.Any(pattern =>
                File.ReadAllText(path).Contains(pattern, StringComparison.Ordinal)))
            .ToArray();
        Assert.Empty(externalReferences);
    }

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
