using Microsoft.Data.Sqlite;
using MySqlConnector;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using SystemModule;
using SystemModule.Common;
using SystemModule.Packet;

namespace LoginSvr
{
    public class AccountDB
    {
        private static readonly AccountDB instance = new AccountDB();

        public static AccountDB Instance
        {
            get { return instance; }
        }
        private LogQueue _logQueue => LogQueue.Instance;
        private ConfigManager _configManager => ConfigManager.Instance;
        private readonly IList<AccountQuick> _quickList = null;
        private readonly object _quickListLock = new();
        private readonly object _saveLifecycleLock = new();
        private readonly Dictionary<int, string> _pendingAccountSaves = new();
        private readonly Queue<string> _recentFailedAccountSaves = new();
        private int _nextSaveOperationId;
        private long _failedAccountSaveCount;
        private bool _rejectNewAccountSaves;

        public AccountDB()
        {
            _quickList = new List<AccountQuick>();
        }

        public Config Config => _configManager.Config;

        private DatabaseConnectionSettings ActiveDatabaseSettings =>
            DatabaseConfig.CreateSettings(
                Config.DbType,
                Config.ConnctionString,
                Config.SqliteConnctionString,
                AppContext.BaseDirectory,
                Config.MySqlConnectionOptions);

        private bool IsSqlite => ActiveDatabaseSettings.Provider == DatabaseProviderKind.Sqlite;

        private DatabaseProviderKind ProviderKind => ActiveDatabaseSettings.Provider;

        private IDbConnection CreateConnection()
        {
            var settings = ActiveDatabaseSettings;
            return settings.Provider == DatabaseProviderKind.Sqlite
                ? new SqliteConnection(settings.ActiveConnectionString)
                : new MySqlConnection(settings.ActiveConnectionString);
        }

        private static IDbDataParameter AddParameter(IDbCommand command, string name, object value)
        {
            return LoginDatabaseCommandUtil.AddParameter(command, name, value);
        }

        private int GetLastInsertedId(IDbConnection connection, IDbTransaction transaction = null)
        {
            using var cmd = connection.CreateCommand();
            cmd.Transaction = transaction;
            cmd.CommandText = IsSqlite ? "SELECT last_insert_rowid();" : "SELECT LAST_INSERT_ID();";
            var scalar = LoginDatabaseCommandUtil.ExecuteScalar(cmd);
            return scalar == null || scalar is DBNull ? 0 : Convert.ToInt32(scalar);
        }

        public void Initialization()
        {
            _logQueue.Enqueue("正在连接SQL服务器...");
            using var dbConnection = CreateConnection();
            try
            {
                dbConnection.Open();
                _logQueue.Enqueue("连接SQL服务器成功...");
                LoginAccountSchemaInitializer.EnsureSchema(dbConnection);
                RecoverPendingAccountSaveJournal();
                LoadQuickList();
            }
            catch (Exception E)
            {
                _logQueue.Enqueue("[警告] SQL 连接失败!请检查SQL设置...");
                _logQueue.Enqueue(ActiveDatabaseSettings.ActiveConnectionString);
                _logQueue.Enqueue(E.StackTrace);
            }
        }

        public bool Open(ref IDbConnection dbConnection, bool throwOnFailure = false)
        {
            bool result = false;
            if (dbConnection == null)
            {
                dbConnection = CreateConnection();
            }
            switch (dbConnection.State)
            {
                case ConnectionState.Open:
                    return true;
                case ConnectionState.Closed:
                    try
                    {
                        dbConnection.Open();
                        result = true;
                    }
                    catch (Exception e)
                    {
                        _logQueue.Enqueue(IsSqlite ? "打开数据库[SQLite]失败." : "打开数据库[MySql]失败.");
                        _logQueue.Enqueue(e);
                        if (throwOnFailure)
                        {
                            throw;
                        }

                        result = false;
                    }
                    break;
            }
            return result;
        }

        public void Close(ref IDbConnection dbConnection)
        {
            if (dbConnection != null)
            {
                dbConnection.Close();
                dbConnection.Dispose();
            }
        }

