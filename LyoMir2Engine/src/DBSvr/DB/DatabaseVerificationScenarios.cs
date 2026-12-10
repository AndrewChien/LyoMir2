using System;
using System.Collections;
using System.Collections.Specialized;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using DBSvr.DB.Schema;
using Microsoft.Data.Sqlite;
using MySqlConnector;
using SystemModule;
using SystemModule.Common;

namespace DBSvr
{
    internal static class DatabaseVerificationScenarios
    {
        private static readonly string[] RequiredSchemaTables =
        {
            "schema_version",
            "TBL_HUMRECORD",
            "TBL_CHARACTER",
            "TBL_ITEM",
            "TBL_CHARACTER_MAGIC",
            "TBL_LIMITED_HERO",
            "TBL_QUEST",
            "TBL_StdItems",
            "TBL_StdItemExtMeta",
            "TBL_StdItemExtStats",
            "TBL_Monsters",
            "TBL_Magics",
            "TBL_GOLDSALES",
            "TBL_MARKET_ASSET_TX",
            "TBL_NPC_PARCEL"
        };

        private static readonly string[] RequiredCharacterColumns =
        {
            "FLD_Gold",
            "FLD_GameGold",
            "FLD_GamePoint",
            "FLD_HairRgbActive",
            "FLD_HairColorRed",
            "FLD_HairColorGreen",
            "FLD_HairColorBlue"
        };

        private static readonly string[] RequiredItemColorColumns =
        {
            "FLD_COLORR",
            "FLD_COLORG",
            "FLD_COLORB"
        };

        private static readonly string[] RequiredItemWeaponAtomColumns =
        {
            "FLD_WEAPONATOMTYPE",
            "FLD_WEAPONATOMPOWER",
            "FLD_WEAPONMAGICTYPE"
        };

        private static readonly string[] RequiredStdItemColumns =
        {
            "InsuranceCurrency",
            "InsuranceGold"
        };

        private static readonly string[] RequiredGoldSalesColumns =
        {
            "MoneyType"
        };

        private static readonly string[] RequiredMarketAssetTransactionColumns =
        {
            "TransactionId",
            "PayloadHash",
            "Operation",
            "AppliedAt"
        };

        private static readonly string[] RequiredMySqlTransactionalTables =
        {
            "TBL_CHARACTER",
            "TBL_ITEM",
            "TBL_Storages",
            "TBL_CHARACTER_MAGIC",
            "TBL_QUEST",
            "TBL_LIMITED_HERO",
            "TBL_GOLDSALES",
            "TBL_MARKET_ASSET_TX"
        };

        private static readonly string[] RequiredStdItemExtMetaColumns =
        {
            "ReferenceRequiredType",
            "ReferenceRequiredAmount",
            "StartItem",
            "ClassBased",
            "LevelBased",
            "CanMine",
            "CanFastRun",
            "CanAwakening",
            "ShowGroupPickup",
            "GlobalDropNotify"
        };

        public static int ValidateEmptySchema(
            DatabaseProviderKind provider,
            string connectionString,
            string tempDirectory,
            Action<string> log)
        {
            log ??= _ => { };
            var temp = CreateTemporaryDatabase(provider, connectionString, tempDirectory, "empty_schema");
            try
            {
                log("[空库Schema自检] 开始: " + DatabaseConfig.DescribeProvider(provider.ToString(), temp.ConnectionString));
                using var connection = DatabaseConnectionFactory.CreateOpenConnection(provider, temp.ConnectionString);
                var dialect = SqlDialectFactory.Create(provider);
                var migrator = new SchemaMigrator(SchemaMigrator.CreateDefaultMigrations(dialect));
                migrator.ApplyPendingMigrations(connection, dialect);

                var missing = new List<string>();
                foreach (var table in RequiredSchemaTables)
                {
                    if (!TableExists(connection, dialect, table))
                    {
                        missing.Add(table);
                    }
                }

                if (missing.Count > 0)
                {
                    log("[空库Schema自检] 失败，缺少表: " + string.Join(", ", missing));
                    return 1;
                }

                var missingColumns = new List<string>();
                foreach (var column in RequiredCharacterColumns)
                {
                    if (!ColumnExists(connection, dialect, "TBL_CHARACTER", column))
                    {
                        missingColumns.Add("TBL_CHARACTER." + column);
                    }
                }

                foreach (var column in RequiredItemColorColumns)
                {
                    if (!ColumnExists(connection, dialect, "TBL_ITEM", column))
                    {
                        missingColumns.Add("TBL_ITEM." + column);
                    }

                    if (!ColumnExists(connection, dialect, "TBL_Storages", column))
                    {
                        missingColumns.Add("TBL_Storages." + column);
                    }
                }

                foreach (var column in RequiredItemWeaponAtomColumns)
                {
                    if (!ColumnExists(connection, dialect, "TBL_ITEM", column))
                    {
                        missingColumns.Add("TBL_ITEM." + column);
                    }

                    if (!ColumnExists(connection, dialect, "TBL_Storages", column))
                    {
                        missingColumns.Add("TBL_Storages." + column);
                    }
                }

                foreach (var column in RequiredStdItemColumns)
                {
                    if (!ColumnExists(connection, dialect, "TBL_StdItems", column))
                    {
                        missingColumns.Add("TBL_StdItems." + column);
                    }
                }

                foreach (var column in RequiredGoldSalesColumns)
                {
                    if (!ColumnExists(connection, dialect, "TBL_GOLDSALES", column))
                    {
                        missingColumns.Add("TBL_GOLDSALES." + column);
                    }
                }

                foreach (var column in RequiredMarketAssetTransactionColumns)
                {
                    if (!ColumnExists(connection, dialect, "TBL_MARKET_ASSET_TX", column))
                    {
                        missingColumns.Add("TBL_MARKET_ASSET_TX." + column);
                    }
                }

                foreach (var column in RequiredStdItemExtMetaColumns)
                {
                    if (!ColumnExists(connection, dialect, "TBL_StdItemExtMeta", column))
                    {
                        missingColumns.Add("TBL_StdItemExtMeta." + column);
                    }
                }

                if (provider == DatabaseProviderKind.MySql)
                {
                    foreach (string table in RequiredMySqlTransactionalTables)
                    {
                        if (!TableUsesInnoDb(connection, table))
                        {
                            missingColumns.Add(table + ".ENGINE=InnoDB");
                        }
                    }
                }

                if (missingColumns.Count > 0)
                {
                    log("[空库Schema自检] 失败，缺少列: " + string.Join(", ", missingColumns));
                    return 1;
                }

                var version = ReadScalarInt64(
                    connection,
                    "SELECT MAX(" + dialect.QuoteIdentifier("version") + ") FROM " + dialect.QuoteIdentifier("schema_version"));
                var tableCount = ReadUserTableCount(connection, dialect);
                log("[空库Schema自检] 通过: Provider="
                    + provider
                    + " SchemaVersion="
                    + version
                    + " Tables="
                    + tableCount);
                return 0;
            }
            catch (Exception ex)
            {
                log("[空库Schema自检] 失败。"
                    + DatabaseConfig.DescribeProvider(provider.ToString(), temp.ConnectionString)
                    + " Error="
                    + ex.Message);
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine(ex);
                Console.ResetColor();
                return 1;
            }
            finally
            {
                temp.Cleanup(log);
            }
        }

        public static int ValidateSqliteMySqlRoundtrip(
            string sqliteConnectionString,
            string mySqlConnectionString,
            string tempDirectory,
            Action<string> log)
        {
            log ??= _ => { };
            var tempMySql = CreateTemporaryDatabase(
                DatabaseProviderKind.MySql,
                mySqlConnectionString,
                tempDirectory,
                "migration_roundtrip");
            var tempSqlite = CreateTemporaryDatabase(
                DatabaseProviderKind.Sqlite,
                sqliteConnectionString,
                tempDirectory,
                "migration_roundtrip_back");

            try
            {
                log("[迁移自检] 开始 SQLite -> 临时 MySQL -> 临时 SQLite 往返验证。");
                log("[迁移自检] 源 SQLite: " + DatabaseConfig.DescribeProvider("Sqlite", sqliteConnectionString));
                log("[迁移自检] 临时 MySQL: " + DatabaseConfig.DescribeProvider("MySql", tempMySql.ConnectionString));

                MySqlToSqliteMigrator.MigrateSqliteToMySql(
                    sqliteConnectionString,
                    tempMySql.ConnectionString,
                    log,
                    overwriteMySqlTables: false);

                log("[迁移自检] 临时 MySQL -> 临时 SQLite: "
                    + DatabaseConfig.DescribeProvider("Sqlite", tempSqlite.ConnectionString));
                MySqlToSqliteMigrator.MigrateAllTables(
                    tempMySql.ConnectionString,
                    tempSqlite.ConnectionString,
                    log,
                    overwriteSqliteFile: true);

                log("[迁移自检] 通过: SQLite/MySQL 往返迁移行数与关键字段校验一致。");
                return 0;
            }
            catch (Exception ex)
            {
                log("[迁移自检] 失败: " + ex.Message);
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine(ex);
                Console.ResetColor();
                return 1;
            }
            finally
            {
                tempMySql.Cleanup(log);
                tempSqlite.Cleanup(log);
            }
        }

