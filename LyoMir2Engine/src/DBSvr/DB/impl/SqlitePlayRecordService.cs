using Microsoft.Data.Sqlite;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using SystemModule;
using SystemModule.Common;

namespace DBSvr
{
    public class SqlitePlayRecordService : IPlayRecordService
    {
        private int RecordCount = 0;
        private readonly Dictionary<string, int> QuickList = null;
        private readonly Dictionary<int, string> IndexQuickList = null;
        private readonly TQuickIDList QuickIDList = null;
        /// <summary>
        /// 已被删除的记录号
        /// </summary>
        private readonly IList<int> DeletedList = null;

        public SqlitePlayRecordService()
        {
            QuickList = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            IndexQuickList = new Dictionary<int, string>();
            QuickIDList = new TQuickIDList();
            DeletedList = new List<int>();
            RecordCount = 0;
        }

        public void LoadQuickList()
        {
            QuickList.Clear();
            IndexQuickList.Clear();
            QuickIDList.Clear();
            DeletedList.Clear();
            var maxId = 0;
            IList<TQuickID> AccountList = new List<TQuickID>();
            IList<string> ChrNameList = new List<string>();
            bool result = false;
            SqliteConnection dbConnection = Open(ref result);
            if (!result)
            {
                return;
            }
            try
            {
                var command = new SqliteCommand();
                command.Connection = dbConnection;
                command.CommandText = "select * from TBL_HUMRECORD";
                using var dr = (SqliteDataReader)DatabaseCommandUtil.ExecuteReader(command);
                while (dr.Read())
                {
                    var DBRecord = new HumRecordData();
                    DBRecord.Id = dr.GetInt32("Id");
                    if (DBRecord.Id > maxId)
                    {
                        maxId = DBRecord.Id;
                    }
                    DBRecord.sAccount = dr.GetString("FLD_Account");
                    DBRecord.sChrName = dr.GetString("FLD_CharName");
                    DBRecord.boSelected = (byte)dr.GetInt32("FLD_SelectID");
                    DBRecord.boDeleted = dr.GetBoolean("FLD_IsDeleted");
                    DBRecord.Header = new TRecordHeader();
                    DBRecord.Header.sAccount = DBRecord.sAccount;
                    DBRecord.Header.sName = DBRecord.sChrName;
                    DBRecord.Header.boDeleted = DBRecord.boDeleted;
                    if (!DBRecord.Header.boDeleted)
                    {
                        // Use the real DB id so Index()/Get()/Delete() work consistently.
                        QuickList.Add(DBRecord.Header.sName, DBRecord.Id);
                        IndexQuickList.Add(DBRecord.Id, DBRecord.Header.sName);
                        AccountList.Add(new TQuickID()
                        {
                            nIndex = DBRecord.Id,
                            sAccount = DBRecord.sAccount,
                            nSelectID = 0
                        });
                        ChrNameList.Add(DBRecord.sChrName);
                    }
                    else
                    {
                        DeletedList.Add(DBRecord.Id);
                    }
                }
                dr.Close();
                dr.Dispose();
            }
            finally
            {
                Close(dbConnection);
            }
            RecordCount = maxId + 1;
            for (var nIndex = 0; nIndex < AccountList.Count; nIndex++)
            {
                QuickIDList.AddRecord(AccountList[nIndex].sAccount, ChrNameList[nIndex], AccountList[nIndex].nIndex, AccountList[nIndex].nSelectID);
            }
            AccountList = null;
            ChrNameList = null;
        }

        private void Close(SqliteConnection dbConnection)
        {
            if (dbConnection == null) return;
            dbConnection.Close();
            dbConnection.Dispose();
        }

        private SqliteConnection Open(ref bool succes)
        {
            var dbConnection = new SqliteConnection(DBShare.DBConnection);
            try
            {
                dbConnection.Open();
                SqliteDbUtil.ApplyPragmas(dbConnection);
                succes = true;
            }
            catch (Exception e)
            {
                DBShare.MainOutMessage("打开数据库[SQLite]失败.");
                DBShare.MainOutMessage(e.StackTrace);
                succes = false;
            }
            return dbConnection;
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
            if (QuickList.TryGetValue(sName, out int nIndex))
            {
                return nIndex;
            }
            return -1;
        }

        public HumRecordData Get(int nIndex, ref bool success)
        {
            return GetRecord(nIndex, ref success);
        }

