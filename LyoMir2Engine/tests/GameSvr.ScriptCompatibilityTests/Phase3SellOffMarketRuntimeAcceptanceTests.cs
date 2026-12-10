using System.Collections.Concurrent;
using System.Reflection;
using GameSvr.Runtime;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class Phase3SellOffMarketRuntimeAcceptanceTests
{
    [Fact]
    public void DedicatedWriterSerializesProductionMutationsAndStopsCleanly()
    {
        using var market = new SellOffMarketRuntimeService(
            new SellOffMarketWriterOptions(true, 64, TimeSpan.FromSeconds(5)));
        int callerThread = Environment.CurrentManagedThreadId;
        market.StartWriter();

        Parallel.For(0, 32, _ => market.Add(new TDealOffInfo()));

        SellOffMarketWriterMetrics running = market.WriterMetrics;
        Assert.True(running.Enabled);
        Assert.Equal(1, running.Running);
        Assert.NotEqual(0, running.WriterThreadId);
        Assert.NotEqual(callerThread, running.WriterThreadId);
        Assert.Equal(32, running.Enqueued);
        Assert.Equal(32, running.Drained);
        Assert.Equal(0, running.Pending);
        Assert.Equal(32, market.Count);

        Assert.True(market.StopWriter());
        SellOffMarketWriterMetrics stopped = market.WriterMetrics;
        Assert.Equal(0, stopped.Running);
        Assert.Equal(0, stopped.WriterThreadId);
        Assert.Equal(0, stopped.StopTimeouts);

        market.Add(new TDealOffInfo());
        Assert.Equal(33, market.Count);
        Assert.Equal(32, market.WriterMetrics.Enqueued);
    }

    [Fact]
    public async Task DedicatedWriterRejectsWhenBoundedQueueIsFullAndContinuesAfterFailure()
    {
        using var market = new SellOffMarketRuntimeService(
            new SellOffMarketWriterOptions(true, 1, TimeSpan.FromSeconds(5)));
        using var entered = new ManualResetEventSlim(false);
        using var release = new ManualResetEventSlim(false);
        market.StartWriter();

        Task first = Task.Run(() => Assert.True(market.TryExecuteWriterCommandForValidation(() =>
        {
            entered.Set();
            Assert.True(release.Wait(TimeSpan.FromSeconds(5)));
        })));
        Assert.True(entered.Wait(TimeSpan.FromSeconds(5)));

        Task second = Task.Run(() => Assert.True(
            market.TryExecuteWriterCommandForValidation(() => { })));
        Assert.True(SpinWait.SpinUntil(
            () => market.WriterMetrics.Pending == 1,
            TimeSpan.FromSeconds(5)));
        Assert.False(market.TryExecuteWriterCommandForValidation(() => { }));

        release.Set();
        await Task.WhenAll(first, second).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(1, market.WriterMetrics.Rejected);

        Assert.Throws<InvalidOperationException>(() =>
            market.TryExecuteWriterCommandForValidation(
                () => throw new InvalidOperationException("expected market failure")));
        market.Add(new TDealOffInfo());

        SellOffMarketWriterMetrics metrics = market.WriterMetrics;
        Assert.Equal(1, metrics.Failed);
        Assert.Equal(0, metrics.Pending);
        Assert.Single(market);
    }

    [Fact]
    public async Task DedicatedWriterAddsBatchAsOneCommandOrRejectsItWithoutPartialMutation()
    {
        using var market = new SellOffMarketRuntimeService(
            new SellOffMarketWriterOptions(true, 1, TimeSpan.FromSeconds(5)));
        using var entered = new ManualResetEventSlim(false);
        using var release = new ManualResetEventSlim(false);
        market.StartWriter();

        Task blocking = Task.Run(() => Assert.True(market.TryExecuteWriterCommandForValidation(() =>
        {
            entered.Set();
            Assert.True(release.Wait(TimeSpan.FromSeconds(5)));
        })));
        Assert.True(entered.Wait(TimeSpan.FromSeconds(5)));

        Task queued = Task.Run(() => Assert.True(
            market.TryExecuteWriterCommandForValidation(() => { })));
        Assert.True(SpinWait.SpinUntil(
            () => market.WriterMetrics.Pending == 1,
            TimeSpan.FromSeconds(5)));

        var rejectedBatch = Enumerable.Range(0, 4)
            .Select(_ => new TDealOffInfo())
            .ToArray();
        Assert.Throws<InvalidOperationException>(() => market.AddRange(rejectedBatch));
        Assert.Empty(market);

        release.Set();
        await Task.WhenAll(blocking, queued).WaitAsync(TimeSpan.FromSeconds(5));

        var acceptedBatch = Enumerable.Range(0, 4)
            .Select(_ => new TDealOffInfo())
            .ToArray();
        long enqueuedBefore = market.WriterMetrics.Enqueued;
        market.AddRange(acceptedBatch);

        Assert.Equal(enqueuedBefore + 1, market.WriterMetrics.Enqueued);
        Assert.Equal(4, market.Count);
        Assert.Equal(4, acceptedBatch.Select(item => item.ListingId).Distinct().Count());
        Assert.All(acceptedBatch, item => Assert.True(item.ListingId > 0));
    }

    [Fact]
    public async Task DedicatedWriterDoesNotDisposeOrBypassWhileTimedOutStopIsStillDraining()
    {
        using var market = new SellOffMarketRuntimeService(
            new SellOffMarketWriterOptions(true, 4, TimeSpan.FromMilliseconds(25)));
        using var entered = new ManualResetEventSlim(false);
        using var release = new ManualResetEventSlim(false);
        market.StartWriter();

        Task command = Task.Run(() => Assert.True(market.TryExecuteWriterCommandForValidation(() =>
        {
            entered.Set();
            Assert.True(release.Wait(TimeSpan.FromSeconds(5)));
        })));
        Assert.True(entered.Wait(TimeSpan.FromSeconds(5)));

        Assert.False(market.StopWriter());
        Assert.Throws<InvalidOperationException>(() => market.Add(new TDealOffInfo()));
        Assert.NotEqual(0, market.WriterMetrics.WriterThreadId);

        release.Set();
        await command.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.True(SpinWait.SpinUntil(
            () => market.WriterMetrics.WriterThreadId == 0,
            TimeSpan.FromSeconds(5)));
        Assert.True(market.StopWriter());

        market.Add(new TDealOffInfo());
        Assert.Single(market);
        Assert.Equal(1, market.WriterMetrics.StopTimeouts);
        Assert.Equal(0, market.WriterMetrics.Pending);
    }

    [Fact]
    public async Task GlobalDomainLifecycleOwnsTheDedicatedMarketWriter()
    {
        using var service = new GlobalDomainRuntimeService(
            new GlobalDomainRuntimeOptions(16, TimeSpan.FromHours(1), 16),
            marketWriterOptions: new SellOffMarketWriterOptions(
                true,
                16,
                TimeSpan.FromSeconds(5)));

        await service.StartAsync(CancellationToken.None);
        service.Market.Add(new TDealOffInfo());
        Assert.Equal(1, service.Market.WriterMetrics.Running);
        Assert.Equal(1, service.Market.WriterMetrics.Enqueued);

        await service.StopAsync(CancellationToken.None);
        Assert.Equal(0, service.Market.WriterMetrics.Running);
        Assert.Equal(0, service.Market.WriterMetrics.Pending);
        Assert.Equal(0, service.Market.WriterMetrics.StopTimeouts);
    }

    [Fact]
    public void ReplaceAllPublishesExactlyTheReplacementItems()
    {
        var market = new SellOffMarketRuntimeService();
        var first = new TDealOffInfo();
        var second = new TDealOffInfo();

        market.Add(new TDealOffInfo());
        market.ReplaceAll(new[] { first, second });

        Assert.Equal(2, market.Count);
        Assert.Same(first, market[0]);
        Assert.Same(second, market[1]);
    }

    [Fact]
    public void EnumerationUsesAStableStructuralSnapshot()
    {
        var market = new SellOffMarketRuntimeService();
        var first = new TDealOffInfo();
        var second = new TDealOffInfo();
        market.ReplaceAll(new[] { first, second });

        using IEnumerator<TDealOffInfo> enumerator = market.GetEnumerator();
        market.Clear();
        market.Add(new TDealOffInfo());

        var observed = new List<TDealOffInfo>();
        while (enumerator.MoveNext())
        {
            observed.Add(enumerator.Current);
        }

        Assert.Equal(new[] { first, second }, observed);
    }

    [Fact]
    public void ConcurrentStructuralOperationsRemainConsistent()
    {
        var market = new SellOffMarketRuntimeService();
        var items = Enumerable.Range(0, 2_048).Select(_ => new TDealOffInfo()).ToArray();
        var failures = new ConcurrentQueue<Exception>();

        Parallel.ForEach(items, item =>
        {
            try
            {
                market.Add(item);
                _ = market.Count;
                _ = market.Snapshot();
            }
            catch (Exception exception)
            {
                failures.Enqueue(exception);
            }
        });

        Assert.Empty(failures);
        Assert.Equal(items.Length, market.Count);
        Parallel.ForEach(items, item => Assert.True(market.Remove(item)));
        Assert.Empty(market);
    }

    [Fact]
    public void CompatibilityViewRestoresItsCreationSnapshot()
    {
        var market = new SellOffMarketRuntimeService();
        var original = new TDealOffInfo();
        market.Add(original);
        IList<TDealOffInfo> compatibilityView = market.CreateCompatibilityView();

        market.ReplaceAll(new[] { new TDealOffInfo(), new TDealOffInfo() });

        Assert.True(market.TryRestoreCompatibilityView(compatibilityView));
        Assert.Single(market);
        Assert.Same(original, market[0]);
    }

    [Fact]
    public void ListingsReceiveUniquePersistentIdsAndInitialRevision()
    {
        var market = new SellOffMarketRuntimeService();
        var first = new TDealOffInfo();
        var duplicate = new TDealOffInfo { ListingId = 42, Revision = 7 };
        var duplicateAgain = new TDealOffInfo { ListingId = 42, Revision = 3 };

        market.Add(first);
        market.Add(duplicate);
        market.Add(duplicateAgain);

        Assert.True(first.ListingId > 0);
        Assert.Equal(1, first.Revision);
        Assert.Equal(42, duplicate.ListingId);
        Assert.Equal(7, duplicate.Revision);
        Assert.NotEqual(duplicate.ListingId, duplicateAgain.ListingId);
        Assert.Equal(3, duplicateAgain.Revision);
        Assert.Equal(3, market.Select(item => item.ListingId).Distinct().Count());
    }

    [Fact]
    public void ConcurrentPurchaseReservationHasExactlyOneWinner()
    {
        var market = new SellOffMarketRuntimeService();
        var deal = new TDealOffInfo
        {
            sDealCharName = "seller",
            sBuyCharName = "*",
            nSellGold = 2_000,
            N = 0
        };
        market.Add(deal);
        var winners = new ConcurrentQueue<SellOffPurchaseReservation>();

        Parallel.For(0, 64, index =>
        {
            if (market.TryReservePurchase(deal.ListingId, 1, "buyer-" + index, out var reservation))
            {
                winners.Enqueue(reservation);
            }
        });

        SellOffPurchaseReservation winner = Assert.Single(winners);
        Assert.Equal(4, deal.N);
        Assert.Equal(2, deal.Revision);
        Assert.Equal(winner.BuyerName, deal.sReservedBuyerName);
        Assert.False(market.TryReservePurchase(deal.ListingId, 1, "late-buyer", out _));
        Assert.True(market.TryCancelPurchase(winner));
        Assert.Equal(0, deal.N);
        Assert.Equal(3, deal.Revision);
        Assert.Equal("*", deal.sBuyCharName);
        Assert.Equal(2_000, deal.nSellGold);
        Assert.Equal(string.Empty, deal.sReservationId);
    }

    [Fact]
    public void PurchaseCommitRequiresExactReservationAndAdvancesRevision()
    {
        var market = new SellOffMarketRuntimeService();
        var deal = new TDealOffInfo
        {
            sDealCharName = "seller",
            sBuyCharName = "buyer",
            nSellGold = 3_000,
            N = 0
        };
        market.Add(deal);
        Assert.True(market.TryReservePurchase(deal.ListingId, deal.Revision, "buyer", out var reservation));
        var stale = reservation with { ReservationId = Guid.NewGuid() };

        Assert.False(market.TryCommitPurchase(stale, 2, 2_900));
        Assert.False(market.TryCommitPurchase(reservation, 3, 2_900));
        Assert.True(market.TryCommitPurchase(reservation, 2, 2_900));

        Assert.Equal(2, deal.N);
        Assert.Equal(3, deal.Revision);
        Assert.Equal("buyer", deal.sBuyCharName);
        Assert.Equal(2_900, deal.nSellGold);
        Assert.Equal(string.Empty, deal.sReservationId);
        Assert.False(market.TryCancelPurchase(reservation));
    }

    [Fact]
    public void DirectedBuyerCancellationRequiresExactIdentityAndRevision()
    {
        var market = new SellOffMarketRuntimeService();
        var deal = new TDealOffInfo
        {
            sDealCharName = "seller",
            sBuyCharName = "buyer",
            N = 0
        };
        market.Add(deal);

        Assert.False(market.TryCancelDirectedPurchase(
            deal.ListingId,
            deal.Revision + 1,
            "seller",
            "buyer"));
        Assert.False(market.TryCancelDirectedPurchase(
            deal.ListingId,
            deal.Revision,
            "wrong-seller",
            "buyer"));
        Assert.True(market.TryCancelDirectedPurchase(
            deal.ListingId,
            deal.Revision,
            "seller",
            "buyer"));
        Assert.Equal(3, deal.N);
        Assert.Equal(2, deal.Revision);
        Assert.False(market.TryCancelDirectedPurchase(
            deal.ListingId,
            1,
            "seller",
            "buyer"));
    }

    [Fact]
    public void SellerWithdrawalReservationRestoresOrRemovesOnlyTheExactListing()
    {
        var market = new SellOffMarketRuntimeService();
        var deal = new TDealOffInfo
        {
            sDealCharName = "seller",
            sBuyCharName = "buyer",
            nSellGold = 2_000,
            N = 3
        };
        market.Add(deal);

        Assert.True(market.TryReserveSellerWithdrawal(
            deal.ListingId,
            deal.Revision,
            "seller",
            out SellOffSellerActionReservation first));
        Assert.Equal(4, deal.N);
        Assert.Equal(3, first.PreviousState);
        Assert.False(market.TryReserveSellerWithdrawal(
            deal.ListingId,
            deal.Revision,
            "seller",
            out _));
        Assert.True(market.TryCancelSellerAction(first));
        Assert.Equal(3, deal.N);
        Assert.Equal("buyer", deal.sBuyCharName);
        Assert.Equal(2_000, deal.nSellGold);
        Assert.Equal(string.Empty, deal.sReservationId);

        Assert.True(market.TryReserveSellerWithdrawal(
            deal.ListingId,
            deal.Revision,
            "seller",
            out SellOffSellerActionReservation second));
        Assert.False(market.TryCommitSellerWithdrawal(first));
        Assert.True(market.TryCommitSellerWithdrawal(second));
        Assert.Empty(market);
    }

    [Fact]
    public void ConcurrentSellerProceedsReservationHasOneWinnerAndCommitsStateTwo()
    {
        var market = new SellOffMarketRuntimeService();
        var deal = new TDealOffInfo
        {
            sDealCharName = "seller",
            sBuyCharName = "buyer",
            nSellGold = 1_900,
            N = 1
        };
        market.Add(deal);
        var winners = new ConcurrentQueue<SellOffSellerActionReservation>();

        Parallel.For(0, 64, _ =>
        {
            if (market.TryReserveSellerProceeds(
                    deal.ListingId,
                    1,
                    "seller",
                    out SellOffSellerActionReservation reservation))
            {
                winners.Enqueue(reservation);
            }
        });

        SellOffSellerActionReservation winner = Assert.Single(winners);
        Assert.Equal(1, winner.PreviousState);
        Assert.Equal(4, deal.N);
        Assert.True(market.TryCommitSellerProceeds(winner));
        Assert.Equal(2, deal.N);
        Assert.Equal(3, deal.Revision);
        Assert.Equal(string.Empty, deal.sReservationId);
        Assert.False(market.TryCommitSellerProceeds(winner));
    }

    [Fact]
    public void CompletedListingRemovalRequiresExactRevisionAndParticipant()
    {
        var market = new SellOffMarketRuntimeService();
        var deal = new TDealOffInfo
        {
            sDealCharName = "seller",
            sBuyCharName = "buyer",
            N = 2,
            Revision = 7
        };
        market.Add(deal);

        Assert.False(market.TryRemoveCompletedListing(
            deal.ListingId,
            6,
            "seller",
            SellOffCompletedParticipant.Seller));
        Assert.False(market.TryRemoveCompletedListing(
            deal.ListingId,
            7,
            "buyer",
            SellOffCompletedParticipant.Seller));
        Assert.True(market.TryRemoveCompletedListing(
            deal.ListingId,
            7,
            "buyer",
            SellOffCompletedParticipant.Buyer));
        Assert.Empty(market);
    }

    [Fact]
    public void SellOffSnapshotJournalClonePreservesListingAndReservationIdentity()
    {
        var source = new TDealOffInfo
        {
            ListingId = 77,
            Revision = 12,
            sDealCharName = "seller",
            sBuyCharName = "buyer",
            nSellGold = 2_345,
            nMoneyType = 4,
            N = 4,
            sReservationId = "reservation-id",
            sReservedBuyerName = "reserved-buyer",
            nReservedPreviousState = 1,
            nReservedSellGold = 2_500,
            sReservedBuyCharName = "original-buyer",
            UseItems = new[]
            {
                new SystemModule.TUserItem
                {
                    MakeIndex = 901,
                    wIndex = 17,
                    btValue = new byte[] { 1, 2, 3 }
                }
            }
        };
        MethodInfo? cloneMethod = typeof(PendingSellOffSnapshotJournal).GetMethod(
            "CloneDealOffInfo",
            BindingFlags.Static | BindingFlags.NonPublic);

        var clone = Assert.IsType<TDealOffInfo>(cloneMethod!.Invoke(null, new object[] { source }));

        Assert.Equal(source.ListingId, clone.ListingId);
        Assert.Equal(source.Revision, clone.Revision);
        Assert.Equal(source.N, clone.N);
        Assert.Equal(source.sReservationId, clone.sReservationId);
        Assert.Equal(source.sReservedBuyerName, clone.sReservedBuyerName);
        Assert.Equal(source.nReservedPreviousState, clone.nReservedPreviousState);
        Assert.Equal(source.nReservedSellGold, clone.nReservedSellGold);
        Assert.Equal(source.sReservedBuyCharName, clone.sReservedBuyCharName);
        Assert.NotSame(source.UseItems, clone.UseItems);
        Assert.NotSame(source.UseItems[0], clone.UseItems[0]);
        Assert.NotSame(source.UseItems[0].btValue, clone.UseItems[0].btValue);
    }

    [Fact]
    public void VersionedDealPayloadPreservesIdentityAndRecoversInterruptedReservation()
    {
        var original = new TDealOffInfo
        {
            ListingId = 73,
            Revision = 8,
            sDealCharName = "seller",
            sBuyCharName = "buyer",
            nSellGold = 4_000,
            N = 0,
            UseItems = new[] { new SystemModule.TUserItem { MakeIndex = 901, wIndex = 17 } }
        };
        string activeJson = SellOffSnapshotJson.SerializeDeal(original);
        var activeCopy = new TDealOffInfo
        {
            sDealCharName = original.sDealCharName,
            sBuyCharName = original.sBuyCharName,
            nSellGold = original.nSellGold,
            N = original.N
        };

        SellOffSnapshotJson.ApplyDealPayload(activeJson, activeCopy);

        Assert.Equal(73, activeCopy.ListingId);
        Assert.Equal(8, activeCopy.Revision);
        Assert.Equal(901, Assert.Single(activeCopy.UseItems).MakeIndex);
        Assert.Equal(901, Assert.Single(SellOffSnapshotJson.DeserializeUserItems(activeJson)).MakeIndex);

        var market = new SellOffMarketRuntimeService();
        market.Add(activeCopy);
        Assert.True(market.TryReservePurchase(73, 8, "buyer", out _));
        string reservedJson = SellOffSnapshotJson.SerializeDeal(activeCopy);
        var recovered = new TDealOffInfo { N = 4 };
        SellOffSnapshotJson.ApplyDealPayload(reservedJson, recovered);

        var restartedMarket = new SellOffMarketRuntimeService();
        restartedMarket.Add(recovered);

        Assert.Equal(0, recovered.N);
        Assert.Equal(10, recovered.Revision);
        Assert.Equal("buyer", recovered.sBuyCharName);
        Assert.Equal(4_000, recovered.nSellGold);
        Assert.Equal(string.Empty, recovered.sReservationId);
    }

    [Fact]
    public void LegacySellOffMemberIsACompatibilityPropertyRatherThanMutableStaticField()
    {
        const BindingFlags publicStatic = BindingFlags.Public | BindingFlags.Static;

        Assert.Null(typeof(M2Share).GetField("sSellOffItemList", publicStatic));
        PropertyInfo? property = typeof(M2Share).GetProperty("sSellOffItemList", publicStatic);
        Assert.NotNull(property);
        Assert.Equal(typeof(IList<TDealOffInfo>), property.PropertyType);
    }

    [Fact]
    public void ProductionBusinessCodeUsesTheOwnedMarketService()
    {
        string root = FindRepositoryRoot();
        string[] allowed =
        {
            "src/GameSvr/M2Share.cs",
            "src/GameSvr/DatabasePendingSaveDrainValidationScenarios.cs"
        };
        string[] offenders = Directory.EnumerateFiles(Path.Combine(root, "src", "GameSvr"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
            .Where(file => File.ReadAllText(file).Contains("M2Share.sSellOffItemList", StringComparison.Ordinal))
            .Select(file => Path.GetRelativePath(root, file).Replace('\\', '/'))
            .Where(path => !allowed.Contains(path, StringComparer.Ordinal))
            .ToArray();

        Assert.Empty(offenders);
    }

    [Fact]
    public void ProductionPurchaseFlowUsesReservationStateMachine()
    {
        string root = FindRepositoryRoot();
        string source = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Players", "TPlayObject.Sale.cs"));
        int start = source.IndexOf("private void ClientBuySellOffItme", StringComparison.Ordinal);
        int end = source.IndexOf("private void GetSellOffGlod", start, StringComparison.Ordinal);

        Assert.True(start >= 0 && end > start);
        string method = source[start..end];
        Assert.Contains("SellOffMarket.Snapshot()", method, StringComparison.Ordinal);
        Assert.Contains("SellOffMarket.TryReservePurchase", method, StringComparison.Ordinal);
        Assert.Contains("SellOffMarket.TryCommitPurchase", method, StringComparison.Ordinal);
        Assert.Contains("SellOffMarket.TryCancelPurchase", method, StringComparison.Ordinal);
        Assert.DoesNotContain("dealOffInfo.N = 4", method, StringComparison.Ordinal);
        Assert.DoesNotContain("dealOffInfo.N = 0", method, StringComparison.Ordinal);
        Assert.DoesNotContain("dealOffInfo.N = 1", method, StringComparison.Ordinal);
        Assert.DoesNotContain("dealOffInfo.N = 2", method, StringComparison.Ordinal);

        string sellerWithdrawal = ExtractMethod(
            source,
            "private void ClientCancelSellOffIng(",
            "private void ClientBuyCancelSellOff(");
        Assert.Contains("TryReserveSellerWithdrawal", sellerWithdrawal, StringComparison.Ordinal);
        Assert.Contains("TryCommitSellerWithdrawal", sellerWithdrawal, StringComparison.Ordinal);
        Assert.DoesNotContain("DealOffInfo.N = 4", sellerWithdrawal, StringComparison.Ordinal);

        string buyerCancellation = ExtractMethod(
            source,
            "private void ClientBuyCancelSellOff(",
            "private void ClientBuySellOffItme(");
        Assert.Contains("TryCancelDirectedPurchase", buyerCancellation, StringComparison.Ordinal);
        Assert.DoesNotContain("dealOffInfo.N = 3", buyerCancellation, StringComparison.Ordinal);

        string sellerProceeds = ExtractMethod(
            source,
            "private void GetSellOffGlod(",
            "private void ClientCancelSellOff(");
        Assert.Contains("TryReserveSellerProceeds", sellerProceeds, StringComparison.Ordinal);
        Assert.Contains("TryCommitSellerProceeds", sellerProceeds, StringComparison.Ordinal);
        Assert.DoesNotContain("dealOffInfo.N = 2", sellerProceeds, StringComparison.Ordinal);

        string journal = File.ReadAllText(Path.Combine(
            root,
            "src", "GameSvr",
            "Services",
            "PendingSellOffSnapshotJournal.cs"));
        Assert.Contains("ListingId = source.ListingId", journal, StringComparison.Ordinal);
        Assert.Contains("Revision = source.Revision", journal, StringComparison.Ordinal);
        Assert.Contains("sReservationId = source.sReservationId", journal, StringComparison.Ordinal);

        string completedCleanup = ExtractMethod(
            source,
            "private void UpdateSellOffInfo(",
            "private void ClientAddSellOffItem(");
        Assert.Contains("SellOffMarket.Snapshot()", completedCleanup, StringComparison.Ordinal);
        Assert.Contains("TryRemoveCompletedListing", completedCleanup, StringComparison.Ordinal);
        Assert.DoesNotContain("SellOffMarket.RemoveAt", completedCleanup, StringComparison.Ordinal);

        string heroM2Delete = ExtractMethod(
            source,
            "internal bool HeroM2DelUserItemFromScript(",
            "internal bool HeroM2StartShopStallFromScript(");
        Assert.Contains("TryReserveSellerWithdrawal", heroM2Delete, StringComparison.Ordinal);
        Assert.Contains("TryCommitSellerWithdrawal", heroM2Delete, StringComparison.Ordinal);
        Assert.DoesNotContain("SellOffMarket.RemoveAt", heroM2Delete, StringComparison.Ordinal);

        string heroM2Stop = ExtractMethod(
            source,
            "internal bool HeroM2StopShopStallFromScript(",
            "private static bool DealOffContainsItemName(");
        Assert.Contains("TryReserveSellerWithdrawal", heroM2Stop, StringComparison.Ordinal);
        Assert.Contains("TryCommitSellerWithdrawal", heroM2Stop, StringComparison.Ordinal);
        Assert.DoesNotContain("SellOffMarket.RemoveAt", heroM2Stop, StringComparison.Ordinal);
    }

    [Fact]
    public void ProductionGlobalDomainLifecycleStartsAndStopsMarketWriter()
    {
        string root = FindRepositoryRoot();
        string runtime = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Runtime", "GlobalDomainRuntimeService.cs"));
        string writer = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Runtime", "SellOffMarketWriter.cs"));
        string market = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Runtime", "SellOffMarketRuntimeService.cs"));

        Assert.Contains("SellOffMarketWriterOptions.FromEnvironment", runtime, StringComparison.Ordinal);
        Assert.Contains("Market.StartWriter();", runtime, StringComparison.Ordinal);
        Assert.Contains("Market.StopWriter();", runtime, StringComparison.Ordinal);
        Assert.Contains("Channel.CreateBounded<IMarketWriteCommand>", writer, StringComparison.Ordinal);
        Assert.Contains("SingleReader = true", writer, StringComparison.Ordinal);
        Assert.Contains("LYOMIR2_GLOBAL_MARKET_WRITER_MODE", writer, StringComparison.Ordinal);
        Assert.Contains("TryDispatchRequiredWrite", market, StringComparison.Ordinal);
        Assert.Contains("TryDispatchOptionalWrite", market, StringComparison.Ordinal);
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

    private static string ExtractMethod(string source, string startSignature, string nextSignature)
    {
        int start = source.IndexOf(startSignature, StringComparison.Ordinal);
        int end = source.IndexOf(nextSignature, start + startSignature.Length, StringComparison.Ordinal);
        Assert.True(start >= 0 && end > start);
        return source[start..end];
    }
}