        public static int ValidatePlayDataRoundtrip(
            DatabaseProviderKind provider,
            string connectionString,
            string tempDirectory,
            Action<string> log)
        {
            log ??= _ => { };
            var temp = CreateTemporaryDatabase(provider, connectionString, tempDirectory, "play_data_roundtrip");
            var originalDbType = DBShare.DbType;
            var originalConnection = DBShare.DBConnection;
            var originalMySqlConnection = DBShare.MySqlConnectionString;
            var originalSqliteConnection = DBShare.SqliteConnectionString;

            try
            {
                log("[角色读写自检] 开始: " + DatabaseConfig.DescribeProvider(provider.ToString(), temp.ConnectionString));
                using (var connection = DatabaseConnectionFactory.CreateOpenConnection(provider, temp.ConnectionString))
                {
                    var dialect = SqlDialectFactory.Create(provider);
                    var migrator = new SchemaMigrator(SchemaMigrator.CreateDefaultMigrations(dialect));
                    migrator.ApplyPendingMigrations(connection, dialect);
                }

                DBShare.DbType = DatabaseConfig.NormalizeProviderName(provider.ToString());
                DBShare.DBConnection = temp.ConnectionString;
                if (provider == DatabaseProviderKind.Sqlite)
                {
                    DBShare.SqliteConnectionString = temp.ConnectionString;
                }
                else
                {
                    DBShare.MySqlConnectionString = temp.ConnectionString;
                }

                IPlayDataService playDataService = CreatePlayDataService(provider);
                RunPlayDataRoundtrip(provider, playDataService, CreatePlayRecordService(provider), log);
                RunMarketAssetTransactionRoundtrip(provider, playDataService, log);

                log("[角色读写自检] 通过: Provider="
                    + provider
                    + " 覆盖角色记录、角色主表、RGB 发色、能力、奖励属性、装备、背包、仓库、技能、任务、状态、受限英雄快照、查询角色、快速查找、按 ID 删除和按名称删除标记，以及市场资产事务的原子性和幂等性。");
                return 0;
            }
            catch (Exception ex)
            {
                log("[角色读写自检] 失败: "
                    + DatabaseConfig.DescribeProvider(provider.ToString(), temp.ConnectionString)
                    + " Error="
                    + ex.Message);
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine(ex);
                Console.ResetColor();
                return 1;
            }
            finally
            {
                DBShare.DbType = originalDbType;
                DBShare.DBConnection = originalConnection;
                DBShare.MySqlConnectionString = originalMySqlConnection;
                DBShare.SqliteConnectionString = originalSqliteConnection;
                temp.Cleanup(log);
            }
        }

        public static int ValidateConnectionFailureDiagnostics(
            DatabaseProviderKind provider,
            string connectionString,
            string tempDirectory,
            Action<string> log)
        {
            log ??= _ => { };
            var normalizedProviderBefore = DatabaseConfig.NormalizeProviderName(DBShare.DbType);
            var failingConnectionString = CreateFailingConnectionString(provider, connectionString, tempDirectory);
            try
            {
                log("[连接失败自检] 开始模拟连接失败: "
                    + DatabaseConfig.DescribeProvider(provider.ToString(), failingConnectionString));
                using var connection = DatabaseConnectionFactory.CreateOpenConnection(provider, failingConnectionString);
                log("[连接失败自检] 失败：预期连接失败，但连接成功。Provider=" + provider);
                return 1;
            }
            catch (Exception ex)
            {
                var normalizedProviderAfter = DatabaseConfig.NormalizeProviderName(DBShare.DbType);
                var providerUnchanged = string.Equals(
                    normalizedProviderBefore,
                    normalizedProviderAfter,
                    StringComparison.OrdinalIgnoreCase);
                log("[连接失败自检] 已捕获预期连接失败。 Provider="
                    + provider
                    + " ConfigProviderBefore="
                    + normalizedProviderBefore
                    + " ConfigProviderAfter="
                    + normalizedProviderAfter
                    + " ProviderUnchanged="
                    + providerUnchanged
                    + " Error="
                    + ex.Message);
                return providerUnchanged ? 0 : 1;
            }
        }

        public static int CleanupTemporaryMySqlDatabases(
            string mySqlConnectionString,
            Action<string> log)
        {
            log ??= _ => { };
            try
            {
                MySqlConnection.ClearAllPools();
                var builder = new MySqlConnectionStringBuilder(
                    DatabaseConfig.NormalizeMySqlConnectionString(mySqlConnectionString))
                {
                    Database = "information_schema",
                    Pooling = false
                };

                using var connection = new MySqlConnection(builder.ConnectionString);
                connection.Open();
                var databases = new List<string>();
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = "SELECT SCHEMA_NAME FROM INFORMATION_SCHEMA.SCHEMATA WHERE SCHEMA_NAME LIKE 'LyoMir2_%'";
                    using var reader = DatabaseCommandUtil.ExecuteReader(command);
                    while (reader.Read())
                    {
                        var name = Convert.ToString(reader[0]);
                        if (!string.IsNullOrWhiteSpace(name) &&
                            name.StartsWith("LyoMir2_", StringComparison.Ordinal))
                        {
                            databases.Add(name);
                        }
                    }
                }

                foreach (var database in databases)
                {
                    using var drop = connection.CreateCommand();
                    drop.CommandText = "DROP DATABASE IF EXISTS `" + database.Replace("`", "``") + "`";
                    DatabaseCommandUtil.ExecuteNonQuery(drop);
                    log("[数据库自检] 已清理临时 MySQL 数据库: " + database);
                }

                log("[数据库自检] 临时 MySQL 数据库清理完成: count=" + databases.Count);
                return 0;
            }
            catch (Exception ex)
            {
                log("[数据库自检] 临时 MySQL 数据库清理失败: " + ex.Message);
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine(ex);
                Console.ResetColor();
                return 1;
            }
        }

        private static IPlayDataService CreatePlayDataService(DatabaseProviderKind provider)
        {
            return provider == DatabaseProviderKind.Sqlite
                ? new SqlitePlayDataService()
                : new MySqlPlayDataService();
        }

        private static IPlayRecordService CreatePlayRecordService(DatabaseProviderKind provider)
        {
            return provider == DatabaseProviderKind.Sqlite
                ? new SqlitePlayRecordService()
                : new MySqlPlayRecordService();
        }

