using MySqlConnector;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using SystemModule;
using SystemModule.Common;

namespace DBSvr
{
    public class MySqlPlayDataService : IPlayDataService
    {
        internal static int? LockWaitTimeoutSecondsOverrideForValidation { get; set; }
        internal static string SaveConnectionReadyFileForValidation { get; set; }
        internal static string SaveConnectionReleaseFileForValidation { get; set; }

        private static readonly BoundedSerialExecutor ValidationPoolExhaustionExecutor = new(8);
        private static CancellationTokenSource ValidationPoolExhaustionCancellation;
        private static Task ValidationPoolExhaustionTask;

        private readonly Dictionary<string, int> MirQuickList = null;
        private readonly TQuickIDList MirQuickIDList = null;
        private readonly Dictionary<int, int> QuickIndexIdList = null;
        private int _recordCount = 0;

        public MySqlPlayDataService()
        {
            MirQuickList = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            MirQuickIDList = new TQuickIDList();
            _recordCount = -1;
            QuickIndexIdList = new Dictionary<int, int>();
        }

        public void LoadQuickList()
        {
            bool boDeleted;
            IList<TQuickID> AccountList;
            IList<string> ChrNameList;
            string sAccount;
            string sChrName;
            const string sSQLString = "SELECT * FROM TBL_CHARACTER WHERE FLD_Deleted=0";
            MirQuickList.Clear();
            MirQuickIDList.Clear();
            QuickIndexIdList.Clear();
            _recordCount = -1;
            AccountList = new List<TQuickID>();
            ChrNameList = new List<string>();
            bool success = false;
            MySqlConnection dbConnection = Open(ref success);
            if (!success)
            {
                return;
            }
            try
            {

                var command = new MySqlCommand();
                command.CommandText = sSQLString;
                command.Connection = dbConnection;
                using var dr = (MySqlDataReader)DatabaseCommandUtil.ExecuteReader(command);
                var nIndex = 0;
                while (dr.Read())
                {
                    nIndex = dr.GetInt32("Id");
                    boDeleted = dr.GetBoolean("FLD_DELETED");
                    sAccount = dr.GetString("FLD_LOGINID");
                    sChrName = dr.GetString("FLD_CHARNAME");
                    if (!boDeleted && (!string.IsNullOrEmpty(sChrName)))
                    {
                        MirQuickList.Add(sChrName, nIndex);
                        AccountList.Add(new TQuickID()
                        {
                            sAccount = sAccount,
                            nSelectID = 0
                        });
                        ChrNameList.Add(sChrName);
                        QuickIndexIdList.Add(nIndex, nIndex);
                    }
                }
            }
            finally
            {
                Close(dbConnection);
            }
            for (var nIndex = 0; nIndex < AccountList.Count; nIndex++)
            {
                MirQuickIDList.AddRecord(AccountList[nIndex].sAccount, ChrNameList[nIndex], 0, AccountList[nIndex].nSelectID);
            }
            AccountList = null;
            ChrNameList = null;
            //m_MirQuickList.SortString(0, m_MirQuickList.Count - 1);
        }

        private MySqlConnection Open(ref bool success)
        {
            var dbConnection = new MySqlConnection(DBShare.DBConnection);
            try
            {
                dbConnection.Open();
                success = true;
            }
            catch (Exception e)
            {
                DBShare.MainOutMessage("打开数据库[MySql]失败.");
                DBShare.MainOutMessage(e.StackTrace);
                success = false;
            }
            return dbConnection;
        }

        private void Close(MySqlConnection dbConnection)
        {
            if (dbConnection != null)
            {
                dbConnection.Close();
                dbConnection.Dispose();
            }
        }

        private static byte ReadByte(MySqlDataReader reader, string name)
        {
            var value = reader[name];
            return value == null || value is DBNull ? (byte)0 : Convert.ToByte(value);
        }

        private static short ReadInt16(MySqlDataReader reader, string name)
        {
            var value = reader[name];
            return value == null || value is DBNull ? (short)0 : Convert.ToInt16(value);
        }

        private static ushort ReadUInt16(MySqlDataReader reader, string name)
        {
            var value = reader[name];
            return value == null || value is DBNull ? (ushort)0 : Convert.ToUInt16(value);
        }

        private static void ReadItemNameColor(MySqlDataReader reader, TUserItem item)
        {
            if (item == null)
            {
                return;
            }

            item.ColorR = ReadOptionalByte(reader, "FLD_COLORR");
            item.ColorG = ReadOptionalByte(reader, "FLD_COLORG");
            item.ColorB = ReadOptionalByte(reader, "FLD_COLORB");
        }

        private static void ReadItemWeaponAtom(MySqlDataReader reader, TUserItem item)
        {
            if (item == null)
            {
                return;
            }

            item.WeaponAtomType = ReadOptionalByte(reader, "FLD_WEAPONATOMTYPE");
            item.WeaponAtomPower = ReadOptionalByte(reader, "FLD_WEAPONATOMPOWER");
            item.WeaponMagicType = ReadOptionalByte(reader, "FLD_WEAPONMAGICTYPE");
        }

        private static byte ReadOptionalByte(MySqlDataReader reader, string name)
        {
            try
            {
                var ordinal = reader.GetOrdinal(name);
                return reader.IsDBNull(ordinal) ? (byte)0 : Convert.ToByte(reader.GetValue(ordinal));
            }
            catch (IndexOutOfRangeException)
            {
                return 0;
            }
            catch (InvalidOperationException)
            {
                return 0;
            }
            catch (FormatException)
            {
                return 0;
            }
            catch (OverflowException)
            {
                return 0;
            }
        }

        private static string ReadOptionalString(MySqlDataReader reader, string name)
        {
            try
            {
                var ordinal = reader.GetOrdinal(name);
                return reader.IsDBNull(ordinal) ? string.Empty : Convert.ToString(reader.GetValue(ordinal)) ?? string.Empty;
            }
            catch (IndexOutOfRangeException)
            {
                return string.Empty;
            }
            catch (InvalidOperationException)
            {
                return string.Empty;
            }
        }

        private MySqlConnection OpenSaveConnection()
        {
            var dbConnection = new MySqlConnection(DBShare.DBConnection);
            dbConnection.Open();
            ApplyValidationSessionOptions(dbConnection);
            SignalSaveConnectionForValidation(dbConnection);
            return dbConnection;
        }

