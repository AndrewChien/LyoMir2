using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using SystemModule;
using SystemModule.Common;

namespace DBSvr
{
    internal static class PlayDataSaveExecutor
    {
        private static readonly string[] InventoryItemColumns =
        {
            "FLD_PLAYERID", "FLD_CHARNAME", "FLD_POSITION", "FLD_MAKEINDEX", "FLD_STDINDEX", "FLD_DURA", "FLD_DURAMAX",
            "FLD_VALUE0", "FLD_VALUE1", "FLD_VALUE2", "FLD_VALUE3", "FLD_VALUE4", "FLD_VALUE5", "FLD_VALUE6", "FLD_VALUE7",
            "FLD_VALUE8", "FLD_VALUE9", "FLD_VALUE10", "FLD_VALUE11", "FLD_VALUE12", "FLD_VALUE13", "FLD_COLORR", "FLD_COLORG",
            "FLD_COLORB", "FLD_WEAPONATOMTYPE", "FLD_WEAPONATOMPOWER", "FLD_WEAPONMAGICTYPE"
        };
        private static readonly string[] InventoryItemValues = InventoryItemColumns.Select(column => "@" + column).ToArray();
        private static readonly string[] StorageItemColumns = InventoryItemColumns.Where(column => !string.Equals(column, "FLD_CHARNAME", StringComparison.Ordinal)).ToArray();
        private static readonly string[] StorageItemValues = StorageItemColumns.Select(column => "@" + column).ToArray();
        private static readonly string[] MagicColumns = { "FLD_PLAYERID", "FLD_MAGICID", "FLD_LEVEL", "FLD_USEKEY", "FLD_CURRTRAIN" };
        private static readonly string[] MagicValues = MagicColumns.Select(column => "@" + column).ToArray();
        private static readonly string[] LimitedHeroColumns =
        {
            "FLD_PLAYERID", "FLD_SLOT", "FLD_HERONAME", "FLD_SEALED", "FLD_JOB", "FLD_LEVEL", "FLD_MAPNAME", "FLD_CX", "FLD_CY", "FLD_SNAPSHOT", "FLD_UPDATED_AT"
        };
        private static readonly string[] LimitedHeroValues =
        {
            "@FLD_PLAYERID", "@FLD_SLOT", "@FLD_HERONAME", "@FLD_SEALED", "@FLD_JOB", "@FLD_LEVEL", "@FLD_MAPNAME", "@FLD_CX", "@FLD_CY", "@FLD_SNAPSHOT", "CURRENT_TIMESTAMP"
        };
        public static int InsertCharacter(DatabaseProviderKind provider, Func<IDbConnection> openConnection, bool useSqliteNullGuard, THumInfoData hd)
        {
            return SqlSaveResilience.Execute(provider, SqlSaveDomain.Character, "InsertCharacter:" + (hd?.sCharName ?? string.Empty), () =>
            {
                using var connection = openConnection();
                return InsertCharacter(provider, connection, useSqliteNullGuard, hd);
            });
        }

        public static void UpdateCharacter(DatabaseProviderKind provider, Func<IDbConnection> openConnection, bool useSqliteNullGuard, int playerId, THumDataInfo human)
        {
            var charName = human?.Header?.sName ?? human?.Data?.sCharName ?? string.Empty;
            SqlSaveResilience.Execute(provider, SqlSaveDomain.Character, "UpdateCharacter:" + charName + "#" + playerId, () =>
            {
                using var connection = openConnection();
                UpdateCharacter(provider, connection, useSqliteNullGuard, playerId, human);
            });
        }

        private static int InsertCharacter(DatabaseProviderKind provider, IDbConnection connection, bool useSqliteNullGuard, THumInfoData hd)
        {
            using var transaction = connection.BeginTransaction();
            int maxBatchSize = PlayDataSaveBatchSizeRuntime.CaptureForTransaction();
            var telemetry = PlayDataSaveBatchMetrics.Begin(provider, "InsertCharacter", 0, hd?.sCharName);
            try
            {
                var playerId = InsertCharacterCore(connection, transaction, useSqliteNullGuard, hd);
                InsertAbility(connection, transaction, hd, playerId);
                InsertBonusAbility(connection, transaction, hd, playerId);
                SaveItems(connection, transaction, useSqliteNullGuard, playerId, hd, telemetry, maxBatchSize);
                SaveMagics(connection, transaction, playerId, hd, telemetry, maxBatchSize);
                SaveStatus(connection, transaction, useSqliteNullGuard, playerId, hd);
                SaveStorages(connection, transaction, playerId, hd, telemetry, maxBatchSize);
                SaveQuest(connection, transaction, playerId, hd);
                SaveLimitedHeroes(connection, transaction, useSqliteNullGuard, playerId, hd, telemetry, maxBatchSize);
                transaction.Commit();
                telemetry.Complete(committed: true);
                return playerId;
            }
            catch (Exception ex)
            {
                RollbackQuietly(transaction, "InsertCharacter", ex);
                telemetry.Complete(committed: false);
                throw;
            }
        }