        private static void RunPlayDataRoundtrip(
            DatabaseProviderKind provider,
            IPlayDataService playDataService,
            IPlayRecordService recordService,
            Action<string> log)
        {
            var suffix = DateTime.Now.ToString("HHmmss", CultureInfo.InvariantCulture);
            var account = "codex_roundtrip_" + suffix;
            var charName = provider == DatabaseProviderKind.Sqlite
                ? "读写回归甲"
                : "读写回归乙";
            var created = CreateHumData(account, charName, phase: 1);

            recordService.LoadQuickList();
            playDataService.LoadQuickList();
            Require(recordService.Add(CreateHumRecord(account, charName, selectedId: 1)), "新增角色记录失败。");
            recordService.LoadQuickList();
            var recordId = recordService.Index(charName);
            Require(recordId > 0, "新增后无法从 IPlayRecordService.Index 找到角色记录。");

            var recordSuccess = false;
            var record = recordService.Get(recordId, ref recordSuccess);
            Require(recordSuccess, "无法读取新增角色记录。");
            RequireEqual(account, record.sAccount, "角色记录账号");
            RequireEqual(charName, record.sChrName, "角色记录角色名");
            RequireEqual(1, record.boSelected, "角色记录选择位");

            IList<TQuickID> accountChars = new List<TQuickID>();
            Require(recordService.FindByAccount(account, ref accountChars) == 1, "按账号查找角色数量不正确。");
            Require(recordService.ChrCountOfAccount(account) == 1, "账号角色数量不正确。");

            PlayDataSaveBatchMetrics.ResetForValidation();
            Require(playDataService.Add(ref created), "新增角色聚合数据失败。");
            AssertSaveBatchMetrics(PlayDataSaveBatchMetrics.Snapshot(), provider, "InsertCharacter");
            playDataService.LoadQuickList();
            var playerId = playDataService.Index(charName);
            Require(playerId > 0, "新增后无法从 IPlayDataService.Index 找到角色数据。");
            Require(playDataService.Count() == 1, "角色数据快速列表数量不正确。");

            var searchPrefix = charName.Substring(0, Math.Min(2, charName.Length));
            var dataFindMatches = new StringDictionary();
            Require(playDataService.Find(searchPrefix, dataFindMatches) == 1, "IPlayDataService.Find 前缀查找数量不正确。");
            Require(dataFindMatches.ContainsKey(charName), "IPlayDataService.Find 未返回新增角色。");
            RequireEqual(playerId.ToString(CultureInfo.InvariantCulture), dataFindMatches[charName], "IPlayDataService.Find 返回角色 ID");

            var noDataFindMatches = new StringDictionary();
            Require(playDataService.Find("不存在", noDataFindMatches) == 0, "IPlayDataService.Find 不存在前缀应返回 0。");

            var recordFindMatches = new ArrayList();
            Require(recordService.FindByName(searchPrefix, recordFindMatches) == 1, "IPlayRecordService.FindByName 前缀查找数量不正确。");
            Require(recordFindMatches[0] is TQuickID recordFind
                && string.Equals(recordFind.sChrName, charName, StringComparison.Ordinal)
                && recordFind.nIndex == recordId,
                "IPlayRecordService.FindByName 返回记录不正确。");

            var noRecordFindMatches = new ArrayList();
            Require(recordService.FindByName("不存在", noRecordFindMatches) == 0, "IPlayRecordService.FindByName 不存在前缀应返回 0。");

            var loaded = new THumDataInfo();
            Require(playDataService.Get(playerId, ref loaded) == playerId, "读取新增角色聚合数据失败。");
            AssertHumData(created, loaded, "新增读取");

            var query = new TQueryChr();
            Require(playDataService.GetQryChar(playerId, ref query) == playerId, "读取角色查询摘要失败。");
            RequireEqual(charName, query.sName, "查询摘要角色名");
            RequireEqual(created.Data.btJob, query.btJob, "查询摘要职业");
            RequireEqual(created.Data.Abil.Level, query.wLevel, "查询摘要等级");

            var updatedQuery = new TQueryChr
            {
                sName = charName,
                btJob = 2,
                btHair = 7,
                btSex = 1,
                wLevel = created.Data.Abil.Level
            };
            Require(playDataService.UpdateQryChar(playerId, updatedQuery), "更新查询摘要失败。");
            var requery = new TQueryChr();
            Require(playDataService.GetQryChar(playerId, ref requery) == playerId, "读取更新后的角色查询摘要失败。");
            RequireEqual(charName, requery.sName, "更新后查询摘要角色名");
            RequireEqual((byte)2, requery.btJob, "更新后查询摘要职业");
            RequireEqual((byte)1, requery.btSex, "更新后查询摘要性别");
            RequireEqual(created.Data.btHair, requery.btHair, "更新后查询摘要头发");
            RequireEqual(created.Data.Abil.Level, requery.wLevel, "更新后查询摘要等级");

            var updated = CreateHumData(account, charName, phase: 2);
            updated.Header.nSelectID = playerId;
            PlayDataSaveBatchMetrics.ResetForValidation();
            Require(playDataService.Update(playerId, ref updated), "更新角色聚合数据失败。");
            AssertSaveBatchMetrics(PlayDataSaveBatchMetrics.Snapshot(), provider, "UpdateCharacter");

            var reloaded = new THumDataInfo();
            Require(playDataService.Get(playerId, ref reloaded) == playerId, "读取更新后角色聚合数据失败。");
            AssertHumData(updated, reloaded, "更新读取");

            var byIdCharName = charName + "按ID删";
            var byIdCreated = CreateHumData(account, byIdCharName, phase: 3);
            Require(recordService.Add(CreateHumRecord(account, byIdCharName, selectedId: 3)), "新增按 ID 删除验证角色记录失败。");
            recordService.LoadQuickList();
            var byIdRecordId = recordService.Index(byIdCharName);
            Require(byIdRecordId > 0, "按 ID 删除验证角色记录无法索引。");

            Require(playDataService.Add(ref byIdCreated), "新增按 ID 删除验证角色聚合数据失败。");
            playDataService.LoadQuickList();
            var byIdPlayerId = playDataService.Index(byIdCharName);
            Require(byIdPlayerId > 0, "按 ID 删除验证角色聚合数据无法索引。");
            Require(playDataService.Delete(byIdPlayerId), "按 ID 删除角色聚合数据失败。");
            playDataService.LoadQuickList();
            Require(playDataService.Index(byIdCharName) < 0, "按 ID 删除后角色聚合数据快速索引仍存在。");
            var deletedByIdLoad = new THumDataInfo();
            Require(playDataService.Get(byIdPlayerId, ref deletedByIdLoad) == byIdPlayerId, "按 ID 删除标记后仍应允许按 ID 读取角色数据。");
            Require(deletedByIdLoad.Header.boDeleted, "按 ID 删除角色聚合数据后未设置删除标记。");
            Require(recordService.Delete(byIdCharName), "清理按 ID 删除验证角色记录失败。");
            recordService.LoadQuickList();

            var updatedRecord = CreateHumRecord(account, charName, selectedId: 2);
            Require(recordService.Update(recordId, ref updatedRecord), "更新角色记录失败。");
            recordService.LoadQuickList();
            recordSuccess = false;
            var reloadedRecord = recordService.Get(recordId, ref recordSuccess);
            Require(recordSuccess, "无法读取更新后的角色记录。");
            RequireEqual(2, reloadedRecord.boSelected, "更新后角色记录选择位");

            Require(playDataService.Delete(charName), "按角色名删除角色聚合数据失败。");
            playDataService.LoadQuickList();
            Require(playDataService.Index(charName) < 0, "删除角色聚合数据后快速索引仍存在。");
            var deletedLoad = new THumDataInfo();
            Require(playDataService.Get(playerId, ref deletedLoad) == playerId, "删除标记后仍应允许按 ID 读取角色数据。");
            Require(deletedLoad.Header.boDeleted, "删除角色聚合数据后未设置删除标记。");

            Require(recordService.Delete(charName), "按角色名删除角色记录失败。");
            recordService.LoadQuickList();
            Require(recordService.Index(charName) < 0, "删除角色记录后快速索引仍存在。");

            log("[角色读写自检] 数据一致: PlayerId="
                + playerId
                + " RecordId="
                + recordId
                + " Char="
                + charName
                + " Account="
                + account);
        }

