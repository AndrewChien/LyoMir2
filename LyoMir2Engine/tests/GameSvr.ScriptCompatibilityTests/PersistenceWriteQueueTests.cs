using System.Text;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

[Collection(WorldPersistenceBoundaryCollection.Name)]
public sealed class PersistenceWriteQueueTests
{
    [Fact]
    public void AllDomainsHaveIndependentHardCapacityAndMetrics()
    {
        var options = new PersistenceWriteQueueOptions
        {
            AccountCapacity = 1,
            CharacterCapacity = 1,
            ItemCapacity = 1,
            GuildCapacity = 1,
            WorldStateCapacity = 1,
            AuditCapacity = 1,
            RankingCapacity = 1
        };
        var queues = new PersistenceWriteQueueSet(options);

        foreach (PersistenceWriteDomain domain in Enum.GetValues<PersistenceWriteDomain>())
        {
            Assert.True(queues.TryEnqueue(domain, domain + "-1", "first", new object(), out PersistenceWriteEnvelope first, out string firstReason));
            Assert.NotNull(first);
            Assert.Equal(string.Empty, firstReason);
            Assert.False(queues.TryEnqueue(domain, domain + "-2", "second", new object(), out PersistenceWriteEnvelope rejected, out string rejectionReason));
            Assert.Null(rejected);
            Assert.Contains("硬容量 1", rejectionReason, StringComparison.Ordinal);
        }

        PersistenceWriteQueueMetrics[] metrics = queues.GetAllMetrics();
        Assert.Equal(7, metrics.Length);
        Assert.Equal(7, metrics.Select(metric => metric.Domain).Distinct().Count());
        Assert.All(metrics, metric =>
        {
            Assert.Equal(1, metric.Capacity);
            Assert.Equal(1, metric.Depth);
            Assert.Equal(1, metric.HighWatermark);
            Assert.Equal(1, metric.Accepted);
            Assert.Equal(1, metric.RejectedCapacity);
            Assert.Equal(0, metric.RejectedStopped);
        });
        Assert.Equal(7, queues.PendingCount);
    }

    [Fact]
    public void StopAcceptingRejectsEveryDomainWithoutDiscardingAcceptedWrites()
    {
        var queues = new PersistenceWriteQueueSet(new PersistenceWriteQueueOptions());
        foreach (PersistenceWriteDomain domain in Enum.GetValues<PersistenceWriteDomain>())
        {
            Assert.True(queues.TryEnqueue(domain, domain + "-accepted", "accepted", new object(), out _, out _));
        }

        queues.StopAccepting();

        foreach (PersistenceWriteDomain domain in Enum.GetValues<PersistenceWriteDomain>())
        {
            Assert.False(queues.TryEnqueue(domain, domain + "-stopped", "stopped", new object(), out _, out string rejectionReason));
            Assert.Contains("停止接收", rejectionReason, StringComparison.Ordinal);
            PersistenceWriteQueueMetrics metrics = queues.GetMetrics(domain);
            Assert.False(metrics.Accepting);
            Assert.Equal(1, metrics.Depth);
            Assert.Equal(1, metrics.RejectedStopped);
        }
    }

    [Fact]
    public void FrontEngineRoutesCharacterAndAccountWritesToSeparateQueues()
    {
        var engine = new TFrontEngine(new PersistenceWriteQueueOptions
        {
            AccountCapacity = 2,
            CharacterCapacity = 2,
            ItemCapacity = 2,
            GuildCapacity = 2,
            WorldStateCapacity = 2
        });
        var save = new TSaveRcd
        {
            sAccount = "queue-account",
            sChrName = "queue-character",
            HumanRcd = new THumDataInfo()
        };

        engine.AddToSaveRcdList(save);
        engine.AddChangeGoldList("queue-gm", "queue-gold-character", 5);

        PersistenceWriteQueueMetrics[] metrics = engine.PersistenceQueueMetricsForValidation();
        Assert.Equal(1, metrics.Single(metric => metric.Domain == PersistenceWriteDomain.Character).Depth);
        Assert.Equal(1, metrics.Single(metric => metric.Domain == PersistenceWriteDomain.Account).Depth);
        Assert.Equal(0, metrics.Single(metric => metric.Domain == PersistenceWriteDomain.Item).Depth);
        Assert.Equal(0, metrics.Single(metric => metric.Domain == PersistenceWriteDomain.Guild).Depth);
        Assert.Equal(0, metrics.Single(metric => metric.Domain == PersistenceWriteDomain.WorldState).Depth);
        Assert.Equal(2, engine.PendingDbWriteCountForValidation());
    }