        private void LoadQuickList()
        {
            int nIndex = 0;
            bool boDeleted;
            string sAccount;
            const string sSQL = "SELECT Id,FLD_DELETED,FLD_LOGINID FROM TBL_ACCOUNT";
            var loaded = new List<AccountQuick>();
            IDbConnection dbConnection = null;
            if (!Open(ref dbConnection))
            {
                return;
            }
            try
            {
                using var command = dbConnection.CreateCommand();
                command.CommandText = sSQL;
                using var dr = LoginDatabaseCommandUtil.ExecuteReader(command);
                while (dr.Read())
                {
                    nIndex = dr.GetInt32("Id");
                    boDeleted = dr.GetBoolean("FLD_DELETED");
                    sAccount = dr.GetString("FLD_LOGINID");
                    if (!boDeleted && (!string.IsNullOrEmpty(sAccount)))
                    {
                        loaded.Add(new AccountQuick(sAccount.Trim(), nIndex));
                    }
                }
            }
            finally
            {
                Close(ref dbConnection);
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_quickListLock, 76, "LoginSvr/DB/AccountDB.cs :: _quickListLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    _quickList.Clear();
                    foreach (AccountQuick q in loaded)
                        _quickList.Add(q);
                }
            }
            //m_QuickList.SortString(0, m_QuickList.Count - 1);
        }