        private static void RunMarketAssetTransactionRoundtrip(
            DatabaseProviderKind provider,
            IPlayDataService playDataService,
            Action<string> log)
        {
            string suffix = Guid.NewGuid().ToString("N").Substring(0, 8);
            string buyerName = "市场买家" + suffix;
            string sellerName = "市场卖家" + suffix;
            THumDataInfo buyer = CreateHumData("market_buyer_" + suffix, buyerName, phase: 4);
            THumDataInfo seller = CreateHumData("market_seller_" + suffix, sellerName, phase: 5);
            NormalizeMarketPacketSnapshot(buyer);
            NormalizeMarketPacketSnapshot(seller);
            buyer.Data.nGold = 5000;
            seller.Data.nGold = 100;

            Require(playDataService.Add(ref buyer), "新增市场事务买家失败。");
            Require(playDataService.Add(ref seller), "新增市场事务卖家失败。");
            playDataService.LoadQuickList();
            int buyerId = playDataService.Index(buyerName);
            int sellerId = playDataService.Index(sellerName);
            Require(buyerId > 0 && sellerId > 0, "市场事务角色无法建立快速索引。");

            buyer.Header.nSelectID = buyerId;
            seller.Header.nSelectID = sellerId;
            buyer.Data.nGold = 4000;
            seller.Data.nGold = 1100;
            const int transferredMakeIndex = 990001;
            buyer.Data.BagItems[30] = new TUserItem
            {
                MakeIndex = transferredMakeIndex,
                wIndex = 777,
                Dura = 800,
                DuraMax = 1000
            };

            var packet = new MarketAssetTransactionPacket
            {
                TransactionId = Guid.NewGuid().ToString("N"),
                CreatedUtcTicks = DateTime.UtcNow.Ticks,
                Operation = "DatabaseVerificationPurchase",
                Characters = new[]
                {
                    new MarketCharacterSnapshotPacket
                    {
                        Account = buyer.Header.sAccount,
                        CharacterName = buyerName,
                        HumanData = buyer
                    },
                    new MarketCharacterSnapshotPacket
                    {
                        Account = seller.Header.sAccount,
                        CharacterName = sellerName,
                        HumanData = seller
                    }
                },
                Listings = new[]
                {
                    new MarketListingSnapshotPacket
                    {
                        SellerName = sellerName,
                        BuyerName = buyerName,
                        SellDateTimeTicks = DateTime.Now.Ticks,
                        State = 2,
                        SellGold = 1000,
                        MoneyType = 0,
                        UseItemsJson = "[]"
                    }
                }
            };
            MarketAssetTransactionHash.Stamp(packet);
            string committedHash = packet.PayloadHash;

            SqlSaveResilience.ResetForValidation();
            try
            {
                for (var attempt = 0; attempt < 64; attempt++)
                {
                    Require(MarketAssetTransactionExecutor.Apply(packet), "市场事务重复提交失败: attempt=" + attempt);
                }

                AssertMarketTransactionState(
                    provider,
                    playDataService,
                    buyerId,
                    sellerId,
                    buyerName,
                    sellerName,
                    packet.TransactionId,
                    committedHash,
                    transferredMakeIndex);

                MarketAssetTransactionPacket tampered = CloneMarketPacket(packet);
                tampered.PayloadHash = new string('0', 64);
                RequireMarketTransactionRejected(tampered, "载荷被篡改但哈希未更新时应拒绝。");

                MarketAssetTransactionPacket conflicting = CloneMarketPacket(packet);
                conflicting.Operation = "ConflictingPayload";
                MarketAssetTransactionHash.Stamp(conflicting);
                RequireMarketTransactionRejected(conflicting, "同事务 ID 的不同载荷应拒绝。");

                MarketAssetTransactionPacket rollback = CloneMarketPacket(packet);
                rollback.TransactionId = Guid.NewGuid().ToString("N");
                rollback.Operation = "RollbackMissingSecondCharacter";
                rollback.Characters[0].HumanData.Data.nGold = 1;
                rollback.Characters[1].CharacterName = "不存在角色" + suffix;
                rollback.Characters[1].HumanData.Header.sName = rollback.Characters[1].CharacterName;
                rollback.Characters[1].HumanData.Data.sCharName = rollback.Characters[1].CharacterName;
                rollback.Listings = Array.Empty<MarketListingSnapshotPacket>();
                MarketAssetTransactionHash.Stamp(rollback);
                RequireMarketTransactionRejected(rollback, "第二角色不存在时整个市场事务应回滚。");

                AssertMarketTransactionState(
                    provider,
                    playDataService,
                    buyerId,
                    sellerId,
                    buyerName,
                    sellerName,
                    packet.TransactionId,
                    committedHash,
                    transferredMakeIndex);

                using IDbConnection connection = DatabaseConnectionFactory.CreateOpenConnection(provider, DBShare.DBConnection);
                RequireEqual(
                    0L,
                    ReadScalarInt64(
                        connection,
                        "SELECT COUNT(*) FROM TBL_MARKET_ASSET_TX WHERE TransactionId=@TransactionId",
                        ("@TransactionId", rollback.TransactionId)),
                    "回滚事务记录数");
            }
            finally
            {
                SqlSaveResilience.ResetForValidation();
            }

            log("[市场资产事务自检] 通过: Provider=" + provider
                + " 重复提交=64 同ID异载荷拒绝=True 双角色与市场原子回滚=True TransactionId="
                + packet.TransactionId);
        }

        private static void AssertMarketTransactionState(
            DatabaseProviderKind provider,
            IPlayDataService playDataService,
            int buyerId,
            int sellerId,
            string buyerName,
            string sellerName,
            string transactionId,
            string payloadHash,
            int transferredMakeIndex)
        {
            var loadedBuyer = new THumDataInfo();
            var loadedSeller = new THumDataInfo();
            Require(playDataService.Get(buyerId, ref loadedBuyer) == buyerId, "市场事务后读取买家失败。");
            Require(playDataService.Get(sellerId, ref loadedSeller) == sellerId, "市场事务后读取卖家失败。");
            RequireEqual(4000, loadedBuyer.Data.nGold, "市场事务买家金币");
            RequireEqual(1100, loadedSeller.Data.nGold, "市场事务卖家金币");
            RequireEqual(
                1,
                NonEmptyItems(loadedBuyer.Data.BagItems).Count(item => item.MakeIndex == transferredMakeIndex),
                "市场事务买家转移物品数量");

            using IDbConnection connection = DatabaseConnectionFactory.CreateOpenConnection(provider, DBShare.DBConnection);
            RequireEqual(
                1L,
                ReadScalarInt64(
                    connection,
                    "SELECT COUNT(*) FROM TBL_ITEM WHERE FLD_PLAYERID=@PlayerId AND FLD_MAKEINDEX=@MakeIndex",
                    ("@PlayerId", buyerId),
                    ("@MakeIndex", transferredMakeIndex)),
                "市场事务转移物品数据库行数");
            RequireEqual(1L, ReadScalarInt64(connection, "SELECT COUNT(*) FROM TBL_GOLDSALES"), "市场快照行数");
            RequireEqual(
                1L,
                ReadScalarInt64(
                    connection,
                    "SELECT COUNT(*) FROM TBL_GOLDSALES WHERE DealCharName=@SellerName AND BuyCharName=@BuyerName AND SellGold=1000",
                    ("@SellerName", sellerName),
                    ("@BuyerName", buyerName)),
                "市场快照目标行数");
            RequireEqual(
                1L,
                ReadScalarInt64(
                    connection,
                    "SELECT COUNT(*) FROM TBL_MARKET_ASSET_TX WHERE TransactionId=@TransactionId AND PayloadHash=@PayloadHash AND Operation=@Operation",
                    ("@TransactionId", transactionId),
                    ("@PayloadHash", payloadHash),
                    ("@Operation", "DatabaseVerificationPurchase")),
                "市场幂等事务记录数");
        }

        private static MarketAssetTransactionPacket CloneMarketPacket(MarketAssetTransactionPacket packet)
        {
            byte[] payload = ProtoBufDecoder.Serialize(packet);
            return ProtoBufDecoder.DeSerialize<MarketAssetTransactionPacket>(payload)
                ?? throw new InvalidOperationException("克隆市场事务载荷失败。");
        }

        private static void NormalizeMarketPacketSnapshot(THumDataInfo human)
        {
            for (var index = 0; index < human.Data.HumItems.Length; index++)
            {
                human.Data.HumItems[index] ??= new TUserItem();
            }

            for (var index = 0; index < human.Data.BagItems.Length; index++)
            {
                human.Data.BagItems[index] ??= new TUserItem();
            }

            for (var index = 0; index < human.Data.StorageItems.Length; index++)
            {
                human.Data.StorageItems[index] ??= new TUserItem();
            }

            for (var index = 0; index < human.Data.Magic.Length; index++)
            {
                human.Data.Magic[index] ??= new TMagicRcd();
            }
        }

        private static void RequireMarketTransactionRejected(MarketAssetTransactionPacket packet, string message)
        {
            try
            {
                MarketAssetTransactionExecutor.Apply(packet);
            }
            catch
            {
                SqlSaveResilience.ResetForValidation();
                return;
            }

            throw new InvalidOperationException(message);
        }

        private static HumRecordData CreateHumRecord(string account, string charName, byte selectedId)
        {
            return new HumRecordData
            {
                Header = new TRecordHeader
                {
                    sAccount = account,
                    sName = charName,
                    nSelectID = selectedId,
                    boDeleted = false
                },
                sAccount = account,
                sChrName = charName,
                boSelected = selectedId,
                boDeleted = false
            };
        }

