namespace AdminContracts;

public sealed record AdminFeatureCatalogDto
{
    public string SchemaVersion { get; init; } = "1.0";

    public DateTimeOffset GeneratedAtUtc { get; init; }

    public string ProjectRoot { get; init; } = string.Empty;

    public string BuildRoot { get; init; } = string.Empty;

    public AdminFeatureCatalogSummaryDto Summary { get; init; } = new();

    public IReadOnlyList<AdminConfigurationOptionDto> ConfigurationOptions { get; init; } = Array.Empty<AdminConfigurationOptionDto>();

    public IReadOnlyList<AdminDataFileDto> DataFiles { get; init; } = Array.Empty<AdminDataFileDto>();

    public IReadOnlyList<AdminScriptFileDto> ScriptFiles { get; init; } = Array.Empty<AdminScriptFileDto>();

    public IReadOnlyList<AdminDatabaseTableDto> DatabaseTables { get; init; } = Array.Empty<AdminDatabaseTableDto>();

    public IReadOnlyList<AdminCommandDto> Commands { get; init; } = Array.Empty<AdminCommandDto>();

    public IReadOnlyList<AdminRuntimeObjectDto> RuntimeObjects { get; init; } = Array.Empty<AdminRuntimeObjectDto>();

    public IReadOnlyList<AdminMirFormsMappingDto> MirFormsMappings { get; init; } = Array.Empty<AdminMirFormsMappingDto>();
}

public sealed record AdminFeatureCatalogSummaryDto
{
    public int ConfigurationOptionCount { get; init; }

    public int DataFileCount { get; init; }

    public int ScriptFileCount { get; init; }

    public int LegacyScriptArchiveCount { get; init; }

    public int DatabaseTableCount { get; init; }

    public int CommandCount { get; init; }

    public int RuntimeObjectCount { get; init; }

    public int MirFormsMappingCount { get; init; }
}

public sealed record AdminConfigurationOptionDto
{
    public string Id { get; init; } = string.Empty;

    public string Service { get; init; } = string.Empty;

    public string SourcePath { get; init; } = string.Empty;

    public int LineNumber { get; init; }

    public string AccessKind { get; init; } = string.Empty;

    public string Method { get; init; } = string.Empty;

    public string ValueType { get; init; } = string.Empty;

    public string SectionExpression { get; init; } = string.Empty;

    public string? Section { get; init; }

    public string KeyExpression { get; init; } = string.Empty;

    public string? Key { get; init; }

    public bool IsDynamicKey { get; init; }

    public string? DefaultValueExpression { get; init; }

    public string? WriteValueExpression { get; init; }
}

public sealed record AdminDataFileDto
{
    public string Id { get; init; } = string.Empty;

    public string RootKind { get; init; } = string.Empty;

    public string RootPath { get; init; } = string.Empty;

    public string RelativePath { get; init; } = string.Empty;

    public string Extension { get; init; } = string.Empty;

    public long SizeBytes { get; init; }

    public DateTimeOffset? LastModifiedUtc { get; init; }

    public bool IsKnownStructuredFile { get; init; }

    public string EncodingRisk { get; init; } = string.Empty;
}

public sealed record AdminScriptFileDto
{
    public string Id { get; init; } = string.Empty;

    public string Category { get; init; } = string.Empty;

    public string RelativePath { get; init; } = string.Empty;

    public string SourcePath { get; init; } = string.Empty;

    public string Extension { get; init; } = string.Empty;

    public bool IsLegacyArchive { get; init; }

    public long SizeBytes { get; init; }

    public DateTimeOffset? LastModifiedUtc { get; init; }
}

public sealed record AdminDatabaseTableDto
{
    public string Id { get; init; } = string.Empty;

    public string TableName { get; init; } = string.Empty;

    public string Domain { get; init; } = string.Empty;

    public string ProviderScope { get; init; } = string.Empty;

    public int EvidenceCount { get; init; }

    public IReadOnlyList<AdminSourceReferenceDto> SourceReferences { get; init; } = Array.Empty<AdminSourceReferenceDto>();
}

public sealed record AdminCommandDto
{
    public string Id { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string? Description { get; init; }

    public string? HelpExpression { get; init; }

    public string MinimumPermission { get; init; } = string.Empty;

    public string MaximumPermission { get; init; } = string.Empty;

    public string ClassName { get; init; } = string.Empty;

    public string SourcePath { get; init; } = string.Empty;

    public int LineNumber { get; init; }
}

public sealed record AdminRuntimeObjectDto
{
    public string Id { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string Domain { get; init; } = string.Empty;

    public int EvidenceCount { get; init; }

    public IReadOnlyList<AdminSourceReferenceDto> SourceReferences { get; init; } = Array.Empty<AdminSourceReferenceDto>();
}

public sealed record AdminMirFormsMappingDto
{
    public string Id { get; init; } = string.Empty;

    public string FormName { get; init; } = string.Empty;

    public string SuggestedWebArea { get; init; } = string.Empty;

    public string? ReferenceSourcePath { get; init; }

    public string MigrationStatus { get; init; } = string.Empty;
}

public sealed record AdminSourceReferenceDto
{
    public string SourcePath { get; init; } = string.Empty;

    public int LineNumber { get; init; }
}
