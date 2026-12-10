namespace GameSvr.Runtime
{
    using GameSvr.Scripting;
    using GameSvr.Simulation;
    using SystemModule;

    internal static class GlobalDomainRuntimeValidationScenarios
    {
        public static int Validate(Action<string> log)
        {
            log ??= _ => { };
            try
            {
                ValidateBoundedQueueAndManualDrain();
                ValidateWorldDomainCommandHandoff();
                ValidateDedicatedSingleWriter();
                ValidateFailureIsolation();
                ValidateSynchronousStateWrites();
                ValidatePostCommitDispatcher();
                ValidateGuildRegistryWriter();
                ValidateGuildRosterWriter();
                ValidateGuildLoadWriter();
                ValidateGuildBackupWriter();
                ValidateGuildRelationsWriter();
                ValidateGuildDynamicVariablesWriter();
                ValidateCastleTreasuryWriter();
                ValidateCastleOwnershipWriter();
                ValidateCastleWarStateWriter();
                ValidateCastleDefenseSnapshots();
                ValidateDedicatedMarketWriter();
                ValidatePublishedRankingSnapshots();
                log("[GlobalDomainValidation] OK bounded queues, bounded world-domain handoff, synchronous state writes, post-commit dispatch, guild registry, roster loading and backup, relations, dynamic-variable, castle treasury, ownership, war-state and castle defense layout/runtime snapshots, dedicated global and market writers with seller-action reservations, stable read snapshots and exact completed cleanup, failure isolation, draining shutdown and ranking snapshots passed.");
                return 0;
            }
            catch (Exception ex)
            {
                log("[GlobalDomainValidation] FAIL " + ex);
                return 1;
            }
        }

        private static void ValidateBoundedQueueAndManualDrain()
        {
            using var service = new GlobalDomainRuntimeService(
                new GlobalDomainRuntimeOptions(2, TimeSpan.FromHours(1), 16),
                maintenanceAction: () => { });

            Require(service.TryEnqueueCommand("validation", "one", () => { }), "first command should be accepted.");
            Require(service.TryEnqueueCommand("validation", "two", () => { }), "second command should be accepted.");
            Require(!service.TryEnqueueCommand("validation", "overflow", () => { }), "third command should be rejected by capacity.");

            var before = service.Metrics;
            Require(before.Pending == 2, "pending count should reflect accepted commands.");
            Require(before.Rejected == 1, "rejected count should include overflow command.");
            Require(service.DrainForValidation(16) == 2, "manual drain should process both accepted commands.");

            var after = service.Metrics;
            Require(after.Pending == 0, "pending count should return to zero after drain.");
            Require(after.Drained == 2, "drained count should include both accepted commands.");
        }

        private static void ValidateWorldDomainCommandHandoff()
        {
            using var buffer = new WorldCommandBuffer(
                inputCapacity: 1,
                outputCapacity: 1,
                maxOutputBytes: 16,
                domainCommandCapacity: 2);
            var drained = new List<WorldDomainCommand>();
            var executed = new List<string>();
            int failures = 0;

            Require(buffer.TryEnqueueDomainCommand(
                7,
                "castle",
                "failing",
                () => throw new InvalidOperationException("validation failure")),
                "first world-domain command should be accepted.");
            Require(buffer.TryEnqueueDomainCommand(
                8,
                "castle",
                "following",
                () => executed.Add("following")),
                "second world-domain command should be accepted.");
            Require(!buffer.TryEnqueueDomainCommand(
                9,
                "castle",
                "overflow",
                () => executed.Add("overflow")),
                "world-domain command beyond capacity should be rejected.");

            int count = buffer.DrainDomainCommands(8, command =>
            {
                drained.Add(command);
                try
                {
                    command.Action();
                }
                catch
                {
                    failures++;
                }
            });
            Require(count == 2, "world-domain drain count mismatch.");
            Require(drained[0].Sequence == 1 && drained[1].Sequence == 2,
                "world-domain FIFO sequence mismatch.");
            Require(failures == 1, "world-domain failure should be isolated.");
            Require(executed.Count == 1 && executed[0] == "following",
                "world-domain drain should continue after a failed action.");
            Require(buffer.DomainCommandCount == 0,
                "world-domain pending count should return to zero.");

            buffer.Stop();
            Require(buffer.IsStopped, "world-domain buffer should expose stopped state.");
            Require(!buffer.TryEnqueueDomainCommand(10, "castle", "stopped", () => { }),
                "stopped world-domain buffer should reject commands.");
            Require(buffer.DomainCommandCount == 0,
                "stopped world-domain buffer should retain no pending commands.");
        }

        private static void ValidateDedicatedSingleWriter()
        {
            using var service = new GlobalDomainRuntimeService(
                new GlobalDomainRuntimeOptions(64, TimeSpan.FromHours(1), 64),
                maintenanceAction: () => { });
            using var completed = new ManualResetEventSlim(false);
            var callerThreadId = Environment.CurrentManagedThreadId;
            var writerThreadId = 0;
            var executed = 0;

            service.StartAsync(CancellationToken.None).GetAwaiter().GetResult();
            for (var i = 0; i < 32; i++)
            {
                Require(service.TryEnqueueCommand("validation", "single-writer", () =>
                {
                    var currentThreadId = Environment.CurrentManagedThreadId;
                    var observed = Interlocked.CompareExchange(ref writerThreadId, currentThreadId, 0);
                    if (observed != 0 && observed != currentThreadId)
                    {
                        throw new InvalidOperationException("global domain commands crossed writer threads.");
                    }

                    if (Interlocked.Increment(ref executed) == 32)
                    {
                        completed.Set();
                    }
                }), "single writer command should be accepted.");
            }

            Require(completed.Wait(TimeSpan.FromSeconds(5)), "single writer commands did not complete in time.");
            var runningMetrics = service.Metrics;
            service.StopAsync(CancellationToken.None).GetAwaiter().GetResult();

            var metrics = service.Metrics;
            Require(executed == 32, "single writer command count mismatch.");
            Require(writerThreadId != 0, "writer thread should be captured.");
            Require(writerThreadId != callerThreadId, "commands should not execute on caller thread.");
            Require(runningMetrics.WriterThreadId == writerThreadId, "metrics should expose the dedicated writer thread while running.");
            Require(metrics.WriterThreadId == 0, "writer thread metrics should clear after shutdown.");
        }

        private static void ValidateFailureIsolation()
        {
            using var service = new GlobalDomainRuntimeService(
                new GlobalDomainRuntimeOptions(16, TimeSpan.FromHours(1), 16),
                maintenanceAction: () => { });
            using var completed = new ManualResetEventSlim(false);
            var executedAfterFailure = 0;

            service.StartAsync(CancellationToken.None).GetAwaiter().GetResult();
            Require(service.TryEnqueueCommand("validation", "throw", () => throw new InvalidOperationException("validation failure")), "throwing command should be accepted.");
            Require(service.TryEnqueueCommand("validation", "after-throw", () =>
            {
                Interlocked.Increment(ref executedAfterFailure);
                completed.Set();
            }), "command after failure should be accepted.");

            Require(completed.Wait(TimeSpan.FromSeconds(5)), "command after failure did not run.");
            service.StopAsync(CancellationToken.None).GetAwaiter().GetResult();

            var metrics = service.Metrics;
            Require(metrics.Failed >= 1, "failure count should record the throwing command.");
            Require(executedAfterFailure == 1, "worker should continue after a command failure.");
        }

        private static void ValidateDedicatedMarketWriter()
        {
            using var market = new SellOffMarketRuntimeService(
                new SellOffMarketWriterOptions(true, 1, TimeSpan.FromSeconds(5)));
            using var entered = new ManualResetEventSlim(false);
            using var release = new ManualResetEventSlim(false);
            int callerThreadId = Environment.CurrentManagedThreadId;
            int writerThreadId = 0;
            market.StartWriter();

            Task first = Task.Run(() => Require(
                market.TryExecuteWriterCommandForValidation(() =>
                {
                    writerThreadId = Environment.CurrentManagedThreadId;
                    entered.Set();
                    Require(release.Wait(TimeSpan.FromSeconds(5)), "market writer release timed out.");
                }),
                "first market writer command should be accepted."));
            Require(entered.Wait(TimeSpan.FromSeconds(5)), "market writer did not start the first command.");

            Task second = Task.Run(() => Require(
                market.TryExecuteWriterCommandForValidation(() => { }),
                "second market writer command should be accepted."));
            Require(
                SpinWait.SpinUntil(() => market.WriterMetrics.Pending == 1, TimeSpan.FromSeconds(5)),
                "market writer queue did not reach its bounded capacity.");
            Require(
                !market.TryExecuteWriterCommandForValidation(() => { }),
                "market writer should reject a command beyond capacity.");

            release.Set();
            Task.WhenAll(first, second).WaitAsync(TimeSpan.FromSeconds(5)).GetAwaiter().GetResult();
            try
            {
                market.TryExecuteWriterCommandForValidation(
                    () => throw new InvalidOperationException("expected market validation failure"));
                throw new InvalidOperationException("market writer should propagate command failures.");
            }
            catch (InvalidOperationException ex) when (ex.Message == "expected market validation failure")
            {
            }

            market.Add(new TDealOffInfo());
            var directed = new TDealOffInfo
            {
                sDealCharName = "validation-seller",
                sBuyCharName = "validation-buyer",
                N = 0
            };
            market.Add(directed);
            Require(
                market.TryCancelDirectedPurchase(
                    directed.ListingId,
                    directed.Revision,
                    directed.sDealCharName,
                    directed.sBuyCharName),
                "directed market purchase cancellation should commit on the market writer.");
            Require(directed.N == 3 && directed.Revision == 2,
                "directed market purchase cancellation state mismatch.");

            var proceeds = new TDealOffInfo
            {
                sDealCharName = "proceeds-seller",
                sBuyCharName = "proceeds-buyer",
                nSellGold = 900,
                N = 1
            };
            market.Add(proceeds);
            Require(
                market.TryReserveSellerProceeds(
                    proceeds.ListingId,
                    proceeds.Revision,
                    proceeds.sDealCharName,
                    out SellOffSellerActionReservation proceedsReservation),
                "seller proceeds should reserve on the market writer.");
            Require(market.TryCommitSellerProceeds(proceedsReservation),
                "seller proceeds reservation should commit.");
            Require(proceeds.N == 2 && proceeds.Revision == 3,
                "seller proceeds committed state mismatch.");
            Require(
                !market.TryRemoveCompletedListing(
                    proceeds.ListingId,
                    proceeds.Revision - 1,
                    proceeds.sDealCharName,
                    SellOffCompletedParticipant.Seller),
                "stale completed-listing cleanup should be rejected.");
            Require(
                market.TryRemoveCompletedListing(
                    proceeds.ListingId,
                    proceeds.Revision,
                    proceeds.sDealCharName,
                    SellOffCompletedParticipant.Seller),
                "exact completed-listing cleanup should commit on the market writer.");

            var withdrawal = new TDealOffInfo
            {
                sDealCharName = "withdrawal-seller",
                sBuyCharName = "*",
                N = 0
            };
            market.Add(withdrawal);
            Require(
                market.TryReserveSellerWithdrawal(
                    withdrawal.ListingId,
                    withdrawal.Revision,
                    withdrawal.sDealCharName,
                    out SellOffSellerActionReservation withdrawalReservation),
                "seller withdrawal should reserve on the market writer.");
            Require(market.TryCommitSellerWithdrawal(withdrawalReservation),
                "seller withdrawal reservation should remove the exact listing.");
            Require(market.StopWriter(), "market writer should drain and stop within the deadline.");

            SellOffMarketWriterMetrics metrics = market.WriterMetrics;
            Require(writerThreadId != 0, "market writer thread should be captured.");
            Require(writerThreadId != callerThreadId, "market writes should not run on the caller thread.");
            Require(metrics.WriterThreadId == 0, "market writer thread should clear after shutdown.");
            Require(metrics.Pending == 0, "market writer should drain all accepted commands.");
            Require(metrics.Rejected == 1, "market writer should record the bounded rejection.");
            Require(metrics.Failed == 1, "market writer should isolate and record command failure.");
            Require(metrics.StopTimeouts == 0, "market writer should stop without a timeout.");
            Require(market.Count == 2, "market writer should continue after failure, seller actions and exact cleanup.");
        }

        private static void ValidateSynchronousStateWrites()
        {
            using var service = new GlobalDomainRuntimeService(
                new GlobalDomainRuntimeOptions(64, TimeSpan.FromHours(1), 64),
                maintenanceAction: () => { },
                stateWriterEnabled: true);
            int callerThreadId = Environment.CurrentManagedThreadId;

            int beforeStartThread = service.ExecuteStateWrite(
                "validation",
                "before-start",
                () => Environment.CurrentManagedThreadId);
            Require(beforeStartThread == callerThreadId, "state writes before Host start should use the compatibility path.");

            service.StartAsync(CancellationToken.None).GetAwaiter().GetResult();
            int writerThreadId = service.ExecuteStateWrite(
                "validation",
                "running",
                () => Environment.CurrentManagedThreadId);
            Require(writerThreadId != callerThreadId, "running state writes should execute on the global Writer.");
            Require(writerThreadId == service.Metrics.WriterThreadId, "state write thread should match Writer metrics.");

            try
            {
                service.ExecuteStateWrite<int>(
                    "validation",
                    "failure",
                    () => throw new InvalidOperationException("expected state write failure"));
                throw new InvalidOperationException("state write should propagate failures.");
            }
            catch (InvalidOperationException ex) when (ex.Message == "expected state write failure")
            {
            }

            int afterFailure = service.ExecuteStateWrite("validation", "after-failure", () => 42);
            Require(afterFailure == 42, "state Writer should continue after a failed command.");
            service.StopAsync(CancellationToken.None).GetAwaiter().GetResult();

            int afterStopThread = service.ExecuteStateWrite(
                "validation",
                "after-stop",
                () => Environment.CurrentManagedThreadId);
            Require(afterStopThread == callerThreadId, "state writes after complete shutdown should use the compatibility path.");
        }

        private static void ValidatePostCommitDispatcher()
        {
            using var service = new GlobalDomainRuntimeService(
                new GlobalDomainRuntimeOptions(16, TimeSpan.FromHours(1), 16),
                maintenanceAction: () => { },
                stateWriterEnabled: true);
            using var entered = new ManualResetEventSlim(false);
            using var release = new ManualResetEventSlim(false);
            using var completed = new ManualResetEventSlim(false);
            int postCommitThreadId = 0;

            service.StartAsync(CancellationToken.None).GetAwaiter().GetResult();
            service.EnqueuePostCommit("validation", "blocked-effect", () =>
            {
                postCommitThreadId = Environment.CurrentManagedThreadId;
                entered.Set();
                Require(release.Wait(TimeSpan.FromSeconds(5)), "post-commit validation effect timed out.");
            });
            Require(entered.Wait(TimeSpan.FromSeconds(5)), "post-commit validation effect did not start.");

            int writerThreadId = service.ExecuteStateWrite(
                "validation",
                "while-effect-blocked",
                () => Environment.CurrentManagedThreadId);
            Require(writerThreadId != postCommitThreadId, "post-commit effects must not execute on the state Writer.");
            Require(writerThreadId == service.Metrics.WriterThreadId, "state Writer should remain responsive while an effect is blocked.");
            service.EnqueuePostCommit(
                "validation",
                "expected-failure",
                () => throw new InvalidOperationException("expected post-commit validation failure"));
            service.EnqueuePostCommit("validation", "after-failure", completed.Set);
            release.Set();
            Require(completed.Wait(TimeSpan.FromSeconds(5)), "post-commit dispatcher did not continue after failure.");

            Require(
                SpinWait.SpinUntil(() => service.PostCommitMetrics.Pending == 0, TimeSpan.FromSeconds(5)),
                "post-commit dispatcher did not drain.");
            GlobalPostCommitMetrics running = service.PostCommitMetrics;
            Require(running.ThreadId == postCommitThreadId, "post-commit metrics should expose its dedicated thread.");
            Require(running.Enqueued == 3, "post-commit enqueue count mismatch.");
            Require(running.Drained == 3, "post-commit drain count mismatch.");
            Require(running.Failed == 1, "post-commit failure count mismatch.");
            service.StopAsync(CancellationToken.None).GetAwaiter().GetResult();
            Require(service.PostCommitMetrics.ThreadId == 0, "post-commit thread should clear after shutdown.");
        }

        private static void ValidateGuildRegistryWriter()
        {
            using var service = new GlobalDomainRuntimeService(
                new GlobalDomainRuntimeOptions(128, TimeSpan.FromHours(1), 128),
                maintenanceAction: () => { },
                stateWriterEnabled: true);
            var manager = new AssociationManager(service);
            service.StartAsync(CancellationToken.None).GetAwaiter().GetResult();

            Association[] guilds = Enumerable.Range(0, 32)
                .Select(index => CreateValidationGuild("registry-" + index))
                .ToArray();
            Parallel.ForEach(guilds, guild => Require(
                manager.TryAddGuildForValidation(guild),
                "unique guild should be accepted."));
            int duplicateSuccesses = 0;
            Parallel.For(0, 16, _ =>
            {
                if (manager.TryAddGuildForValidation(CreateValidationGuild("duplicate")))
                {
                    Interlocked.Increment(ref duplicateSuccesses);
                }
            });

            Require(duplicateSuccesses == 1, "only one duplicate guild name should be accepted.");
            Require(manager.GetGuildsSnapshot().Count == 33, "guild registry snapshot count mismatch.");
            Parallel.ForEach(guilds, guild => Require(
                manager.TryRemoveGuildForValidation(guild),
                "registered guild should be removable."));
            Require(manager.GetGuildsSnapshot().Count == 1, "guild registry removal snapshot mismatch.");
            Require(service.Metrics.Pending == 0, "guild registry Writer should have no pending commands.");
            service.StopAsync(CancellationToken.None).GetAwaiter().GetResult();
        }

        private static Association CreateValidationGuild(string name)
        {
            var guild = (Association)System.Runtime.CompilerServices.RuntimeHelpers
                .GetUninitializedObject(typeof(Association));
            guild.sGuildName = name;
            return guild;
        }

        private static void ValidateGuildRosterWriter()
        {
            using var service = new GlobalDomainRuntimeService(
                new GlobalDomainRuntimeOptions(128, TimeSpan.FromHours(1), 128),
                maintenanceAction: () => { },
                stateWriterEnabled: true);
            var guild = new Association("roster-validation", service);
            service.StartAsync(CancellationToken.None).GetAwaiter().GetResult();

            Parallel.For(0, 32, index => Require(
                guild.TryAddMemberForValidation("member-" + index),
                "unique guild member should be accepted."));
            int duplicateSuccesses = 0;
            Parallel.For(0, 16, _ =>
            {
                if (guild.TryAddMemberForValidation("duplicate"))
                {
                    Interlocked.Increment(ref duplicateSuccesses);
                }
            });

            GuildRosterSnapshot beforeRemoval = guild.GetRosterSnapshot();
            Require(duplicateSuccesses == 1, "only one duplicate guild member should be accepted.");
            Require(beforeRemoval.MemberCount == 33, "guild roster snapshot count mismatch.");
            Parallel.For(0, 16, index => Require(
                guild.TryRemoveMemberForValidation("member-" + index),
                "registered guild member should be removable."));
            Require(guild.GetRosterSnapshot().MemberCount == 17, "guild roster removal count mismatch.");
            Require(beforeRemoval.MemberCount == 33, "published guild roster snapshot should remain detached.");
            Require(
                guild.TryRenameMember("member-16", "renamed-member", null) == GuildMemberRenameResult.Renamed,
                "guild member rename should commit on the Writer.");
            Require(
                guild.MoveMemberToRank("member-17", null, 1, "Chief"),
                "guild rank move should commit on the Writer.");
            Require(
                guild.ChangeChief("renamed-member", null, "Chief", "Member", retainSecondaryChief: false),
                "guild chief replacement should commit on the Writer.");
            Require(guild.GetChiefName() == "renamed-member", "guild chief snapshot mismatch.");
            GuildRosterSnapshot beforeRankUpdate = guild.GetRosterSnapshot();
            var onlineChief = (TPlayObject)System.Runtime.CompilerServices.RuntimeHelpers
                .GetUninitializedObject(typeof(TPlayObject));
            onlineChief.m_sCharName = "renamed-member";
            var rankUpdate = new GuildRosterUpdateCandidate(
                beforeRankUpdate.Ranks.Select((rank, rankIndex) =>
                    new GuildRankUpdateCandidate(
                        rank.RankNo,
                        rankIndex == 0 ? rank.RankName + "-validated" : rank.RankName,
                        rank.Members.Select(member => new GuildMemberUpdateCandidate(
                                member.MemberName,
                                string.Equals(
                                    member.MemberName,
                                    "renamed-member",
                                    StringComparison.OrdinalIgnoreCase)
                                    ? onlineChief
                                    : member.PlayObject))
                            .ToArray()))
                    .ToArray());
            Require(
                guild.ApplyRosterUpdateCandidateForValidation(rankUpdate) == 0,
                "guild rank update candidate should commit as one Writer command.");
            Require(
                guild.ApplyRosterUpdateCandidateForValidation(rankUpdate) == -1,
                "unchanged guild rank update candidate should be rejected.");
            Require(
                beforeRankUpdate.Ranks[0].RankName == "Chief",
                "published guild roster snapshot should remain detached after rank update.");
            Require(service.Metrics.Pending == 0, "guild roster Writer should have no pending commands.");
            service.StopAsync(CancellationToken.None).GetAwaiter().GetResult();
        }

        private static void ValidateGuildRelationsWriter()
        {
            using var service = new GlobalDomainRuntimeService(
                new GlobalDomainRuntimeOptions(128, TimeSpan.FromHours(1), 128),
                maintenanceAction: () => { },
                stateWriterEnabled: true);
            var guild = new Association("relations-validation", service);
            var ally = new Association("relations-ally", service);
            var warTarget = new Association("relations-war-target", service);
            service.StartAsync(CancellationToken.None).GetAwaiter().GetResult();

            guild.UpdateNoticesForValidation(new[] { "notice-one", "notice-two" });
            GuildRelationsSnapshot beforeRelations = guild.GetRelationsSnapshot();
            Require(guild.TryAddAllyForValidation(ally), "guild ally should be committed by the Writer.");
            Require(
                guild.UpsertWarFromMirror(warTarget, 100, 10),
                "guild war should be committed by the Writer.");
            guild.StartTeamFight();
            Parallel.For(0, 16, index => guild.AddTeamFightMember("contest-member-" + index));

            GuildRelationsSnapshot published = guild.GetRelationsSnapshot();
            Require(published.Notices.Count == 2, "guild notices snapshot count mismatch.");
            Require(published.Allies.Count == 1, "guild allies snapshot count mismatch.");
            Require(published.Wars.Count == 1, "guild wars snapshot count mismatch.");
            Require(published.ContestMembers.Count == 16, "guild contest members snapshot count mismatch.");
            Require(beforeRelations.Allies.Count == 0, "published guild relations snapshot should remain detached.");
            Require(guild.ExpireWars(111).ExpiredGuilds.Count == 1, "expired guild war should be removed by the Writer.");
            Require(guild.GetRelationsSnapshot().Wars.Count == 0, "expired guild war should leave the snapshot.");
            Require(service.Metrics.Pending == 0, "guild relations Writer should have no pending commands.");
            service.StopAsync(CancellationToken.None).GetAwaiter().GetResult();
        }

        private static void ValidateGuildLoadWriter()
        {
            using var service = new GlobalDomainRuntimeService(
                new GlobalDomainRuntimeOptions(64, TimeSpan.FromHours(1), 64),
                maintenanceAction: () => { },
                stateWriterEnabled: true);
            var guild = new Association("load-validation", service);
            var ally = new Association("load-validation-ally", service);
            var enemy = new Association("load-validation-enemy", service);
            service.StartAsync(CancellationToken.None).GetAwaiter().GetResult();
            Require(guild.TryAddMemberForValidation("old-member"), "initial load validation member should be accepted.");
            GuildRosterSnapshot beforeLoad = guild.GetRosterSnapshot();
            var onlineChief = (TPlayObject)System.Runtime.CompilerServices.RuntimeHelpers
                .GetUninitializedObject(typeof(TPlayObject));
            onlineChief.m_sCharName = "loaded-chief";
            var candidate = new GuildLoadCandidate(
                new[] { "loaded-notice" },
                new[] { new GuildWarLoadCandidate(enemy, 100, 200) },
                new[] { ally },
                new[]
                {
                    new GuildRankUpdateCandidate(
                        1,
                        "LoadedChief",
                        new[] { new GuildMemberUpdateCandidate("loaded-chief", onlineChief) })
                });

            guild.ApplyGuildLoadCandidateForValidation(candidate);
            guild.ApplyGuildConfigurationCandidateForValidation(
                new GuildConfigurationLoadCandidate(1, 2, 3, 4, 5, 6));
            Require(guild.GetChiefName() == "loaded-chief", "loaded guild chief snapshot mismatch.");
            Require(beforeLoad.MemberCount == 1, "pre-load guild roster snapshot should remain detached.");
            Require(guild.GetRelationsSnapshot().Notices.Count == 1, "loaded guild notice snapshot mismatch.");
            Require(guild.GetRelationsSnapshot().Allies.Count == 1, "loaded guild ally snapshot mismatch.");
            Require(guild.GetRelationsSnapshot().Wars.Count == 1, "loaded guild war snapshot mismatch.");
            Require(guild.BuildPoint == 1 && guild.Experience == 6, "loaded guild configuration mismatch.");
            Require(service.Metrics.Pending == 0, "guild load Writer should have no pending commands.");
            service.StopAsync(CancellationToken.None).GetAwaiter().GetResult();
        }

        private static void ValidateGuildBackupWriter()
        {
            using var service = new GlobalDomainRuntimeService(
                new GlobalDomainRuntimeOptions(64, TimeSpan.FromHours(1), 64),
                maintenanceAction: () => { },
                stateWriterEnabled: true);
            var guild = new Association("backup-validation", service);
            var ally = new Association("backup-validation-ally", service);
            var enemy = new Association("backup-validation-enemy", service);
            service.StartAsync(CancellationToken.None).GetAwaiter().GetResult();

            Require(guild.TryAddMemberForValidation("backup-member"), "backup member should be accepted.");
            guild.UpdateNoticesForValidation(new[] { "backup-notice" });
            Require(guild.TryAddAllyForValidation(ally), "backup ally should be accepted.");
            Require(guild.UpsertWarFromMirror(enemy, 100, 200), "backup war should be accepted.");
            guild.StartTeamFight();
            guild.AddTeamFightMember("backup-contest-member");
            Require(
                guild.TryDeclareDynamicVariable("backup-variable", VarType.Integer, 7, "7"),
                "backup dynamic variable should be accepted.");

            GuildRosterSnapshot rosterBefore = guild.GetRosterSnapshot();
            GuildRelationsSnapshot relationsBefore = guild.GetRelationsSnapshot();
            GuildDynamicVariablesSnapshot variablesBefore = guild.GetDynamicVariablesSnapshot();
            GuildBackupCommitResult commit = guild.CommitGuildBackupForValidation();

            Require(ReferenceEquals(commit.RosterBefore, rosterBefore), "backup should return the published roster.");
            Require(ReferenceEquals(commit.RelationsBefore, relationsBefore), "backup should return the published relations.");
            Require(ReferenceEquals(commit.DynamicVariablesBefore, variablesBefore), "backup should return the published variables.");
            Require(commit.RosterBefore.MemberCount == 1, "backup roster should retain the cleared member.");
            Require(commit.RelationsBefore.Notices.Count == 1, "backup relations should retain notices.");
            Require(commit.RelationsBefore.Allies.Count == 1, "backup relations should retain allies.");
            Require(commit.RelationsBefore.Wars.Count == 1, "backup relations should retain wars.");
            Require(commit.RelationsBefore.ContestMembers.Count == 1, "backup relations should retain contest members.");
            Require(commit.DynamicVariablesBefore.Variables.Count == 1, "backup should retain dynamic variables.");
            Require(commit.RosterAfter.MemberCount == 0, "backup should publish an empty roster.");
            Require(commit.RelationsAfter.Notices.Count == 0, "backup should publish empty relations.");
            Require(commit.DynamicVariablesAfter.Variables.Count == 0, "backup should publish empty variables.");
            Require(guild.GetRosterSnapshot().MemberCount == 0, "guild roster should be empty after backup commit.");
            Require(guild.GetRelationsSnapshot().Wars.Count == 0, "guild wars should be empty after backup commit.");
            Require(guild.GetDynamicVariablesSnapshot().Variables.Count == 0, "guild variables should be empty after backup commit.");
            Require(service.Metrics.Pending == 0, "guild backup Writer should have no pending commands.");
            service.StopAsync(CancellationToken.None).GetAwaiter().GetResult();
        }

        private static void ValidateGuildDynamicVariablesWriter()
        {
            using var service = new GlobalDomainRuntimeService(
                new GlobalDomainRuntimeOptions(128, TimeSpan.FromHours(1), 128),
                maintenanceAction: () => { },
                stateWriterEnabled: true);
            var guild = new Association("dynamic-variable-validation", service);
            service.StartAsync(CancellationToken.None).GetAwaiter().GetResult();

            Parallel.For(0, 32, index => Require(
                guild.TryDeclareDynamicVariable(
                    "dynamic-" + index,
                    VarType.Integer,
                    index,
                    index.ToString()),
                "unique guild dynamic variable should be accepted."));
            Require(
                guild.TryDeclareDynamicVariable("counter", VarType.Integer, 0, "0"),
                "guild counter should be declared.");
            GuildDynamicVariablesSnapshot beforeUpdate = guild.GetDynamicVariablesSnapshot();
            Parallel.For(0, 32, _ => Require(
                guild.CalculateDynamicVariable("counter", '+', 1, "1")
                    == GuildDynamicVariableCalculationResult.Updated,
                "guild counter update should commit on the Writer."));

            GuildDynamicVariablesSnapshot published = guild.GetDynamicVariablesSnapshot();
            Require(published.Variables.Count == 33, "guild dynamic variables snapshot count mismatch.");
            Require(
                published.Variables["counter"].IntegerValue == 32,
                "guild dynamic variable calculation mismatch.");
            Require(
                beforeUpdate.Variables["counter"].IntegerValue == 0,
                "published guild dynamic variables snapshot should remain detached.");
            Require(service.Metrics.Pending == 0, "guild dynamic variables Writer should have no pending commands.");
            service.StopAsync(CancellationToken.None).GetAwaiter().GetResult();
        }

        private static void ValidateCastleTreasuryWriter()
        {
            using var service = new GlobalDomainRuntimeService(
                new GlobalDomainRuntimeOptions(128, TimeSpan.FromHours(1), 128),
                maintenanceAction: () => { },
                stateWriterEnabled: true);
            var castle = new TUserCastle("treasury-validation", service);
            service.StartAsync(CancellationToken.None).GetAwaiter().GetResult();

            castle.SetTreasuryForValidation(500, 25);
            CastleTreasurySnapshot beforeSpending = castle.GetTreasurySnapshot();
            Parallel.For(0, 32, _ => Require(
                castle.TrySpendGold(10),
                "castle treasury spend should commit on the Writer."));
            Require(castle.TotalGold == 180, "castle treasury concurrent spend mismatch.");
            Require(castle.TodayIncome == 25, "castle treasury daily income mismatch.");
            Require(beforeSpending.TotalGold == 500, "castle treasury snapshot should remain detached.");

            int sideEffectThreadId = 0;
            CastleTreasurySpendResult rejected = castle.TrySpendGoldForSideEffect(20, () =>
            {
                sideEffectThreadId = Environment.CurrentManagedThreadId;
                return false;
            });
            Require(
                rejected == CastleTreasurySpendResult.SideEffectRejected,
                "castle treasury rejected side effect result mismatch.");
            Require(castle.TotalGold == 180, "castle treasury rejected side effect should refund.");
            Require(
                sideEffectThreadId != service.Metrics.WriterThreadId,
                "castle treasury side effects must not execute on the state Writer.");
            Require(service.Metrics.Pending == 0, "castle treasury Writer should have no pending commands.");

            service.StopAsync(CancellationToken.None).GetAwaiter().GetResult();
        }

        private static void ValidateCastleOwnershipWriter()
        {
            using var service = new GlobalDomainRuntimeService(
                new GlobalDomainRuntimeOptions(128, TimeSpan.FromHours(1), 128),
                maintenanceAction: () => { },
                stateWriterEnabled: true);
            var castle = new TUserCastle("ownership-validation", service);
            var firstGuild = new Association("ownership-first", service);
            var secondGuild = new Association("ownership-second", service);
            var firstDate = new DateTime(2026, 7, 15, 1, 2, 3, DateTimeKind.Local);
            var secondDate = new DateTime(2026, 7, 16, 4, 5, 6, DateTimeKind.Local);
            service.StartAsync(CancellationToken.None).GetAwaiter().GetResult();

            CastleOwnershipCommitResult firstCommit = castle.SetOwnershipForValidation(
                firstGuild,
                firstGuild.sGuildName,
                firstDate);
            CastleOwnershipSnapshot first = castle.GetOwnershipSnapshot();
            Require(firstCommit.Changed, "initial castle ownership commit should report a change.");
            Require(
                first.OwnerGuild == firstGuild &&
                first.OwnerGuildName == firstGuild.sGuildName &&
                first.ChangeDate == firstDate,
                "initial castle ownership snapshot mismatch.");

            Parallel.For(0, 64, index =>
            {
                Association guild = (index & 1) == 0 ? firstGuild : secondGuild;
                DateTime date = (index & 1) == 0 ? firstDate : secondDate;
                castle.SetOwnershipForValidation(guild, guild.sGuildName, date);
            });
            castle.SetOwnershipForValidation(secondGuild, secondGuild.sGuildName, secondDate);
            CastleOwnershipSnapshot second = castle.GetOwnershipSnapshot();
            Require(
                second.OwnerGuild == secondGuild &&
                second.OwnerGuildName == secondGuild.sGuildName &&
                second.ChangeDate == secondDate,
                "final castle ownership snapshot mismatch.");
            Require(
                first.OwnerGuild == firstGuild &&
                first.OwnerGuildName == firstGuild.sGuildName &&
                first.ChangeDate == firstDate,
                "published castle ownership snapshot should remain detached.");

            CastleOwnershipCommitResult clear = castle.SetOwnershipForValidation(
                null,
                string.Empty,
                secondDate.AddMinutes(1));
            CastleOwnershipSnapshot cleared = castle.GetOwnershipSnapshot();
            Require(clear.Changed, "clearing castle ownership should report a change.");
            Require(
                cleared.OwnerGuild == null &&
                cleared.OwnerGuildName.Length == 0,
                "castle ownership clear snapshot mismatch.");
            Require(service.Metrics.Pending == 0, "castle ownership Writer should have no pending commands.");

            service.StopAsync(CancellationToken.None).GetAwaiter().GetResult();
        }

        private static void ValidateCastleWarStateWriter()
        {
            using var service = new GlobalDomainRuntimeService(
                new GlobalDomainRuntimeOptions(128, TimeSpan.FromHours(1), 128),
                maintenanceAction: () => { },
                stateWriterEnabled: true);
            var castle = new TUserCastle("war-state-validation", service);
            var owner = new Association("war-owner-validation", service);
            var attacker = new Association("war-attacker-validation", service);
            var futureAttacker = new Association("war-future-validation", service);
            var now = new DateTime(2026, 7, 17, 20, 0, 0, DateTimeKind.Local);
            service.StartAsync(CancellationToken.None).GetAwaiter().GetResult();

            castle.SetOwnershipForValidation(owner, owner.sGuildName, now.AddDays(-1));
            castle.ApplyAttackApplicationsLoad(new[]
            {
                new CastleAttackApplicationSnapshot(attacker, attacker.sGuildName, now),
                new CastleAttackApplicationSnapshot(futureAttacker, futureAttacker.sGuildName, now.AddDays(1))
            });
            CastleWarSnapshot beforeStart = castle.GetWarSnapshot();
            CastleWarMaintenanceResult started = castle.EvaluateWarMaintenanceForValidation(
                now,
                100,
                20,
                1_000,
                200);
            Require(started.Started, "castle war should start for today's application.");
            Require(started.After.IsUnderWar, "castle war snapshot should publish active state.");
            Require(started.After.ActiveGuilds.Count == 2, "castle war active guild snapshot mismatch.");
            Require(started.After.PendingApplications.Count == 1, "future castle application should remain pending.");
            Require(beforeStart.PendingApplications.Count == 2, "castle war snapshot should remain detached.");

            CastleWarMaintenanceResult warning = castle.EvaluateWarMaintenanceForValidation(
                now.AddMinutes(1),
                901,
                20,
                1_000,
                200);
            Require(warning.ShowEndingWarning, "castle war ending warning should commit once.");
            CastleWarMaintenanceResult stopped = castle.EvaluateWarMaintenanceForValidation(
                now.AddMinutes(2),
                1_101,
                20,
                1_000,
                200);
            Require(stopped.Stopped, "castle war should stop after its duration.");
            Require(!stopped.After.IsUnderWar, "castle war stopped snapshot mismatch.");
            Require(stopped.After.ActiveGuilds.Count == 0, "castle war active guilds should clear on stop.");
            Require(service.Metrics.Pending == 0, "castle war state Writer should have no pending commands.");

            service.StopAsync(CancellationToken.None).GetAwaiter().GetResult();
        }

        private static void ValidateCastleDefenseSnapshots()
        {
            using var service = new GlobalDomainRuntimeService(
                new GlobalDomainRuntimeOptions(32, TimeSpan.FromHours(1), 32),
                maintenanceAction: () => { },
                stateWriterEnabled: true);
            var castle = new TUserCastle("defense-snapshot-validation", service);
            var archers = Enumerable.Range(0, Castle.MAXCASTLEARCHER)
                .Select(index => new CastleDefenseUnitLayout(
                    (short)(100 + index),
                    (short)(200 + index),
                    "archer-" + index,
                    (ushort)(1_000 + index)))
                .ToArray();
            var guards = Enumerable.Range(0, Castle.MAXCALSTEGUARD)
                .Select(index => new CastleDefenseUnitLayout(
                    (short)(300 + index),
                    (short)(400 + index),
                    "guard-" + index,
                    (ushort)(2_000 + index)))
                .ToArray();
            castle.ApplyDefenseLayout(new CastleDefenseLayoutSnapshot(
                new CastleDefenseUnitLayout(10, 20, "main-door", 3_000, true),
                new CastleDefenseUnitLayout(11, 21, "left-wall", 3_001),
                new CastleDefenseUnitLayout(12, 22, "center-wall", 3_002),
                new CastleDefenseUnitLayout(13, 23, "right-wall", 3_003),
                archers,
                guards));

            CastleDefenseLayoutSnapshot layout = castle.GetDefenseLayoutSnapshot();
            archers[0] = CastleDefenseUnitLayout.Empty;
            guards[0] = CastleDefenseUnitLayout.Empty;
            Require(layout.Archers.Count == Castle.MAXCASTLEARCHER, "castle archer layout count mismatch.");
            Require(layout.Guards.Count == Castle.MAXCALSTEGUARD, "castle guard layout count mismatch.");
            Require(layout.Archers[0].Name == "archer-0", "castle archer layout should detach from source arrays.");
            Require(layout.Guards[0].Name == "guard-0", "castle guard layout should detach from source arrays.");
            RequireCollectionRejectsWrite(
                (IList<CastleDefenseUnitLayout>)layout.Archers,
                CastleDefenseUnitLayout.Empty,
                "castle archer layout should be read-only.");
            RequireCollectionRejectsWrite(
                (IList<CastleDefenseUnitLayout>)layout.Guards,
                CastleDefenseUnitLayout.Empty,
                "castle guard layout should be read-only.");

            Require(castle.GetMainDoorRuntimeState() == CastleDoorRuntimeState.Unavailable,
                "castle door should be unavailable before publication.");
            var door = (CastleDoor)System.Runtime.CompilerServices.RuntimeHelpers
                .GetUninitializedObject(typeof(CastleDoor));
            door.m_boOpened = true;
            door.m_nCurrX = 501;
            door.m_nCurrY = 502;
            door.m_WAbil = new TAbility
            {
                HP = 1_234,
                MaxHP = 4_321
            };
            castle.SetMainDoorForValidation(door);
            CastleDefenseRuntimeSnapshot opened = castle.GetDefenseRuntimeSnapshot();
            Require(castle.GetMainDoorRuntimeState() == CastleDoorRuntimeState.Opened,
                "castle door opened state mismatch.");
            Require(opened.MainDoor.CurrentHp == 1_234 && opened.MainDoor.MaxHp == 4_321,
                "castle door ability snapshot mismatch.");
            Require(opened.MainDoor.CurrentX == 501 && opened.MainDoor.CurrentY == 502,
                "castle door position snapshot mismatch.");

            door.m_boOpened = false;
            door.m_WAbil.HP = 321;
            door.m_boDeath = true;
            Require(opened.MainDoor.IsOpened && !opened.MainDoor.IsDead && opened.MainDoor.CurrentHp == 1_234,
                "published castle runtime snapshot should remain detached.");
            Require(castle.GetMainDoorRuntimeState() == CastleDoorRuntimeState.Opened,
                "castle runtime reads should use the last published snapshot.");
            castle.PublishDefenseRuntimeSnapshot();
            Require(castle.GetMainDoorRuntimeState() == CastleDoorRuntimeState.Destroyed,
                "castle door destroyed state mismatch.");

            door.m_boDeath = false;
            castle.PublishDefenseRuntimeSnapshot();
            Require(castle.GetMainDoorRuntimeState() == CastleDoorRuntimeState.Closed,
                "castle door closed state mismatch.");
            door.m_boGhost = true;
            castle.PublishDefenseRuntimeSnapshot();
            Require(castle.GetMainDoorRuntimeState() == CastleDoorRuntimeState.Unavailable,
                "castle door ghost state should be unavailable.");
        }

        private static void RequireCollectionRejectsWrite<T>(IList<T> collection, T value, string message)
        {
            try
            {
                collection.Add(value);
            }
            catch (NotSupportedException)
            {
                return;
            }

            throw new InvalidOperationException(message);
        }

        private static void ValidatePublishedRankingSnapshots()
        {
            try
            {
                ScriptRankingService.PublishRankSnapshotsForValidation(
                    new ScriptRankingService.RankEntry { Name = "wizard", Level = 45, Exp = 10, Job = 1 },
                    new ScriptRankingService.RankEntry { Name = "warrior", Level = 45, Exp = 20, Job = 0 },
                    new ScriptRankingService.RankEntry { Name = "taoist", Level = 44, Exp = 999, Job = 2 });

                Require(
                    ScriptRankingService.TryGetRankEntryByNo(ScriptRankingService.LevelRank, 1, out var first)
                    && first.Name == "warrior",
                    "level ranking should order by level, experience and name.");
                Require(
                    ScriptRankingService.TryGetRankNo("wizard", ScriptRankingService.WizardRank, out var rankNo, out var level)
                    && rankNo == 1
                    && level == 45,
                    "job ranking should publish an isolated immutable snapshot.");
            }
            finally
            {
                ScriptRankingService.ClearPublishedRankSnapshots();
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
