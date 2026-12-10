using SystemModule;

namespace GameSvr
{
    public class TFrontEngine
    {
        private const int MaxSaveRetryCount = 50;
        private const long CriticalJournalMaxAcceptableDelayMs = 1000;
        private const int LoadRequestRejectLogSampleMask = 1023;
        private static readonly TimeSpan CharacterSaveCoalesceWindow = TimeSpan.FromSeconds(1);
        private readonly object m_UserCriticalSection = null;
        private IList<TLoadDBInfo> m_LoadRcdList = null;
        private IList<TLoadDBInfo> m_LoadRcdTempList = null;
        private readonly PersistenceWriteQueueSet _persistenceWrites;
        private readonly int _loadRequestCapacity;
        private readonly Queue<string> _recentFailedSaves = new();
        private readonly AutoResetEvent _bestEffortPersistenceWakeup;
        private readonly Thread _frontEngine;
        private readonly Thread _bestEffortPersistenceWorker;
        private bool _rejectNewDbWrites;
        private bool _acceptingLoadRequests = true;
        private int _pendingLoadRequests;
        private int _loadRequestHighWatermark;
        private long _loadRequestAccepted;
        private long _loadRequestCompleted;
        private long _loadRequestRejectedCapacity;
        private long _loadRequestRejectedStopped;
        private long _failedSaveCount;
        private long _criticalJournalDelayBreaches;
        private long _criticalJournalMaxObservedDelayMs;
        private long _characterPersistenceBarrierEpoch;
        private int _lastPersistenceIoThreadId;
        private int _lastBestEffortPersistenceThreadId;
        private int _stopWorkersRequested;
        private DateTime _nextJournalRecoveryUtc = DateTime.MinValue;
        private DateTime _nextGoldChangeJournalReportUtc = DateTime.MinValue;

        public TFrontEngine()
            : this(null)
        {
        }

        internal TFrontEngine(PersistenceWriteQueueOptions options)
        {
            options ??= new PersistenceWriteQueueOptions();
            if (options.LoadRequestCapacity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(options), options.LoadRequestCapacity, "角色加载请求队列容量必须大于 0。");
            }

            m_UserCriticalSection = new object();
            _loadRequestCapacity = options.LoadRequestCapacity;
            m_LoadRcdList = new List<TLoadDBInfo>(Math.Min(_loadRequestCapacity, 256));
            m_LoadRcdTempList = new List<TLoadDBInfo>(Math.Min(_loadRequestCapacity, 256));
            _persistenceWrites = new PersistenceWriteQueueSet(options);
            _bestEffortPersistenceWakeup = new AutoResetEvent(false);
            _frontEngine = new Thread(Execute)
            {
                IsBackground = true,
                Name = "GameSvr-CriticalPersistence"
            };
            _bestEffortPersistenceWorker = new Thread(ExecuteBestEffortPersistence)
            {
                IsBackground = true,
                Name = "GameSvr-BestEffortPersistence"
            };
        }

        public void Start()
        {
            _bestEffortPersistenceWorker.Start();
            _frontEngine.Start();
        }

        public bool StopAndWaitForPendingSaves(TimeSpan timeout, CancellationToken cancellationToken)
        {
            var waitUntilUtc = DateTime.UtcNow.Add(timeout < TimeSpan.Zero ? TimeSpan.Zero : timeout);
            var nextLogUtc = DateTime.MinValue;
            var startFailedSaveCount = GetFailedSaveCount();
            RejectNewDbWrites();

            while (true)
            {
                if (PendingDbWriteCount() == 0)
                {
                    var failedDuringWait = GetFailedSaveCount() - startFailedSaveCount;
                    if (failedDuringWait > 0)
                    {
                        var message = "[DBSave] GameSvr DB 写入队列已清空，但有 " + failedDuringWait
                            + " 个写入明确失败: " + DescribeRecentFailedSaves();
                        M2Share.MainOutMessage(message);
                        M2Share.ErrorMessage(message);
                        return false;
                    }

                    var roleJournalCount = PendingSaveJournal.PendingFileCount();
                    var goldJournalCount = PendingGoldChangeJournal.PendingFileCount();
                    var marketTransactionJournalCount = PendingMarketTransactionJournal.PendingFileCount();
                    if (roleJournalCount > 0 || goldJournalCount > 0 || marketTransactionJournalCount > 0)
                    {
                        var message = "[DBSave] GameSvr DB 写入队列已清空，但仍有未确认 journal: role="
                            + roleJournalCount
                            + ", nonIdempotentGold="
                            + goldJournalCount
                            + ", marketTransaction="
                            + marketTransactionJournalCount
                            + "。角色保存 journal 会在重启后自动恢复，非幂等金币变更 journal 必须人工核对。";
                        M2Share.MainOutMessage(message);
                        M2Share.ErrorMessage(message);
                        return false;
                    }

                    M2Share.MainOutMessage("[DBSave] GameSvr DB 写入队列已 drain 完成，pending save=0。");
                    return true;
                }

                if (cancellationToken.IsCancellationRequested)
                {
                    M2Share.ErrorMessage("[DBSave] GameSvr 停服等待 DB 写入队列被取消，仍有写入未完成: " + DescribePendingDbWrites());
                    return false;
                }

                var nowUtc = DateTime.UtcNow;
                if (nowUtc >= waitUntilUtc)
                {
                    M2Share.ErrorMessage("[DBSave] GameSvr 停服等待 DB 写入队列超时，仍有写入未完成: " + DescribePendingDbWrites());
                    return false;
                }

                if (nowUtc >= nextLogUtc)
                {
                    M2Share.MainOutMessage("[DBSave] GameSvr 停服等待 DB 写入队列 drain: " + DescribePendingDbWrites());
                    nextLogUtc = nowUtc.AddSeconds(5);
                }

                Thread.Sleep(200);
            }
        }

        private void Execute()
        {
            const string sExceptionMsg = "[Exception] TFrontEngine::Execute";
            while (Volatile.Read(ref _stopWorkersRequested) == 0)
            {
                try
                {
                    ProcessGameDate();
                    GetGameTime();
                }
                catch (Exception ex)
                {
                    M2Share.ErrorMessage(sExceptionMsg);
                    M2Share.ErrorMessage(ex.StackTrace);
                }
                Thread.Sleep(200);
            }
        }

