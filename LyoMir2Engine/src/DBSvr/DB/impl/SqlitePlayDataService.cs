using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using SystemModule;
using SystemModule.Common;

namespace DBSvr
{
    public class SqlitePlayDataService : IPlayDataService
    {
        private readonly Dictionary<string, int> MirQuickList = null;
        private readonly TQuickIDList MirQuickIDList = null;
        private readonly Dictionary<int, int> QuickIndexIdList = null;
        private int _recordCount = 0;

        // Microsoft.Data.Sqlite throws "Value must be set" when a parameter value is null.
        private static string Nz(string value) => value ?? string.Empty;

        private static void ReadItemNameColor(SqliteDataReader reader, TUserItem item)
        {
            if (item == null)
            {
                return;
            }

            item.ColorR = ReadOptionalByte(reader, "FLD_COLORR");
            item.ColorG = ReadOptionalByte(reader, "FLD_COLORG");
            item.ColorB = ReadOptionalByte(reader, "FLD_COLORB");
        }

        private static void ReadItemWeaponAtom(SqliteDataReader reader, TUserItem item)
        {
            if (item == null)
            {
                return;
            }

            item.WeaponAtomType = ReadOptionalByte(reader, "FLD_WEAPONATOMTYPE");
            item.WeaponAtomPower = ReadOptionalByte(reader, "FLD_WEAPONATOMPOWER");
            item.WeaponMagicType = ReadOptionalByte(reader, "FLD_WEAPONMAGICTYPE");
        }

        private static byte ReadOptionalByte(SqliteDataReader reader, string name)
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

        private static string ReadOptionalString(SqliteDataReader reader, string name)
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

