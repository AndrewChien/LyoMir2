using System.Text;
using SystemModule;
using SystemModule.Common;

namespace GameSvr.ScriptCompatibilityTests;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class Phase3MarketAssetTransactionCollection
{
    public const string Name = "Phase3 market asset transaction";
}

[Collection(Phase3MarketAssetTransactionCollection.Name)]
public sealed class Phase3MarketAssetTransactionAcceptanceTests : IDisposable
{
    private readonly string _root;
    private readonly string? _oldMarketDirectory;
    private readonly string? _oldSaveDirectory;
    private readonly string? _oldGoldDirectory;
    private readonly TFrontEngine? _oldFrontEngine;
    private readonly DBService? _oldDataServer;

    public Phase3MarketAssetTransactionAcceptanceTests()
    {
        _root = Path.Combine(Path.GetTempPath(), "LyoMir2_MarketTx_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);
        _oldMarketDirectory = PendingMarketTransactionJournal.DirectoryOverrideForValidation;
        _oldSaveDirectory = PendingSaveJournal.DirectoryOverrideForValidation;
        _oldGoldDirectory = PendingGoldChangeJournal.DirectoryOverrideForValidation;
        _oldFrontEngine = M2Share.FrontEngine;
        _oldDataServer = M2Share.DataServer;
        PendingMarketTransactionJournal.DirectoryOverrideForValidation = Path.Combine(_root, "market");
        PendingSaveJournal.DirectoryOverrideForValidation = Path.Combine(_root, "character");
        PendingGoldChangeJournal.DirectoryOverrideForValidation = Path.Combine(_root, "gold");
        HumDataService.DbSocketConnectedOverrideForValidation = () => true;
        HumDataService.SaveOverrideForValidation = (_, _, _, _) => true;
        HumDataService.MarketAssetTransactionOverrideForValidation = _ => true;
        MarketAssetTransactionCoordinator.EnabledOverrideForValidation = () => true;
        M2Share.FrontEngine = null;
        M2Share.DataServer = null;
        DurableJournalFile.ResetMetricsForValidation();
    }

    public void Dispose()
    {
        PendingMarketTransactionJournal.DirectoryOverrideForValidation = _oldMarketDirectory;
        PendingSaveJournal.DirectoryOverrideForValidation = _oldSaveDirectory;
        PendingGoldChangeJournal.DirectoryOverrideForValidation = _oldGoldDirectory;
        HumDataService.DbSocketConnectedOverrideForValidation = null;
        HumDataService.SaveOverrideForValidation = null;
        HumDataService.MarketAssetTransactionOverrideForValidation = null;
        MarketAssetTransactionCoordinator.EnabledOverrideForValidation = null;
        M2Share.FrontEngine = _oldFrontEngine;
        M2Share.DataServer = _oldDataServer;
        DurableJournalFile.ResetMetricsForValidation();
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
        else if (File.Exists(_root))
        {
            File.Delete(_root);
        }
    }

    [Fact]
    public void IntentAndPreparedUseCriticalDurabilityAndKeepStablePayload()
    {
        MarketPersistenceTransaction transaction = CreateIntent("Purchase");
        DurableJournalMetricsSnapshot intentMetrics = DurableJournalFile.GetMetrics();
        Assert.Equal(1, intentMetrics.Writes);
        Assert.Equal(1, intentMetrics.CriticalWrites);
        Assert.Equal(MarketPersistenceTransactionState.Intent, transaction.State);

        MarketAssetTransactionPacket packet = CreatePacket(transaction);
        Assert.True(PendingMarketTransactionJournal.TryPrepare(transaction, packet, _ => { }));
        Assert.Equal(MarketPersistenceTransactionState.Prepared, transaction.State);
        Assert.True(MarketAssetTransactionHash.IsValid(packet));
        string expectedHash = packet.PayloadHash;

        DurableJournalMetricsSnapshot preparedMetrics = DurableJournalFile.GetMetrics();
        Assert.Equal(2, preparedMetrics.Writes);
        Assert.Equal(2, preparedMetrics.CriticalWrites);
        MarketPersistenceTransaction loaded = Assert.Single(PendingMarketTransactionJournal.LoadPrepared(_ => { }));
        Assert.Equal(transaction.TransactionId, loaded.TransactionId);
        Assert.Equal(expectedHash, loaded.Packet.PayloadHash);
        Assert.Equal(ProtoBufDecoder.Serialize(packet), ProtoBufDecoder.Serialize(loaded.Packet));
    }

    [Fact]
    public void IntentOnlyIsDiscardedDuringStartupScan()
    {
        CreateIntent("IntentOnly");
        Assert.Equal(1, PendingMarketTransactionJournal.PendingFileCountForValidation());

        Assert.Empty(PendingMarketTransactionJournal.LoadPrepared(_ => { }));
        Assert.Equal(0, PendingMarketTransactionJournal.PendingFileCountForValidation());
    }

    [Fact]
    public void PreparedWriteFailureRetainsPendingStateAndCanRetrySamePacket()
    {
        MarketPersistenceTransaction transaction = CreateIntent("PreparedRetry");
        string marketDirectory = PendingMarketTransactionJournal.DirectoryOverrideForValidation!;
        File.Delete(transaction.JournalFilePath);
        Directory.Delete(marketDirectory, recursive: true);
        File.WriteAllText(marketDirectory, "blocker", Encoding.UTF8);

        MarketAssetTransactionPacket packet = CreatePacket(transaction);
        Assert.False(PendingMarketTransactionJournal.TryPrepare(transaction, packet, _ => { }));
        Assert.Equal(MarketPersistenceTransactionState.PendingPreparedJournal, transaction.State);
        Assert.Same(packet, transaction.Packet);
        string expectedHash = packet.PayloadHash;

        File.Delete(marketDirectory);
        Directory.CreateDirectory(marketDirectory);
        Assert.True(PendingMarketTransactionJournal.TryPersistPrepared(transaction, _ => { }));
        MarketPersistenceTransaction loaded = Assert.Single(PendingMarketTransactionJournal.LoadPrepared(_ => { }));
        Assert.Equal(expectedHash, loaded.Packet.PayloadHash);
        Assert.Equal(transaction.TransactionId, loaded.Packet.TransactionId);
    }

    [Fact]
    public void BarrierEpochPreventsSnapshotsAcrossMarketTransactionFromCoalescing()
    {
        var engine = new TFrontEngine();
        TSaveRcd before = CreateSaveRecord("epoch-account", "epoch-character", 10);
        engine.AddToSaveRcdList(before);
        MarketPersistenceTransaction transaction = CreatePreparedAndEnqueue(engine, "EpochBarrier");
        TSaveRcd after = CreateSaveRecord("epoch-account", "epoch-character", 20);
        engine.AddToSaveRcdList(after);

        TSaveRcd[] pending = engine.PendingSaveRecordsForValidation();
        Assert.Equal(2, pending.Length);
        Assert.Equal(0, before.PersistenceBarrierEpoch);
        Assert.Equal(1, after.PersistenceBarrierEpoch);
        Assert.NotEqual(before.PersistenceBarrierEpoch, after.PersistenceBarrierEpoch);
        Assert.Equal(MarketPersistenceTransactionState.Prepared, transaction.State);
    }

    [Fact]
    public void FailedEarlierCharacterSavePreventsMarketTransactionFromOvertaking()
    {
        var events = new List<string>();
        bool saveSucceeds = false;
        HumDataService.SaveOverrideForValidation = (_, charName, _, _) =>
        {
            events.Add("save:" + charName);
            return saveSucceeds;
        };
        HumDataService.MarketAssetTransactionOverrideForValidation = packet =>
        {
            events.Add("market:" + packet.TransactionId);
            return true;
        };

        var engine = new TFrontEngine();
        engine.AddToSaveRcdList(CreateSaveRecord("earlier-account", "earlier-character", 1));
        MarketPersistenceTransaction transaction = CreatePreparedAndEnqueue(engine, "EarlierSaveBarrier");
        engine.ProcessPendingDbWritesForValidation();

        Assert.Single(events);
        Assert.StartsWith("save:", events[0], StringComparison.Ordinal);
        Assert.Equal(2, engine.SaveListCount());
        Assert.Equal(1, PendingMarketTransactionJournal.PendingFileCountForValidation());

        saveSucceeds = true;
        engine.ProcessPendingDbWritesForValidation();
        Assert.Equal(0, engine.SaveListCount());
        Assert.Equal(0, PendingMarketTransactionJournal.PendingFileCountForValidation());
        Assert.Equal(3, events.Count);
        Assert.Equal("save:earlier-character", events[1]);
        Assert.Equal("market:" + transaction.TransactionId, events[2]);
    }

    [Fact]
    public void FailedMarketTransactionBlocksLaterCharacterSaveUntilAcknowledged()
    {
        var events = new List<string>();
        bool marketSucceeds = false;
        HumDataService.MarketAssetTransactionOverrideForValidation = packet =>
        {
            events.Add("market:" + packet.TransactionId);
            return marketSucceeds;
        };
        HumDataService.SaveOverrideForValidation = (_, charName, _, _) =>
        {
            events.Add("save:" + charName);
            return true;
        };

        var engine = new TFrontEngine();
        MarketPersistenceTransaction transaction = CreatePreparedAndEnqueue(engine, "FailedMarketBarrier");
        engine.AddToSaveRcdList(CreateSaveRecord("later-account", "later-character", 1));
        engine.ProcessPendingDbWritesForValidation();

        Assert.Equal(new[] { "market:" + transaction.TransactionId }, events);
        Assert.Equal(2, engine.PendingDbWriteCountForValidation());
        Assert.Equal(1, PendingMarketTransactionJournal.PendingFileCountForValidation());

        marketSucceeds = true;
        engine.ProcessPendingDbWritesForValidation();
        Assert.Equal(
            new[]
            {
                "market:" + transaction.TransactionId,
                "market:" + transaction.TransactionId,
                "save:later-character"
            },
            events);
        Assert.Equal(0, engine.PendingDbWriteCountForValidation());
        Assert.Equal(0, PendingMarketTransactionJournal.PendingFileCountForValidation());
    }

    [Fact]
    public void StartupReplayUsesSameTransactionAndDeletesWalOnlyAfterAcknowledgement()
    {
        MarketPersistenceTransaction transaction = CreateIntent("StartupReplay");
        Assert.True(PendingMarketTransactionJournal.TryPrepare(transaction, CreatePacket(transaction), _ => { }));
        var received = new List<string>();
        HumDataService.MarketAssetTransactionOverrideForValidation = packet =>
        {
            received.Add(packet.TransactionId + ":" + packet.PayloadHash);
            return true;
        };

        Assert.True(MarketAssetTransactionCoordinator.RecoverPreparedBeforeMarketLoad());
        Assert.Equal(new[] { transaction.TransactionId + ":" + transaction.Packet.PayloadHash }, received);
        Assert.Equal(0, PendingMarketTransactionJournal.PendingFileCountForValidation());
    }

    [Fact]
    public void StartupReplayFailureKeepsWalAndRejectsMarketLoad()
    {
        MarketPersistenceTransaction transaction = CreateIntent("StartupUnavailable");
        Assert.True(PendingMarketTransactionJournal.TryPrepare(transaction, CreatePacket(transaction), _ => { }));
        HumDataService.DbSocketConnectedOverrideForValidation = () => false;

        Assert.False(MarketAssetTransactionCoordinator.RecoverPreparedBeforeMarketLoad());
        Assert.Equal(1, PendingMarketTransactionJournal.PendingFileCountForValidation());
    }

    [Fact]
    public async Task ValidationBypassRequiresExplicitScopeAndDoesNotFlowWhenExecutionContextIsSuppressed()
    {
        Assert.Null(MarketAssetTransactionCoordinator.TryBegin("Outside", 0, "test"));
        using (MarketAssetTransactionCoordinator.BeginValidationBypass())
        {
            Assert.NotNull(MarketAssetTransactionCoordinator.TryBegin("Inside", 0, "test"));
            Task<MarketPersistenceTransaction?> isolatedTask;
            using (ExecutionContext.SuppressFlow())
            {
                isolatedTask = Task.Run(() =>
                    (MarketPersistenceTransaction?)MarketAssetTransactionCoordinator.TryBegin("Isolated", 0, "test"));
            }

            MarketPersistenceTransaction? isolated = await isolatedTask;
            Assert.Null(isolated);
        }

        Assert.Null(MarketAssetTransactionCoordinator.TryBegin("Disposed", 0, "test"));
    }

    [Fact]
    public void KillSwitchRejectsNewTransactionsButStillReplaysPreparedWal()
    {
        MarketPersistenceTransaction transaction = CreateIntent("KillSwitchReplay");
        Assert.True(PendingMarketTransactionJournal.TryPrepare(transaction, CreatePacket(transaction), _ => { }));
        var received = new List<string>();
        HumDataService.MarketAssetTransactionOverrideForValidation = packet =>
        {
            received.Add(packet.TransactionId);
            return true;
        };
        MarketAssetTransactionCoordinator.EnabledOverrideForValidation = () => false;

        using (MarketAssetTransactionCoordinator.BeginValidationBypass())
        {
            Assert.Null(MarketAssetTransactionCoordinator.TryBegin("Rejected", 0, "market-character"));
        }
        Assert.True(MarketAssetTransactionCoordinator.RecoverPreparedBeforeMarketLoad());
        Assert.Equal(new[] { transaction.TransactionId }, received);
        Assert.Equal(0, PendingMarketTransactionJournal.PendingFileCountForValidation());
    }

    [Fact]
    public void ProductionPathsUseUnifiedTransactionsAndStartupReplaysBeforeMarketRead()
    {
        string root = FindRepositoryRoot();
        string sale = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Players", "TPlayObject.Sale.cs"), Encoding.UTF8);
        string commonDb = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "DataStores", "CommonDB.cs"), Encoding.UTF8);
        string journal = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Services", "PendingMarketTransactionJournal.cs"), Encoding.UTF8);

