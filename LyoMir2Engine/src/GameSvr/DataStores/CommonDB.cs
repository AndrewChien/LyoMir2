using Microsoft.Data.Sqlite;
using MySqlConnector;
using System;
using System.Data;
using SystemModule;
using SystemModule.Common;

namespace GameSvr
{
    /// <summary>
    /// 数据库查询类
    /// </summary>
    public class CommonDB
    {
        private static readonly HashSet<string> StandardItemKnownColumns = new(StringComparer.OrdinalIgnoreCase)
        {
            "Idx",
            "Name",
            "StdMode",
            "Shape",
            "Weight",
            "AniCount",
            "Source",
            "Reserved",
            "Looks",
            "DuraMax",
            "AC",
            "AC2",
            "MAC",
            "MAC2",
            "DC",
            "DC2",
            "MC",
            "MC2",
            "SC",
            "SC2",
            "Need",
            "NeedLevel",
            "Price",
            "Stock",
            "HP",
            "MP",
            "MX",
            "Attach",
            "Attach1",
            "Heart",
            "Heart2",
            "Tc",
            "Tc2",
            "Job",
            "Color",
            "NH",
            "Main",
            "InsuranceCurrency",
            "InsuranceGold"
        };

        private readonly object _sellOffSaveLifecycleLock = new();
        private readonly BoundedSerialExecutor _sellOffSnapshotSaveExecutor = new(128);
        private IDbConnection _dbConnection;
        private int _pendingSellOffSaves;
        private long _failedSellOffSaveCount;
        private bool _rejectNewSellOffSaves;

        public int LoadItemsDB()
        {
            int result = -1;
            HUtil32.EnterCriticalSection(M2Share.ProcessHumanCriticalSection);
            try
            {
                for (var i = 0; i < M2Share.UserEngine.StdItemList.Count; i++)
                {
                    M2Share.UserEngine.StdItemList[i] = null;
                }
                M2Share.UserEngine.StdItemList.Clear();
                result = -1;
                if (!Open())
                {
                    return result;
                }
                var provider = GetConfiguredProvider();
                var stdItemColumns = LoadTableColumns(provider, "TBL_StdItems");
                using (var dr = Query(GameBasicDataSql.SelectStdItems(provider, stdItemColumns)))
                {
                    while (dr.Read())
                    {
                        var record = new GameDataRecord(dr);
                        var Idx = record.Int32("Idx");// 序号
                        var Item = new GoodItem();
                        Item.Name = record.String("Name");// 名称
                        Item.StdMode = record.Byte("StdMode");// 分类号
                        var shape = record.Int32("Shape");// 装备外观/脚本使用物品 Shape
                        Item.Shape = shape <= byte.MinValue ? byte.MinValue : shape >= byte.MaxValue ? byte.MaxValue : (byte)shape;
                        Item.UseItemShape = shape;
                        Item.Weight = record.Byte("Weight");// 重量
                        Item.AniCount = record.Byte("AniCount");
                        Item.Source = record.Int16("Source");
                        Item.Reserved = record.Byte("Reserved");// 保留
                        Item.Looks = record.UInt16("Looks");// 物品外观
                        Item.DuraMax = record.UInt16("DuraMax");// 持久
                        Item.Ac = (ushort)HUtil32.Round(record.Int32("AC") * (M2Share.g_Config.nItemsACPowerRate / 10));
                        Item.Ac2 = (ushort)HUtil32.Round(record.Int32("AC2") * (M2Share.g_Config.nItemsACPowerRate / 10));
                        Item.Mac = (ushort)HUtil32.Round(record.Int32("MAC") * (M2Share.g_Config.nItemsACPowerRate / 10));
                        Item.Mac2 = (ushort)HUtil32.Round(record.Int32("MAC2") * (M2Share.g_Config.nItemsACPowerRate / 10));
                        Item.Dc = (ushort)HUtil32.Round(record.Int32("DC") * (M2Share.g_Config.nItemsPowerRate / 10));
                        Item.Dc2 = (ushort)HUtil32.Round(record.Int32("DC2") * (M2Share.g_Config.nItemsPowerRate / 10));
                        Item.Mc = (ushort)HUtil32.Round(record.Int32("MC") * (M2Share.g_Config.nItemsPowerRate / 10));
                        Item.Mc2 = (ushort)HUtil32.Round(record.Int32("MC2") * (M2Share.g_Config.nItemsPowerRate / 10));
                        Item.Sc = (ushort)HUtil32.Round(record.Int32("SC") * (M2Share.g_Config.nItemsPowerRate / 10));
                        Item.Sc2 = (ushort)HUtil32.Round(record.Int32("SC2") * (M2Share.g_Config.nItemsPowerRate / 10));
                        Item.Need = record.Int32("Need");// 附加条件
                        Item.NeedLevel = record.Int32("NeedLevel");// 需要等级
                        Item.Price = record.Int32("Price");// 价格
                        Item.Stock = record.Int32("Stock");// 库存/商店存量
                        Item.SetExtendedStat(12, record.Int32("HP"));
                        Item.SetExtendedStat(13, record.Int32("MP"));
                        Item.Mx = record.Int32("MX");
                        Item.Attach = record.Int32("Attach");
                        Item.Attach1 = record.Int32("Attach1");
                        Item.Heart = record.Int32("Heart");
                        Item.Heart2 = record.Int32("Heart2");
                        Item.Tc = record.Int32("Tc");
                        Item.Tc2 = record.Int32("Tc2");
                        Item.Job = record.Int32("Job");
                        Item.Color = record.Int32("Color");
                        Item.Nh = record.Int32("NH");
                        Item.Main = record.Int32("Main");
                        Item.InsuranceCurrency = record.Int32("InsuranceCurrency");
                        Item.InsuranceGold = record.Int32("InsuranceGold");
                        LoadCustomStdItemNumericFields(Item, record, stdItemColumns);
                        Item.NeedIdentify = M2Share.GetGameLogItemNameList(Item.Name);
                        switch (Item.StdMode)
                        {
                            case 0:
                            case 55:
                            case 58: // 药品
                                Item.ItemType = GoodType.ITEM_LEECHDOM;
                                break;
                            case 5:
                            case 6: // 武器
                                Item.ItemType = GoodType.ITEM_WEAPON;
                                break;
                            case 10:
                            case 11: // 衣服
                                Item.ItemType = GoodType.ITEM_ARMOR;
                                break;
                            case 15:
                            case 19:
                            case 20:
                            case 21:
                            case 22:
                            case 23:
                            case 24:
                            case 26:
                            case 51:
                            case 52:
                            case 53:
                            case 54:
                            case 62:
                            case 63:
                            case 64:
                            case 30: // 辅助物品
                                Item.ItemType = GoodType.ITEM_ACCESSORY;
                                break;
                            default: // 其它物品
                                Item.ItemType = GoodType.ITEM_ETC;
                                break;
                        }
                        if (M2Share.UserEngine.StdItemList.Count <= Idx)
                        {
                            M2Share.UserEngine.StdItemList.Add(Item);
                            result = 1;
                        }
                        else
                        {
                            M2Share.MainOutMessage(string.Format("加载物品(Idx:{0} Name:{1})数据失败!!!", new object[] { Idx, Item.Name }));
                            result = -100;
                            return result;
                        }
                    }
                }
                LoadStdItemExtensions(provider);

                M2Share.g_boGameLogGold = M2Share.GetGameLogItemNameList(Grobal2.sSTRING_GOLDNAME) == 1;
                M2Share.g_boGameLogHumanDie = M2Share.GetGameLogItemNameList(M2Share.g_sHumanDieEvent) == 1;
                M2Share.g_boGameLogGameGold = M2Share.GetGameLogItemNameList(M2Share.g_Config.sGameGoldName) == 1;
                M2Share.g_boGameLogGamePoint = M2Share.GetGameLogItemNameList(M2Share.g_Config.sGamePointName) == 1;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.StackTrace);
                return result;
            }
            finally
            {
                Close();
                HUtil32.LeaveCriticalSection(M2Share.ProcessHumanCriticalSection);
            }
            return result;
        }