        public SqlitePlayDataService()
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
            SqliteConnection dbConnection = Open(ref success);
            if (!success)
            {
                return;
            }
            try
            {

                var command = new SqliteCommand();
                command.CommandText = sSQLString;
                command.Connection = dbConnection;
                using var dr = (SqliteDataReader)DatabaseCommandUtil.ExecuteReader(command);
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

        private SqliteConnection Open(ref bool success)
        {
            var dbConnection = new SqliteConnection(DBShare.DBConnection);
            try
            {
                dbConnection.Open();
                SqliteDbUtil.ApplyPragmas(dbConnection);
                success = true;
            }
            catch (Exception e)
            {
                DBShare.MainOutMessage("打开数据库[SQLite]失败.");
                DBShare.MainOutMessage(e.StackTrace);
                success = false;
            }
            return dbConnection;
        }

        private void Close(SqliteConnection dbConnection)
        {
            if (dbConnection != null)
            {
                dbConnection.Close();
                dbConnection.Dispose();
            }
        }

        private SqliteConnection OpenSaveConnection()
        {
            var dbConnection = new SqliteConnection(DBShare.DBConnection);
            dbConnection.Open();
            SqliteDbUtil.ApplyPragmas(dbConnection);
            return dbConnection;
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
            SqliteConnection dbConnection = Open(ref result);
            try
            {
                if (!result)
                {
                    return false;
                }
                const string sStrString = "UPDATE TBL_CHARACTER SET FLD_SEX=@FLD_SEX, FLD_JOB=@FLD_JOB WHERE ID=@ID";
                var command = new SqliteCommand();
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
                    DBShare.MainOutMessage("[Exception] SqlitePlayDataService.UpdateChrRecord");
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
            SqliteConnection dbConnection = Open(ref success);
            if (!success)
            {
                return;
            }
            const string sSQLString = "SELECT * FROM TBL_CHARACTER WHERE ID=@ID";
            var command = new SqliteCommand();
            try
            {
                command.CommandText = sSQLString;
                command.Connection = dbConnection;
                DatabaseCommandUtil.AddParameter(command, "@ID", playerId);
                using var dr = (SqliteDataReader)DatabaseCommandUtil.ExecuteReader(command);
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
                    HumanRCD.Data.wCurX = dr.GetInt16("FLD_CX");
                    HumanRCD.Data.wCurY = dr.GetInt16("FLD_CY");
                    HumanRCD.Data.btDir = dr.GetByte("FLD_DIR");
                    HumanRCD.Data.btHair = dr.GetByte("FLD_HAIR");
                    HumanRCD.Data.btHairColor = ReadOptionalByte(dr, "FLD_HairColor");
                    HumanRCD.Data.boHairRgbColorActive = ReadOptionalByte(dr, "FLD_HairRgbActive") != 0;
                    HumanRCD.Data.btHairColorRed = ReadOptionalByte(dr, "FLD_HairColorRed");
                    HumanRCD.Data.btHairColorGreen = ReadOptionalByte(dr, "FLD_HairColorGreen");
                    HumanRCD.Data.btHairColorBlue = ReadOptionalByte(dr, "FLD_HairColorBlue");
                    HumanRCD.Data.btWearColor = ReadOptionalByte(dr, "FLD_WearColor");
                    HumanRCD.Data.sDailyQuestState = ReadOptionalString(dr, "FLD_DailyQuestState");
                    HumanRCD.Data.sScriptCommandState = ReadOptionalString(dr, "FLD_ScriptCommandState");
                    HumanRCD.Data.btSex = dr.GetByte("FLD_SEX");
                    HumanRCD.Data.btJob = dr.GetByte("FLD_JOB");
                    HumanRCD.Data.nGold = dr.GetInt32("FLD_GOLD");
                    if (!dr.IsDBNull(dr.GetOrdinal("FLD_HOMEMAP")))
                    {
                        HumanRCD.Data.sHomeMap = dr.GetString("FLD_HOMEMAP");
                    }
                    HumanRCD.Data.wHomeX = dr.GetInt16("FLD_HOMEX");
                    HumanRCD.Data.wHomeY = dr.GetInt16("FLD_HOMEY");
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
                    HumanRCD.Data.btReLevel = dr.GetByte("FLD_ReLevel");
                    HumanRCD.Data.boLockLogon = dr.GetBoolean("FLD_LOCKLOGON");
                    HumanRCD.Data.nBonusPoint = dr.GetInt32("FLD_BONUSPOINT");
                    HumanRCD.Data.nGameGold = dr.GetInt32("FLD_GameGold");
                    HumanRCD.Data.nGamePoint = dr.GetInt32("FLD_GamePoint");
                    HumanRCD.Data.nPayMentPoint = dr.GetInt32("FLD_PayMentPoint");
                    HumanRCD.Data.nPKPoint = dr.GetInt32("FLD_PkPoint");
                    HumanRCD.Data.nHungerStatus = dr.GetInt32("FLD_HungerStatus");
                    HumanRCD.Data.MarryCount = dr.GetByte("FLD_MarryCount");
                    HumanRCD.Data.btAllowGroup = (byte)dr.GetInt32("FLD_AllowGroup");
                    HumanRCD.Data.btAttatckMode = dr.GetByte("FLD_AttatckMode");
                    HumanRCD.Data.btIncHealth = dr.GetByte("FLD_IncHealth");
                    HumanRCD.Data.btIncSpell = dr.GetByte("FLD_IncSpell");
                    HumanRCD.Data.btIncHealing = dr.GetByte("FLD_IncHealing");
                    HumanRCD.Data.btFightZoneDieCount = dr.GetByte("FLD_FightZoneDieCount");
                    HumanRCD.Data.boAllowGuildReCall = dr.GetBoolean("FLD_AllowGuildReCall");
                    HumanRCD.Data.boAllowGroupReCall = dr.GetBoolean("FLD_AllowGroupReCall");
                    HumanRCD.Data.wGroupRcallTime = dr.GetInt16("FLD_GroupRcallTime");
                    HumanRCD.Data.dBodyLuck = dr.GetDouble("FLD_BodyLuck");
                }
                dr.Close();
                dr.Dispose();
            }
            catch (Exception ex)
            {
                DBShare.MainOutMessage("[Exception] SqlitePlayDataService.GetChrRecord");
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
            SqliteConnection dbConnection = Open(ref success);
            if (!success)
            {
                return;
            }
            int dw;
            var command = new SqliteCommand();
            try
            {
                command.CommandText = "select * from TBL_CHARACTER_ABLITY where FLD_PLAYERID=@FLD_PLAYERID";
                command.Connection = dbConnection;
                DatabaseCommandUtil.AddParameter(command, "@FLD_PLAYERID", playerId);
                using var dr = (SqliteDataReader)DatabaseCommandUtil.ExecuteReader(command);
                if (dr.Read())
                {
                    HumanRCD.Data.Abil.Level = dr.GetUInt16("FLD_LEVEL");
                    dw = dr.GetInt32("FLD_HP");
                    HumanRCD.Data.Abil.HP = HUtil32.LoWord(dw);
                    HumanRCD.Data.Abil.AC = HUtil32.HiWord(dw);
                    dw = dr.GetInt32("FLD_MP");
                    HumanRCD.Data.Abil.MP = HUtil32.LoWord(dw);
                    HumanRCD.Data.Abil.MAC = HUtil32.HiWord(dw);
                    HumanRCD.Data.Abil.DC = dr.GetInt32("FLD_DC");
                    HumanRCD.Data.Abil.MC = dr.GetInt32("FLD_MC");
                    HumanRCD.Data.Abil.SC = dr.GetInt32("FLD_SC");
                    HumanRCD.Data.Abil.MaxHP = dr.GetUInt16("FLD_MaxHP");
                    HumanRCD.Data.Abil.MaxMP = dr.GetUInt16("FLD_MAxMP");
                    HumanRCD.Data.Abil.Exp = dr.GetInt32("FLD_EXP");
                    HumanRCD.Data.Abil.MaxExp = dr.GetInt32("FLD_MaxExp");
                    HumanRCD.Data.Abil.Weight = dr.GetUInt16("FLD_Weight");
                    HumanRCD.Data.Abil.MaxWeight = dr.GetUInt16("FLD_MaxWeight");
                    HumanRCD.Data.Abil.WearWeight = dr.GetUInt16("FLD_WearWeight");
                    HumanRCD.Data.Abil.MaxWearWeight = dr.GetUInt16("FLD_MaxWearWeight");
                    HumanRCD.Data.Abil.HandWeight = dr.GetUInt16("FLD_HandWeight");
                    HumanRCD.Data.Abil.MaxHandWeight = dr.GetUInt16("FLD_MaxHandWeight");
                }
                dr.Close();
                dr.Dispose();
            }
            catch (Exception ex)
            {
                DBShare.MainOutMessage("[Exception] SqlitePlayDataService.GetAbilGetRecord");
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
            SqliteConnection dbConnection = Open(ref success);
            if (!success)
            {
                return;
            }
            const string sSQLString = "SELECT * FROM TBL_BONUSABILITY WHERE FLD_PLAYERID=@FLD_PLAYERID";
            var command = new SqliteCommand();
            command.Connection = dbConnection;
            try
            {
                command.CommandText = sSQLString;
                DatabaseCommandUtil.AddParameter(command, "@FLD_PLAYERID", playerId);
                using var dr = (SqliteDataReader)DatabaseCommandUtil.ExecuteReader(command);
                if (dr.Read())
                {
                    if (HumanRCD.Data.BonusAbil == null)
                    {
                        HumanRCD.Data.BonusAbil = new TNakedAbility();
                    }
                    HumanRCD.Data.BonusAbil.AC = dr.GetUInt16("FLD_AC");
                    HumanRCD.Data.BonusAbil.MAC = dr.GetUInt16("FLD_MAC");
                    HumanRCD.Data.BonusAbil.DC = dr.GetUInt16("FLD_DC");
                    HumanRCD.Data.BonusAbil.MC = dr.GetUInt16("FLD_MC");
                    HumanRCD.Data.BonusAbil.SC = dr.GetUInt16("FLD_SC");
                    HumanRCD.Data.BonusAbil.HP = dr.GetUInt16("FLD_HP");
                    HumanRCD.Data.BonusAbil.MP = dr.GetUInt16("FLD_MP");
                    HumanRCD.Data.BonusAbil.Hit = dr.GetByte("FLD_HIT");
                    HumanRCD.Data.BonusAbil.Speed = dr.GetInt32("FLD_SPEED");
                    HumanRCD.Data.BonusAbil.X2 = dr.GetByte("FLD_RESERVED");
                }
                dr.Close();
                dr.Dispose();
            }
            catch (Exception)
            {
                DBShare.MainOutMessage("[Exception] SqlitePlayDataService.GetBonusAbilRecord");
            }
            finally
            {
                Close(dbConnection);
            }
        }

        private void GetMagicRecord(int playerId, ref THumDataInfo HumanRCD)
        {
            bool success = false;
            SqliteConnection dbConnection = Open(ref success);
            if (!success)
            {
                return;
            }
            const string sSQLString = "SELECT * FROM TBL_CHARACTER_MAGIC WHERE FLD_PLAYERID=@FLD_PLAYERID ORDER BY FLD_MAGICID";
            var command = new SqliteCommand();
            try
            {
                for (int i = 0; i < HumanRCD.Data.Magic.Length; i++)
                {
                    HumanRCD.Data.Magic[i] = new TMagicRcd();
                }
                command.Connection = dbConnection;
                command.CommandText = sSQLString;
                DatabaseCommandUtil.AddParameter(command, "@FLD_PLAYERID", playerId);
                using var dr = (SqliteDataReader)DatabaseCommandUtil.ExecuteReader(command);
                var position = 0;
                var seen = new HashSet<ushort>();
                while (dr.Read())
                {
                    // SQLite tables may store numeric values as TEXT depending on the migrated schema.
                    // Parse defensively to tolerate both INTEGER and TEXT storage classes and dirty data.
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
                DBShare.MainOutMessage("[Exception] SqlitePlayDataService.GetMagicRecord");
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
            SqliteConnection dbConnection = Open(ref success);
            if (!success)
            {
                return;
            }
            // 装备位(>=0)优先于包裹(-1)，避免历史脏数据(同一 MakeIndex 同时出现在装备与包裹)在加载时表现为“既装备又在包裹里”。
            const string sSQLString = "SELECT * FROM TBL_ITEM WHERE FLD_PLAYERID=@FLD_PLAYERID ORDER BY FLD_POSITION DESC, FLD_MAKEINDEX";
            var command = new SqliteCommand();
            try
            {
                command.Connection = dbConnection;
                command.CommandText = sSQLString;
                DatabaseCommandUtil.AddParameter(command, "@FLD_PLAYERID", playerId);
                using var dr = (SqliteDataReader)DatabaseCommandUtil.ExecuteReader(command);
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
                        HumanRCD.Data.HumItems[nPosition].wIndex = dr.GetUInt16("FLD_STDINDEX");
                        HumanRCD.Data.HumItems[nPosition].Dura = dr.GetUInt16("FLD_DURA");
                        HumanRCD.Data.HumItems[nPosition].DuraMax = dr.GetUInt16("FLD_DURAMAX");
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
                        HumanRCD.Data.BagItems[i].wIndex = dr.GetUInt16("FLD_STDINDEX");
                        HumanRCD.Data.BagItems[i].Dura = dr.GetUInt16("FLD_DURA");
                        HumanRCD.Data.BagItems[i].DuraMax = dr.GetUInt16("FLD_DURAMAX");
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
                DBShare.MainOutMessage("[Exception] SqlitePlayDataService.GetItemRecord:" + ex.StackTrace);
            }
            finally
            {
                Close(dbConnection);
            }
        }

        private void GetStorageRecord(int playerId, ref THumDataInfo HumanRCD)
        {
            bool success = false;
            SqliteConnection dbConnection = Open(ref success);
            if (!success)
            {
                return;
            }
            for (int i = 0; i < HumanRCD.Data.StorageItems.Length; i++)
            {
                HumanRCD.Data.StorageItems[i] = new TUserItem();
            }
            const string sSQLString = "SELECT * FROM TBL_Storages WHERE FLD_PLAYERID=@FLD_PLAYERID ORDER BY FLD_POSITION";
            var command = new SqliteCommand();
            try
            {
                command.CommandText = sSQLString;
                command.Connection = dbConnection;
                DatabaseCommandUtil.AddParameter(command, "@FLD_PLAYERID", playerId);
                var dr = (SqliteDataReader)DatabaseCommandUtil.ExecuteReader(command);
                var unlimitedStorageItems = new List<TUserItem>();
                var nextNormalSlot = 0;
                while (dr.Read())
                {
                    var position = dr.GetInt32("FLD_POSITION");
                    var userItem = new TUserItem
                    {
                        MakeIndex = dr.GetInt32("FLD_MAKEINDEX"),
                        wIndex = dr.GetUInt16("FLD_STDINDEX"),
                        Dura = dr.GetUInt16("FLD_DURA"),
                        DuraMax = dr.GetUInt16("FLD_DURAMAX")
                    };
                    for (var ii = 0; ii < 14; ii++)
                    {
                        userItem.btValue[ii] = dr.GetByte(string.Format("FLD_VALUE{0}", ii));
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
                    "SQLite 仓库记录读取失败。");
            }
            finally
            {
                Close(dbConnection);
            }
        }

        private void GetPlayerStatus(int playerId, ref THumDataInfo HumanRCD)
        {
            bool success = false;
            SqliteConnection dbConnection = Open(ref success);
            if (!success)
            {
                return;
            }
            const string sSQLString = "SELECT FLD_Status FROM TBL_CHARACTER_STATUS WHERE FLD_PlayerId=@FLD_PlayerId";
            var command = new SqliteCommand();
            command.Connection = dbConnection;
            try
            {
                command.CommandText = sSQLString;
                DatabaseCommandUtil.AddParameter(command, "@FLD_PlayerId", playerId);
                using var dr = (SqliteDataReader)DatabaseCommandUtil.ExecuteReader(command);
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
                DBShare.MainOutMessage("[Exception] SqlitePlayDataService.GetPlayerStatus");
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
                nIndex = PlayDataSaveExecutor.InsertCharacter(DatabaseProviderKind.Sqlite, OpenSaveConnection, useSqliteNullGuard: true, hd);
                return true;
            }
            catch (Exception ex)
            {
                DBShare.MainOutMessage("[Exception] SqlitePlayDataService.InsertRecord");
                DBShare.MainOutMessage(ex.StackTrace);
                return false;
            }
        }

        private bool UpdateRecord(int nIndex, ref THumDataInfo HumanRCD)
        {
            try
            {
                PlayDataSaveExecutor.UpdateCharacter(DatabaseProviderKind.Sqlite, OpenSaveConnection, useSqliteNullGuard: true, nIndex, HumanRCD);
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
            SqliteConnection dbConnection = Open(ref success);
            if (!success)
            {
                return;
            }
            try
            {
                using var command = dbConnection.CreateCommand();
                command.CommandText = "SELECT FLD_QUESTOPENINDEX, FLD_QUESTFININDEX, FLD_QUEST FROM TBL_QUEST WHERE FLD_PLAYERID=@FLD_PLAYERID";
                DatabaseCommandUtil.AddParameter(command, "@FLD_PLAYERID", playerId);
                using var dr = (SqliteDataReader)DatabaseCommandUtil.ExecuteReader(command);
                if (dr.Read())
                {
                    HumanRCD.Data.QuestUnitOpen = QuestStateCodec.Decode(dr.IsDBNull(0) ? string.Empty : dr.GetString(0));
                    HumanRCD.Data.QuestUnit = QuestStateCodec.Decode(dr.IsDBNull(1) ? string.Empty : dr.GetString(1));
                    HumanRCD.Data.QuestFlag = QuestStateCodec.Decode(dr.IsDBNull(2) ? string.Empty : dr.GetString(2));
                }
            }
            catch (Exception ex)
            {
                DBShare.MainOutMessage("[Exception] SqlitePlayDataService.GetQuestRecord");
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
            SqliteConnection dbConnection = Open(ref success);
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
                using var dr = (SqliteDataReader)DatabaseCommandUtil.ExecuteReader(command);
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
                DBShare.MainOutMessage("[Exception] SqlitePlayDataService.GetLimitedHeroRecord");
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
            SqliteConnection dbConnection = Open(ref success);
            if (!success)
            {
                return false;
            }
            var command = new SqliteCommand();
            command.Connection = dbConnection;
            command.CommandText = "UPDATE TBL_CHARACTER SET FLD_DELETED=1, FLD_LASTUPDATE=CURRENT_TIMESTAMP WHERE ID=@ID";
            DatabaseCommandUtil.AddParameter(command, "@ID", playerId);
            try
            {
                result = DatabaseCommandUtil.ExecuteNonQuery(command) > 0;
            }
            catch
            {
                result = false;
                DBShare.MainOutMessage("[Exception] SqlitePlayDataService.DeleteRecord");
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
                DBShare.MainOutMessage("[CHANGEUSERNAME] SQLite rename failed: " + ex);
                return false;
            }
        }

        private static int ReadActivePlayerId(SqliteConnection connection, SqliteTransaction transaction, string charName)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "SELECT Id FROM TBL_CHARACTER WHERE UPPER(FLD_CharName)=@NameKey AND COALESCE(FLD_Deleted,0)=0";
            DatabaseCommandUtil.AddParameter(command, "@NameKey", NormalizeKey(charName));
            var value = DatabaseCommandUtil.ExecuteScalar(command);
            return value == null || value is DBNull ? 0 : Convert.ToInt32(value);
        }

        private static bool NameExists(SqliteConnection connection, SqliteTransaction transaction, string charName, int excludedPlayerId)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "SELECT COUNT(*) FROM TBL_CHARACTER WHERE UPPER(FLD_CharName)=@NameKey AND COALESCE(FLD_Deleted,0)=0 AND Id<>@PlayerId";
            DatabaseCommandUtil.AddParameter(command, "@NameKey", NormalizeKey(charName));
            DatabaseCommandUtil.AddParameter(command, "@PlayerId", excludedPlayerId);
            var value = DatabaseCommandUtil.ExecuteScalar(command);
            return value != null && value is not DBNull && Convert.ToInt32(value) > 0;
        }

        private static void ExecuteNonQuery(
            SqliteConnection connection,
            SqliteTransaction transaction,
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
            SqliteConnection dbConnection = Open(ref success);
            if (!success)
            {
                return -1;
            }
            try
            {
                var command = new SqliteCommand();
                try
                {
                    command.CommandText = sSQL;
                    command.Connection = dbConnection;
                    DatabaseCommandUtil.AddParameter(command, "@ID", PlayerId);
                    using var dr = (SqliteDataReader)DatabaseCommandUtil.ExecuteReader(command);
                    while (dr.Read())
                    {
                        QueryChrRcd.sName = dr.GetString("FLD_CHARNAME");
                        QueryChrRcd.btJob = dr.GetByte("FLD_JOB");
                        QueryChrRcd.btHair = dr.GetByte("FLD_HAIR");
                        QueryChrRcd.btSex = dr.GetByte("FLD_SEX");
                        QueryChrRcd.wLevel = dr.GetUInt16("FLD_LEVEL");
                    }
                }
                catch (Exception)
                {
                    DBShare.MainOutMessage("[Exception] SqlitePlayDataService.GetQryChar");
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

