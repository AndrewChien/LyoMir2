using System;
using System.Buffers.Binary;
using System.Data;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using MySqlConnector;
using SystemModule;
using SystemModule.Common;

namespace GameSvr
{
    internal static class DatabasePendingSaveDrainValidationScenarios
    {
        public static int Validate(Action<string> log)
        {
            log ??= _ => { };
            var oldJournalDirectoryOverride = PendingSaveJournal.DirectoryOverrideForValidation;
            var oldGoldChangeJournalDirectoryOverride = PendingGoldChangeJournal.DirectoryOverrideForValidation;
            var oldSellOffSnapshotJournalDirectoryOverride = PendingSellOffSnapshotJournal.DirectoryOverrideForValidation;
            var validationJournalDirectory = Path.Combine(
                Path.GetTempPath(),
                "LyoMir2_GameSvr_PendingSaveJournal_" + Guid.NewGuid().ToString("N"));
            var validationGoldChangeJournalDirectory = Path.Combine(
                Path.GetTempPath(),
                "LyoMir2_GameSvr_PendingGoldChangeJournal_" + Guid.NewGuid().ToString("N"));
            var validationSellOffSnapshotJournalDirectory = Path.Combine(
                Path.GetTempPath(),
                "LyoMir2_GameSvr_PendingSellOffSnapshotJournal_" + Guid.NewGuid().ToString("N"));
            PendingSaveJournal.DirectoryOverrideForValidation = validationJournalDirectory;
            PendingGoldChangeJournal.DirectoryOverrideForValidation = validationGoldChangeJournalDirectory;
            PendingSellOffSnapshotJournal.DirectoryOverrideForValidation = validationSellOffSnapshotJournalDirectory;

            try
            {
                log("[DBSaveDrain] 开始验证 GameSvr pending DB 写入 drain。");
                ValidatePendingCountIncludesGoldChanges();
                ValidateNonIdempotentGoldChangeJournal();
                ValidatePendingJournalBlocksFalseSuccessfulDrain();
                ValidatePendingSellOffSnapshotJournalRecovery(log);
                ValidateSellOffDrainFailureVisibility(log);
                ValidateSellOffTradeFlow(log);
                ValidateOnlinePlayerShutdownSaveSubmission();
                ValidatePendingSaveJournalRecovery();
                ValidateDbServiceTcpSaveClientPath();
                ValidateRealDbServerTcpSaveAndGracefulDrain(log);
                ValidateRealGameServerKilledProcessJournalRecovery(log);
                ValidateThreeServiceConcurrentShutdownWithLockedDatabaseDrain(log);
                ValidateThreeServiceConcurrentShutdownWithMySqlPoolExhaustionDrain(log);
                ValidateThreeServiceConcurrentShutdownWithMySqlKilledConnectionDrain(log);
                ValidateRealDbServerLockedDatabaseDrainFailure(log);
                PendingSaveJournal.ClearForValidation();
                ValidateRealDbServerMySqlLockWaitDrainFailure(log);
                PendingSaveJournal.ClearForValidation();
                ValidateRealDbServerMySqlPoolExhaustionDrainFailure(log);
                PendingSaveJournal.ClearForValidation();
                ValidateRealDbServerMySqlKilledConnectionDrainFailure(log);
                PendingSaveJournal.ClearForValidation();
                ValidateRejectNewWritesAfterStop();
                ValidateDrainReportSummary();
                ValidateShutdownDrainPolicy();
                log("[DBSaveDrain] 通过: 角色保存、金币变更 pending 计数、非幂等金币变更 journal 留痕、未确认 journal 阻止 drain 误报成功、寄售全量快照 journal 可重放恢复、寄售保存失败可见性、寄售真实交易服务端闭环、在线玩家停服保存提交链路、角色保存 journal 强杀恢复前置链路、DBService TCP 保存客户端路径、真实 DBSvr 保存后重读一致性与停服 drain、真实 GameSvr 进程强杀后 journal 重启恢复、三服务同时停服伴随 SQLite 锁库保存 drain、三服务同时停服伴随 MySQL 连接池耗尽与保存连接断线 drain、真实 SQLite 锁库失败 drain、真实 MySQL 表写锁等待失败 drain、真实 MySQL 连接池耗尽失败 drain、真实 MySQL 保存连接断线失败 drain、停服后拒绝新写入、停服 drain 超时策略和统一 drain 汇总均已验证。");
                return 0;
            }
            catch (Exception ex)
            {
                log("[DBSaveDrain] 失败: " + ex.Message);
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine(ex);
                Console.ResetColor();
                return 1;
            }
            finally
            {
                PendingSaveJournal.DirectoryOverrideForValidation = oldJournalDirectoryOverride;
                PendingGoldChangeJournal.DirectoryOverrideForValidation = oldGoldChangeJournalDirectoryOverride;
                PendingSellOffSnapshotJournal.DirectoryOverrideForValidation = oldSellOffSnapshotJournalDirectoryOverride;
                DeleteDirectoryWithRetry(validationJournalDirectory, log);
                DeleteDirectoryWithRetry(validationGoldChangeJournalDirectory, log);
                DeleteDirectoryWithRetry(validationSellOffSnapshotJournalDirectory, log);
            }
        }

        public static int ValidateThreeServiceConcurrentShutdown(Action<string> log)
        {
            log ??= _ => { };

            try
            {
                log("[DBSaveDrain] 开始验证 LoginSvr/GameSvr/DBSvr 三服务真实进程近同时优雅停服 drain。");
                ValidateThreeServiceConcurrentShutdownDrain(log);
                log("[DBSaveDrain] 通过: LoginSvr/GameSvr/DBSvr 三服务真实进程近同时优雅停服 drain 均输出成功汇总。");
                return 0;
            }
            catch (Exception ex)
            {
                log("[DBSaveDrain] 三服务真实进程近同时停服验证失败: " + ex.Message);
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine(ex);
                Console.ResetColor();
                return 1;
            }
        }

        private static void ValidatePendingCountIncludesGoldChanges()
        {
            var engine = new TFrontEngine();
            engine.AddToSaveRcdList(new TSaveRcd
            {
                sAccount = "codex_account",
                sChrName = "codex_char",
                nSessionID = 1
            });
            engine.AddChangeGoldList("codex_gm", "codex_char", 100);

            Require(engine.PendingDbWriteCountForValidation() == 2, "pending 计数未同时包含角色保存和金币变更。");
            Require(!engine.IsIdle(), "存在 pending DB 写入时 IsIdle 不应返回 true。");

            var drained = engine.StopAndWaitForPendingSaves(TimeSpan.FromMilliseconds(20), CancellationToken.None);
            Require(!drained, "未启动处理线程且存在 pending 写入时，停服 drain 应明确超时失败。");
        }

        private static void ValidateNonIdempotentGoldChangeJournal()
        {
            PendingGoldChangeJournal.ClearForValidation();

            var engine = new TFrontEngine();
            engine.AddChangeGoldList("codex_gm", "codex_offline_gold_char", 321);

            Require(engine.PendingDbWriteCountForValidation() == 1, "金币变更应进入 pending 计数。");
            Require(PendingGoldChangeJournal.PendingFileCountForValidation() == 0, "世界线程提交金币变更时不得同步写 journal。");
            engine.ProcessPendingDbWritesForValidation();
            Require(PendingGoldChangeJournal.PendingFileCountForValidation() == 1, "持久化 worker 应写入 1 个非幂等 journal 文件。");

            var unresolvedRecords = PendingGoldChangeJournal.LoadAll(message => M2Share.ErrorMessage(message));
            Require(unresolvedRecords.Count == 1, "非幂等金币变更 journal 应能读取 1 条未确认记录。");
            Require(unresolvedRecords[0].sGameMasterName == "codex_gm", "非幂等金币变更 journal 记录 GM 名不正确。");
            Require(unresolvedRecords[0].sGetGoldUser == "codex_offline_gold_char", "非幂等金币变更 journal 记录目标角色不正确。");
            Require(unresolvedRecords[0].nGold == 321, "非幂等金币变更 journal 记录金币变更量不正确。");

            var restartedEngine = new TFrontEngine();
            Require(restartedEngine.ReportUnresolvedGoldChangeJournalForValidation() == 1, "重启后的 FrontEngine 应报告 1 条未确认非幂等金币变更。");
            Require(restartedEngine.PendingDbWriteCountForValidation() == 0, "非幂等金币变更 journal 不应在重启后自动重放进 pending 队列。");

            PendingGoldChangeJournal.Delete(unresolvedRecords[0], message => M2Share.ErrorMessage(message));
            Require(PendingGoldChangeJournal.PendingFileCountForValidation() == 0, "人工核对或保存成功后应可删除非幂等金币变更 journal。");
            PendingGoldChangeJournal.ClearForValidation();
        }

        private static void ValidatePendingJournalBlocksFalseSuccessfulDrain()
        {
            PendingSaveJournal.ClearForValidation();
            PendingGoldChangeJournal.ClearForValidation();

            try
            {
                var roleRecord = new TSaveRcd
                {
                    sAccount = "codex_journal_account",
                    sChrName = "codex_journal_char",
                    nSessionID = 1,
                    HumanRcd = CreateHumData("codex_journal_account", "codex_journal_char")
                };
                Require(PendingSaveJournal.TryPersist(roleRecord, message => M2Share.ErrorMessage(message)), "验证用角色保存 journal 应写入成功。");
                Require(PendingSaveJournal.PendingFileCountForValidation() == 1, "验证用角色保存 journal 文件数量不正确。");
                var engineWithRoleJournal = new TFrontEngine();
                Require(!engineWithRoleJournal.StopAndWaitForPendingSaves(TimeSpan.FromMilliseconds(20), CancellationToken.None), "存在未确认角色保存 journal 时 drain 不应报成功。");

                PendingSaveJournal.ClearForValidation();
                var goldInfo = new TGoldChangeInfo
                {
                    sGameMasterName = "codex_gm",
                    sGetGoldUser = "codex_gold_journal_char",
                    nGold = 123
                };
                Require(PendingGoldChangeJournal.TryPersist(goldInfo, message => M2Share.ErrorMessage(message)), "验证用非幂等金币 journal 应写入成功。");
                Require(PendingGoldChangeJournal.PendingFileCountForValidation() == 1, "验证用非幂等金币 journal 文件数量不正确。");
                var engineWithGoldJournal = new TFrontEngine();
                Require(!engineWithGoldJournal.StopAndWaitForPendingSaves(TimeSpan.FromMilliseconds(20), CancellationToken.None), "存在未确认非幂等金币 journal 时 drain 不应报成功。");

                PendingGoldChangeJournal.ClearForValidation();
                var cleanEngine = new TFrontEngine();
                Require(cleanEngine.StopAndWaitForPendingSaves(TimeSpan.FromMilliseconds(20), CancellationToken.None), "无 pending 和无 journal 时 drain 应成功。");
            }
            finally
            {
                PendingSaveJournal.ClearForValidation();
                PendingGoldChangeJournal.ClearForValidation();
            }
        }

        private static void ValidatePendingSellOffSnapshotJournalRecovery(Action<string> log)
        {
            log ??= _ => { };
            PendingSellOffSnapshotJournal.ClearForValidation();

            var oldConfig = M2Share.g_Config;
            var oldCommonDb = M2Share.CommonDB;
            var oldSellOffItemList = M2Share.sSellOffItemList;
            var tempRoot = Path.Combine(Path.GetTempPath(), "LyoMir2_GameSvr_SellOffJournal_" + Guid.NewGuid().ToString("N"));
            var sqlitePath = Path.Combine(tempRoot, "SellOffJournal.db");

            try
            {
                Directory.CreateDirectory(tempRoot);
                CreateSqliteGoldSalesTable(sqlitePath);
                M2Share.g_Config = new GameSvrConfig
                {
                    sDBType = "Sqlite",
                    sSqliteConnctionString = "Data Source=" + sqlitePath,
                    sConnctionString = DatabaseConfig.DefaultMySqlConnectionString
                };

                M2Share.sSellOffItemList = new List<TDealOffInfo>
                {
                    CreateSellOffDealForValidation(
                        "codex_selloff_seller",
                        "codex_selloff_buyer",
                        9876,
                        1,
                        710001)
                };
                var commonDb = new CommonDB();
                M2Share.CommonDB = commonDb;

                Require(commonDb.SaveSellOffItemList(), "寄售保存应在写入 journal 后成功落库。");
                Require(PendingSellOffSnapshotJournal.PendingFileCountForValidation() == 0, "寄售保存成功后应删除快照 journal。");
                var savedRow = ReadSingleGoldSalesRow(sqlitePath);
                Require(savedRow != null, "寄售保存后应在 TBL_GOLDSALES 中写入 1 行。");
                Require(savedRow.DealCharName == "codex_selloff_seller", "寄售保存后寄售人不正确。");
                Require(savedRow.BuyCharName == "codex_selloff_buyer", "寄售保存后购买人不正确。");
                Require(savedRow.State == 1, "寄售保存后状态不正确。");
                Require(savedRow.SellGold == 9876, "寄售保存后元宝数不正确。");
                var savedItems = SellOffSnapshotJson.DeserializeUserItems(savedRow.UseItems);
                Require(savedItems.Length == 9, "寄售保存后的 UseItems 应保留 9 个槽位。");
                RequireSellOffItem(savedItems[0], 710001, 301, 7, 15, 8, "寄售保存后的物品字段未完整写入。");

                var staleSnapshot = new List<TDealOffInfo>
                {
                    CreateSellOffDealForValidation(
                        "codex_stale_seller",
                        "codex_stale_buyer",
                        1111,
                        1,
                        715001)
                };
                Require(PendingSellOffSnapshotJournal.TryPersist(staleSnapshot, message => M2Share.ErrorMessage(message)) != null, "验证用旧寄售快照 journal 应写入成功。");
                Require(PendingSellOffSnapshotJournal.PendingFileCountForValidation() == 1, "验证用旧寄售快照 journal 文件数量不正确。");
                M2Share.sSellOffItemList = new List<TDealOffInfo>
                {
                    CreateSellOffDealForValidation(
                        "codex_superseding_seller",
                        "codex_superseding_buyer",
                        2222,
                        1,
                        716001)
                };
                Require(commonDb.SaveSellOffItemList(), "后续寄售快照保存应成功。");
                Require(PendingSellOffSnapshotJournal.PendingFileCountForValidation() == 0, "后续寄售快照保存成功后应删除旧快照 journal，避免重启后旧快照覆盖新 DB。");
                var supersedingRow = ReadSingleGoldSalesRow(sqlitePath);
                Require(supersedingRow.DealCharName == "codex_superseding_seller", "后续寄售快照保存后 DB 不应被旧快照覆盖。");
                Require(supersedingRow.SellGold == 2222, "后续寄售快照保存后元宝数不正确。");

                ClearGoldSalesRows(sqlitePath);
                var recoverySnapshot = new List<TDealOffInfo>
                {
                    CreateSellOffDealForValidation(
                        "codex_recovered_seller",
                        "codex_recovered_buyer",
                        6543,
                        3,
                        720001)
                };
                var journalRecord = PendingSellOffSnapshotJournal.TryPersist(recoverySnapshot, message => M2Share.ErrorMessage(message));
                Require(journalRecord != null, "验证用寄售快照 journal 应写入成功。");
                Require(PendingSellOffSnapshotJournal.PendingFileCountForValidation() == 1, "验证用寄售快照 journal 文件数量不正确。");

                Require(commonDb.RecoverPendingSellOffSnapshotJournalForValidation() == 1, "寄售快照 journal 应能重放恢复 1 个快照。");
                Require(PendingSellOffSnapshotJournal.PendingFileCountForValidation() == 0, "寄售快照 journal 恢复成功后应删除文件。");
                var recoveredRow = ReadSingleGoldSalesRow(sqlitePath);
                Require(recoveredRow != null, "寄售快照 journal 恢复后应写入 TBL_GOLDSALES。");
                Require(recoveredRow.DealCharName == "codex_recovered_seller", "寄售快照 journal 恢复后寄售人不正确。");
                Require(recoveredRow.BuyCharName == "codex_recovered_buyer", "寄售快照 journal 恢复后购买人不正确。");
                Require(recoveredRow.State == 3, "寄售快照 journal 恢复后状态不正确。");
                Require(recoveredRow.SellGold == 6543, "寄售快照 journal 恢复后元宝数不正确。");
                var recoveredItems = SellOffSnapshotJson.DeserializeUserItems(recoveredRow.UseItems);
                RequireSellOffItem(recoveredItems[0], 720001, 301, 7, 15, 8, "寄售快照 journal 恢复后的物品字段未完整写入。");

                M2Share.sSellOffItemList = new List<TDealOffInfo>();
                commonDb.LoadSellOffItemList();
                Require(M2Share.sSellOffItemList.Count == 1, "寄售 DB 重新加载后内存列表数量不正确。");
                var loadedDeal = M2Share.sSellOffItemList[0];
                Require(loadedDeal.sDealCharName == "codex_recovered_seller", "寄售 DB 重新加载后寄售人不正确。");
                Require(loadedDeal.nSellGold == 6543, "寄售 DB 重新加载后元宝数不正确。");
                Require(loadedDeal.UseItems.Length == 9, "寄售 DB 重新加载后 UseItems 槽位数量不正确。");
                RequireSellOffItem(loadedDeal.UseItems[0], 720001, 301, 7, 15, 8, "寄售 DB 重新加载后的物品字段未完整恢复。");
            }
            finally
            {
                M2Share.g_Config = oldConfig;
                M2Share.CommonDB = oldCommonDb;
                M2Share.sSellOffItemList = oldSellOffItemList;
                PendingSellOffSnapshotJournal.ClearForValidation();
                DeleteDirectoryWithRetry(tempRoot, log);
            }
        }

        private static void ValidateSellOffDrainFailureVisibility(Action<string> log)
        {
            log ??= _ => { };
            PendingSellOffSnapshotJournal.ClearForValidation();

            var oldConfig = M2Share.g_Config;
            var oldCommonDb = M2Share.CommonDB;
            var oldSellOffItemList = M2Share.sSellOffItemList;
            var tempRoot = Path.Combine(Path.GetTempPath(), "LyoMir2_GameSvr_SellOffDrainFailure_" + Guid.NewGuid().ToString("N"));
            var sqlitePath = Path.Combine(tempRoot, "SellOffDrainFailure.db");

            try
            {
                Directory.CreateDirectory(tempRoot);
                M2Share.g_Config = new GameSvrConfig
                {
                    sDBType = "Sqlite",
                    sSqliteConnctionString = "Data Source=" + sqlitePath,
                    sConnctionString = DatabaseConfig.DefaultMySqlConnectionString
                };
                M2Share.sSellOffItemList = new List<TDealOffInfo>
                {
                    CreateSellOffDealForValidation(
                        "codex_selloff_failure_seller",
                        "codex_selloff_failure_buyer",
                        3333,
                        1,
                        725001)
                };

                var failingCommonDb = new CommonDB();
                M2Share.CommonDB = failingCommonDb;
                Require(!failingCommonDb.SaveSellOffItemList(), "缺失 TBL_GOLDSALES 时寄售保存应失败。");
                Require(failingCommonDb.FailedSellOffSaveCountForValidation() == 1, "寄售保存失败应记录失败计数。");
                Require(PendingSellOffSnapshotJournal.PendingFileCountForValidation() == 1, "寄售保存失败后应保留快照 journal。");
                Require(!failingCommonDb.StopAndWaitForPendingSellOffSaves(TimeSpan.FromMilliseconds(20), CancellationToken.None), "寄售保存失败但 pending 清空时 drain 不应报成功。");

                CreateSqliteGoldSalesTable(sqlitePath);
                var recoveryCommonDb = new CommonDB();
                M2Share.CommonDB = recoveryCommonDb;
                Require(recoveryCommonDb.RecoverPendingSellOffSnapshotJournalForValidation() == 1, "寄售保存失败遗留 journal 应可重放恢复。");
                Require(PendingSellOffSnapshotJournal.PendingFileCountForValidation() == 0, "寄售保存失败遗留 journal 恢复后应删除。");
                Require(recoveryCommonDb.FailedSellOffSaveCountForValidation() == 0, "寄售 journal 恢复成功后新 CommonDB 失败计数应为 0。");
                Require(recoveryCommonDb.StopAndWaitForPendingSellOffSaves(TimeSpan.FromMilliseconds(20), CancellationToken.None), "寄售 journal 恢复完成后 drain 应成功。");

                var recoveredRow = ReadSingleGoldSalesRow(sqlitePath);
                Require(recoveredRow != null, "寄售失败恢复后应写入 TBL_GOLDSALES。");
                Require(recoveredRow.DealCharName == "codex_selloff_failure_seller", "寄售失败恢复后寄售人不正确。");
                Require(recoveredRow.SellGold == 3333, "寄售失败恢复后元宝数不正确。");
            }
            finally
            {
                M2Share.g_Config = oldConfig;
                M2Share.CommonDB = oldCommonDb;
                M2Share.sSellOffItemList = oldSellOffItemList;
                PendingSellOffSnapshotJournal.ClearForValidation();
                DeleteDirectoryWithRetry(tempRoot, log);
            }
        }

