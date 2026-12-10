using SystemModule.Common;

namespace DBSvr
{
    public class ConfigManager : IniFile
    {
        public ConfigManager(string fileName, bool loadFile = true) : base(fileName)
        {
            if (loadFile)
            {
                LoadFromFile();
            }
        }

        public string DatabaseBaseDirectory { get; set; } = System.AppContext.BaseDirectory;

        public void LoadFromFile()
        {
            Load();
        }

        public void LoadConfig()
        {
            if (ReadString("DataBase", "DbType", "") == "")
            {
                WriteString("DataBase", "DbType", DBShare.DbType);
            }
            DBShare.DbType = DatabaseConfig.NormalizeProviderName(ReadString("DataBase", "DbType", DBShare.DbType));

            var oldMySqlConnectionString = ReadString("DataBase", "ConnctionString", "");
            var mySqlConnectionString = ReadString("DataBase", "ConnectionString", "");
            if (oldMySqlConnectionString == "" && mySqlConnectionString == "")
            {
                oldMySqlConnectionString = DBShare.MySqlConnectionString;
                mySqlConnectionString = DBShare.MySqlConnectionString;
            }
            else if (oldMySqlConnectionString == "")
            {
                oldMySqlConnectionString = mySqlConnectionString;
            }
            else if (mySqlConnectionString == "")
            {
                mySqlConnectionString = oldMySqlConnectionString;
            }
            else
            {
                mySqlConnectionString = oldMySqlConnectionString;
            }

            var mySqlConnectionOptions = LoadMySqlConnectionOptions();
            var normalizedMySqlConnectionString = DatabaseConfig.NormalizeMySqlConnectionString(oldMySqlConnectionString, mySqlConnectionOptions);
            WriteString("DataBase", "ConnctionString", normalizedMySqlConnectionString);
            WriteString("DataBase", "ConnectionString", normalizedMySqlConnectionString);
            DBShare.MySqlConnectionString = normalizedMySqlConnectionString;
            DBShare.MySqlConnectionOptions = mySqlConnectionOptions;

            var oldSqliteConnectionString = ReadString("DataBase", "SqliteConnctionString", "");
            var sqliteConnectionString = ReadString("DataBase", "SqliteConnectionString", "");
            if (oldSqliteConnectionString == "" && sqliteConnectionString == "")
            {
                oldSqliteConnectionString = DBShare.SqliteConnectionString;
                sqliteConnectionString = DBShare.SqliteConnectionString;
            }
            else if (oldSqliteConnectionString == "")
            {
                oldSqliteConnectionString = sqliteConnectionString;
            }
            else if (sqliteConnectionString == "")
            {
                sqliteConnectionString = oldSqliteConnectionString;
            }
            else
            {
                sqliteConnectionString = oldSqliteConnectionString;
            }

            WriteString("DataBase", "SqliteConnctionString", oldSqliteConnectionString);
            WriteString("DataBase", "SqliteConnectionString", sqliteConnectionString);
            DBShare.SqliteConnectionString = oldSqliteConnectionString;

            var databaseSettings = DatabaseConfig.CreateSettings(
                DBShare.DbType,
                DBShare.MySqlConnectionString,
                DBShare.SqliteConnectionString,
                string.IsNullOrWhiteSpace(DatabaseBaseDirectory) ? System.AppContext.BaseDirectory : DatabaseBaseDirectory,
                DBShare.MySqlConnectionOptions);
            DBShare.DbType = databaseSettings.ProviderName;
            DBShare.MySqlConnectionString = databaseSettings.MySqlConnectionString;
            DBShare.SqliteConnectionString = databaseSettings.SqliteConnectionString;
            DBShare.DBConnection = databaseSettings.ActiveConnectionString;
            DBShare.nServerPort = ReadInteger("Setup", "ServerPort", DBShare.nServerPort);
            DBShare.sServerAddr = ReadString("Setup", "ServerAddr", DBShare.sServerAddr);
            DBShare.g_nGatePort = ReadInteger("Setup", "GatePort", DBShare.g_nGatePort);
            DBShare.g_sGateAddr = ReadString("Setup", "GateAddr", DBShare.g_sGateAddr);
            DBShare.sIDServerAddr = ReadString("Server", "IDSAddr", DBShare.sIDServerAddr);
            DBShare.nIDServerPort = ReadInteger("Server", "IDSPort", DBShare.nIDServerPort);
            DBShare.sServerName = ReadString("Setup", "ServerName", DBShare.sServerName);
            DBShare.boDenyChrName = ReadBool("Setup", "DenyChrName", DBShare.boDenyChrName);
            DBShare.nDELMaxLevel = ReadInteger("Setup", "DELMaxLevel", DBShare.nDELMaxLevel);
            DBShare.dwInterval = Read<int>("DBClear", "Interval", DBShare.dwInterval);
            var LoadInteger = ReadInteger("Setup", "DynamicIPMode", -1);
            if (LoadInteger < 0)
            {
                WriteBool("Setup", "DynamicIPMode", DBShare.g_boDynamicIPMode);
            }
            else
            {
                DBShare.g_boDynamicIPMode = LoadInteger == 1;
            }
            DBShare.g_boEnglishNames = ReadBool("Setup", "EnglishNameOnly", DBShare.g_boEnglishNames);
        }