        private static void UpdateCharacter(DatabaseProviderKind provider, IDbConnection connection, bool useSqliteNullGuard, int playerId, THumDataInfo human)
        {
            using var transaction = connection.BeginTransaction();
            PlayDataSaveBatchTelemetry telemetry = null;
            try
            {
                UpdateCharacterInTransaction(
                    provider,
                    connection,
                    transaction,
                    useSqliteNullGuard,
                    playerId,
                    human,
                    "UpdateCharacter",
                    out telemetry);
                transaction.Commit();
                telemetry.Complete(committed: true);
            }
            catch (Exception ex)
            {
                RollbackQuietly(transaction, "UpdateCharacter", ex);
                telemetry?.Complete(committed: false);
                throw;
            }
        }

        internal static void UpdateCharacterInTransaction(
            DatabaseProviderKind provider,
            IDbConnection connection,
            IDbTransaction transaction,
            bool useSqliteNullGuard,
            int playerId,
            THumDataInfo human,
            string operation,
            out PlayDataSaveBatchTelemetry telemetry)
        {
            ArgumentNullException.ThrowIfNull(connection);
            ArgumentNullException.ThrowIfNull(transaction);
            ArgumentNullException.ThrowIfNull(human);
            ArgumentNullException.ThrowIfNull(human.Data);

            int maxBatchSize = PlayDataSaveBatchSizeRuntime.CaptureForTransaction();
            telemetry = PlayDataSaveBatchMetrics.Begin(
                provider,
                operation,
                playerId,
                human.Header?.sName ?? human.Data.sCharName);
            var hd = human.Data;
            UpdateCharacterCore(connection, transaction, useSqliteNullGuard, playerId, hd);
            UpsertAbility(connection, transaction, hd, playerId);
            UpsertBonusAbility(connection, transaction, hd, playerId);
            SaveItems(connection, transaction, useSqliteNullGuard, playerId, hd, telemetry, maxBatchSize);
            SaveMagics(connection, transaction, playerId, hd, telemetry, maxBatchSize);
            SaveStatus(connection, transaction, useSqliteNullGuard, playerId, hd);
            SaveStorages(connection, transaction, playerId, hd, telemetry, maxBatchSize);
            SaveQuest(connection, transaction, playerId, hd);
            SaveLimitedHeroes(connection, transaction, useSqliteNullGuard, playerId, hd, telemetry, maxBatchSize);
        }

        private static void RollbackQuietly(IDbTransaction transaction, string operation, Exception originalException)
        {
            try
            {
                transaction.Rollback();
            }
            catch (Exception rollbackException)
            {
                DBShare.MainOutMessage($"[SAVE] {operation} 回滚失败，保留原始异常继续上抛。Original={originalException.GetType().Name}: {originalException.Message}; Rollback={rollbackException.GetType().Name}: {rollbackException.Message}");
            }
        }

        private static int InsertCharacterCore(IDbConnection connection, IDbTransaction transaction, bool useSqliteNullGuard, THumInfoData hd)
        {
            var sql = new StringBuilder();
            sql.AppendLine("INSERT INTO TBL_CHARACTER (FLD_ServerNum, FLD_LoginID, FLD_CharName, FLD_MapName, FLD_CX, FLD_CY, FLD_Level, FLD_Dir, FLD_Hair, FLD_HairColor, FLD_HairRgbActive, FLD_HairColorRed, FLD_HairColorGreen, FLD_HairColorBlue, FLD_WearColor, FLD_DailyQuestState, FLD_ScriptCommandState, FLD_Sex, FLD_Job, FLD_Gold, FLD_GameGold, FLD_GamePoint, FLD_HomeMap,");
            sql.AppendLine("FLD_HomeX, FLD_HomeY, FLD_PkPoint, FLD_ReLevel, FLD_AttatckMode, FLD_FightZoneDieCount, FLD_BodyLuck, FLD_IncHealth, FLD_IncSpell, FLD_IncHealing, FLD_CreditPoint, FLD_BonusPoint,");
            sql.AppendLine("FLD_HungerStatus, FLD_PayMentPoint, FLD_LockLogon, FLD_MarryCount, FLD_AllowGroup, FLD_AllowGroupReCall, FLD_GroupRcallTime, FLD_AllowGuildReCall, FLD_IsMaster, FLD_MasterName, FLD_DearName,");
            sql.AppendLine("FLD_StoragePwd, FLD_Deleted, FLD_CREATEDATE, FLD_LASTUPDATE) VALUES ");
            sql.AppendLine("(@FLD_ServerNum, @FLD_LoginID, @FLD_CharName, @FLD_MapName, @FLD_CX, @FLD_CY, @FLD_Level, @FLD_Dir, @FLD_Hair, @FLD_HairColor, @FLD_HairRgbActive, @FLD_HairColorRed, @FLD_HairColorGreen, @FLD_HairColorBlue, @FLD_WearColor, @FLD_DailyQuestState, @FLD_ScriptCommandState, @FLD_Sex, @FLD_Job, @FLD_Gold, @FLD_GameGold, @FLD_GamePoint, @FLD_HomeMap,");
            sql.AppendLine("@FLD_HomeX, @FLD_HomeY, @FLD_PkPoint, @FLD_ReLevel, @FLD_AttatckMode, @FLD_FightZoneDieCount, @FLD_BodyLuck, @FLD_IncHealth, @FLD_IncSpell, @FLD_IncHealing, @FLD_CreditPoint, @FLD_BonusPoint,");
            sql.AppendLine("@FLD_HungerStatus, @FLD_PayMentPoint, @FLD_LockLogon, @FLD_MarryCount, @FLD_AllowGroup, @FLD_AllowGroupReCall, @FLD_GroupRcallTime, @FLD_AllowGuildReCall, @FLD_IsMaster, @FLD_MasterName, @FLD_DearName,");
            sql.AppendLine("@FLD_StoragePwd, @FLD_Deleted, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP)");

            using var command = CreateCommand(connection, transaction, sql.ToString());
            AddCharacterParameters(command, hd, useSqliteNullGuard);
            DatabaseCommandUtil.ExecuteNonQuery(command);
            return (int)DatabaseCommandUtil.GetLastInsertId(connection, transaction);
        }