        private static void ValidateSellOffTradeFlow(Action<string> log)
        {
            log ??= _ => { };
            PendingSellOffSnapshotJournal.ClearForValidation();

            var oldConfig = M2Share.g_Config;
            var oldCommonDb = M2Share.CommonDB;
            var oldSellOffItemList = M2Share.sSellOffItemList;
            var oldUserEngine = M2Share.UserEngine;
            var oldObjectManager = M2Share.ObjectManager;
            var oldGameLogGameGold = M2Share.g_boGameLogGameGold;
            var tempRoot = Path.Combine(Path.GetTempPath(), "LyoMir2_GameSvr_SellOffTrade_" + Guid.NewGuid().ToString("N"));
            var sqlitePath = Path.Combine(tempRoot, "SellOffTrade.db");

            const ushort itemIndex = 301;
            const ushort rentRestrictedItemIndex = 302;
            const int makeIndex = 730001;
            const int rentRestrictedMakeIndex = 730002;
            const int sellGold = 2000;
            const int tradeFee = 10;
            const int sellerOriginalGameGold = 500;
            const int buyerOriginalGameGold = 10000;
            const string itemName = "验证寄售物";
            const string rentRestrictedItemName = "禁租寄售验证物";

            try
            {
                Directory.CreateDirectory(tempRoot);
                CreateSqliteGoldSalesTable(sqlitePath);

                M2Share.g_Config = new GameSvrConfig
                {
                    sDBType = "Sqlite",
                    sSqliteConnctionString = "Data Source=" + sqlitePath,
                    sConnctionString = DatabaseConfig.DefaultMySqlConnectionString,
                    nDecUserGameGold = tradeFee,
                    sGameGoldName = "元宝"
                };
                M2Share.g_boGameLogGameGold = false;
                M2Share.ObjectManager = new ObjectManager();
                M2Share.UserEngine = new UserEngine();
                EnsureStdItemForValidation(M2Share.UserEngine, itemIndex, itemName);
                EnsureStdItemForValidation(M2Share.UserEngine, rentRestrictedItemIndex, rentRestrictedItemName, GoodItem.BindUnableToRent);
                M2Share.sSellOffItemList = new List<TDealOffInfo>();
                var commonDb = new CommonDB();
                M2Share.CommonDB = commonDb;

                var seller = CreateSellOffTradePlayerForValidation("codex_selloff_trade_seller_account", "sell_trade_seller", sellerOriginalGameGold, isOfflineForSocket: false);
                var buyer = CreateSellOffTradePlayerForValidation("codex_selloff_trade_buyer_account", "sell_trade_buyer", buyerOriginalGameGold, isOfflineForSocket: true);
                AddOnlinePlayerForValidation(M2Share.UserEngine, seller);
                AddOnlinePlayerForValidation(M2Share.UserEngine, buyer);

                var listedItem = new TUserItem
                {
                    MakeIndex = makeIndex,
                    wIndex = itemIndex,
                    Dura = 7,
                    DuraMax = 15,
                    btValue = new byte[14]
                };
                listedItem.btValue[8] = 8;
                seller.m_ItemList.Add(listedItem);

                var rentRestrictedItem = new TUserItem
                {
                    MakeIndex = rentRestrictedMakeIndex,
                    wIndex = rentRestrictedItemIndex,
                    Dura = 5,
                    DuraMax = 10,
                    btValue = new byte[14]
                };
                seller.m_ItemList.Add(rentRestrictedItem);
                seller.ClientAddSellOffItemForValidation(rentRestrictedMakeIndex, rentRestrictedItemName);
                Require(seller.SellOffStagingItemCountForValidation() == 0, "BindUnableToRent 物品不应进入寄售临时框。");
                Require(FindUserItemByMakeIndex(seller.m_ItemList, rentRestrictedMakeIndex) != null, "BindUnableToRent 物品寄售失败后仍应留在背包。");

                var bypassSeller = CreateSellOffTradePlayerForValidation("codex_selloff_restricted_account", "sell_restricted_seller", sellerOriginalGameGold, isOfflineForSocket: false);
                var bypassRestrictedItem = new TUserItem
                {
                    MakeIndex = rentRestrictedMakeIndex + 1,
                    wIndex = rentRestrictedItemIndex,
                    Dura = 5,
                    DuraMax = 10,
                    btValue = new byte[14]
                };
                bypassSeller.AddSellOffStagingItemForValidation(bypassRestrictedItem);
                bypassSeller.ClientSellOffEndForValidation(buyer.m_sCharName, sellGold, 0, 0);
                Require(bypassSeller.SellOffStagingItemCountForValidation() == 0, "BindUnableToRent 物品不应绕过临时框进入正式寄售。");
                Require(FindUserItemByMakeIndex(bypassSeller.m_ItemList, rentRestrictedMakeIndex + 1) != null, "BindUnableToRent 物品确认寄售失败后应退回背包。");
                Require(M2Share.sSellOffItemList.Count == 0, "BindUnableToRent 物品确认寄售失败后不应写入全局寄售列表。");

                seller.ClientAddSellOffItemForValidation(makeIndex, itemName);
                Require(seller.SellOffStagingItemCountForValidation() == 1, "寄售上架前应把背包物品移入临时寄售框。");
                Require(FindUserItemByMakeIndex(seller.m_ItemList, makeIndex) == null, "寄售上架后卖家背包不应继续保留该物品。");

                seller.ClientSellOffEndForValidation(buyer.m_sCharName, sellGold, 0, 0);
                Require(seller.SellOffStagingItemCountForValidation() == 0, "寄售确认后临时寄售框应清空。");
                Require(seller.m_nGameGold == sellerOriginalGameGold - tradeFee, "寄售确认后卖家应扣除上架手续费。");
                Require(M2Share.sSellOffItemList.Count == 1, "寄售确认后全局寄售列表应有 1 条待购买记录。");
                var listedDeal = M2Share.sSellOffItemList[0];
                Require(listedDeal.N == 0, "寄售确认后状态应为待购买。");
                Require(listedDeal.sDealCharName == seller.m_sCharName, "寄售确认后卖家名不正确。");
                Require(listedDeal.sBuyCharName == buyer.m_sCharName, "寄售确认后买家名不正确。");
                Require(listedDeal.nSellGold == sellGold, "寄售确认后交易元宝数不正确。");
                RequireSellOffItem(listedDeal.UseItems[0], makeIndex, itemIndex, 7, 15, 8, "寄售确认后内存物品字段不完整。");

                var listedRow = ReadSingleGoldSalesRow(sqlitePath);
                Require(listedRow != null, "寄售确认后应写入 TBL_GOLDSALES。");
                Require(listedRow.State == 0, "寄售确认后 DB 状态应为待购买。");
                Require(listedRow.DealCharName == seller.m_sCharName, "寄售确认后 DB 卖家名不正确。");
                Require(listedRow.BuyCharName == buyer.m_sCharName, "寄售确认后 DB 买家名不正确。");
                Require(listedRow.SellGold == sellGold, "寄售确认后 DB 元宝数不正确。");
                RequireSellOffItem(SellOffSnapshotJson.DeserializeUserItems(listedRow.UseItems)[0], makeIndex, itemIndex, 7, 15, 8, "寄售确认后 DB 物品字段不完整。");

                M2Share.sSellOffItemList = new List<TDealOffInfo>();
                commonDb.LoadSellOffItemList();
                Require(M2Share.sSellOffItemList.Count == 1, "寄售交易购买前应能从 DB 重载 1 条待购买记录。");
                RequireSellOffItem(M2Share.sSellOffItemList[0].UseItems[0], makeIndex, itemIndex, 7, 15, 8, "寄售交易购买前 DB 重载物品字段不完整。");

                buyer.ClientBuySellOffItemForValidation(seller.m_sCharName);
                Require(buyer.m_nGameGold == buyerOriginalGameGold - sellGold - tradeFee, "寄售购买后买家元宝扣减不正确。");
                Require(seller.m_nGameGold == sellerOriginalGameGold - tradeFee + sellGold, "寄售购买后在线卖家元宝入账不正确。");
                var purchasedItem = FindUserItemByMakeIndex(buyer.m_ItemList, makeIndex);
                RequireSellOffItem(purchasedItem, makeIndex, itemIndex, 7, 15, 8, "寄售购买后买家背包物品不完整。");
                Require(M2Share.sSellOffItemList.Count == 1, "寄售购买后当前交易记录应保留用于交易记录查询。");
                Require(M2Share.sSellOffItemList[0].N == 2, "寄售购买后内存状态应为交易结束。");

                var completedRow = ReadSingleGoldSalesRow(sqlitePath);
                Require(completedRow.State == 2, "寄售购买后 DB 状态应为交易结束。");
                Require(completedRow.DealCharName == seller.m_sCharName, "寄售购买后 DB 卖家名不正确。");
                Require(completedRow.BuyCharName == buyer.m_sCharName, "寄售购买后 DB 买家名不正确。");
                Require(completedRow.SellGold == sellGold, "寄售购买后 DB 元宝数不正确。");
                RequireSellOffItem(SellOffSnapshotJson.DeserializeUserItems(completedRow.UseItems)[0], makeIndex, itemIndex, 7, 15, 8, "寄售购买后 DB 物品字段不完整。");
                Require(PendingSellOffSnapshotJournal.PendingFileCountForValidation() == 0, "寄售交易保存成功后不应遗留快照 journal。");
            }
            finally
            {
                M2Share.g_Config = oldConfig;
                M2Share.CommonDB = oldCommonDb;
                M2Share.sSellOffItemList = oldSellOffItemList;
                M2Share.UserEngine = oldUserEngine;
                M2Share.ObjectManager = oldObjectManager;
                M2Share.g_boGameLogGameGold = oldGameLogGameGold;
                PendingSellOffSnapshotJournal.ClearForValidation();
                DeleteDirectoryWithRetry(tempRoot, log);
            }
        }

        private static void ValidateOnlinePlayerShutdownSaveSubmission()
        {
            var oldFrontEngine = M2Share.FrontEngine;
            var oldUserEngine = M2Share.UserEngine;
            var oldObjectManager = M2Share.ObjectManager;

            try
            {
                M2Share.ObjectManager = new ObjectManager();
                M2Share.FrontEngine = new TFrontEngine();
                M2Share.UserEngine = new UserEngine();

                var player = CreateOnlinePlayerForShutdownSaveValidation(
                    "codex_online_account",
                    "codex_online_char",
                    7001,
                    isAi: false);
                var aiPlayer = CreateOnlinePlayerForShutdownSaveValidation(
                    "codex_ai_account",
                    "codex_ai_char",
                    7002,
                    isAi: true);
                AddOnlinePlayerForValidation(M2Share.UserEngine, player);
                AddOnlinePlayerForValidation(M2Share.UserEngine, aiPlayer);

                var submittedCount = AppService.SubmitOnlinePlayerSavesForShutdown();
                Require(submittedCount == 2, "停服保存提交应枚举当前在线玩家快照。");

                var pendingRecords = M2Share.FrontEngine.PendingSaveRecordsForValidation();
                Require(pendingRecords.Length == 2, "普通在线玩家和 AI 玩家均应进入统一保存 pending。");

                var saveRecord = pendingRecords.Single(record => ReferenceEquals(record.PlayObject, player));
                Require(ReferenceEquals(saveRecord.PlayObject, player), "保存 pending 应保留原在线玩家引用。");
                Require(saveRecord.sAccount == player.m_sUserID, "保存 pending 账号与在线玩家不一致。");
                Require(saveRecord.sChrName == player.m_sCharName, "保存 pending 角色名与在线玩家不一致。");
                Require(saveRecord.nSessionID == player.m_nSessionID, "保存 pending 会话 ID 与在线玩家不一致。");
                Require(saveRecord.HumanRcd.Data.sAccount == player.m_sUserID, "停服保存快照账号不正确。");
                Require(saveRecord.HumanRcd.Data.sCharName == player.m_sCharName, "停服保存快照角色名不正确。");
                Require(saveRecord.HumanRcd.Data.sCurMap == player.m_sMapName, "停服保存快照地图不正确。");
                Require(saveRecord.HumanRcd.Data.wCurX == player.m_nCurrX, "停服保存快照 X 坐标不正确。");
                Require(saveRecord.HumanRcd.Data.wCurY == player.m_nCurrY, "停服保存快照 Y 坐标不正确。");
                Require(saveRecord.HumanRcd.Data.Abil.Level == player.m_Abil.Level, "停服保存快照等级不正确。");
                Require(saveRecord.HumanRcd.Data.nGold == player.m_nGold, "停服保存快照金币不正确。");
                Require(saveRecord.HumanRcd.Data.nGameGold == player.m_nGameGold, "停服保存快照元宝不正确。");
                Require(saveRecord.HumanRcd.Data.nGamePoint == player.m_nGamePoint, "停服保存快照游戏点不正确。");
                Require(saveRecord.HumanRcd.Data.HumItems[Grobal2.U_WEAPON].MakeIndex == 910001, "停服保存快照装备未复制。");
                Require(saveRecord.HumanRcd.Data.BagItems[0].MakeIndex == 920001, "停服保存快照背包未复制。");
                Require(saveRecord.HumanRcd.Data.StorageItems[0].MakeIndex == 930001, "停服保存快照仓库未复制。");
                Require(saveRecord.HumanRcd.Data.Magic[0].wMagIdx == 12, "停服保存快照技能 ID 未复制。");
                Require(saveRecord.HumanRcd.Data.Magic[0].btLevel == 2, "停服保存快照技能等级未复制。");
                Require(pendingRecords.Any(record => ReferenceEquals(record.PlayObject, aiPlayer)), "AI 保存 pending 应保留原 AI 玩家引用。");

                var drained = M2Share.FrontEngine.StopAndWaitForPendingSaves(TimeSpan.FromMilliseconds(20), CancellationToken.None);
                Require(!drained, "未启动 FrontEngine 处理线程时，在线玩家停服保存 pending 应让 drain 明确失败而不是误报完成。");
                Require(M2Share.FrontEngine.PendingDbWriteCountForValidation() == 2, "未处理的在线玩家与 AI 保存 pending 不应被 drain 静默清除。");
            }
            finally
            {
                M2Share.FrontEngine = oldFrontEngine;
                M2Share.UserEngine = oldUserEngine;
                M2Share.ObjectManager = oldObjectManager;
            }
        }

        private static TPlayObject CreateOnlinePlayerForShutdownSaveValidation(
            string account,
            string charName,
            int sessionId,
            bool isAi)
        {
            var player = new TPlayObject
            {
                m_sUserID = account,
                m_sCharName = charName,
                m_nSessionID = sessionId,
                m_sIPaddr = "127.0.0.1",
                m_sMapName = "3",
                m_sMapFileName = "3",
                m_nCurrX = 321,
                m_nCurrY = 123,
                m_btDirection = 5,
                m_btHair = 3,
                m_btGender = PlayGender.WoMan,
                m_btJob = M2Share.jWizard,
                m_nGold = 76543,
                m_nGameGold = 1234,
                m_nGamePoint = 5678,
                m_boAI = isAi,
                m_boRcdSaved = false
            };

            player.m_Abil.Level = 46;
            player.m_Abil.HP = 111;
            player.m_Abil.MP = 77;
            player.m_Abil.MaxHP = 222;
            player.m_Abil.MaxMP = 155;
            player.m_Abil.Exp = 9876;
            player.m_Abil.MaxExp = 50000;
            player.m_WAbil.Level = player.m_Abil.Level;
            player.m_WAbil.HP = player.m_Abil.HP;
            player.m_WAbil.MP = player.m_Abil.MP;
            player.m_WAbil.MaxHP = player.m_Abil.MaxHP;
            player.m_WAbil.MaxMP = player.m_Abil.MaxMP;
            player.m_UseItems[Grobal2.U_WEAPON] = new TUserItem
            {
                MakeIndex = 910001,
                wIndex = 201,
                Dura = 11,
                DuraMax = 20
            };
            player.m_ItemList.Add(new TUserItem
            {
                MakeIndex = 920001,
                wIndex = 301,
                Dura = 7,
                DuraMax = 9
            });
            player.m_StorageItemList.Add(new TUserItem
            {
                MakeIndex = 930001,
                wIndex = 401,
                Dura = 5,
                DuraMax = 8
            });
            player.m_MagicList.Add(new TUserMagic
            {
                MagicInfo = new TMagic { wMagicID = 12, sMagicName = "ValidationMagic" },
                wMagIdx = 12,
                btLevel = 2,
                btKey = 7,
                nTranPoint = 345
            });

            return player;
        }

        private static TPlayObject CreateSellOffTradePlayerForValidation(
            string account,
            string charName,
            int gameGold,
            bool isOfflineForSocket)
        {
            var player = new TPlayObject
            {
                m_sUserID = account,
                m_sCharName = charName,
                m_nSessionID = 9001,
                m_sIPaddr = "127.0.0.1",
                m_sMapName = "3",
                m_sMapFileName = "3",
                m_nCurrX = 120,
                m_nCurrY = 130,
                m_nGameGold = gameGold,
                bo_YBDEAL = true,
                m_boOffLineFlag = isOfflineForSocket,
                m_boRcdSaved = false
            };
            player.m_Abil.MaxWeight = 500;
            player.m_WAbil.MaxWeight = 500;
            return player;
        }

        private static void EnsureStdItemForValidation(UserEngine userEngine, ushort itemIndex, string itemName, int bindMode = 0)
        {
            Require(userEngine != null, "验证用 UserEngine 未初始化。");
            while (userEngine.StdItemList.Count < itemIndex)
            {
                userEngine.StdItemList.Add(new GoodItem { Name = string.Empty });
            }

            userEngine.StdItemList[itemIndex - 1] = new GoodItem
            {
                Name = itemName,
                DuraMax = 15,
                Weight = 1,
                ItemType = GoodType.ITEM_ETC,
                BindMode = bindMode
            };
        }

        private static TUserItem FindUserItemByMakeIndex(IList<TUserItem> items, int makeIndex)
        {
            if (items == null)
            {
                return null;
            }

            for (var i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (item != null && item.MakeIndex == makeIndex)
                {
                    return item;
                }
            }

            return null;
        }

        private static void AddOnlinePlayerForValidation(UserEngine userEngine, TPlayObject player)
        {
            Require(userEngine != null, "验证用 UserEngine 未初始化。");
            Require(player != null, "验证用在线玩家未初始化。");

            var field = typeof(UserEngine).GetField("m_PlayObjectList", BindingFlags.Instance | BindingFlags.NonPublic);
            var fieldValue = field?.GetValue(userEngine);
            Require(fieldValue is IList<TPlayObject>, "验证未能访问在线玩家列表。");
            var playObjects = (IList<TPlayObject>)fieldValue;

            if (!playObjects.Contains(player))
            {
                playObjects.Add(player);
            }
        }

        private static void ValidatePendingSaveJournalRecovery()
        {
            PendingSaveJournal.ClearForValidation();

            var firstEngine = new TFrontEngine();
            var humanData = CreateHumData("codex_recovery_account", "codex_recovery_char");
            humanData.Data.Abil.Level = 48;
            humanData.Data.nGold = 24680;
            humanData.Data.nGameGold = 13579;
            firstEngine.AddToSaveRcdList(new TSaveRcd
            {
                sAccount = "codex_recovery_account",
                sChrName = "codex_recovery_char",
                nSessionID = 8101,
                HumanRcd = humanData
            });

            Require(firstEngine.PendingDbWriteCountForValidation() == 1, "角色保存 journal 验证未建立原始 pending。");
            Require(PendingSaveJournal.PendingFileCountForValidation() == 0, "世界线程提交角色快照时不得同步写 journal。");
            firstEngine.ProcessPendingDbWritesForValidation();
            Require(PendingSaveJournal.PendingFileCountForValidation() == 1, "持久化 worker 应写入 1 个角色 journal 文件。");

            var recoveredEngine = new TFrontEngine();
            Require(recoveredEngine.RecoverPendingSaveJournalForValidation() == 1, "重启后的 FrontEngine 应从 journal 恢复 1 条角色保存。");
            var recoveredRecords = recoveredEngine.PendingSaveRecordsForValidation();
            Require(recoveredRecords.Length == 1, "journal 恢复后 pending 计数不正确。");
            var recoveredRecord = recoveredRecords[0];
            Require(recoveredRecord.sAccount == "codex_recovery_account", "journal 恢复账号不正确。");
            Require(recoveredRecord.sChrName == "codex_recovery_char", "journal 恢复角色名不正确。");
            Require(recoveredRecord.nSessionID == 8101, "journal 恢复会话 ID 不正确。");
            Require(recoveredRecord.HumanRcd.Data.Abil.Level == 48, "journal 恢复等级不正确。");
            Require(recoveredRecord.HumanRcd.Data.nGold == 24680, "journal 恢复金币不正确。");
            Require(recoveredRecord.HumanRcd.Data.nGameGold == 13579, "journal 恢复元宝不正确。");

            PendingSaveJournal.Delete(recoveredRecord, message => M2Share.ErrorMessage(message));
            Require(PendingSaveJournal.PendingFileCountForValidation() == 0, "角色保存成功后应删除 journal 文件。");
            PendingSaveJournal.ClearForValidation();
        }

        private static void ValidateDbServiceTcpSaveClientPath()
        {
            var oldConfig = M2Share.g_Config;
            var oldDataServer = M2Share.DataServer;
            var oldUserDbSection = M2Share.UserDBSection;
            var port = GetFreeTcpPort();
            using var fakeDbServer = new FakeDbServer(port);

            try
            {
                fakeDbServer.Start();
                M2Share.g_Config = new GameSvrConfig
                {
                    sDBAddr = "127.0.0.1",
                    nDBPort = port,
                    nDBQueryID = 0
                };
                M2Share.UserDBSection = new object();
                M2Share.DataServer = new DBService();
                M2Share.DataServer.Start();
                WaitForDbServiceConnected(M2Share.DataServer, TimeSpan.FromSeconds(2));

                var humanRcd = CreateHumData("codex_account", "codex_client_tcp_char");
                Require(HumDataService.SaveHumRcdToDB("codex_account", "codex_client_tcp_char", 1, humanRcd), "GameSvr DBService TCP 保存客户端路径应返回成功。");
                fakeDbServer.WaitForRequest(TimeSpan.FromSeconds(2));
                Require(fakeDbServer.ReceivedSaveRequest, "假 DBSvr 未收到 GameSvr 保存请求。");
                Require(fakeDbServer.ReceivedAccount == "codex_account", "假 DBSvr 收到的账号不正确，实际值: " + (fakeDbServer.ReceivedAccount ?? "<null>"));
                Require(fakeDbServer.ReceivedCharName == "codex_client_tcp_char", "假 DBSvr 收到的角色名不正确，实际值: " + (fakeDbServer.ReceivedCharName ?? "<null>"));
                Require(M2Share.g_Config.nSaveDBCount == 1, "GameSvr 保存计数应增加。");
            }
            finally
            {
                M2Share.DataServer?.Stop();
                fakeDbServer.Stop();
                M2Share.g_Config = oldConfig;
                M2Share.DataServer = oldDataServer;
                M2Share.UserDBSection = oldUserDbSection;
            }
        }

