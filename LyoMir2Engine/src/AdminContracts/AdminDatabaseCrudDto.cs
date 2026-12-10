namespace AdminContracts;

public sealed record AdminDatabaseCrudOverviewDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public IReadOnlyList<AdminDatabaseProviderStatusDto> Providers { get; init; } = Array.Empty<AdminDatabaseProviderStatusDto>();

    public IReadOnlyList<AdminDatabaseTableSchemaDto> Tables { get; init; } = Array.Empty<AdminDatabaseTableSchemaDto>();

    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
}

public sealed record AdminDatabaseProviderStatusDto
{
    public string Provider { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;

    public string DatabaseName { get; init; } = string.Empty;

    public string Source { get; init; } = string.Empty;

    public bool Available { get; init; }

    public string Message { get; init; } = string.Empty;

    public int TableCount { get; init; }
}

public sealed record AdminDatabaseTableSchemaDto
{
    public string Provider { get; init; } = string.Empty;

    public string DatabaseName { get; init; } = string.Empty;

    public string TableName { get; init; } = string.Empty;

    public string Domain { get; init; } = string.Empty;

    public int ColumnCount { get; init; }

    public long? RowCount { get; init; }

    public bool SupportsInsert { get; init; }

    public bool SupportsUpdate { get; init; }

    public bool SupportsDelete { get; init; }

    public string KeyKind { get; init; } = string.Empty;

    public IReadOnlyList<string> KeyColumns { get; init; } = Array.Empty<string>();

    public IReadOnlyList<AdminDatabaseColumnDto> Columns { get; init; } = Array.Empty<AdminDatabaseColumnDto>();
}

public sealed record AdminDatabaseColumnDto
{
    public int Ordinal { get; init; }

    public string Name { get; init; } = string.Empty;

    public string DataType { get; init; } = string.Empty;

    public bool IsNullable { get; init; }

    public bool IsPrimaryKey { get; init; }

    public bool IsAutoIncrement { get; init; }

    public string DefaultValue { get; init; } = string.Empty;
}

public sealed record AdminDatabaseTableRowsRequestDto
{
    public string Provider { get; init; } = "SQLite";

    public string TableName { get; init; } = string.Empty;

    public int Offset { get; init; }

    public int Take { get; init; } = 50;

    public string? FilterColumn { get; init; }

    public string? FilterValue { get; init; }
}

public sealed record AdminDatabaseTableRowsDto
{
    public string Provider { get; init; } = string.Empty;

    public string DatabaseName { get; init; } = string.Empty;

    public string TableName { get; init; } = string.Empty;

    public int Offset { get; init; }

    public int Take { get; init; }

    public int ReturnedCount { get; init; }

    public AdminDatabaseTableSchemaDto Schema { get; init; } = new();

    public IReadOnlyList<AdminDatabaseRowDto> Rows { get; init; } = Array.Empty<AdminDatabaseRowDto>();

    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
}

public sealed record AdminDatabaseRowDto
{
    public IReadOnlyDictionary<string, string?> Key { get; init; } = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyDictionary<string, string?> Values { get; init; } = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
}

public sealed record AdminDatabaseRowMutationRequestDto
{
    public string Provider { get; init; } = "SQLite";

    public string TableName { get; init; } = string.Empty;

    public IReadOnlyDictionary<string, string?> Key { get; init; } = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyDictionary<string, string?> Values { get; init; } = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

    public string? Reason { get; init; }
}

public sealed record AdminDatabaseRowDeleteRequestDto
{
    public string Provider { get; init; } = "SQLite";

    public string TableName { get; init; } = string.Empty;

    public IReadOnlyDictionary<string, string?> Key { get; init; } = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

    public string? Reason { get; init; }
}

public sealed record AdminDatabaseRowMutationResultDto
{
    public DateTimeOffset OccurredAtUtc { get; init; }

    public string Provider { get; init; } = string.Empty;

    public string DatabaseName { get; init; } = string.Empty;

    public string TableName { get; init; } = string.Empty;

    public string Operation { get; init; } = string.Empty;

    public bool Success { get; init; }

    public string Message { get; init; } = string.Empty;

    public string BackupSummary { get; init; } = string.Empty;

    public AdminDatabaseRowDto? Before { get; init; }

    public AdminDatabaseRowDto? After { get; init; }
}