        private static void UpdateCharacterCore(IDbConnection connection, IDbTransaction transaction, bool useSqliteNullGuard, int playerId, THumInfoData hd)
        {
            var sql = new StringBuilder();
            sql.AppendLine("UPDATE TBL_CHARACTER SET FLD_ServerNum = @FLD_ServerNum, FLD_LoginID = @FLD_LoginID, FLD_MapName = @FLD_MapName, FLD_CX = @FLD_CX, FLD_CY = @FLD_CY, FLD_Level = @FLD_Level, FLD_Dir = @FLD_Dir, FLD_Hair = @FLD_Hair, FLD_HairColor = @FLD_HairColor, FLD_HairRgbActive = @FLD_HairRgbActive, FLD_HairColorRed = @FLD_HairColorRed, FLD_HairColorGreen = @FLD_HairColorGreen, FLD_HairColorBlue = @FLD_HairColorBlue, FLD_WearColor = @FLD_WearColor, FLD_DailyQuestState = @FLD_DailyQuestState, FLD_ScriptCommandState = @FLD_ScriptCommandState, FLD_Sex = @FLD_Sex, FLD_Job = @FLD_Job, FLD_Gold = @FLD_Gold,");
            sql.AppendLine("FLD_GameGold = @FLD_GameGold, FLD_GamePoint = @FLD_GamePoint, FLD_HomeMap = @FLD_HomeMap, FLD_HomeX = @FLD_HomeX, FLD_HomeY = @FLD_HomeY, FLD_PkPoint = @FLD_PkPoint, FLD_ReLevel = @FLD_ReLevel, FLD_AttatckMode = @FLD_AttatckMode, FLD_FightZoneDieCount = @FLD_FightZoneDieCount, FLD_BodyLuck = @FLD_BodyLuck, FLD_IncHealth = @FLD_IncHealth, FLD_IncSpell = @FLD_IncSpell,");
            sql.AppendLine("FLD_IncHealing = @FLD_IncHealing, FLD_CreditPoint = @FLD_CreditPoint, FLD_BonusPoint = @FLD_BonusPoint, FLD_HungerStatus = @FLD_HungerStatus, FLD_PayMentPoint = @FLD_PayMentPoint, FLD_LockLogon = @FLD_LockLogon, FLD_MarryCount = @FLD_MarryCount, FLD_AllowGroup = @FLD_AllowGroup, FLD_AllowGroupReCall = @FLD_AllowGroupReCall,");
            sql.AppendLine("FLD_GroupRcallTime = @FLD_GroupRcallTime, FLD_AllowGuildReCall = @FLD_AllowGuildReCall, FLD_IsMaster = @FLD_IsMaster, FLD_MasterName = @FLD_MasterName, FLD_DearName = @FLD_DearName, FLD_StoragePwd = @FLD_StoragePwd, FLD_Deleted = @FLD_Deleted, FLD_LASTUPDATE = CURRENT_TIMESTAMP WHERE ID = @ID");

            using var command = CreateCommand(connection, transaction, sql.ToString());
            AddCharacterParameters(command, hd, useSqliteNullGuard);
            AddParameter(command, "@ID", playerId);
            if (DatabaseCommandUtil.ExecuteNonQuery(command) <= 0)
            {
                throw new InvalidOperationException("更新角色主表失败，未找到角色 ID: " + playerId);
            }
        }