        private static void ApplyValidationSessionOptions(MySqlConnection connection)
        {
            if (!LockWaitTimeoutSecondsOverrideForValidation.HasValue)
            {
                return;
            }

            SetSessionTimeout(connection, "innodb_lock_wait_timeout", LockWaitTimeoutSecondsOverrideForValidation.Value);
            SetSessionTimeout(connection, "lock_wait_timeout", LockWaitTimeoutSecondsOverrideForValidation.Value);
        }

        private static void SetSessionTimeout(MySqlConnection connection, string variableName, int timeoutSeconds)
        {
            using var command = connection.CreateCommand();
            command.CommandText = "SET SESSION " + variableName + "=@timeoutSeconds";
            DatabaseCommandUtil.AddParameter(command, "@timeoutSeconds", Math.Max(1, timeoutSeconds));
            DatabaseCommandUtil.ExecuteNonQuery(command);
        }

        private static void SignalSaveConnectionForValidation(MySqlConnection connection)
        {
            if (string.IsNullOrWhiteSpace(SaveConnectionReadyFileForValidation) ||
                string.IsNullOrWhiteSpace(SaveConnectionReleaseFileForValidation))
            {
                return;
            }

            try
            {
                using (var command = connection.CreateCommand())
                {
                    command.CommandText = "SELECT CONNECTION_ID()";
                    var connectionId = Convert.ToInt64(DatabaseCommandUtil.ExecuteScalar(command), CultureInfo.InvariantCulture);
                    Directory.CreateDirectory(Path.GetDirectoryName(SaveConnectionReadyFileForValidation) ?? ".");
                    File.WriteAllText(SaveConnectionReadyFileForValidation, connectionId.ToString(CultureInfo.InvariantCulture), System.Text.Encoding.UTF8);
                    DBShare.MainOutMessage("[DBSaveDrain] MySQL 验证保存连接已就绪: connectionId=" + connectionId);
                }

                var deadlineUtc = DateTime.UtcNow.AddSeconds(20);
                while (!File.Exists(SaveConnectionReleaseFileForValidation))
                {
                    if (DateTime.UtcNow >= deadlineUtc)
                    {
                        throw new TimeoutException("等待 MySQL 验证保存连接放行文件超时: " + SaveConnectionReleaseFileForValidation);
                    }

                    Thread.Sleep(100);
                }
            }
            catch (Exception ex)
            {
                DBShare.MainOutMessage("[DBSaveDrain] MySQL 验证保存连接断线钩子失败: " + ex.Message);
                throw;
            }
        }

        internal static void HoldSaveConnectionsForValidation(int connectionCount)
        {
            if (connectionCount <= 0)
            {
                return;
            }

            ValidationPoolExhaustionExecutor.Execute(() =>
            {
                if (ValidationPoolExhaustionTask != null && !ValidationPoolExhaustionTask.IsCompleted)
                {
                    return;
                }

                ValidationPoolExhaustionCancellation = new CancellationTokenSource();
                CancellationToken cancellationToken = ValidationPoolExhaustionCancellation.Token;
                ValidationPoolExhaustionTask = Task.Run(() => HoldSaveConnectionsUntilCanceled(connectionCount, cancellationToken));
            });
        }

        private static void HoldSaveConnectionsUntilCanceled(int connectionCount, CancellationToken cancellationToken)
        {
            var connections = new List<MySqlConnection>();
            try
            {
                for (var i = 0; i < connectionCount && !cancellationToken.IsCancellationRequested; i++)
                {
                    var connection = new MySqlConnection(DBShare.DBConnection);
                    connection.Open();
                    ApplyValidationSessionOptions(connection);
                    connections.Add(connection);
                }

                DBShare.MainOutMessage("[DBSaveDrain] MySQL 验证连接池占用已建立: count=" + connections.Count);
                while (!cancellationToken.IsCancellationRequested)
                {
                    Thread.Sleep(200);
                }
            }
            catch (Exception ex)
            {
                DBShare.MainOutMessage("[DBSaveDrain] MySQL 验证连接池占用建立失败: " + ex.Message);
            }
            finally
            {
                foreach (var connection in connections)
                {
                    try
                    {
                        connection.Dispose();
                    }
                    catch
                    {
                    }
                }

                DBShare.MainOutMessage("[DBSaveDrain] MySQL 验证连接池占用已释放。");
            }
        }

        internal static void ReleaseSaveConnectionsForValidation()
        {
            CancellationTokenSource cancellation = null;
            Task task = null;
            ValidationPoolExhaustionExecutor.Execute(() =>
            {
                cancellation = ValidationPoolExhaustionCancellation;
                task = ValidationPoolExhaustionTask;
            });

            if (cancellation == null)
            {
                return;
            }

            cancellation.Cancel();
            try
            {
                task?.Wait(TimeSpan.FromSeconds(5));
            }
            catch
            {
            }

            ValidationPoolExhaustionExecutor.Execute(() =>
            {
                if (ReferenceEquals(ValidationPoolExhaustionCancellation, cancellation))
                {
                    ValidationPoolExhaustionCancellation = null;
                    ValidationPoolExhaustionTask = null;
                }
            });
            cancellation.Dispose();
        }

        public int Index(string sName)
        {
            if (MirQuickList.ContainsKey(sName))
            {
                return MirQuickList[sName];
            }
            return -1;
        }

        public int Get(int nIndex, ref THumDataInfo HumanRCD)
        {
            int result = -1;
            // nIndex is the real playerId (TBL_CHARACTER.ID), not a 0-based list index.
            if (nIndex <= 0)
            {
                return result;
            }
            if (GetRecord(nIndex, ref HumanRCD))
            {
                result = nIndex;
            }
            return result;
        }

        public bool Update(int nIndex, ref THumDataInfo HumanRCD)
        {
            if (nIndex <= 0)
            {
                return false;
            }
            return UpdateRecord(nIndex, ref HumanRCD);
        }

        public bool UpdateQryChar(int nIndex, TQueryChr QueryChrRcd)
        {
            if (nIndex <= 0)
            {
                return false;
            }
            return UpdateChrRecord(nIndex, QueryChrRcd);
        }

        private bool UpdateChrRecord(int playerId, TQueryChr QueryChrRcd)
        {
            bool result = false;
            MySqlConnection dbConnection = Open(ref result);
            try
            {
                if (!result)
                {
                    return false;
                }
                const string sStrString = "UPDATE TBL_CHARACTER SET FLD_SEX=@FLD_SEX, FLD_JOB=@FLD_JOB WHERE ID=@ID";
                var command = new MySqlCommand();
                command.CommandText = sStrString;
                DatabaseCommandUtil.AddParameter(command, "@FLD_SEX", QueryChrRcd.btSex);
                DatabaseCommandUtil.AddParameter(command, "@FLD_JOB", QueryChrRcd.btJob);
                DatabaseCommandUtil.AddParameter(command, "@ID", playerId);
                command.Connection = dbConnection;
                try
                {
                    DatabaseCommandUtil.ExecuteNonQuery(command);
                    result = true;
                }
                catch
                {
                    DBShare.MainOutMessage("[Exception] MySqlHumDB.UpdateChrRecord");
                    result = false;
                }
            }
            finally
            {
                Close(dbConnection);
            }
            return result;
        }