        private static void ValidateRealDbServerTcpSaveAndGracefulDrain(Action<string> log)
        {
            log ??= _ => { };
            var dbSvrDll = ResolveDbServerDllPath();
            Require(File.Exists(dbSvrDll), "未找到 DBSvr.dll，无法执行真实 DBSvr 进程联调: " + dbSvrDll);

            var tempRoot = Path.Combine(Path.GetTempPath(), "LyoMir2_GameSvr_DBSvr_Drain_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempRoot);
            var sqlitePath = Path.Combine(tempRoot, "Mir2RealDbsDrain.db");
            var configPath = Path.Combine(tempRoot, "dbsvr.conf");
            var shutdownMarkerPath = Path.Combine(tempRoot, "stop-dbs.validation");
            var output = new StringBuilder();
            var oldConfig = M2Share.g_Config;
            var oldDataServer = M2Share.DataServer;
            var oldUserDbSection = M2Share.UserDBSection;
            Process process = null;
            var dbPort = GetFreeTcpPort();
            var gatePort = GetFreeTcpPort();
            var idPort = GetFreeTcpPort();

            try
            {
                File.WriteAllText(Path.Combine(tempRoot, "AddrTable.txt"), "127.0.0.1" + Environment.NewLine, Encoding.UTF8);
                File.WriteAllText(Path.Combine(tempRoot, "ServerInfo.txt"), string.Empty, Encoding.UTF8);
                File.WriteAllText(Path.Combine(tempRoot, "DenyChrName.txt"), string.Empty, Encoding.UTF8);
                File.WriteAllText(Path.Combine(tempRoot, "ClearMakeIndex.txt"), string.Empty, Encoding.UTF8);
                WriteDbServerConfig(configPath, dbPort, gatePort, idPort, sqlitePath);

                const string account = "codex_real_dbs_account";
                const string charName = "codex_real_dbs_char";
                const int sessionId = 1;
                process = StartDbServerValidationProcess(
                    dbSvrDll,
                    tempRoot,
                    configPath,
                    shutdownMarkerPath,
                    output,
                    "--validation-login-session-account " + QuoteArgument(account)
                    + " --validation-login-session-id " + sessionId
                    + " --validation-login-session-ip 127.0.0.1");
                WaitForTcpPort("127.0.0.1", dbPort, TimeSpan.FromSeconds(10), process, output);

                M2Share.g_Config = new GameSvrConfig
                {
                    sDBAddr = "127.0.0.1",
                    nDBPort = dbPort,
                    nDBQueryID = 0
                };
                M2Share.UserDBSection = new object();
                HumDataService.ClearReceivedPacketsForValidation();
                M2Share.DataServer = new DBService();
                M2Share.DataServer.Start();
                WaitForDbServiceConnected(M2Share.DataServer, TimeSpan.FromSeconds(5));

                var humanRcd = CreateHumData(account, charName);
                humanRcd.Data.Abil.Level = 37;
                humanRcd.Data.nGold = 12345;
                humanRcd.Data.nGameGold = 23456;

                Require(
                    HumDataService.SaveHumRcdToDB(account, charName, sessionId, humanRcd),
                    "真实 DBSvr 进程保存角色应返回成功。输出: " + GetProcessOutputSnapshot(output));
                Require(ReadCharacterCount(sqlitePath, charName, account) == 1, "真实 DBSvr 保存后未在 SQLite TBL_CHARACTER 中查到角色。");
                Require(ReadCharacterLevel(sqlitePath, charName) == 37, "真实 DBSvr 保存后的角色等级不正确。");
                Require(ReadCharacterGameGold(sqlitePath, charName) == 23456, "真实 DBSvr 保存后的角色元宝不正确。");
                THumDataInfo reloadedHumanRcd = null;
                Require(HumDataService.LoadHumRcdFromDB(account, charName, "127.0.0.1", ref reloadedHumanRcd, sessionId), "真实 DBSvr 进程保存后重读角色应返回成功。");
                Require(reloadedHumanRcd != null, "真实 DBSvr 进程保存后重读角色结果为空。");
                Require(reloadedHumanRcd.Data.sAccount == account, "真实 DBSvr 进程保存后重读账号不一致。");
                Require(reloadedHumanRcd.Data.sCharName == charName, "真实 DBSvr 进程保存后重读角色名不一致。");
                Require(reloadedHumanRcd.Data.Abil.Level == 37, "真实 DBSvr 进程保存后重读等级不一致。");
                Require(reloadedHumanRcd.Data.nGold == 12345, "真实 DBSvr 进程保存后重读金币不一致。");
                Require(reloadedHumanRcd.Data.nGameGold == 23456, "真实 DBSvr 进程保存后重读元宝不一致。");

                M2Share.DataServer.Stop();
                File.WriteAllText(shutdownMarkerPath, "stop", Encoding.UTF8);
                Require(WaitForProcessExit(process, TimeSpan.FromSeconds(15)), "真实 DBSvr 收到停机哨兵后未在超时内退出。输出: " + output);
                Require(process.ExitCode == 0, "真实 DBSvr 进程退出码不为 0: " + process.ExitCode + " 输出: " + output);
                Require(GetProcessOutputSnapshot(output).Contains("DBSvr 停服 drain 汇总: success=True", StringComparison.Ordinal), "真实 DBSvr 停服未输出成功 drain 汇总。输出: " + GetProcessOutputSnapshot(output));
            }
            finally
            {
                M2Share.DataServer?.Stop();
                M2Share.g_Config = oldConfig;
                M2Share.DataServer = oldDataServer;
                M2Share.UserDBSection = oldUserDbSection;

                if (process != null)
                {
                    try
                    {
                        if (!process.HasExited)
                        {
                            process.Kill(entireProcessTree: true);
                            process.WaitForExit(5000);
                        }
                    }
                    catch
                    {
                    }

                    process.Dispose();
                }

                DeleteDirectoryWithRetry(tempRoot, log);
            }
        }

        private static void ValidateRealGameServerKilledProcessJournalRecovery(Action<string> log)
        {
            log ??= _ => { };
            var gameSvrDll = ResolveGameServerDllPath();
            var dbSvrDll = ResolveDbServerDllPath();
            var loginSvrDll = ResolveLoginServerDllPath();
            Require(File.Exists(gameSvrDll), "未找到 GameSvr.dll，无法执行真实 GameSvr 强杀恢复验证: " + gameSvrDll);
            Require(File.Exists(dbSvrDll), "未找到 DBSvr.dll，无法执行真实 GameSvr 强杀恢复验证: " + dbSvrDll);
            Require(File.Exists(loginSvrDll), "未找到 LoginSvr.dll，无法执行真实 GameSvr 强杀恢复验证: " + loginSvrDll);

            const string account = "codex_killed_journal_account";
            const string charName = "codex_killed_journal_char";
            const int sessionId = 1;
            const int expectedLevel = 46;
            const int expectedGold = 66001;

            var tempRoot = Path.Combine(Path.GetTempPath(), "LyoMir2_GameSvr_KillJournalRecovery_" + Guid.NewGuid().ToString("N"));
            var dbRoot = Path.Combine(tempRoot, "DBServer");
            var loginRoot = Path.Combine(tempRoot, "LoginSrv");
            var gameRoot = AppContext.BaseDirectory;
            var journalDirectory = Path.Combine(tempRoot, "PendingSaveJournal");
            Directory.CreateDirectory(dbRoot);
            Directory.CreateDirectory(loginRoot);
            Directory.CreateDirectory(journalDirectory);

            var sqlitePath = Path.Combine(tempRoot, "Mir2KilledJournalRecovery.db");
            var loginSqlitePath = Path.Combine(tempRoot, "LoginKilledJournalRecovery.db");
            var dbConfigPath = Path.Combine(dbRoot, "dbsvr.conf");
            var loginConfigPath = Path.Combine(loginRoot, "Logsrv.conf");
            var dbStopMarker = Path.Combine(tempRoot, "stop-dbs.kill-journal.validation");
            var loginStopMarker = Path.Combine(tempRoot, "stop-login.kill-journal.validation");
            var firstGameStopMarker = Path.Combine(tempRoot, "stop-game-first.kill-journal.validation");
            var secondGameStopMarker = Path.Combine(tempRoot, "stop-game-second.kill-journal.validation");
            var pendingReadyFile = Path.Combine(tempRoot, "game-pending-ready.txt");
            var pendingTriggerFile = Path.Combine(tempRoot, "game-pending-trigger.txt");
            var dbSaveBeginReadyFile = Path.Combine(tempRoot, "db-save-begin-ready.txt");
            var dbSaveBeginReleaseFile = Path.Combine(tempRoot, "db-save-begin-release.txt");
            var dbOutput = new StringBuilder();
            var loginOutput = new StringBuilder();
            var firstGameOutput = new StringBuilder();
            var secondGameOutput = new StringBuilder();
            Process dbProcess = null;
            Process loginProcess = null;
            Process firstGameProcess = null;
            Process secondGameProcess = null;

            var dbRolePort = GetFreeTcpPort();
            var dbGatePort = GetFreeTcpPort();
            var idPort = GetFreeTcpPort();
            var loginGatePort = GetFreeTcpPort();
            var loginMonPort = GetFreeTcpPort();
            var gameGatePort = GetFreeTcpPort();
            var secondGameGatePort = GetFreeTcpPort();
            var gameMsgPort = GetFreeTcpPort();
            var secondGameMsgPort = GetFreeTcpPort();

            try
            {
                WriteLoginServerValidationFiles(loginRoot, loginConfigPath, idPort, loginGatePort, loginMonPort, loginSqlitePath);
                WriteDbServerValidationFiles(dbRoot, dbConfigPath, dbRolePort, dbGatePort, idPort, sqlitePath);
                CreateLoginAccountSchema(loginSqlitePath);

                loginProcess = StartValidationProcess(
                    "LoginSvr",
                    loginSvrDll,
                    loginRoot,
                    "--config " + QuoteArgument(loginConfigPath)
                    + " --stop-when-file-exists " + QuoteArgument(loginStopMarker),
                    loginOutput);
                WaitForTcpPort("127.0.0.1", idPort, TimeSpan.FromSeconds(10), loginProcess, loginOutput, "LoginSvr ID 服务端口");

                dbProcess = StartValidationProcess(
                    "DBSvr",
                    dbSvrDll,
                    dbRoot,
                    "--config " + QuoteArgument(dbConfigPath)
                    + " --validation-login-session-account " + QuoteArgument(account)
                    + " --validation-login-session-id " + sessionId
                    + " --validation-login-session-ip 127.0.0.1"
                    + " --validation-save-begin-ready-file " + QuoteArgument(dbSaveBeginReadyFile)
                    + " --validation-save-begin-release-file " + QuoteArgument(dbSaveBeginReleaseFile)
                    + " --stop-when-file-exists " + QuoteArgument(dbStopMarker),
                    dbOutput);
                WaitForTcpPort("127.0.0.1", dbRolePort, TimeSpan.FromSeconds(10), dbProcess, dbOutput, "DBSvr 角色数据端口");
                WaitForTcpPort("127.0.0.1", dbGatePort, TimeSpan.FromSeconds(10), dbProcess, dbOutput, "DBSvr 网关消息端口");

                firstGameProcess = StartValidationProcess(
                    "GameSvr",
                    gameSvrDll,
                    gameRoot,
                    "--db-type Sqlite"
                    + " --sqlite-connection " + QuoteArgument("Data Source=" + sqlitePath)
                    + " --connection " + QuoteArgument("Data Source=" + sqlitePath)
                    + " --dbserver-db-type Sqlite"
                    + " --db-address 127.0.0.1"
                    + " --db-port " + dbRolePort
                    + " --ids-address 127.0.0.1"
                    + " --ids-port " + idPort
                    + " --gate-address 127.0.0.1"
                    + " --gate-port " + gameGatePort
                    + " --msgserver-address 127.0.0.1"
                    + " --msgserver-port " + gameMsgPort
                    + " --validation-pending-save-account " + QuoteArgument(account)
                    + " --validation-pending-save-char " + QuoteArgument(charName)
                    + " --validation-pending-save-session-id " + sessionId
                    + " --validation-pending-save-level " + expectedLevel
                    + " --validation-pending-save-gold " + expectedGold
                    + " --validation-pending-save-trigger-file " + QuoteArgument(pendingTriggerFile)
                    + " --validation-pending-save-ready-file " + QuoteArgument(pendingReadyFile)
                    + " --validation-pending-save-journal-dir " + QuoteArgument(journalDirectory)
                    + " --stop-when-file-exists " + QuoteArgument(firstGameStopMarker),
                    firstGameOutput);

                WaitForOutput(firstGameProcess, firstGameOutput, "游戏网关[", TimeSpan.FromSeconds(60), "首个 GameSvr 启动并进入可强杀状态");
                WaitForOutput(firstGameProcess, firstGameOutput, "数据库服务器[127.0.0.1:" + dbRolePort + "]连接成功", TimeSpan.FromSeconds(10), "首个 GameSvr 连接 DBSvr");
                WaitForOutput(dbProcess, dbOutput, "账号登陆服务器[127.0.0.1:" + idPort + "]链接成功", TimeSpan.FromSeconds(10), "DBSvr 连接 LoginSvr");

                File.WriteAllText(pendingTriggerFile, "queue", Encoding.UTF8);
                WaitForOutput(firstGameProcess, firstGameOutput, "验证 pending 角色保存已排队", TimeSpan.FromSeconds(20), "首个 GameSvr pending 保存排队完成");
                WaitForFileExists(pendingReadyFile, firstGameProcess, firstGameOutput, TimeSpan.FromSeconds(5), "首个 GameSvr pending 保存 ready 文件写入");
                WaitForJournalFileCount(journalDirectory, 1, firstGameProcess, firstGameOutput, TimeSpan.FromSeconds(5), "首个 GameSvr pending 保存 journal 写入");
                WaitForFileExists(dbSaveBeginReadyFile, dbProcess, dbOutput, TimeSpan.FromSeconds(20), "DBSvr 保存进入核心路径");

                Require(!firstGameProcess.HasExited, "首个 GameSvr 在强杀前已退出，不能证明 OS 强杀恢复。输出: " + firstGameOutput);
                firstGameProcess.Kill(entireProcessTree: true);
                Require(WaitForProcessExit(firstGameProcess, TimeSpan.FromSeconds(10)), "首个 GameSvr 强杀后未退出。输出: " + firstGameOutput);
                Require(CountJournalFiles(journalDirectory) == 1, "首个 GameSvr 被强杀后应保留 1 个角色保存 journal。输出: " + firstGameOutput);
                File.WriteAllText(dbSaveBeginReleaseFile, "release", Encoding.UTF8);

                secondGameProcess = StartValidationProcess(
                    "GameSvr",
                    gameSvrDll,
                    gameRoot,
                    "--db-type Sqlite"
                    + " --sqlite-connection " + QuoteArgument("Data Source=" + sqlitePath)
                    + " --connection " + QuoteArgument("Data Source=" + sqlitePath)
                    + " --dbserver-db-type Sqlite"
                    + " --db-address 127.0.0.1"
                    + " --db-port " + dbRolePort
                    + " --ids-address 127.0.0.1"
                    + " --ids-port " + idPort
                    + " --gate-address 127.0.0.1"
                    + " --gate-port " + secondGameGatePort
                    + " --msgserver-address 127.0.0.1"
                    + " --msgserver-port " + secondGameMsgPort
                    + " --validation-pending-save-journal-dir " + QuoteArgument(journalDirectory)
                    + " --stop-when-file-exists " + QuoteArgument(secondGameStopMarker),
                    secondGameOutput);

                WaitForOutput(secondGameProcess, secondGameOutput, "游戏网关[", TimeSpan.FromSeconds(60), "第二个 GameSvr 启动并进入可恢复状态");
                WaitForOutput(secondGameProcess, secondGameOutput, "数据库服务器[127.0.0.1:" + dbRolePort + "]连接成功", TimeSpan.FromSeconds(10), "第二个 GameSvr 连接 DBSvr");
                WaitForOutput(secondGameProcess, secondGameOutput, "已从角色保存 journal 恢复 pending save: recovered=1", TimeSpan.FromSeconds(20), "第二个 GameSvr 从 journal 恢复 pending 保存");
                WaitForJournalFileCount(
                    journalDirectory,
                    0,
                    secondGameProcess,
                    secondGameOutput,
                    TimeSpan.FromSeconds(20),
                    "第二个 GameSvr 保存成功后删除 journal",
                    dbOutput);
                WaitForSqliteCharacterValues(sqlitePath, charName, account, expectedLevel, expectedGold, TimeSpan.FromSeconds(10));

                File.WriteAllText(secondGameStopMarker, "stop", Encoding.UTF8);
                File.WriteAllText(dbStopMarker, "stop", Encoding.UTF8);
                File.WriteAllText(loginStopMarker, "stop", Encoding.UTF8);

                Require(WaitForProcessExit(secondGameProcess, TimeSpan.FromSeconds(45)), "第二个 GameSvr 收到停机哨兵后未退出。输出: " + secondGameOutput);
                Require(WaitForProcessExit(dbProcess, TimeSpan.FromSeconds(45)), "DBSvr 收到停机哨兵后未退出。输出: " + dbOutput);
                Require(WaitForProcessExit(loginProcess, TimeSpan.FromSeconds(45)), "LoginSvr 收到停机哨兵后未退出。输出: " + loginOutput);

                Require(secondGameProcess.ExitCode == 0, "第二个 GameSvr 进程退出码不为 0: " + secondGameProcess.ExitCode + " 输出: " + secondGameOutput);
                Require(dbProcess.ExitCode == 0, "DBSvr 进程退出码不为 0: " + dbProcess.ExitCode + " 输出: " + dbOutput);
                Require(loginProcess.ExitCode == 0, "LoginSvr 进程退出码不为 0: " + loginProcess.ExitCode + " 输出: " + loginOutput);
                Require(GetProcessOutputSnapshot(secondGameOutput).Contains("GameSvr 停服 drain 汇总: success=True", StringComparison.Ordinal), "第二个 GameSvr 未输出成功 drain 汇总。输出: " + GetProcessOutputSnapshot(secondGameOutput));
                Require(GetProcessOutputSnapshot(dbOutput).Contains("DBSvr 停服 drain 汇总: success=True", StringComparison.Ordinal), "DBSvr 未输出成功 drain 汇总。输出: " + GetProcessOutputSnapshot(dbOutput));
                Require(GetProcessOutputSnapshot(loginOutput).Contains("LoginSvr 停服 drain 汇总: success=True", StringComparison.Ordinal), "LoginSvr 未输出成功 drain 汇总。输出: " + GetProcessOutputSnapshot(loginOutput));
            }
            finally
            {
                WriteReleaseFileIfMissing(dbSaveBeginReleaseFile);
                KillProcessIfRunning(secondGameProcess);
                KillProcessIfRunning(firstGameProcess);
                KillProcessIfRunning(dbProcess);
                KillProcessIfRunning(loginProcess);
                secondGameProcess?.Dispose();
                firstGameProcess?.Dispose();
                dbProcess?.Dispose();
                loginProcess?.Dispose();
                DeleteDirectoryWithRetry(tempRoot, log);
            }
        }

        private static void ValidateRealDbServerLockedDatabaseDrainFailure(Action<string> log)
        {
            log ??= _ => { };
            var dbSvrDll = ResolveDbServerDllPath();
            Require(File.Exists(dbSvrDll), "未找到 DBSvr.dll，无法执行真实 DBSvr 锁库 drain 验证: " + dbSvrDll);

            var tempRoot = Path.Combine(Path.GetTempPath(), "LyoMir2_GameSvr_DBSvr_LockedDrain_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempRoot);
            var sqlitePath = Path.Combine(tempRoot, "Mir2LockedDbsDrain.db");
            var configPath = Path.Combine(tempRoot, "dbsvr.conf");
            var shutdownMarkerPath = Path.Combine(tempRoot, "stop-dbs.validation");
            var output = new StringBuilder();
            var oldConfig = M2Share.g_Config;
            var oldDataServer = M2Share.DataServer;
            var oldUserDbSection = M2Share.UserDBSection;
            Process process = null;
            SqliteConnection lockConnection = null;
            SqliteTransaction lockTransaction = null;
            var dbPort = GetFreeTcpPort();
            var gatePort = GetFreeTcpPort();
            var idPort = GetFreeTcpPort();

            try
            {
                File.WriteAllText(Path.Combine(tempRoot, "AddrTable.txt"), "127.0.0.1" + Environment.NewLine, Encoding.UTF8);
                File.WriteAllText(Path.Combine(tempRoot, "ServerInfo.txt"), string.Empty, Encoding.UTF8);
                File.WriteAllText(Path.Combine(tempRoot, "DenyChrName.txt"), string.Empty, Encoding.UTF8);
                File.WriteAllText(Path.Combine(tempRoot, "ClearMakeIndex.txt"), string.Empty, Encoding.UTF8);
                WriteDbServerConfig(configPath, dbPort, gatePort, idPort, sqlitePath);
                PrepareSqliteDatabaseForLock(sqlitePath);

                process = StartDbServerValidationProcess(
                    dbSvrDll,
                    tempRoot,
                    configPath,
                    shutdownMarkerPath,
                    output,
                    "--validation-sql-save-max-attempts 1 --validation-sql-save-retry-base-delay-ms 1 --validation-sqlite-busy-timeout-ms 1");
                WaitForTcpPort("127.0.0.1", dbPort, TimeSpan.FromSeconds(10), process, output);
                WaitForOutput(process, output, "数据库角色服务[", TimeSpan.FromSeconds(10), "真实锁库 DBSvr 角色数据服务启动完成");
                HoldSqliteWriteLock(sqlitePath, out lockConnection, out lockTransaction);

                M2Share.g_Config = new GameSvrConfig
                {
                    sDBAddr = "127.0.0.1",
                    nDBPort = dbPort,
                    nDBQueryID = 0
                };
                M2Share.UserDBSection = new object();
                HumDataService.ClearReceivedPacketsForValidation();
                M2Share.DataServer = new DBService();
                M2Share.DataServer.Start();
                WaitForDbServiceConnected(M2Share.DataServer, TimeSpan.FromSeconds(5));

                var engine = new TFrontEngine();
                const string account = "codex_locked_dbs_account";
                const string charName = "codex_locked_dbs_char";
                engine.AddToSaveRcdList(new TSaveRcd
                {
                    sAccount = account,
                    sChrName = charName,
                    nSessionID = 1,
                    HumanRcd = CreateHumData(account, charName)
                });

                Require(engine.PendingDbWriteCountForValidation() == 1, "真实锁库 drain 验证未建立 GameSvr pending 保存。");
                var drainTask = Task.Run(() => engine.StopAndWaitForPendingSaves(TimeSpan.FromSeconds(8), CancellationToken.None));
                var processTask = Task.Run(() =>
                {
                    var deadline = DateTime.UtcNow.AddSeconds(6);
                    while (!drainTask.IsCompleted && DateTime.UtcNow < deadline)
                    {
                        engine.ProcessPendingDbWritesForValidation();
                        Thread.Sleep(20);
                    }
                });

                Require(drainTask.Wait(TimeSpan.FromSeconds(10)), "真实锁库 GameSvr pending drain 未在超时内返回。");
                Require(processTask.Wait(TimeSpan.FromSeconds(1)), "真实锁库 GameSvr 队列处理任务未在超时内退出。");
                Require(!drainTask.Result, "真实 SQLite 锁库导致保存失败时，GameSvr 停服 drain 应明确失败。");
                Require(engine.PendingDbWriteCountForValidation() == 0, "真实锁库失败后 GameSvr pending 保存应归零。");
                Require(engine.FailedDbWriteCountForValidation() == 1, "真实锁库失败后 GameSvr 应记录明确失败。");

                ReleaseSqliteWriteLock(ref lockConnection, ref lockTransaction);
                M2Share.DataServer.Stop();
                File.WriteAllText(shutdownMarkerPath, "stop", Encoding.UTF8);
                Require(WaitForProcessExit(process, TimeSpan.FromSeconds(15)), "真实锁库 DBSvr 收到停机哨兵后未在超时内退出。输出: " + output);
                Require(process.ExitCode == 0, "真实锁库 DBSvr 进程退出码不为 0: " + process.ExitCode + " 输出: " + output);
                Require(GetProcessOutputSnapshot(output).Contains("DBSvr 停服 drain 汇总:", StringComparison.Ordinal), "真实锁库 DBSvr 停服未输出 drain 汇总。输出: " + GetProcessOutputSnapshot(output));
            }
            finally
            {
                ReleaseSqliteWriteLock(ref lockConnection, ref lockTransaction);
                M2Share.DataServer?.Stop();
                M2Share.g_Config = oldConfig;
                M2Share.DataServer = oldDataServer;
                M2Share.UserDBSection = oldUserDbSection;

                if (process != null)
                {
                    try
                    {
                        if (!process.HasExited)
                        {
                            process.Kill(entireProcessTree: true);
                            process.WaitForExit(5000);
                        }
                    }
                    catch
                    {
                    }

                    process.Dispose();
                }

                DeleteDirectoryWithRetry(tempRoot, log);
            }
        }

        private static void ValidateRealDbServerMySqlLockWaitDrainFailure(Action<string> log)
        {
            log ??= _ => { };
            var dbSvrDll = ResolveDbServerDllPath();
            Require(File.Exists(dbSvrDll), "未找到 DBSvr.dll，无法执行真实 DBSvr MySQL 表写锁 drain 验证: " + dbSvrDll);

            var tempRoot = Path.Combine(Path.GetTempPath(), "LyoMir2_GameSvr_DBSvr_MySqlLockedDrain_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempRoot);
            var databaseName = "LyoMir2_pending_drain_mysql_lock_"
                + DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture)
                + "_"
                + Guid.NewGuid().ToString("N").Substring(0, 8);
            var mysqlConnectionString = CreateTemporaryMySqlConnectionString(databaseName);
            var configPath = Path.Combine(tempRoot, "dbsvr.conf");
            var shutdownMarkerPath = Path.Combine(tempRoot, "stop-dbs.validation");
            var output = new StringBuilder();
            var oldConfig = M2Share.g_Config;
            var oldDataServer = M2Share.DataServer;
            var oldUserDbSection = M2Share.UserDBSection;
            Process process = null;
            MySqlConnection lockConnection = null;
            MySqlTransaction lockTransaction = null;
            var dbPort = GetFreeTcpPort();
            var gatePort = GetFreeTcpPort();
            var idPort = GetFreeTcpPort();

            try
            {
                File.WriteAllText(Path.Combine(tempRoot, "AddrTable.txt"), "127.0.0.1" + Environment.NewLine, Encoding.UTF8);
                File.WriteAllText(Path.Combine(tempRoot, "ServerInfo.txt"), string.Empty, Encoding.UTF8);
                File.WriteAllText(Path.Combine(tempRoot, "DenyChrName.txt"), string.Empty, Encoding.UTF8);
                File.WriteAllText(Path.Combine(tempRoot, "ClearMakeIndex.txt"), string.Empty, Encoding.UTF8);
                WriteDbServerMySqlConfig(configPath, dbPort, gatePort, idPort, mysqlConnectionString);

                process = StartDbServerValidationProcess(
                    dbSvrDll,
                    tempRoot,
                    configPath,
                    shutdownMarkerPath,
                    output,
                    "--db-type MySql"
                    + " --connection " + QuoteArgument(mysqlConnectionString)
                    + " --mysql-connection " + QuoteArgument(mysqlConnectionString)
                    + " --validation-sql-save-max-attempts 1"
                    + " --validation-sql-save-retry-base-delay-ms 1"
                    + " --validation-sql-save-failures-before-cooldown 1"
                    + " --validation-mysql-lock-wait-timeout-seconds 1");
                WaitForTcpPort("127.0.0.1", dbPort, TimeSpan.FromSeconds(20), process, output);
                WaitForOutput(process, output, "数据库角色服务[", TimeSpan.FromSeconds(20), "真实 MySQL 表写锁 DBSvr 角色数据服务启动完成");

                M2Share.g_Config = new GameSvrConfig
                {
                    sDBAddr = "127.0.0.1",
                    nDBPort = dbPort,
                    nDBQueryID = 0
                };
                M2Share.UserDBSection = new object();
                HumDataService.ClearReceivedPacketsForValidation();
                M2Share.DataServer = new DBService();
                M2Share.DataServer.Start();
                WaitForDbServiceConnected(M2Share.DataServer, TimeSpan.FromSeconds(8));

                const string account = "codex_mysql_lock_account";
                const string charName = "codex_mysql_lock_char";
                var firstSave = CreateHumData(account, charName);
                firstSave.Data.Abil.Level = 51;
                firstSave.Data.nGold = 5100;
                Require(HumDataService.SaveHumRcdToDB(account, charName, 1, firstSave), "真实 MySQL DBSvr 首次保存角色应成功。");

                var playerId = ReadMySqlCharacterId(mysqlConnectionString, charName, account);
                Require(playerId > 0, "真实 MySQL DBSvr 首次保存后未查到角色主表行。");
                HoldMySqlCharacterTableWriteLock(mysqlConnectionString, playerId, out lockConnection, out lockTransaction);
                HumDataService.ClearReceivedPacketsForValidation();

                var secondSave = CreateHumData(account, charName);
                secondSave.Data.Abil.Level = 52;
                secondSave.Data.nGold = 5200;
                var engine = new TFrontEngine();
                engine.AddToSaveRcdList(new TSaveRcd
                {
                    sAccount = account,
                    sChrName = charName,
                    nSessionID = 1,
                    HumanRcd = secondSave
                });

                Require(engine.PendingDbWriteCountForValidation() == 1, "真实 MySQL 表写锁 drain 验证未建立 GameSvr pending 保存。");
                var drainTask = Task.Run(() => engine.StopAndWaitForPendingSaves(TimeSpan.FromSeconds(10), CancellationToken.None));
                var processTask = Task.Run(() =>
                {
                    var deadline = DateTime.UtcNow.AddSeconds(8);
                    while (!drainTask.IsCompleted && DateTime.UtcNow < deadline)
                    {
                        engine.ProcessPendingDbWritesForValidation();
                        Thread.Sleep(20);
                    }
                });

                Require(drainTask.Wait(TimeSpan.FromSeconds(12)), "真实 MySQL 表写锁 GameSvr pending drain 未在超时内返回。输出: " + output);
                Require(processTask.Wait(TimeSpan.FromSeconds(1)), "真实 MySQL 表写锁 GameSvr 队列处理任务未在超时内退出。");
                Require(!drainTask.Result, "真实 MySQL 表写锁等待失败时，GameSvr 停服 drain 应明确失败。");
                Require(engine.PendingDbWriteCountForValidation() == 0, "真实 MySQL 表写锁失败后 GameSvr pending 保存应归零。");
                Require(engine.FailedDbWriteCountForValidation() == 1, "真实 MySQL 表写锁失败后 GameSvr 应记录明确失败。");

                ReleaseMySqlCharacterTableWriteLock(ref lockConnection, ref lockTransaction);
                M2Share.DataServer.Stop();
                File.WriteAllText(shutdownMarkerPath, "stop", Encoding.UTF8);
                Require(WaitForProcessExit(process, TimeSpan.FromSeconds(20)), "真实 MySQL 表写锁 DBSvr 收到停机哨兵后未在超时内退出。输出: " + output);
                Require(process.ExitCode == 0, "真实 MySQL 表写锁 DBSvr 进程退出码不为 0: " + process.ExitCode + " 输出: " + output);
                Require(GetProcessOutputSnapshot(output).Contains("DBSvr 停服 drain 汇总:", StringComparison.Ordinal), "真实 MySQL 表写锁 DBSvr 停服未输出 drain 汇总。输出: " + GetProcessOutputSnapshot(output));
            }
            finally
            {
                ReleaseMySqlCharacterTableWriteLock(ref lockConnection, ref lockTransaction);
                M2Share.DataServer?.Stop();
                M2Share.g_Config = oldConfig;
                M2Share.DataServer = oldDataServer;
                M2Share.UserDBSection = oldUserDbSection;

                if (process != null)
                {
                    try
                    {
                        if (!process.HasExited)
                        {
                            process.Kill(entireProcessTree: true);
                            process.WaitForExit(5000);
                        }
                    }
                    catch
                    {
                    }

                    process.Dispose();
                }

                DropTemporaryMySqlDatabase(mysqlConnectionString, databaseName, log);
                DeleteDirectoryWithRetry(tempRoot, log);
            }
        }

        private static void ValidateRealDbServerMySqlPoolExhaustionDrainFailure(Action<string> log)
        {
            log ??= _ => { };
            var dbSvrDll = ResolveDbServerDllPath();
            Require(File.Exists(dbSvrDll), "未找到 DBSvr.dll，无法执行真实 DBSvr MySQL 连接池耗尽 drain 验证: " + dbSvrDll);

            var tempRoot = Path.Combine(Path.GetTempPath(), "LyoMir2_GameSvr_DBSvr_MySqlPoolDrain_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempRoot);
            var databaseName = "LyoMir2_pending_drain_mysql_pool_"
                + DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture)
                + "_"
                + Guid.NewGuid().ToString("N").Substring(0, 8);
            var mysqlConnectionString = CreateTemporaryMySqlConnectionString(databaseName, pooling: true, maximumPoolSize: 1, connectionTimeoutSeconds: 2);
            var configPath = Path.Combine(tempRoot, "dbsvr.conf");
            var shutdownMarkerPath = Path.Combine(tempRoot, "stop-dbs.validation");
            var output = new StringBuilder();
            var oldConfig = M2Share.g_Config;
            var oldDataServer = M2Share.DataServer;
            var oldUserDbSection = M2Share.UserDBSection;
            Process process = null;
            var dbPort = GetFreeTcpPort();
            var gatePort = GetFreeTcpPort();
            var idPort = GetFreeTcpPort();

            try
            {
                File.WriteAllText(Path.Combine(tempRoot, "AddrTable.txt"), "127.0.0.1" + Environment.NewLine, Encoding.UTF8);
                File.WriteAllText(Path.Combine(tempRoot, "ServerInfo.txt"), string.Empty, Encoding.UTF8);
                File.WriteAllText(Path.Combine(tempRoot, "DenyChrName.txt"), string.Empty, Encoding.UTF8);
                File.WriteAllText(Path.Combine(tempRoot, "ClearMakeIndex.txt"), string.Empty, Encoding.UTF8);
                WriteDbServerMySqlConfig(configPath, dbPort, gatePort, idPort, mysqlConnectionString);

                process = StartDbServerValidationProcess(
                    dbSvrDll,
                    tempRoot,
                    configPath,
                    shutdownMarkerPath,
                    output,
                    "--db-type MySql"
                    + " --connection " + QuoteArgument(mysqlConnectionString)
                    + " --mysql-connection " + QuoteArgument(mysqlConnectionString)
                    + " --validation-sql-save-max-attempts 1"
                    + " --validation-sql-save-retry-base-delay-ms 1"
                    + " --validation-sql-save-failures-before-cooldown 1"
                    + " --validation-mysql-hold-save-connections 1");
                WaitForTcpPort("127.0.0.1", dbPort, TimeSpan.FromSeconds(20), process, output);
                WaitForOutput(process, output, "MySQL 验证连接池占用已建立: count=1", TimeSpan.FromSeconds(20), "真实 MySQL 连接池耗尽验证连接占用建立完成");
                WaitForOutput(process, output, "数据库角色服务[", TimeSpan.FromSeconds(20), "真实 MySQL 连接池耗尽 DBSvr 角色数据服务启动完成");

                M2Share.g_Config = new GameSvrConfig
                {
                    sDBAddr = "127.0.0.1",
                    nDBPort = dbPort,
                    nDBQueryID = 0
                };
                M2Share.UserDBSection = new object();
                HumDataService.ClearReceivedPacketsForValidation();
                M2Share.DataServer = new DBService();
                M2Share.DataServer.Start();
                WaitForDbServiceConnected(M2Share.DataServer, TimeSpan.FromSeconds(8));

                const string account = "codex_mysql_pool_account";
                const string charName = "codex_mysql_pool_char";
                var engine = new TFrontEngine();
                engine.AddToSaveRcdList(new TSaveRcd
                {
                    sAccount = account,
                    sChrName = charName,
                    nSessionID = 1,
                    HumanRcd = CreateHumData(account, charName)
                });

                Require(engine.PendingDbWriteCountForValidation() == 1, "真实 MySQL 连接池耗尽 drain 验证未建立 GameSvr pending 保存。");
                var drainTask = Task.Run(() => engine.StopAndWaitForPendingSaves(TimeSpan.FromSeconds(10), CancellationToken.None));
                var processTask = Task.Run(() =>
                {
                    var deadline = DateTime.UtcNow.AddSeconds(8);
                    while (!drainTask.IsCompleted && DateTime.UtcNow < deadline)
                    {
                        engine.ProcessPendingDbWritesForValidation();
                        Thread.Sleep(20);
                    }
                });

                Require(drainTask.Wait(TimeSpan.FromSeconds(12)), "真实 MySQL 连接池耗尽 GameSvr pending drain 未在超时内返回。输出: " + output);
                Require(processTask.Wait(TimeSpan.FromSeconds(1)), "真实 MySQL 连接池耗尽 GameSvr 队列处理任务未在超时内退出。");
                Require(!drainTask.Result, "真实 MySQL 连接池耗尽导致保存失败时，GameSvr 停服 drain 应明确失败。");
                Require(engine.PendingDbWriteCountForValidation() == 0, "真实 MySQL 连接池耗尽失败后 GameSvr pending 保存应归零。");
                Require(engine.FailedDbWriteCountForValidation() == 1, "真实 MySQL 连接池耗尽失败后 GameSvr 应记录明确失败。");

                M2Share.DataServer.Stop();
                File.WriteAllText(shutdownMarkerPath, "stop", Encoding.UTF8);
                Require(WaitForProcessExit(process, TimeSpan.FromSeconds(20)), "真实 MySQL 连接池耗尽 DBSvr 收到停机哨兵后未在超时内退出。输出: " + output);
                Require(process.ExitCode == 0, "真实 MySQL 连接池耗尽 DBSvr 进程退出码不为 0: " + process.ExitCode + " 输出: " + output);
                Require(GetProcessOutputSnapshot(output).Contains("DBSvr 停服 drain 汇总:", StringComparison.Ordinal), "真实 MySQL 连接池耗尽 DBSvr 停服未输出 drain 汇总。输出: " + GetProcessOutputSnapshot(output));
            }
            finally
            {
                M2Share.DataServer?.Stop();
                M2Share.g_Config = oldConfig;
                M2Share.DataServer = oldDataServer;
                M2Share.UserDBSection = oldUserDbSection;

                if (process != null)
                {
                    try
                    {
                        if (!process.HasExited)
                        {
                            File.WriteAllText(shutdownMarkerPath, "stop", Encoding.UTF8);
                            if (!WaitForProcessExit(process, TimeSpan.FromSeconds(5)))
                            {
                                process.Kill(entireProcessTree: true);
                                process.WaitForExit(5000);
                            }
                        }
                    }
                    catch
                    {
                    }

                    process.Dispose();
                }

                DropTemporaryMySqlDatabase(mysqlConnectionString, databaseName, log);
                DeleteDirectoryWithRetry(tempRoot, log);
            }
        }

        private static void ValidateRealDbServerMySqlKilledConnectionDrainFailure(Action<string> log)
        {
            log ??= _ => { };
            var dbSvrDll = ResolveDbServerDllPath();
            Require(File.Exists(dbSvrDll), "未找到 DBSvr.dll，无法执行真实 DBSvr MySQL 断线 drain 验证: " + dbSvrDll);

            var tempRoot = Path.Combine(Path.GetTempPath(), "LyoMir2_GameSvr_DBSvr_MySqlKilledDrain_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempRoot);
            var databaseName = "LyoMir2_pending_drain_mysql_killed_"
                + DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture)
                + "_"
                + Guid.NewGuid().ToString("N").Substring(0, 8);
            var mysqlConnectionString = CreateTemporaryMySqlConnectionString(databaseName);
            var configPath = Path.Combine(tempRoot, "dbsvr.conf");
            var shutdownMarkerPath = Path.Combine(tempRoot, "stop-dbs.validation");
            var readyFilePath = Path.Combine(tempRoot, "mysql-save-connection-ready.txt");
            var releaseFilePath = Path.Combine(tempRoot, "mysql-save-connection-release.txt");
            var output = new StringBuilder();
            var oldConfig = M2Share.g_Config;
            var oldDataServer = M2Share.DataServer;
            var oldUserDbSection = M2Share.UserDBSection;
            Process process = null;
            var dbPort = GetFreeTcpPort();
            var gatePort = GetFreeTcpPort();
            var idPort = GetFreeTcpPort();

            try
            {
                File.WriteAllText(Path.Combine(tempRoot, "AddrTable.txt"), "127.0.0.1" + Environment.NewLine, Encoding.UTF8);
                File.WriteAllText(Path.Combine(tempRoot, "ServerInfo.txt"), string.Empty, Encoding.UTF8);
                File.WriteAllText(Path.Combine(tempRoot, "DenyChrName.txt"), string.Empty, Encoding.UTF8);
                File.WriteAllText(Path.Combine(tempRoot, "ClearMakeIndex.txt"), string.Empty, Encoding.UTF8);
                WriteDbServerMySqlConfig(configPath, dbPort, gatePort, idPort, mysqlConnectionString);

                process = StartDbServerValidationProcess(
                    dbSvrDll,
                    tempRoot,
                    configPath,
                    shutdownMarkerPath,
                    output,
                    "--db-type MySql"
                    + " --connection " + QuoteArgument(mysqlConnectionString)
                    + " --mysql-connection " + QuoteArgument(mysqlConnectionString)
                    + " --validation-sql-save-max-attempts 1"
                    + " --validation-sql-save-retry-base-delay-ms 1"
                    + " --validation-sql-save-failures-before-cooldown 1"
                    + " --validation-mysql-save-connection-ready-file " + QuoteArgument(readyFilePath)
                    + " --validation-mysql-save-connection-release-file " + QuoteArgument(releaseFilePath));
                WaitForTcpPort("127.0.0.1", dbPort, TimeSpan.FromSeconds(20), process, output);
                WaitForOutput(process, output, "数据库角色服务[", TimeSpan.FromSeconds(20), "真实 MySQL 断线 DBSvr 角色数据服务启动完成");

                M2Share.g_Config = new GameSvrConfig
                {
                    sDBAddr = "127.0.0.1",
                    nDBPort = dbPort,
                    nDBQueryID = 0
                };
                M2Share.UserDBSection = new object();
                HumDataService.ClearReceivedPacketsForValidation();
                M2Share.DataServer = new DBService();
                M2Share.DataServer.Start();
                WaitForDbServiceConnected(M2Share.DataServer, TimeSpan.FromSeconds(8));

                const string account = "codex_mysql_killed_account";
                const string charName = "codex_mysql_killed_char";
                var engine = new TFrontEngine();
                engine.AddToSaveRcdList(new TSaveRcd
                {
                    sAccount = account,
                    sChrName = charName,
                    nSessionID = 1,
                    HumanRcd = CreateHumData(account, charName)
                });

                Require(engine.PendingDbWriteCountForValidation() == 1, "真实 MySQL 断线 drain 验证未建立 GameSvr pending 保存。");
                var drainTask = Task.Run(() => engine.StopAndWaitForPendingSaves(TimeSpan.FromSeconds(12), CancellationToken.None));
                var processTask = Task.Run(() =>
                {
                    var deadline = DateTime.UtcNow.AddSeconds(10);
                    while (!drainTask.IsCompleted && DateTime.UtcNow < deadline)
                    {
                        engine.ProcessPendingDbWritesForValidation();
                        Thread.Sleep(20);
                    }
                });

                var connectionId = WaitForMySqlSaveConnectionReady(readyFilePath, process, output, TimeSpan.FromSeconds(12));
                KillMySqlConnection(mysqlConnectionString, connectionId);
                File.WriteAllText(releaseFilePath, "release", Encoding.UTF8);

                Require(drainTask.Wait(TimeSpan.FromSeconds(14)), "真实 MySQL 断线 GameSvr pending drain 未在超时内返回。输出: " + output);
                Require(processTask.Wait(TimeSpan.FromSeconds(1)), "真实 MySQL 断线 GameSvr 队列处理任务未在超时内退出。");
                Require(!drainTask.Result, "真实 MySQL 保存连接断线时，GameSvr 停服 drain 应明确失败。");
                Require(engine.PendingDbWriteCountForValidation() == 0, "真实 MySQL 断线失败后 GameSvr pending 保存应归零。");
                Require(engine.FailedDbWriteCountForValidation() == 1, "真实 MySQL 断线失败后 GameSvr 应记录明确失败。");

                M2Share.DataServer.Stop();
                File.WriteAllText(shutdownMarkerPath, "stop", Encoding.UTF8);
                Require(WaitForProcessExit(process, TimeSpan.FromSeconds(20)), "真实 MySQL 断线 DBSvr 收到停机哨兵后未在超时内退出。输出: " + output);
                Require(process.ExitCode == 0, "真实 MySQL 断线 DBSvr 进程退出码不为 0: " + process.ExitCode + " 输出: " + output);
                Require(GetProcessOutputSnapshot(output).Contains("DBSvr 停服 drain 汇总:", StringComparison.Ordinal), "真实 MySQL 断线 DBSvr 停服未输出 drain 汇总。输出: " + GetProcessOutputSnapshot(output));
            }
            finally
            {
                try
                {
                    if (!File.Exists(releaseFilePath))
                    {
                        File.WriteAllText(releaseFilePath, "release", Encoding.UTF8);
                    }
                }
                catch
                {
                }

                M2Share.DataServer?.Stop();
                M2Share.g_Config = oldConfig;
                M2Share.DataServer = oldDataServer;
                M2Share.UserDBSection = oldUserDbSection;

                if (process != null)
                {
                    try
                    {
                        if (!process.HasExited)
                        {
                            File.WriteAllText(shutdownMarkerPath, "stop", Encoding.UTF8);
                            if (!WaitForProcessExit(process, TimeSpan.FromSeconds(5)))
                            {
                                process.Kill(entireProcessTree: true);
                                process.WaitForExit(5000);
                            }
                        }
                    }
                    catch
                    {
                    }

                    process.Dispose();
                }

                DropTemporaryMySqlDatabase(mysqlConnectionString, databaseName, log);
                DeleteDirectoryWithRetry(tempRoot, log);
            }
        }

        private static void ValidateThreeServiceConcurrentShutdownDrain(Action<string> log)
        {
            log ??= _ => { };
            var gameSvrDll = ResolveGameServerDllPath();
            var dbSvrDll = ResolveDbServerDllPath();
            var loginSvrDll = ResolveLoginServerDllPath();
            Require(File.Exists(gameSvrDll), "未找到 GameSvr.dll，无法执行三服务停服验证: " + gameSvrDll);
            Require(File.Exists(dbSvrDll), "未找到 DBSvr.dll，无法执行三服务停服验证: " + dbSvrDll);
            Require(File.Exists(loginSvrDll), "未找到 LoginSvr.dll，无法执行三服务停服验证: " + loginSvrDll);

            var tempRoot = Path.Combine(Path.GetTempPath(), "LyoMir2_ThreeService_Drain_" + Guid.NewGuid().ToString("N"));
            var dbRoot = Path.Combine(tempRoot, "DBServer");
            var loginRoot = Path.Combine(tempRoot, "LoginSrv");
            var gameRoot = AppContext.BaseDirectory;
            Directory.CreateDirectory(dbRoot);
            Directory.CreateDirectory(loginRoot);

            var sqlitePath = Path.Combine(tempRoot, "Mir2ThreeServiceDrain.db");
            var loginSqlitePath = Path.Combine(tempRoot, "LoginThreeServiceDrain.db");
            var dbConfigPath = Path.Combine(dbRoot, "dbsvr.conf");
            var loginConfigPath = Path.Combine(loginRoot, "Logsrv.conf");
            var dbStopMarker = Path.Combine(tempRoot, "stop-dbs.validation");
            var loginStopMarker = Path.Combine(tempRoot, "stop-login.validation");
            var gameStopMarker = Path.Combine(tempRoot, "stop-game.validation");
            var dbOutput = new StringBuilder();
            var loginOutput = new StringBuilder();
            var gameOutput = new StringBuilder();
            Process dbProcess = null;
            Process loginProcess = null;
            Process gameProcess = null;

            var dbRolePort = GetFreeTcpPort();
            var dbGatePort = GetFreeTcpPort();
            var idPort = GetFreeTcpPort();
            var loginGatePort = GetFreeTcpPort();
            var loginMonPort = GetFreeTcpPort();
            var gameGatePort = GetFreeTcpPort();
            var gameMsgPort = GetFreeTcpPort();

            try
            {
                WriteLoginServerValidationFiles(loginRoot, loginConfigPath, idPort, loginGatePort, loginMonPort, loginSqlitePath);
                WriteDbServerValidationFiles(dbRoot, dbConfigPath, dbRolePort, dbGatePort, idPort, sqlitePath);
                CreateLoginAccountSchema(loginSqlitePath);

                loginProcess = StartValidationProcess(
                    "LoginSvr",
                    loginSvrDll,
                    loginRoot,
                    "--config " + QuoteArgument(loginConfigPath)
                    + " --stop-when-file-exists " + QuoteArgument(loginStopMarker),
                    loginOutput);
                WaitForTcpPort("127.0.0.1", idPort, TimeSpan.FromSeconds(10), loginProcess, loginOutput, "LoginSvr ID 服务端口");

                dbProcess = StartValidationProcess(
                    "DBSvr",
                    dbSvrDll,
                    dbRoot,
                    "--config " + QuoteArgument(dbConfigPath)
                    + " --stop-when-file-exists " + QuoteArgument(dbStopMarker),
                    dbOutput);
                WaitForTcpPort("127.0.0.1", dbRolePort, TimeSpan.FromSeconds(10), dbProcess, dbOutput, "DBSvr 角色数据端口");
                WaitForTcpPort("127.0.0.1", dbGatePort, TimeSpan.FromSeconds(10), dbProcess, dbOutput, "DBSvr 网关消息端口");

                gameProcess = StartValidationProcess(
                    "GameSvr",
                    gameSvrDll,
                    gameRoot,
                    "--db-type Sqlite"
                    + " --sqlite-connection " + QuoteArgument("Data Source=" + sqlitePath)
                    + " --connection " + QuoteArgument("Data Source=" + sqlitePath)
                    + " --dbserver-db-type Sqlite"
                    + " --db-address 127.0.0.1"
                    + " --db-port " + dbRolePort
                    + " --ids-address 127.0.0.1"
                    + " --ids-port " + idPort
                    + " --gate-address 127.0.0.1"
                    + " --gate-port " + gameGatePort
                    + " --msgserver-address 127.0.0.1"
                    + " --msgserver-port " + gameMsgPort
                    + " --stop-when-file-exists " + QuoteArgument(gameStopMarker),
                    gameOutput);

                WaitForOutput(gameProcess, gameOutput, "游戏网关[", TimeSpan.FromSeconds(60), "GameSvr 启动并进入可停服状态");
                WaitForOutput(gameProcess, gameOutput, "登录服务器[127.0.0.1:" + idPort + "]连接成功", TimeSpan.FromSeconds(10), "GameSvr 连接 LoginSvr");
                WaitForOutput(gameProcess, gameOutput, "数据库服务器[127.0.0.1:" + dbRolePort + "]连接成功", TimeSpan.FromSeconds(10), "GameSvr 连接 DBSvr");
                WaitForOutput(dbProcess, dbOutput, "账号登陆服务器[127.0.0.1:" + idPort + "]链接成功", TimeSpan.FromSeconds(10), "DBSvr 连接 LoginSvr");

                File.WriteAllText(gameStopMarker, "stop", Encoding.UTF8);
                File.WriteAllText(dbStopMarker, "stop", Encoding.UTF8);
                File.WriteAllText(loginStopMarker, "stop", Encoding.UTF8);

                Require(WaitForProcessExit(gameProcess, TimeSpan.FromSeconds(45)), "GameSvr 收到停机哨兵后未退出。输出: " + gameOutput);
                Require(WaitForProcessExit(dbProcess, TimeSpan.FromSeconds(45)), "DBSvr 收到停机哨兵后未退出。输出: " + dbOutput);
                Require(WaitForProcessExit(loginProcess, TimeSpan.FromSeconds(45)), "LoginSvr 收到停机哨兵后未退出。输出: " + loginOutput);

                Require(gameProcess.ExitCode == 0, "GameSvr 进程退出码不为 0: " + gameProcess.ExitCode + " 输出: " + gameOutput);
                Require(dbProcess.ExitCode == 0, "DBSvr 进程退出码不为 0: " + dbProcess.ExitCode + " 输出: " + dbOutput);
                Require(loginProcess.ExitCode == 0, "LoginSvr 进程退出码不为 0: " + loginProcess.ExitCode + " 输出: " + loginOutput);
                Require(GetProcessOutputSnapshot(gameOutput).Contains("GameSvr 停服 drain 汇总: success=True", StringComparison.Ordinal), "GameSvr 未输出成功 drain 汇总。输出: " + GetProcessOutputSnapshot(gameOutput));
                Require(GetProcessOutputSnapshot(dbOutput).Contains("DBSvr 停服 drain 汇总: success=True", StringComparison.Ordinal), "DBSvr 未输出成功 drain 汇总。输出: " + GetProcessOutputSnapshot(dbOutput));
                Require(GetProcessOutputSnapshot(loginOutput).Contains("LoginSvr 停服 drain 汇总: success=True", StringComparison.Ordinal), "LoginSvr 未输出成功 drain 汇总。输出: " + GetProcessOutputSnapshot(loginOutput));
            }
            finally
            {
                KillProcessIfRunning(gameProcess);
                KillProcessIfRunning(dbProcess);
                KillProcessIfRunning(loginProcess);
                gameProcess?.Dispose();
                dbProcess?.Dispose();
                loginProcess?.Dispose();
                DeleteDirectoryWithRetry(tempRoot, log);
            }
        }

        private static void ValidateThreeServiceConcurrentShutdownWithLockedDatabaseDrain(Action<string> log)
        {
            log ??= _ => { };
            var gameSvrDll = ResolveGameServerDllPath();
            var dbSvrDll = ResolveDbServerDllPath();
            var loginSvrDll = ResolveLoginServerDllPath();
            Require(File.Exists(gameSvrDll), "未找到 GameSvr.dll，无法执行三服务锁库停服验证: " + gameSvrDll);
            Require(File.Exists(dbSvrDll), "未找到 DBSvr.dll，无法执行三服务锁库停服验证: " + dbSvrDll);
            Require(File.Exists(loginSvrDll), "未找到 LoginSvr.dll，无法执行三服务锁库停服验证: " + loginSvrDll);

            var tempRoot = Path.Combine(Path.GetTempPath(), "LyoMir2_ThreeService_LockedDrain_" + Guid.NewGuid().ToString("N"));
            var dbRoot = Path.Combine(tempRoot, "DBServer");
            var loginRoot = Path.Combine(tempRoot, "LoginSrv");
            var gameRoot = AppContext.BaseDirectory;
            Directory.CreateDirectory(dbRoot);
            Directory.CreateDirectory(loginRoot);

            var sqlitePath = Path.Combine(tempRoot, "Mir2ThreeServiceLockedDrain.db");
            var loginSqlitePath = Path.Combine(tempRoot, "LoginThreeServiceLockedDrain.db");
            var dbConfigPath = Path.Combine(dbRoot, "dbsvr.conf");
            var loginConfigPath = Path.Combine(loginRoot, "Logsrv.conf");
            var dbStopMarker = Path.Combine(tempRoot, "stop-dbs.locked.validation");
            var loginStopMarker = Path.Combine(tempRoot, "stop-login.locked.validation");
            var gameStopMarker = Path.Combine(tempRoot, "stop-game.locked.validation");
            var pendingReadyFile = Path.Combine(tempRoot, "game-pending-ready.txt");
            var pendingTriggerFile = Path.Combine(tempRoot, "game-pending-trigger.txt");
            var dbSaveBeginReadyFile = Path.Combine(tempRoot, "db-save-begin-ready.txt");
            var dbSaveBeginReleaseFile = Path.Combine(tempRoot, "db-save-begin-release.txt");
            var dbOutput = new StringBuilder();
            var loginOutput = new StringBuilder();
            var gameOutput = new StringBuilder();
            Process dbProcess = null;
            Process loginProcess = null;
            Process gameProcess = null;
            SqliteConnection lockConnection = null;
            SqliteTransaction lockTransaction = null;

            var dbRolePort = GetFreeTcpPort();
            var dbGatePort = GetFreeTcpPort();
            var idPort = GetFreeTcpPort();
            var loginGatePort = GetFreeTcpPort();
            var loginMonPort = GetFreeTcpPort();
            var gameGatePort = GetFreeTcpPort();
            var gameMsgPort = GetFreeTcpPort();

            try
            {
                WriteLoginServerValidationFiles(loginRoot, loginConfigPath, idPort, loginGatePort, loginMonPort, loginSqlitePath);
                WriteDbServerValidationFiles(dbRoot, dbConfigPath, dbRolePort, dbGatePort, idPort, sqlitePath);
                CreateLoginAccountSchema(loginSqlitePath);
                PrepareSqliteDatabaseForLock(sqlitePath);

                loginProcess = StartValidationProcess(
                    "LoginSvr",
                    loginSvrDll,
                    loginRoot,
                    "--config " + QuoteArgument(loginConfigPath)
                    + " --stop-when-file-exists " + QuoteArgument(loginStopMarker),
                    loginOutput);
                WaitForTcpPort("127.0.0.1", idPort, TimeSpan.FromSeconds(10), loginProcess, loginOutput, "LoginSvr ID 服务端口");

                dbProcess = StartValidationProcess(
                    "DBSvr",
                    dbSvrDll,
                    dbRoot,
                    "--config " + QuoteArgument(dbConfigPath)
                    + " --validation-sql-save-max-attempts 1"
                    + " --validation-sql-save-retry-base-delay-ms 1"
                    + " --validation-sqlite-busy-timeout-ms 1"
                    + " --validation-save-begin-ready-file " + QuoteArgument(dbSaveBeginReadyFile)
                    + " --validation-save-begin-release-file " + QuoteArgument(dbSaveBeginReleaseFile)
                    + " --stop-when-file-exists " + QuoteArgument(dbStopMarker),
                    dbOutput);
                WaitForTcpPort("127.0.0.1", dbRolePort, TimeSpan.FromSeconds(10), dbProcess, dbOutput, "DBSvr 角色数据端口");
                WaitForTcpPort("127.0.0.1", dbGatePort, TimeSpan.FromSeconds(10), dbProcess, dbOutput, "DBSvr 网关消息端口");

                gameProcess = StartValidationProcess(
                    "GameSvr",
                    gameSvrDll,
                    gameRoot,
                    "--db-type Sqlite"
                    + " --sqlite-connection " + QuoteArgument("Data Source=" + sqlitePath)
                    + " --connection " + QuoteArgument("Data Source=" + sqlitePath)
                    + " --dbserver-db-type Sqlite"
                    + " --db-address 127.0.0.1"
                    + " --db-port " + dbRolePort
                    + " --ids-address 127.0.0.1"
                    + " --ids-port " + idPort
                    + " --gate-address 127.0.0.1"
                    + " --gate-port " + gameGatePort
                    + " --msgserver-address 127.0.0.1"
                    + " --msgserver-port " + gameMsgPort
                    + " --validation-pending-save-account codex_three_service_locked_account"
                    + " --validation-pending-save-char codex_three_service_locked_char"
                    + " --validation-pending-save-session-id 1"
                    + " --validation-pending-save-level 43"
                    + " --validation-pending-save-gold 54321"
                    + " --validation-pending-save-trigger-file " + QuoteArgument(pendingTriggerFile)
                    + " --validation-pending-save-ready-file " + QuoteArgument(pendingReadyFile)
                    + " --stop-when-file-exists " + QuoteArgument(gameStopMarker),
                    gameOutput);

                WaitForTcpPort("127.0.0.1", gameGatePort, TimeSpan.FromSeconds(10), gameProcess, gameOutput, "GameSvr 游戏网关端口");
                WaitForOutput(gameProcess, gameOutput, "数据库服务器[127.0.0.1:" + dbRolePort + "]连接成功", TimeSpan.FromSeconds(10), "GameSvr 连接 DBSvr");
                WaitForOutput(dbProcess, dbOutput, "账号登陆服务器[127.0.0.1:" + idPort + "]链接成功", TimeSpan.FromSeconds(10), "DBSvr 连接 LoginSvr");
                HoldSqliteWriteLock(sqlitePath, out lockConnection, out lockTransaction);
                File.WriteAllText(pendingTriggerFile, "queue", Encoding.UTF8);
                WaitForOutput(gameProcess, gameOutput, "验证 pending 角色保存已排队", TimeSpan.FromSeconds(20), "GameSvr pending 保存排队完成");
                WaitForFileExists(dbSaveBeginReadyFile, dbProcess, dbOutput, TimeSpan.FromSeconds(20), "DBSvr 保存进入核心路径");

                File.WriteAllText(gameStopMarker, "stop", Encoding.UTF8);
                File.WriteAllText(dbStopMarker, "stop", Encoding.UTF8);
                File.WriteAllText(loginStopMarker, "stop", Encoding.UTF8);
                File.WriteAllText(dbSaveBeginReleaseFile, "release", Encoding.UTF8);

                Require(WaitForProcessExit(gameProcess, TimeSpan.FromSeconds(45)), "GameSvr 收到停机哨兵后未退出。输出: " + gameOutput);
                Require(WaitForProcessExit(dbProcess, TimeSpan.FromSeconds(45)), "DBSvr 收到停机哨兵后未退出。输出: " + dbOutput);
                Require(WaitForProcessExit(loginProcess, TimeSpan.FromSeconds(45)), "LoginSvr 收到停机哨兵后未退出。输出: " + loginOutput);

                Require(gameProcess.ExitCode == 0, "GameSvr 进程退出码不为 0: " + gameProcess.ExitCode + " 输出: " + gameOutput);
                Require(dbProcess.ExitCode == 0, "DBSvr 进程退出码不为 0: " + dbProcess.ExitCode + " 输出: " + dbOutput);
                Require(loginProcess.ExitCode == 0, "LoginSvr 进程退出码不为 0: " + loginProcess.ExitCode + " 输出: " + loginOutput);
                Require(GetProcessOutputSnapshot(gameOutput).Contains("GameSvr 停服 drain 汇总: success=False", StringComparison.Ordinal), "GameSvr 未输出锁库失败 drain 汇总。输出: " + GetProcessOutputSnapshot(gameOutput));
                Require(GetProcessOutputSnapshot(gameOutput).Contains("GameSvr 停服 drain 失败: 角色保存与金币变更", StringComparison.Ordinal), "GameSvr 锁库失败 drain 汇总缺少角色保存失败步骤。输出: " + GetProcessOutputSnapshot(gameOutput));
                Require(GetProcessOutputSnapshot(dbOutput).Contains("DBSvr 停服 drain 汇总: success=False", StringComparison.Ordinal), "DBSvr 未输出锁库失败 drain 汇总。输出: " + GetProcessOutputSnapshot(dbOutput));
                Require(GetProcessOutputSnapshot(dbOutput).Contains("角色数据保存", StringComparison.Ordinal), "DBSvr 锁库失败 drain 汇总缺少角色数据保存步骤。输出: " + GetProcessOutputSnapshot(dbOutput));
                Require(GetProcessOutputSnapshot(loginOutput).Contains("LoginSvr 停服 drain 汇总: success=True", StringComparison.Ordinal), "LoginSvr 未输出成功 drain 汇总。输出: " + GetProcessOutputSnapshot(loginOutput));
            }
            finally
            {
                ReleaseSqliteWriteLock(ref lockConnection, ref lockTransaction);
                KillProcessIfRunning(gameProcess);
                KillProcessIfRunning(dbProcess);
                KillProcessIfRunning(loginProcess);
                gameProcess?.Dispose();
                dbProcess?.Dispose();
                loginProcess?.Dispose();
                DeleteDirectoryWithRetry(tempRoot, log);
            }
        }

        private static void ValidateThreeServiceConcurrentShutdownWithMySqlPoolExhaustionDrain(Action<string> log)
        {
            log ??= _ => { };
            var gameSvrDll = ResolveGameServerDllPath();
            var dbSvrDll = ResolveDbServerDllPath();
            var loginSvrDll = ResolveLoginServerDllPath();
            Require(File.Exists(gameSvrDll), "未找到 GameSvr.dll，无法执行三服务 MySQL 连接池耗尽停服验证: " + gameSvrDll);
            Require(File.Exists(dbSvrDll), "未找到 DBSvr.dll，无法执行三服务 MySQL 连接池耗尽停服验证: " + dbSvrDll);
            Require(File.Exists(loginSvrDll), "未找到 LoginSvr.dll，无法执行三服务 MySQL 连接池耗尽停服验证: " + loginSvrDll);

            var tempRoot = Path.Combine(Path.GetTempPath(), "LyoMir2_ThreeService_MySqlPoolDrain_" + Guid.NewGuid().ToString("N"));
            var dbRoot = Path.Combine(tempRoot, "DBServer");
            var loginRoot = Path.Combine(tempRoot, "LoginSrv");
            var gameRoot = AppContext.BaseDirectory;
            Directory.CreateDirectory(dbRoot);
            Directory.CreateDirectory(loginRoot);

            var databaseName = "LyoMir2_three_service_mysql_pool_"
                + DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture)
                + "_"
                + Guid.NewGuid().ToString("N").Substring(0, 8);
            var mysqlConnectionString = CreateTemporaryMySqlConnectionString(databaseName, pooling: true, maximumPoolSize: 1, connectionTimeoutSeconds: 2);
            var loginSqlitePath = Path.Combine(tempRoot, "LoginThreeServiceMySqlPoolDrain.db");
            var dbConfigPath = Path.Combine(dbRoot, "dbsvr.conf");
            var loginConfigPath = Path.Combine(loginRoot, "Logsrv.conf");
            var dbStopMarker = Path.Combine(tempRoot, "stop-dbs.mysql-pool.validation");
            var loginStopMarker = Path.Combine(tempRoot, "stop-login.mysql-pool.validation");
            var gameStopMarker = Path.Combine(tempRoot, "stop-game.mysql-pool.validation");
            var pendingReadyFile = Path.Combine(tempRoot, "game-pending-ready.txt");
            var pendingTriggerFile = Path.Combine(tempRoot, "game-pending-trigger.txt");
            var dbSaveBeginReadyFile = Path.Combine(tempRoot, "db-save-begin-ready.txt");
            var dbSaveBeginReleaseFile = Path.Combine(tempRoot, "db-save-begin-release.txt");
            var dbOutput = new StringBuilder();
            var loginOutput = new StringBuilder();
            var gameOutput = new StringBuilder();
            Process dbProcess = null;
            Process loginProcess = null;
            Process gameProcess = null;

            var dbRolePort = GetFreeTcpPort();
            var dbGatePort = GetFreeTcpPort();
            var idPort = GetFreeTcpPort();
            var loginGatePort = GetFreeTcpPort();
            var loginMonPort = GetFreeTcpPort();
            var gameGatePort = GetFreeTcpPort();
            var gameMsgPort = GetFreeTcpPort();

            try
            {
                WriteLoginServerValidationFiles(loginRoot, loginConfigPath, idPort, loginGatePort, loginMonPort, loginSqlitePath);
                WriteDbServerMySqlValidationFiles(dbRoot, dbConfigPath, dbRolePort, dbGatePort, idPort, mysqlConnectionString);
                CreateLoginAccountSchema(loginSqlitePath);

                loginProcess = StartValidationProcess(
                    "LoginSvr",
                    loginSvrDll,
                    loginRoot,
                    "--config " + QuoteArgument(loginConfigPath)
                    + " --stop-when-file-exists " + QuoteArgument(loginStopMarker),
                    loginOutput);
                WaitForTcpPort("127.0.0.1", idPort, TimeSpan.FromSeconds(10), loginProcess, loginOutput, "LoginSvr ID 服务端口");

                dbProcess = StartValidationProcess(
                    "DBSvr",
                    dbSvrDll,
                    dbRoot,
                    "--config " + QuoteArgument(dbConfigPath)
                    + " --db-type MySql"
                    + " --connection " + QuoteArgument(mysqlConnectionString)
                    + " --mysql-connection " + QuoteArgument(mysqlConnectionString)
                    + " --validation-sql-save-max-attempts 1"
                    + " --validation-sql-save-retry-base-delay-ms 1"
                    + " --validation-sql-save-failures-before-cooldown 1"
                    + " --validation-mysql-hold-save-connections 1"
                    + " --validation-save-begin-ready-file " + QuoteArgument(dbSaveBeginReadyFile)
                    + " --validation-save-begin-release-file " + QuoteArgument(dbSaveBeginReleaseFile)
                    + " --stop-when-file-exists " + QuoteArgument(dbStopMarker),
                    dbOutput);
                WaitForTcpPort("127.0.0.1", dbRolePort, TimeSpan.FromSeconds(20), dbProcess, dbOutput, "DBSvr MySQL 连接池耗尽角色数据端口");
                WaitForTcpPort("127.0.0.1", dbGatePort, TimeSpan.FromSeconds(20), dbProcess, dbOutput, "DBSvr MySQL 连接池耗尽网关消息端口");
                WaitForOutput(dbProcess, dbOutput, "MySQL 验证连接池占用已建立: count=1", TimeSpan.FromSeconds(20), "DBSvr MySQL 连接池耗尽验证连接占用建立完成");

                gameProcess = StartValidationProcess(
                    "GameSvr",
                    gameSvrDll,
                    gameRoot,
                    "--db-type MySql"
                    + " --connection " + QuoteArgument(mysqlConnectionString)
                    + " --mysql-connection " + QuoteArgument(mysqlConnectionString)
                    + " --dbserver-db-type MySql"
                    + " --db-address 127.0.0.1"
                    + " --db-port " + dbRolePort
                    + " --ids-address 127.0.0.1"
                    + " --ids-port " + idPort
                    + " --gate-address 127.0.0.1"
                    + " --gate-port " + gameGatePort
                    + " --msgserver-address 127.0.0.1"
                    + " --msgserver-port " + gameMsgPort
                    + " --validation-pending-save-account codex_three_service_mysql_pool_account"
                    + " --validation-pending-save-char codex_three_service_mysql_pool_char"
                    + " --validation-pending-save-session-id 1"
                    + " --validation-pending-save-level 44"
                    + " --validation-pending-save-gold 64001"
                    + " --validation-pending-save-trigger-file " + QuoteArgument(pendingTriggerFile)
                    + " --validation-pending-save-ready-file " + QuoteArgument(pendingReadyFile)
                    + " --stop-when-file-exists " + QuoteArgument(gameStopMarker),
                    gameOutput);

                WaitForOutput(gameProcess, gameOutput, "游戏网关[", TimeSpan.FromSeconds(60), "GameSvr MySQL 连接池耗尽场景启动并进入可停服状态");
                WaitForOutput(gameProcess, gameOutput, "数据库服务器[127.0.0.1:" + dbRolePort + "]连接成功", TimeSpan.FromSeconds(10), "GameSvr 连接 MySQL DBSvr");
                WaitForOutput(dbProcess, dbOutput, "账号登陆服务器[127.0.0.1:" + idPort + "]链接成功", TimeSpan.FromSeconds(10), "MySQL DBSvr 连接 LoginSvr");
                File.WriteAllText(pendingTriggerFile, "queue", Encoding.UTF8);
                WaitForOutput(gameProcess, gameOutput, "验证 pending 角色保存已排队", TimeSpan.FromSeconds(20), "GameSvr MySQL 连接池耗尽 pending 保存排队完成");
                WaitForFileExists(dbSaveBeginReadyFile, dbProcess, dbOutput, TimeSpan.FromSeconds(20), "DBSvr MySQL 连接池耗尽保存进入核心路径");

                File.WriteAllText(gameStopMarker, "stop", Encoding.UTF8);
                File.WriteAllText(dbStopMarker, "stop", Encoding.UTF8);
                File.WriteAllText(loginStopMarker, "stop", Encoding.UTF8);
                File.WriteAllText(dbSaveBeginReleaseFile, "release", Encoding.UTF8);

                Require(WaitForProcessExit(gameProcess, TimeSpan.FromSeconds(45)), "GameSvr MySQL 连接池耗尽收到停机哨兵后未退出。输出: " + gameOutput);
                Require(WaitForProcessExit(dbProcess, TimeSpan.FromSeconds(45)), "DBSvr MySQL 连接池耗尽收到停机哨兵后未退出。输出: " + dbOutput);
                Require(WaitForProcessExit(loginProcess, TimeSpan.FromSeconds(45)), "LoginSvr MySQL 连接池耗尽收到停机哨兵后未退出。输出: " + loginOutput);

                Require(gameProcess.ExitCode == 0, "GameSvr MySQL 连接池耗尽进程退出码不为 0: " + gameProcess.ExitCode + " 输出: " + gameOutput);
                Require(dbProcess.ExitCode == 0, "DBSvr MySQL 连接池耗尽进程退出码不为 0: " + dbProcess.ExitCode + " 输出: " + dbOutput);
                Require(loginProcess.ExitCode == 0, "LoginSvr MySQL 连接池耗尽进程退出码不为 0: " + loginProcess.ExitCode + " 输出: " + loginOutput);
                Require(GetProcessOutputSnapshot(gameOutput).Contains("GameSvr 停服 drain 汇总: success=False", StringComparison.Ordinal), "GameSvr 未输出 MySQL 连接池耗尽失败 drain 汇总。输出: " + GetProcessOutputSnapshot(gameOutput));
                Require(GetProcessOutputSnapshot(gameOutput).Contains("GameSvr 停服 drain 失败: 角色保存与金币变更", StringComparison.Ordinal), "GameSvr MySQL 连接池耗尽 drain 汇总缺少角色保存失败步骤。输出: " + GetProcessOutputSnapshot(gameOutput));
                Require(GetProcessOutputSnapshot(dbOutput).Contains("DBSvr 停服 drain 汇总: success=False", StringComparison.Ordinal), "DBSvr 未输出 MySQL 连接池耗尽失败 drain 汇总。输出: " + GetProcessOutputSnapshot(dbOutput));
                Require(GetProcessOutputSnapshot(dbOutput).Contains("角色数据保存", StringComparison.Ordinal), "DBSvr MySQL 连接池耗尽 drain 汇总缺少角色数据保存步骤。输出: " + GetProcessOutputSnapshot(dbOutput));
                Require(GetProcessOutputSnapshot(loginOutput).Contains("LoginSvr 停服 drain 汇总: success=True", StringComparison.Ordinal), "LoginSvr 未输出 MySQL 连接池耗尽成功 drain 汇总。输出: " + GetProcessOutputSnapshot(loginOutput));
            }
            finally
            {
                WriteReleaseFileIfMissing(dbSaveBeginReleaseFile);
                KillProcessIfRunning(gameProcess);
                KillProcessIfRunning(dbProcess);
                KillProcessIfRunning(loginProcess);
                gameProcess?.Dispose();
                dbProcess?.Dispose();
                loginProcess?.Dispose();
                DropTemporaryMySqlDatabase(mysqlConnectionString, databaseName, log);
                DeleteDirectoryWithRetry(tempRoot, log);
            }
        }

        private static void ValidateThreeServiceConcurrentShutdownWithMySqlKilledConnectionDrain(Action<string> log)
        {
            log ??= _ => { };
            var gameSvrDll = ResolveGameServerDllPath();
            var dbSvrDll = ResolveDbServerDllPath();
            var loginSvrDll = ResolveLoginServerDllPath();
            Require(File.Exists(gameSvrDll), "未找到 GameSvr.dll，无法执行三服务 MySQL 断线停服验证: " + gameSvrDll);
            Require(File.Exists(dbSvrDll), "未找到 DBSvr.dll，无法执行三服务 MySQL 断线停服验证: " + dbSvrDll);
            Require(File.Exists(loginSvrDll), "未找到 LoginSvr.dll，无法执行三服务 MySQL 断线停服验证: " + loginSvrDll);

            var tempRoot = Path.Combine(Path.GetTempPath(), "LyoMir2_ThreeService_MySqlKilledDrain_" + Guid.NewGuid().ToString("N"));
            var dbRoot = Path.Combine(tempRoot, "DBServer");
            var loginRoot = Path.Combine(tempRoot, "LoginSrv");
            var gameRoot = AppContext.BaseDirectory;
            Directory.CreateDirectory(dbRoot);
            Directory.CreateDirectory(loginRoot);

            var databaseName = "LyoMir2_three_service_mysql_killed_"
                + DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture)
                + "_"
                + Guid.NewGuid().ToString("N").Substring(0, 8);
            var mysqlConnectionString = CreateTemporaryMySqlConnectionString(databaseName);
            var loginSqlitePath = Path.Combine(tempRoot, "LoginThreeServiceMySqlKilledDrain.db");
            var dbConfigPath = Path.Combine(dbRoot, "dbsvr.conf");
            var loginConfigPath = Path.Combine(loginRoot, "Logsrv.conf");
            var dbStopMarker = Path.Combine(tempRoot, "stop-dbs.mysql-killed.validation");
            var loginStopMarker = Path.Combine(tempRoot, "stop-login.mysql-killed.validation");
            var gameStopMarker = Path.Combine(tempRoot, "stop-game.mysql-killed.validation");
            var pendingReadyFile = Path.Combine(tempRoot, "game-pending-ready.txt");
            var pendingTriggerFile = Path.Combine(tempRoot, "game-pending-trigger.txt");
            var dbSaveBeginReadyFile = Path.Combine(tempRoot, "db-save-begin-ready.txt");
            var dbSaveBeginReleaseFile = Path.Combine(tempRoot, "db-save-begin-release.txt");
            var mysqlReadyFile = Path.Combine(tempRoot, "mysql-save-connection-ready.txt");
            var mysqlReleaseFile = Path.Combine(tempRoot, "mysql-save-connection-release.txt");
            var dbOutput = new StringBuilder();
            var loginOutput = new StringBuilder();
            var gameOutput = new StringBuilder();
            Process dbProcess = null;
            Process loginProcess = null;
            Process gameProcess = null;

            var dbRolePort = GetFreeTcpPort();
            var dbGatePort = GetFreeTcpPort();
            var idPort = GetFreeTcpPort();
            var loginGatePort = GetFreeTcpPort();
            var loginMonPort = GetFreeTcpPort();
            var gameGatePort = GetFreeTcpPort();
            var gameMsgPort = GetFreeTcpPort();

            try
            {
                WriteLoginServerValidationFiles(loginRoot, loginConfigPath, idPort, loginGatePort, loginMonPort, loginSqlitePath);
                WriteDbServerMySqlValidationFiles(dbRoot, dbConfigPath, dbRolePort, dbGatePort, idPort, mysqlConnectionString);
                CreateLoginAccountSchema(loginSqlitePath);

                loginProcess = StartValidationProcess(
                    "LoginSvr",
                    loginSvrDll,
                    loginRoot,
                    "--config " + QuoteArgument(loginConfigPath)
                    + " --stop-when-file-exists " + QuoteArgument(loginStopMarker),
                    loginOutput);
                WaitForTcpPort("127.0.0.1", idPort, TimeSpan.FromSeconds(10), loginProcess, loginOutput, "LoginSvr ID 服务端口");

                dbProcess = StartValidationProcess(
                    "DBSvr",
                    dbSvrDll,
                    dbRoot,
                    "--config " + QuoteArgument(dbConfigPath)
                    + " --db-type MySql"
                    + " --connection " + QuoteArgument(mysqlConnectionString)
                    + " --mysql-connection " + QuoteArgument(mysqlConnectionString)
                    + " --validation-sql-save-max-attempts 1"
                    + " --validation-sql-save-retry-base-delay-ms 1"
                    + " --validation-sql-save-failures-before-cooldown 1"
                    + " --validation-save-begin-ready-file " + QuoteArgument(dbSaveBeginReadyFile)
                    + " --validation-save-begin-release-file " + QuoteArgument(dbSaveBeginReleaseFile)
                    + " --validation-mysql-save-connection-ready-file " + QuoteArgument(mysqlReadyFile)
                    + " --validation-mysql-save-connection-release-file " + QuoteArgument(mysqlReleaseFile)
                    + " --stop-when-file-exists " + QuoteArgument(dbStopMarker),
                    dbOutput);
                WaitForTcpPort("127.0.0.1", dbRolePort, TimeSpan.FromSeconds(20), dbProcess, dbOutput, "DBSvr MySQL 断线角色数据端口");
                WaitForTcpPort("127.0.0.1", dbGatePort, TimeSpan.FromSeconds(20), dbProcess, dbOutput, "DBSvr MySQL 断线网关消息端口");

                gameProcess = StartValidationProcess(
                    "GameSvr",
                    gameSvrDll,
                    gameRoot,
                    "--db-type MySql"
                    + " --connection " + QuoteArgument(mysqlConnectionString)
                    + " --mysql-connection " + QuoteArgument(mysqlConnectionString)
                    + " --dbserver-db-type MySql"
                    + " --db-address 127.0.0.1"
                    + " --db-port " + dbRolePort
                    + " --ids-address 127.0.0.1"
                    + " --ids-port " + idPort
                    + " --gate-address 127.0.0.1"
                    + " --gate-port " + gameGatePort
                    + " --msgserver-address 127.0.0.1"
                    + " --msgserver-port " + gameMsgPort
                    + " --validation-pending-save-account codex_three_service_mysql_killed_account"
                    + " --validation-pending-save-char codex_three_service_mysql_killed_char"
                    + " --validation-pending-save-session-id 1"
                    + " --validation-pending-save-level 45"
                    + " --validation-pending-save-gold 65001"
                    + " --validation-pending-save-trigger-file " + QuoteArgument(pendingTriggerFile)
                    + " --validation-pending-save-ready-file " + QuoteArgument(pendingReadyFile)
                    + " --stop-when-file-exists " + QuoteArgument(gameStopMarker),
                    gameOutput);

                WaitForOutput(gameProcess, gameOutput, "游戏网关[", TimeSpan.FromSeconds(60), "GameSvr MySQL 断线场景启动并进入可停服状态");
                WaitForOutput(gameProcess, gameOutput, "数据库服务器[127.0.0.1:" + dbRolePort + "]连接成功", TimeSpan.FromSeconds(10), "GameSvr 连接 MySQL 断线 DBSvr");
                WaitForOutput(dbProcess, dbOutput, "账号登陆服务器[127.0.0.1:" + idPort + "]链接成功", TimeSpan.FromSeconds(10), "MySQL 断线 DBSvr 连接 LoginSvr");
                File.WriteAllText(pendingTriggerFile, "queue", Encoding.UTF8);
                WaitForOutput(gameProcess, gameOutput, "验证 pending 角色保存已排队", TimeSpan.FromSeconds(20), "GameSvr MySQL 断线 pending 保存排队完成");
                WaitForFileExists(dbSaveBeginReadyFile, dbProcess, dbOutput, TimeSpan.FromSeconds(20), "DBSvr MySQL 断线保存进入核心路径");

                File.WriteAllText(gameStopMarker, "stop", Encoding.UTF8);
                File.WriteAllText(dbStopMarker, "stop", Encoding.UTF8);
                File.WriteAllText(loginStopMarker, "stop", Encoding.UTF8);
                File.WriteAllText(dbSaveBeginReleaseFile, "release", Encoding.UTF8);

                var connectionId = WaitForMySqlSaveConnectionReady(mysqlReadyFile, dbProcess, dbOutput, TimeSpan.FromSeconds(20));
                KillMySqlConnection(mysqlConnectionString, connectionId);
                File.WriteAllText(mysqlReleaseFile, "release", Encoding.UTF8);

                Require(WaitForProcessExit(gameProcess, TimeSpan.FromSeconds(45)), "GameSvr MySQL 断线收到停机哨兵后未退出。输出: " + gameOutput);
                Require(WaitForProcessExit(dbProcess, TimeSpan.FromSeconds(45)), "DBSvr MySQL 断线收到停机哨兵后未退出。输出: " + dbOutput);
                Require(WaitForProcessExit(loginProcess, TimeSpan.FromSeconds(45)), "LoginSvr MySQL 断线收到停机哨兵后未退出。输出: " + loginOutput);

                Require(gameProcess.ExitCode == 0, "GameSvr MySQL 断线进程退出码不为 0: " + gameProcess.ExitCode + " 输出: " + gameOutput);
                Require(dbProcess.ExitCode == 0, "DBSvr MySQL 断线进程退出码不为 0: " + dbProcess.ExitCode + " 输出: " + dbOutput);
                Require(loginProcess.ExitCode == 0, "LoginSvr MySQL 断线进程退出码不为 0: " + loginProcess.ExitCode + " 输出: " + loginOutput);
                Require(GetProcessOutputSnapshot(gameOutput).Contains("GameSvr 停服 drain 汇总: success=False", StringComparison.Ordinal), "GameSvr 未输出 MySQL 断线失败 drain 汇总。输出: " + GetProcessOutputSnapshot(gameOutput));
                Require(GetProcessOutputSnapshot(gameOutput).Contains("GameSvr 停服 drain 失败: 角色保存与金币变更", StringComparison.Ordinal), "GameSvr MySQL 断线 drain 汇总缺少角色保存失败步骤。输出: " + GetProcessOutputSnapshot(gameOutput));
                Require(GetProcessOutputSnapshot(dbOutput).Contains("DBSvr 停服 drain 汇总: success=False", StringComparison.Ordinal), "DBSvr 未输出 MySQL 断线失败 drain 汇总。输出: " + GetProcessOutputSnapshot(dbOutput));
                Require(GetProcessOutputSnapshot(dbOutput).Contains("角色数据保存", StringComparison.Ordinal), "DBSvr MySQL 断线 drain 汇总缺少角色数据保存步骤。输出: " + GetProcessOutputSnapshot(dbOutput));
                Require(GetProcessOutputSnapshot(loginOutput).Contains("LoginSvr 停服 drain 汇总: success=True", StringComparison.Ordinal), "LoginSvr 未输出 MySQL 断线成功 drain 汇总。输出: " + GetProcessOutputSnapshot(loginOutput));
            }
            finally
            {
                WriteReleaseFileIfMissing(dbSaveBeginReleaseFile);
                WriteReleaseFileIfMissing(mysqlReleaseFile);
                KillProcessIfRunning(gameProcess);
                KillProcessIfRunning(dbProcess);
                KillProcessIfRunning(loginProcess);
                gameProcess?.Dispose();
                dbProcess?.Dispose();
                loginProcess?.Dispose();
                DropTemporaryMySqlDatabase(mysqlConnectionString, databaseName, log);
                DeleteDirectoryWithRetry(tempRoot, log);
            }
        }