        private static void InsertAbility(IDbConnection connection, IDbTransaction transaction, THumInfoData hd, int playerId)
        {
            const string sql = "INSERT INTO TBL_CHARACTER_ABLITY (FLD_PlayerId, FLD_Level, FLD_Ac, FLD_Mac, FLD_Dc, FLD_Mc, FLD_Sc, FLD_Hp, FLD_Mp, FLD_MaxHP, FLD_MAxMP, FLD_Exp, FLD_MaxExp, FLD_Weight, FLD_MaxWeight, FLD_WearWeight, FLD_MaxWearWeight, FLD_HandWeight, FLD_MaxHandWeight) " +
                               "VALUES (@FLD_PlayerId, @FLD_Level, @FLD_Ac, @FLD_Mac, @FLD_Dc, @FLD_Mc, @FLD_Sc, @FLD_Hp, @FLD_Mp, @FLD_MaxHP, @FLD_MAxMP, @FLD_Exp, @FLD_MaxExp, @FLD_Weight, @FLD_MaxWeight, @FLD_WearWeight, @FLD_MaxWearWeight, @FLD_HandWeight, @FLD_MaxHandWeight)";
            using var command = CreateCommand(connection, transaction, sql);
            AddAbilityParameters(command, hd, playerId);
            DatabaseCommandUtil.ExecuteNonQuery(command);
        }

        private static void UpsertAbility(IDbConnection connection, IDbTransaction transaction, THumInfoData hd, int playerId)
        {
            const string updateSql = "UPDATE TBL_CHARACTER_ABLITY SET FLD_Level = @FLD_Level, FLD_Ac = @FLD_Ac, FLD_Mac = @FLD_Mac, FLD_Dc = @FLD_Dc, FLD_Mc = @FLD_Mc, FLD_Sc = @FLD_Sc, FLD_Hp = @FLD_Hp, FLD_Mp = @FLD_Mp, FLD_MaxHP = @FLD_MaxHP, FLD_MAxMP = @FLD_MAxMP, FLD_Exp = @FLD_Exp, FLD_MaxExp = @FLD_MaxExp, FLD_Weight = @FLD_Weight, FLD_MaxWeight = @FLD_MaxWeight, FLD_WearWeight = @FLD_WearWeight, FLD_MaxWearWeight = @FLD_MaxWearWeight, FLD_HandWeight = @FLD_HandWeight, FLD_MaxHandWeight = @FLD_MaxHandWeight, FLD_ModifyTime = CURRENT_TIMESTAMP WHERE FLD_PLAYERID = @FLD_PlayerId";
            using var update = CreateCommand(connection, transaction, updateSql);
            AddAbilityParameters(update, hd, playerId);
            if (DatabaseCommandUtil.ExecuteNonQuery(update) <= 0)
            {
                InsertAbility(connection, transaction, hd, playerId);
            }
        }

        private static void InsertBonusAbility(IDbConnection connection, IDbTransaction transaction, THumInfoData hd, int playerId)
        {
            const string sql = "INSERT INTO TBL_BONUSABILITY (FLD_PLAYERID, FLD_AC, FLD_MAC, FLD_DC, FLD_MC, FLD_SC, FLD_HP, FLD_MP, FLD_HIT, FLD_SPEED, FLD_RESERVED) " +
                               "VALUES (@FLD_PLAYERID, @FLD_AC, @FLD_MAC, @FLD_DC, @FLD_MC, @FLD_SC, @FLD_HP, @FLD_MP, @FLD_HIT, @FLD_SPEED, @FLD_RESERVED)";
            using var command = CreateCommand(connection, transaction, sql);
            AddBonusAbilityParameters(command, hd, playerId);
            DatabaseCommandUtil.ExecuteNonQuery(command);
        }

        private static void UpsertBonusAbility(IDbConnection connection, IDbTransaction transaction, THumInfoData hd, int playerId)
        {
            const string updateSql = "UPDATE TBL_BONUSABILITY SET FLD_AC=@FLD_AC, FLD_MAC=@FLD_MAC, FLD_DC=@FLD_DC, FLD_MC=@FLD_MC, FLD_SC=@FLD_SC, FLD_HP=@FLD_HP, FLD_MP=@FLD_MP, FLD_HIT=@FLD_HIT, FLD_SPEED=@FLD_SPEED, FLD_RESERVED=@FLD_RESERVED WHERE FLD_PLAYERID=@FLD_PLAYERID";
            using var update = CreateCommand(connection, transaction, updateSql);
            AddBonusAbilityParameters(update, hd, playerId);
            if (DatabaseCommandUtil.ExecuteNonQuery(update) <= 0)
            {
                InsertBonusAbility(connection, transaction, hd, playerId);
            }
        }

        private readonly record struct InventoryItemRow(int Position, TUserItem Item);
        private readonly record struct StorageItemRow(int Position, TUserItem Item);

        private static void SaveItems(
            IDbConnection connection,
            IDbTransaction transaction,
            bool useSqliteNullGuard,
            int playerId,
            THumInfoData hd,
            PlayDataSaveBatchTelemetry telemetry,
            int maxBatchSize)
        {
            ExecuteNonQuery(connection, transaction, "DELETE FROM TBL_ITEM WHERE FLD_PLAYERID=@FLD_PLAYERID", ("@FLD_PLAYERID", playerId));

            var rows = new List<InventoryItemRow>();
            var insertedMakeIndexes = new HashSet<int>();
            AppendInventoryRows(playerId, hd.sCharName, hd.HumItems, i => i, insertedMakeIndexes, "HumItems", rows);
            AppendInventoryRows(playerId, hd.sCharName, hd.BagItems, _ => -1, insertedMakeIndexes, "BagItems", rows);
            SqlBatchInsertExecutor.Execute(
                connection,
                transaction,
                "TBL_ITEM",
                InventoryItemColumns,
                InventoryItemValues,
                rows,
                (command, suffix, row) => AddInventoryItemParameters(command, useSqliteNullGuard, playerId, hd.sCharName, row.Position, row.Item, suffix),
                telemetry,
                maxBatchSize);
        }