        private static void LoadCustomStdItemNumericFields(GoodItem item, GameDataRecord record, IEnumerable<string> columns)
        {
            if (item == null || columns == null)
            {
                return;
            }

            foreach (var column in columns)
            {
                if (string.IsNullOrWhiteSpace(column) || StandardItemKnownColumns.Contains(column))
                {
                    continue;
                }

                item.SetDatabaseNumericField(column, record.Int32(column));
            }
        }

        private void LoadStdItemExtensions(DatabaseProviderKind provider)
        {
            if (TableExists(provider, "TBL_StdItemExtMeta"))
            {
                var metadataColumns = LoadTableColumns(provider, "TBL_StdItemExtMeta");
                using var metadataReader = Query(GameBasicDataSql.SelectStdItemExtMeta(provider, metadataColumns));
                while (metadataReader.Read())
                {
                    var record = new GameDataRecord(metadataReader);
                    var item = GetLoadedStdItem(record.Int32("Idx"));
                    if (item == null)
                    {
                        continue;
                    }

                    item.ReferenceItemType = record.Int32("ReferenceItemType");
                    item.ReferenceRequiredType = record.Int32("ReferenceRequiredType");
                    item.ReferenceRequiredAmount = record.Int32("ReferenceRequiredAmount");
                    item.RequiredClass = record.Int32("RequiredClass");
                    item.RequiredGender = record.Int32("RequiredGender");
                    item.BindMode = record.Int32("BindMode");
                    item.UniqueMode = record.Int32("UniqueMode");
                    item.RandomStatsId = record.Int32("RandomStatsId");
                    item.Slots = record.Int32("Slots");
                    item.StackSize = record.Int32("StackSize");
                    item.ReferenceLight = record.Int32("ReferenceLight");
                    item.ReferenceEffect = record.Int32("ReferenceEffect");
                    item.StartItem = record.Int32("StartItem") != 0;
                    item.ClassBased = record.Int32("ClassBased") != 0;
                    item.LevelBased = record.Int32("LevelBased") != 0;
                    item.CanMine = record.Int32("CanMine") != 0;
                    item.CanFastRun = record.Int32("CanFastRun") != 0;
                    item.CanAwakening = record.Int32("CanAwakening") != 0;
                    item.ShowGroupPickup = record.Int32("ShowGroupPickup") != 0;
                    item.GlobalDropNotify = record.Int32("GlobalDropNotify") != 0;
                }
            }

            if (TableExists(provider, "TBL_StdItemExtStats"))
            {
                using var statReader = Query(GameBasicDataSql.SelectStdItemExtStats(provider));
                while (statReader.Read())
                {
                    var record = new GameDataRecord(statReader);
                    var item = GetLoadedStdItem(record.Int32("Idx"));
                    if (item == null)
                    {
                        continue;
                    }

                    item.SetExtendedStat(record.Int32("Stat"), record.Int32("Value"));
                }
            }

            BindRandomStatTemplates();
        }