    [Fact]
    public void FrontEngineWorkerExecutesAccountItemGuildAndWorldDeferredWrites()
    {
        var engine = new TFrontEngine();
        var executed = new List<PersistenceWriteDomain>();
        PersistenceWriteDomain[] domains =
        {
            PersistenceWriteDomain.Account,
            PersistenceWriteDomain.Item,
            PersistenceWriteDomain.Guild,
            PersistenceWriteDomain.WorldState
        };

        foreach (PersistenceWriteDomain domain in domains)
        {
            Assert.True(engine.TryEnqueueDeferredPersistenceWrite(
                domain,
                domain + "-entity",
                "validation-write",
                () =>
                {
                    executed.Add(domain);
                    return true;
                },
                out string rejectionReason));
            Assert.Equal(string.Empty, rejectionReason);
        }

        engine.ProcessPendingDbWritesForValidation();

        Assert.Equal(domains.OrderBy(domain => domain), executed.OrderBy(domain => domain));
        Assert.Equal(0, engine.PendingDbWriteCountForValidation());
        Assert.All(engine.PersistenceQueueMetricsForValidation(), metric => Assert.Equal(0, metric.Depth));
        Assert.All(
            engine.PersistenceQueueMetricsForValidation().Where(metric => domains.Contains(metric.Domain)),
            metric => Assert.Equal(1, metric.Completed));
    }

    [Fact]
    public void SlowAuditWriteCannotBlockCriticalAccountWorker()
    {
        var engine = new TFrontEngine(new PersistenceWriteQueueOptions
        {
            AccountCapacity = 2,
            AuditCapacity = 2,
            RankingCapacity = 2
        });
        using var auditStarted = new ManualResetEventSlim(false);
        using var releaseAudit = new ManualResetEventSlim(false);
        var criticalExecuted = false;

        Assert.True(engine.TryEnqueueAuditWrite(
            "game-data",
            "slow-audit",
            () =>
            {
                auditStarted.Set();
                return releaseAudit.Wait(TimeSpan.FromSeconds(5));
            },
            out string auditRejection), auditRejection);

        engine.StartBestEffortWorkerForValidation();
        try
        {
            Assert.True(auditStarted.Wait(TimeSpan.FromSeconds(2)), "慢审计写入未在独立 worker 上启动。");
            Assert.True(engine.TryEnqueueDeferredPersistenceWrite(
                PersistenceWriteDomain.Account,
                "critical-account",
                "critical-write",
                () =>
                {
                    criticalExecuted = true;
                    return true;
                },
                out string criticalRejection), criticalRejection);

            engine.ProcessCriticalWritesForValidation();

            Assert.True(criticalExecuted);
            Assert.False(releaseAudit.IsSet);
            Assert.NotEqual(Environment.CurrentManagedThreadId, engine.LastBestEffortPersistenceThreadIdForValidation);
            Assert.Equal(0, engine.PersistenceQueueMetricsForValidation().Single(metric => metric.Domain == PersistenceWriteDomain.Account).Depth);
            Assert.Equal(1, engine.PersistenceQueueMetricsForValidation().Single(metric => metric.Domain == PersistenceWriteDomain.Audit).Depth);
        }
        finally
        {
            releaseAudit.Set();
            Assert.True(SpinWait.SpinUntil(
                () => engine.PersistenceQueueMetricsForValidation().Single(metric => metric.Domain == PersistenceWriteDomain.Audit).Depth == 0,
                TimeSpan.FromSeconds(2)));
            engine.StopWorkersForValidation();
        }
    }

