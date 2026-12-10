using System.Collections.Generic;
using SystemModule.Common;

namespace DBSvr.DB.Schema
{
    internal interface ISqlDialect
    {
        DatabaseProviderKind Provider { get; }

        string QuoteIdentifier(string identifier);

        string AutoIncrementPrimaryKey { get; }

        string IntegerType { get; }

        string TextType { get; }

        string DateTimeType { get; }

        string BooleanType { get; }

        string BlobType { get; }

        string RealType { get; }

        string CurrentTimestamp { get; }

        string LastInsertIdSql { get; }

        string ParameterPrefix { get; }

        string ParameterName(string name);

        string LimitOffsetClause(int limit, int offset);

        string BuildUpsertStatement(
            string tableName,
            IReadOnlyList<string> insertColumns,
            IReadOnlyList<string> conflictColumns,
            IReadOnlyList<string> updateColumns);
    }
}
