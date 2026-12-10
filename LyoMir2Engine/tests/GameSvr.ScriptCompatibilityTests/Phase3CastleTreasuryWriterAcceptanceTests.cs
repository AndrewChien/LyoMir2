using GameSvr.Runtime;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class Phase3CastleTreasuryWriterAcceptanceTests
{
    [Fact]
    public async Task TreasuryWritesSerializeAndPublishedSnapshotsStayDetached()
    {
        using var service = new GlobalDomainRuntimeService(
            new GlobalDomainRuntimeOptions(256, TimeSpan.FromHours(1), 256),
            maintenanceAction: () => { },
            stateWriterEnabled: true);
        var castle = new TUserCastle("treasury-validation", service);
        await service.StartAsync(CancellationToken.None);

        castle.SetTreasuryForValidation(1_000, 100);
        CastleTreasurySnapshot beforeSpending = castle.GetTreasurySnapshot();

        await Task.WhenAll(Enumerable.Range(0, 64).Select(_ => Task.Run(() =>
            Assert.True(castle.TrySpendGold(10)))));

        var successes = 0;
        await Task.WhenAll(Enumerable.Range(0, 64).Select(_ => Task.Run(() =>
        {
            if (castle.TrySpendGold(10))
            {
                Interlocked.Increment(ref successes);
            }
        })));

        Assert.Equal(36, successes);
        Assert.Equal(0, castle.TotalGold);
        Assert.Equal(100, castle.TodayIncome);
        Assert.Equal(1_000, beforeSpending.TotalGold);
        Assert.Equal(100, beforeSpending.TodayIncome);
        Assert.Equal(50, castle.AdjustTotalGold('+', 50));
        Assert.Equal(0, service.Metrics.Pending);
        Assert.True(service.Metrics.Enqueued >= 130);

        await service.StopAsync(CancellationToken.None);
    }

    [Fact]
    public async Task SideEffectsRunOutsideWriterAndFailureRefundsReservation()
    {
        using var service = new GlobalDomainRuntimeService(
            new GlobalDomainRuntimeOptions(32, TimeSpan.FromHours(1), 32),
            maintenanceAction: () => { },
            stateWriterEnabled: true);
        var castle = new TUserCastle("treasury-side-effect-validation", service);
        await service.StartAsync(CancellationToken.None);
        castle.SetTreasuryForValidation(100, 0);

        using var entered = new ManualResetEventSlim(false);
        using var release = new ManualResetEventSlim(false);
        var sideEffectThreadId = 0;
        Task<CastleTreasurySpendResult> blocked = Task.Run(() =>
            castle.TrySpendGoldForSideEffect(40, () =>
            {
                sideEffectThreadId = Environment.CurrentManagedThreadId;
                entered.Set();
                release.Wait(TimeSpan.FromSeconds(5));
                return true;
            }));

        Assert.True(entered.Wait(TimeSpan.FromSeconds(5)));
        int adjusted = await Task.Run(() => castle.AdjustTotalGold('+', 10))
            .WaitAsync(TimeSpan.FromSeconds(2));
        Assert.Equal(70, adjusted);
        Assert.NotEqual(service.Metrics.WriterThreadId, sideEffectThreadId);

        release.Set();
        Assert.Equal(CastleTreasurySpendResult.Committed, await blocked);
        Assert.Equal(70, castle.TotalGold);

        Assert.Equal(
            CastleTreasurySpendResult.SideEffectRejected,
            castle.TrySpendGoldForSideEffect(20, () => false));
        Assert.Equal(70, castle.TotalGold);
        Assert.Throws<InvalidOperationException>(() =>
            castle.TrySpendGoldForSideEffect(20, () =>
                throw new InvalidOperationException("validation failure")));
        Assert.Equal(70, castle.TotalGold);

        await service.StopAsync(CancellationToken.None);
    }

    [Fact]
    public void ProductionTreasuryStateUsesPrivateCoreWriterAndSnapshotReads()
    {
        string root = FindRepositoryRoot();
        string userCastle = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Castle", "UserCastle.cs"));
        string castleConf = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Castle", "CastleConfManager.cs"));

        Assert.Contains("private int _totalGold", userCastle, StringComparison.Ordinal);
        Assert.Contains("private int _todayIncome", userCastle, StringComparison.Ordinal);
        Assert.Contains("ExecuteStateWrite(\"castle\"", userCastle, StringComparison.Ordinal);
        Assert.Contains("new CastleTreasurySnapshot(_totalGold, _todayIncome)", userCastle, StringComparison.Ordinal);
        Assert.Contains("committed = sideEffect();", userCastle, StringComparison.Ordinal);
        Assert.Contains("ApplyTreasuryLoad", castleConf, StringComparison.Ordinal);
        Assert.Contains("WriteInteger(\"Setup\", \"TotalGold\", treasury.TotalGold)", castleConf, StringComparison.Ordinal);
        Assert.Contains("WriteInteger(\"Setup\", \"TodayIncome\", treasury.TodayIncome)", castleConf, StringComparison.Ordinal);
        Assert.DoesNotContain("m_nTotalGold", castleConf, StringComparison.Ordinal);
        Assert.DoesNotContain("m_nTodayIncome", castleConf, StringComparison.Ordinal);

        string currentTest = Path.Combine(
            root,
            "tests", "GameSvr.ScriptCompatibilityTests",
            "Phase3CastleTreasuryWriterAcceptanceTests.cs");
        string[] externalReferences = Directory
            .EnumerateFiles(Path.Combine(root, "src", "GameSvr"), "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.EndsWith(Path.Combine("Castle", "UserCastle.cs"), StringComparison.OrdinalIgnoreCase))
            .Where(path => !path.Contains(Path.Combine("ScriptSystem", "ReferenceOpenMir2"), StringComparison.OrdinalIgnoreCase))
            .Concat(Directory.EnumerateFiles(
                Path.Combine(root, "tests", "GameSvr.ScriptCompatibilityTests"),
                "*.cs",
                SearchOption.AllDirectories).Where(path => !path.Equals(currentTest, StringComparison.OrdinalIgnoreCase)))
            .Where(path =>
            {
                string source = File.ReadAllText(path);
                return source.Contains("m_nTotalGold", StringComparison.Ordinal) ||
                       source.Contains("m_nTodayIncome", StringComparison.Ordinal);
            })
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