        Assert.DoesNotContain("SaveSellOffItemList", sale, StringComparison.Ordinal);
        foreach (string operation in new[]
        {
            "Purchase",
            "SellerProceeds",
            "SellerWithdrawal",
            "BuyerCancelDirectedPurchase",
            "CreateListing",
            "HeroM2CreateListings",
            "HeroM2SellerWithdrawal",
            "HeroM2StopSellerWithdrawal"
        })
        {
            Assert.Contains('"' + operation + '"', sale, StringComparison.Ordinal);
        }

        Assert.Contains("JournalDurability.CriticalTransaction", journal, StringComparison.Ordinal);
        int legacyRecovery = commonDb.IndexOf("RecoverPendingSellOffSnapshotJournal();", StringComparison.Ordinal);
        int transactionReplay = commonDb.IndexOf("RecoverPreparedBeforeMarketLoad()", StringComparison.Ordinal);
        int openMarket = commonDb.IndexOf("if (!Open())", transactionReplay, StringComparison.Ordinal);
        Assert.True(legacyRecovery >= 0 && transactionReplay > legacyRecovery && openMarket > transactionReplay);
    }

    [Fact]
    public void ProductionMarketActionsPreserveIntentCommitPrepareAndResponseOrder()
    {
        string root = FindRepositoryRoot();
        string source = File.ReadAllText(
            Path.Combine(root, "src", "GameSvr", "Players", "TPlayObject.Sale.cs"),
            Encoding.UTF8);

        string sellerWithdrawal = ExtractMethod(
            source,
            "private void ClientCancelSellOffIng(",
            "private void ClientBuyCancelSellOff(");
        AssertOrdered(
            sellerWithdrawal,
            "MarketAssetTransactionCoordinator.TryBegin(",
            "TryCommitSellerWithdrawal",
            "RestoreDealOffAssets",
            "MarketAssetTransactionCoordinator.TryPrepare(",
            "取消寄售成功!");

        string purchase = ExtractMethod(
            source,
            "private void ClientBuySellOffItme(",
            "private void GetSellOffGlod(");
        AssertOrdered(
            purchase,
            "MarketAssetTransactionCoordinator.TryBegin(",
            "TryTakeUserShopCurrency",
            "TryCommitPurchase",
            "RestoreDealOffAssets",
            "MarketAssetTransactionCoordinator.TryPrepare(",
            "Grobal2.RM_SELLOFFBUY_OK");

        string createListing = ExtractMethod(
            source,
            "private void ClientSellOffEnd(",
            "private void SellOffCancel(");
        AssertOrdered(
            createListing,
            "MarketAssetTransactionCoordinator.TryBegin(",
            "SellOffMarket.Add(DealOffInfo)",
            "m_nGold -= diamondDebit",
            "MarketAssetTransactionCoordinator.TryPrepare(",
            "Grobal2.RM_SELLOFFEND_OK");
    }

    [Fact]
    public void HeroM2MarketActionsUseAtomicBatchAndCommitBeforeAssetReturn()
    {
        string root = FindRepositoryRoot();
        string source = File.ReadAllText(
            Path.Combine(root, "src", "GameSvr", "Players", "TPlayObject.Sale.cs"),
            Encoding.UTF8);

        string heroDelete = ExtractMethod(
            source,
            "internal bool HeroM2DelUserItemFromScript(",
            "internal bool HeroM2StartShopStallFromScript(");
        AssertOrdered(
            heroDelete,
            "MarketAssetTransactionCoordinator.TryBegin(",
            "TryCommitSellerWithdrawal",
            "RestoreDealOffAssets",
            "MarketAssetTransactionCoordinator.TryPrepare(");

        string heroStart = ExtractMethod(
            source,
            "internal bool HeroM2StartShopStallFromScript(",
            "internal bool HeroM2StopShopStallFromScript(");
        Assert.Contains("SellOffMarket.AddRange(pendingListings)", heroStart, StringComparison.Ordinal);
        Assert.DoesNotContain("SellOffMarket.Add(pendingListing)", heroStart, StringComparison.Ordinal);
        AssertOrdered(
            heroStart,
            "MarketAssetTransactionCoordinator.TryBegin(",
            "SellOffMarket.AddRange(pendingListings)",
            "m_SellOffItemList.Clear()",
            "MarketAssetTransactionCoordinator.TryPrepare(");

        string heroStop = ExtractMethod(
            source,
            "internal bool HeroM2StopShopStallFromScript(",
            "private static bool DealOffContainsItemName(");
        AssertOrdered(
            heroStop,
            "MarketAssetTransactionCoordinator.TryBegin(",
            "TryCommitSellerWithdrawal",
            "RestoreDealOffAssets",
            "MarketAssetTransactionCoordinator.TryPrepare(");
    }

    private MarketPersistenceTransaction CreatePreparedAndEnqueue(TFrontEngine engine, string operation)
    {
        MarketPersistenceTransaction transaction = CreateIntent(operation);
        Assert.True(engine.TryEnqueueMarketPersistenceTransaction(transaction, out string rejection), rejection);
        Assert.True(PendingMarketTransactionJournal.TryPrepare(transaction, CreatePacket(transaction), _ => { }));
        return transaction;
    }

    private static TSaveRcd CreateSaveRecord(string account, string character, int gold)
    {
        THumDataInfo human = CreateHuman(account, character, gold);
        return new TSaveRcd
        {
            sAccount = account,
            sChrName = character,
            nSessionID = 1,
            HumanRcd = human,
            CapturedAtUtc = DateTime.UtcNow
        };
    }

    private MarketPersistenceTransaction CreateIntent(string operation)
    {
        return PendingMarketTransactionJournal.TryCreateIntent(operation, 1, new[] { "market-character" }, _ => { })
            ?? throw new InvalidOperationException("无法创建市场事务 Intent。");
    }

    private static MarketAssetTransactionPacket CreatePacket(MarketPersistenceTransaction transaction)
    {
        return new MarketAssetTransactionPacket
        {
            TransactionId = transaction.TransactionId,
            CreatedUtcTicks = transaction.CreatedUtc.Ticks,
            Operation = transaction.Operation,
            Characters = new[]
            {
                new MarketCharacterSnapshotPacket
                {
                    Account = "market-account",
                    CharacterName = "market-character",
                    HumanData = CreateHuman("market-account", "market-character", 100)
                }
            },
            Listings = Array.Empty<MarketListingSnapshotPacket>()
        };
    }

    private static THumDataInfo CreateHuman(string account, string character, int gold)
    {
        var human = new THumDataInfo();
        human.Data.Initialization();
        human.Header.sAccount = account;
        human.Header.sName = character;
        human.Data.sAccount = account;
        human.Data.sCharName = character;
        human.Data.sCurMap = "0";
        human.Data.sHomeMap = "0";
        human.Data.nGold = gold;
        Fill(human.Data.HumItems, () => new TUserItem());
        Fill(human.Data.BagItems, () => new TUserItem());
        Fill(human.Data.StorageItems, () => new TUserItem());
        Fill(human.Data.Magic, () => new TMagicRcd());
        return human;
    }

    private static void Fill<T>(T[] values, Func<T> factory) where T : class
    {
        for (var index = 0; index < values.Length; index++)
        {
            values[index] ??= factory();
        }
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

        throw new DirectoryNotFoundException("未找到 LyoMir2.sln 所在仓库根目录。");
    }

    private static string ExtractMethod(string source, string startSignature, string nextSignature)
    {
        int start = source.IndexOf(startSignature, StringComparison.Ordinal);
        int end = source.IndexOf(nextSignature, start + startSignature.Length, StringComparison.Ordinal);
        Assert.True(start >= 0 && end > start);
        return source[start..end];
    }

    private static void AssertOrdered(string source, params string[] markers)
    {
        int previous = -1;
        foreach (string marker in markers)
        {
            int current = source.IndexOf(marker, previous + 1, StringComparison.Ordinal);
            Assert.True(current > previous, $"未按预期顺序找到标记: {marker}");
            previous = current;
        }
    }
}