        private HumRecordData GetRecord(int nIndex, ref bool success)
        {
            SqliteConnection dbConnection = Open(ref success);
            if (!success)
            {
                success = false;
                return default;
            }
            try
            {
                var command = new SqliteCommand();
                command.CommandText = "select * from TBL_HUMRECORD where Id=@Id";
                command.Connection = dbConnection;
                DatabaseCommandUtil.AddParameter(command, "@Id", nIndex);
                using var dr = (SqliteDataReader)DatabaseCommandUtil.ExecuteReader(command);
                if (dr.Read())
                {
                    var HumRecord = new HumRecordData();
                    HumRecord.sAccount = dr.GetString("FLD_Account");
                    HumRecord.sChrName = dr.GetString("FLD_CharName");
                    HumRecord.boSelected = (byte)dr.GetInt32("FLD_SelectID");
                    HumRecord.boDeleted = dr.GetBoolean("FLD_IsDeleted");
                    HumRecord.Header = new TRecordHeader();
                    HumRecord.Header.sAccount = HumRecord.sAccount;
                    HumRecord.Header.sName = HumRecord.sChrName;
                    HumRecord.Header.nSelectID = HumRecord.boSelected;
                    HumRecord.Header.boDeleted = HumRecord.boDeleted;
                    success = true;
                    return HumRecord;
                }

                success = false;
                return default;
            }
            finally
            {
                Close(dbConnection);
            }
        }

        public int FindByName(string sChrName, ArrayList ChrList)
        {
            if (ChrList == null || string.IsNullOrEmpty(sChrName))
            {
                return ChrList?.Count ?? 0;
            }

            foreach (var item in QuickList)
            {
                if (!HUtil32.CompareLStr(item.Key, sChrName, sChrName.Length))
                {
                    continue;
                }

                ChrList.Add(new TQuickID
                {
                    sChrName = item.Key,
                    nIndex = item.Value
                });
            }

            return ChrList.Count;
        }

        public HumRecordData GetBy(int nIndex, ref bool success)
        {
            if (nIndex > 0) return GetRecord(nIndex, ref success);
            success = false;
            return default;
        }

        public int FindByAccount(string sAccount, ref IList<TQuickID> ChrList)
        {
            IList<TQuickID> ChrNameList = null;
            QuickIDList.GetChrList(sAccount, ref ChrNameList);
            if (ChrNameList != null)
            {
                for (var i = 0; i < ChrNameList.Count; i++)
                {
                    ChrList.Add(ChrNameList[i]);
                }
            }
            return ChrList.Count;
        }

        public int ChrCountOfAccount(string sAccount)
        {
            var result = 0;
            IList<TQuickID> ChrList = null;
            QuickIDList.GetChrList(sAccount, ref ChrList);
            var success = false;
            if (ChrList != null)
            {
                for (var i = 0; i < ChrList.Count; i++)
                {
                    HumRecordData HumDBRecord = GetBy(ChrList[i].nIndex, ref success);
                    if (success && !HumDBRecord.boDeleted)
                    {
                        result++;
                    }
                }
            }
            return result;
        }

        public bool Add(HumRecordData HumRecord)
        {
            bool result = false;
            if (QuickList.ContainsKey(HumRecord.Header.sName))
            {
                if (QuickList[HumRecord.Header.sName] > 0)
                {
                    return false;
                }
            }
            else
            {
                int nIndex = 0;
                if (DeletedList.Count > 0)
                {
                    nIndex = DeletedList[0];
                    DeletedList.RemoveAt(0);
                }
                else
                {
                    nIndex = RecordCount;
                    RecordCount++;
                }
                if (UpdateRecord(HumRecord, true, ref nIndex))
                {
                    QuickList.Add(HumRecord.Header.sName, nIndex);
                    QuickIDList.AddRecord(HumRecord.sAccount, HumRecord.sChrName, nIndex, HumRecord.Header.nSelectID);
                    result = true;
                }
                else
                {
                    result = false;
                }
            }
            return result;
        }