        public bool Add(ref THumDataInfo HumanRCD)
        {
            bool result = false;
            int nIndex;
            string sChrName = HumanRCD.Header.sName;
            if (MirQuickList.TryGetValue(sChrName, out nIndex))
            {
                if (nIndex >= 0)
                {
                    return false;
                }
            }
            else
            {
                nIndex = _recordCount;
                _recordCount++;
                if (AddRecord(ref nIndex, ref HumanRCD))
                {
                    MirQuickList.Add(sChrName, nIndex);
                    QuickIndexIdList.Add(nIndex, nIndex);
                    result = true;
                }
            }
            return result;
        }

        private bool GetRecord(int playerId, ref THumDataInfo HumanRCD)
        {
            if (playerId <= 0)
            {
                return false;
            }
            GetChrRecord(playerId, ref HumanRCD);
            if (HumanRCD == null)
            {
                return false;
            }
            GetAbilGetRecord(playerId, ref HumanRCD);
            GetBonusAbilRecord(playerId, ref HumanRCD);
            GetMagicRecord(playerId, ref HumanRCD);
            GetItemRecord(playerId, ref HumanRCD);
            GetStorageRecord(playerId, ref HumanRCD);
            GetPlayerStatus(playerId, ref HumanRCD);
            GetQuestRecord(playerId, ref HumanRCD);
            GetLimitedHeroRecord(playerId, ref HumanRCD);
            return true;
        }

        private void GetChrRecord(int playerId, ref THumDataInfo HumanRCD)
        {
            var success = false;
            MySqlConnection dbConnection = Open(ref success);
            if (!success)
            {
                return;
            }
            const string sSQLString = "SELECT * FROM TBL_CHARACTER WHERE ID=@ID";
            var command = new MySqlCommand();
            try
            {
                command.CommandText = sSQLString;
                command.Connection = dbConnection;
                DatabaseCommandUtil.AddParameter(command, "@ID", playerId);
                using var dr = (MySqlDataReader)DatabaseCommandUtil.ExecuteReader(command);
                while (dr.Read())
                {
                    HumanRCD = new THumDataInfo();
                    HumanRCD.Data.Initialization();
                    HumanRCD.Data.sAccount = dr.GetString("FLD_LOGINID");
                    HumanRCD.Header.sName = dr.GetString("FLD_CHARNAME");
                    HumanRCD.Header.boDeleted = dr.GetBoolean("FLD_DELETED");
                    HumanRCD.Header.dCreateDate = HUtil32.DateTimeToDouble(dr.GetDateTime("FLD_CREATEDATE"));
                    HumanRCD.Data.sCharName = dr.GetString("FLD_CHARNAME");
                    if (!dr.IsDBNull(dr.GetOrdinal("FLD_MAPNAME")))
                    {
                        HumanRCD.Data.sCurMap = dr.GetString("FLD_MAPNAME");
                    }
                    HumanRCD.Data.wCurX = ReadInt16(dr, "FLD_CX");
                    HumanRCD.Data.wCurY = ReadInt16(dr, "FLD_CY");
                    HumanRCD.Data.btDir = ReadByte(dr, "FLD_DIR");
                    HumanRCD.Data.btHair = ReadByte(dr, "FLD_HAIR");
                    HumanRCD.Data.btHairColor = ReadOptionalByte(dr, "FLD_HairColor");
                    HumanRCD.Data.boHairRgbColorActive = ReadOptionalByte(dr, "FLD_HairRgbActive") != 0;
                    HumanRCD.Data.btHairColorRed = ReadOptionalByte(dr, "FLD_HairColorRed");
                    HumanRCD.Data.btHairColorGreen = ReadOptionalByte(dr, "FLD_HairColorGreen");
                    HumanRCD.Data.btHairColorBlue = ReadOptionalByte(dr, "FLD_HairColorBlue");
                    HumanRCD.Data.btWearColor = ReadOptionalByte(dr, "FLD_WearColor");
                    HumanRCD.Data.sDailyQuestState = ReadOptionalString(dr, "FLD_DailyQuestState");
                    HumanRCD.Data.sScriptCommandState = ReadOptionalString(dr, "FLD_ScriptCommandState");
                    HumanRCD.Data.btSex = ReadByte(dr, "FLD_SEX");
                    HumanRCD.Data.btJob = ReadByte(dr, "FLD_JOB");
                    HumanRCD.Data.nGold = dr.GetInt32("FLD_GOLD");
                    if (!dr.IsDBNull(dr.GetOrdinal("FLD_HOMEMAP")))
                    {
                        HumanRCD.Data.sHomeMap = dr.GetString("FLD_HOMEMAP");
                    }
                    HumanRCD.Data.wHomeX = ReadInt16(dr, "FLD_HOMEX");
                    HumanRCD.Data.wHomeY = ReadInt16(dr, "FLD_HOMEY");
                    if (!dr.IsDBNull(dr.GetOrdinal("FLD_DearName")))
                    {
                        HumanRCD.Data.sDearName = dr.GetString("FLD_DearName");
                    }
                    if (!dr.IsDBNull(dr.GetOrdinal("FLD_MasterName")))
                    {
                        HumanRCD.Data.sMasterName = dr.GetString("FLD_MasterName");
                    }
                    HumanRCD.Data.boMaster = dr.GetBoolean("FLD_IsMaster");
                    HumanRCD.Data.btCreditPoint = (byte)dr.GetInt32("FLD_CREDITPOINT");
                    if (!dr.IsDBNull(dr.GetOrdinal("FLD_StoragePwd")))
                    {
                        HumanRCD.Data.sStoragePwd = dr.GetString("FLD_StoragePwd");
                    }
                    HumanRCD.Data.btReLevel = ReadByte(dr, "FLD_ReLevel");
                    HumanRCD.Data.boLockLogon = dr.GetBoolean("FLD_LOCKLOGON");
                    HumanRCD.Data.nBonusPoint = dr.GetInt32("FLD_BONUSPOINT");
                    HumanRCD.Data.nGameGold = dr.GetInt32("FLD_GameGold");
                    HumanRCD.Data.nGamePoint = dr.GetInt32("FLD_GamePoint");
                    HumanRCD.Data.nPayMentPoint = dr.GetInt32("FLD_PayMentPoint");
                    HumanRCD.Data.nPKPoint = dr.GetInt32("FLD_PkPoint");
                    HumanRCD.Data.nHungerStatus = dr.GetInt32("FLD_HungerStatus");
                    HumanRCD.Data.MarryCount = ReadByte(dr, "FLD_MarryCount");
                    HumanRCD.Data.btAllowGroup = (byte)dr.GetInt32("FLD_AllowGroup");
                    HumanRCD.Data.btAttatckMode = ReadByte(dr, "FLD_AttatckMode");
                    HumanRCD.Data.btIncHealth = ReadByte(dr, "FLD_IncHealth");
                    HumanRCD.Data.btIncSpell = ReadByte(dr, "FLD_IncSpell");
                    HumanRCD.Data.btIncHealing = ReadByte(dr, "FLD_IncHealing");
                    HumanRCD.Data.btFightZoneDieCount = ReadByte(dr, "FLD_FightZoneDieCount");
                    HumanRCD.Data.boAllowGuildReCall = dr.GetBoolean("FLD_AllowGuildReCall");
                    HumanRCD.Data.boAllowGroupReCall = dr.GetBoolean("FLD_AllowGroupReCall");
                    HumanRCD.Data.wGroupRcallTime = ReadInt16(dr, "FLD_GroupRcallTime");
                    HumanRCD.Data.dBodyLuck = dr.GetDouble("FLD_BodyLuck");
                }
                dr.Close();
                dr.Dispose();
            }
            catch (Exception ex)
            {
                DBShare.MainOutMessage("[Exception] MySqlHumDB.GetChrRecord");
                DBShare.MainOutMessage(ex.StackTrace);
            }
            finally
            {
                Close(dbConnection);
            }
        }