        private MySqlConnectionOptions LoadMySqlConnectionOptions()
        {
            const string section = "DataBase";
            var options = DatabaseConfig.CreateDefaultMySqlConnectionOptions();

            EnsureString(section, DatabaseConfig.MySqlPoolingKey, options.Pooling.ToString());
            options.Pooling = ReadInteger(section, DatabaseConfig.MySqlPoolingKey, options.Pooling);

            EnsureString(section, DatabaseConfig.MySqlMinPoolSizeKey, options.MinimumPoolSize.ToString());
            options.MinimumPoolSize = ReadInteger(
                section,
                DatabaseConfig.MySqlMinPoolSizeKey,
                ReadInteger(section, "MySqlMinimumPoolSize", options.MinimumPoolSize));

            EnsureString(section, DatabaseConfig.MySqlMaxPoolSizeKey, options.MaximumPoolSize.ToString());
            options.MaximumPoolSize = ReadInteger(
                section,
                DatabaseConfig.MySqlMaxPoolSizeKey,
                ReadInteger(section, "MySqlMaximumPoolSize", options.MaximumPoolSize));

            EnsureString(section, DatabaseConfig.MySqlConnectionTimeoutSecondsKey, options.ConnectionTimeoutSeconds.ToString());
            options.ConnectionTimeoutSeconds = ReadInteger(section, DatabaseConfig.MySqlConnectionTimeoutSecondsKey, options.ConnectionTimeoutSeconds);

            EnsureString(section, DatabaseConfig.MySqlDefaultCommandTimeoutSecondsKey, options.DefaultCommandTimeoutSeconds.ToString());
            options.DefaultCommandTimeoutSeconds = ReadInteger(
                section,
                DatabaseConfig.MySqlDefaultCommandTimeoutSecondsKey,
                ReadInteger(section, "CommandTimeoutSeconds", options.DefaultCommandTimeoutSeconds));

            EnsureString(section, DatabaseConfig.MySqlKeepAliveSecondsKey, options.KeepAliveSeconds.ToString());
            options.KeepAliveSeconds = ReadInteger(section, DatabaseConfig.MySqlKeepAliveSecondsKey, options.KeepAliveSeconds);

            EnsureString(section, DatabaseConfig.MySqlConnectionIdleTimeoutSecondsKey, options.ConnectionIdleTimeoutSeconds.ToString());
            options.ConnectionIdleTimeoutSeconds = ReadInteger(section, DatabaseConfig.MySqlConnectionIdleTimeoutSecondsKey, options.ConnectionIdleTimeoutSeconds);

            EnsureString(section, DatabaseConfig.MySqlConnectionLifeTimeSecondsKey, options.ConnectionLifeTimeSeconds.ToString());
            options.ConnectionLifeTimeSeconds = ReadInteger(section, DatabaseConfig.MySqlConnectionLifeTimeSecondsKey, options.ConnectionLifeTimeSeconds);

            EnsureString(section, DatabaseConfig.MySqlConnectionResetKey, options.ConnectionReset.ToString());
            options.ConnectionReset = ReadInteger(section, DatabaseConfig.MySqlConnectionResetKey, options.ConnectionReset);

            EnsureString(section, DatabaseConfig.MySqlAllowUserVariablesKey, options.AllowUserVariables.ToString());
            options.AllowUserVariables = ReadInteger(section, DatabaseConfig.MySqlAllowUserVariablesKey, options.AllowUserVariables);

            EnsureString(section, DatabaseConfig.MySqlAllowZeroDatetimeKey, options.AllowZeroDatetime.ToString());
            options.AllowZeroDatetime = ReadInteger(section, DatabaseConfig.MySqlAllowZeroDatetimeKey, options.AllowZeroDatetime);

            EnsureString(section, DatabaseConfig.MySqlConvertZeroDatetimeKey, options.ConvertZeroDatetime.ToString());
            options.ConvertZeroDatetime = ReadInteger(section, DatabaseConfig.MySqlConvertZeroDatetimeKey, options.ConvertZeroDatetime);

            EnsureString(section, DatabaseConfig.MySqlCharacterSetKey, options.CharacterSet);
            options.CharacterSet = ReadString(section, DatabaseConfig.MySqlCharacterSetKey, options.CharacterSet);

            return options;
        }

        private void EnsureString(string section, string key, string value)
        {
            if (ReadString(section, key, "") == "")
            {
                WriteString(section, key, value ?? string.Empty);
            }
        }
    }
}