        private static THumDataInfo CreateHumData(string account, string charName, int phase)
        {
            var result = new THumDataInfo();
            result.Data.Initialization();
            result.Header.sAccount = account;
            result.Header.sName = charName;
            result.Header.nSelectID = phase;
            result.Header.boDeleted = false;

            var data = result.Data;
            data.sAccount = account;
            data.sCharName = charName;
            data.sCurMap = phase == 1 ? "3" : "0";
            data.wCurX = (short)(330 + phase);
            data.wCurY = (short)(270 + phase);
            data.btDir = (byte)(phase + 2);
            data.btHair = (byte)(phase + 4);
            data.btHairColor = (byte)(phase + 6);
            data.boHairRgbColorActive = phase == 2;
            data.btHairColorRed = (byte)(20 + phase);
            data.btHairColorGreen = (byte)(40 + phase);
            data.btHairColorBlue = (byte)(60 + phase);
            data.btWearColor = (byte)(phase + 8);
            data.btSex = (byte)(phase % 2);
            data.btJob = (byte)(phase % 3);
            data.nGold = 10000 + phase;
            data.sHomeMap = "0";
            data.wHomeX = (short)(289 + phase);
            data.wHomeY = (short)(611 + phase);
            data.nGameGold = 100 + phase;
            data.nGamePoint = 200 + phase;
            data.nPayMentPoint = 300 + phase;
            data.nPKPoint = 4 + phase;
            data.btReLevel = (byte)(1 + phase);
            data.boLockLogon = phase == 2;
            data.nBonusPoint = 5 + phase;
            data.btCreditPoint = (byte)(6 + phase);
            data.nHungerStatus = 7 + phase;
            data.btAllowGroup = (byte)(phase == 1 ? 1 : 0);
            data.boAllowGroupReCall = phase == 2;
            data.boAllowGuildReCall = phase == 1;
            data.wGroupRcallTime = (short)(8 + phase);
            data.btAttatckMode = (byte)(9 + phase);
            data.btIncHealth = (byte)(10 + phase);
            data.btIncSpell = (byte)(11 + phase);
            data.btIncHealing = (byte)(12 + phase);
            data.btFightZoneDieCount = (byte)(13 + phase);
            data.boMaster = phase == 2;
            data.sMasterName = "师父" + phase.ToString(CultureInfo.InvariantCulture);
            data.sDearName = "伴侣" + phase.ToString(CultureInfo.InvariantCulture);
            data.sStoragePwd = "pwd" + phase.ToString(CultureInfo.InvariantCulture);
            data.dBodyLuck = 1.5 + phase;
            data.MarryCount = (byte)(phase + 1);

            data.Abil.Level = (ushort)(35 + phase);
            data.Abil.AC = 20 + phase;
            data.Abil.MAC = 22 + phase;
            data.Abil.DC = 30 + phase;
            data.Abil.MC = 40 + phase;
            data.Abil.SC = 50 + phase;
            data.Abil.HP = (ushort)(500 + phase);
            data.Abil.MP = (ushort)(400 + phase);
            data.Abil.MaxHP = (ushort)(650 + phase);
            data.Abil.MaxMP = (ushort)(550 + phase);
            data.Abil.Exp = 123456 + phase;
            data.Abil.MaxExp = 223456 + phase;
            data.Abil.Weight = (ushort)(60 + phase);
            data.Abil.MaxWeight = (ushort)(90 + phase);
            data.Abil.WearWeight = (ushort)(30 + phase);
            data.Abil.MaxWearWeight = (ushort)(70 + phase);
            data.Abil.HandWeight = (ushort)(25 + phase);
            data.Abil.MaxHandWeight = (ushort)(45 + phase);

            data.BonusAbil.AC = (ushort)(1 + phase);
            data.BonusAbil.MAC = (ushort)(2 + phase);
            data.BonusAbil.DC = (ushort)(3 + phase);
            data.BonusAbil.MC = (ushort)(4 + phase);
            data.BonusAbil.SC = (ushort)(5 + phase);
            data.BonusAbil.HP = (ushort)(6 + phase);
            data.BonusAbil.MP = (ushort)(7 + phase);
            data.BonusAbil.Hit = (byte)(8 + phase);
            data.BonusAbil.Speed = 9 + phase;
            data.BonusAbil.X2 = (byte)(10 + phase);

            for (var i = 0; i < data.wStatusTimeArr.Length; i++)
            {
                data.wStatusTimeArr[i] = (ushort)(phase * 100 + i);
            }

            for (var i = 0; i < data.QuestUnitOpen.Length; i++)
            {
                data.QuestUnitOpen[i] = (byte)((i + phase) % 255);
                data.QuestUnit[i] = (byte)((i + phase * 2) % 255);
                data.QuestFlag[i] = (byte)((i + phase * 3) % 255);
            }

            data.sDailyQuestState = "{\"ResetDate\":\"2026070" + phase + "\",\"Records\":[{\"Slot\":0,\"QuestId\":" + (100 + phase) + ",\"Status\":2,\"Pool\":\"100,101\",\"AssignedAt\":1,\"StartedAt\":2,\"CompletedAt\":0}]}";
            data.sScriptCommandState = "{\"DisabledLabels\":[\"@CONFIRM" + phase + "\"]}";

            PopulateBatchValidationRows(data, phase);
            data.LimitedHeroes = new[]
            {
                CreateLimitedHero("受限英雄" + phase.ToString(CultureInfo.InvariantCulture), phase)
            };
            return result;
        }

        private static void PopulateBatchValidationRows(THumInfoData data, int phase)
        {
            var makeIndexBase = 100000 + phase * 1000;
            var inventoryOrdinal = 0;
            for (var i = 0; i < data.HumItems.Length; i++)
            {
                inventoryOrdinal++;
                data.HumItems[i] = CreateItem(
                    makeIndexBase + inventoryOrdinal,
                    (ushort)(10 + inventoryOrdinal),
                    (ushort)(100 + inventoryOrdinal),
                    (ushort)(200 + inventoryOrdinal),
                    phase + inventoryOrdinal);
            }

            const int inventoryRowTarget = 40;
            for (var i = 0; inventoryOrdinal < inventoryRowTarget && i < data.BagItems.Length; i++)
            {
                inventoryOrdinal++;
                data.BagItems[i] = CreateItem(
                    makeIndexBase + inventoryOrdinal,
                    (ushort)(10 + inventoryOrdinal),
                    (ushort)(100 + inventoryOrdinal),
                    (ushort)(200 + inventoryOrdinal),
                    phase + inventoryOrdinal);
            }

            const int storageRowTarget = 40;
            for (var i = 0; i < storageRowTarget && i < data.StorageItems.Length; i++)
            {
                var ordinal = 100 + i;
                data.StorageItems[i] = CreateItem(
                    makeIndexBase + ordinal,
                    (ushort)(10 + ordinal),
                    (ushort)(100 + ordinal),
                    (ushort)(200 + ordinal),
                    phase + ordinal);
            }

            const int magicRowTarget = 32;
            for (var i = 0; i < magicRowTarget && i < data.Magic.Length; i++)
            {
                data.Magic[i] = new TMagicRcd
                {
                    wMagIdx = (ushort)(i + 1),
                    btLevel = (byte)((phase + i) % 4),
                    btKey = (byte)(65 + i),
                    nTranPoint = phase * 1000 + i
                };
            }
        }

        private static void AssertSaveBatchMetrics(
            PlayDataSaveBatchMetricsSnapshot metrics,
            DatabaseProviderKind provider,
            string operation)
        {
            Require(metrics.Sequence > 0, operation + " 未发布批量保存指标。");
            RequireEqual(provider, metrics.Provider, operation + " 指标数据库类型");
            RequireEqual(operation, metrics.Operation, operation + " 指标操作名");
            Require(metrics.TransactionCommitted, operation + " 事务未提交。");
            Require(metrics.RowCount >= 112, operation + " 批量行数不足，未覆盖多批次。实际=" + metrics.RowCount);
            Require(metrics.BatchCommandCount >= 8, operation + " 批命令数不足。实际=" + metrics.BatchCommandCount);
            RequireEqual(SqlBatchInsertExecutor.DefaultBatchSize, metrics.MaxBatchSize, operation + " 最大批大小");
            Require(metrics.PreparedCommandCount >= 5, operation + " prepared 命令数不足。实际=" + metrics.PreparedCommandCount);
            Require(metrics.ParameterReuseCount >= 3, operation + " 参数复用次数不足。实际=" + metrics.ParameterReuseCount);
            Require(metrics.TransactionDurationMilliseconds >= metrics.SqlDurationMilliseconds, operation + " 事务耗时小于批量 SQL 耗时。");
            Require(metrics.BatchSummary.Contains("TBL_ITEM:rows=40/commands=3/max=16", StringComparison.Ordinal), operation + " 缺少物品批量摘要。");
            Require(metrics.BatchSummary.Contains("TBL_Storages:rows=40/commands=3/max=16", StringComparison.Ordinal), operation + " 缺少仓库批量摘要。");
            Require(metrics.BatchSummary.Contains("TBL_CHARACTER_MAGIC:rows=32/commands=2/max=16", StringComparison.Ordinal), operation + " 缺少技能批量摘要。");
        }
        private static TLimitedHeroData CreateLimitedHero(string heroName, int phase)
        {
            var hero = new TLimitedHeroData
            {
                Slot = 0,
                sHeroName = heroName,
                boSealed = phase % 2 == 0,
                sMapName = phase == 1 ? "3" : "0",
                wCurrX = (short)(20 + phase),
                wCurrY = (short)(30 + phase),
                btDir = (byte)(phase + 1),
                btSex = (byte)(phase % 2),
                btJob = (byte)(phase % 3),
                UpdatedUtcTicks = DateTime.UtcNow.Ticks
            };
            hero.Abil.Level = (ushort)(40 + phase);
            hero.Abil.HP = (ushort)(300 + phase);
            hero.Abil.MP = (ushort)(200 + phase);
            hero.Abil.MaxHP = (ushort)(350 + phase);
            hero.Abil.MaxMP = (ushort)(250 + phase);
            hero.WAbil = new TAbility
            {
                Level = hero.Abil.Level,
                HP = hero.Abil.HP,
                MP = hero.Abil.MP,
                MaxHP = hero.Abil.MaxHP,
                MaxMP = hero.Abil.MaxMP
            };
            hero.HumItems[0] = CreateItem(300000 + phase * 10 + 1, (ushort)(80 + phase), 111, 211, phase + 10);
            hero.BagItems[0] = CreateItem(300000 + phase * 10 + 2, (ushort)(90 + phase), 112, 212, phase + 11);
            hero.Magic[0] = new TMagicRcd
            {
                wMagIdx = (ushort)(20 + phase),
                btLevel = (byte)(1 + phase),
                btKey = (byte)(75 + phase),
                nTranPoint = 5000 + phase
            };
            return hero;
        }