        private void GetAbilGetRecord(int playerId, ref THumDataInfo HumanRCD)
        {
            bool success = false;
            MySqlConnection dbConnection = Open(ref success);
            if (!success)
            {
                return;
            }
            int dw;
            var command = new MySqlCommand();
            try
            {
                command.CommandText = "select * from TBL_CHARACTER_ABLITY where FLD_PLAYERID=@FLD_PLAYERID";
                command.Connection = dbConnection;
                DatabaseCommandUtil.AddParameter(command, "@FLD_PLAYERID", playerId);
                using var dr = (MySqlDataReader)DatabaseCommandUtil.ExecuteReader(command);
                if (dr.Read())
                {
                    HumanRCD.Data.Abil.Level = ReadUInt16(dr, "FLD_LEVEL");
                    dw = dr.GetInt32("FLD_HP");
                    HumanRCD.Data.Abil.HP = HUtil32.LoWord(dw);
                    HumanRCD.Data.Abil.AC = HUtil32.HiWord(dw);
                    dw = dr.GetInt32("FLD_MP");
                    HumanRCD.Data.Abil.MP = HUtil32.LoWord(dw);
                    HumanRCD.Data.Abil.MAC = HUtil32.HiWord(dw);
                    HumanRCD.Data.Abil.DC = dr.GetInt32("FLD_DC");
                    HumanRCD.Data.Abil.MC = dr.GetInt32("FLD_MC");
                    HumanRCD.Data.Abil.SC = dr.GetInt32("FLD_SC");
                    HumanRCD.Data.Abil.MaxHP = ReadUInt16(dr, "FLD_MaxHP");
                    HumanRCD.Data.Abil.MaxMP = ReadUInt16(dr, "FLD_MAxMP");
                    HumanRCD.Data.Abil.Exp = dr.GetInt32("FLD_EXP");
                    HumanRCD.Data.Abil.MaxExp = dr.GetInt32("FLD_MaxExp");
                    HumanRCD.Data.Abil.Weight = ReadUInt16(dr, "FLD_Weight");
                    HumanRCD.Data.Abil.MaxWeight = ReadUInt16(dr, "FLD_MaxWeight");
                    HumanRCD.Data.Abil.WearWeight = ReadUInt16(dr, "FLD_WearWeight");
                    HumanRCD.Data.Abil.MaxWearWeight = ReadUInt16(dr, "FLD_MaxWearWeight");
                    HumanRCD.Data.Abil.HandWeight = ReadUInt16(dr, "FLD_HandWeight");
                    HumanRCD.Data.Abil.MaxHandWeight = ReadUInt16(dr, "FLD_MaxHandWeight");
                }
                dr.Close();
                dr.Dispose();
            }
            catch (Exception ex)
            {
                DBShare.MainOutMessage("[Exception] MySqlHumDB.GetAbilGetRecord");
                DBShare.MainOutMessage(ex.StackTrace);
            }
            finally
            {
                Close(dbConnection);
            }
        }

        private void GetBonusAbilRecord(int playerId, ref THumDataInfo HumanRCD)
        {
            bool success = false;
            MySqlConnection dbConnection = Open(ref success);
            if (!success)
            {
                return;
            }
            const string sSQLString = "SELECT * FROM TBL_BONUSABILITY WHERE FLD_PLAYERID=@FLD_PLAYERID";
            var command = new MySqlCommand();
            command.Connection = dbConnection;
            try
            {
                command.CommandText = sSQLString;
                DatabaseCommandUtil.AddParameter(command, "@FLD_PLAYERID", playerId);
                using var dr = (MySqlDataReader)DatabaseCommandUtil.ExecuteReader(command);
                if (dr.Read())
                {
                    if (HumanRCD.Data.BonusAbil == null)
                    {
                        HumanRCD.Data.BonusAbil = new TNakedAbility();
                    }
                    HumanRCD.Data.BonusAbil.AC = ReadUInt16(dr, "FLD_AC");
                    HumanRCD.Data.BonusAbil.MAC = ReadUInt16(dr, "FLD_MAC");
                    HumanRCD.Data.BonusAbil.DC = ReadUInt16(dr, "FLD_DC");
                    HumanRCD.Data.BonusAbil.MC = ReadUInt16(dr, "FLD_MC");
                    HumanRCD.Data.BonusAbil.SC = ReadUInt16(dr, "FLD_SC");
                    HumanRCD.Data.BonusAbil.HP = ReadUInt16(dr, "FLD_HP");
                    HumanRCD.Data.BonusAbil.MP = ReadUInt16(dr, "FLD_MP");
                    HumanRCD.Data.BonusAbil.Hit = ReadByte(dr, "FLD_HIT");
                    HumanRCD.Data.BonusAbil.Speed = dr.GetInt32("FLD_SPEED");
                    HumanRCD.Data.BonusAbil.X2 = ReadByte(dr, "FLD_RESERVED");
                }
                dr.Close();
                dr.Dispose();
            }
            catch (Exception)
            {
                DBShare.MainOutMessage("[Exception] MySqlHumDB.GetBonusAbilRecord");
            }
            finally
            {
                Close(dbConnection);
            }
        }

