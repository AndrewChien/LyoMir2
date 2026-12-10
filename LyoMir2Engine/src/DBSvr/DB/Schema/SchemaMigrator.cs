using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace DBSvr.DB.Schema
{
    internal sealed class SchemaMigrator
    {
        private readonly IReadOnlyList<SchemaMigration> _migrations;

        public SchemaMigrator(IReadOnlyList<SchemaMigration> migrations)
        {
            _migrations = migrations;
        }

        public void ApplyPendingMigrations(IDbConnection connection, ISqlDialect dialect)
        {
            EnsureVersionTable(connection, dialect);
            var currentVersion = GetCurrentVersion(connection, dialect);

            foreach (var migration in _migrations.Where(migration => migration.Version > currentVersion))
            {
                using var transaction = connection.BeginTransaction();
                try
                {
                    foreach (var statement in migration.Statements)
                    {
                        if (IsSkippableExistingColumn(connection, transaction, dialect, statement) ||
                            IsSkippableExistingIndex(connection, transaction, dialect, statement))
                        {
                            continue;
                        }

                        Execute(connection, transaction, statement);
                    }

                    RecordMigration(connection, transaction, dialect, migration);
                    transaction.Commit();
                    DBShare.MainOutMessage($"[数据库迁移] 已应用 v{migration.Version}: {migration.Description}");
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
        }

        private static void EnsureVersionTable(IDbConnection connection, ISqlDialect dialect)
        {
            var table = dialect.QuoteIdentifier("schema_version");
            var sql = "CREATE TABLE IF NOT EXISTS " + table + " (" +
                      dialect.QuoteIdentifier("version") + " " + dialect.IntegerType + " NOT NULL PRIMARY KEY, " +
                      dialect.QuoteIdentifier("description") + " " + dialect.TextType + " NOT NULL, " +
                      dialect.QuoteIdentifier("applied_at") + " " + dialect.DateTimeType + " NOT NULL DEFAULT " + dialect.CurrentTimestamp + ")";
            Execute(connection, null, sql);
        }

        private static int GetCurrentVersion(IDbConnection connection, ISqlDialect dialect)
        {
            using var command = DatabaseCommandUtil.CreateCommand(
                connection,
                "SELECT MAX(" + dialect.QuoteIdentifier("version") + ") FROM " + dialect.QuoteIdentifier("schema_version"));
            var value = DatabaseCommandUtil.ExecuteScalar(command);
            return value == null || value is DBNull ? 0 : Convert.ToInt32(value);
        }

        private static void RecordMigration(IDbConnection connection, IDbTransaction transaction, ISqlDialect dialect, SchemaMigration migration)
        {
            using var command = DatabaseCommandUtil.CreateCommand(
                connection,
                transaction,
                "INSERT INTO " + dialect.QuoteIdentifier("schema_version") +
                " (" + dialect.QuoteIdentifier("version") + ", " + dialect.QuoteIdentifier("description") + ", " + dialect.QuoteIdentifier("applied_at") + ") VALUES (@version, @description, " + dialect.CurrentTimestamp + ")");
            DatabaseCommandUtil.AddParameter(command, "@version", migration.Version);
            DatabaseCommandUtil.AddParameter(command, "@description", migration.Description);
            DatabaseCommandUtil.ExecuteNonQuery(command);
        }

        private static void Execute(IDbConnection connection, IDbTransaction transaction, string sql)
        {
            using var command = DatabaseCommandUtil.CreateCommand(connection, transaction, sql);
            DatabaseCommandUtil.ExecuteNonQuery(command);
        }

        private static bool IsSkippableExistingIndex(IDbConnection connection, IDbTransaction transaction, ISqlDialect dialect, string sql)
        {
            if (dialect.Provider != SystemModule.Common.DatabaseProviderKind.MySql ||
                !TryReadCreateIndexName(sql, out var indexName))
            {
                return false;
            }

            using var command = DatabaseCommandUtil.CreateCommand(
                connection,
                transaction,
                "SELECT COUNT(*) FROM INFORMATION_SCHEMA.STATISTICS WHERE TABLE_SCHEMA = DATABASE() AND INDEX_NAME = @indexName");
            DatabaseCommandUtil.AddParameter(command, "@indexName", indexName);
            var value = DatabaseCommandUtil.ExecuteScalar(command);
            return value != null && value is not DBNull && Convert.ToInt32(value) > 0;
        }

        private static bool TryReadCreateIndexName(string sql, out string indexName)
        {
            indexName = null;
            if (string.IsNullOrWhiteSpace(sql))
            {
                return false;
            }

            var trimmed = sql.TrimStart();
            const string prefix = "CREATE INDEX ";
            if (!trimmed.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var rest = trimmed.Substring(prefix.Length).TrimStart();
            if (rest.StartsWith("IF NOT EXISTS ", StringComparison.OrdinalIgnoreCase))
            {
                rest = rest.Substring("IF NOT EXISTS ".Length).TrimStart();
            }

            if (rest.Length == 0)
            {
                return false;
            }

            if (rest[0] == '`' || rest[0] == '"' || rest[0] == '[')
            {
                var close = rest[0] == '[' ? ']' : rest[0];
                var end = rest.IndexOf(close, 1);
                if (end <= 1)
                {
                    return false;
                }

                indexName = rest.Substring(1, end - 1).Replace(new string(close, 2), close.ToString());
                return !string.IsNullOrWhiteSpace(indexName);
            }

            var space = rest.IndexOfAny(new[] { ' ', '\t', '\r', '\n' });
            indexName = space < 0 ? rest : rest.Substring(0, space);
            return !string.IsNullOrWhiteSpace(indexName);
        }

        public static IReadOnlyList<SchemaMigration> CreateDefaultMigrations(ISqlDialect dialect)
        {
            return new[]
            {
                new SchemaMigration(
                    1,
                    "创建当前 LyoMir2 角色、基础数据和寄售表",
                    CreateInitialSchemaStatements(dialect)),
                new SchemaMigration(
                    2,
                    "为角色主表增加独立元宝字段",
                    CreateGameGoldMigrationStatements(dialect)),
                new SchemaMigration(
                    3,
                    "为标准物品增加扩展元数据和扩展属性表",
                    CreateStandardItemExtensionMigrationStatements(dialect)),
                new SchemaMigration(
                    4,
                    "为标准物品扩展元数据表补齐对照行为字段",
                    CreateStandardItemReferenceBehaviorMigrationStatements(dialect)),
                new SchemaMigration(
                    5,
                    "为标准物品扩展元数据表补齐对照需求字段",
                    CreateStandardItemReferenceRequirementMigrationStatements(dialect)),
                new SchemaMigration(
                    6,
                    "为角色增加受限英雄快照表",
                    CreateLimitedHeroSnapshotMigrationStatements(dialect)),
                new SchemaMigration(
                    7,
                    "为标准物品扩展元数据表增加稀有掉落公告字段",
                    CreateStandardItemDropNotifyMigrationStatements(dialect)),
                new SchemaMigration(
                    8,
                    "增加 NPC 邮件包裹持久化队列表",
                    CreateNpcParcelMigrationStatements(dialect)),
                new SchemaMigration(
                    9,
                    "为角色物品增加脚本名字色字段",
                    CreateUserItemNameColorMigrationStatements(dialect)),
                new SchemaMigration(
                    10,
                    "为角色增加外观发色和衣服颜色字段",
                    CreatePlayerAppearanceColorMigrationStatements(dialect)),
                new SchemaMigration(
                    11,
                    "为角色增加每日任务状态字段",
                    CreatePlayerDailyQuestMigrationStatements(dialect)),
                new SchemaMigration(
                    12,
                    "为角色增加脚本命令启停状态字段",
                    CreatePlayerScriptCommandMigrationStatements(dialect)),
                new SchemaMigration(
                    13,
                    "为角色物品增加武器元素字段",
                    CreateUserItemWeaponAtomMigrationStatements(dialect)),
                new SchemaMigration(
                    14,
                    "为标准物品增加投保货币和金额字段",
                    CreateStandardItemInsuranceMigrationStatements(dialect)),
                new SchemaMigration(
                    15,
                    "Add MoneyType to TBL_GOLDSALES",
                    CreateGoldSalesMoneyTypeMigrationStatements(dialect)),
                new SchemaMigration(
                    16,
                    "为角色增加 RGB 发色字段",
                    CreatePlayerHairRgbColorMigrationStatements(dialect)),
                new SchemaMigration(
                    17,
                    "增加市场资产幂等事务表",
                    CreateMarketAssetTransactionMigrationStatements(dialect)),
                new SchemaMigration(
                    18,
                    "确保角色与市场资产事务表使用 InnoDB",
                    CreateMarketAssetTransactionStorageEngineMigrationStatements(dialect))
            };
        }

        private static IReadOnlyList<string> CreateMarketAssetTransactionStorageEngineMigrationStatements(ISqlDialect d)
        {
            if (d.Provider != SystemModule.Common.DatabaseProviderKind.MySql)
            {
                return Array.Empty<string>();
            }

            string[] tableNames =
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
            return tableNames
                .Select(tableName => "ALTER TABLE " + d.QuoteIdentifier(tableName) + " ENGINE=InnoDB")
                .ToArray();
        }

        private static IReadOnlyList<string> CreateMarketAssetTransactionMigrationStatements(ISqlDialect d)
        {
            string transactionIdType = d.Provider == SystemModule.Common.DatabaseProviderKind.MySql
                ? "VARCHAR(64)"
                : d.TextType;
            string payloadHashType = d.Provider == SystemModule.Common.DatabaseProviderKind.MySql
                ? "VARCHAR(64)"
                : d.TextType;
            return new[]
            {
                "CREATE TABLE IF NOT EXISTS " + d.QuoteIdentifier("TBL_MARKET_ASSET_TX") + " (" +
                d.QuoteIdentifier("TransactionId") + " " + transactionIdType + " NOT NULL PRIMARY KEY, " +
                d.QuoteIdentifier("PayloadHash") + " " + payloadHashType + " NOT NULL, " +
                d.QuoteIdentifier("Operation") + " " + d.TextType + ", " +
                d.QuoteIdentifier("AppliedAt") + " " + d.DateTimeType + " NOT NULL DEFAULT " + d.CurrentTimestamp + ")"
            };
        }

        private static IReadOnlyList<string> CreateInitialSchemaStatements(ISqlDialect d)
        {
            string I(string name) => d.QuoteIdentifier(name);
            string PK(string name) => I(name) + " " + d.AutoIncrementPrimaryKey;
            string N(string name) => I(name) + " " + d.IntegerType + " DEFAULT 0";
            string NR(string name) => I(name) + " " + d.RealType + " DEFAULT 0";
            string T(string name) => I(name) + " " + d.TextType;
            string D(string name) => I(name) + " " + d.DateTimeType;
            string NotNullN(string name) => I(name) + " " + d.IntegerType + " NOT NULL";

            return new[]
            {
                "CREATE TABLE IF NOT EXISTS " + I("TBL_HUMRECORD") + " (" +
                PK("Id") + ", " +
                T("FLD_Account") + ", " +
                T("FLD_CharName") + ", " +
                N("FLD_SelectID") + ", " +
                N("FLD_IsDeleted") + ", " +
                D("FLD_CreateDate") + ", " +
                D("FLD_ModifyDate") + ")",

                "CREATE TABLE IF NOT EXISTS " + I("TBL_CHARACTER") + " (" +
                PK("Id") + ", " +
                NotNullN("FLD_ServerNum") + ", " +
                T("FLD_LoginID") + ", " +
                T("FLD_CharName") + ", " +
                T("FLD_MapName") + ", " +
                N("FLD_CX") + ", " +
                N("FLD_CY") + ", " +
                N("FLD_Level") + ", " +
                N("FLD_Dir") + ", " +
                N("FLD_Hair") + ", " +
                N("FLD_HairColor") + ", " +
                N("FLD_HairRgbActive") + ", " +
                N("FLD_HairColorRed") + ", " +
                N("FLD_HairColorGreen") + ", " +
                N("FLD_HairColorBlue") + ", " +
                N("FLD_WearColor") + ", " +
                T("FLD_DailyQuestState") + ", " +
                T("FLD_ScriptCommandState") + ", " +
                N("FLD_Sex") + ", " +
                N("FLD_Job") + ", " +
                N("FLD_Gold") + ", " +
                N("FLD_GamePoint") + ", " +
                T("FLD_HomeMap") + ", " +
                N("FLD_HomeX") + ", " +
                N("FLD_HomeY") + ", " +
                N("FLD_PkPoint") + ", " +
                N("FLD_ReLevel") + ", " +
                N("FLD_AttatckMode") + ", " +
                N("FLD_FightZoneDieCount") + ", " +
                NR("FLD_BodyLuck") + ", " +
                N("FLD_IncHealth") + ", " +
                N("FLD_IncSpell") + ", " +
                N("FLD_IncHealing") + ", " +
                N("FLD_CreditPoint") + ", " +
                N("FLD_BonusPoint") + ", " +
                N("FLD_HungerStatus") + ", " +
                N("FLD_PayMentPoint") + ", " +
                N("FLD_LockLogon") + ", " +
                N("FLD_MarryCount") + ", " +
                N("FLD_AllowGroup") + ", " +
                N("FLD_AllowGroupReCall") + ", " +
                N("FLD_GroupRcallTime") + ", " +
                N("FLD_AllowGuildReCall") + ", " +
                N("FLD_IsMaster") + ", " +
                T("FLD_MasterName") + ", " +
                T("FLD_DearName") + ", " +
                T("FLD_StoragePwd") + ", " +
                N("FLD_Deleted") + ", " +
                D("FLD_CREATEDATE") + ", " +
                D("FLD_LASTUPDATE") + ")",

                "CREATE TABLE IF NOT EXISTS " + I("TBL_CHARACTER_ABLITY") + " (" +
                PK("Id") + ", " +
                NotNullN("FLD_PlayerId") + ", " +
                NotNullN("FLD_Level") + ", " +
                NotNullN("FLD_Ac") + ", " +
                NotNullN("FLD_Mac") + ", " +
                NotNullN("FLD_Dc") + ", " +
                NotNullN("FLD_Mc") + ", " +
                NotNullN("FLD_Sc") + ", " +
                NotNullN("FLD_Hp") + ", " +
                NotNullN("FLD_Mp") + ", " +
                NotNullN("FLD_MaxHP") + ", " +
                NotNullN("FLD_MAxMP") + ", " +
                NotNullN("FLD_Exp") + ", " +
                NotNullN("FLD_MaxExp") + ", " +
                NotNullN("FLD_Weight") + ", " +
                NotNullN("FLD_MaxWeight") + ", " +
                NotNullN("FLD_WearWeight") + ", " +
                NotNullN("FLD_MaxWearWeight") + ", " +
                NotNullN("FLD_HandWeight") + ", " +
                NotNullN("FLD_MaxHandWeight") + ", " +
                D("FLD_ModifyTime") + ")",

                "CREATE TABLE IF NOT EXISTS " + I("TBL_BONUSABILITY") + " (" +
                PK("Id") + ", " +
                N("FLD_PLAYERID") + ", " + N("FLD_AC") + ", " + N("FLD_MAC") + ", " + N("FLD_DC") + ", " +
                N("FLD_MC") + ", " + N("FLD_SC") + ", " + N("FLD_HP") + ", " + N("FLD_MP") + ", " +
                N("FLD_HIT") + ", " + N("FLD_SPEED") + ", " + N("FLD_RESERVED") + ")",

                "CREATE TABLE IF NOT EXISTS " + I("TBL_CHARACTER_MAGIC") + " (" +
                N("FLD_PLAYERID") + ", " + N("FLD_MAGICID") + ", " + N("FLD_LEVEL") + ", " +
                N("FLD_USEKEY") + ", " + N("FLD_CURRTRAIN") + ")",

                "CREATE TABLE IF NOT EXISTS " + I("TBL_ITEM") + " (" +
                N("FLD_PLAYERID") + ", " + T("FLD_CHARNAME") + ", " + N("FLD_POSITION") + ", " +
                N("FLD_MAKEINDEX") + ", " + N("FLD_STDINDEX") + ", " + N("FLD_DURA") + ", " + N("FLD_DURAMAX") + ", " +
                ItemValueColumns(d) + ", " + ItemNameColorColumns(d) + ", " + ItemWeaponAtomColumns(d) + ")",

                "CREATE TABLE IF NOT EXISTS " + I("TBL_Storages") + " (" +
                PK("Id") + ", " + N("FLD_PLAYERID") + ", " + N("FLD_POSITION") + ", " + N("FLD_MAKEINDEX") + ", " +
                N("FLD_STDINDEX") + ", " + N("FLD_DURA") + ", " + N("FLD_DURAMAX") + ", " + ItemValueColumns(d) + ", " + ItemNameColorColumns(d) + ", " + ItemWeaponAtomColumns(d) + ")",

                "CREATE TABLE IF NOT EXISTS " + I("TBL_CHARACTER_STATUS") + " (" +
                PK("Id") + ", " + N("FLD_PlayerId") + ", " + T("FLD_CharName") + ", " + T("FLD_Status") + ")",

                "CREATE TABLE IF NOT EXISTS " + I("TBL_QUEST") + " (" +
                PK("Id") + ", " + N("FLD_PLAYERID") + ", " + T("FLD_QUESTOPENINDEX") + ", " +
                T("FLD_QUESTFININDEX") + ", " + T("FLD_QUEST") + ")",

                "CREATE TABLE IF NOT EXISTS " + I("TBL_StdItems") + " (" +
                PK("Idx") + ", " + T("Name") + ", " + N("Stdmode") + ", " + N("Shape") + ", " + N("Weight") + ", " +
                N("Anicount") + ", " + N("Source") + ", " + N("Reserved") + ", " + N("Looks") + ", " + N("DuraMax") + ", " +
                N("Ac") + ", " + N("Ac2") + ", " + N("Mac") + ", " + N("Mac2") + ", " + N("Dc") + ", " + N("Dc2") + ", " +
                N("Mc") + ", " + N("Mc2") + ", " + N("Sc") + ", " + N("Sc2") + ", " + N("Need") + ", " + N("NeedLevel") + ", " +
                N("Price") + ", " + N("Stock") + ", " + N("HP") + ", " + N("MP") + ", " + N("MX") + ", " + N("Attach") + ", " +
                N("Attach1") + ", " + N("Heart") + ", " + N("Heart2") + ", " + N("Tc") + ", " + N("Tc2") + ", " +
                N("Job") + ", " + N("Color") + ", " + N("NH") + ", " + N("Main") + ", " +
                N("InsuranceCurrency") + ", " + N("InsuranceGold") + ")",

                "CREATE TABLE IF NOT EXISTS " + I("TBL_Magics") + " (" +
                PK("Idx") + ", " + N("MagID") + ", " + T("MagName") + ", " + N("EffectType") + ", " + N("Effect") + ", " +
                N("Spell") + ", " + N("Power") + ", " + N("MaxPower") + ", " + N("DefSpell") + ", " + N("DefPower") + ", " +
                N("DefMaxPower") + ", " + N("Job") + ", " + N("NeedL1") + ", " + N("L1Train") + ", " + N("NeedL2") + ", " +
                N("L2Train") + ", " + N("NeedL3") + ", " + N("L3Train") + ", " + N("Delay") + ", " + T("Descr") + ")",

                "CREATE TABLE IF NOT EXISTS " + I("TBL_Monsters") + " (" +
                PK("Idx") + ", " + T("Name") + ", " + N("Race") + ", " + N("RaceImg") + ", " + N("Appr") + ", " +
                N("Lvl") + ", " + N("Undead") + ", " + N("CoolEye") + ", " + N("Exp") + ", " + N("HP") + ", " +
                N("MP") + ", " + N("AC") + ", " + N("MAC") + ", " + N("DC") + ", " + N("DCMAX") + ", " + N("MC") + ", " +
                N("SC") + ", " + N("SPEED") + ", " + N("HIT") + ", " + N("WALK_SPD") + ", " + N("WalkStep") + ", " +
                N("WalkWait") + ", " + N("ATTACK_SPD") + ", " + N("UnFireRate") + ", " + N("UnParalysis") + ", " +
                N("UnPosion") + ", " + N("UnDragonRate") + ", " + N("ViewRange") + ", " + N("MaxDamage") + ", " +
                N("DecDamageRate") + ", " + N("Tc") + ", " + N("HeartPower") + ", " + N("HeartAC") + ", " +
                N("DropMode") + ", " + N("UnCutting") + ", " + N("DecDamage") + ")",

                "CREATE TABLE IF NOT EXISTS " + I("TBL_GOLDSALES") + " (" +
                PK("Id") + ", " + T("DealCharName") + ", " + T("BuyCharName") + ", " + D("SellDateTime") + ", " +
                N("State") + ", " + N("SellGold") + ", " + N("MoneyType") + ", " + T("UseItems") + ")",

                CreateIndex(d, "IX_TBL_CHARACTER_NAME", "TBL_CHARACTER", "FLD_CharName", 64),
                CreateIndex(d, "IX_TBL_CHARACTER_LOGIN", "TBL_CHARACTER", "FLD_LoginID", 64),
                CreateIndex(d, "IX_TBL_HUMRECORD_ACCOUNT", "TBL_HUMRECORD", "FLD_Account", 64),
                CreateIndex(d, "IX_TBL_ITEM_PLAYER", "TBL_ITEM", "FLD_PLAYERID"),
                CreateIndex(d, "IX_TBL_STORAGES_PLAYER", "TBL_Storages", "FLD_PLAYERID")
            };
        }

        private static IReadOnlyList<string> CreateGameGoldMigrationStatements(ISqlDialect d)
        {
            return new[]
            {
                "ALTER TABLE " + d.QuoteIdentifier("TBL_CHARACTER") +
                " ADD COLUMN " + d.QuoteIdentifier("FLD_GameGold") +
                " " + d.IntegerType + " DEFAULT 0"
            };
        }

        private static IReadOnlyList<string> CreateStandardItemExtensionMigrationStatements(ISqlDialect d)
        {
            string I(string name) => d.QuoteIdentifier(name);
            string N(string name) => I(name) + " " + d.IntegerType + " DEFAULT 0";
            string NotNullN(string name) => I(name) + " " + d.IntegerType + " NOT NULL";

            return new[]
            {
                "CREATE TABLE IF NOT EXISTS " + I("TBL_StdItemExtMeta") + " (" +
                NotNullN("Idx") + " PRIMARY KEY, " +
                N("ReferenceItemType") + ", " +
                I("ReferenceRequiredType") + " " + d.IntegerType + " DEFAULT -1, " +
                N("ReferenceRequiredAmount") + ", " +
                N("RequiredClass") + ", " +
                N("RequiredGender") + ", " +
                N("BindMode") + ", " +
                N("UniqueMode") + ", " +
                I("RandomStatsId") + " " + d.IntegerType + " DEFAULT 255, " +
                N("Slots") + ", " +
                I("StackSize") + " " + d.IntegerType + " DEFAULT 1, " +
                N("ReferenceLight") + ", " +
                N("ReferenceEffect") + ", " +
                N("StartItem") + ", " +
                N("ClassBased") + ", " +
                N("LevelBased") + ", " +
                N("CanMine") + ", " +
                N("CanFastRun") + ", " +
                N("CanAwakening") + ")",

                "CREATE TABLE IF NOT EXISTS " + I("TBL_StdItemExtStats") + " (" +
                NotNullN("Idx") + ", " +
                NotNullN("Stat") + ", " +
                I("Value") + " " + d.IntegerType + " DEFAULT 0, " +
                "PRIMARY KEY(" + I("Idx") + ", " + I("Stat") + "))",

                CreateIndex(d, "IX_TBL_StdItemExtStats_Idx", "TBL_StdItemExtStats", "Idx")
            };
        }

        private static IReadOnlyList<string> CreateStandardItemReferenceBehaviorMigrationStatements(ISqlDialect d)
        {
            string I(string name) => d.QuoteIdentifier(name);
            string N(string name) => I(name) + " " + d.IntegerType + " DEFAULT 0";

            return new[]
            {
                "ALTER TABLE " + I("TBL_StdItemExtMeta") + " ADD COLUMN " + N("StartItem"),
                "ALTER TABLE " + I("TBL_StdItemExtMeta") + " ADD COLUMN " + N("ClassBased"),
                "ALTER TABLE " + I("TBL_StdItemExtMeta") + " ADD COLUMN " + N("LevelBased"),
                "ALTER TABLE " + I("TBL_StdItemExtMeta") + " ADD COLUMN " + N("CanMine"),
                "ALTER TABLE " + I("TBL_StdItemExtMeta") + " ADD COLUMN " + N("CanFastRun"),
                "ALTER TABLE " + I("TBL_StdItemExtMeta") + " ADD COLUMN " + N("CanAwakening")
            };
        }

        private static IReadOnlyList<string> CreateStandardItemReferenceRequirementMigrationStatements(ISqlDialect d)
        {
            string I(string name) => d.QuoteIdentifier(name);
            string N(string name) => I(name) + " " + d.IntegerType + " DEFAULT 0";

            return new[]
            {
                "ALTER TABLE " + I("TBL_StdItemExtMeta") + " ADD COLUMN " + I("ReferenceRequiredType") + " " + d.IntegerType + " DEFAULT -1",
                "ALTER TABLE " + I("TBL_StdItemExtMeta") + " ADD COLUMN " + N("ReferenceRequiredAmount")
            };
        }

        private static IReadOnlyList<string> CreateLimitedHeroSnapshotMigrationStatements(ISqlDialect d)
        {
            string I(string name) => d.QuoteIdentifier(name);
            string PK(string name) => I(name) + " " + d.AutoIncrementPrimaryKey;
            string N(string name) => I(name) + " " + d.IntegerType + " DEFAULT 0";
            string NotNullN(string name) => I(name) + " " + d.IntegerType + " NOT NULL";
            string T(string name) => I(name) + " " + d.TextType;
            string D(string name) => I(name) + " " + d.DateTimeType;

            return new[]
            {
                "CREATE TABLE IF NOT EXISTS " + I("TBL_LIMITED_HERO") + " (" +
                PK("Id") + ", " +
                NotNullN("FLD_PLAYERID") + ", " +
                N("FLD_SLOT") + ", " +
                T("FLD_HERONAME") + ", " +
                N("FLD_SEALED") + ", " +
                N("FLD_JOB") + ", " +
                N("FLD_LEVEL") + ", " +
                T("FLD_MAPNAME") + ", " +
                N("FLD_CX") + ", " +
                N("FLD_CY") + ", " +
                T("FLD_SNAPSHOT") + ", " +
                D("FLD_UPDATED_AT") + ")",

                CreateIndex(d, "IX_TBL_LIMITED_HERO_PLAYER", "TBL_LIMITED_HERO", "FLD_PLAYERID"),
                CreateIndex(d, "IX_TBL_LIMITED_HERO_SLOT", "TBL_LIMITED_HERO", "FLD_SLOT")
            };
        }

        private static IReadOnlyList<string> CreateStandardItemDropNotifyMigrationStatements(ISqlDialect d)
        {
            string I(string name) => d.QuoteIdentifier(name);
            string N(string name) => I(name) + " " + d.IntegerType + " DEFAULT 0";

            return new[]
            {
                "ALTER TABLE " + I("TBL_StdItemExtMeta") + " ADD COLUMN " + N("ShowGroupPickup"),
                "ALTER TABLE " + I("TBL_StdItemExtMeta") + " ADD COLUMN " + N("GlobalDropNotify")
            };
        }

        private static IReadOnlyList<string> CreateNpcParcelMigrationStatements(ISqlDialect d)
        {
            string I(string name) => d.QuoteIdentifier(name);
            string PK(string name) => I(name) + " " + d.AutoIncrementPrimaryKey;
            string N(string name) => I(name) + " " + d.IntegerType + " DEFAULT 0";
            string T(string name) => I(name) + " " + d.TextType;
            string D(string name) => I(name) + " " + d.DateTimeType;

            return new[]
            {
                "CREATE TABLE IF NOT EXISTS " + I("TBL_NPC_PARCEL") + " (" +
                PK("Id") + ", " +
                T("FLD_SENDERNAME") + ", " +
                T("FLD_SENDERKEY") + ", " +
                T("FLD_RECEIVERNAME") + ", " +
                T("FLD_RECEIVERKEY") + ", " +
                N("FLD_GOLD") + ", " +
                N("FLD_COST") + ", " +
                N("FLD_STAMPED") + ", " +
                T("FLD_ITEMS") + ", " +
                D("FLD_CREATED_AT") + ")",

                CreateIndex(d, "IX_TBL_NPC_PARCEL_RECEIVER", "TBL_NPC_PARCEL", "FLD_RECEIVERKEY", 64),
                CreateIndex(d, "IX_TBL_NPC_PARCEL_CREATED", "TBL_NPC_PARCEL", "FLD_CREATED_AT")
            };
        }

        private static IReadOnlyList<string> CreateUserItemNameColorMigrationStatements(ISqlDialect d)
        {
            string I(string name) => d.QuoteIdentifier(name);
            string N(string name) => I(name) + " " + d.IntegerType + " DEFAULT 0";

            return new[]
            {
                "ALTER TABLE " + I("TBL_ITEM") + " ADD COLUMN " + N("FLD_COLORR"),
                "ALTER TABLE " + I("TBL_ITEM") + " ADD COLUMN " + N("FLD_COLORG"),
                "ALTER TABLE " + I("TBL_ITEM") + " ADD COLUMN " + N("FLD_COLORB"),
                "ALTER TABLE " + I("TBL_Storages") + " ADD COLUMN " + N("FLD_COLORR"),
                "ALTER TABLE " + I("TBL_Storages") + " ADD COLUMN " + N("FLD_COLORG"),
                "ALTER TABLE " + I("TBL_Storages") + " ADD COLUMN " + N("FLD_COLORB")
            };
        }

        private static IReadOnlyList<string> CreatePlayerAppearanceColorMigrationStatements(ISqlDialect d)
        {
            string I(string name) => d.QuoteIdentifier(name);
            string N(string name) => I(name) + " " + d.IntegerType + " DEFAULT 0";

            return new[]
            {
                "ALTER TABLE " + I("TBL_CHARACTER") + " ADD COLUMN " + N("FLD_HairColor"),
                "ALTER TABLE " + I("TBL_CHARACTER") + " ADD COLUMN " + N("FLD_WearColor")
            };
        }

        private static IReadOnlyList<string> CreatePlayerDailyQuestMigrationStatements(ISqlDialect d)
        {
            string I(string name) => d.QuoteIdentifier(name);

            return new[]
            {
                "ALTER TABLE " + I("TBL_CHARACTER") + " ADD COLUMN " + I("FLD_DailyQuestState") + " " + d.TextType
            };
        }

        private static IReadOnlyList<string> CreatePlayerHairRgbColorMigrationStatements(ISqlDialect d)
        {
            string I(string name) => d.QuoteIdentifier(name);
            string N(string name) => I(name) + " " + d.IntegerType + " DEFAULT 0";

            return new[]
            {
                "ALTER TABLE " + I("TBL_CHARACTER") + " ADD COLUMN " + N("FLD_HairRgbActive"),
                "ALTER TABLE " + I("TBL_CHARACTER") + " ADD COLUMN " + N("FLD_HairColorRed"),
                "ALTER TABLE " + I("TBL_CHARACTER") + " ADD COLUMN " + N("FLD_HairColorGreen"),
                "ALTER TABLE " + I("TBL_CHARACTER") + " ADD COLUMN " + N("FLD_HairColorBlue")
            };
        }

        private static IReadOnlyList<string> CreatePlayerScriptCommandMigrationStatements(ISqlDialect d)
        {
            string I(string name) => d.QuoteIdentifier(name);

            return new[]
            {
                "ALTER TABLE " + I("TBL_CHARACTER") + " ADD COLUMN " + I("FLD_ScriptCommandState") + " " + d.TextType
            };
        }

        private static IReadOnlyList<string> CreateUserItemWeaponAtomMigrationStatements(ISqlDialect d)
        {
            string I(string name) => d.QuoteIdentifier(name);
            string N(string name) => I(name) + " " + d.IntegerType + " DEFAULT 0";

            return new[]
            {
                "ALTER TABLE " + I("TBL_ITEM") + " ADD COLUMN " + N("FLD_WEAPONATOMTYPE"),
                "ALTER TABLE " + I("TBL_ITEM") + " ADD COLUMN " + N("FLD_WEAPONATOMPOWER"),
                "ALTER TABLE " + I("TBL_ITEM") + " ADD COLUMN " + N("FLD_WEAPONMAGICTYPE"),
                "ALTER TABLE " + I("TBL_Storages") + " ADD COLUMN " + N("FLD_WEAPONATOMTYPE"),
                "ALTER TABLE " + I("TBL_Storages") + " ADD COLUMN " + N("FLD_WEAPONATOMPOWER"),
                "ALTER TABLE " + I("TBL_Storages") + " ADD COLUMN " + N("FLD_WEAPONMAGICTYPE")
            };
        }

        private static IReadOnlyList<string> CreateStandardItemInsuranceMigrationStatements(ISqlDialect d)
        {
            string I(string name) => d.QuoteIdentifier(name);
            string N(string name) => I(name) + " " + d.IntegerType + " DEFAULT 0";

            return new[]
            {
                "ALTER TABLE " + I("TBL_StdItems") + " ADD COLUMN " + N("InsuranceCurrency"),
                "ALTER TABLE " + I("TBL_StdItems") + " ADD COLUMN " + N("InsuranceGold")
            };
        }

        private static IReadOnlyList<string> CreateGoldSalesMoneyTypeMigrationStatements(ISqlDialect d)
        {
            string I(string name) => d.QuoteIdentifier(name);
            string N(string name) => I(name) + " " + d.IntegerType + " DEFAULT 0";

            return new[]
            {
                "ALTER TABLE " + I("TBL_GOLDSALES") + " ADD COLUMN " + N("MoneyType")
            };
        }

        private static string CreateIndex(ISqlDialect dialect, string indexName, string tableName, string columnName, int? mySqlPrefixLength = null)
        {
            var ifNotExists = dialect.Provider == SystemModule.Common.DatabaseProviderKind.Sqlite ? "IF NOT EXISTS " : string.Empty;
            var columnSql = dialect.QuoteIdentifier(columnName);
            if (dialect.Provider == SystemModule.Common.DatabaseProviderKind.MySql && mySqlPrefixLength.HasValue)
            {
                columnSql += "(" + mySqlPrefixLength.Value + ")";
            }

            return "CREATE INDEX " + ifNotExists + dialect.QuoteIdentifier(indexName) +
                   " ON " + dialect.QuoteIdentifier(tableName) + " (" + columnSql + ")";
        }

        private static string ItemValueColumns(ISqlDialect dialect)
        {
            return string.Join(", ", Enumerable.Range(0, 14)
                .Select(i => dialect.QuoteIdentifier("FLD_VALUE" + i) + " " + dialect.IntegerType + " DEFAULT 0"));
        }

        private static string ItemNameColorColumns(ISqlDialect dialect)
        {
            return dialect.QuoteIdentifier("FLD_COLORR") + " " + dialect.IntegerType + " DEFAULT 0, " +
                   dialect.QuoteIdentifier("FLD_COLORG") + " " + dialect.IntegerType + " DEFAULT 0, " +
                   dialect.QuoteIdentifier("FLD_COLORB") + " " + dialect.IntegerType + " DEFAULT 0";
        }

        private static string ItemWeaponAtomColumns(ISqlDialect dialect)
        {
            return dialect.QuoteIdentifier("FLD_WEAPONATOMTYPE") + " " + dialect.IntegerType + " DEFAULT 0, " +
                   dialect.QuoteIdentifier("FLD_WEAPONATOMPOWER") + " " + dialect.IntegerType + " DEFAULT 0, " +
                   dialect.QuoteIdentifier("FLD_WEAPONMAGICTYPE") + " " + dialect.IntegerType + " DEFAULT 0";
        }

        private static bool IsSkippableExistingColumn(IDbConnection connection, IDbTransaction transaction, ISqlDialect dialect, string sql)
        {
            if (!TryReadAlterTableAddColumn(sql, out var tableName, out var columnName))
            {
                return false;
            }

            return ColumnExists(connection, transaction, dialect, tableName, columnName);
        }

        private static bool ColumnExists(IDbConnection connection, IDbTransaction transaction, ISqlDialect dialect, string tableName, string columnName)
        {
            if (dialect.Provider == SystemModule.Common.DatabaseProviderKind.MySql)
            {
                using var command = DatabaseCommandUtil.CreateCommand(
                    connection,
                    transaction,
                    "SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = @tableName AND COLUMN_NAME = @columnName");
                DatabaseCommandUtil.AddParameter(command, "@tableName", tableName);
                DatabaseCommandUtil.AddParameter(command, "@columnName", columnName);
                var value = DatabaseCommandUtil.ExecuteScalar(command);
                return value != null && value is not DBNull && Convert.ToInt32(value) > 0;
            }

            using (var command = DatabaseCommandUtil.CreateCommand(
                connection,
                transaction,
                "PRAGMA table_info(" + dialect.QuoteIdentifier(tableName) + ")"))
            using (var reader = DatabaseCommandUtil.ExecuteReader(command))
            {
                while (reader.Read())
                {
                    var name = Convert.ToString(reader["name"]);
                    if (string.Equals(name, columnName, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool TryReadAlterTableAddColumn(string sql, out string tableName, out string columnName)
        {
            tableName = null;
            columnName = null;
            if (string.IsNullOrWhiteSpace(sql))
            {
                return false;
            }

            var rest = sql.TrimStart();
            if (!ConsumeKeyword(ref rest, "ALTER") ||
                !ConsumeKeyword(ref rest, "TABLE") ||
                !TryReadIdentifier(ref rest, out tableName) ||
                !ConsumeKeyword(ref rest, "ADD") ||
                !ConsumeKeyword(ref rest, "COLUMN") ||
                !TryReadIdentifier(ref rest, out columnName))
            {
                return false;
            }

            return !string.IsNullOrWhiteSpace(tableName) && !string.IsNullOrWhiteSpace(columnName);
        }

        private static bool ConsumeKeyword(ref string text, string keyword)
        {
            text = text.TrimStart();
            if (!text.StartsWith(keyword, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (text.Length > keyword.Length && !char.IsWhiteSpace(text[keyword.Length]))
            {
                return false;
            }

            text = text.Substring(keyword.Length);
            return true;
        }

        private static bool TryReadIdentifier(ref string text, out string identifier)
        {
            identifier = null;
            text = text.TrimStart();
            if (text.Length == 0)
            {
                return false;
            }

            var first = text[0];
            if (first == '`' || first == '"' || first == '[')
            {
                var close = first == '[' ? ']' : first;
                var end = text.IndexOf(close, 1);
                if (end <= 1)
                {
                    return false;
                }

                identifier = text.Substring(1, end - 1).Replace(new string(close, 2), close.ToString());
                text = text.Substring(end + 1);
                return !string.IsNullOrWhiteSpace(identifier);
            }

            var endIndex = text.IndexOfAny(new[] { ' ', '\t', '\r', '\n', ',' });
            if (endIndex < 0)
            {
                identifier = text;
                text = string.Empty;
            }
            else
            {
                identifier = text.Substring(0, endIndex);
                text = text.Substring(endIndex);
            }

            return !string.IsNullOrWhiteSpace(identifier);
        }
    }
}
