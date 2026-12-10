using GameSvr.Simulation;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class Phase3WorldDomainCommandHandoffAcceptanceTests
{
    [Fact]
    public void DomainLaneIsBoundedFifoAndUsesMonotonicSequence()
    {
        using var buffer = new WorldCommandBuffer(
            inputCapacity: 1,
            outputCapacity: 1,
            maxOutputBytes: 16,
            domainCommandCapacity: 2);
        var executed = new List<string>();

        Assert.True(buffer.TryEnqueueDomainCommand(11, "castle", "first", () => executed.Add("first")));
        Assert.True(buffer.TryEnqueueDomainCommand(12, "castle", "second", () => executed.Add("second")));
        Assert.False(buffer.TryEnqueueDomainCommand(13, "castle", "overflow", () => executed.Add("overflow")));
        Assert.Equal(2, buffer.DomainCommandCount);

        var drained = new List<WorldDomainCommand>();
        Assert.Equal(2, buffer.DrainDomainCommands(8, command =>
        {
            drained.Add(command);
            command.Action();
        }));

        Assert.Equal(new long[] { 1, 2 }, drained.Select(command => command.Sequence));
        Assert.Equal(new long[] { 11, 12 }, drained.Select(command => command.EnqueuedAfterTick));
        Assert.Equal(new[] { "first", "second" }, drained.Select(command => command.Reason));
        Assert.All(drained, command => Assert.Equal("castle", command.Domain));
        Assert.Equal(new[] { "first", "second" }, executed);
        Assert.Equal(0, buffer.DomainCommandCount);
    }

    [Fact]
    public void StopClearsDomainLaneAndRejectsNewCommands()
    {
        var buffer = new WorldCommandBuffer(
            inputCapacity: 1,
            outputCapacity: 1,
            maxOutputBytes: 16,
            domainCommandCapacity: 2);
        Assert.True(buffer.TryEnqueueDomainCommand(1, "castle", "pending", () => { }));

        buffer.Stop();

        Assert.True(buffer.IsStopped);
        Assert.Equal(0, buffer.DomainCommandCount);
        Assert.False(buffer.TryEnqueueDomainCommand(2, "castle", "stopped", () => { }));
    }

    [Fact]
    public void UnstartedUserEngineExecutesInlineAndRejectsAfterStop()
    {
        UserEngine? engine = new UserEngine();
        int callerThread = Environment.CurrentManagedThreadId;
        int executionThread = 0;
        try
        {
            Assert.True(engine.EnqueueWorldDomainCommand(
                "castle",
                "startup-compatibility",
                () => executionThread = Environment.CurrentManagedThreadId));
            Assert.Equal(callerThread, executionThread);
            Assert.Equal(0, engine.PendingWorldDomainCommandCountForValidation);

            engine.Stop();
            Assert.False(engine.EnqueueWorldDomainCommand("castle", "stopped", () => { }));
            engine = null;
        }
        finally
        {
            engine?.Stop();
        }
    }

    [Fact]
    public void RunningUserEngineExecutesOnWorldThreadAndIsolatesFailures()
    {
        bool previousStartReady = M2Share.boStartReady;
        var engine = new UserEngine();
        using var firstExecuted = new ManualResetEventSlim(false);
        using var secondExecuted = new ManualResetEventSlim(false);
        int callerThread = Environment.CurrentManagedThreadId;
        int executionThread = 0;
        try
        {
            M2Share.boStartReady = true;
            engine.Start();
            Assert.True(SpinWait.SpinUntil(
                () => engine.IsWorldThreadRunningForValidation,
                TimeSpan.FromSeconds(5)));

            Assert.True(engine.EnqueueWorldDomainCommand("castle", "failing", () =>
            {
                firstExecuted.Set();
                throw new InvalidOperationException("validation failure");
            }));
            Assert.True(engine.EnqueueWorldDomainCommand("castle", "following", () =>
            {
                executionThread = Environment.CurrentManagedThreadId;
                secondExecuted.Set();
            }));

            Assert.True(firstExecuted.Wait(TimeSpan.FromSeconds(5)));
            Assert.True(secondExecuted.Wait(TimeSpan.FromSeconds(5)));
            Assert.NotEqual(callerThread, executionThread);
            Assert.Equal(0, engine.PendingWorldDomainCommandCountForValidation);
        }
        finally
        {
            M2Share.boStartReady = false;
            engine.Stop();
            M2Share.boStartReady = previousStartReady;
        }
    }

    [Fact]
    public void CastlePostCommitRoutesWorldMutationsThroughBoundedHandoff()
    {
        string root = FindRepositoryRoot();
        string castle = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Castle", "UserCastle.cs"));
        string engine = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "UsrSystem", "UsrEngn.cs"));
        string buffer = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Simulation", "WorldCommandBuffer.cs"));

        foreach (string signature in new[]
                 {
                     "private void ApplyStopWarSideEffects()",
                     "private void ApplyWarMaintenanceSideEffects(CastleWarMaintenanceResult result)",
                     "private void ApplyForcedWarSideEffects(CastleWarMaintenanceResult result)"
                 })
        {
            string postCommit = ExtractMethod(castle, signature);
            Assert.Contains("EnqueueCastleWorldCommand", postCommit, StringComparison.Ordinal);
            Assert.DoesNotContain("StartWallconquestWar(", postCommit, StringComparison.Ordinal);
            Assert.DoesNotContain("CleanupWarDefenseUnits()", postCommit, StringComparison.Ordinal);
            Assert.DoesNotContain("SetWarWallModes(", postCommit, StringComparison.Ordinal);
            Assert.DoesNotContain("MainDoorControl(", postCommit, StringComparison.Ordinal);
            Assert.DoesNotContain("ChangePKStatus(", postCommit, StringComparison.Ordinal);
            Assert.DoesNotContain("MapRandomMove(", postCommit, StringComparison.Ordinal);
        }

        string handoff = ExtractMethod(
            castle,
            "private void EnqueueCastleWorldCommand(string reason, Action<UserEngine> action)");
        Assert.Contains("EnqueueWorldDomainCommand", handoff, StringComparison.Ordinal);
        Assert.Contains("throw new InvalidOperationException", handoff, StringComparison.Ordinal);

        string maintenanceWorld = ExtractMethod(
            castle,
            "private void ApplyWarMaintenanceWorldSideEffects(");
        Assert.Contains("StartWallconquestWar(userEngine)", maintenanceWorld, StringComparison.Ordinal);
        Assert.Contains("CleanupWarDefenseUnits()", maintenanceWorld, StringComparison.Ordinal);
        Assert.Contains("SetWarWallModes", maintenanceWorld, StringComparison.Ordinal);
        Assert.Contains("MainDoorControl(true)", maintenanceWorld, StringComparison.Ordinal);

        AssertOrderedOccurrences(
            engine,
            "_legacyScriptReloadCoordinator.Drain(",
            "DrainWorldDomainCommands();",
            "DrainWorldInputs();");
        Assert.Contains("catch (Exception ex)", ExtractMethod(
            engine,
            "private static void ExecuteWorldDomainCommand(WorldDomainCommand command)"), StringComparison.Ordinal);
        Assert.Contains("Channel.CreateBounded<WorldDomainCommand>", buffer, StringComparison.Ordinal);
        Assert.Contains("LYOMIR2_WORLD_DOMAIN_COMMAND_CAPACITY", buffer, StringComparison.Ordinal);
        Assert.DoesNotContain("new Thread", ExtractMethod(
            buffer,
            "public bool TryEnqueueDomainCommand("), StringComparison.Ordinal);
        Assert.DoesNotContain("new Timer", buffer, StringComparison.Ordinal);
    }

    private static void AssertOrderedOccurrences(string source, params string[] values)
    {
        int offset = 0;
        foreach (string value in values)
        {
            int index = source.IndexOf(value, offset, StringComparison.Ordinal);
            Assert.True(index >= 0, $"Missing ordered source marker: {value}");
            offset = index + value.Length;
        }
    }

    private static string ExtractMethod(string source, string signature)
    {
        int start = source.IndexOf(signature, StringComparison.Ordinal);
        Assert.True(start >= 0, $"Method signature was not found: {signature}");
        int openingBrace = source.IndexOf('{', start);
        Assert.True(openingBrace >= 0, $"Method body was not found: {signature}");
        int depth = 0;
        for (int index = openingBrace; index < source.Length; index++)
        {
            if (source[index] == '{')
            {
                depth++;
            }
            else if (source[index] == '}' && --depth == 0)
            {
                return source[start..(index + 1)];
            }
        }

        throw new InvalidOperationException($"Method body was not terminated: {signature}");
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