        private static void SaveStorages(
            IDbConnection connection,
            IDbTransaction transaction,
            int playerId,
            THumInfoData hd,
            PlayDataSaveBatchTelemetry telemetry,
            int maxBatchSize)
        {
            ExecuteNonQuery(connection, transaction, "DELETE FROM TBL_Storages WHERE FLD_PLAYERID=@FLD_PLAYERID", ("@FLD_PLAYERID", playerId));

            var rows = new List<StorageItemRow>();
            AppendStorageRows(hd.StorageItems, i => i, rows);
            AppendStorageRows(hd.UnlimitedStorageItems, i => THumInfoData.UnlimitedStoragePositionOffset + i, rows);
            SqlBatchInsertExecutor.Execute(
                connection,
                transaction,
                "TBL_Storages",
                StorageItemColumns,
                StorageItemValues,
                rows,
                (command, suffix, row) => AddStoredItemParameters(command, playerId, row.Position, row.Item, suffix),
                telemetry,
                maxBatchSize);
        }

        private static void AppendStorageRows(TUserItem[] items, Func<int, int> positionSelector, List<StorageItemRow> rows)
        {
            if (items == null)
            {
                return;
            }

            for (var i = 0; i < items.Length; i++)
            {
                TUserItem item = items[i];
                if (ShouldSaveItem(item))
                {
                    rows.Add(new StorageItemRow(positionSelector(i), item));
                }
            }
        }

        private static void AppendInventoryRows(
            int playerId,
            string charName,
            TUserItem[] items,
            Func<int, int> positionSelector,
            HashSet<int> insertedMakeIndexes,
            string itemSetName,
            List<InventoryItemRow> rows)
        {
            if (items == null)
            {
                return;
            }

            for (var i = 0; i < items.Length; i++)
            {
                TUserItem item = items[i];
                if (!ShouldSaveItem(item))
                {
                    continue;
                }

                if (!insertedMakeIndexes.Add(item.MakeIndex))
                {
                    DBShare.MainOutMessage($"[Warning] Duplicate MakeIndex in {itemSetName} ignored. PlayerId={playerId} Char={charName} MakeIndex={item.MakeIndex}");
                    continue;
                }

                rows.Add(new InventoryItemRow(positionSelector(i), item));
            }
        }

        private static void SaveMagics(
            IDbConnection connection,
            IDbTransaction transaction,
            int playerId,
            THumInfoData hd,
            PlayDataSaveBatchTelemetry telemetry,
            int maxBatchSize)
        {
            ExecuteNonQuery(connection, transaction, "DELETE FROM TBL_CHARACTER_MAGIC WHERE FLD_PLAYERID=@FLD_PLAYERID", ("@FLD_PLAYERID", playerId));
            var rows = hd.Magic == null
                ? Array.Empty<TMagicRcd>()
                : hd.Magic.Where(magic => magic != null && magic.wMagIdx > 0).ToArray();
            SqlBatchInsertExecutor.Execute(
                connection,
                transaction,
                "TBL_CHARACTER_MAGIC",
                MagicColumns,
                MagicValues,
                rows,
                (command, suffix, magic) =>
                {
                    SetBatchParameter(command, "@FLD_PLAYERID" + suffix, playerId);
                    SetBatchParameter(command, "@FLD_MAGICID" + suffix, magic.wMagIdx);
                    SetBatchParameter(command, "@FLD_LEVEL" + suffix, magic.btLevel);
                    SetBatchParameter(command, "@FLD_USEKEY" + suffix, magic.btKey);
                    SetBatchParameter(command, "@FLD_CURRTRAIN" + suffix, magic.nTranPoint);
                },
                telemetry,
                maxBatchSize);
        }

        private static void SaveStatus(IDbConnection connection, IDbTransaction transaction, bool useSqliteNullGuard, int playerId, THumInfoData hd)
        {
            ExecuteNonQuery(connection, transaction, "DELETE FROM TBL_CHARACTER_STATUS WHERE FLD_PlayerId=@FLD_PlayerId", ("@FLD_PlayerId", playerId));
            const string insertSql = "INSERT INTO TBL_CHARACTER_STATUS (FLD_PlayerId, FLD_CharName, FLD_Status) VALUES(@FLD_PlayerId, @FLD_CharName, @FLD_Status)";
            using var command = CreateCommand(connection, transaction, insertSql);
            AddParameter(command, "@FLD_PlayerId", playerId);
            AddParameter(command, "@FLD_CharName", DbString(hd.sCharName, useSqliteNullGuard));
            AddParameter(command, "@FLD_Status", string.Join("/", hd.wStatusTimeArr ?? Array.Empty<ushort>()));
            DatabaseCommandUtil.ExecuteNonQuery(command);
        }