        private static string ResolveGameServerDllPath()
        {
            var baseDirectory = AppContext.BaseDirectory;
            var candidates = new[]
            {
                Path.GetFullPath(Path.Combine(baseDirectory, "GameSvr.dll")),
                Path.GetFullPath(Path.Combine(baseDirectory, "..", "Mir200", "GameSvr.dll")),
                Path.GetFullPath(Path.Combine(baseDirectory, "..", "..", "..", "Build", "Mir200", "GameSvr.dll"))
            };

            foreach (var candidate in candidates)
            {
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }

            return candidates[0];
        }

        private static string ResolveLoginServerDllPath()
        {
            var baseDirectory = AppContext.BaseDirectory;
            var candidates = new[]
            {
                Path.GetFullPath(Path.Combine(baseDirectory, "..", "LoginSrv", "LoginSvr.dll")),
                Path.GetFullPath(Path.Combine(baseDirectory, "..", "..", "..", "Build", "LoginSrv", "LoginSvr.dll")),
                Path.GetFullPath(Path.Combine(baseDirectory, "LoginSvr.dll"))
            };

            foreach (var candidate in candidates)
            {
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }

            return candidates[0];
        }

        private static void WriteLoginServerValidationFiles(
            string loginRoot,
            string configPath,
            int idPort,
            int gatePort,
            int monPort,
            string sqlitePath)
        {
            var content =
                "[Server]\r\n" +
                "DBServer=127.0.0.1\r\n" +
                "FeeServer=127.0.0.1\r\n" +
                "LogServer=127.0.0.1\r\n" +
                "GateAddr=127.0.0.1\r\n" +
                "GatePort=" + gatePort + "\r\n" +
                "ServerAddr=127.0.0.1\r\n" +
                "ServerPort=" + idPort + "\r\n" +
                "MonAddr=127.0.0.1\r\n" +
                "MonPort=" + monPort + "\r\n" +
                "DBSPort=16300\r\n" +
                "FeePort=16301\r\n" +
                "LogPort=16301\r\n" +
                "ReadyServers=0\r\n" +
                "TestServer=1\r\n" +
                "DynamicIPMode=0\r\n" +
                "ShowDetailMsg=0\r\n" +
                "\r\n" +
                "[DB]\r\n" +
                "FeedIDList=FeedIDList.txt\r\n" +
                "FeedIPList=FeedIPList.txt\r\n" +
                "\r\n" +
                "[DataBase]\r\n" +
                "DbType=Sqlite\r\n" +
                "ConnctionString=Data Source=" + sqlitePath + "\r\n" +
                "ConnectionString=Data Source=" + sqlitePath + "\r\n" +
                "SqliteConnctionString=Data Source=" + sqlitePath + "\r\n" +
                "SqliteConnectionString=Data Source=" + sqlitePath + "\r\n";

            File.WriteAllText(configPath, content, Encoding.UTF8);
            File.WriteAllText(Path.Combine(loginRoot, "AddrTable.txt"), string.Empty, Encoding.UTF8);
            File.WriteAllText(Path.Combine(loginRoot, "ServerAddr.txt"), "127.0.0.1" + Environment.NewLine, Encoding.UTF8);
            File.WriteAllText(Path.Combine(loginRoot, "UserLimit.txt"), string.Empty, Encoding.UTF8);
            File.WriteAllText(Path.Combine(loginRoot, "FeedIDList.txt"), string.Empty, Encoding.UTF8);
            File.WriteAllText(Path.Combine(loginRoot, "FeedIPList.txt"), string.Empty, Encoding.UTF8);
        }