    [Fact]
    public async Task SlowOrDisconnectedPersistenceCannotStopWorldTicksAndBacklogIsBounded()
    {
        var engine = new TFrontEngine(new PersistenceWriteQueueOptions
        {
            AccountCapacity = 3,
            LoadRequestCapacity = 2
        });
        using var databaseCallStarted = new ManualResetEventSlim(false);
        using var releaseDatabaseCall = new ManualResetEventSlim(false);
        UserEngine? world = null;

        Assert.True(engine.TryEnqueueDeferredPersistenceWrite(
            PersistenceWriteDomain.Account,
            "slow-db-account",
            "SlowDatabaseWrite",
            () =>
            {
                databaseCallStarted.Set();
                return releaseDatabaseCall.Wait(TimeSpan.FromSeconds(5));
            },
            out string slowRejection), slowRejection);

        engine.StartCriticalWorkerForValidation();
        try
        {
            Assert.True(databaseCallStarted.Wait(TimeSpan.FromSeconds(2)), "慢数据库故障注入未进入 critical worker。");
            Assert.True(engine.TryEnqueueDeferredPersistenceWrite(
                PersistenceWriteDomain.Account,
                "disconnected-account-1",
                "DisconnectedDatabaseWrite",
                () => false,
                out string disconnectedRejection1), disconnectedRejection1);
            Assert.True(engine.TryEnqueueDeferredPersistenceWrite(
                PersistenceWriteDomain.Account,
                "disconnected-account-2",
                "DisconnectedDatabaseWrite",
                () => false,
                out string disconnectedRejection2), disconnectedRejection2);
            Assert.False(engine.TryEnqueueDeferredPersistenceWrite(
                PersistenceWriteDomain.Account,
                "overflow-account",
                "RejectedDatabaseWrite",
                () => true,
                out string overflowRejection));
            Assert.Contains("硬容量 3", overflowRejection, StringComparison.Ordinal);

            world = new UserEngine();
            UserEngine activeWorld = world;
            Task worldTicks = Task.Run(() =>
            {
                for (var i = 0; i < 5; i++)
                {
                    activeWorld.ProcessWorldTickForValidation();
                }
            });
            Task completedWorldTicks = await Task.WhenAny(worldTicks, Task.Delay(TimeSpan.FromSeconds(2)));
            Assert.Same(worldTicks, completedWorldTicks);
            await worldTicks;
            Assert.Equal(5, activeWorld.CurrentWorldTick);
            Assert.False(releaseDatabaseCall.IsSet);

            PersistenceWriteQueueMetrics accountMetrics = engine.PersistenceQueueMetricsForValidation()
                .Single(metric => metric.Domain == PersistenceWriteDomain.Account);
            Assert.Equal(3, accountMetrics.Capacity);
            Assert.Equal(3, accountMetrics.Depth);
            Assert.Equal(1, accountMetrics.InFlight);
            Assert.Equal(3, accountMetrics.HighWatermark);
            Assert.Equal(1, accountMetrics.RejectedCapacity);

            Assert.True(engine.AddToLoadRcdList("load-1", "character-1", "127.0.0.1", false, 1, 1, 0, 1, 101, 1, 1));
            Assert.True(engine.AddToLoadRcdList("load-2", "character-2", "127.0.0.1", false, 2, 1, 0, 1, 102, 2, 1));
            Assert.False(engine.AddToLoadRcdList("load-3", "character-3", "127.0.0.1", false, 3, 1, 0, 1, 103, 3, 1));

            PersistenceLoadQueueMetrics loadMetrics = engine.LoadQueueMetricsForValidation();
            Assert.Equal(2, loadMetrics.Capacity);
            Assert.Equal(2, loadMetrics.Pending);
            Assert.Equal(2, loadMetrics.HighWatermark);
            Assert.Equal(2, loadMetrics.Accepted);
            Assert.Equal(1, loadMetrics.RejectedCapacity);

            engine.DeleteHuman(1, 101, 1, "load-1", 1);
            engine.DeleteHuman(1, 102, 2, "load-2", 2);
            loadMetrics = engine.LoadQueueMetricsForValidation();
            Assert.Equal(0, loadMetrics.Pending);
            Assert.Equal(2, loadMetrics.Completed);
        }
        finally
        {
            releaseDatabaseCall.Set();
            SpinWait.SpinUntil(
                () => engine.PersistenceQueueMetricsForValidation().Single(metric => metric.Domain == PersistenceWriteDomain.Account).Depth == 0,
                TimeSpan.FromSeconds(2));
            engine.StopWorkersForValidation();
            world?.Stop();
        }
    }

    [Fact]
    public async Task PersistenceToWorldHandoffsHaveHardCapacityAndReleaseTheirLock()
    {
        var world = new UserEngine();
        try
        {
            for (var i = 0; i < 1024; i++)
            {
                Assert.True(world.AddUserOpenInfo(new TUserOpenInfo()));
                world.sub_4AE514(new TGoldChangeInfo());
            }

            Assert.False(world.AddUserOpenInfo(new TUserOpenInfo()));
            world.sub_4AE514(new TGoldChangeInfo());

            Task<PersistenceWorldHandoffMetrics> metricsTask = Task.Run(() => world.PersistenceWorldHandoffMetricsForValidation());
            Task completedMetrics = await Task.WhenAny(metricsTask, Task.Delay(TimeSpan.FromSeconds(2)));
            Assert.Same(metricsTask, completedMetrics);
            PersistenceWorldHandoffMetrics metrics = await metricsTask;
            Assert.Equal(1024, metrics.Capacity);
            Assert.Equal(1024, metrics.LoadedCharacterPending);
            Assert.Equal(1024, metrics.GoldNotificationPending);
            Assert.Equal(1, metrics.LoadedCharacterRejected);
            Assert.Equal(1, metrics.GoldNotificationRejected);
        }
        finally
        {
            world.Stop();
        }
    }