        private static void SaveQuest(IDbConnection connection, IDbTransaction transaction, int playerId, THumInfoData hd)
        {
            ExecuteNonQuery(connection, transaction, "DELETE FROM TBL_QUEST WHERE FLD_PLAYERID=@FLD_PLAYERID", ("@FLD_PLAYERID", playerId));
            const string insertSql = "INSERT INTO TBL_QUEST (FLD_PLAYERID, FLD_QUESTOPENINDEX, FLD_QUESTFININDEX, FLD_QUEST) VALUES(@FLD_PLAYERID, @FLD_QUESTOPENINDEX, @FLD_QUESTFININDEX, @FLD_QUEST)";
            using var command = CreateCommand(connection, transaction, insertSql);
            AddParameter(command, "@FLD_PLAYERID", playerId);
            AddParameter(command, "@FLD_QUESTOPENINDEX", QuestStateCodec.Encode(hd.QuestUnitOpen));
            AddParameter(command, "@FLD_QUESTFININDEX", QuestStateCodec.Encode(hd.QuestUnit));
            AddParameter(command, "@FLD_QUEST", QuestStateCodec.Encode(hd.QuestFlag));
            DatabaseCommandUtil.ExecuteNonQuery(command);
        }

        private readonly record struct LimitedHeroRow(TLimitedHeroData Hero, string Snapshot);

        private static void SaveLimitedHeroes(
            IDbConnection connection,
            IDbTransaction transaction,
            bool useSqliteNullGuard,
            int playerId,
            THumInfoData hd,
            PlayDataSaveBatchTelemetry telemetry,
            int maxBatchSize)
        {
            ExecuteNonQuery(connection, transaction, "DELETE FROM TBL_LIMITED_HERO WHERE FLD_PLAYERID=@FLD_PLAYERID", ("@FLD_PLAYERID", playerId));
            if (hd.LimitedHeroes == null)
            {
                return;
            }

            var rows = new List<LimitedHeroRow>();
            var seenSlots = new HashSet<int>();
            foreach (TLimitedHeroData hero in hd.LimitedHeroes)
            {
                if (hero == null || string.IsNullOrWhiteSpace(hero.sHeroName))
                {
                    continue;
                }

                if (!seenSlots.Add(hero.Slot))
                {
                    DBShare.MainOutMessage($"[Warning] Duplicate limited hero slot ignored. PlayerId={playerId} Hero={hero.sHeroName} Slot={hero.Slot}");
                    continue;
                }

                string snapshot = EncodeLimitedHero(hero);
                if (string.IsNullOrWhiteSpace(snapshot))
                {
                    DBShare.MainOutMessage($"[Warning] Limited hero snapshot encode failed. PlayerId={playerId} Hero={hero.sHeroName}");
                    continue;
                }

                rows.Add(new LimitedHeroRow(hero, snapshot));
            }

            SqlBatchInsertExecutor.Execute(
                connection,
                transaction,
                "TBL_LIMITED_HERO",
                LimitedHeroColumns,
                LimitedHeroValues,
                rows,
                (command, suffix, row) =>
                {
                    TLimitedHeroData hero = row.Hero;
                    SetBatchParameter(command, "@FLD_PLAYERID" + suffix, playerId);
                    SetBatchParameter(command, "@FLD_SLOT" + suffix, hero.Slot);
                    SetBatchParameter(command, "@FLD_HERONAME" + suffix, DbString(hero.sHeroName, useSqliteNullGuard));
                    SetBatchParameter(command, "@FLD_SEALED" + suffix, hero.boSealed ? 1 : 0);
                    SetBatchParameter(command, "@FLD_JOB" + suffix, hero.btJob);
                    SetBatchParameter(command, "@FLD_LEVEL" + suffix, hero.Abil?.Level ?? 0);
                    SetBatchParameter(command, "@FLD_MAPNAME" + suffix, DbString(hero.sMapName, useSqliteNullGuard));
                    SetBatchParameter(command, "@FLD_CX" + suffix, hero.wCurrX);
                    SetBatchParameter(command, "@FLD_CY" + suffix, hero.wCurrY);
                    SetBatchParameter(command, "@FLD_SNAPSHOT" + suffix, DbString(row.Snapshot, useSqliteNullGuard));
                },
                telemetry,
                maxBatchSize);
        }

