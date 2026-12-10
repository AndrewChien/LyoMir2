using System;
using SystemModule.Common;

namespace DBSvr.DB.Schema
{
    internal static class SqlDialectFactory
    {
        public static ISqlDialect Create(DatabaseProviderKind provider)
        {
            return provider switch
            {
                DatabaseProviderKind.Sqlite => new SqliteDialect(),
                DatabaseProviderKind.MySql => new MySqlDialect(),
                _ => throw new ArgumentOutOfRangeException(nameof(provider), provider, null)
            };
        }
    }
}