    [Fact]
    public void LoadRequestsRejectImmediatelyAfterPersistenceStopsAccepting()
    {
        var engine = new TFrontEngine(new PersistenceWriteQueueOptions { LoadRequestCapacity = 2 });

        Assert.True(engine.AddToLoadRcdList("load-1", "character-1", "127.0.0.1", false, 1, 1, 0, 1, 101, 1, 1));
        engine.StopAcceptingPersistenceForValidation();
        Assert.False(engine.AddToLoadRcdList("load-2", "character-2", "127.0.0.1", false, 2, 1, 0, 1, 102, 2, 1));

        PersistenceLoadQueueMetrics metrics = engine.LoadQueueMetricsForValidation();
        Assert.False(metrics.Accepting);
        Assert.Equal(1, metrics.Pending);
        Assert.Equal(1, metrics.Accepted);
        Assert.Equal(1, metrics.RejectedStopped);

        engine.DeleteHuman(1, 101, 1, "load-1", 1);
        Assert.Equal(0, engine.LoadQueueMetricsForValidation().Pending);
    }

    [Fact]
    public void SameEntityKeyKeepsHeadLeaseUntilCompletionOrRetryRelease()
    {
        var queues = new PersistenceWriteQueueSet(new PersistenceWriteQueueOptions { AccountCapacity = 8 });
        Assert.True(queues.TryEnqueue(PersistenceWriteDomain.Account, "Account-A", "first", 1, out PersistenceWriteEnvelope first, out _));
        Assert.True(queues.TryEnqueue(PersistenceWriteDomain.Account, "account-a", "second", 2, out PersistenceWriteEnvelope second, out _));
        Assert.True(queues.TryEnqueue(PersistenceWriteDomain.Account, "Account-B", "independent", 3, out PersistenceWriteEnvelope independent, out _));

        Assert.True(queues.TryLeaseNext(PersistenceWriteDomain.Account, out PersistenceWriteEnvelope leasedFirst));
        Assert.Same(first, leasedFirst);
        Assert.True(queues.TryLeaseNext(PersistenceWriteDomain.Account, out PersistenceWriteEnvelope leasedIndependent));
        Assert.Same(independent, leasedIndependent);
        Assert.False(queues.TryLeaseNext(PersistenceWriteDomain.Account, out _));
        Assert.False(queues.Complete(second));

        Assert.True(queues.Complete(independent));
        Assert.False(queues.TryLeaseNext(PersistenceWriteDomain.Account, out _));
        Assert.True(queues.ReleaseForRetry(first));

        Assert.True(queues.TryLeaseNext(PersistenceWriteDomain.Account, out PersistenceWriteEnvelope retriedFirst));
        Assert.Same(first, retriedFirst);
        Assert.Equal(first.Sequence, retriedFirst.Sequence);
        Assert.True(queues.Complete(retriedFirst));
        Assert.True(queues.TryLeaseNext(PersistenceWriteDomain.Account, out PersistenceWriteEnvelope leasedSecond));
        Assert.Same(second, leasedSecond);
        Assert.True(queues.Complete(leasedSecond));

        PersistenceWriteQueueMetrics metrics = queues.GetMetrics(PersistenceWriteDomain.Account);
        Assert.Equal(0, metrics.Depth);
        Assert.Equal(0, metrics.InFlight);
        Assert.Equal(3, metrics.Completed);
        Assert.Equal(1, metrics.Retried);
    }

    [Fact]
    public void ConcurrentSameKeyProducersReceiveMonotonicQueueOrder()
    {
        const int writeCount = 128;
        var queues = new PersistenceWriteQueueSet(new PersistenceWriteQueueOptions { ItemCapacity = writeCount });

        Parallel.For(0, writeCount, index =>
        {
            Assert.True(queues.TryEnqueue(
                PersistenceWriteDomain.Item,
                "shared-item",
                "concurrent-" + index,
                index,
                out _,
                out string rejectionReason), rejectionReason);
        });

        PersistenceWriteEnvelope[] accepted = queues.Snapshot(PersistenceWriteDomain.Item);
        Assert.Equal(writeCount, accepted.Length);
        Assert.Equal(accepted.Select(item => item.Sequence).OrderBy(sequence => sequence), accepted.Select(item => item.Sequence));

        var executedSequences = new List<long>(writeCount);
        while (queues.TryLeaseNext(PersistenceWriteDomain.Item, out PersistenceWriteEnvelope envelope))
        {
            executedSequences.Add(envelope.Sequence);
            Assert.True(queues.Complete(envelope));
        }

        Assert.Equal(accepted.Select(item => item.Sequence), executedSequences);
    }