        private static void WriteDbServerValidationFiles(
            string dbRoot,
            string configPath,
            int dbPort,
            int gatePort,
            int idPort,
            string sqlitePath)
        {
            var content =
                "[Setup]\r\n" +
                "ServerAddr=127.0.0.1\r\n" +
                "ServerPort=" + dbPort + "\r\n" +
                "GateAddr=127.0.0.1\r\n" +
                "GatePort=" + gatePort + "\r\n" +
                "ServerName=CodexValidation\r\n" +
                "DenyChrName=0\r\n" +
                "MapFile=\r\n" +
                "\r\n" +
                "[Server]\r\n" +
                "IDSAddr=127.0.0.1\r\n" +
                "IDSPort=" + idPort + "\r\n" +
                "\r\n" +
                "[DataBase]\r\n" +
                "DbType=Sqlite\r\n" +
                "SqliteConnctionString=Data Source=" + sqlitePath + "\r\n" +
                "SqliteConnectionString=Data Source=" + sqlitePath + "\r\n";
            File.WriteAllText(configPath, content, Encoding.UTF8);
            File.WriteAllText(Path.Combine(dbRoot, "AddrTable.txt"), "127.0.0.1" + Environment.NewLine, Encoding.UTF8);
            File.WriteAllText(Path.Combine(dbRoot, "ServerInfo.txt"), string.Empty, Encoding.UTF8);
            File.WriteAllText(Path.Combine(dbRoot, "SelectID.txt"), string.Empty, Encoding.UTF8);
        }