        private bool UpdateRecord(HumRecordData HumRecord, bool boNew, ref int nIndex)
        {
            var targetIndex = nIndex;
            var operation = boNew
                ? $"InsertHumRecord:{HumRecord.Header.sName}"
                : $"UpdateHumRecord:{targetIndex}";
            try
            {
                nIndex = SqlSaveResilience.Execute(DatabaseProviderKind.Sqlite, SqlSaveDomain.HumRecord, operation, () =>
                {
                    using var dbConnection = OpenSaveConnection();
                    if (boNew && (!HumRecord.Header.boDeleted) && (!string.IsNullOrEmpty(HumRecord.Header.sName)))
                    {
                        var strSql = new StringBuilder();
                        strSql.AppendLine("INSERT INTO TBL_HUMRECORD (FLD_Account, FLD_CharName, FLD_SelectID, FLD_IsDeleted, FLD_CreateDate, FLD_ModifyDate) VALUES ");
                        strSql.AppendLine("(@FLD_Account, @FLD_CharName, @FLD_SelectID, @FLD_IsDeleted, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP);");
                        using var command = new SqliteCommand();
                        command.Connection = dbConnection;
                        command.CommandText = strSql.ToString();
                        DatabaseCommandUtil.AddParameter(command, "@FLD_Account", HumRecord.sAccount);
                        DatabaseCommandUtil.AddParameter(command, "@FLD_CharName", HumRecord.sChrName);
                        DatabaseCommandUtil.AddParameter(command, "@FLD_SelectID", HumRecord.boSelected);
                        DatabaseCommandUtil.AddParameter(command, "@FLD_IsDeleted", HumRecord.boDeleted);
                        DatabaseCommandUtil.ExecuteNonQuery(command);
                        return (int)DatabaseCommandUtil.GetLastInsertId(dbConnection);
                    }

                    HumRecord.Header.boDeleted = false;
                    var updateSql = new StringBuilder();
                    updateSql.AppendLine("UPDATE TBL_HUMRECORD SET FLD_Account = @FLD_Account, FLD_CharName = @FLD_CharName, FLD_SelectID = @FLD_SelectID, FLD_IsDeleted = @FLD_IsDeleted, ");
                    updateSql.AppendLine(" FLD_ModifyDate = CURRENT_TIMESTAMP WHERE Id = @Id;");
                    using var updateCommand = new SqliteCommand();
                    updateCommand.Connection = dbConnection;
                    updateCommand.CommandText = updateSql.ToString();
                    DatabaseCommandUtil.AddParameter(updateCommand, "@FLD_Account", HumRecord.sAccount);
                    DatabaseCommandUtil.AddParameter(updateCommand, "@FLD_CharName", HumRecord.sChrName);
                    DatabaseCommandUtil.AddParameter(updateCommand, "@FLD_SelectID", HumRecord.boSelected);
                    DatabaseCommandUtil.AddParameter(updateCommand, "@FLD_IsDeleted", HumRecord.boDeleted);
                    DatabaseCommandUtil.AddParameter(updateCommand, "@Id", targetIndex);
                    DatabaseCommandUtil.ExecuteNonQuery(updateCommand);
                    return targetIndex;
                });
                return true;
            }
            catch (Exception e)
            {
                DBShare.MainOutMessage("[Exception] SqlitePlayRecordService.UpdateRecord");
                DBShare.MainOutMessage(e.Message);
                return false;
            }
        }

        public bool Delete(string sName)
        {
            if (!QuickList.TryGetValue(sName, out int recordId) || recordId < 0)
            {
                return false;
            }

            // Mark deleted in DB, then rebuild the quick lists to keep the in-memory cache consistent.
            if (!DeleteRecord(recordId))
            {
                return false;
            }
            LoadQuickList();
            return true;
        }

        private bool DeleteRecord(int nIndex)
        {
            try
            {
                return SqlSaveResilience.Execute(DatabaseProviderKind.Sqlite, SqlSaveDomain.HumRecord, $"DeleteHumRecord:{nIndex}", () =>
                {
                    using var dbConnection = OpenSaveConnection();
                    using var command = new SqliteCommand();
                    command.Connection = dbConnection;
                    command.CommandText = "UPDATE TBL_HUMRECORD SET FLD_IsDeleted=1, FLD_ModifyDate=CURRENT_TIMESTAMP WHERE Id=@Id";
                    DatabaseCommandUtil.AddParameter(command, "@Id", nIndex);
                    return DatabaseCommandUtil.ExecuteNonQuery(command) > 0;
                });
            }
            catch (Exception e)
            {
                DBShare.MainOutMessage("[Exception] SqlitePlayRecordService.DeleteRecord");
                DBShare.MainOutMessage(e.Message);
                return false;
            }
        }

        public bool Update(int nIndex, ref HumRecordData HumDBRecord)
        {
            var result = false;
            if (nIndex < 0)
            {
                return false;
            }
            if (QuickList.Count < nIndex)
            {
                return false;
            }
            if (UpdateRecord(HumDBRecord, false, ref nIndex))
            {
                result = true;
            }
            return result;
        }

        public void UpdateBy(int nIndex, ref HumRecordData HumDBRecord)
        {
            UpdateRecord(HumDBRecord, false, ref nIndex);
        }
    }
}