    [Fact]
    public void JournalRecoveryNewSubmissionAndStopDrainKeepSameKeyOrder()
    {
        var queues = new PersistenceWriteQueueSet(new PersistenceWriteQueueOptions { CharacterCapacity = 4 });
        Assert.True(queues.TryEnqueue(PersistenceWriteDomain.Character, "stable-account", "RecoverCharacterJournal", new object(), out PersistenceWriteEnvelope recovered, out _));
        Assert.True(queues.TryEnqueue(PersistenceWriteDomain.Character, "stable-account", "SaveCharacterSnapshot", new object(), out PersistenceWriteEnvelope current, out _));

        queues.StopAccepting();
        Assert.False(queues.TryEnqueue(PersistenceWriteDomain.Character, "stable-account", "rejected", new object(), out _, out string rejectionReason));
        Assert.Contains("停止接收", rejectionReason, StringComparison.Ordinal);

        Assert.True(queues.TryLeaseNext(PersistenceWriteDomain.Character, out PersistenceWriteEnvelope first));
        Assert.Same(recovered, first);
        Assert.False(queues.TryLeaseNext(PersistenceWriteDomain.Character, out _));
        Assert.True(queues.Complete(first));
        Assert.True(queues.TryLeaseNext(PersistenceWriteDomain.Character, out PersistenceWriteEnvelope next));
        Assert.Same(current, next);
        Assert.True(queues.Complete(next));
        Assert.False(queues.TryLeaseNext(PersistenceWriteDomain.Character, out _));
    }

    [Fact]
    public void FrontEngineDeferredWritesPreserveOrderWithinSameDomainAndKey()
    {
        var engine = new TFrontEngine();
        var executionOrder = new List<int>();
        for (var index = 0; index < 4; index++)
        {
            int captured = index;
            Assert.True(engine.TryEnqueueDeferredPersistenceWrite(
                PersistenceWriteDomain.Guild,
                "guild-100",
                "ordered-" + captured,
                () =>
                {
                    executionOrder.Add(captured);
                    return true;
                },
                out string rejectionReason), rejectionReason);
        }

        engine.ProcessPendingDbWritesForValidation();

        Assert.Equal(new[] { 0, 1, 2, 3 }, executionOrder);
        Assert.Equal(0, engine.PersistenceQueueMetricsForValidation().Single(metric => metric.Domain == PersistenceWriteDomain.Guild).Depth);
    }

    [Fact]
    public void CoalescingReplacesPendingSlotWithLatestRevisionEvenAtCapacity()
    {
        var queues = new PersistenceWriteQueueSet(new PersistenceWriteQueueOptions { CharacterCapacity = 1 });
        Assert.True(queues.TryEnqueueOrCoalesce(
            PersistenceWriteDomain.Character,
            "account-a",
            "SaveCharacterSnapshot",
            "v1",
            _ => true,
            out PersistenceWriteEnvelope first,
            out PersistenceWriteEnvelope firstSuperseded,
            out _));
        Assert.Null(firstSuperseded);

        Assert.True(queues.TryEnqueueOrCoalesce(
            PersistenceWriteDomain.Character,
            "ACCOUNT-A",
            "SaveCharacterSnapshot",
            "v2",
            _ => true,
            out PersistenceWriteEnvelope latest,
            out PersistenceWriteEnvelope superseded,
            out string rejectionReason), rejectionReason);

        Assert.Same(first, superseded);
        Assert.Equal(first.Sequence, latest.Sequence);
        Assert.Equal(2, latest.Revision);
        Assert.Equal("v2", latest.Payload);
        Assert.Equal(1, queues.GetMetrics(PersistenceWriteDomain.Character).Depth);
        Assert.Equal(2, queues.GetMetrics(PersistenceWriteDomain.Character).Accepted);
        Assert.Equal(1, queues.GetMetrics(PersistenceWriteDomain.Character).Coalesced);
        Assert.Equal(0, queues.GetMetrics(PersistenceWriteDomain.Character).RejectedCapacity);

        Assert.True(queues.TryLeaseNext(PersistenceWriteDomain.Character, out PersistenceWriteEnvelope leased));
        Assert.Same(latest, leased);
        Assert.True(queues.Complete(leased));
    }