        private static void BindRandomStatTemplates()
        {
            var templates = RandomItemStatTemplate.LoadForRuntime();
            for (var i = 0; i < M2Share.UserEngine.StdItemList.Count; i++)
            {
                var item = M2Share.UserEngine.StdItemList[i];
                if (item == null || item.RandomStatsId == 255)
                {
                    continue;
                }

                item.RandomStatTemplate = templates.TryGetValue(item.RandomStatsId, out var template)
                    ? template
                    : null;
            }
        }

        private static GoodItem GetLoadedStdItem(int idx)
        {
            var listIndex = idx - 1;
            if (listIndex < 0 || listIndex >= M2Share.UserEngine.StdItemList.Count)
            {
                return null;
            }

            return M2Share.UserEngine.StdItemList[listIndex];
        }

        public int LoadMagicDB()
        {
            var result = -1;
            HUtil32.EnterCriticalSection(M2Share.ProcessHumanCriticalSection);
            try
            {
                M2Share.UserEngine.SwitchMagicList();
                if (!Open())
                {
                    return result;
                }
                using (var dr = Query(GameBasicDataSql.SelectMagics(GetConfiguredProvider())))
                {
                    while (dr.Read())
                    {
                        var record = new GameDataRecord(dr);
                        var Magic = new TMagic
                        {
                            wMagicID = record.UInt16("MagId"),
                            sMagicName = record.String("MagName"),
                            btEffectType = record.Byte("EffectType"),
                            btEffect = record.Byte("Effect"),
                            wSpell = record.UInt16("Spell"),
                            wPower = record.UInt16("Power"),
                            wMaxPower = record.UInt16("MaxPower"),
                            btJob = record.Byte("Job")
                        };
                        Magic.TrainLevel[0] = record.Byte("NeedL1");
                        Magic.TrainLevel[1] = record.Byte("NeedL2");
                        Magic.TrainLevel[2] = record.Byte("NeedL3");
                        Magic.TrainLevel[3] = record.Byte("NeedL3");
                        Magic.MaxTrain[0] = record.Int32("L1Train");
                        Magic.MaxTrain[1] = record.Int32("L2Train");
                        Magic.MaxTrain[2] = record.Int32("L3Train");
                        Magic.MaxTrain[3] = Magic.MaxTrain[2];
                        Magic.btTrainLv = 3;
                        Magic.dwDelayTime = record.Int32("Delay");
                        Magic.btDefSpell = record.Byte("DefSpell");
                        Magic.btDefPower = record.Byte("DefPower");
                        Magic.btDefMaxPower = record.Byte("DefMaxPower");
                        Magic.sDescr = record.String("Descr");
                        if (Magic.wMagicID > 0)
                        {
                            M2Share.UserEngine.m_MagicList.Add(Magic);
                        }
                        else
                        {
                            Magic = null;
                        }
                        result = 1;
                    }
                }
                M2Share.UserEngine.PublishMagicMetadataCache();
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.StackTrace);
            }
            finally
            {
                Close();
                HUtil32.LeaveCriticalSection(M2Share.ProcessHumanCriticalSection);
            }
            return result;
        }

        public int LoadMonsterDB()
        {
            var result = 0;
            HUtil32.EnterCriticalSection(M2Share.ProcessHumanCriticalSection);
            try
            {
                M2Share.UserEngine.MonsterList.Clear();
                if (!Open())
                {
                    return result;
                }
                using (var dr = Query(GameBasicDataSql.SelectMonsters(GetConfiguredProvider())))
                {
                    while (dr.Read())
                    {
                        var record = new GameDataRecord(dr);
                        var Monster = new TMonInfo
                        {
                            nIndex = record.Int32("Idx"),
                            ItemList = new List<TMonItem>(),
                            sName = record.String("Name").Trim(),
                            btRace = record.Byte("Race"),
                            btRaceImg = record.Byte("RaceImg"),
                            wAppr = record.UInt16("Appr"),
                            wLevel = record.UInt16("Lvl"),
                            btLifeAttrib = record.Byte("Undead"),
                            wCoolEye = record.Int16("CoolEye"),
                            dwExp = record.Int32("Exp")
                        };
                        // 城门或城墙的状态跟HP值有关，如果HP异常，将导致城墙显示不了
                        if (Monster.btRace == 110 || Monster.btRace == 111)
                        {
                            // 如果为城墙或城门由HP不加倍
                            Monster.wHP = record.UInt16("HP");
                        }
                        else
                        {
                            Monster.wHP = (ushort)HUtil32.Round(record.Int32("HP") * (M2Share.g_Config.nMonsterPowerRate / 10));
                        }
                        Monster.wMP = (ushort)HUtil32.Round(record.Int32("MP") * (M2Share.g_Config.nMonsterPowerRate / 10));
                        Monster.wAC = (ushort)HUtil32.Round(record.Int32("AC") * (M2Share.g_Config.nMonsterPowerRate / 10));
                        Monster.wMAC = (ushort)HUtil32.Round(record.Int32("MAC") * (M2Share.g_Config.nMonsterPowerRate / 10));
                        Monster.wDC = (ushort)HUtil32.Round(record.Int32("DC") * (M2Share.g_Config.nMonsterPowerRate / 10));
                        Monster.wMaxDC = (ushort)HUtil32.Round(record.Int32("DCMAX") * (M2Share.g_Config.nMonsterPowerRate / 10));
                        Monster.wMC = (ushort)HUtil32.Round(record.Int32("MC") * (M2Share.g_Config.nMonsterPowerRate / 10));
                        Monster.wSC = (ushort)HUtil32.Round(record.Int32("SC") * (M2Share.g_Config.nMonsterPowerRate / 10));
                        Monster.wSpeed = record.UInt16("SPEED");
                        Monster.wHitPoint = record.UInt16("HIT");
                        Monster.wWalkSpeed = (ushort)HUtil32._MAX(200, record.Int32("WALK_SPD"));
                        Monster.wWalkStep = (ushort)HUtil32._MAX(1, record.Int32("WalkStep"));
                        Monster.wWalkWait = record.UInt16("WalkWait");
                        Monster.wAttackSpeed = record.UInt16("ATTACK_SPD");
                        if (Monster.wWalkSpeed < 200)
                        {
                            Monster.wWalkSpeed = 200;
                        }
                        if (Monster.wAttackSpeed < 200)
                        {
                            Monster.wAttackSpeed = 200;
                        }
                        Monster.ItemList = null;
                        foreach (var monsterName in UserEngine.GetMonsterNameCandidates(Monster.sName))
                        {
                            M2Share.LocalDB.LoadMonitems(monsterName, ref Monster.ItemList);
                            if (Monster.ItemList != null && Monster.ItemList.Count > 0)
                            {
                                break;
                            }
                        }

                        M2Share.UserEngine.MonsterList.Add(Monster);
                        result = 1;
                    }
                }
            }
            finally
            {
                Close();
                HUtil32.LeaveCriticalSection(M2Share.ProcessHumanCriticalSection);
            }
            return result;
        }

        /// <summary>
        /// 加载寄售系统数据
        /// </summary>
        public void LoadSellOffItemList()
        {
            RecoverPendingSellOffSnapshotJournal();

            if (!MarketAssetTransactionCoordinator.RecoverPreparedBeforeMarketLoad())
            {
                throw new InvalidOperationException("Prepared 市场资产事务未完成恢复，拒绝加载可能陈旧的市场快照。");
            }

            if (!Open())
            {
                M2Share.MainOutMessage("读取物品寄售列表失败.");
                return;
            }
            try
            {
                TDealOffInfo DealOffInfo;
                var provider = GetConfiguredProvider();
                var columns = TableExists(provider, "TBL_GOLDSALES")
                    ? LoadTableColumns(provider, "TBL_GOLDSALES")
                    : null;
                using (var dr = Query(GameBasicDataSql.SelectGoldSales(provider, columns)))
                {
                    while (dr.Read())
                    {
                        var record = new GameDataRecord(dr);
                        var sDealCharName = record.String("DealCharName");
                        var sBuyCharName = record.String("BuyCharName");
                        var dSellDateTime = record.DateTime("SellDateTime");
                        var nState = record.Byte("State");
                        var nSellGold = record.Int32("SellGold");
                        var nMoneyType = record.Byte("MoneyType");
                        var sUseItems = record.String("UseItems");
                        if ((sDealCharName != "") && (sBuyCharName != "") && (nState <= 4))
                        {
                            DealOffInfo = new TDealOffInfo();
                            DealOffInfo.sDealCharName = sDealCharName;
                            DealOffInfo.sBuyCharName = sBuyCharName;
                            DealOffInfo.dSellDateTime = dSellDateTime;
                            DealOffInfo.nSellGold = nSellGold;
                            DealOffInfo.nMoneyType = nMoneyType;
                            DealOffInfo.N = nState;
                            SellOffSnapshotJson.ApplyDealPayload(sUseItems, DealOffInfo);
                            M2Share.SellOffMarket.Add(DealOffInfo);
                        }
                    }
                }
            }
            catch (Exception)
            {
                throw;
            }
            finally
            {
                Close();
            }
        }

        /// <summary>
        /// 保存寄售系统数据
        /// </summary>
        public bool SaveSellOffItemList()
        {
            if (!TryBeginSellOffSave())
            {
                return false;
            }

            using var saveMetrics = GameServerMetrics.MeasureDatabaseSave();
            try
            {
                return _sellOffSnapshotSaveExecutor.Execute(() =>
                {
                    var provider = GetConfiguredProvider();
                    var snapshot = CreateSellOffSnapshot();
                    var journalRecord = PendingSellOffSnapshotJournal.TryPersist(snapshot, message => M2Share.ErrorMessage(message));
                    if (journalRecord == null)
                    {
                        M2Share.ErrorMessage("[DBSave] 寄售快照 journal 未能写入，已拒绝本次寄售保存以避免强杀后静默丢失。");
                        RecordSellOffSaveFailure();
                        return false;
                    }

                    var operation = $"SaveSellOffItemList:count={snapshot.Count}";
                    GameSqlSaveResilience.Execute(provider, GameSqlSaveDomain.SellOff, operation, () =>
                    {
                        SaveSellOffItemSnapshot(provider, snapshot);
                    });
                    PendingSellOffSnapshotJournal.DeleteCreatedAtOrBefore(journalRecord.CreatedUtc, message => M2Share.ErrorMessage(message));
                    ResetSellOffSaveFailures();
                    return true;
                });
            }
            catch (Exception ex)
            {
                M2Share.ErrorMessage("保存物品寄售数据失败: " + ex.Message);
                RecordSellOffSaveFailure();
                return false;
            }
            finally
            {
                EndSellOffSave();
            }
        }

        internal int RecoverPendingSellOffSnapshotJournalForValidation()
        {
            var recoveredCount = RecoverPendingSellOffSnapshotJournal();
            if (recoveredCount > 0)
            {
                ResetSellOffSaveFailures();
            }

            return recoveredCount;
        }

        public bool StopAndWaitForPendingSellOffSaves(TimeSpan timeout, CancellationToken cancellationToken)
        {
            var waitUntilUtc = DateTime.UtcNow.Add(timeout < TimeSpan.Zero ? TimeSpan.Zero : timeout);
            var nextLogUtc = DateTime.MinValue;
            var startFailedCount = GetFailedSellOffSaveCount();
            string waitFailureMessage = null;
            long failedCount = 0;
            long failedDuringWait = 0;

            while (true)
            {
                string progressMessage = null;
                using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sellOffSaveLifecycleLock, 14, "GameSvr/DataStores/CommonDB.cs :: _sellOffSaveLifecycleLock"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        _rejectNewSellOffSaves = true;
                        if (_pendingSellOffSaves == 0)
                        {
                            failedCount = _failedSellOffSaveCount;
                            failedDuringWait = failedCount - startFailedCount;
                            break;
                        }

                        if (cancellationToken.IsCancellationRequested)
                        {
                            waitFailureMessage = "[DBSave] GameSvr 停服等待寄售保存被取消，pending selloff save=" + _pendingSellOffSaves;
                            break;
                        }

                        var nowUtc = DateTime.UtcNow;
                        if (nowUtc >= waitUntilUtc)
                        {
                            waitFailureMessage = "[DBSave] GameSvr 停服等待寄售保存超时，pending selloff save=" + _pendingSellOffSaves;
                            break;
                        }

                        if (nowUtc >= nextLogUtc)
                        {
                            progressMessage = "[DBSave] GameSvr 停服等待寄售保存 drain，pending selloff save=" + _pendingSellOffSaves;
                            nextLogUtc = nowUtc.AddSeconds(5);
                        }
                        else
                        {
                            var waitTime = waitUntilUtc - nowUtc;
                            if (waitTime > TimeSpan.FromMilliseconds(200))
                            {
                                waitTime = TimeSpan.FromMilliseconds(200);
                            }

                            __lyoLockScope.Wait(waitTime);
                        }
                    }
                }

                if (progressMessage != null)
                {
                    M2Share.MainOutMessage(progressMessage);
                }
            }

            if (waitFailureMessage != null)
            {
                M2Share.ErrorMessage(waitFailureMessage);
                return false;
            }

            var journalCount = PendingSellOffSnapshotJournal.PendingFileCount();
            if (failedCount > 0 || failedDuringWait > 0 || journalCount > 0)
            {
                var message = "[DBSave] GameSvr 寄售保存队列已清空，但仍有未确认状态: failed="
                    + failedCount
                    + ", failedDuringDrain="
                    + failedDuringWait
                    + ", journal="
                    + journalCount
                    + "。寄售快照 journal 会在下次加载寄售列表时自动重放，失败原因需保留排查。";
                M2Share.MainOutMessage(message);
                M2Share.ErrorMessage(message);
                return false;
            }

            M2Share.MainOutMessage("[DBSave] GameSvr 寄售保存已 drain 完成，pending selloff save=0。");
            return true;
        }

        private static void SaveSellOffItemSnapshot(DatabaseProviderKind provider, IReadOnlyList<TDealOffInfo> snapshot)
        {
            const string deleteSql = "DELETE FROM TBL_GOLDSALES";
            using var connection = OpenNewConnection(provider);
            using var transaction = connection.BeginTransaction();
            try
            {
                var columns = LoadTableColumns(connection, provider, "TBL_GOLDSALES");
                var hasMoneyType = columns.Contains("MoneyType");
                var insertSql = hasMoneyType
                    ? "INSERT INTO TBL_GOLDSALES (DealCharName, BuyCharName, SellDateTime, State, SellGold, MoneyType, UseItems) " +
                      "VALUES (@DealCharName, @BuyCharName, @SellDateTime, @State, @SellGold, @MoneyType, @UseItems)"
                    : "INSERT INTO TBL_GOLDSALES (DealCharName, BuyCharName, SellDateTime, State, SellGold, UseItems) " +
                      "VALUES (@DealCharName, @BuyCharName, @SellDateTime, @State, @SellGold, @UseItems)";
                Execute(connection, deleteSql, transaction);

                for (var i = 0; i < snapshot.Count; i++)
                {
                    var dealOffInfo = snapshot[i];
                    if (dealOffInfo != null)
                    {
                        using var command = connection.CreateCommand();
                        command.Transaction = transaction;
                        command.CommandText = insertSql;
                        AddParameter(command, "@DealCharName", dealOffInfo.sDealCharName ?? string.Empty);
                        AddParameter(command, "@BuyCharName", dealOffInfo.sBuyCharName ?? string.Empty);
                        AddParameter(command, "@SellDateTime", dealOffInfo.dSellDateTime);
                        AddParameter(command, "@State", dealOffInfo.N);
                        AddParameter(command, "@SellGold", dealOffInfo.nSellGold);
                        if (hasMoneyType)
                        {
                            AddParameter(command, "@MoneyType", dealOffInfo.nMoneyType);
                        }
                        AddParameter(command, "@UseItems", SellOffSnapshotJson.SerializeDeal(dealOffInfo));
                        GameDatabaseCommandUtil.ExecuteNonQuery(command);
                    }
                }

                transaction.Commit();
            }
            catch
            {
                try
                {
                    transaction.Rollback();
                }
                catch (Exception rollbackException)
                {
                    M2Share.ErrorMessage("[DBSave] 寄售保存事务回滚失败: " + rollbackException.Message);
                }

                throw;
            }
        }

        private static List<TDealOffInfo> CreateSellOffSnapshot()
        {
            var source = M2Share.SellOffMarket;
            if (source == null)
            {
                return new List<TDealOffInfo>();
            }

            var sourceSnapshot = source.Snapshot();
            var snapshot = new List<TDealOffInfo>(sourceSnapshot.Length);
            for (var i = 0; i < sourceSnapshot.Length; i++)
            {
                var dealOffInfo = sourceSnapshot[i];
                if (dealOffInfo == null)
                {
                    continue;
                }

                snapshot.Add(new TDealOffInfo
                {
                    ListingId = dealOffInfo.ListingId,
                    Revision = dealOffInfo.Revision,
                    sDealCharName = dealOffInfo.sDealCharName,
                    sBuyCharName = dealOffInfo.sBuyCharName,
                    dSellDateTime = dealOffInfo.dSellDateTime,
                    nSellGold = dealOffInfo.nSellGold,
                    nMoneyType = dealOffInfo.nMoneyType,
                    UseItems = CloneUserItems(dealOffInfo.UseItems),
                    N = dealOffInfo.N,
                    sReservationId = dealOffInfo.sReservationId,
                    sReservedBuyerName = dealOffInfo.sReservedBuyerName,
                    nReservedPreviousState = dealOffInfo.nReservedPreviousState,
                    nReservedSellGold = dealOffInfo.nReservedSellGold,
                    sReservedBuyCharName = dealOffInfo.sReservedBuyCharName
                });
            }

            return snapshot;
        }

        private static TUserItem[] CloneUserItems(TUserItem[] source)
        {
            if (source == null)
            {
                return null;
            }

            var clone = new TUserItem[source.Length];
            for (var i = 0; i < source.Length; i++)
            {
                clone[i] = source[i] == null ? null : new TUserItem(source[i])
                {
                    btValue = source[i].btValue == null ? null : (byte[])source[i].btValue.Clone()
                };
            }

            return clone;
        }

        private static int RecoverPendingSellOffSnapshotJournal()
        {
            var journalRecords = PendingSellOffSnapshotJournal.LoadAll(message => M2Share.ErrorMessage(message));
            if (journalRecords.Count == 0)
            {
                return 0;
            }

            var provider = GetConfiguredProvider();
            var recoveredCount = 0;
            foreach (var journalRecord in journalRecords)
            {
                try
                {
                    var snapshot = journalRecord.Snapshot ?? Array.Empty<TDealOffInfo>();
                    var operation = "RecoverSellOffSnapshotJournal:count=" + snapshot.Count;
                    GameSqlSaveResilience.Execute(provider, GameSqlSaveDomain.SellOff, operation, () =>
                    {
                        SaveSellOffItemSnapshot(provider, snapshot);
                    });
                    PendingSellOffSnapshotJournal.Delete(journalRecord, message => M2Share.ErrorMessage(message));
                    recoveredCount++;
                }
                catch (Exception ex)
                {
                    var message = "[DBSave] 寄售快照 journal 恢复失败，保留 journal 供下次启动重试: "
                        + (journalRecord?.JournalFilePath ?? string.Empty)
                        + " Error="
                        + ex.Message;
                    M2Share.ErrorMessage(message);
                    throw new InvalidOperationException(message, ex);
                }
            }

            if (recoveredCount > 0)
            {
                M2Share.MainOutMessage("[DBSave] 已从寄售快照 journal 恢复 pending selloff snapshot: recovered=" + recoveredCount);
            }

            return recoveredCount;
        }

        private bool TryBeginSellOffSave()
        {
            bool rejected;
            int queueDepth;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sellOffSaveLifecycleLock, 14, "GameSvr/DataStores/CommonDB.cs :: _sellOffSaveLifecycleLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    rejected = _rejectNewSellOffSaves;
                    if (rejected)
                    {
                        _failedSellOffSaveCount++;
                    }
                    else
                    {
                        _pendingSellOffSaves++;
                    }

                    queueDepth = _pendingSellOffSaves;
                }
            }

            if (rejected)
            {
                M2Share.ErrorMessage("[DBSave] GameSvr 正在停止，拒绝新的寄售保存请求。");
                GameServerMetrics.DatabaseSaveFailed();
                return false;
            }

            GameServerMetrics.DatabaseQueueDepthChanged(queueDepth);
            return true;
        }

        private void EndSellOffSave()
        {
            int queueDepth;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sellOffSaveLifecycleLock, 14, "GameSvr/DataStores/CommonDB.cs :: _sellOffSaveLifecycleLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    _pendingSellOffSaves = Math.Max(0, _pendingSellOffSaves - 1);
                    queueDepth = _pendingSellOffSaves;
                    Monitor.PulseAll(_sellOffSaveLifecycleLock);
                }
            }

            GameServerMetrics.DatabaseQueueDepthChanged(queueDepth);
        }

        private long GetFailedSellOffSaveCount()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sellOffSaveLifecycleLock, 14, "GameSvr/DataStores/CommonDB.cs :: _sellOffSaveLifecycleLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    return _failedSellOffSaveCount;
                }
            }
        }

        private void RecordSellOffSaveFailure()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sellOffSaveLifecycleLock, 14, "GameSvr/DataStores/CommonDB.cs :: _sellOffSaveLifecycleLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    _failedSellOffSaveCount++;
                    Monitor.PulseAll(_sellOffSaveLifecycleLock);
                }
            }

            GameServerMetrics.DatabaseSaveFailed();
        }

        private void ResetSellOffSaveFailures()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sellOffSaveLifecycleLock, 14, "GameSvr/DataStores/CommonDB.cs :: _sellOffSaveLifecycleLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    _failedSellOffSaveCount = 0;
                    Monitor.PulseAll(_sellOffSaveLifecycleLock);
                }
            }
        }

        internal long FailedSellOffSaveCountForValidation()
        {
            return GetFailedSellOffSaveCount();
        }

        internal string DescribeSellOffDrainStateSnapshot()
        {
            int pending;
            long failed;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sellOffSaveLifecycleLock, 14, "GameSvr/DataStores/CommonDB.cs :: _sellOffSaveLifecycleLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    pending = _pendingSellOffSaves;
                    failed = _failedSellOffSaveCount;
                }
            }

            return "pendingSellOff="
                + pending
                + ", failed="
                + failed
                + ", journal="
                + PendingSellOffSnapshotJournal.PendingFileCount();
        }

        private IDataReader Query(string sSQLString)
        {
            var command = _dbConnection.CreateCommand();
            command.CommandText = sSQLString;
            return GameDatabaseCommandUtil.ExecuteReader(command);
        }

        private bool TableExists(DatabaseProviderKind provider, string tableName)
        {
            using var command = _dbConnection.CreateCommand();
            command.CommandText = provider == DatabaseProviderKind.MySql
                ? "SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = @tableName"
                : "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = @tableName";
            AddParameter(command, "@tableName", tableName);
            var value = GameDatabaseCommandUtil.ExecuteScalar(command);
            return value != null && value is not DBNull && Convert.ToInt32(value) > 0;
        }

        private HashSet<string> LoadTableColumns(DatabaseProviderKind provider, string tableName)
        {
            return LoadTableColumns(_dbConnection, provider, tableName);
        }

        private static HashSet<string> LoadTableColumns(IDbConnection connection, DatabaseProviderKind provider, string tableName)
        {
            var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using var command = connection.CreateCommand();
            if (provider == DatabaseProviderKind.MySql)
            {
                command.CommandText = "SELECT COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = @tableName";
                AddParameter(command, "@tableName", tableName);
            }
            else
            {
                command.CommandText = "PRAGMA table_info(" + QuoteIdentifier(provider, tableName) + ")";
            }

            using var reader = GameDatabaseCommandUtil.ExecuteReader(command);
            while (reader.Read())
            {
                var columnName = provider == DatabaseProviderKind.MySql
                    ? Convert.ToString(reader["COLUMN_NAME"])
                    : Convert.ToString(reader["name"]);
                if (!string.IsNullOrWhiteSpace(columnName))
                {
                    columns.Add(columnName);
                }
            }

            return columns;
        }

        private static string QuoteIdentifier(DatabaseProviderKind provider, string identifier)
        {
            if (provider == DatabaseProviderKind.MySql)
            {
                return "`" + (identifier ?? string.Empty).Replace("`", "``") + "`";
            }

            return "\"" + (identifier ?? string.Empty).Replace("\"", "\"\"") + "\"";
        }

        private int Execute(string sSQLString)
        {
            using var command = _dbConnection.CreateCommand();
            command.CommandText = sSQLString;
            return GameDatabaseCommandUtil.ExecuteNonQuery(command);
        }

        private int Execute(string sSQLString, IDbTransaction transaction)
        {
            using var command = _dbConnection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = sSQLString;
            return GameDatabaseCommandUtil.ExecuteNonQuery(command);
        }

        private static int Execute(IDbConnection connection, string sql, IDbTransaction transaction)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = sql;
            return GameDatabaseCommandUtil.ExecuteNonQuery(command);
        }

        private static void AddParameter(IDbCommand command, string name, object value)
        {
            GameDatabaseCommandUtil.AddParameter(command, name, value);
        }

        private bool Open()
        {
            if (GameSvr.Scripting.ScriptMainTickIsolation.IsInWorldTick)
            {
                GameSvr.Scripting.ScriptMainTickIsolationMetrics.RecordDatabaseIoRejected();
                M2Share.ErrorMessage("[WORLD-DB-IO-REJECTED] CommonDB.Open");
                return false;
            }

            if (_dbConnection == null)
            {
                try
                {
                    var provider = DatabaseConfig.ParseProvider(M2Share.g_Config.sDBType);
                    var connectionString = provider == DatabaseProviderKind.Sqlite
                        ? M2Share.g_Config.sSqliteConnctionString
                        : M2Share.g_Config.sConnctionString;
                    _dbConnection = provider == DatabaseProviderKind.Sqlite
                        ? new SqliteConnection(connectionString)
                        : new MySqlConnection(connectionString);
                    _dbConnection.Open();
                    if (_dbConnection is SqliteConnection)
                    {
                        using var pragma = _dbConnection.CreateCommand();
                        pragma.CommandText = DatabaseConfig.SqlitePragmas;
                        GameDatabaseCommandUtil.ExecuteNonQuery(pragma);
                    }
                    return true;
                }
                catch (Exception e)
                {
                    var providerName = string.Empty;
                    var connectionDescription = string.Empty;
                    try
                    {
                        providerName = DatabaseConfig.NormalizeProviderName(M2Share.g_Config.sDBType);
                        var connectionString = string.Equals(providerName, "Sqlite", StringComparison.OrdinalIgnoreCase)
                            ? M2Share.g_Config.sSqliteConnctionString
                            : M2Share.g_Config.sConnctionString;
                        connectionDescription = DatabaseConfig.DescribeProvider(providerName, connectionString);
                    }
                    catch
                    {
                        providerName = M2Share.g_Config.sDBType ?? string.Empty;
                        connectionDescription = "Provider=" + providerName;
                    }

                    M2Share.ErrorMessage("[数据库] GameSvr 打开数据库失败。 "
                        + connectionDescription
                        + " Error="
                        + e.Message);
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine(e);
                    Console.ResetColor();
                    return false;
                }
            }
            else if (_dbConnection.State == ConnectionState.Closed)
            {
                _dbConnection.Open();
            }
            return true;
        }

        private static DatabaseProviderKind GetConfiguredProvider()
        {
            return DatabaseConfig.ParseProvider(M2Share.g_Config.sDBType);
        }

        private static IDbConnection OpenNewConnection(DatabaseProviderKind provider)
        {
            GameSvr.Scripting.ScriptMainTickIsolation.RejectDatabaseIo(nameof(OpenNewConnection));
            var connectionString = provider == DatabaseProviderKind.Sqlite
                ? M2Share.g_Config.sSqliteConnctionString
                : M2Share.g_Config.sConnctionString;
            IDbConnection connection = provider == DatabaseProviderKind.Sqlite
                ? new SqliteConnection(connectionString)
                : new MySqlConnection(connectionString);
            try
            {
                connection.Open();
                if (connection is SqliteConnection)
                {
                    using var pragma = connection.CreateCommand();
                    pragma.CommandText = DatabaseConfig.SqlitePragmas;
                    GameDatabaseCommandUtil.ExecuteNonQuery(pragma);
                }

                return connection;
            }
            catch
            {
                connection.Dispose();
                throw;
            }
        }

        private void Close()
        {
            if (_dbConnection != null)
            {
                _dbConnection.Close();
                _dbConnection.Dispose();
                _dbConnection = null;
            }
        }
    }
}