        private void GetMagicRecord(int playerId, ref THumDataInfo HumanRCD)
        {
            bool success = false;
            MySqlConnection dbConnection = Open(ref success);
            if (!success)
            {
                return;
            }
            const string sSQLString = "SELECT * FROM TBL_CHARACTER_MAGIC WHERE FLD_PLAYERID=@FLD_PLAYERID ORDER BY FLD_MAGICID";
            var command = new MySqlCommand();
            try
            {
                for (int i = 0; i < HumanRCD.Data.Magic.Length; i++)
                {
                    HumanRCD.Data.Magic[i] = new TMagicRcd();
                }
                command.Connection = dbConnection;
                command.CommandText = sSQLString;
                DatabaseCommandUtil.AddParameter(command, "@FLD_PLAYERID", playerId);
                using var dr = (MySqlDataReader)DatabaseCommandUtil.ExecuteReader(command);
                var position = 0;
                var seen = new HashSet<ushort>();
                while (dr.Read())
                {
                    // Defensive: some schemas store these columns as strings; Convert handles both numeric and text.
                    ushort magicId = ReadUInt16(dr["FLD_MAGICID"]);
                    if (magicId == 0 || !seen.Add(magicId))
                        continue;

                    if ((uint)position >= (uint)HumanRCD.Data.Magic.Length)
                        break;

                    HumanRCD.Data.Magic[position].wMagIdx = magicId;
                    HumanRCD.Data.Magic[position].btKey = (byte)ReadInt32(dr["FLD_USEKEY"]);
                    HumanRCD.Data.Magic[position].btLevel = (byte)ReadInt32(dr["FLD_LEVEL"]);
                    HumanRCD.Data.Magic[position].nTranPoint = ReadInt32(dr["FLD_CURRTRAIN"]);
                    position++;
                }
                dr.Close();
                dr.Dispose();
            }
            catch (Exception)
            {
                DBShare.MainOutMessage("[Exception] MySqlHumDB.GetMagicRecord");
            }
            finally
            {
                Close(dbConnection);
            }

            static int ReadInt32(object value)
            {
                if (value == null || value is DBNull)
                    return 0;
                if (value is int i)
                    return i;
                if (value is long l)
                    return l is < int.MinValue or > int.MaxValue ? 0 : (int)l;
                if (value is short s)
                    return s;
                if (value is byte b)
                    return b;
                if (value is string text)
                    return int.TryParse(text, out int parsed) ? parsed : 0;
                try { return Convert.ToInt32(value); } catch { return 0; }
            }

            static ushort ReadUInt16(object value)
            {
                if (value == null || value is DBNull)
                    return 0;
                if (value is ushort u)
                    return u;
                if (value is short s)
                    return s <= 0 ? (ushort)0 : (ushort)s;
                if (value is int i)
                    return i <= 0 ? (ushort)0 : (ushort)Math.Min(i, ushort.MaxValue);
                if (value is long l)
                    return l <= 0 ? (ushort)0 : (ushort)Math.Min(l, ushort.MaxValue);
                if (value is string text)
                    return ushort.TryParse(text, out ushort parsed) ? parsed : (ushort)0;
                try { return Convert.ToUInt16(value); } catch { return 0; }
            }
        }

        private void GetItemRecord(int playerId, ref THumDataInfo HumanRCD)
        {
            bool success = false;
            MySqlConnection dbConnection = Open(ref success);
            if (!success)
            {
                return;
            }
            // 装备位(>=0)优先于包裹(-1)，避免历史脏数据(同一 MakeIndex 同时出现在装备与包裹)在加载时表现为“既装备又在包裹里”。
            const string sSQLString = "SELECT * FROM TBL_ITEM WHERE FLD_PLAYERID=@FLD_PLAYERID ORDER BY FLD_POSITION DESC, FLD_MAKEINDEX";
            var command = new MySqlCommand();
            try
            {
                command.Connection = dbConnection;
                command.CommandText = sSQLString;
                DatabaseCommandUtil.AddParameter(command, "@FLD_PLAYERID", playerId);
                using var dr = (MySqlDataReader)DatabaseCommandUtil.ExecuteReader(command);
                var i = 0;
                var seenMakeIndexes = new HashSet<int>();
                for (var j = 0; j < HumanRCD.Data.HumItems.Length; j++)
                {
                    HumanRCD.Data.HumItems[j] = new TUserItem();
                }
                for (int j = 0; j < HumanRCD.Data.BagItems.Length; j++)
                {
                    HumanRCD.Data.BagItems[j] = new TUserItem();
                }
                while (dr.Read())
                {
                    int makeIndex = dr.GetInt32("FLD_MAKEINDEX");
                    if (makeIndex <= 0)
                    {
                        continue;
                    }
                    if (!seenMakeIndexes.Add(makeIndex))
                    {
                        DBShare.MainOutMessage($"[Warning] Duplicate MakeIndex in TBL_ITEM ignored. PlayerId={playerId} MakeIndex={makeIndex}");
                        continue;
                    }

                    var nPosition = dr.GetInt32("FLD_POSITION");
                    if (nPosition >= 0 && nPosition < HumanRCD.Data.HumItems.Length)
                    {
                        HumanRCD.Data.HumItems[nPosition].MakeIndex = makeIndex;
                        HumanRCD.Data.HumItems[nPosition].wIndex = ReadUInt16(dr, "FLD_STDINDEX");
                        HumanRCD.Data.HumItems[nPosition].Dura = ReadUInt16(dr, "FLD_DURA");
                        HumanRCD.Data.HumItems[nPosition].DuraMax = ReadUInt16(dr, "FLD_DURAMAX");
                        for (var ii = 0; ii < 14; ii++)
                        {
                            HumanRCD.Data.HumItems[nPosition].btValue[ii] = (byte)dr.GetInt32($"FLD_VALUE{ii}");
                        }
                        ReadItemNameColor(dr, HumanRCD.Data.HumItems[nPosition]);
                        ReadItemWeaponAtom(dr, HumanRCD.Data.HumItems[nPosition]);
                    }
                    else
                    {
                        if (i > HumanRCD.Data.BagItems.Length - 1)
                        {
                            break;
                        }
                        HumanRCD.Data.BagItems[i].MakeIndex = makeIndex;
                        HumanRCD.Data.BagItems[i].wIndex = ReadUInt16(dr, "FLD_STDINDEX");
                        HumanRCD.Data.BagItems[i].Dura = ReadUInt16(dr, "FLD_DURA");
                        HumanRCD.Data.BagItems[i].DuraMax = ReadUInt16(dr, "FLD_DURAMAX");
                        for (var ii = 0; ii < 14; ii++)
                        {
                            HumanRCD.Data.BagItems[i].btValue[ii] = (byte)dr.GetInt32($"FLD_VALUE{ii}");
                        }
                        ReadItemNameColor(dr, HumanRCD.Data.BagItems[i]);
                        ReadItemWeaponAtom(dr, HumanRCD.Data.BagItems[i]);
                        i++;
                    }
                }
                dr.Close();
                dr.Dispose();
            }
            catch (Exception ex)
            {
                DBShare.MainOutMessage("[Exception] MySqlHumDB.GetItemRecord:" + ex.StackTrace);
            }
            finally
            {
                Close(dbConnection);
            }
        }