    [Fact]
    public async Task CoalescingRevalidatesCandidateAfterPredicateRunsOutsideLock()
    {
        var queues = new PersistenceWriteQueueSet(new PersistenceWriteQueueOptions { CharacterCapacity = 2 });
        Assert.True(queues.TryEnqueueOrCoalesce(
            PersistenceWriteDomain.Character,
            "account-a",
            "SaveCharacterSnapshot",
            "v1",
            _ => true,
            out PersistenceWriteEnvelope first,
            out _,
            out _));

        using var predicateEntered = new ManualResetEventSlim(false);
        using var releasePredicate = new ManualResetEventSlim(false);
        Task<(bool Accepted, PersistenceWriteEnvelope Envelope, PersistenceWriteEnvelope Superseded, string Reason)> replacement = Task.Run(() =>
        {
            bool accepted = queues.TryEnqueueOrCoalesce(
                PersistenceWriteDomain.Character,
                "account-a",
                "SaveCharacterSnapshot",
                "v2",
                candidate =>
                {
                    Assert.Same(first, candidate);
                    predicateEntered.Set();
                    Assert.True(releasePredicate.Wait(TimeSpan.FromSeconds(10)));
                    return true;
                },
                out PersistenceWriteEnvelope envelope,
                out PersistenceWriteEnvelope superseded,
                out string reason);
            return (accepted, envelope, superseded, reason);
        });

        Assert.True(predicateEntered.Wait(TimeSpan.FromSeconds(10)));
        Assert.True(queues.TryLeaseNext(PersistenceWriteDomain.Character, out PersistenceWriteEnvelope leased));
        Assert.Same(first, leased);
        Assert.True(queues.Complete(leased));
        releasePredicate.Set();

        var result = await replacement;
        Assert.True(result.Accepted, result.Reason);
        Assert.Null(result.Superseded);
        Assert.Equal("v2", result.Envelope.Payload);
        Assert.NotEqual(first.Sequence, result.Envelope.Sequence);
        Assert.Equal(1, result.Envelope.Revision);
        Assert.Equal(1, queues.GetMetrics(PersistenceWriteDomain.Character).Depth);
        Assert.Equal(0, queues.GetMetrics(PersistenceWriteDomain.Character).Coalesced);
    }

    [Fact]
    public void InFlightSnapshotCannotBeCoalescedOrOvertaken()
    {
        var queues = new PersistenceWriteQueueSet(new PersistenceWriteQueueOptions { CharacterCapacity = 2 });
        Assert.True(queues.TryEnqueueOrCoalesce(PersistenceWriteDomain.Character, "account-a", "SaveCharacterSnapshot", "v1", _ => true, out PersistenceWriteEnvelope first, out _, out _));
        Assert.True(queues.TryLeaseNext(PersistenceWriteDomain.Character, out PersistenceWriteEnvelope leased));
        Assert.Same(first, leased);

        Assert.True(queues.TryEnqueueOrCoalesce(PersistenceWriteDomain.Character, "account-a", "SaveCharacterSnapshot", "v2", _ => true, out PersistenceWriteEnvelope second, out PersistenceWriteEnvelope superseded, out _));
        Assert.Null(superseded);
        Assert.NotEqual(first.Sequence, second.Sequence);
        Assert.Equal(2, queues.GetMetrics(PersistenceWriteDomain.Character).Depth);
        Assert.Equal(0, queues.GetMetrics(PersistenceWriteDomain.Character).Coalesced);
        Assert.False(queues.TryLeaseNext(PersistenceWriteDomain.Character, out _));

        Assert.True(queues.Complete(first));
        Assert.True(queues.TryLeaseNext(PersistenceWriteDomain.Character, out PersistenceWriteEnvelope next));
        Assert.Same(second, next);
        Assert.True(queues.Complete(next));
    }