        private static TUserItem CreateItem(int makeIndex, ushort stdIndex, ushort dura, ushort duraMax, int seed)
        {
            var item = new TUserItem
            {
                MakeIndex = makeIndex,
                wIndex = stdIndex,
                Dura = dura,
                DuraMax = duraMax,
                ColorR = (byte)((seed + 31) % 255),
                ColorG = (byte)((seed + 63) % 255),
                ColorB = (byte)((seed + 95) % 255),
                WeaponAtomType = (byte)((seed + 3) % 255),
                WeaponAtomPower = (byte)((seed + 5) % 255),
                WeaponMagicType = (byte)((seed + 7) % 255)
            };
            for (var i = 0; i < item.btValue.Length; i++)
            {
                item.btValue[i] = (byte)((seed + i) % 255);
            }

            return item;
        }

        private static void AssertHumData(THumDataInfo expected, THumDataInfo actual, string stage)
        {
            Require(actual != null, stage + " 实际角色数据为空。");
            Require(actual.Data != null, stage + " 实际角色 Data 为空。");
            Require(actual.Header != null, stage + " 实际角色 Header 为空。");

            var e = expected.Data;
            var a = actual.Data;
            RequireEqual(expected.Header.sName, actual.Header.sName, stage + " Header.sName");
            RequireEqual(e.sAccount, a.sAccount, stage + " sAccount");
            RequireEqual(e.sCharName, a.sCharName, stage + " sCharName");
            RequireEqual(e.sCurMap, a.sCurMap, stage + " sCurMap");
            RequireEqual(e.wCurX, a.wCurX, stage + " wCurX");
            RequireEqual(e.wCurY, a.wCurY, stage + " wCurY");
            RequireEqual(e.btDir, a.btDir, stage + " btDir");
            RequireEqual(e.btHair, a.btHair, stage + " btHair");
            RequireEqual(e.btHairColor, a.btHairColor, stage + " btHairColor");
            RequireEqual(e.boHairRgbColorActive, a.boHairRgbColorActive, stage + " boHairRgbColorActive");
            RequireEqual(e.btHairColorRed, a.btHairColorRed, stage + " btHairColorRed");
            RequireEqual(e.btHairColorGreen, a.btHairColorGreen, stage + " btHairColorGreen");
            RequireEqual(e.btHairColorBlue, a.btHairColorBlue, stage + " btHairColorBlue");
            RequireEqual(e.btWearColor, a.btWearColor, stage + " btWearColor");
            RequireEqual(e.btSex, a.btSex, stage + " btSex");
            RequireEqual(e.btJob, a.btJob, stage + " btJob");
            RequireEqual(e.nGold, a.nGold, stage + " nGold");
            RequireEqual(e.sHomeMap, a.sHomeMap, stage + " sHomeMap");
            RequireEqual(e.wHomeX, a.wHomeX, stage + " wHomeX");
            RequireEqual(e.wHomeY, a.wHomeY, stage + " wHomeY");
            RequireEqual(e.nGameGold, a.nGameGold, stage + " nGameGold");
            RequireEqual(e.nGamePoint, a.nGamePoint, stage + " nGamePoint");
            RequireEqual(e.nPayMentPoint, a.nPayMentPoint, stage + " nPayMentPoint");
            RequireEqual(e.nPKPoint, a.nPKPoint, stage + " nPKPoint");
            RequireEqual(e.btReLevel, a.btReLevel, stage + " btReLevel");
            RequireEqual(e.boLockLogon, a.boLockLogon, stage + " boLockLogon");
            RequireEqual(e.nBonusPoint, a.nBonusPoint, stage + " nBonusPoint");
            RequireEqual(e.btCreditPoint, a.btCreditPoint, stage + " btCreditPoint");
            RequireEqual(e.nHungerStatus, a.nHungerStatus, stage + " nHungerStatus");
            RequireEqual(e.btAllowGroup, a.btAllowGroup, stage + " btAllowGroup");
            RequireEqual(e.boAllowGroupReCall, a.boAllowGroupReCall, stage + " boAllowGroupReCall");
            RequireEqual(e.boAllowGuildReCall, a.boAllowGuildReCall, stage + " boAllowGuildReCall");
            RequireEqual(e.wGroupRcallTime, a.wGroupRcallTime, stage + " wGroupRcallTime");
            RequireEqual(e.btAttatckMode, a.btAttatckMode, stage + " btAttatckMode");
            RequireEqual(e.btIncHealth, a.btIncHealth, stage + " btIncHealth");
            RequireEqual(e.btIncSpell, a.btIncSpell, stage + " btIncSpell");
            RequireEqual(e.btIncHealing, a.btIncHealing, stage + " btIncHealing");
            RequireEqual(e.btFightZoneDieCount, a.btFightZoneDieCount, stage + " btFightZoneDieCount");
            RequireEqual(e.boMaster, a.boMaster, stage + " boMaster");
            RequireEqual(e.sMasterName, a.sMasterName, stage + " sMasterName");
            RequireEqual(e.sDearName, a.sDearName, stage + " sDearName");
            RequireEqual(e.sStoragePwd, a.sStoragePwd, stage + " sStoragePwd");
            RequireEqual(e.dBodyLuck, a.dBodyLuck, stage + " dBodyLuck");
            RequireEqual(e.MarryCount, a.MarryCount, stage + " MarryCount");

            AssertAbility(e.Abil, a.Abil, stage);
            AssertBonusAbility(e.BonusAbil, a.BonusAbil, stage);
            AssertArray(e.wStatusTimeArr, a.wStatusTimeArr, stage + " 状态数组");
            AssertArray(e.QuestUnitOpen, a.QuestUnitOpen, stage + " 任务开启数组");
            AssertArray(e.QuestUnit, a.QuestUnit, stage + " 任务完成数组");
            AssertArray(e.QuestFlag, a.QuestFlag, stage + " 任务状态数组");
            RequireEqual(e.sDailyQuestState, a.sDailyQuestState, stage + " 每日任务状态");
            RequireEqual(e.sScriptCommandState, a.sScriptCommandState, stage + " 脚本命令状态");
            AssertItems(NonEmptyItems(e.HumItems), NonEmptyItems(a.HumItems), stage + " 装备");
            AssertItems(NonEmptyItems(e.BagItems), NonEmptyItems(a.BagItems), stage + " 背包");
            AssertItems(NonEmptyItems(e.StorageItems), NonEmptyItems(a.StorageItems), stage + " 仓库");
            AssertMagics(NonEmptyMagics(e.Magic), NonEmptyMagics(a.Magic), stage + " 技能");
            AssertLimitedHeroes(e.LimitedHeroes, a.LimitedHeroes, stage + " 受限英雄");
        }

        private static void AssertAbility(TAbility expected, TAbility actual, string stage)
        {
            Require(actual != null, stage + " 能力为空。");
            RequireEqual(expected.Level, actual.Level, stage + " Level");
            RequireEqual(expected.AC, actual.AC, stage + " AC");
            RequireEqual(expected.MAC, actual.MAC, stage + " MAC");
            RequireEqual(expected.DC, actual.DC, stage + " DC");
            RequireEqual(expected.MC, actual.MC, stage + " MC");
            RequireEqual(expected.SC, actual.SC, stage + " SC");
            RequireEqual(expected.HP, actual.HP, stage + " HP");
            RequireEqual(expected.MP, actual.MP, stage + " MP");
            RequireEqual(expected.MaxHP, actual.MaxHP, stage + " MaxHP");
            RequireEqual(expected.MaxMP, actual.MaxMP, stage + " MaxMP");
            RequireEqual(expected.Exp, actual.Exp, stage + " Exp");
            RequireEqual(expected.MaxExp, actual.MaxExp, stage + " MaxExp");
            RequireEqual(expected.Weight, actual.Weight, stage + " Weight");
            RequireEqual(expected.MaxWeight, actual.MaxWeight, stage + " MaxWeight");
            RequireEqual(expected.WearWeight, actual.WearWeight, stage + " WearWeight");
            RequireEqual(expected.MaxWearWeight, actual.MaxWearWeight, stage + " MaxWearWeight");
            RequireEqual(expected.HandWeight, actual.HandWeight, stage + " HandWeight");
            RequireEqual(expected.MaxHandWeight, actual.MaxHandWeight, stage + " MaxHandWeight");
        }