        private static void WriteDbServerMySqlValidationFiles(
            string dbRoot,
            string configPath,
            int dbPort,
            int gatePort,
            int idPort,
            string mysqlConnectionString)
        {
            WriteDbServerMySqlConfig(configPath, dbPort, gatePort, idPort, mysqlConnectionString);
            File.WriteAllText(Path.Combine(dbRoot, "AddrTable.txt"), "127.0.0.1" + Environment.NewLine, Encoding.UTF8);
            File.WriteAllText(Path.Combine(dbRoot, "ServerInfo.txt"), string.Empty, Encoding.UTF8);
            File.WriteAllText(Path.Combine(dbRoot, "SelectID.txt"), string.Empty, Encoding.UTF8);
            File.WriteAllText(Path.Combine(dbRoot, "DenyChrName.txt"), string.Empty, Encoding.UTF8);
            File.WriteAllText(Path.Combine(dbRoot, "ClearMakeIndex.txt"), string.Empty, Encoding.UTF8);
        }

        private static void CreateLoginAccountSchema(string sqlitePath)
        {
            using var connection = new SqliteConnection("Data Source=" + sqlitePath);
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText =
                "CREATE TABLE IF NOT EXISTS TBL_ACCOUNT (" +
                "Id INTEGER PRIMARY KEY AUTOINCREMENT," +
                "FLD_LOGINID TEXT NOT NULL," +
                "FLD_PASSWORD TEXT NOT NULL," +
                "FLD_USERNAME TEXT NOT NULL," +
                "FLD_CREATEDATE TEXT NOT NULL," +
                "FLD_LASTUPDATE TEXT NOT NULL," +
                "FLD_DELETED INTEGER NOT NULL DEFAULT 0," +
                "FLD_ERRORCOUNT INTEGER NOT NULL DEFAULT 0," +
                "FLD_ACTIONTICK INTEGER NOT NULL DEFAULT 0," +
                "FLD_SSNO TEXT NOT NULL DEFAULT ''," +
                "FLD_BIRTHDAY TEXT NOT NULL DEFAULT ''," +
                "FLD_PHONE TEXT NOT NULL DEFAULT ''," +
                "FLD_MOBILEPHONE TEXT NOT NULL DEFAULT ''," +
                "FLD_EMAIL TEXT NOT NULL DEFAULT ''," +
                "FLD_QUIZ1 TEXT NOT NULL DEFAULT ''," +
                "FLD_ANSWER1 TEXT NOT NULL DEFAULT ''," +
                "FLD_QUIZ2 TEXT NOT NULL DEFAULT ''," +
                "FLD_ANSWER2 TEXT NOT NULL DEFAULT ''" +
                ");";
            GameDatabaseCommandUtil.ExecuteNonQuery(command);
        }