    [Fact]
    public void FrontEngineCoalescesOnlyFreshEquivalentUnjournaledSnapshots()
    {
        DateTime capturedAtUtc = DateTime.UtcNow;
        var engine = new TFrontEngine();
        var first = CreateSaveRecord("account-a", "character-a", 100, capturedAtUtc);
        var latest = CreateSaveRecord("account-a", "character-a", 100, capturedAtUtc.AddMilliseconds(1));

        engine.AddToSaveRcdList(first);
        engine.AddToSaveRcdList(latest);

        TSaveRcd pending = Assert.Single(engine.PendingSaveRecordsForValidation());
        Assert.Same(latest, pending);
        PersistenceWriteQueueMetrics metrics = engine.PersistenceQueueMetricsForValidation().Single(metric => metric.Domain == PersistenceWriteDomain.Character);
        Assert.Equal(2, metrics.Accepted);
        Assert.Equal(1, metrics.Coalesced);
        Assert.Equal(1, metrics.Depth);

        var differentSession = CreateSaveRecord("account-a", "character-a", 101, capturedAtUtc.AddMilliseconds(2));
        engine.AddToSaveRcdList(differentSession);
        Assert.Equal(2, engine.PendingSaveRecordsForValidation().Length);
    }

    [Fact]
    public void SafeCharacterCoalescingRejectsExpiredJournaledRetriedOrOlderSnapshots()
    {
        DateTime nowUtc = DateTime.UtcNow;
        var older = CreateSaveRecord("account-a", "character-a", 100, nowUtc.AddMilliseconds(-10));
        var newer = CreateSaveRecord("account-a", "character-a", 100, nowUtc);
        var candidate = new PersistenceWriteEnvelope
        {
            Sequence = 1,
            Revision = 1,
            Domain = PersistenceWriteDomain.Character,
            EntityKey = "account-a",
            Operation = "SaveCharacterSnapshot",
            Payload = older,
            EnqueuedAtUtc = nowUtc
        };

        Assert.True(TFrontEngine.IsSafeCharacterSnapshotSupersessionForValidation(candidate, newer, nowUtc));
        Assert.False(TFrontEngine.IsSafeCharacterSnapshotSupersessionForValidation(candidate, CreateSaveRecord("account-a", "character-a", 99, nowUtc), nowUtc));
        Assert.False(TFrontEngine.IsSafeCharacterSnapshotSupersessionForValidation(candidate, CreateSaveRecord("account-a", "other", 100, nowUtc), nowUtc));
        Assert.False(TFrontEngine.IsSafeCharacterSnapshotSupersessionForValidation(candidate, CreateSaveRecord("account-a", "character-a", 100, nowUtc.AddSeconds(-1)), nowUtc));

        candidate = new PersistenceWriteEnvelope
        {
            Sequence = 1,
            Revision = 1,
            Domain = PersistenceWriteDomain.Character,
            EntityKey = "account-a",
            Operation = "SaveCharacterSnapshot",
            Payload = older,
            EnqueuedAtUtc = nowUtc.AddSeconds(-2)
        };
        Assert.False(TFrontEngine.IsSafeCharacterSnapshotSupersessionForValidation(candidate, newer, nowUtc));

        older.JournalFilePath = "already-persisted.save.json";
        candidate = new PersistenceWriteEnvelope
        {
            Sequence = 1,
            Revision = 1,
            Domain = PersistenceWriteDomain.Character,
            EntityKey = "account-a",
            Operation = "SaveCharacterSnapshot",
            Payload = older,
            EnqueuedAtUtc = nowUtc
        };
        Assert.False(TFrontEngine.IsSafeCharacterSnapshotSupersessionForValidation(candidate, newer, nowUtc));
        older.JournalFilePath = null;
        older.nReTryCount = 1;
        Assert.False(TFrontEngine.IsSafeCharacterSnapshotSupersessionForValidation(candidate, newer, nowUtc));
    }
    [Fact]
    public void ProductionFrontEngineUsesDomainQueuesInsteadOfUnboundedWriteLists()
    {
        string source = File.ReadAllText(Path.Combine(FindRepositoryRoot(), "src", "GameSvr", "Services", "FrnEngn.cs"), Encoding.UTF8);

        Assert.Contains("PersistenceWriteQueueSet", source, StringComparison.Ordinal);
        Assert.Contains("PersistenceWriteDomain.Character", source, StringComparison.Ordinal);
        Assert.Contains("PersistenceWriteDomain.Account", source, StringComparison.Ordinal);
        Assert.Contains("_bestEffortPersistenceWorker", source, StringComparison.Ordinal);
        Assert.Contains("ProcessBestEffortWriteQueues();", source, StringComparison.Ordinal);
        Assert.Contains("PersistenceWriteDomain.Audit", source, StringComparison.Ordinal);
        Assert.Contains("PersistenceWriteDomain.Ranking", source, StringComparison.Ordinal);
        Assert.Contains("TryLeaseNext(PersistenceWriteDomain.Character", source, StringComparison.Ordinal);
        Assert.Contains("TryEnqueueOrCoalesce(", source, StringComparison.Ordinal);
        Assert.Contains("PersistSaveSnapshot(SaveRcd);", source, StringComparison.Ordinal);
        Assert.Contains("ProcessAccountWriteQueue();", source, StringComparison.Ordinal);
        Assert.Contains("ReleaseForRetry(saveEnvelope);", source, StringComparison.Ordinal);
        Assert.DoesNotContain("Snapshot(PersistenceWriteDomain.Account)", source, StringComparison.Ordinal);
        Assert.DoesNotContain("m_SaveRcdList", source, StringComparison.Ordinal);
        Assert.DoesNotContain("m_SaveRcdTempList", source, StringComparison.Ordinal);
        Assert.DoesNotContain("PersistPendingSaveSnapshots", source, StringComparison.Ordinal);
        Assert.DoesNotContain("m_ChangeGoldList", source, StringComparison.Ordinal);
        Assert.Contains("LoadRequestCapacity", source, StringComparison.Ordinal);
        Assert.Contains("_pendingLoadRequests", source, StringComparison.Ordinal);
        Assert.Contains("[DB-LOAD-BACKPRESSURE]", source, StringComparison.Ordinal);

        string gateSource = File.ReadAllText(Path.Combine(FindRepositoryRoot(), "src", "GameSvr", "GameGate", "GateService.cs"), Encoding.UTF8);
        Assert.Contains("if (!M2Share.FrontEngine.AddToLoadRcdList", gateSource, StringComparison.Ordinal);

        string worldSource = File.ReadAllText(Path.Combine(FindRepositoryRoot(), "src", "GameSvr", "UsrSystem", "UsrEngn.cs"), Encoding.UTF8);
        Assert.Contains("PersistenceWorldHandoffCapacity = 1024", worldSource, StringComparison.Ordinal);
        Assert.Contains("[DB-HANDOFF-BACKPRESSURE]", worldSource, StringComparison.Ordinal);
        int goldHandoffStart = worldSource.IndexOf("public void sub_4AE514", StringComparison.Ordinal);
        int goldHandoffEnd = worldSource.IndexOf("public void ClearMonSayMsg", goldHandoffStart, StringComparison.Ordinal);
        string goldHandoff = worldSource.Substring(goldHandoffStart, goldHandoffEnd - goldHandoffStart);
        Assert.Contains("finally", goldHandoff, StringComparison.Ordinal);
        Assert.Contains("HUtil32.LeaveCriticalSection(m_LoadPlaySection)", goldHandoff, StringComparison.Ordinal);
        int worldTickStart = worldSource.IndexOf("private void ProcessWorldTick()", StringComparison.Ordinal);
        int worldTickEnd = worldSource.IndexOf("private void DrainWorldInputs()", worldTickStart, StringComparison.Ordinal);
        string worldTick = worldSource.Substring(worldTickStart, worldTickEnd - worldTickStart);
        Assert.DoesNotContain("HumDataService", worldTick, StringComparison.Ordinal);
        Assert.DoesNotContain("DBSocketConnected", worldTick, StringComparison.Ordinal);
        Assert.DoesNotContain("SaveHumRcdToDB", worldTick, StringComparison.Ordinal);

        int processStart = source.IndexOf("private void ProcessGameDate", StringComparison.Ordinal);
        int processEnd = source.IndexOf("public bool IsFull", processStart, StringComparison.Ordinal);
        string criticalWorker = source.Substring(processStart, processEnd - processStart);
        Assert.DoesNotContain("ProcessBestEffortWriteQueues", criticalWorker, StringComparison.Ordinal);

        string auditSource = File.ReadAllText(Path.Combine(FindRepositoryRoot(), "src", "GameSvr", "M2Share.cs"), Encoding.UTF8);
        Assert.Contains("TryEnqueueAuditWrite", auditSource, StringComparison.Ordinal);
        Assert.Contains("[AUDIT-BACKPRESSURE]", auditSource, StringComparison.Ordinal);
        Assert.Contains("LegacyAuditRetentionCapacity = 8192", auditSource, StringComparison.Ordinal);
    }

    private static TSaveRcd CreateSaveRecord(string account, string characterName, int sessionId, DateTime capturedAtUtc)
    {
        return new TSaveRcd
        {
            sAccount = account,
            sChrName = characterName,
            nSessionID = sessionId,
            CapturedAtUtc = capturedAtUtc,
            HumanRcd = new THumDataInfo()
        };
    }
    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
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
}