        public int FindByName(string sName, ref IList<AccountQuick> List)
        {
            AccountQuick[] snapshot;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_quickListLock, 76, "LoginSvr/DB/AccountDB.cs :: _quickListLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    snapshot = _quickList.ToArray();
                }
            }

            for (var i = 0; i < snapshot.Length; i++)
            {
                if (HUtil32.CompareLStr(snapshot[i].sAccount, sName, sName.Length))
                    List.Add(new AccountQuick(snapshot[i].sAccount, snapshot[i].nIndex));
            }

            return List.Count;
        }

        public bool GetBy(int nIndex, ref TAccountDBRecord DBRecord)
        {
            var ok = false;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_quickListLock, 76, "LoginSvr/DB/AccountDB.cs :: _quickListLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    ok = (nIndex >= 0) && (_quickList.Count > nIndex);
                }
            }

            if (!ok)
                return false;

            return GetRecord(nIndex, ref DBRecord);
        }

        private bool GetRecord(int nIndex, ref TAccountDBRecord DBRecord)
        {
            const string sSQL = "SELECT * FROM TBL_ACCOUNT WHERE ID=@Id";
            var result = true;
            IDbConnection dbConnection = null;
            if (!Open(ref dbConnection))
            {
                return false;
            }
            try
            {
                using var command = dbConnection.CreateCommand();
                command.CommandText = sSQL;
                AddParameter(command, "@Id", nIndex);
                using var dr = LoginDatabaseCommandUtil.ExecuteReader(command);
                DBRecord ??= new TAccountDBRecord();
                DBRecord.Header ??= new TRecordHeader();
                DBRecord.UserEntry ??= new TUserEntry();
                DBRecord.UserEntryAdd ??= new TUserEntryAdd();
                if (dr.Read())
                {
                    DBRecord.Header.sAccount = dr.GetString("FLD_LOGINID");
                    DBRecord.Header.boDeleted = dr.GetBoolean("FLD_DELETED");
                    DBRecord.Header.CreateDate = dr.GetDateTime("FLD_CREATEDATE");
                    DBRecord.Header.UpdateDate = dr.GetDateTime("FLD_LASTUPDATE");
                    DBRecord.nErrorCount = dr.GetInt32("FLD_ERRORCOUNT");
                    DBRecord.dwActionTick = dr.GetInt32("FLD_ACTIONTICK");
                    DBRecord.UserEntry.sAccount = dr.GetString("FLD_LOGINID");
                    DBRecord.UserEntry.sPassword = dr.GetString("FLD_PASSWORD");
                    DBRecord.UserEntry.sUserName = dr.GetString("FLD_USERNAME");
                    DBRecord.UserEntry.sSSNo = dr.GetString("FLD_SSNO");
                    DBRecord.UserEntry.sPhone = dr.GetString("FLD_PHONE");
                    DBRecord.UserEntry.sQuiz = dr.GetString("FLD_QUIZ1");
                    DBRecord.UserEntry.sAnswer = dr.GetString("FLD_ANSWER1");
                    DBRecord.UserEntry.sEMail = dr.GetString("FLD_EMAIL");
                    DBRecord.UserEntryAdd.sQuiz2 = dr.GetString("FLD_QUIZ2");
                    DBRecord.UserEntryAdd.sAnswer2 = dr.GetString("FLD_ANSWER2");
                    DBRecord.UserEntryAdd.sBirthDay = dr.GetString("FLD_BIRTHDAY");
                    DBRecord.UserEntryAdd.sMobilePhone = dr.GetString("FLD_MOBILEPHONE");
                    DBRecord.UserEntryAdd.sMemo = "";
                    DBRecord.UserEntryAdd.sMemo2 = "";
                }
                AccountQuick quickAccount;
                using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_quickListLock, 76, "LoginSvr/DB/AccountDB.cs :: _quickListLock"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        quickAccount = _quickList.FirstOrDefault(x => x.nIndex == nIndex);
                    }
                }
                if (quickAccount != null)
                {
                    result = string.Equals(DBRecord.Header.sAccount?.Trim(), quickAccount.sAccount?.Trim(), StringComparison.OrdinalIgnoreCase);
                }
                else
                {
                    result = false;
                }
            }
            catch
            {
                result = false;
                _logQueue.Enqueue("[Exception] TFileIDDB.GetRecord (1)");
                return result;
            }
            finally
            {
                Close(ref dbConnection);
            }
            return result;
        }

        public int Index(string sName)
        {
            if (string.IsNullOrWhiteSpace(sName))
                return -1;

            sName = sName.Trim();

            AccountQuick quick;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_quickListLock, 76, "LoginSvr/DB/AccountDB.cs :: _quickListLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    quick = _quickList.FirstOrDefault(o => string.Equals(o.sAccount, sName, StringComparison.OrdinalIgnoreCase));
                }
            }

            if (quick != null)
                return quick.nIndex;

            // Fallback: refresh from DB for accounts added/changed after startup.
            if (TryLoadQuickFromDb(sName, out AccountQuick loaded))
            {
                using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_quickListLock, 76, "LoginSvr/DB/AccountDB.cs :: _quickListLock"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        // Avoid duplicates if a concurrent call already added it.
                        var existing = _quickList.FirstOrDefault(o => string.Equals(o.sAccount, loaded.sAccount, StringComparison.OrdinalIgnoreCase));
                        if (existing != null)
                            return existing.nIndex;

                        _quickList.Add(loaded);
                    }
                }
                return loaded.nIndex;
            }

            return -1;
        }

        private bool TryLoadQuickFromDb(string loginId, out AccountQuick quick)
        {
            quick = null;
            const string sql = "SELECT Id, FLD_LOGINID FROM TBL_ACCOUNT WHERE FLD_DELETED=0 AND LOWER(FLD_LOGINID)=LOWER(@loginId) LIMIT 1";

            IDbConnection dbConnection = null;
            if (!Open(ref dbConnection))
                return false;

            try
            {
                using var command = dbConnection.CreateCommand();
                command.CommandText = sql;
                AddParameter(command, "@loginId", loginId);
                using var dr = LoginDatabaseCommandUtil.ExecuteReader(command);
                if (!dr.Read())
                    return false;

                int id = dr.GetInt32("Id");
                string account = dr.GetString("FLD_LOGINID");
                if (id <= 0 || string.IsNullOrWhiteSpace(account))
                    return false;

                quick = new AccountQuick(account.Trim(), id);
                return true;
            }
            catch (Exception e)
            {
                _logQueue.Enqueue("[Exception] AccountDB.TryLoadQuickFromDb");
                _logQueue.Enqueue(e.Message);
                return false;
            }
            finally
            {
                Close(ref dbConnection);
            }
        }

        public int Get(int nIndex, ref TAccountDBRecord DBRecord)
        {
            int result = -1;
            if (nIndex < 0)
            {
                return result;
            }
            // if (m_QuickList.Count < nIndex)
            // {
            //     return result;
            // }
            if (GetRecord(nIndex, ref DBRecord))
            {
                result = nIndex;
            }
            return result;
        }

        private int UpdateRecord(TAccountDBRecord DBRecord, byte btFlag)
        {
            if (DBRecord?.UserEntry == null)
                return -1;

            var operation = btFlag switch
            {
                1 => "AddAccount:" + (DBRecord.UserEntry.sAccount ?? string.Empty),
                2 => "DeleteAccount:" + (DBRecord.UserEntry.sAccount ?? string.Empty),
                _ => "UpdateAccount:" + (DBRecord.UserEntry.sAccount ?? string.Empty)
            };

            if (!TryBeginAccountSave(operation, out var saveOperationId))
            {
                return -1;
            }

            PendingAccountSaveJournalRecord journalRecord = null;
            try
            {
                journalRecord = PendingAccountSaveJournal.TryPersist(DBRecord, btFlag, message => _logQueue.Enqueue(message));
                if (journalRecord == null)
                {
                    RecordAccountSaveFailure(operation, null);
                    _logQueue.Enqueue("[DBSave] LoginSvr 账号保存 journal 未能写入，已拒绝本次账号保存以避免强杀后静默丢失: " + operation);
                    return -1;
                }

                var result = LoginSqlSaveResilience.Execute(ProviderKind, LoginSqlSaveDomain.Account, operation, () => UpdateRecordOnce(DBRecord, btFlag));
                if (result >= 0 && journalRecord != null)
                {
                    PendingAccountSaveJournal.Delete(journalRecord, message => _logQueue.Enqueue(message));
                }

                return result;
            }
            catch (Exception e)
            {
                RecordAccountSaveFailure(operation, e);
                _logQueue.Enqueue("[Exception] AccountDB.UpdateRecord");
                _logQueue.Enqueue(e.Message);
                return -1;
            }
            finally
            {
                EndAccountSave(saveOperationId);
            }
        }

        private int UpdateRecordOnce(TAccountDBRecord DBRecord, byte btFlag)
        {
            var result = -1;
            IDbConnection dbConnection = null;
            if (!Open(ref dbConnection, true))
                return -1;

            try
            {
                using var command = dbConnection.CreateCommand();
                var now = DateTime.Now;

                switch (btFlag)
                {
                    case 1:
                        command.CommandText =
                            "INSERT INTO TBL_ACCOUNT (FLD_LOGINID, FLD_PASSWORD, FLD_USERNAME, FLD_CREATEDATE, FLD_LASTUPDATE, FLD_DELETED, FLD_ERRORCOUNT, FLD_ACTIONTICK, FLD_SSNO, FLD_BIRTHDAY, FLD_PHONE, FLD_MOBILEPHONE, FLD_EMAIL, FLD_QUIZ1, FLD_ANSWER1, FLD_QUIZ2, FLD_ANSWER2) " +
                            "VALUES (@LoginId, @Password, @UserName, @CreateDate, @LastUpdate, 0, 0, 0, @SSNo, @BirthDay, @Phone, @MobilePhone, @Email, @Quiz1, @Answer1, @Quiz2, @Answer2);";
                        AddParameter(command, "@LoginId", DBRecord.UserEntry.sAccount);
                        AddParameter(command, "@Password", DBRecord.UserEntry.sPassword);
                        AddParameter(command, "@UserName", DBRecord.UserEntry.sUserName);
                        AddParameter(command, "@CreateDate", now);
                        AddParameter(command, "@LastUpdate", now);
                        AddParameter(command, "@SSNo", DBRecord.UserEntry.sSSNo);
                        AddParameter(command, "@BirthDay", DBRecord.UserEntryAdd?.sBirthDay ?? string.Empty);
                        AddParameter(command, "@Phone", DBRecord.UserEntry.sPhone);
                        AddParameter(command, "@MobilePhone", DBRecord.UserEntryAdd?.sMobilePhone ?? string.Empty);
                        AddParameter(command, "@Email", DBRecord.UserEntry.sEMail);
                        AddParameter(command, "@Quiz1", DBRecord.UserEntry.sQuiz);
                        AddParameter(command, "@Answer1", DBRecord.UserEntry.sAnswer);
                        AddParameter(command, "@Quiz2", DBRecord.UserEntryAdd?.sQuiz2 ?? string.Empty);
                        AddParameter(command, "@Answer2", DBRecord.UserEntryAdd?.sAnswer2 ?? string.Empty);
                        LoginDatabaseCommandUtil.ExecuteNonQuery(command);
                        result = GetLastInsertedId(dbConnection);
                        break;
                    case 2:
                        command.CommandText = "UPDATE TBL_ACCOUNT SET FLD_DELETED=1, FLD_LASTUPDATE=@LastUpdate WHERE FLD_LOGINID=@LoginId;";
                        AddParameter(command, "@LastUpdate", now);
                        AddParameter(command, "@LoginId", DBRecord.UserEntry.sAccount);
                        result = LoginDatabaseCommandUtil.ExecuteNonQuery(command);
                        break;
                    default:
                        command.CommandText =
                            "UPDATE TBL_ACCOUNT SET FLD_PASSWORD=@Password, FLD_USERNAME=@UserName, FLD_LASTUPDATE=@LastUpdate, FLD_ERRORCOUNT=@ErrorCount, FLD_ACTIONTICK=@ActionTick, " +
                            "FLD_SSNO=@SSNo, FLD_BIRTHDAY=@BirthDay, FLD_PHONE=@Phone, FLD_MOBILEPHONE=@MobilePhone, FLD_EMAIL=@Email, FLD_QUIZ1=@Quiz1, FLD_ANSWER1=@Answer1, FLD_QUIZ2=@Quiz2, FLD_ANSWER2=@Answer2 " +
                            "WHERE FLD_LOGINID=@LoginId;";
                        AddParameter(command, "@Password", DBRecord.UserEntry.sPassword);
                        AddParameter(command, "@UserName", DBRecord.UserEntry.sUserName);
                        AddParameter(command, "@LastUpdate", now);
                        AddParameter(command, "@ErrorCount", DBRecord.nErrorCount);
                        AddParameter(command, "@ActionTick", DBRecord.dwActionTick);
                        AddParameter(command, "@SSNo", DBRecord.UserEntry.sSSNo);
                        AddParameter(command, "@BirthDay", DBRecord.UserEntryAdd?.sBirthDay ?? string.Empty);
                        AddParameter(command, "@Phone", DBRecord.UserEntry.sPhone);
                        AddParameter(command, "@MobilePhone", DBRecord.UserEntryAdd?.sMobilePhone ?? string.Empty);
                        AddParameter(command, "@Email", DBRecord.UserEntry.sEMail);
                        AddParameter(command, "@Quiz1", DBRecord.UserEntry.sQuiz);
                        AddParameter(command, "@Answer1", DBRecord.UserEntry.sAnswer);
                        AddParameter(command, "@Quiz2", DBRecord.UserEntryAdd?.sQuiz2 ?? string.Empty);
                        AddParameter(command, "@Answer2", DBRecord.UserEntryAdd?.sAnswer2 ?? string.Empty);
                        AddParameter(command, "@LoginId", DBRecord.UserEntry.sAccount);
                        result = LoginDatabaseCommandUtil.ExecuteNonQuery(command);
                        break;
                }
            }
            finally
            {
                Close(ref dbConnection);
            }

            return result;
        }

        internal int RecoverPendingAccountSaveJournalForValidation()
        {
            return RecoverPendingAccountSaveJournal();
        }

        private int RecoverPendingAccountSaveJournal()
        {
            var journalRecords = PendingAccountSaveJournal.LoadAll(message => _logQueue.Enqueue(message));
            if (journalRecords.Count == 0)
            {
                return 0;
            }

            var recovered = 0;
            foreach (var journalRecord in journalRecords)
            {
                var operation = "RecoverAccountSave:" + (journalRecord.Account ?? string.Empty);
                try
                {
                    var result = LoginSqlSaveResilience.Execute(
                        ProviderKind,
                        LoginSqlSaveDomain.Account,
                        operation,
                        () => ApplyPendingAccountSaveJournalRecordOnce(journalRecord));
                    if (result >= 0)
                    {
                        PendingAccountSaveJournal.Delete(journalRecord, message => _logQueue.Enqueue(message));
                        recovered++;
                    }
                    else
                    {
                        RecordAccountSaveFailure(operation, null);
                        _logQueue.Enqueue("[DBSave] LoginSvr 账号保存 journal 重放失败: " + operation);
                    }
                }
                catch (Exception ex)
                {
                    RecordAccountSaveFailure(operation, ex);
                    _logQueue.Enqueue("[DBSave] LoginSvr 账号保存 journal 重放异常: " + operation + " Error=" + ex.Message);
                }
            }

            if (recovered > 0)
            {
                _logQueue.Enqueue("[DBSave] 已从账号保存 journal 恢复 pending account save: recovered=" + recovered);
                LoadQuickList();
            }

            return recovered;
        }

        private int ApplyPendingAccountSaveJournalRecordOnce(PendingAccountSaveJournalRecord journalRecord)
        {
            var accountRecord = journalRecord?.AccountRecord;
            if (accountRecord?.UserEntry == null || string.IsNullOrWhiteSpace(accountRecord.UserEntry.sAccount))
            {
                return -1;
            }

            accountRecord.UserEntry.sAccount = accountRecord.UserEntry.sAccount.Trim();
            IDbConnection dbConnection = null;
            if (!Open(ref dbConnection, true))
            {
                return -1;
            }

            IDbTransaction transaction = null;
            try
            {
                transaction = dbConnection.BeginTransaction();
                var result = journalRecord.OperationFlag switch
                {
                    1 => UpsertAccountRecord(dbConnection, transaction, accountRecord, forceActive: true),
                    2 => DeleteAccountRecord(dbConnection, transaction, accountRecord.UserEntry.sAccount),
                    _ => UpsertAccountRecord(dbConnection, transaction, accountRecord, forceActive: false)
                };
                transaction.Commit();
                return result;
            }
            catch
            {
                try
                {
                    transaction?.Rollback();
                }
                catch
                {
                    // Preserve the original recovery failure.
                }

                throw;
            }
            finally
            {
                transaction?.Dispose();
                Close(ref dbConnection);
            }
        }

        private int UpsertAccountRecord(IDbConnection connection, IDbTransaction transaction, TAccountDBRecord accountRecord, bool forceActive)
        {
            var existingId = ReadAccountIdByLoginId(connection, transaction, accountRecord.UserEntry.sAccount);
            if (existingId > 0)
            {
                UpdateExistingAccountRecord(connection, transaction, accountRecord, forceActive);
                return existingId;
            }

            return InsertAccountRecord(connection, transaction, accountRecord, deleted: false);
        }

        private int ReadAccountIdByLoginId(IDbConnection connection, IDbTransaction transaction, string account)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "SELECT Id FROM TBL_ACCOUNT WHERE LOWER(FLD_LOGINID)=LOWER(@LoginId) LIMIT 1";
            AddParameter(command, "@LoginId", account);
            var value = LoginDatabaseCommandUtil.ExecuteScalar(command);
            return value == null || value is DBNull ? 0 : Convert.ToInt32(value);
        }

        private int InsertAccountRecord(IDbConnection connection, IDbTransaction transaction, TAccountDBRecord accountRecord, bool deleted)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            var now = DateTime.Now;
            command.CommandText =
                "INSERT INTO TBL_ACCOUNT (FLD_LOGINID, FLD_PASSWORD, FLD_USERNAME, FLD_CREATEDATE, FLD_LASTUPDATE, FLD_DELETED, FLD_ERRORCOUNT, FLD_ACTIONTICK, FLD_SSNO, FLD_BIRTHDAY, FLD_PHONE, FLD_MOBILEPHONE, FLD_EMAIL, FLD_QUIZ1, FLD_ANSWER1, FLD_QUIZ2, FLD_ANSWER2) " +
                "VALUES (@LoginId, @Password, @UserName, @CreateDate, @LastUpdate, @Deleted, @ErrorCount, @ActionTick, @SSNo, @BirthDay, @Phone, @MobilePhone, @Email, @Quiz1, @Answer1, @Quiz2, @Answer2);";
            AddAccountFieldParameters(command, accountRecord, now);
            AddParameter(command, "@CreateDate", now);
            AddParameter(command, "@Deleted", deleted ? 1 : 0);
            LoginDatabaseCommandUtil.ExecuteNonQuery(command);
            return GetLastInsertedId(connection, transaction);
        }

        private int UpdateExistingAccountRecord(IDbConnection connection, IDbTransaction transaction, TAccountDBRecord accountRecord, bool forceActive)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            var deletedSql = forceActive ? "FLD_DELETED=0, " : string.Empty;
            command.CommandText =
                "UPDATE TBL_ACCOUNT SET " + deletedSql +
                "FLD_PASSWORD=@Password, FLD_USERNAME=@UserName, FLD_LASTUPDATE=@LastUpdate, FLD_ERRORCOUNT=@ErrorCount, FLD_ACTIONTICK=@ActionTick, " +
                "FLD_SSNO=@SSNo, FLD_BIRTHDAY=@BirthDay, FLD_PHONE=@Phone, FLD_MOBILEPHONE=@MobilePhone, FLD_EMAIL=@Email, FLD_QUIZ1=@Quiz1, FLD_ANSWER1=@Answer1, FLD_QUIZ2=@Quiz2, FLD_ANSWER2=@Answer2 " +
                "WHERE FLD_LOGINID=@LoginId;";
            AddAccountFieldParameters(command, accountRecord, DateTime.Now);
            return LoginDatabaseCommandUtil.ExecuteNonQuery(command);
        }

        private int DeleteAccountRecord(IDbConnection connection, IDbTransaction transaction, string account)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = "UPDATE TBL_ACCOUNT SET FLD_DELETED=1, FLD_LASTUPDATE=@LastUpdate WHERE FLD_LOGINID=@LoginId;";
            AddParameter(command, "@LastUpdate", DateTime.Now);
            AddParameter(command, "@LoginId", account);
            return LoginDatabaseCommandUtil.ExecuteNonQuery(command);
        }

        private static void AddAccountFieldParameters(IDbCommand command, TAccountDBRecord accountRecord, DateTime lastUpdate)
        {
            AddParameter(command, "@LoginId", accountRecord.UserEntry.sAccount);
            AddParameter(command, "@Password", accountRecord.UserEntry.sPassword);
            AddParameter(command, "@UserName", accountRecord.UserEntry.sUserName);
            AddParameter(command, "@LastUpdate", lastUpdate);
            AddParameter(command, "@ErrorCount", accountRecord.nErrorCount);
            AddParameter(command, "@ActionTick", accountRecord.dwActionTick);
            AddParameter(command, "@SSNo", accountRecord.UserEntry.sSSNo);
            AddParameter(command, "@BirthDay", accountRecord.UserEntryAdd?.sBirthDay ?? string.Empty);
            AddParameter(command, "@Phone", accountRecord.UserEntry.sPhone);
            AddParameter(command, "@MobilePhone", accountRecord.UserEntryAdd?.sMobilePhone ?? string.Empty);
            AddParameter(command, "@Email", accountRecord.UserEntry.sEMail);
            AddParameter(command, "@Quiz1", accountRecord.UserEntry.sQuiz);
            AddParameter(command, "@Answer1", accountRecord.UserEntry.sAnswer);
            AddParameter(command, "@Quiz2", accountRecord.UserEntryAdd?.sQuiz2 ?? string.Empty);
            AddParameter(command, "@Answer2", accountRecord.UserEntryAdd?.sAnswer2 ?? string.Empty);
        }

        public bool Update(int nIndex, ref TAccountDBRecord DBRecord)
        {
            if (nIndex < 0)
            {
                return false;
            }

            return UpdateRecord(DBRecord, 0) >= 0;
        }

        public bool Add(ref TAccountDBRecord DBRecord)
        {
            if (DBRecord?.UserEntry == null)
                return false;

            var sAccount = DBRecord.UserEntry.sAccount;
            if (string.IsNullOrWhiteSpace(sAccount))
                return false;

            sAccount = sAccount.Trim();
            DBRecord.UserEntry.sAccount = sAccount;

            if (Index(sAccount) >= 0)
                return false;

            var nIndex = UpdateRecord(DBRecord, 1);
            if (nIndex <= 0)
                return false;

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_quickListLock, 76, "LoginSvr/DB/AccountDB.cs :: _quickListLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    // Avoid duplicates if a concurrent reload/insert already added it.
                    if (_quickList.Any(o => string.Equals(o.sAccount, sAccount, StringComparison.OrdinalIgnoreCase)))
                        return true;

                    _quickList.Add(new AccountQuick(sAccount, nIndex));
                }
            }

            return true;
        }

        public bool Delete(int nIndex, ref TAccountDBRecord DBRecord)
        {
            if (nIndex < 0)
            {
                return false;
            }

            if (DBRecord?.UserEntry == null)
                return false;

            // Ensure we have an account name for the DELETE-by-loginId query.
            if (string.IsNullOrWhiteSpace(DBRecord.UserEntry.sAccount))
            {
                using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_quickListLock, 76, "LoginSvr/DB/AccountDB.cs :: _quickListLock"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        var existing = _quickList.FirstOrDefault(q => q.nIndex == nIndex);
                        if (existing != null)
                            DBRecord.UserEntry.sAccount = existing.sAccount;
                    }
                }
            }

            var up = UpdateRecord(DBRecord, 2);
            if (up < 0)
                return false;

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_quickListLock, 76, "LoginSvr/DB/AccountDB.cs :: _quickListLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    for (var i = 0; i < _quickList.Count; i++)
                    {
                        if (_quickList[i].nIndex == nIndex)
                        {
                            _quickList.RemoveAt(i);
                            break;
                        }
                    }
                }
            }

            return true;
        }

        public bool StopAndWaitForPendingAccountSaves(TimeSpan timeout, CancellationToken cancellationToken)
        {
            var startFailureCount = FailedAccountSaveCount;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_saveLifecycleLock, 77, "LoginSvr/DB/AccountDB.cs :: _saveLifecycleLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    _rejectNewAccountSaves = true;
                }
            }

            var deadlineUtc = DateTime.UtcNow.Add(timeout <= TimeSpan.Zero ? TimeSpan.FromSeconds(30) : timeout);
            var completed = true;
            string stopLogMessage = null;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_saveLifecycleLock, 77, "LoginSvr/DB/AccountDB.cs :: _saveLifecycleLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    while (_pendingAccountSaves.Count > 0)
                    {
                        if (cancellationToken.IsCancellationRequested)
                        {
                            stopLogMessage = "[DBSave] LoginSvr 停服等待账号保存被取消，仍有保存未完成: " + DescribePendingAccountSaves();
                            completed = false;
                            break;
                        }

                        var remaining = deadlineUtc - DateTime.UtcNow;
                        if (remaining <= TimeSpan.Zero)
                        {
                            stopLogMessage = "[DBSave] LoginSvr 停服等待账号保存超时，仍有保存未完成: " + DescribePendingAccountSaves();
                            completed = false;
                            break;
                        }

                        var waitTime = remaining > TimeSpan.FromMilliseconds(250)
                            ? TimeSpan.FromMilliseconds(250)
                            : remaining;
                        __lyoLockScope.Wait(waitTime);
                    }

                    var failedDuringWait = _failedAccountSaveCount - startFailureCount;
                    if (completed && failedDuringWait > 0)
                    {
                        stopLogMessage = "[DBSave] LoginSvr 账号保存队列已清空，但有 "
                            + failedDuringWait
                            + " 个保存明确失败: "
                            + DescribeRecentFailedAccountSaves();
                        completed = false;
                    }
                }
            }

            if (stopLogMessage != null)
            {
                _logQueue.Enqueue(stopLogMessage);
            }

            var journalCount = PendingAccountSaveJournal.PendingFileCount();
            if (completed && journalCount > 0)
            {
                _logQueue.Enqueue("[DBSave] LoginSvr 账号保存队列已清空，但仍有未确认账号保存 journal: count="
                    + journalCount
                    + "。账号 journal 会在下次初始化账号库时按账号名幂等重放。");
                completed = false;
            }

            if (completed)
            {
                _logQueue.Enqueue("[DBSave] LoginSvr 账号保存已 drain 完成，pending account save=0。");
            }

            return completed;
        }

        internal int PendingAccountSaveCountForValidation
        {
            get
            {
                using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_saveLifecycleLock, 77, "LoginSvr/DB/AccountDB.cs :: _saveLifecycleLock"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        return _pendingAccountSaves.Count;
                    }
                }
            }
        }

        internal long FailedAccountSaveCountForValidation => FailedAccountSaveCount;

        internal string DescribeDrainStateSnapshot()
        {
            string pending;
            long failed;
            string recentFailed;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_saveLifecycleLock, 77, "LoginSvr/DB/AccountDB.cs :: _saveLifecycleLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    pending = DescribePendingAccountSaves();
                    failed = _failedAccountSaveCount;
                    recentFailed = DescribeRecentFailedAccountSaves();
                }
            }

            return "pending="
                + pending
                + ", failed="
                + failed
                + ", journal="
                + PendingAccountSaveJournal.PendingFileCount()
                + ", recentFailed="
                + recentFailed;
        }

        internal bool TryBeginAccountSaveForValidation(string operation, out int saveOperationId)
        {
            return TryBeginAccountSave(operation, out saveOperationId);
        }

        internal void EndAccountSaveForValidation(int saveOperationId)
        {
            EndAccountSave(saveOperationId);
        }

        internal void ResetAccountSaveLifecycleForValidation()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_saveLifecycleLock, 77, "LoginSvr/DB/AccountDB.cs :: _saveLifecycleLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    _pendingAccountSaves.Clear();
                    _recentFailedAccountSaves.Clear();
                    _failedAccountSaveCount = 0;
                    _rejectNewAccountSaves = false;
                    _nextSaveOperationId = 0;
                    Monitor.PulseAll(_saveLifecycleLock);
                }
            }
        }

        private long FailedAccountSaveCount
        {
            get
            {
                using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_saveLifecycleLock, 77, "LoginSvr/DB/AccountDB.cs :: _saveLifecycleLock"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        return _failedAccountSaveCount;
                    }
                }
            }
        }

        private bool TryBeginAccountSave(string operation, out int saveOperationId)
        {
            saveOperationId = 0;
            var normalizedOperation = string.IsNullOrWhiteSpace(operation) ? "<unknown>" : operation;
            var rejected = false;

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_saveLifecycleLock, 77, "LoginSvr/DB/AccountDB.cs :: _saveLifecycleLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (_rejectNewAccountSaves)
                    {
                        rejected = true;
                    }
                    else
                    {
                        saveOperationId = unchecked(++_nextSaveOperationId);
                        if (saveOperationId == 0)
                        {
                            saveOperationId = unchecked(++_nextSaveOperationId);
                        }

                        _pendingAccountSaves[saveOperationId] = normalizedOperation;
                        return true;
                    }
                }
            }

            if (rejected)
            {
                _logQueue.Enqueue("[DBSave] LoginSvr 正在停服，拒绝新的账号保存请求: " + normalizedOperation);
                RecordAccountSaveFailure(normalizedOperation, null);
            }

            return false;
        }

        private void EndAccountSave(int saveOperationId)
        {
            if (saveOperationId == 0)
            {
                return;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_saveLifecycleLock, 77, "LoginSvr/DB/AccountDB.cs :: _saveLifecycleLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    _pendingAccountSaves.Remove(saveOperationId);
                    Monitor.PulseAll(_saveLifecycleLock);
                }
            }
        }

        private void RecordAccountSaveFailure(string operation, Exception exception)
        {
            var text = string.IsNullOrWhiteSpace(operation) ? "<unknown>" : operation;
            if (exception != null)
            {
                text += " error=" + exception.GetType().Name + ": " + exception.Message;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_saveLifecycleLock, 77, "LoginSvr/DB/AccountDB.cs :: _saveLifecycleLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    _failedAccountSaveCount++;
                    _recentFailedAccountSaves.Enqueue(text);
                    while (_recentFailedAccountSaves.Count > 20)
                    {
                        _recentFailedAccountSaves.Dequeue();
                    }
                }
            }
        }

        private string DescribePendingAccountSaves()
        {
            if (_pendingAccountSaves.Count == 0)
            {
                return "0";
            }

            return _pendingAccountSaves.Count + " [" + string.Join(", ", _pendingAccountSaves.Values.Take(20)) + "]";
        }

        private string DescribeRecentFailedAccountSaves()
        {
            return string.Join(", ", _recentFailedAccountSaves.ToArray());
        }

    }
}