        private void ExecuteBestEffortPersistence()
        {
            while (Volatile.Read(ref _stopWorkersRequested) == 0)
            {
                _bestEffortPersistenceWakeup.WaitOne(200);
                if (Volatile.Read(ref _stopWorkersRequested) != 0)
                {
                    break;
                }

                ProcessBestEffortWriteQueues();
            }
        }

        private void PersistSaveSnapshot(TSaveRcd saveSnapshot)
        {
            if (saveSnapshot == null)
            {
                return;
            }

            RecordPersistenceIoThread();
            PendingSaveJournal.TryPersist(saveSnapshot, message => M2Share.ErrorMessage(message));
        }

        private void RecordPersistenceIoThread()
        {
            Volatile.Write(ref _lastPersistenceIoThreadId, Environment.CurrentManagedThreadId);
        }

        private void GetGameTime()
        {
            var Hour = DateTime.Now.Hour;
            switch (Hour)
            {
                case 5:
                case 6:
                case 7:
                case 8:
                case 9:
                case 10:
                case 16:
                case 17:
                case 18:
                case 19:
                case 21:
                    M2Share.g_nGameTime = 1;//白天
                    break;
                case 11:
                case 23:
                case 20:
                    M2Share.g_nGameTime = 2;//日落
                    break;
                case 4:
                case 15:
                    M2Share.g_nGameTime = 0;//日出
                    break;
                case 0:
                case 1:
                case 2:
                case 3:
                case 12:
                case 13:
                case 14:
                case 22:
                    //M2Share.g_nGameTime = 3;//夜晚
                    M2Share.g_nGameTime = 1;//白天
                    break;
            }
        }

        public bool IsIdle()
        {
            return PendingDbWriteCount() == 0;
        }

        public int SaveListCount()
        {
            return _persistenceWrites.GetMetrics(PersistenceWriteDomain.Character).Depth;
        }