        private static void AddCharacterParameters(IDbCommand command, THumInfoData hd, bool useSqliteNullGuard)
        {
            AddParameter(command, "@FLD_ServerNum", 1);
            AddParameter(command, "@FLD_LoginID", DbString(hd.sAccount, useSqliteNullGuard));
            AddParameter(command, "@FLD_CharName", DbString(hd.sCharName, useSqliteNullGuard));
            AddParameter(command, "@FLD_MapName", DbString(hd.sCurMap, useSqliteNullGuard));
            AddParameter(command, "@FLD_CX", hd.wCurX);
            AddParameter(command, "@FLD_CY", hd.wCurY);
            AddParameter(command, "@FLD_Level", hd.Abil.Level);
            AddParameter(command, "@FLD_Dir", hd.btDir);
            AddParameter(command, "@FLD_Hair", hd.btHair);
            AddParameter(command, "@FLD_HairColor", hd.btHairColor);
            AddParameter(command, "@FLD_HairRgbActive", hd.boHairRgbColorActive ? 1 : 0);
            AddParameter(command, "@FLD_HairColorRed", hd.btHairColorRed);
            AddParameter(command, "@FLD_HairColorGreen", hd.btHairColorGreen);
            AddParameter(command, "@FLD_HairColorBlue", hd.btHairColorBlue);
            AddParameter(command, "@FLD_WearColor", hd.btWearColor);
            AddParameter(command, "@FLD_DailyQuestState", DbString(hd.sDailyQuestState, useSqliteNullGuard));
            AddParameter(command, "@FLD_ScriptCommandState", DbString(hd.sScriptCommandState, useSqliteNullGuard));
            AddParameter(command, "@FLD_Sex", hd.btSex);
            AddParameter(command, "@FLD_Job", hd.btJob);
            AddParameter(command, "@FLD_Gold", hd.nGold);
            AddParameter(command, "@FLD_GameGold", hd.nGameGold);
            AddParameter(command, "@FLD_GamePoint", hd.nGamePoint);
            AddParameter(command, "@FLD_HomeMap", DbString(hd.sHomeMap, useSqliteNullGuard));
            AddParameter(command, "@FLD_HomeX", hd.wHomeX);
            AddParameter(command, "@FLD_HomeY", hd.wHomeY);
            AddParameter(command, "@FLD_PkPoint", hd.nPKPoint);
            AddParameter(command, "@FLD_ReLevel", hd.btReLevel);
            AddParameter(command, "@FLD_AttatckMode", hd.btAttatckMode);
            AddParameter(command, "@FLD_FightZoneDieCount", hd.btFightZoneDieCount);
            AddParameter(command, "@FLD_BodyLuck", hd.dBodyLuck);
            AddParameter(command, "@FLD_IncHealth", hd.btIncHealth);
            AddParameter(command, "@FLD_IncSpell", hd.btIncSpell);
            AddParameter(command, "@FLD_IncHealing", hd.btIncHealing);
            AddParameter(command, "@FLD_CreditPoint", hd.btCreditPoint);
            AddParameter(command, "@FLD_BonusPoint", hd.nBonusPoint);
            AddParameter(command, "@FLD_HungerStatus", hd.nHungerStatus);
            AddParameter(command, "@FLD_PayMentPoint", hd.nPayMentPoint);
            AddParameter(command, "@FLD_LockLogon", hd.boLockLogon);
            AddParameter(command, "@FLD_MarryCount", hd.MarryCount);
            AddParameter(command, "@FLD_AllowGroup", hd.btAllowGroup);
            AddParameter(command, "@FLD_AllowGroupReCall", hd.boAllowGroupReCall);
            AddParameter(command, "@FLD_GroupRcallTime", hd.wGroupRcallTime);
            AddParameter(command, "@FLD_AllowGuildReCall", hd.boAllowGuildReCall);
            AddParameter(command, "@FLD_IsMaster", hd.boMaster);
            AddParameter(command, "@FLD_MasterName", DbString(hd.sMasterName, useSqliteNullGuard));
            AddParameter(command, "@FLD_DearName", DbString(hd.sDearName, useSqliteNullGuard));
            AddParameter(command, "@FLD_StoragePwd", DbString(hd.sStoragePwd, useSqliteNullGuard));
            AddParameter(command, "@FLD_Deleted", 0);
        }

        private static void AddAbilityParameters(IDbCommand command, THumInfoData hd, int playerId)
        {
            AddParameter(command, "@FLD_PlayerId", playerId);
            AddParameter(command, "@FLD_Level", hd.Abil.Level);
            AddParameter(command, "@FLD_Ac", hd.Abil.AC);
            AddParameter(command, "@FLD_Mac", hd.Abil.MAC);
            AddParameter(command, "@FLD_Dc", hd.Abil.DC);
            AddParameter(command, "@FLD_Mc", hd.Abil.MC);
            AddParameter(command, "@FLD_Sc", hd.Abil.SC);
            AddParameter(command, "@FLD_Hp", HUtil32.MakeLong(hd.Abil.HP, hd.Abil.AC));
            AddParameter(command, "@FLD_Mp", HUtil32.MakeLong(hd.Abil.MP, hd.Abil.MAC));
            AddParameter(command, "@FLD_MaxHP", hd.Abil.MaxHP);
            AddParameter(command, "@FLD_MAxMP", hd.Abil.MaxMP);
            AddParameter(command, "@FLD_Exp", hd.Abil.Exp);
            AddParameter(command, "@FLD_MaxExp", hd.Abil.MaxExp);
            AddParameter(command, "@FLD_Weight", hd.Abil.Weight);
            AddParameter(command, "@FLD_MaxWeight", hd.Abil.MaxWeight);
            AddParameter(command, "@FLD_WearWeight", hd.Abil.WearWeight);
            AddParameter(command, "@FLD_MaxWearWeight", hd.Abil.MaxWearWeight);
            AddParameter(command, "@FLD_HandWeight", hd.Abil.HandWeight);
            AddParameter(command, "@FLD_MaxHandWeight", hd.Abil.MaxHandWeight);
        }