        private void GetStorageRecord(int playerId, ref THumDataInfo HumanRCD)
        {
            bool success = false;
            MySqlConnection dbConnection = Open(ref success);
            if (!success)
            {
                return;
            }
            for (int i = 0; i < HumanRCD.Data.StorageItems.Length; i++)
            {
                HumanRCD.Data.StorageItems[i] = new TUserItem();
            }
            const string sSQLString = "SELECT * FROM TBL_Storages WHERE FLD_PLAYERID=@FLD_PLAYERID ORDER BY FLD_POSITION";
            var command = new MySqlCommand();
            try
            {
                command.CommandText = sSQLString;
                command.Connection = dbConnection;
                DatabaseCommandUtil.AddParameter(command, "@FLD_PLAYERID", playerId);
                var dr = (MySqlDataReader)DatabaseCommandUtil.ExecuteReader(command);
                var unlimitedStorageItems = new List<TUserItem>();
                var nextNormalSlot = 0;
                while (dr.Read())
                {
                    var position = dr.GetInt32("FLD_POSITION");
                    var userItem = new TUserItem
                    {
                        MakeIndex = dr.GetInt32("FLD_MAKEINDEX"),
                        wIndex = ReadUInt16(dr, "FLD_STDINDEX"),
                        Dura = ReadUInt16(dr, "FLD_DURA"),
                        DuraMax = ReadUInt16(dr, "FLD_DURAMAX")
                    };
                    for (var ii = 0; ii < 14; ii++)
                    {
                        userItem.btValue[ii] = ReadByte(dr, string.Format("FLD_VALUE{0}", ii));
                    }
                    ReadItemNameColor(dr, userItem);
                    ReadItemWeaponAtom(dr, userItem);

                    if (position >= THumInfoData.UnlimitedStoragePositionOffset)
                    {
                        unlimitedStorageItems.Add(userItem);
                        continue;
                    }

                    if (position >= 0 && position < HumanRCD.Data.StorageItems.Length)
                    {
                        HumanRCD.Data.StorageItems[position] = userItem;
                        if (position == nextNormalSlot)
                        {
                            while (nextNormalSlot < HumanRCD.Data.StorageItems.Length
                                && HumanRCD.Data.StorageItems[nextNormalSlot].wIndex > 0)
                            {
                                nextNormalSlot++;
                            }
                        }
                        continue;
                    }

                    while (nextNormalSlot < HumanRCD.Data.StorageItems.Length
                        && HumanRCD.Data.StorageItems[nextNormalSlot].wIndex > 0)
                    {
                        nextNormalSlot++;
                    }
                    if (nextNormalSlot < HumanRCD.Data.StorageItems.Length)
                    {
                        HumanRCD.Data.StorageItems[nextNormalSlot++] = userItem;
                    }
                }
                HumanRCD.Data.UnlimitedStorageItems = unlimitedStorageItems.ToArray();
                dr.Close();
                dr.Dispose();
            }
            catch (Exception ex)
            {
                DBShare.MainOutError(
                    "Persistence",
                    "StorageRecord.ReadFailed",
                    ex,
                    "MySQL 仓库记录读取失败。");
            }
            finally
            {
                Close(dbConnection);
            }
        }

        private void GetPlayerStatus(int playerId, ref THumDataInfo HumanRCD)
        {
            bool success = false;
            MySqlConnection dbConnection = Open(ref success);
            if (!success)
            {
                return;
            }
            const string sSQLString = "SELECT FLD_Status FROM TBL_CHARACTER_STATUS WHERE FLD_PlayerId=@FLD_PlayerId";
            var command = new MySqlCommand();
            command.Connection = dbConnection;
            try
            {
                command.CommandText = sSQLString;
                DatabaseCommandUtil.AddParameter(command, "@FLD_PlayerId", playerId);
                using var dr = (MySqlDataReader)DatabaseCommandUtil.ExecuteReader(command);
                if (dr.Read())
                {
                    var sTmp = dr.IsDBNull(0) ? string.Empty : dr.GetString(0);
                    var i = 0;
                    var str = string.Empty;
                    while (!string.IsNullOrEmpty(sTmp))
                    {
                        sTmp = HUtil32.GetValidStr3(sTmp, ref str, new[] { "/" });
                        if (i > HumanRCD.Data.wStatusTimeArr.GetUpperBound(0))
                        {
                            break;
                        }
                        HumanRCD.Data.wStatusTimeArr[i] = Convert.ToUInt16(str);
                        i++;
                    }
                }
                dr.Close();
                dr.Dispose();
            }
            catch (Exception)
            {
                DBShare.MainOutMessage("[Exception] MySqlHumDB.GetPlayerStatus");
            }
            finally
            {
                Close(dbConnection);
            }
        }

        private bool AddRecord(ref int nIndex, ref THumDataInfo HumanRCD)
        {
            return InsertRecord(HumanRCD.Data, ref nIndex);
        }

        private bool InsertRecord(THumInfoData hd, ref int nIndex)
        {
            try
            {
                nIndex = PlayDataSaveExecutor.InsertCharacter(DatabaseProviderKind.MySql, OpenSaveConnection, useSqliteNullGuard: false, hd);
                return true;
            }
            catch (Exception ex)
            {
                DBShare.MainOutMessage("[Exception] MySqlHumDB.InsertRecord");
                DBShare.MainOutMessage(ex.StackTrace);
                return false;
            }
        }