        private static Process StartValidationProcess(
            string serviceName,
            string dllPath,
            string workingDirectory,
            string arguments,
            StringBuilder output)
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = QuoteArgument(dllPath) + " " + arguments,
                WorkingDirectory = workingDirectory,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };

            var process = new Process
            {
                StartInfo = startInfo,
                EnableRaisingEvents = true
            };
            process.OutputDataReceived += (_, e) =>
            {
                if (e.Data != null)
                {
                    AppendProcessOutput(output, e.Data);
                }
            };
            process.ErrorDataReceived += (_, e) =>
            {
                if (e.Data != null)
                {
                    AppendProcessOutput(output, e.Data);
                }
            };

            if (!process.Start())
            {
                throw new InvalidOperationException("无法启动 " + serviceName + " 验证进程。");
            }

            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            return process;
        }

        private static void AppendProcessOutput(StringBuilder output, string line)
        {
            if (output == null || line == null)
            {
                return;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(output, 13, "GameSvr/DatabasePendingSaveDrainValidationScenarios.cs :: output"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    output.AppendLine(line);
                }
            }
        }

        private static string GetProcessOutputSnapshot(StringBuilder output)
        {
            if (output == null)
            {
                return string.Empty;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(output, 13, "GameSvr/DatabasePendingSaveDrainValidationScenarios.cs :: output"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    return output.ToString();
                }
            }
        }

        private static void WaitForOutput(Process process, StringBuilder output, string requiredText, TimeSpan timeout, string failureMessage)
        {
            var deadline = DateTime.UtcNow.Add(timeout);
            while (DateTime.UtcNow < deadline)
            {
                if (process.HasExited)
                {
                    throw new InvalidOperationException(failureMessage + "，进程提前退出，ExitCode=" + process.ExitCode + " 输出: " + GetProcessOutputSnapshot(output));
                }

                if (GetProcessOutputSnapshot(output).Contains(requiredText, StringComparison.Ordinal))
                {
                    return;
                }

                Thread.Sleep(100);
            }

            throw new InvalidOperationException(failureMessage + "，等待关键输出超时。输出: " + GetProcessOutputSnapshot(output));
        }

        private static void WaitForFileExists(
            string filePath,
            Process process,
            StringBuilder output,
            TimeSpan timeout,
            string failureMessage)
        {
            var deadline = DateTime.UtcNow.Add(timeout);
            while (DateTime.UtcNow < deadline)
            {
                if (process.HasExited)
                {
                    throw new InvalidOperationException(failureMessage + "，进程提前退出，ExitCode=" + process.ExitCode + " 输出: " + GetProcessOutputSnapshot(output));
                }

                if (File.Exists(filePath))
                {
                    return;
                }

                Thread.Sleep(100);
            }

            throw new InvalidOperationException(failureMessage + "，等待文件超时: " + filePath + " 输出: " + GetProcessOutputSnapshot(output));
        }

        private static void WaitForJournalFileCount(
            string journalDirectory,
            int expectedCount,
            Process process,
            StringBuilder output,
            TimeSpan timeout,
            string failureMessage,
            StringBuilder relatedOutput = null)
        {
            var deadline = DateTime.UtcNow.Add(timeout);
            while (DateTime.UtcNow < deadline)
            {
                if (process != null && process.HasExited)
                {
                    throw new InvalidOperationException(failureMessage + "，进程提前退出，ExitCode=" + process.ExitCode + " 输出: " + GetProcessOutputSnapshot(output));
                }

                var count = CountJournalFiles(journalDirectory);
                if (count == expectedCount)
                {
                    return;
                }

                Thread.Sleep(100);
            }

            throw new InvalidOperationException(failureMessage + "，等待 journal 文件数超时。expected="
                + expectedCount
                + ", actual="
                + CountJournalFiles(journalDirectory)
                + ", dir="
                + journalDirectory
                + " 输出: "
                + GetProcessOutputSnapshot(output)
                + (relatedOutput == null ? string.Empty : " 关联输出: " + GetProcessOutputSnapshot(relatedOutput)));
        }

        private static int CountJournalFiles(string journalDirectory)
        {
            return Directory.Exists(journalDirectory)
                ? Directory.EnumerateFiles(journalDirectory, "*.save.json", SearchOption.TopDirectoryOnly).Count()
                : 0;
        }

        private static void WaitForSqliteCharacterValues(
            string sqlitePath,
            string charName,
            string account,
            int expectedLevel,
            int expectedGold,
            TimeSpan timeout)
        {
            var deadline = DateTime.UtcNow.Add(timeout);
            Exception lastException = null;
            while (DateTime.UtcNow < deadline)
            {
                try
                {
                    if (ReadCharacterCount(sqlitePath, charName, account) == 1 &&
                        ReadCharacterLevel(sqlitePath, charName) == expectedLevel &&
                        ReadCharacterGold(sqlitePath, charName) == expectedGold)
                    {
                        return;
                    }
                }
                catch (Exception ex)
                {
                    lastException = ex;
                }

                Thread.Sleep(100);
            }

            throw new InvalidOperationException("等待 SQLite 角色保存结果超时: char="
                + charName
                + ", account="
                + account
                + ", expectedLevel="
                + expectedLevel
                + ", expectedGold="
                + expectedGold
                + ", lastError="
                + lastException?.Message);
        }

        private static void KillProcessIfRunning(Process process)
        {
            if (process == null)
            {
                return;
            }

            try
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                    process.WaitForExit(5000);
                }
            }
            catch
            {
            }
        }

        private static void WriteReleaseFileIfMissing(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath) || File.Exists(filePath))
            {
                return;
            }

            try
            {
                var directory = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrWhiteSpace(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                File.WriteAllText(filePath, "release", Encoding.UTF8);
            }
            catch
            {
            }
        }

        private static void ValidateRejectNewWritesAfterStop()
        {
            var engine = new TFrontEngine();
            Require(engine.StopAndWaitForPendingSaves(TimeSpan.FromMilliseconds(20), CancellationToken.None), "空队列停服 drain 应成功。");
            Require(engine.PendingDbWriteCountForValidation() == 0, "空队列 drain 后 pending 应为 0。");

            engine.AddChangeGoldList("codex_gm", "codex_char", 100);
            engine.AddToSaveRcdList(new TSaveRcd
            {
                sAccount = "codex_account",
                sChrName = "codex_char",
                nSessionID = 1
            });

            Require(engine.PendingDbWriteCountForValidation() == 0, "停服后新增 DB 写入不应进入 pending 队列。");
            Require(engine.FailedDbWriteCountForValidation() == 2, "停服后拒绝的新 DB 写入应明确记录失败。");
        }

        private static void ValidateDrainReportSummary()
        {
            var report = new PendingSaveDrainReport("ValidationService");
            report.Add("角色保存", true);
            report.Add("寄售保存", false, "timeout");

            Require(!report.Success, "存在失败步骤时 drain 汇总应失败。");
            Require(report.FailedCount == 1, "drain 汇总失败数量不正确。");

            var lines = report.FormatLines();
            Require(lines.Count == 2, "drain 汇总应输出摘要和失败明细。");
            Require(lines[0].Contains("success=False", StringComparison.Ordinal), "drain 汇总摘要缺少失败状态。");
            Require(lines[1].Contains("寄售保存", StringComparison.Ordinal), "drain 汇总失败明细缺少失败步骤。");
            Require(lines[1].Contains("timeout", StringComparison.Ordinal), "drain 汇总失败明细缺少失败原因。");
        }

        private static void ValidateShutdownDrainPolicy()
        {
            var oldOverride = PendingSaveDrainPolicy.TimeoutOverrideForProcess;
            try
            {
                PendingSaveDrainPolicy.TimeoutOverrideForProcess = null;
                Require(PendingSaveDrainPolicy.ResolveTimeout().TotalSeconds == PendingSaveDrainPolicy.DefaultTimeoutSeconds, "停服 drain 默认超时不正确。");
                Require(PendingSaveDrainPolicy.TrySetProcessTimeout(TimeSpan.FromMilliseconds(250)), "停服 drain 进程级毫秒超时设置失败。");
                var timeout = PendingSaveDrainPolicy.ResolveTimeout();
                Require(Math.Abs(timeout.TotalMilliseconds - 250) < 0.001, "停服 drain 进程级毫秒超时未生效。");

                var policyLine = PendingSaveDrainPolicy.FormatPolicyLine("ValidationService", timeout);
                Require(policyLine.Contains("250ms", StringComparison.Ordinal), "停服 drain 策略日志缺少超时时间。");
                Require(policyLine.Contains("停止接入新保存请求", StringComparison.Ordinal), "停服 drain 策略日志缺少拒绝新保存说明。");

                var guidance = PendingSaveDrainPolicy.FormatFailureGuidance("ValidationService", timeout);
                Require(guidance.Contains("ValidationService", StringComparison.Ordinal), "停服 drain 失败处置缺少服务名。");
                Require(guidance.Contains("失败明细", StringComparison.Ordinal), "停服 drain 失败处置缺少失败明细要求。");
                Require(guidance.Contains("数据库连接", StringComparison.Ordinal), "停服 drain 失败处置缺少数据库排查要求。");
            }
            finally
            {
                PendingSaveDrainPolicy.TimeoutOverrideForProcess = oldOverride;
            }
        }

        private static TDealOffInfo CreateSellOffDealForValidation(
            string dealCharName,
            string buyCharName,
            int sellGold,
            byte state,
            int makeIndex)
        {
            var useItems = new TUserItem[9];
            useItems[0] = new TUserItem
            {
                MakeIndex = makeIndex,
                wIndex = 301,
                Dura = 7,
                DuraMax = 15,
                btValue = new byte[14]
            };
            useItems[0].btValue[8] = 8;

            return new TDealOffInfo
            {
                sDealCharName = dealCharName,
                sBuyCharName = buyCharName,
                dSellDateTime = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc),
                nSellGold = sellGold,
                UseItems = useItems,
                N = state
            };
        }

        private static void RequireSellOffItem(
            TUserItem item,
            int makeIndex,
            ushort itemIndex,
            ushort dura,
            ushort duraMax,
            byte addValue,
            string message)
        {
            Require(item != null, message + " item=null");
            Require(item.MakeIndex == makeIndex, message + " MakeIndex=" + item.MakeIndex);
            Require(item.wIndex == itemIndex, message + " wIndex=" + item.wIndex);
            Require(item.Dura == dura, message + " Dura=" + item.Dura);
            Require(item.DuraMax == duraMax, message + " DuraMax=" + item.DuraMax);
            Require(item.btValue != null && item.btValue.Length > 8 && item.btValue[8] == addValue, message + " btValue[8] 不正确。");
        }

        private static void CreateSqliteGoldSalesTable(string sqlitePath)
        {
            using var connection = new SqliteConnection("Data Source=" + sqlitePath);
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText =
                "CREATE TABLE IF NOT EXISTS TBL_GOLDSALES (" +
                "Id INTEGER PRIMARY KEY AUTOINCREMENT, " +
                "DealCharName TEXT, " +
                "BuyCharName TEXT, " +
                "SellDateTime TEXT, " +
                "State INTEGER, " +
                "SellGold INTEGER, " +
                "UseItems TEXT)";
            command.ExecuteNonQuery();
        }

        private static void ClearGoldSalesRows(string sqlitePath)
        {
            using var connection = new SqliteConnection("Data Source=" + sqlitePath);
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "DELETE FROM TBL_GOLDSALES";
            command.ExecuteNonQuery();
        }

        private static GoldSalesRow ReadSingleGoldSalesRow(string sqlitePath)
        {
            using var connection = new SqliteConnection("Data Source=" + sqlitePath);
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT DealCharName, BuyCharName, State, SellGold, UseItems FROM TBL_GOLDSALES ORDER BY SellDateTime";
            using var reader = command.ExecuteReader();
            if (!reader.Read())
            {
                return null;
            }

            var row = new GoldSalesRow
            {
                DealCharName = Convert.ToString(reader.GetValue(0), CultureInfo.InvariantCulture),
                BuyCharName = Convert.ToString(reader.GetValue(1), CultureInfo.InvariantCulture),
                State = Convert.ToByte(reader.GetValue(2), CultureInfo.InvariantCulture),
                SellGold = Convert.ToInt32(reader.GetValue(3), CultureInfo.InvariantCulture),
                UseItems = Convert.ToString(reader.GetValue(4), CultureInfo.InvariantCulture)
            };
            Require(!reader.Read(), "TBL_GOLDSALES 应只有 1 行。");
            return row;
        }

        private sealed class GoldSalesRow
        {
            public string DealCharName { get; set; }

            public string BuyCharName { get; set; }

            public byte State { get; set; }

            public int SellGold { get; set; }

            public string UseItems { get; set; }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        private static void WaitForDbServiceConnected(DBService dbService, TimeSpan timeout)
        {
            var deadline = DateTime.UtcNow.Add(timeout);
            while (DateTime.UtcNow < deadline)
            {
                if (dbService.IsConnectedForValidation)
                {
                    return;
                }

                Thread.Sleep(10);
            }

            throw new InvalidOperationException("GameSvr DBService 连接假 DBSvr 超时。");
        }

        private static string ResolveDbServerDllPath()
        {
            var baseDirectory = AppContext.BaseDirectory;
            var candidates = new[]
            {
                Path.GetFullPath(Path.Combine(baseDirectory, "..", "DBServer", "DBSvr.dll")),
                Path.GetFullPath(Path.Combine(baseDirectory, "..", "..", "..", "Build", "DBServer", "DBSvr.dll")),
                Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? baseDirectory, "..", "DBServer", "DBSvr.dll"))
            };

            foreach (var candidate in candidates)
            {
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }

            return candidates[0];
        }

        private static void WriteDbServerConfig(string configPath, int dbPort, int gatePort, int idPort, string sqlitePath)
        {
            var content =
                "[Setup]\r\n" +
                "ServerAddr=127.0.0.1\r\n" +
                "ServerPort=" + dbPort + "\r\n" +
                "GateAddr=127.0.0.1\r\n" +
                "GatePort=" + gatePort + "\r\n" +
                "ServerName=CodexValidation\r\n" +
                "DenyChrName=0\r\n" +
                "MapFile=\r\n" +
                "\r\n" +
                "[Server]\r\n" +
                "IDSAddr=127.0.0.1\r\n" +
                "IDSPort=" + idPort + "\r\n" +
                "\r\n" +
                "[DataBase]\r\n" +
                "DbType=Sqlite\r\n" +
                "SqliteConnctionString=Data Source=" + sqlitePath + "\r\n" +
                "SqliteConnectionString=Data Source=" + sqlitePath + "\r\n";
            File.WriteAllText(configPath, content, Encoding.UTF8);
        }

        private static void WriteDbServerMySqlConfig(string configPath, int dbPort, int gatePort, int idPort, string mysqlConnectionString)
        {
            var content =
                "[Setup]\r\n" +
                "ServerAddr=127.0.0.1\r\n" +
                "ServerPort=" + dbPort + "\r\n" +
                "GateAddr=127.0.0.1\r\n" +
                "GatePort=" + gatePort + "\r\n" +
                "ServerName=CodexMySqlLockValidation\r\n" +
                "DenyChrName=0\r\n" +
                "MapFile=\r\n" +
                "\r\n" +
                "[Server]\r\n" +
                "IDSAddr=127.0.0.1\r\n" +
                "IDSPort=" + idPort + "\r\n" +
                "\r\n" +
                "[DataBase]\r\n" +
                "DbType=MySql\r\n" +
                "ConnctionString=" + mysqlConnectionString + "\r\n" +
                "ConnectionString=" + mysqlConnectionString + "\r\n" +
                "SqliteConnctionString=Data Source=.\\unused-mysql-lock.db\r\n" +
                "SqliteConnectionString=Data Source=.\\unused-mysql-lock.db\r\n";
            File.WriteAllText(configPath, content, Encoding.UTF8);
        }

        private static Process StartDbServerValidationProcess(
            string dbSvrDll,
            string workingDirectory,
            string configPath,
            string shutdownMarkerPath,
            StringBuilder output)
        {
            return StartDbServerValidationProcess(dbSvrDll, workingDirectory, configPath, shutdownMarkerPath, output, string.Empty);
        }

        private static Process StartDbServerValidationProcess(
            string dbSvrDll,
            string workingDirectory,
            string configPath,
            string shutdownMarkerPath,
            StringBuilder output,
            string extraArguments)
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = QuoteArgument(dbSvrDll)
                    + " --config " + QuoteArgument(configPath)
                    + " --stop-when-file-exists " + QuoteArgument(shutdownMarkerPath)
                    + (string.IsNullOrWhiteSpace(extraArguments) ? string.Empty : " " + extraArguments),
                WorkingDirectory = workingDirectory,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };

            var process = new Process
            {
                StartInfo = startInfo,
                EnableRaisingEvents = true
            };
            process.OutputDataReceived += (_, e) =>
            {
                if (e.Data != null)
                {
                    AppendProcessOutput(output, e.Data);
                }
            };
            process.ErrorDataReceived += (_, e) =>
            {
                if (e.Data != null)
                {
                    AppendProcessOutput(output, e.Data);
                }
            };

            if (!process.Start())
            {
                throw new InvalidOperationException("无法启动真实 DBSvr 验证进程。");
            }

            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            return process;
        }

        private static string QuoteArgument(string value)
        {
            return "\"" + (value ?? string.Empty).Replace("\"", "\\\"") + "\"";
        }

        private static void WaitForTcpPort(string host, int port, TimeSpan timeout, Process process, StringBuilder output)
        {
            WaitForTcpPort(host, port, timeout, process, output, "真实 DBSvr 角色数据端口");
        }

        private static void WaitForTcpPort(string host, int port, TimeSpan timeout, Process process, StringBuilder output, string description)
        {
            var deadline = DateTime.UtcNow.Add(timeout);
            Exception lastException = null;
            while (DateTime.UtcNow < deadline)
            {
                if (process.HasExited)
                {
                    throw new InvalidOperationException(description + " 所属验证进程提前退出，ExitCode=" + process.ExitCode + " 输出: " + GetProcessOutputSnapshot(output));
                }

                try
                {
                    using var client = new TcpClient();
                    var connectTask = client.ConnectAsync(host, port);
                    if (connectTask.Wait(TimeSpan.FromMilliseconds(200)) && client.Connected)
                    {
                        return;
                    }
                }
                catch (Exception ex)
                {
                    lastException = ex;
                }

                Thread.Sleep(100);
            }

            throw new InvalidOperationException("等待 " + description + " 就绪超时。LastError=" + lastException?.Message + " 输出: " + GetProcessOutputSnapshot(output));
        }

        private static bool WaitForProcessExit(Process process, TimeSpan timeout)
        {
            if (process == null)
            {
                return true;
            }

            return process.WaitForExit((int)Math.Max(1, timeout.TotalMilliseconds));
        }

        private static int ReadCharacterCount(string sqlitePath, string charName, string account)
        {
            using var connection = new SqliteConnection("Data Source=" + sqlitePath);
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM TBL_CHARACTER WHERE FLD_CharName=@charName AND FLD_LoginID=@account";
            GameDatabaseCommandUtil.AddParameter(command, "@charName", charName);
            GameDatabaseCommandUtil.AddParameter(command, "@account", account);
            return Convert.ToInt32(GameDatabaseCommandUtil.ExecuteScalar(command));
        }

        private static int ReadCharacterLevel(string sqlitePath, string charName)
        {
            using var connection = new SqliteConnection("Data Source=" + sqlitePath);
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT FLD_Level FROM TBL_CHARACTER WHERE FLD_CharName=@charName";
            GameDatabaseCommandUtil.AddParameter(command, "@charName", charName);
            var value = GameDatabaseCommandUtil.ExecuteScalar(command);
            return value == null || value is DBNull ? -1 : Convert.ToInt32(value);
        }

        private static int ReadCharacterGold(string sqlitePath, string charName)
        {
            using var connection = new SqliteConnection("Data Source=" + sqlitePath);
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT FLD_Gold FROM TBL_CHARACTER WHERE FLD_CharName=@charName";
            GameDatabaseCommandUtil.AddParameter(command, "@charName", charName);
            var value = GameDatabaseCommandUtil.ExecuteScalar(command);
            return value == null || value is DBNull ? -1 : Convert.ToInt32(value);
        }

        private static int ReadCharacterGameGold(string sqlitePath, string charName)
        {
            using var connection = new SqliteConnection("Data Source=" + sqlitePath);
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT FLD_GameGold FROM TBL_CHARACTER WHERE FLD_CharName=@charName";
            GameDatabaseCommandUtil.AddParameter(command, "@charName", charName);
            var value = GameDatabaseCommandUtil.ExecuteScalar(command);
            return value == null || value is DBNull ? -1 : Convert.ToInt32(value);
        }

        private static string CreateTemporaryMySqlConnectionString(string databaseName)
        {
            return CreateTemporaryMySqlConnectionString(databaseName, pooling: false, maximumPoolSize: 0, connectionTimeoutSeconds: 5);
        }

        private static string CreateTemporaryMySqlConnectionString(
            string databaseName,
            bool pooling,
            uint maximumPoolSize,
            uint connectionTimeoutSeconds)
        {
            var builder = new MySqlConnectionStringBuilder(DatabaseConfig.NormalizeMySqlConnectionString(DatabaseConfig.DefaultMySqlConnectionString))
            {
                Database = databaseName,
                Pooling = pooling,
                DefaultCommandTimeout = 5,
                ConnectionTimeout = connectionTimeoutSeconds
            };
            if (pooling && maximumPoolSize > 0)
            {
                builder.MinimumPoolSize = 0;
                builder.MaximumPoolSize = maximumPoolSize;
            }

            return builder.ConnectionString;
        }

        private static int ReadMySqlCharacterId(string connectionString, string charName, string account)
        {
            using var connection = new MySqlConnection(DatabaseConfig.NormalizeMySqlConnectionString(connectionString));
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT Id FROM TBL_CHARACTER WHERE FLD_CharName=@charName AND FLD_LoginID=@account";
            GameDatabaseCommandUtil.AddParameter(command, "@charName", charName);
            GameDatabaseCommandUtil.AddParameter(command, "@account", account);
            var value = GameDatabaseCommandUtil.ExecuteScalar(command);
            return value == null || value is DBNull ? -1 : Convert.ToInt32(value, CultureInfo.InvariantCulture);
        }

        private static long WaitForMySqlSaveConnectionReady(
            string readyFilePath,
            Process process,
            StringBuilder output,
            TimeSpan timeout)
        {
            var deadline = DateTime.UtcNow.Add(timeout);
            while (DateTime.UtcNow < deadline)
            {
                if (process.HasExited)
                {
                    throw new InvalidOperationException("真实 MySQL 断线验证等待保存连接时 DBSvr 提前退出，ExitCode="
                        + process.ExitCode
                        + " 输出: "
                        + output);
                }

                if (File.Exists(readyFilePath))
                {
                    var text = File.ReadAllText(readyFilePath, Encoding.UTF8).Trim();
                    if (long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var connectionId) &&
                        connectionId > 0)
                    {
                        return connectionId;
                    }

                    throw new InvalidOperationException("真实 MySQL 断线验证保存连接 ID 无效: " + text);
                }

                Thread.Sleep(100);
            }

            throw new InvalidOperationException("真实 MySQL 断线验证等待保存连接 ready 文件超时。输出: " + output);
        }

        private static void KillMySqlConnection(string connectionString, long connectionId)
        {
            using var connection = new MySqlConnection(DatabaseConfig.NormalizeMySqlConnectionString(connectionString));
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "KILL " + connectionId.ToString(CultureInfo.InvariantCulture);
            GameDatabaseCommandUtil.ExecuteNonQuery(command);
        }

        private static void PrepareSqliteDatabaseForLock(string sqlitePath)
        {
            using var connection = new SqliteConnection("Data Source=" + sqlitePath);
            connection.Open();
            using var journalCommand = connection.CreateCommand();
            journalCommand.CommandText = "PRAGMA journal_mode=DELETE;";
            GameDatabaseCommandUtil.ExecuteNonQuery(journalCommand);

            using var tableCommand = connection.CreateCommand();
            tableCommand.CommandText = "CREATE TABLE IF NOT EXISTS lock_validation (id INTEGER PRIMARY KEY AUTOINCREMENT, value TEXT NOT NULL);";
            GameDatabaseCommandUtil.ExecuteNonQuery(tableCommand);
        }

        private static void HoldSqliteWriteLock(
            string sqlitePath,
            out SqliteConnection connection,
            out SqliteTransaction transaction)
        {
            connection = new SqliteConnection("Data Source=" + sqlitePath);
            connection.Open();
            using (var busyCommand = connection.CreateCommand())
            {
                busyCommand.CommandText = "PRAGMA busy_timeout=1;";
                GameDatabaseCommandUtil.ExecuteNonQuery(busyCommand);
            }

            transaction = connection.BeginTransaction();
            using var lockCommand = connection.CreateCommand();
            lockCommand.Transaction = transaction;
            lockCommand.CommandText = "INSERT INTO lock_validation (value) VALUES ('held-lock');";
            GameDatabaseCommandUtil.ExecuteNonQuery(lockCommand);
        }

        private static void ReleaseSqliteWriteLock(
            ref SqliteConnection connection,
            ref SqliteTransaction transaction)
        {
            try
            {
                transaction?.Rollback();
            }
            catch
            {
            }

            transaction?.Dispose();
            connection?.Dispose();
            transaction = null;
            connection = null;
        }

        private static void HoldMySqlCharacterTableWriteLock(
            string connectionString,
            int playerId,
            out MySqlConnection connection,
            out MySqlTransaction transaction)
        {
            connection = new MySqlConnection(DatabaseConfig.NormalizeMySqlConnectionString(connectionString));
            connection.Open();
            using (var timeoutCommand = connection.CreateCommand())
            {
                timeoutCommand.CommandText = "SET SESSION innodb_lock_wait_timeout=1";
                GameDatabaseCommandUtil.ExecuteNonQuery(timeoutCommand);
            }

            using (var metadataTimeoutCommand = connection.CreateCommand())
            {
                metadataTimeoutCommand.CommandText = "SET SESSION lock_wait_timeout=1";
                GameDatabaseCommandUtil.ExecuteNonQuery(metadataTimeoutCommand);
            }

            transaction = null;
            using var lockCommand = connection.CreateCommand();
            lockCommand.CommandText = "LOCK TABLES TBL_CHARACTER WRITE";
            GameDatabaseCommandUtil.ExecuteNonQuery(lockCommand);
        }

        private static void ReleaseMySqlCharacterTableWriteLock(
            ref MySqlConnection connection,
            ref MySqlTransaction transaction)
        {
            try
            {
                transaction?.Rollback();
            }
            catch
            {
            }

            try
            {
                if (connection != null)
                {
                    using var command = connection.CreateCommand();
                    command.CommandText = "UNLOCK TABLES";
                    GameDatabaseCommandUtil.ExecuteNonQuery(command);
                }
            }
            catch
            {
            }

            transaction?.Dispose();
            connection?.Dispose();
            transaction = null;
            connection = null;
        }

        private static void DropTemporaryMySqlDatabase(string connectionString, string databaseName, Action<string> log)
        {
            if (string.IsNullOrWhiteSpace(databaseName) ||
                !databaseName.StartsWith("LyoMir2_", StringComparison.Ordinal))
            {
                log?.Invoke("[DBSaveDrain] 跳过 MySQL 临时库清理，库名不符合安全前缀: " + databaseName);
                return;
            }

            try
            {
                MySqlConnection.ClearAllPools();
                var builder = new MySqlConnectionStringBuilder(DatabaseConfig.NormalizeMySqlConnectionString(connectionString))
                {
                    Database = string.Empty,
                    Pooling = false
                };
                using var connection = new MySqlConnection(builder.ConnectionString);
                connection.Open();
                using var command = connection.CreateCommand();
                command.CommandText = "DROP DATABASE IF EXISTS `" + databaseName.Replace("`", "``") + "`";
                GameDatabaseCommandUtil.ExecuteNonQuery(command);
                log?.Invoke("[DBSaveDrain] 已清理临时 MySQL 数据库: " + databaseName);
            }
            catch (Exception ex)
            {
                log?.Invoke("[DBSaveDrain] 临时 MySQL 数据库清理失败: " + databaseName + " Error=" + ex.Message);
            }
        }

        private static void DeleteDirectoryWithRetry(string directory, Action<string> log)
        {
            if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
            {
                return;
            }

            Exception lastException = null;
            for (var attempt = 0; attempt < 5; attempt++)
            {
                try
                {
                    SqliteConnection.ClearAllPools();
                    Directory.Delete(directory, recursive: true);
                    return;
                }
                catch (Exception ex)
                {
                    lastException = ex;
                    Thread.Sleep(100);
                }
            }

            log?.Invoke("[DBSaveDrain] 清理真实 DBSvr 联调临时目录失败: " + lastException?.Message + " path=" + directory);
        }

        private static THumDataInfo CreateHumData(string account, string charName)
        {
            var result = new THumDataInfo();
            result.Header.sName = charName;
            result.Header.sAccount = account;
            result.Data.Initialization();
            result.Data.sAccount = account;
            result.Data.sCharName = charName;
            FillArray(result.Data.HumItems);
            FillArray(result.Data.BagItems);
            FillArray(result.Data.StorageItems);
            FillArray(result.Data.Magic);
            return result;
        }

        private static void FillArray<T>(T[] values) where T : class, new()
        {
            if (values == null)
            {
                return;
            }

            for (var i = 0; i < values.Length; i++)
            {
                values[i] ??= new T();
            }
        }

        private static int GetFreeTcpPort()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            try
            {
                return ((IPEndPoint)listener.LocalEndpoint).Port;
            }
            finally
            {
                listener.Stop();
            }
        }

        private sealed class FakeDbServer : IDisposable
        {
            private readonly int _port;
            private TcpListener _listener;
            private Task _serverTask;
            private Exception _exception;

            public FakeDbServer(int port)
            {
                _port = port;
            }

            public bool ReceivedSaveRequest { get; private set; }

            public string ReceivedAccount { get; private set; }

            public string ReceivedCharName { get; private set; }

            public void Start()
            {
                _listener = new TcpListener(IPAddress.Loopback, _port);
                _listener.Start();
                _serverTask = Task.Run(Run);
            }

            public void Stop()
            {
                try
                {
                    _listener?.Stop();
                }
                catch
                {
                }
            }

            public void WaitForRequest(TimeSpan timeout)
            {
                if (_serverTask == null || !_serverTask.Wait(timeout))
                {
                    throw new InvalidOperationException("假 DBSvr 等待保存请求超时。");
                }

                if (_exception != null)
                {
                    throw new InvalidOperationException("假 DBSvr 处理保存请求失败。", _exception);
                }
            }

            public void Dispose()
            {
                Stop();
            }

            private void Run()
            {
                try
                {
                    using var client = _listener.AcceptTcpClient();
                    var stream = client.GetStream();
                    var requestBytes = ReadRequestServerPacket(stream);
                    Require(
                        RequestServerPacket.TryRead(requestBytes, out RequestServerPacket requestPacket),
                        "假 DBSvr 无法解析 GameSvr 请求包。");

                    var serverPacket = ProtoBufDecoder.DeSerialize<ServerMessagePacket>(EDcode.DecodeBuff(requestPacket.Message));
                    Require(serverPacket != null && serverPacket.Ident == Grobal2.DB_SAVEHUMANRCD, "假 DBSvr 收到的不是角色保存请求。");

                    var savePacket = ProtoBufDecoder.DeSerialize<SaveHumDataPacket>(EDcode.DecodeBuff(requestPacket.Packet));
                    Require(savePacket != null, "假 DBSvr 无法解析角色保存请求体。");
                    ReceivedAccount = savePacket.sAccount;
                    ReceivedCharName = savePacket.sCharName;
                    ReceivedSaveRequest = true;

                    var response = BuildSaveHumanResponse(requestPacket.QueryId);
                    stream.Write(response, 0, response.Length);
                    stream.Flush();
                }
                catch (Exception ex)
                {
                    _exception = ex;
                }
            }

            private static byte[] ReadRequestServerPacket(NetworkStream stream)
            {
                stream.ReadTimeout = 2000;
                var header = ReadExact(stream, 5);
                var packetLength = BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(1, sizeof(int)));
                Require(packetLength >= 5, "GameSvr 请求包长度无效。");

                var result = new byte[packetLength];
                Buffer.BlockCopy(header, 0, result, 0, header.Length);
                var body = ReadExact(stream, packetLength - header.Length);
                Buffer.BlockCopy(body, 0, result, header.Length, body.Length);
                return result;
            }

            private static byte[] ReadExact(NetworkStream stream, int count)
            {
                var buffer = new byte[count];
                var offset = 0;
                while (offset < count)
                {
                    var read = stream.Read(buffer, offset, count - offset);
                    if (read <= 0)
                    {
                        throw new IOException("读取 GameSvr 请求包时连接已关闭。");
                    }

                    offset += read;
                }

                return buffer;
            }

            private static byte[] BuildSaveHumanResponse(int queryId)
            {
                var responsePacket = new RequestServerPacket
                {
                    QueryId = queryId,
                    Message = EDcode.EncodeBuffer(ProtoBufDecoder.Serialize(new ServerMessagePacket(Grobal2.DBR_SAVEHUMANRCD, 1, 0, 0, 0))),
                    Packet = Array.Empty<byte>()
                };

                var check = HUtil32.MakeLong(queryId ^ 170, responsePacket.Message.Length + responsePacket.Packet.Length + 6);
                Span<byte> checkBytes = stackalloc byte[sizeof(int)];
                BinaryPrimitives.WriteInt32LittleEndian(checkBytes, check);
                responsePacket.CheckKey = EDcode.EncodeBuffer(checkBytes);
                return responsePacket.GetBuffer();
            }
        }
    }
}