        private static void AssertBonusAbility(TNakedAbility expected, TNakedAbility actual, string stage)
        {
            Require(actual != null, stage + " 奖励属性为空。");
            RequireEqual(expected.AC, actual.AC, stage + " Bonus AC");
            RequireEqual(expected.MAC, actual.MAC, stage + " Bonus MAC");
            RequireEqual(expected.DC, actual.DC, stage + " Bonus DC");
            RequireEqual(expected.MC, actual.MC, stage + " Bonus MC");
            RequireEqual(expected.SC, actual.SC, stage + " Bonus SC");
            RequireEqual(expected.HP, actual.HP, stage + " Bonus HP");
            RequireEqual(expected.MP, actual.MP, stage + " Bonus MP");
            RequireEqual(expected.Hit, actual.Hit, stage + " Bonus Hit");
            RequireEqual(expected.Speed, actual.Speed, stage + " Bonus Speed");
            RequireEqual(expected.X2, actual.X2, stage + " Bonus X2");
        }

        private static void AssertItems(IReadOnlyList<TUserItem> expected, IReadOnlyList<TUserItem> actual, string stage)
        {
            RequireEqual(expected.Count, actual.Count, stage + " 数量");
            for (var i = 0; i < expected.Count; i++)
            {
                RequireEqual(expected[i].MakeIndex, actual[i].MakeIndex, stage + "[" + i + "] MakeIndex");
                RequireEqual(expected[i].wIndex, actual[i].wIndex, stage + "[" + i + "] wIndex");
                RequireEqual(expected[i].Dura, actual[i].Dura, stage + "[" + i + "] Dura");
                RequireEqual(expected[i].DuraMax, actual[i].DuraMax, stage + "[" + i + "] DuraMax");
                RequireEqual(expected[i].ColorR, actual[i].ColorR, stage + "[" + i + "] ColorR");
                RequireEqual(expected[i].ColorG, actual[i].ColorG, stage + "[" + i + "] ColorG");
                RequireEqual(expected[i].ColorB, actual[i].ColorB, stage + "[" + i + "] ColorB");
                RequireEqual(expected[i].WeaponAtomType, actual[i].WeaponAtomType, stage + "[" + i + "] WeaponAtomType");
                RequireEqual(expected[i].WeaponAtomPower, actual[i].WeaponAtomPower, stage + "[" + i + "] WeaponAtomPower");
                RequireEqual(expected[i].WeaponMagicType, actual[i].WeaponMagicType, stage + "[" + i + "] WeaponMagicType");
                AssertArray(expected[i].btValue, actual[i].btValue, stage + "[" + i + "] btValue");
            }
        }

        private static void AssertMagics(IReadOnlyList<TMagicRcd> expected, IReadOnlyList<TMagicRcd> actual, string stage)
        {
            RequireEqual(expected.Count, actual.Count, stage + " 数量");
            for (var i = 0; i < expected.Count; i++)
            {
                RequireEqual(expected[i].wMagIdx, actual[i].wMagIdx, stage + "[" + i + "] wMagIdx");
                RequireEqual(expected[i].btLevel, actual[i].btLevel, stage + "[" + i + "] btLevel");
                RequireEqual(expected[i].btKey, actual[i].btKey, stage + "[" + i + "] btKey");
                RequireEqual(expected[i].nTranPoint, actual[i].nTranPoint, stage + "[" + i + "] nTranPoint");
            }
        }

        private static void AssertLimitedHeroes(TLimitedHeroData[] expected, TLimitedHeroData[] actual, string stage)
        {
            expected ??= Array.Empty<TLimitedHeroData>();
            actual ??= Array.Empty<TLimitedHeroData>();
            RequireEqual(expected.Length, actual.Length, stage + " 数量");
            for (var i = 0; i < expected.Length; i++)
            {
                RequireEqual(expected[i].Slot, actual[i].Slot, stage + "[" + i + "] Slot");
                RequireEqual(expected[i].sHeroName, actual[i].sHeroName, stage + "[" + i + "] HeroName");
                RequireEqual(expected[i].boSealed, actual[i].boSealed, stage + "[" + i + "] Sealed");
                RequireEqual(expected[i].btJob, actual[i].btJob, stage + "[" + i + "] Job");
                RequireEqual(expected[i].Abil.Level, actual[i].Abil.Level, stage + "[" + i + "] Level");
                RequireEqual(expected[i].nLegacyHeroBagSize, actual[i].nLegacyHeroBagSize, stage + "[" + i + "] LegacyBagSize");
                RequireEqual(expected[i].nLegacyHeroBagCapacity, actual[i].nLegacyHeroBagCapacity, stage + "[" + i + "] LegacyBagCapacity");
                RequireEqual(expected[i].nLegacyHeroUseItemSlotCount, actual[i].nLegacyHeroUseItemSlotCount, stage + "[" + i + "] LegacyUseItemSlotCount");
                RequireEqual(expected[i].nLegacyHeroMagicCapacity, actual[i].nLegacyHeroMagicCapacity, stage + "[" + i + "] LegacyMagicCapacity");
                RequireEqual(expected[i].nLegacyHeroMakeIndexOffset, actual[i].nLegacyHeroMakeIndexOffset, stage + "[" + i + "] LegacyMakeIndexOffset");
                RequireEqual(expected[i].nLegacyHeroSaveMakeIndexOffset, actual[i].nLegacyHeroSaveMakeIndexOffset, stage + "[" + i + "] LegacySaveMakeIndexOffset");
                AssertItems(NonEmptyItems(expected[i].HumItems), NonEmptyItems(actual[i].HumItems), stage + "[" + i + "] 装备");
                AssertItems(NonEmptyItems(expected[i].BagItems), NonEmptyItems(actual[i].BagItems), stage + "[" + i + "] 背包");
                AssertMagics(NonEmptyMagics(expected[i].Magic), NonEmptyMagics(actual[i].Magic), stage + "[" + i + "] 技能");
            }
        }

        private static IReadOnlyList<TUserItem> NonEmptyItems(TUserItem[] items)
        {
            return items == null
                ? Array.Empty<TUserItem>()
                : items.Where(item => item != null && item.MakeIndex > 0 && item.wIndex > 0)
                    .OrderBy(item => item.MakeIndex)
                    .ToArray();
        }

        private static IReadOnlyList<TMagicRcd> NonEmptyMagics(TMagicRcd[] magics)
        {
            return magics == null
                ? Array.Empty<TMagicRcd>()
                : magics.Where(magic => magic != null && magic.wMagIdx > 0)
                    .OrderBy(magic => magic.wMagIdx)
                    .ToArray();
        }

        private static void AssertArray(byte[] expected, byte[] actual, string label)
        {
            expected ??= Array.Empty<byte>();
            actual ??= Array.Empty<byte>();
            RequireEqual(expected.Length, actual.Length, label + " 长度");
            for (var i = 0; i < expected.Length; i++)
            {
                if (expected[i] != actual[i])
                {
                    throw new InvalidOperationException(label + "[" + i + "] 不一致。Expected=" + expected[i] + " Actual=" + actual[i]);
                }
            }
        }