        private bool UpdateRecord(int nIndex, ref THumDataInfo HumanRCD)
        {
            try
            {
                PlayDataSaveExecutor.UpdateCharacter(DatabaseProviderKind.MySql, OpenSaveConnection, useSqliteNullGuard: false, nIndex, HumanRCD);
                return true;
            }
            catch (Exception ex)
            {
                DBShare.MainOutMessage($"保存玩家[{HumanRCD.Header.sName}]数据失败. " + ex.Message);
            }
            return false;
        }

        private void GetQuestRecord(int playerId, ref THumDataInfo HumanRCD)
        {
            bool success = false;
            MySqlConnection dbConnection = Open(ref success);
            if (!success)
            {
                return;
            }
            try
            {
                using var command = dbConnection.CreateCommand();
                command.CommandText = "SELECT FLD_QUESTOPENINDEX, FLD_QUESTFININDEX, FLD_QUEST FROM TBL_QUEST WHERE FLD_PLAYERID=@FLD_PLAYERID";
                DatabaseCommandUtil.AddParameter(command, "@FLD_PLAYERID", playerId);
                using var dr = (MySqlDataReader)DatabaseCommandUtil.ExecuteReader(command);
                if (dr.Read())
                {
                    HumanRCD.Data.QuestUnitOpen = QuestStateCodec.Decode(dr.IsDBNull(0) ? string.Empty : dr.GetString(0));
                    HumanRCD.Data.QuestUnit = QuestStateCodec.Decode(dr.IsDBNull(1) ? string.Empty : dr.GetString(1));
                    HumanRCD.Data.QuestFlag = QuestStateCodec.Decode(dr.IsDBNull(2) ? string.Empty : dr.GetString(2));
                }
            }
            catch (Exception ex)
            {
                DBShare.MainOutMessage("[Exception] MySqlHumDB.GetQuestRecord");
                DBShare.MainOutMessage(ex.StackTrace);
            }
            finally
            {
                Close(dbConnection);
            }
        }

        private void GetLimitedHeroRecord(int playerId, ref THumDataInfo HumanRCD)
        {
            bool success = false;
            MySqlConnection dbConnection = Open(ref success);
            if (!success)
            {
                return;
            }
            try
            {
                var heroes = new List<TLimitedHeroData>();
                using var command = dbConnection.CreateCommand();
                command.CommandText = "SELECT FLD_SLOT, FLD_HERONAME, FLD_SEALED, FLD_JOB, FLD_LEVEL, FLD_MAPNAME, FLD_CX, FLD_CY, FLD_SNAPSHOT FROM TBL_LIMITED_HERO WHERE FLD_PLAYERID=@FLD_PLAYERID ORDER BY FLD_SLOT";
                DatabaseCommandUtil.AddParameter(command, "@FLD_PLAYERID", playerId);
                using var dr = (MySqlDataReader)DatabaseCommandUtil.ExecuteReader(command);
                while (dr.Read())
                {
                    var hero = DecodeLimitedHero(Convert.ToString(dr["FLD_SNAPSHOT"]));
                    hero ??= new TLimitedHeroData();
                    hero.Slot = ReadInt32(dr["FLD_SLOT"]);
                    hero.sHeroName = Convert.ToString(dr["FLD_HERONAME"]) ?? string.Empty;
                    hero.boSealed = ReadInt32(dr["FLD_SEALED"]) != 0;
                    hero.btJob = (byte)ReadInt32(dr["FLD_JOB"]);
                    hero.sMapName = Convert.ToString(dr["FLD_MAPNAME"]) ?? string.Empty;
                    hero.wCurrX = (short)ReadInt32(dr["FLD_CX"]);
                    hero.wCurrY = (short)ReadInt32(dr["FLD_CY"]);
                    heroes.Add(hero);
                }

                HumanRCD.Data.LimitedHeroes = heroes.ToArray();
            }
            catch (Exception ex)
            {
                DBShare.MainOutMessage("[Exception] MySqlHumDB.GetLimitedHeroRecord");
                DBShare.MainOutMessage(ex.StackTrace);
            }
            finally
            {
                Close(dbConnection);
            }

            static int ReadInt32(object value)
            {
                if (value == null || value is DBNull)
                    return 0;
                try { return Convert.ToInt32(value); } catch { return 0; }
            }
        }

        private static TLimitedHeroData DecodeLimitedHero(string snapshot)
        {
            if (string.IsNullOrWhiteSpace(snapshot))
            {
                return null;
            }

            try
            {
                return ProtoBufDecoder.DeSerialize<TLimitedHeroData>(Convert.FromBase64String(snapshot));
            }
            catch
            {
                return null;
            }
        }

        public int Find(string sChrName, StringDictionary List)
        {
            if (List == null || string.IsNullOrEmpty(sChrName))
            {
                return List?.Count ?? 0;
            }

            foreach (var item in MirQuickList)
            {
                if (!HUtil32.CompareLStr(item.Key, sChrName, sChrName.Length) || List.ContainsKey(item.Key))
                {
                    continue;
                }

                List.Add(item.Key, item.Value.ToString());
            }

            return List.Count;
        }

        public bool Delete(int nIndex)
        {
            if (nIndex <= 0)
            {
                return false;
            }
            if (!DeleteRecord(nIndex))
            {
                return false;
            }
            LoadQuickList();
            return true;
        }

        private bool DeleteRecord(int playerId)
        {
            bool result = false;
            bool success = false;
            MySqlConnection dbConnection = Open(ref success);
            if (!success)
            {
                return false;
            }
            var command = new MySqlCommand();
            command.Connection = dbConnection;
            command.CommandText = "UPDATE TBL_CHARACTER SET FLD_DELETED=1, FLD_LASTUPDATE=now() WHERE ID=@ID";
            DatabaseCommandUtil.AddParameter(command, "@ID", playerId);
            try
            {
                result = DatabaseCommandUtil.ExecuteNonQuery(command) > 0;
            }
            catch
            {
                result = false;
                DBShare.MainOutMessage("[Exception] MySqlHumDB.DeleteRecord");
            }
            finally
            {
                Close(dbConnection);
            }
            return result;
        }

        public int Count()
        {
            return MirQuickList.Count;
        }

        public bool Delete(string sChrName)
        {
            if (string.IsNullOrEmpty(sChrName))
            {
                return false;
            }
            if (!MirQuickList.TryGetValue(sChrName, out int playerId) || playerId <= 0)
            {
                return false;
            }
            if (!DeleteRecord(playerId))
            {
                return false;
            }
            LoadQuickList();
            return true;
        }

