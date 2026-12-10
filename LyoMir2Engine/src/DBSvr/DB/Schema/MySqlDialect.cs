using System;
using System.Collections.Generic;
using System.Linq;
using SystemModule.Common;

namespace DBSvr.DB.Schema
{
    internal sealed class MySqlDialect : ISqlDialect
    {
        public DatabaseProviderKind Provider => DatabaseProviderKind.MySql;

        public string AutoIncrementPrimaryKey => "INT NOT NULL AUTO_INCREMENT PRIMARY KEY";

        public string IntegerType => "INT";

        public string TextType => "TEXT";

        public string DateTimeType => "DATETIME";

        public string BooleanType => "TINYINT(1)";

        public string BlobType => "LONGBLOB";

        public string RealType => "DOUBLE";

        public string CurrentTimestamp => "CURRENT_TIMESTAMP";

        public string LastInsertIdSql => "SELECT LAST_INSERT_ID();";

        public string ParameterPrefix => "@";

        public string QuoteIdentifier(string identifier)
        {
            return "`" + identifier.Replace("`", "``") + "`";
        }

        public string ParameterName(string name)
        {
            return ParameterPrefix + name.TrimStart('@', '?');
        }

        public string LimitOffsetClause(int limit, int offset)
        {
            if (limit < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(limit));
            }

            if (offset < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(offset));
            }

            return "LIMIT " + offset + ", " + limit;
        }

        public string BuildUpsertStatement(
            string tableName,
            IReadOnlyList<string> insertColumns,
            IReadOnlyList<string> conflictColumns,
            IReadOnlyList<string> updateColumns)
        {
            ValidateUpsertArguments(insertColumns, conflictColumns, updateColumns);
            return "INSERT INTO " + QuoteIdentifier(tableName) +
                   " (" + string.Join(", ", insertColumns.Select(QuoteIdentifier)) + ") VALUES " +
                   "(" + string.Join(", ", insertColumns.Select(ParameterName)) + ") " +
                   "ON DUPLICATE KEY UPDATE " +
                   string.Join(", ", updateColumns.Select(column => QuoteIdentifier(column) + " = VALUES(" + QuoteIdentifier(column) + ")"));
        }

        private static void ValidateUpsertArguments(
            IReadOnlyList<string> insertColumns,
            IReadOnlyList<string> conflictColumns,
            IReadOnlyList<string> updateColumns)
        {
            if (insertColumns == null || insertColumns.Count == 0)
            {
                throw new ArgumentException("Upsert 必须提供插入字段。", nameof(insertColumns));
            }

            if (conflictColumns == null || conflictColumns.Count == 0)
            {
                throw new ArgumentException("Upsert 必须提供冲突字段。", nameof(conflictColumns));
            }

            if (updateColumns == null || updateColumns.Count == 0)
            {
                throw new ArgumentException("Upsert 必须提供更新字段。", nameof(updateColumns));
            }
        }
    }
}