        private static void AssertArray(ushort[] expected, ushort[] actual, string label)
        {
            expected ??= Array.Empty<ushort>();
            actual ??= Array.Empty<ushort>();
            RequireEqual(expected.Length, actual.Length, label + " 长度");
            for (var i = 0; i < expected.Length; i++)
            {
                if (expected[i] != actual[i])
                {
                    throw new InvalidOperationException(label + "[" + i + "] 不一致。Expected=" + expected[i] + " Actual=" + actual[i]);
                }
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        private static void RequireEqual<T>(T expected, T actual, string label)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
            {
                throw new InvalidOperationException(label + " 不一致。Expected=" + expected + " Actual=" + actual);
            }
        }

        private static TemporaryDatabase CreateTemporaryDatabase(
            DatabaseProviderKind provider,
            string connectionString,
            string tempDirectory,
            string purpose)
        {
            var root = ResolveTempDirectory(tempDirectory);
            Directory.CreateDirectory(root);
            var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
            var token = Guid.NewGuid().ToString("N").Substring(0, 8);
            var safePurpose = string.IsNullOrWhiteSpace(purpose) ? "verify" : purpose.Trim().Replace('-', '_');

            if (provider == DatabaseProviderKind.Sqlite)
            {
                var fileName = "lyomir2_" + safePurpose + "_" + stamp + "_" + token + ".db";
                var filePath = Path.Combine(root, fileName);
                var builder = new SqliteConnectionStringBuilder
                {
                    DataSource = filePath,
                    Cache = SqliteCacheMode.Shared,
                    Mode = SqliteOpenMode.ReadWriteCreate
                };
                return TemporaryDatabase.ForSqlite(builder.ConnectionString, filePath);
            }

            var mysqlBuilder = new MySqlConnectionStringBuilder(
                DatabaseConfig.NormalizeMySqlConnectionString(connectionString));
            var databaseName = "LyoMir2_" + safePurpose + "_" + stamp + "_" + token;
            mysqlBuilder.Database = databaseName;
            return TemporaryDatabase.ForMySql(mysqlBuilder.ConnectionString, databaseName);
        }

        private static string ResolveTempDirectory(string tempDirectory)
        {
            return string.IsNullOrWhiteSpace(tempDirectory)
                ? Path.Combine(Path.GetTempPath(), "LyoMir2DbVerify")
                : Path.GetFullPath(tempDirectory);
        }

        private static string CreateFailingConnectionString(
            DatabaseProviderKind provider,
            string connectionString,
            string tempDirectory)
        {
            if (provider == DatabaseProviderKind.Sqlite)
            {
                var missingDir = Path.Combine(ResolveTempDirectory(tempDirectory), "__missing_db_dir__");
                var builder = new SqliteConnectionStringBuilder
                {
                    DataSource = Path.Combine(missingDir, "missing.db"),
                    Mode = SqliteOpenMode.ReadOnly
                };
                return builder.ConnectionString;
            }

            var mysqlBuilder = new MySqlConnectionStringBuilder(
                DatabaseConfig.NormalizeMySqlConnectionString(connectionString))
            {
                Server = "127.0.0.1",
                Port = 1,
                ConnectionTimeout = 1
            };
            return mysqlBuilder.ConnectionString;
        }

        private static bool TableExists(IDbConnection connection, ISqlDialect dialect, string tableName)
        {
            using var command = connection.CreateCommand();
            if (dialect.Provider == DatabaseProviderKind.Sqlite)
            {
                command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name=@tableName";
            }
            else
            {
                command.CommandText =
                    "SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = DATABASE() AND TABLE_TYPE='BASE TABLE' AND TABLE_NAME=@tableName";
            }

            DatabaseCommandUtil.AddParameter(command, "@tableName", tableName);
            return Convert.ToInt64(DatabaseCommandUtil.ExecuteScalar(command), CultureInfo.InvariantCulture) > 0;
        }

        private static bool ColumnExists(IDbConnection connection, ISqlDialect dialect, string tableName, string columnName)
        {
            if (dialect.Provider == DatabaseProviderKind.Sqlite)
            {
                using var command = connection.CreateCommand();
                command.CommandText = "PRAGMA table_info(" + dialect.QuoteIdentifier(tableName) + ")";
                using var reader = DatabaseCommandUtil.ExecuteReader(command);
                while (reader.Read())
                {
                    var name = Convert.ToString(reader["name"], CultureInfo.InvariantCulture);
                    if (string.Equals(name, columnName, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }

                return false;
            }

            using (var command = connection.CreateCommand())
            {
                command.CommandText =
                    "SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME=@tableName AND COLUMN_NAME=@columnName";
                DatabaseCommandUtil.AddParameter(command, "@tableName", tableName);
                DatabaseCommandUtil.AddParameter(command, "@columnName", columnName);
                return Convert.ToInt64(DatabaseCommandUtil.ExecuteScalar(command), CultureInfo.InvariantCulture) > 0;
            }
        }

        private static bool TableUsesInnoDb(IDbConnection connection, string tableName)
        {
            using var command = connection.CreateCommand();
            command.CommandText =
                "SELECT ENGINE FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME=@tableName";
            DatabaseCommandUtil.AddParameter(command, "@tableName", tableName);
            string engine = Convert.ToString(DatabaseCommandUtil.ExecuteScalar(command), CultureInfo.InvariantCulture);
            return string.Equals(engine, "InnoDB", StringComparison.OrdinalIgnoreCase);
        }

        private static long ReadUserTableCount(IDbConnection connection, ISqlDialect dialect)
        {
            using var command = connection.CreateCommand();
            command.CommandText = dialect.Provider == DatabaseProviderKind.Sqlite
                ? "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%'"
                : "SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA = DATABASE() AND TABLE_TYPE='BASE TABLE'";
            return Convert.ToInt64(DatabaseCommandUtil.ExecuteScalar(command), CultureInfo.InvariantCulture);
        }

        private static long ReadScalarInt64(
            IDbConnection connection,
            string sql,
            params (string Name, object Value)[] parameters)
        {
            using var command = connection.CreateCommand();
            command.CommandText = sql;
            foreach ((string name, object parameterValue) in parameters)
            {
                DatabaseCommandUtil.AddParameter(command, name, parameterValue);
            }

            var scalarValue = DatabaseCommandUtil.ExecuteScalar(command);
            return scalarValue == null || scalarValue is DBNull ? 0 : Convert.ToInt64(scalarValue, CultureInfo.InvariantCulture);
        }

        private sealed class TemporaryDatabase
        {
            private TemporaryDatabase(
                DatabaseProviderKind provider,
                string connectionString,
                string sqliteFilePath,
                string mySqlDatabaseName)
            {
                Provider = provider;
                ConnectionString = connectionString;
                SqliteFilePath = sqliteFilePath;
                MySqlDatabaseName = mySqlDatabaseName;
            }

            public DatabaseProviderKind Provider { get; }

            public string ConnectionString { get; }

            private string SqliteFilePath { get; }

            private string MySqlDatabaseName { get; }

            public static TemporaryDatabase ForSqlite(string connectionString, string sqliteFilePath)
            {
                return new TemporaryDatabase(DatabaseProviderKind.Sqlite, connectionString, sqliteFilePath, null);
            }

            public static TemporaryDatabase ForMySql(string connectionString, string databaseName)
            {
                return new TemporaryDatabase(DatabaseProviderKind.MySql, connectionString, null, databaseName);
            }

            public void Cleanup(Action<string> log)
            {
                log ??= _ => { };
                if (Provider == DatabaseProviderKind.Sqlite)
                {
                    DeleteSqliteFile(SqliteFilePath, log);
                    return;
                }

                DropMySqlDatabase(ConnectionString, MySqlDatabaseName, log);
            }

            private static void DeleteSqliteFile(string sqliteFilePath, Action<string> log)
            {
                if (string.IsNullOrWhiteSpace(sqliteFilePath))
                {
                    return;
                }

                SqliteConnection.ClearAllPools();
                foreach (var path in new[] { sqliteFilePath, sqliteFilePath + "-wal", sqliteFilePath + "-shm" })
                {
                    for (var attempt = 0; attempt < 5; attempt++)
                    {
                        try
                        {
                            if (!File.Exists(path))
                            {
                                break;
                            }

                            File.Delete(path);
                            break;
                        }
                        catch (Exception ex)
                        {
                            if (attempt == 4)
                            {
                                log("[数据库自检] 临时 SQLite 文件清理失败: " + path + " Error=" + ex.Message);
                            }
                            else
                            {
                                System.Threading.Thread.Sleep(100);
                                SqliteConnection.ClearAllPools();
                            }
                        }
                    }
                }
            }

            private static void DropMySqlDatabase(string connectionString, string databaseName, Action<string> log)
            {
                if (string.IsNullOrWhiteSpace(databaseName) ||
                    !databaseName.StartsWith("LyoMir2_", StringComparison.Ordinal))
                {
                    log("[数据库自检] 跳过 MySQL 清理，临时库名不符合安全前缀: " + databaseName);
                    return;
                }

                try
                {
                    MySqlConnection.ClearAllPools();
                    var builder = new MySqlConnectionStringBuilder(connectionString)
                    {
                        Database = string.Empty,
                        Pooling = false
                    };
                    using var connection = new MySqlConnection(builder.ConnectionString);
                    connection.Open();
                    using var command = connection.CreateCommand();
                    command.CommandText = "DROP DATABASE IF EXISTS `" + databaseName.Replace("`", "``") + "`";
                    DatabaseCommandUtil.ExecuteNonQuery(command);
                    log("[数据库自检] 已清理临时 MySQL 数据库: " + databaseName);
                }
                catch (Exception ex)
                {
                    log("[数据库自检] 临时 MySQL 数据库清理失败: "
                        + databaseName
                        + " Error="
                        + ex.Message);
                }
            }
        }
    }
}