        private static void AddBonusAbilityParameters(IDbCommand command, THumInfoData hd, int playerId)
        {
            var bonus = hd.BonusAbil ?? new TNakedAbility();
            AddParameter(command, "@FLD_PLAYERID", playerId);
            AddParameter(command, "@FLD_AC", bonus.AC);
            AddParameter(command, "@FLD_MAC", bonus.MAC);
            AddParameter(command, "@FLD_DC", bonus.DC);
            AddParameter(command, "@FLD_MC", bonus.MC);
            AddParameter(command, "@FLD_SC", bonus.SC);
            AddParameter(command, "@FLD_HP", bonus.HP);
            AddParameter(command, "@FLD_MP", bonus.MP);
            AddParameter(command, "@FLD_HIT", bonus.Hit);
            AddParameter(command, "@FLD_SPEED", bonus.Speed);
            AddParameter(command, "@FLD_RESERVED", bonus.X2);
        }

        private static void AddInventoryItemParameters(
            IDbCommand command,
            bool useSqliteNullGuard,
            int playerId,
            string charName,
            int position,
            TUserItem item,
            string suffix)
        {
            SetBatchParameter(command, "@FLD_PLAYERID" + suffix, playerId);
            SetBatchParameter(command, "@FLD_CHARNAME" + suffix, DbString(charName, useSqliteNullGuard));
            AddItemCoreParameters(command, position, item, suffix);
        }

        private static void AddStoredItemParameters(IDbCommand command, int playerId, int position, TUserItem item, string suffix)
        {
            SetBatchParameter(command, "@FLD_PLAYERID" + suffix, playerId);
            AddItemCoreParameters(command, position, item, suffix);
        }

        private static void AddItemCoreParameters(IDbCommand command, int position, TUserItem item, string suffix)
        {
            SetBatchParameter(command, "@FLD_POSITION" + suffix, position);
            SetBatchParameter(command, "@FLD_MAKEINDEX" + suffix, item.MakeIndex);
            SetBatchParameter(command, "@FLD_STDINDEX" + suffix, item.wIndex);
            SetBatchParameter(command, "@FLD_DURA" + suffix, item.Dura);
            SetBatchParameter(command, "@FLD_DURAMAX" + suffix, item.DuraMax);
            for (var i = 0; i < 14; i++)
            {
                var value = item.btValue != null && i < item.btValue.Length ? item.btValue[i] : 0;
                SetBatchParameter(command, "@FLD_VALUE" + i + suffix, value);
            }
            SetBatchParameter(command, "@FLD_COLORR" + suffix, item.ColorR);
            SetBatchParameter(command, "@FLD_COLORG" + suffix, item.ColorG);
            SetBatchParameter(command, "@FLD_COLORB" + suffix, item.ColorB);
            SetBatchParameter(command, "@FLD_WEAPONATOMTYPE" + suffix, item.WeaponAtomType);
            SetBatchParameter(command, "@FLD_WEAPONATOMPOWER" + suffix, item.WeaponAtomPower);
            SetBatchParameter(command, "@FLD_WEAPONMAGICTYPE" + suffix, item.WeaponMagicType);
        }

        private static void SetBatchParameter(IDbCommand command, string name, object value)
        {
            SqlBatchInsertExecutor.SetParameter(command, name, value);
        }

        private static bool ShouldSaveItem(TUserItem item)
        {
            return item != null && item.wIndex > 0 && item.MakeIndex > 0;
        }

        private static void ExecuteNonQuery(IDbConnection connection, IDbTransaction transaction, string sql, params (string Name, object Value)[] parameters)
        {
            using var command = CreateCommand(connection, transaction, sql);
            foreach (var parameter in parameters)
            {
                AddParameter(command, parameter.Name, parameter.Value);
            }

            DatabaseCommandUtil.ExecuteNonQuery(command);
        }

        private static IDbCommand CreateCommand(IDbConnection connection, IDbTransaction transaction, string sql)
        {
            var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = sql;
            return command;
        }

        private static void AddParameter(IDbCommand command, string name, object value)
        {
            DatabaseCommandUtil.AddParameter(command, name, value);
        }

        private static object DbString(string value, bool useSqliteNullGuard)
        {
            if (useSqliteNullGuard)
            {
                return value ?? string.Empty;
            }

            return value == null ? DBNull.Value : value;
        }

        private static string EncodeLimitedHero(TLimitedHeroData hero)
        {
            var bytes = ProtoBufDecoder.Serialize(hero);
            return bytes == null || bytes.Length == 0 ? string.Empty : Convert.ToBase64String(bytes);
        }
    }
}