        public bool Rename(string oldName, string newName, out int playerId, out string message)
        {
            playerId = 0;
            message = string.Empty;
            oldName = NormalizeName(oldName);
            newName = NormalizeName(newName);
            if (string.IsNullOrWhiteSpace(oldName) || string.IsNullOrWhiteSpace(newName))
            {
                message = "角色名不能为空。";
                return false;
            }

            bool success = false;
            using var dbConnection = Open(ref success);
            if (!success)
            {
                message = "打开数据库失败。";
                return false;
            }

            using var transaction = dbConnection.BeginTransaction();
            try
            {
                playerId = ReadActivePlayerId(dbConnection, transaction, oldName);
                if (playerId <= 0)
                {
                    message = "数据库中未找到当前角色。";
                    transaction.Rollback();
                    return false;
                }

                if (NameExists(dbConnection, transaction, newName, playerId))
                {
                    message = "目标角色名已存在。";
                    transaction.Rollback();
                    return false;
                }

                ExecuteNonQuery(
                    dbConnection,
                    transaction,
                    "UPDATE TBL_CHARACTER SET FLD_CharName=@NewName, FLD_LASTUPDATE=CURRENT_TIMESTAMP WHERE Id=@PlayerId",
                    ("@NewName", newName),
                    ("@PlayerId", playerId));

                ExecuteNonQuery(
                    dbConnection,
                    transaction,
                    "UPDATE TBL_HUMRECORD SET FLD_CharName=@NewName, FLD_ModifyDate=CURRENT_TIMESTAMP WHERE UPPER(FLD_CharName)=@OldKey",
                    ("@NewName", newName),
                    ("@OldKey", NormalizeKey(oldName)));

                ExecuteNonQuery(
                    dbConnection,
                    transaction,
                    "UPDATE TBL_ITEM SET FLD_CHARNAME=@NewName WHERE FLD_PLAYERID=@PlayerId",
                    ("@NewName", newName),
                    ("@PlayerId", playerId));

                ExecuteNonQuery(
                    dbConnection,
                    transaction,
                    "UPDATE TBL_CHARACTER_STATUS SET FLD_CharName=@NewName WHERE FLD_PlayerId=@PlayerId",
                    ("@NewName", newName),
                    ("@PlayerId", playerId));

                ExecuteNonQuery(
                    dbConnection,
                    transaction,
                    "UPDATE TBL_CHARACTER SET FLD_MasterName=@NewName WHERE UPPER(FLD_MasterName)=@OldKey",
                    ("@NewName", newName),
                    ("@OldKey", NormalizeKey(oldName)));

                ExecuteNonQuery(
                    dbConnection,
                    transaction,
                    "UPDATE TBL_CHARACTER SET FLD_DearName=@NewName WHERE UPPER(FLD_DearName)=@OldKey",
                    ("@NewName", newName),
                    ("@OldKey", NormalizeKey(oldName)));

                transaction.Commit();
                LoadQuickList();
                return true;
            }
            catch (Exception ex)
            {
                try
                {
                    transaction.Rollback();
                }
                catch
                {
                }

                message = ex.Message;
                DBShare.MainOutMessage("[CHANGEUSERNAME] MySQL rename failed: " + ex);
                return false;
            }
        }

        private static int ReadActivePlayerId(MySqlConnection connection, MySqlTransaction transaction, string charName)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "SELECT Id FROM TBL_CHARACTER WHERE UPPER(FLD_CharName)=@NameKey AND COALESCE(FLD_Deleted,0)=0";
            DatabaseCommandUtil.AddParameter(command, "@NameKey", NormalizeKey(charName));
            var value = DatabaseCommandUtil.ExecuteScalar(command);
            return value == null || value is DBNull ? 0 : Convert.ToInt32(value, CultureInfo.InvariantCulture);
        }

        private static bool NameExists(MySqlConnection connection, MySqlTransaction transaction, string charName, int excludedPlayerId)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "SELECT COUNT(*) FROM TBL_CHARACTER WHERE UPPER(FLD_CharName)=@NameKey AND COALESCE(FLD_Deleted,0)=0 AND Id<>@PlayerId";
            DatabaseCommandUtil.AddParameter(command, "@NameKey", NormalizeKey(charName));
            DatabaseCommandUtil.AddParameter(command, "@PlayerId", excludedPlayerId);
            var value = DatabaseCommandUtil.ExecuteScalar(command);
            return value != null && value is not DBNull && Convert.ToInt32(value, CultureInfo.InvariantCulture) > 0;
        }

        private static void ExecuteNonQuery(
            MySqlConnection connection,
            MySqlTransaction transaction,
            string sql,
            params (string Name, object Value)[] parameters)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = sql;
            foreach (var parameter in parameters)
            {
                DatabaseCommandUtil.AddParameter(command, parameter.Name, parameter.Value);
            }

            DatabaseCommandUtil.ExecuteNonQuery(command);
        }

        private static string NormalizeName(string value)
        {
            return (value ?? string.Empty).Trim();
        }

        private static string NormalizeKey(string value)
        {
            return NormalizeName(value).ToUpperInvariant();
        }

        public int GetQryChar(int nIndex, ref TQueryChr QueryChrRcd)
        {
            int result = -1;
            const string sSQL = "SELECT * FROM TBL_CHARACTER WHERE ID=@ID";
            // nIndex is the real playerId (TBL_CHARACTER.ID).
            if (nIndex <= 0)
            {
                return result;
            }
            int PlayerId = nIndex;
            bool success = false;
            MySqlConnection dbConnection = Open(ref success);
            if (!success)
            {
                return -1;
            }
            try
            {
                var command = new MySqlCommand();
                try
                {
                    command.CommandText = sSQL;
                    command.Connection = dbConnection;
                    DatabaseCommandUtil.AddParameter(command, "@ID", PlayerId);
                    using var dr = (MySqlDataReader)DatabaseCommandUtil.ExecuteReader(command);
                    while (dr.Read())
                    {
                        QueryChrRcd.sName = dr.GetString("FLD_CHARNAME");
                        QueryChrRcd.btJob = ReadByte(dr, "FLD_JOB");
                        QueryChrRcd.btHair = ReadByte(dr, "FLD_HAIR");
                        QueryChrRcd.btSex = ReadByte(dr, "FLD_SEX");
                        QueryChrRcd.wLevel = ReadUInt16(dr, "FLD_LEVEL");
                    }
                }
                catch (Exception)
                {
                    DBShare.MainOutMessage("[Exception] MySqlHumDB.GetQryChar (1)");
                    return result;
                }
            }
            finally
            {
                Close(dbConnection);
            }
            result = nIndex;
            return result;
        }
    }
}
