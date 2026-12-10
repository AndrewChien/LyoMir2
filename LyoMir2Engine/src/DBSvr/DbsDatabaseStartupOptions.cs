using SystemModule.Common;

namespace DBSvr
{
    public sealed class DbsDatabaseStartupOptions
    {
        public string Provider { get; set; }

        public string MySqlConnectionString { get; set; }

        public string SqliteConnectionString { get; set; }

        public string ActiveConnectionString { get; set; }

        public string BaseDirectory { get; set; }

        public bool HasOverrides
        {
            get
            {
                return !string.IsNullOrWhiteSpace(Provider)
                    || !string.IsNullOrWhiteSpace(MySqlConnectionString)
                    || !string.IsNullOrWhiteSpace(SqliteConnectionString)
                    || !string.IsNullOrWhiteSpace(ActiveConnectionString);
            }
        }

        public void Apply()
        {
            if (!HasOverrides)
            {
                return;
            }

            var provider = string.IsNullOrWhiteSpace(Provider)
                ? DBShare.DbType
                : Provider;
            var mySqlConnectionString = string.IsNullOrWhiteSpace(MySqlConnectionString)
                ? DBShare.MySqlConnectionString
                : MySqlConnectionString;
            var sqliteConnectionString = string.IsNullOrWhiteSpace(SqliteConnectionString)
                ? DBShare.SqliteConnectionString
                : SqliteConnectionString;

            if (!string.IsNullOrWhiteSpace(ActiveConnectionString))
            {
                if (DatabaseConfig.ParseProvider(provider) == DatabaseProviderKind.Sqlite)
                {
                    sqliteConnectionString = ActiveConnectionString;
                }
                else
                {
                    mySqlConnectionString = ActiveConnectionString;
                }
            }

            var databaseSettings = DatabaseConfig.CreateSettings(
                provider,
                mySqlConnectionString,
                sqliteConnectionString,
                string.IsNullOrWhiteSpace(BaseDirectory) ? System.AppContext.BaseDirectory : BaseDirectory,
                DBShare.MySqlConnectionOptions);

            DBShare.DbType = databaseSettings.ProviderName;
            DBShare.MySqlConnectionString = databaseSettings.MySqlConnectionString;
            DBShare.SqliteConnectionString = databaseSettings.SqliteConnectionString;
            DBShare.DBConnection = databaseSettings.ActiveConnectionString;
        }
    }
}
