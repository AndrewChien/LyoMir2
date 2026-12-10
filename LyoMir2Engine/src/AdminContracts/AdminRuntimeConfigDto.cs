namespace AdminContracts;

public sealed record AdminRuntimeConfigOverviewDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public AdminRuntimeConfigSummaryDto Summary { get; init; } = new();

    public IReadOnlyList<AdminRuntimeConfigModuleDto> Modules { get; init; } = Array.Empty<AdminRuntimeConfigModuleDto>();
}

public sealed record AdminRuntimeConfigSummaryDto
{
    public int ModuleCount { get; init; }

    public int ExistingModuleCount { get; init; }

    public int MissingModuleCount { get; init; }

    public int SectionCount { get; init; }

    public int ItemCount { get; init; }

    public int EditableItemCount { get; init; }

    public int SensitiveItemCount { get; init; }

    public int KnownDefaultItemCount { get; init; }

    public int BusinessSwitchItemCount { get; init; }
}

public sealed record AdminRuntimeConfigModuleDto
{
    public string ModuleKey { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;

    public string SourcePath { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public string Impact { get; init; } = string.Empty;

    public bool Exists { get; init; }

    public string? MissingReason { get; init; }

    public DateTimeOffset? LastModifiedUtc { get; init; }

    public long SizeBytes { get; init; }

    public string Sha256 { get; init; } = string.Empty;

    public AdminRuntimeDatabaseConnectionDto? DatabaseConnection { get; init; }

    public IReadOnlyList<AdminRuntimeConfigSectionDto> Sections { get; init; } = Array.Empty<AdminRuntimeConfigSectionDto>();
}

public sealed record AdminRuntimeDatabaseConnectionDto
{
    public string Provider { get; init; } = string.Empty;

    public string ActiveConnectionSummary { get; init; } = string.Empty;

    public string MySqlConnectionSummary { get; init; } = string.Empty;

    public string SqliteConnectionSummary { get; init; } = string.Empty;

    public bool CanEdit { get; init; }

    public string? BlockReason { get; init; }

    public IReadOnlyList<string> EditableKeys { get; init; } = Array.Empty<string>();
}

public sealed record AdminRuntimeConfigSectionDto
{
    public string Name { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;

    public IReadOnlyList<AdminRuntimeConfigItemDto> Items { get; init; } = Array.Empty<AdminRuntimeConfigItemDto>();
}

public sealed record AdminRuntimeConfigItemDto
{
    public string Section { get; init; } = string.Empty;

    public string Key { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public string Value { get; init; } = string.Empty;

    public string ValueKind { get; init; } = string.Empty;

    public string DefaultValue { get; init; } = string.Empty;

    public string DefaultValueSource { get; init; } = string.Empty;

    public bool HasKnownDefaultValue { get; init; }

    public bool CurrentDiffersFromDefault { get; init; }

    public string OperationalCategory { get; init; } = string.Empty;

    public bool IsSensitive { get; init; }

    public bool IsBusinessSwitch { get; init; }

    public bool IsEditable { get; init; }

    public string ReadOnlyReason { get; init; } = string.Empty;

    public string ValidationHint { get; init; } = string.Empty;
}

public sealed record AdminRuntimeConfigPreviewRequestDto
{
    public string ModuleKey { get; init; } = string.Empty;

    public string ExpectedSha256 { get; init; } = string.Empty;

    public IReadOnlyList<AdminRuntimeConfigUpdateItemDto> Items { get; init; } = Array.Empty<AdminRuntimeConfigUpdateItemDto>();
}

public sealed record AdminRuntimeConfigUpdateItemDto
{
    public string Section { get; init; } = string.Empty;

    public string Key { get; init; } = string.Empty;

    public string Value { get; init; } = string.Empty;
}

public sealed record AdminRuntimeConfigPreviewDto
{
    public DateTimeOffset PreviewedAtUtc { get; init; }

    public string ModuleKey { get; init; } = string.Empty;

    public string ModuleName { get; init; } = string.Empty;

    public string ExpectedSha256 { get; init; } = string.Empty;

    public string CurrentSha256 { get; init; } = string.Empty;

    public int RequestedChangeCount { get; init; }

    public int ChangeCount { get; init; }

    public string Impact { get; init; } = string.Empty;

    public bool CanSave { get; init; }

    public string? BlockReason { get; init; }

    public IReadOnlyList<AdminRuntimeConfigChangeDto> Changes { get; init; } = Array.Empty<AdminRuntimeConfigChangeDto>();
}

public sealed record AdminRuntimeConfigChangeDto
{
    public string Section { get; init; } = string.Empty;

    public string Key { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;

    public string BeforeValue { get; init; } = string.Empty;

    public string AfterValue { get; init; } = string.Empty;

    public string ValueKind { get; init; } = string.Empty;
}

public sealed record AdminRuntimeConfigSaveResultDto
{
    public DateTimeOffset SavedAtUtc { get; init; }

    public string ModuleKey { get; init; } = string.Empty;

    public string ModuleName { get; init; } = string.Empty;

    public int ChangeCount { get; init; }

    public string Impact { get; init; } = string.Empty;

    public AdminBackupRecordDto? PreSaveBackup { get; init; }

    public string BeforeSha256 { get; init; } = string.Empty;

    public string AfterSha256 { get; init; } = string.Empty;

    public IReadOnlyList<AdminRuntimeConfigChangeDto> Changes { get; init; } = Array.Empty<AdminRuntimeConfigChangeDto>();
}

public sealed record AdminRuntimeDatabaseConnectionPreviewRequestDto
{
    public string ModuleKey { get; init; } = string.Empty;

    public string ExpectedSha256 { get; init; } = string.Empty;

    public string Provider { get; init; } = string.Empty;

    public string MySqlConnectionString { get; init; } = string.Empty;

    public string SqliteConnectionString { get; init; } = string.Empty;
}

public sealed record AdminRuntimeDatabaseConnectionPreviewDto
{
    public DateTimeOffset PreviewedAtUtc { get; init; }

    public string ModuleKey { get; init; } = string.Empty;

    public string ModuleName { get; init; } = string.Empty;

    public string ExpectedSha256 { get; init; } = string.Empty;

    public string CurrentSha256 { get; init; } = string.Empty;

    public string Provider { get; init; } = string.Empty;

    public string ActiveConnectionSummary { get; init; } = string.Empty;

    public string ValidationSummary { get; init; } = string.Empty;

    public int ChangeCount { get; init; }

    public string Impact { get; init; } = string.Empty;

    public bool CanSave { get; init; }

    public string? BlockReason { get; init; }

    public IReadOnlyList<AdminRuntimeConfigChangeDto> Changes { get; init; } = Array.Empty<AdminRuntimeConfigChangeDto>();
}

public sealed record AdminRuntimeDatabaseConnectionSaveResultDto
{
    public DateTimeOffset SavedAtUtc { get; init; }

    public string ModuleKey { get; init; } = string.Empty;

    public string ModuleName { get; init; } = string.Empty;

    public string Provider { get; init; } = string.Empty;

    public string ActiveConnectionSummary { get; init; } = string.Empty;

    public string ValidationSummary { get; init; } = string.Empty;

    public int ChangeCount { get; init; }

    public string Impact { get; init; } = string.Empty;

    public AdminBackupRecordDto? PreSaveBackup { get; init; }

    public string BeforeSha256 { get; init; } = string.Empty;

    public string AfterSha256 { get; init; } = string.Empty;

    public IReadOnlyList<AdminRuntimeConfigChangeDto> Changes { get; init; } = Array.Empty<AdminRuntimeConfigChangeDto>();
}