        private void ProcessGameDate()
        {
            TSaveRcd SaveRcd = null;
            var boReTryLoadDB = false;
            if (!IsRejectingNewDbWrites() && HumDataService.DBSocketConnected())
            {
                RecoverPendingSaveJournalIfDue(force: false);
            }


            HUtil32.EnterCriticalSections(m_UserCriticalSection);
            try
            {
                IList<TLoadDBInfo> TempList = m_LoadRcdTempList;
                m_LoadRcdTempList = m_LoadRcdList;
                m_LoadRcdList = TempList;
            }
            finally
            {
                HUtil32.LeaveCriticalSections(m_UserCriticalSection);
            }
            if (HumDataService.DBSocketConnected())
            {
                var blockedCharacterKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                while (_persistenceWrites.TryLeaseNext(PersistenceWriteDomain.Character, blockedCharacterKeys, out PersistenceWriteEnvelope saveEnvelope))
                {
                    if (saveEnvelope.Payload is MarketPersistenceTransaction marketTransaction)
                    {
                        if (_persistenceWrites.HasEarlierPending(PersistenceWriteDomain.Character, saveEnvelope.Sequence))
                        {
                            _persistenceWrites.ReleaseForRetry(saveEnvelope);
                            break;
                        }

                        if (!ProcessMarketPersistenceTransaction(saveEnvelope, marketTransaction))
                        {
                            break;
                        }

                        continue;
                    }

                    SaveRcd = saveEnvelope.Payload as TSaveRcd;
                    if (SaveRcd == null)
                    {
                        RecordDeferredWriteFailure(saveEnvelope, "角色域载荷不是 TSaveRcd");
                        _persistenceWrites.Complete(saveEnvelope);
                        continue;
                    }

                    try
                    {
                        PersistSaveSnapshot(SaveRcd);
                        var saveSucceeded = HumDataService.SaveHumRcdToDB(SaveRcd.sAccount, SaveRcd.sChrName, SaveRcd.nSessionID, SaveRcd.HumanRcd);
                        var failFastDuringDrain = IsRejectingNewDbWrites();
                        if (saveSucceeded || failFastDuringDrain || SaveRcd.nReTryCount >= MaxSaveRetryCount)
                        {
                            if (saveSucceeded)
                            {
                                PendingSaveJournal.Delete(SaveRcd, message => M2Share.ErrorMessage(message));
                            }

                            if (!saveSucceeded)
                            {
                                M2Share.ErrorMessage(failFastDuringDrain
                                    ? "[DBSave] 停服 drain 期间角色保存失败，明确标记失败并移出保存队列: " + DescribeSaveRecord(SaveRcd)
                                    : "[DBSave] 角色保存超过最大重试次数，明确标记失败并移出保存队列: " + DescribeSaveRecord(SaveRcd));
                                RecordSaveFailure(SaveRcd);
                            }
                            if (SaveRcd.PlayObject != null)
                            {
                                SaveRcd.PlayObject.m_boRcdSaved = true;
                            }
                            _persistenceWrites.Complete(saveEnvelope);
                            DisPose(SaveRcd);
                        }
                        else
                        {
                            SaveRcd.nReTryCount++;
                            blockedCharacterKeys.Add(saveEnvelope.EntityKey);
                            _persistenceWrites.ReleaseForRetry(saveEnvelope);
                            if (SaveRcd.nReTryCount % 10 == 0)
                            {
                                M2Share.ErrorMessage("[DBSave] 角色保存失败，将继续重试: " + DescribeSaveRecord(SaveRcd));
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        if (_persistenceWrites.ReleaseForRetry(saveEnvelope))
                        {
                            SaveRcd.nReTryCount++;
                            blockedCharacterKeys.Add(saveEnvelope.EntityKey);
                        }

                        M2Share.ErrorMessage("[DBSave] 角色保存写入异常，将保留队首重试: " + DescribeSaveRecord(SaveRcd) + " Error=" + ex.Message);
                    }
                }
            }
            else
            {
                // 如果DB已经关闭，不在保存
                M2Share.ErrorMessage("DBSvr 断开链接，保存数据失败.");
                while (_persistenceWrites.TryLeaseNext(PersistenceWriteDomain.Character, out PersistenceWriteEnvelope disconnectedEnvelope))
                {
                    if (disconnectedEnvelope.Payload is MarketPersistenceTransaction marketTransaction)
                    {
                        if (IsRejectingNewDbWrites())
                        {
                            RecordDeferredWriteFailure(disconnectedEnvelope, "DBSvr 断开，市场事务保留 journal 等待重启重放");
                        }

                        _persistenceWrites.ReleaseForRetry(disconnectedEnvelope);
                        break;
                    }
                    else if (disconnectedEnvelope.Payload is TSaveRcd saveRecord)
                    {
                        PersistSaveSnapshot(saveRecord);
                        RecordSaveFailure(saveRecord);
                        DisPose(saveRecord);
                    }
                    else
                    {
                        RecordDeferredWriteFailure(disconnectedEnvelope, "角色域载荷不是 TSaveRcd");
                    }

                    _persistenceWrites.Complete(disconnectedEnvelope);
                }
            }
            for (var i = 0; i < m_LoadRcdTempList.Count; i++)
            {
                TLoadDBInfo LoadDBInfo = m_LoadRcdTempList[i];
                if (LoadDBInfo == null)
                {
                    continue;
                }

                var retainedForRetry = false;
                try
                {
                    if (!LoadHumFromDB(LoadDBInfo, ref boReTryLoadDB))
                    {
                        M2Share.GateManager.CloseUser(LoadDBInfo.nGateIdx, LoadDBInfo.nSocket);
                    }
                    else if (!boReTryLoadDB)
                    {
                        DisPose(LoadDBInfo);
                    }
                    else
                    {
                        // 如果读取人物数据失败(数据还没有保存),则重新加入队列
                        retainedForRetry = RetryLoadRcd(LoadDBInfo, "DB 记录仍在保存或旧角色仍在线");
                    }
                }
                finally
                {
                    m_LoadRcdTempList[i] = null;
                    if (!retainedForRetry)
                    {
                        CompleteLoadRequest();
                    }
                }
            }
            m_LoadRcdTempList.Clear();

            ProcessAccountWriteQueue();
            ReportUnresolvedGoldChangeJournalIfDue(force: false);
        }

        private bool ProcessMarketPersistenceTransaction(
            PersistenceWriteEnvelope envelope,
            MarketPersistenceTransaction transaction)
        {
            if (transaction.State == MarketPersistenceTransactionState.Intent)
            {
                _persistenceWrites.ReleaseForRetry(envelope);
                return false;
            }

            if (transaction.State == MarketPersistenceTransactionState.PendingPreparedJournal)
            {
                if (!PendingMarketTransactionJournal.TryPersistPrepared(
                        transaction,
                        message => M2Share.ErrorMessage(message)))
                {
                    _persistenceWrites.ReleaseForRetry(envelope);
                    return false;
                }
            }

            if (transaction.State == MarketPersistenceTransactionState.Aborted)
            {
                _persistenceWrites.Complete(envelope);
                return true;
            }

            try
            {
                RecordPersistenceIoThread();
                bool succeeded = HumDataService.ApplyMarketAssetTransaction(transaction.Packet);
                if (succeeded)
                {
                    PendingMarketTransactionJournal.Delete(transaction, message => M2Share.ErrorMessage(message));
                    _persistenceWrites.Complete(envelope);
                    return true;
                }

                transaction.RetryCount++;
                if (IsRejectingNewDbWrites())
                {
                    RecordDeferredWriteFailure(envelope, "停服 drain 期间市场事务失败，journal 保留待重启重放");
                }

                _persistenceWrites.ReleaseForRetry(envelope);
                if (transaction.RetryCount % 10 == 0)
                {
                    M2Share.ErrorMessage("[MARKET-TX] 数据库应用失败，将按固定事务 ID 重试: id=" + transaction.TransactionId
                        + " retry=" + transaction.RetryCount);
                }

                return false;
            }
            catch (Exception ex)
            {
                transaction.RetryCount++;
                _persistenceWrites.ReleaseForRetry(envelope);
                M2Share.ErrorMessage("[MARKET-TX] 数据库应用异常，后续角色保存保持在屏障后: id="
                    + transaction.TransactionId + " Error=" + ex.Message);
                return false;
            }
        }

        public bool IsFull()
        {
            PersistenceWriteQueueMetrics metrics = _persistenceWrites.GetMetrics(PersistenceWriteDomain.Character);
            return metrics.Depth >= metrics.Capacity;
        }

        public bool AddToLoadRcdList(string sAccount, string sChrName, string sIPaddr, bool boFlag, int nSessionID, int nPayMent, int nPayMode, int nSoftVersionDate, int nSocket, ushort nGSocketIdx, int nGateIdx)
        {
            var accepted = false;
            var rejectionReason = string.Empty;
            long rejected = 0;
            HUtil32.EnterCriticalSections(m_UserCriticalSection);
            try
            {
                if (!_acceptingLoadRequests)
                {
                    _loadRequestRejectedStopped++;
                    rejected = _loadRequestRejectedStopped;
                    rejectionReason = "队列已停止接收新角色加载请求";
                }
                else if (_pendingLoadRequests >= _loadRequestCapacity)
                {
                    _loadRequestRejectedCapacity++;
                    rejected = _loadRequestRejectedCapacity;
                    rejectionReason = "队列已达到硬容量 " + _loadRequestCapacity;
                }
                else
                {
                    var loadRcdInfo = new TLoadDBInfo
                    {
                        sAccount = sAccount,
                        sCharName = sChrName,
                        sIPaddr = sIPaddr,
                        nSessionID = nSessionID,
                        nSoftVersionDate = nSoftVersionDate,
                        nPayMent = nPayMent,
                        nPayMode = nPayMode,
                        nSocket = nSocket,
                        nGSocketIdx = nGSocketIdx,
                        nGateIdx = nGateIdx,
                        dwNewUserTick = HUtil32.GetTickCount(),
                        PlayObject = null,
                        nReLoadCount = 0,
                        boCancelled = false
                    };
                    m_LoadRcdList.Add(loadRcdInfo);
                    _pendingLoadRequests++;
                    _loadRequestAccepted++;
                    if (_pendingLoadRequests > _loadRequestHighWatermark)
                    {
                        _loadRequestHighWatermark = _pendingLoadRequests;
                    }
                    accepted = true;
                }
            }
            finally
            {
                HUtil32.LeaveCriticalSections(m_UserCriticalSection);
            }

            if (!accepted && (rejected & LoadRequestRejectLogSampleMask) == 1)
            {
                M2Share.ErrorMessage($"[DB-LOAD-BACKPRESSURE] account={sAccount ?? string.Empty} character={sChrName ?? string.Empty} rejected={rejected} reason={rejectionReason}");
            }

            return accepted;
        }

        public bool RetryLoadRcd(TLoadDBInfo LoadRcdInfo, string reason)
        {
            if (LoadRcdInfo == null)
            {
                return false;
            }

            HUtil32.EnterCriticalSections(m_UserCriticalSection);
            try
            {
                if (LoadRcdInfo.boCancelled)
                {
                    return false;
                }

                LoadRcdInfo.nReLoadCount++;
                if (LoadRcdInfo.nReLoadCount == 1 || LoadRcdInfo.nReLoadCount % 25 == 0)
                {
                    M2Share.MainOutMessage("[LoginRetry] 角色 " + LoadRcdInfo.sCharName + " 暂缓进入，等待旧连接释放: " + reason + " retry=" + LoadRcdInfo.nReLoadCount);
                }

                m_LoadRcdList.Add(LoadRcdInfo);
                return true;
            }
            finally
            {
                HUtil32.LeaveCriticalSections(m_UserCriticalSection);
            }
        }

        private bool LoadHumFromDB(TLoadDBInfo LoadUser, ref bool boReTry)
        {
            THumDataInfo HumanRcd = null;
            var result = false;
            boReTry = false;

            if (LoadUser.boCancelled)
            {
                return true;
            }
            if (InSaveRcdList(LoadUser.sCharName))
            {
                boReTry = true;
                return true;
            }
            if (M2Share.UserEngine.GetPlayObjectEx(LoadUser.sCharName) != null)
            {
                M2Share.UserEngine.KickPlayObjectEx(LoadUser.sCharName);
                boReTry = true;
                return true;
            }
            if (!HumDataService.LoadHumRcdFromDB(LoadUser.sAccount, LoadUser.sCharName, LoadUser.sIPaddr, ref HumanRcd, LoadUser.nSessionID))
            {
                if (!LoadUser.boCancelled)
                {
                    M2Share.GateManager.SendOutConnectMsg(LoadUser.nGateIdx, LoadUser.nSocket, LoadUser.nGSocketIdx);
                }
            }
            else
            {
                if (LoadUser.boCancelled)
                {
                    return true;
                }

                var UserOpenInfo = new TUserOpenInfo
                {
                    sChrName = LoadUser.sCharName,
                    LoadUser = LoadUser,
                    HumanRcd = HumanRcd
                };
                if (!M2Share.UserEngine.AddUserOpenInfo(UserOpenInfo))
                {
                    M2Share.ErrorMessage("[DB-LOAD-BACKPRESSURE] 角色数据已读取，但 persistence→world 交接队列已满: " + LoadUser.sCharName);
                    return false;
                }

                result = true;
            }
            return result;
        }

        public bool InSaveRcdList(string sChrName)
        {
            return _persistenceWrites.Any(
                PersistenceWriteDomain.Character,
                envelope => envelope.Payload is TSaveRcd saveRecord && saveRecord.sChrName == sChrName);
        }

        private string DescribePendingSaves()
        {
            PersistenceWriteEnvelope[] pending = _persistenceWrites.Snapshot(PersistenceWriteDomain.Character);
            string[] records = pending
                .Select(envelope => envelope.Payload as TSaveRcd)
                .Where(saveRecord => saveRecord != null)
                .Take(20)
                .Select(DescribeSaveRecord)
                .ToArray();
            string suffix = pending.Length > records.Length ? ", ..." : string.Empty;
            return pending.Length + " [" + string.Join(", ", records) + suffix + "]";
        }

        private string DescribePendingDbWrites()
        {
            PersistenceWriteQueueMetrics[] metrics = _persistenceWrites.GetAllMetrics();
            PersistenceLoadQueueMetrics loadMetrics = GetLoadQueueMetrics();
            return string.Join(", ", metrics.Select(metric =>
                    metric.Domain + "=" + metric.Depth + "/" + metric.Capacity))
                + ", LoadRequest=" + loadMetrics.Pending + "/" + loadMetrics.Capacity;
        }

        private static string DescribeSaveRecord(TSaveRcd saveRecord)
        {
            if (saveRecord == null)
            {
                return "<null>";
            }

            return (string.IsNullOrWhiteSpace(saveRecord.sChrName) ? "<unknown>" : saveRecord.sChrName)
                + "(account=" + (saveRecord.sAccount ?? string.Empty)
                + ", retry=" + saveRecord.nReTryCount + ")";
        }

        private long GetFailedSaveCount()
        {
            HUtil32.EnterCriticalSections(m_UserCriticalSection);
            try
            {
                return _failedSaveCount;
            }
            finally
            {
                HUtil32.LeaveCriticalSections(m_UserCriticalSection);
            }
        }

        private int PendingDbWriteCount()
        {
            return _persistenceWrites.PendingCount;
        }

        internal int PendingDbWriteCountForValidation()
        {
            return PendingDbWriteCount();
        }

        private PersistenceLoadQueueMetrics GetLoadQueueMetrics()
        {
            HUtil32.EnterCriticalSections(m_UserCriticalSection);
            try
            {
                return new PersistenceLoadQueueMetrics(
                    _loadRequestCapacity,
                    _pendingLoadRequests,
                    _loadRequestHighWatermark,
                    _loadRequestAccepted,
                    _loadRequestCompleted,
                    _loadRequestRejectedCapacity,
                    _loadRequestRejectedStopped,
                    _acceptingLoadRequests);
            }
            finally
            {
                HUtil32.LeaveCriticalSections(m_UserCriticalSection);
            }
        }

        private void CompleteLoadRequest()
        {
            HUtil32.EnterCriticalSections(m_UserCriticalSection);
            try
            {
                CompleteLoadRequestsUnderLock(1);
            }
            finally
            {
                HUtil32.LeaveCriticalSections(m_UserCriticalSection);
            }
        }

        private void CompleteLoadRequestsUnderLock(int count)
        {
            if (count <= 0)
            {
                return;
            }

            if (count > _pendingLoadRequests)
            {
                throw new InvalidOperationException("角色加载请求完成数超过当前积压数。");
            }

            _pendingLoadRequests -= count;
            _loadRequestCompleted += count;
        }

        internal PersistenceLoadQueueMetrics LoadQueueMetricsForValidation()
        {
            return GetLoadQueueMetrics();
        }

        internal TSaveRcd[] PendingSaveRecordsForValidation()
        {
            return _persistenceWrites.Snapshot(PersistenceWriteDomain.Character)
                .Select(envelope => envelope.Payload as TSaveRcd)
                .Where(saveRecord => saveRecord != null)
                .ToArray();
        }

        public bool RenamePendingSaveRecords(string oldName, string newName)
        {
            if (string.IsNullOrWhiteSpace(oldName) || string.IsNullOrWhiteSpace(newName))
            {
                return true;
            }

            var renamedRecords = new List<TSaveRcd>();
            _persistenceWrites.Visit(PersistenceWriteDomain.Character, envelope =>
            {
                if (envelope.Payload is TSaveRcd saveRecord)
                {
                    RenamePendingSaveRecord(saveRecord, oldName, newName, renamedRecords);
                }
            });

            var ok = true;
            foreach (var saveRecord in renamedRecords)
            {
                ok = PendingSaveJournal.TryRewrite(saveRecord, message => M2Share.ErrorMessage(message)) && ok;
            }

            return ok;
        }

        private static void RenamePendingSaveRecord(TSaveRcd saveRecord, string oldName, string newName, IList<TSaveRcd> renamedRecords)
        {
            if (saveRecord == null || !string.Equals(saveRecord.sChrName, oldName, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            saveRecord.sChrName = newName;
            if (saveRecord.HumanRcd?.Header != null)
            {
                saveRecord.HumanRcd.Header.sName = newName;
            }

            if (saveRecord.HumanRcd?.Data != null)
            {
                saveRecord.HumanRcd.Data.sCharName = newName;
            }

            renamedRecords.Add(saveRecord);
        }
        internal long FailedDbWriteCountForValidation()
        {
            return GetFailedSaveCount();
        }

        internal string DescribeDrainStateSnapshot()
        {
            return DescribePendingDbWrites()
                + ", failed="
                + GetFailedSaveCount()
                + ", roleJournal="
                + PendingSaveJournal.PendingFileCount()
                + ", goldJournal="
                + PendingGoldChangeJournal.PendingFileCount()
                + ", recentFailed="
                + DescribeRecentFailedSaves();
        }

        internal void ProcessPendingDbWritesForValidation()
        {
            ProcessGameDate();
            ProcessBestEffortWriteQueues();
        }

        internal void StartBestEffortWorkerForValidation()
        {
            _bestEffortPersistenceWorker.Start();
        }

        internal void StartCriticalWorkerForValidation()
        {
            _frontEngine.Start();
        }

        internal void ProcessCriticalWritesForValidation()
        {
            ProcessAccountWriteQueue();
        }

        internal void StopAcceptingPersistenceForValidation()
        {
            RejectNewDbWrites();
        }

        internal void StopWorkersForValidation()
        {
            Interlocked.Exchange(ref _stopWorkersRequested, 1);
            _bestEffortPersistenceWakeup.Set();
            if (_frontEngine.IsAlive)
            {
                _frontEngine.Join(TimeSpan.FromSeconds(2));
            }
            if (_bestEffortPersistenceWorker.IsAlive)
            {
                _bestEffortPersistenceWorker.Join(TimeSpan.FromSeconds(2));
            }
        }

        internal int LastPersistenceIoThreadIdForValidation => Volatile.Read(ref _lastPersistenceIoThreadId);

        internal int LastBestEffortPersistenceThreadIdForValidation => Volatile.Read(ref _lastBestEffortPersistenceThreadId);

        internal int RecoverPendingSaveJournalForValidation()
        {
            return RecoverPendingSaveJournalIfDue(force: true);
        }

        private void RejectNewDbWrites()
        {
            HUtil32.EnterCriticalSections(m_UserCriticalSection);
            try
            {
                _rejectNewDbWrites = true;
                _acceptingLoadRequests = false;
            }
            finally
            {
                HUtil32.LeaveCriticalSections(m_UserCriticalSection);
            }

            _persistenceWrites.StopAccepting();
        }

        private bool IsRejectingNewDbWrites()
        {
            HUtil32.EnterCriticalSections(m_UserCriticalSection);
            try
            {
                return _rejectNewDbWrites;
            }
            finally
            {
                HUtil32.LeaveCriticalSections(m_UserCriticalSection);
            }
        }

        private void RecordSaveFailure(TSaveRcd saveRecord)
        {
            RecordDbWriteFailure(DescribeSaveRecord(saveRecord));
        }

        private void RecordGoldChangeFailure(TGoldChangeInfo goldChangeInfo)
        {
            RecordDbWriteFailure(DescribeGoldChange(goldChangeInfo));
        }

        private void RecordDbWriteFailure(string description)
        {
            HUtil32.EnterCriticalSections(m_UserCriticalSection);
            try
            {
                _failedSaveCount++;
                _recentFailedSaves.Enqueue(description ?? "<unknown>");
                while (_recentFailedSaves.Count > 20)
                {
                    _recentFailedSaves.Dequeue();
                }
            }
            finally
            {
                HUtil32.LeaveCriticalSections(m_UserCriticalSection);
            }
        }

        private void ProcessAccountWriteQueue()
        {
            while (_persistenceWrites.TryLeaseNext(PersistenceWriteDomain.Account, out PersistenceWriteEnvelope envelope))
            {
                try
                {
                    if (envelope.Payload is TGoldChangeInfo goldChangeInfo)
                    {
                        ProcessGoldChangeWrite(envelope, goldChangeInfo);
                    }
                    else if (envelope.Payload is DeferredPersistenceWrite deferredWrite)
                    {
                        ExecuteDeferredWrite(envelope, deferredWrite);
                    }
                    else
                    {
                        RecordDeferredWriteFailure(envelope, "账户域载荷类型不受支持");
                    }
                }
                finally
                {
                    _persistenceWrites.Complete(envelope);
                }
            }
        }

        private void ProcessGoldChangeWrite(PersistenceWriteEnvelope envelope, TGoldChangeInfo goldChangeInfo)
        {
            try
            {
                RecordPersistenceIoThread();
                long journalDelayMs = Math.Max(0L, (long)(DateTime.UtcNow - envelope.EnqueuedAtUtc).TotalMilliseconds);
                RecordCriticalJournalDelay(journalDelayMs, goldChangeInfo);
                if (!PendingGoldChangeJournal.TryPersist(goldChangeInfo, message => M2Share.ErrorMessage(message)))
                {
                    RecordGoldChangeFailure(goldChangeInfo);
                    M2Share.ErrorMessage("[DBSave] 非幂等金币变更未建立强持久化 journal，拒绝数据库写入: " + DescribeGoldChange(goldChangeInfo));
                    return;
                }

                if (!ChangeUserGoldInDB(goldChangeInfo))
                {
                    RecordGoldChangeFailure(goldChangeInfo);
                }
            }
            catch (Exception ex)
            {
                RecordGoldChangeFailure(goldChangeInfo);
                M2Share.ErrorMessage("[DBSave] 金币变更写入异常: " + DescribeGoldChange(goldChangeInfo) + " Error=" + ex.Message);
            }
            finally
            {
                DisPose(goldChangeInfo);
            }
        }

        private void RecordCriticalJournalDelay(long delayMs, TGoldChangeInfo goldChangeInfo)
        {
            long observed = Volatile.Read(ref _criticalJournalMaxObservedDelayMs);
            while (delayMs > observed)
            {
                long previous = Interlocked.CompareExchange(ref _criticalJournalMaxObservedDelayMs, delayMs, observed);
                if (previous == observed)
                {
                    break;
                }
                observed = previous;
            }

            if (delayMs <= CriticalJournalMaxAcceptableDelayMs)
            {
                return;
            }

            Interlocked.Increment(ref _criticalJournalDelayBreaches);
            M2Share.ErrorMessage($"[JOURNAL-DURABILITY-SLO] kind=GoldChange queueToFsyncStartMs={delayMs} maxAcceptableMs={CriticalJournalMaxAcceptableDelayMs} {DescribeGoldChange(goldChangeInfo)}");
        }

        internal long CriticalJournalDelayBreachesForValidation => Volatile.Read(ref _criticalJournalDelayBreaches);

        internal long CriticalJournalMaxObservedDelayMsForValidation => Volatile.Read(ref _criticalJournalMaxObservedDelayMs);

        private void ProcessBestEffortWriteQueues()
        {
            Volatile.Write(ref _lastBestEffortPersistenceThreadId, Environment.CurrentManagedThreadId);
            foreach (PersistenceWriteDomain domain in Enum.GetValues<PersistenceWriteDomain>())
            {
                if (domain == PersistenceWriteDomain.Character || domain == PersistenceWriteDomain.Account)
                {
                    continue;
                }

                while (_persistenceWrites.TryLeaseNext(domain, out PersistenceWriteEnvelope envelope))
                {
                    try
                    {
                        if (envelope.Payload is DeferredPersistenceWrite deferredWrite)
                        {
                            ExecuteDeferredWrite(envelope, deferredWrite);
                        }
                        else
                        {
                            RecordDeferredWriteFailure(envelope, "分域载荷不是 DeferredPersistenceWrite");
                        }
                    }
                    finally
                    {
                        _persistenceWrites.Complete(envelope);
                    }
                }
            }
        }

        private void ExecuteDeferredWrite(PersistenceWriteEnvelope envelope, DeferredPersistenceWrite deferredWrite)
        {
            try
            {
                RecordPersistenceIoThread();
                if (!deferredWrite.Execute())
                {
                    RecordDeferredWriteFailure(envelope, "执行返回 false");
                }
            }
            catch (Exception ex)
            {
                RecordDeferredWriteFailure(envelope, ex.Message);
            }
        }
        private void RecordDeferredWriteFailure(PersistenceWriteEnvelope envelope, string reason)
        {
            string description = envelope.Domain + ":" + envelope.Operation + ":" + envelope.EntityKey;
            HUtil32.EnterCriticalSections(m_UserCriticalSection);
            try
            {
                _failedSaveCount++;
                _recentFailedSaves.Enqueue(description);
                while (_recentFailedSaves.Count > 20)
                {
                    _recentFailedSaves.Dequeue();
                }
            }
            finally
            {
                HUtil32.LeaveCriticalSections(m_UserCriticalSection);
            }

            M2Share.ErrorMessage("[DBSave] 分域持久化写入失败: " + description + " Error=" + reason);
        }

        internal static bool IsSafeCharacterSnapshotSupersessionForValidation(
            PersistenceWriteEnvelope candidate,
            TSaveRcd newerSnapshot,
            DateTime nowUtc)
        {
            if (candidate?.Payload is not TSaveRcd olderSnapshot
                || !string.Equals(candidate.Operation, "SaveCharacterSnapshot", StringComparison.Ordinal)
                || olderSnapshot.nReTryCount != 0
                || !string.IsNullOrWhiteSpace(olderSnapshot.JournalId)
                || !string.IsNullOrWhiteSpace(olderSnapshot.JournalFilePath)
                || newerSnapshot.nReTryCount != 0
                || !string.IsNullOrWhiteSpace(newerSnapshot.JournalId)
                || !string.IsNullOrWhiteSpace(newerSnapshot.JournalFilePath)
                || olderSnapshot.PersistenceBarrierEpoch != newerSnapshot.PersistenceBarrierEpoch)
            {
                return false;
            }

            if (!string.Equals(olderSnapshot.sAccount, newerSnapshot.sAccount, StringComparison.OrdinalIgnoreCase)
                || !string.Equals(olderSnapshot.sChrName, newerSnapshot.sChrName, StringComparison.OrdinalIgnoreCase)
                || olderSnapshot.nSessionID != newerSnapshot.nSessionID
                || !ReferenceEquals(olderSnapshot.PlayObject, newerSnapshot.PlayObject))
            {
                return false;
            }

            if (nowUtc > candidate.EnqueuedAtUtc.Add(CharacterSaveCoalesceWindow))
            {
                return false;
            }

            return olderSnapshot.CapturedAtUtc == default
                || (newerSnapshot.CapturedAtUtc != default && newerSnapshot.CapturedAtUtc >= olderSnapshot.CapturedAtUtc);
        }

        private static string GetCharacterPersistenceKey(TSaveRcd saveRecord)
        {
            if (!string.IsNullOrWhiteSpace(saveRecord?.sAccount))
            {
                return saveRecord.sAccount;
            }

            return string.IsNullOrWhiteSpace(saveRecord?.sChrName) ? "<unknown>" : saveRecord.sChrName;
        }
        private static string DescribeGoldChange(TGoldChangeInfo goldChangeInfo)
        {
            if (goldChangeInfo == null)
            {
                return "GoldChange:<null>";
            }

            return "GoldChange:user=" + (goldChangeInfo.sGetGoldUser ?? string.Empty)
                + ", gm=" + (goldChangeInfo.sGameMasterName ?? string.Empty)
                + ", gold=" + goldChangeInfo.nGold;
        }

        private string DescribeRecentFailedSaves()
        {
            HUtil32.EnterCriticalSections(m_UserCriticalSection);
            try
            {
                return string.Join(", ", _recentFailedSaves.ToArray());
            }
            finally
            {
                HUtil32.LeaveCriticalSections(m_UserCriticalSection);
            }
        }

        public void AddChangeGoldList(string sGameMasterName, string sGetGoldUserName, int nGold)
        {
            var goldInfo = new TGoldChangeInfo
            {
                sGameMasterName = sGameMasterName,
                sGetGoldUser = sGetGoldUserName,
                nGold = nGold
            };
            string entityKey = string.IsNullOrWhiteSpace(sGetGoldUserName) ? "<unknown>" : sGetGoldUserName;
            if (!_persistenceWrites.TryEnqueue(
                    PersistenceWriteDomain.Account,
                    entityKey,
                    "ChangeOfflineGold",
                    goldInfo,
                    out _,
                    out string rejectionReason))
            {
                M2Share.ErrorMessage("[DBSave] 拒绝新的账户金币变更写入: " + DescribeGoldChange(goldInfo) + " Reason=" + rejectionReason);
                RecordGoldChangeFailure(goldInfo);
            }
        }

        public void AddToSaveRcdList(TSaveRcd SaveRcd)
        {
            if (SaveRcd == null)
            {
                return;
            }

            SaveRcd.PersistenceBarrierEpoch = Volatile.Read(ref _characterPersistenceBarrierEpoch);
            string entityKey = GetCharacterPersistenceKey(SaveRcd);
            DateTime nowUtc = DateTime.UtcNow;
            if (!_persistenceWrites.TryEnqueueOrCoalesce(
                    PersistenceWriteDomain.Character,
                    entityKey,
                    "SaveCharacterSnapshot",
                    SaveRcd,
                    candidate => IsSafeCharacterSnapshotSupersessionForValidation(candidate, SaveRcd, nowUtc),
                    out _,
                    out _,
                    out string rejectionReason))
            {
                M2Share.ErrorMessage("[DBSave] 拒绝新的角色保存写入: " + DescribeSaveRecord(SaveRcd) + " Reason=" + rejectionReason);
                RecordSaveFailure(SaveRcd);
                if (SaveRcd.PlayObject != null)
                {
                    SaveRcd.PlayObject.m_boRcdSaved = true;
                }
                DisPose(SaveRcd);
            }
        }

        internal bool TryEnqueueMarketPersistenceTransaction(
            MarketPersistenceTransaction transaction,
            out string rejectionReason)
        {
            ArgumentNullException.ThrowIfNull(transaction);
            bool accepted = _persistenceWrites.TryEnqueue(
                PersistenceWriteDomain.Character,
                "!market-global",
                "MarketAssetTransaction",
                transaction,
                out _,
                out rejectionReason);
            if (accepted)
            {
                Interlocked.Increment(ref _characterPersistenceBarrierEpoch);
            }

            return accepted;
        }

        internal bool TryEnqueueDeferredPersistenceWrite(
            PersistenceWriteDomain domain,
            string entityKey,
            string operation,
            Func<bool> execute,
            out string rejectionReason)
        {
            if (domain == PersistenceWriteDomain.Character)
            {
                throw new ArgumentException("角色域必须提交 TSaveRcd 快照。", nameof(domain));
            }

            bool accepted = _persistenceWrites.TryEnqueue(
                domain,
                entityKey,
                operation,
                new DeferredPersistenceWrite(execute),
                out _,
                out rejectionReason);
            if (accepted && domain != PersistenceWriteDomain.Account)
            {
                _bestEffortPersistenceWakeup.Set();
            }

            return accepted;
        }

        internal bool TryEnqueueAuditWrite(
            string streamKey,
            string operation,
            Func<bool> execute,
            out string rejectionReason)
        {
            return TryEnqueueDeferredPersistenceWrite(
                PersistenceWriteDomain.Audit,
                streamKey,
                operation,
                execute,
                out rejectionReason);
        }

        internal bool TryEnqueueRankingWrite(
            string rankingKey,
            string operation,
            Func<bool> execute,
            out string rejectionReason)
        {
            return TryEnqueueDeferredPersistenceWrite(
                PersistenceWriteDomain.Ranking,
                rankingKey,
                operation,
                execute,
                out rejectionReason);
        }

        internal PersistenceWriteQueueMetrics[] PersistenceQueueMetricsForValidation()
        {
            return _persistenceWrites.GetAllMetrics();
        }

        private int RecoverPendingSaveJournalIfDue(bool force)
        {
            var nowUtc = DateTime.UtcNow;
            if (!force && nowUtc < _nextJournalRecoveryUtc)
            {
                return 0;
            }

            _nextJournalRecoveryUtc = nowUtc.AddSeconds(5);
            var recoveredRecords = PendingSaveJournal.LoadAll(message => M2Share.ErrorMessage(message));
            if (recoveredRecords.Count == 0)
            {
                return 0;
            }

            var recoveredCount = 0;
            var skippedCount = 0;
            foreach (var saveRecord in recoveredRecords)
            {
                if (saveRecord == null || HasPendingSaveJournalRecord(saveRecord.JournalFilePath))
                {
                    skippedCount++;
                    continue;
                }

                string entityKey = GetCharacterPersistenceKey(saveRecord);
                if (_persistenceWrites.TryEnqueue(
                        PersistenceWriteDomain.Character,
                        entityKey,
                        "RecoverCharacterJournal",
                        saveRecord,
                        out _,
                        out string rejectionReason))
                {
                    recoveredCount++;
                }
                else
                {
                    skippedCount++;
                    M2Share.ErrorMessage("[DBSave] 角色 journal 恢复受有界队列限制，记录保留待下次恢复: "
                        + DescribeSaveRecord(saveRecord)
                        + " Reason="
                        + rejectionReason);
                }
            }

            if (recoveredCount > 0)
            {
                M2Share.MainOutMessage("[DBSave] 已从角色保存 journal 恢复 pending save: recovered="
                    + recoveredCount
                    + ", skipped="
                    + skippedCount);
            }

            return recoveredCount;
        }

        internal int ReportUnresolvedGoldChangeJournalForValidation()
        {
            return ReportUnresolvedGoldChangeJournalIfDue(force: true);
        }

        private int ReportUnresolvedGoldChangeJournalIfDue(bool force)
        {
            var nowUtc = DateTime.UtcNow;
            if (!force && nowUtc < _nextGoldChangeJournalReportUtc)
            {
                return 0;
            }

            _nextGoldChangeJournalReportUtc = nowUtc.AddMinutes(1);
            var unresolvedRecords = PendingGoldChangeJournal.LoadAll(message => M2Share.ErrorMessage(message));
            if (unresolvedRecords.Count == 0)
            {
                return 0;
            }

            var details = string.Join(", ", unresolvedRecords.Take(10).Select(DescribeGoldChange));
            var suffix = unresolvedRecords.Count > 10 ? ", ..." : string.Empty;
            var message = "[DBSave] 检测到未确认的非幂等金币变更 journal，不自动重放，请人工核对后补偿或删除: count="
                + unresolvedRecords.Count
                + " ["
                + details
                + suffix
                + "]";
            M2Share.MainOutMessage(message);
            M2Share.ErrorMessage(message);
            return unresolvedRecords.Count;
        }

        private bool HasPendingSaveJournalRecord(string journalFilePath)
        {
            if (string.IsNullOrWhiteSpace(journalFilePath))
            {
                return false;
            }

            return _persistenceWrites.Any(PersistenceWriteDomain.Character, envelope => envelope.Payload is TSaveRcd saveRecord && IsSameJournalFile(saveRecord, journalFilePath));
        }

        private static bool IsSameJournalFile(TSaveRcd saveRecord, string journalFilePath)
        {
            return saveRecord != null
                && string.Equals(saveRecord.JournalFilePath, journalFilePath, StringComparison.OrdinalIgnoreCase);
        }

        public void DeleteHuman(int nGateIndex, int nSocket, ushort? nGSocketIdx = null, string sAccount = null, int? nSessionID = null)
        {
            HUtil32.EnterCriticalSections(m_UserCriticalSection);
            try
            {
                int removedPending = DeleteHumanFromList(m_LoadRcdList, nGateIndex, nSocket, nGSocketIdx, sAccount, nSessionID, true);
                CompleteLoadRequestsUnderLock(removedPending);
                DeleteHumanFromList(m_LoadRcdTempList, nGateIndex, nSocket, nGSocketIdx, sAccount, nSessionID, false);
            }
            finally
            {
                HUtil32.LeaveCriticalSections(m_UserCriticalSection);
            }
        }

        private int DeleteHumanFromList(IList<TLoadDBInfo> loadRcdList, int nGateIndex, int nSocket, ushort? nGSocketIdx, string sAccount, int? nSessionID, bool removeMatched)
        {
            var removed = 0;
            if (loadRcdList == null)
            {
                return removed;
            }

            for (var i = loadRcdList.Count - 1; i >= 0; i--)
            {
                var loadRcdInfo = loadRcdList[i];
                if (IsSameLoadRcd(loadRcdInfo, nGateIndex, nSocket, nGSocketIdx, sAccount, nSessionID))
                {
                    loadRcdInfo.boCancelled = true;
                    if (removeMatched)
                    {
                        DisPose(loadRcdInfo);
                        loadRcdList.RemoveAt(i);
                    }
                    removed++;
                }
            }

            return removed;
        }

        private static bool IsSameLoadRcd(TLoadDBInfo loadRcdInfo, int nGateIndex, int nSocket, ushort? nGSocketIdx, string sAccount, int? nSessionID)
        {
            return loadRcdInfo != null
                && loadRcdInfo.nGateIdx == nGateIndex
                && loadRcdInfo.nSocket == nSocket
                && (!nGSocketIdx.HasValue || loadRcdInfo.nGSocketIdx == nGSocketIdx.Value)
                && (string.IsNullOrEmpty(sAccount) || string.Compare(loadRcdInfo.sAccount, sAccount, StringComparison.OrdinalIgnoreCase) == 0)
                && (!nSessionID.HasValue || loadRcdInfo.nSessionID == nSessionID.Value);
        }

        private bool ChangeUserGoldInDB(TGoldChangeInfo GoldChangeInfo)
        {
            THumDataInfo HumanRcd = null;
            var result = false;
            if (HumDataService.LoadHumRcdFromDB("1", GoldChangeInfo.sGetGoldUser, "1", ref HumanRcd, 1))
            {
                if (HumanRcd.Data.nGold + GoldChangeInfo.nGold > 0 && HumanRcd.Data.nGold + GoldChangeInfo.nGold < 2000000000)
                {
                    HumanRcd.Data.nGold += GoldChangeInfo.nGold;
                    if (HumDataService.SaveHumRcdToDB("1", GoldChangeInfo.sGetGoldUser, 1, HumanRcd))
                    {
                        PendingGoldChangeJournal.Delete(GoldChangeInfo, message => M2Share.ErrorMessage(message));
                        M2Share.UserEngine?.sub_4AE514(GoldChangeInfo);
                        result = true;
                    }
                }
            }
            return result;
        }

        private void DisPose(object obj)
        {
            obj = null;
        }
    }
}
