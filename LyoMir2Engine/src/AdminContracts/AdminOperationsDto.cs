namespace AdminContracts;

public sealed record AdminStartupCheckDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public string ProjectRoot { get; init; } = string.Empty;

    public string BuildRoot { get; init; } = string.Empty;

    public AdminStartupCheckSummaryDto Summary { get; init; } = new();

    public IReadOnlyList<AdminStartupCheckItemDto> Items { get; init; } = Array.Empty<AdminStartupCheckItemDto>();
}

public sealed record AdminStartupCheckSummaryDto
{
    public int PassedCount { get; init; }

    public int WarningCount { get; init; }

    public int FailedCount { get; init; }
}

public sealed record AdminStartupCheckItemDto
{
    public string Category { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string Status { get; init; } = string.Empty;

    public string Detail { get; init; } = string.Empty;

    public string? TargetPath { get; init; }
}

public sealed record AdminAuditRecordDto
{
    public DateTimeOffset OccurredAtUtc { get; init; }

    public string Actor { get; init; } = string.Empty;

    public string? ClientIp { get; init; }

    public string Action { get; init; } = string.Empty;

    public string Target { get; init; } = string.Empty;

    public string Result { get; init; } = string.Empty;

    public string? Detail { get; init; }

    public string? BeforeSnapshot { get; init; }

    public string? AfterSnapshot { get; init; }

    public string? Diff { get; init; }

    public string? Exception { get; init; }
}

public sealed record AdminAuditLogEntryDto
{
    public long Id { get; init; }

    public DateTimeOffset OccurredAtUtc { get; init; }

    public string Actor { get; init; } = string.Empty;

    public string? ClientIp { get; init; }

    public string Action { get; init; } = string.Empty;

    public string Target { get; init; } = string.Empty;

    public string Result { get; init; } = string.Empty;

    public string? Detail { get; init; }

    public string? BeforeSnapshot { get; init; }

    public string? AfterSnapshot { get; init; }

    public string? Diff { get; init; }

    public string? Exception { get; init; }
}

public sealed record AdminAuditLogPageDto
{
    public int Take { get; init; }

    public int TotalCount { get; init; }

    public DateTimeOffset? FromUtc { get; init; }

    public DateTimeOffset? ToUtc { get; init; }

    public IReadOnlyList<AdminAuditLogEntryDto> Items { get; init; } = Array.Empty<AdminAuditLogEntryDto>();
}

public sealed record AdminAuditLogQueryDto
{
    public int Take { get; init; } = 500;

    public DateTimeOffset? FromUtc { get; init; }

    public DateTimeOffset? ToUtc { get; init; }

    public string Keyword { get; init; } = string.Empty;

    public string TargetPrefix { get; init; } = string.Empty;

    public IReadOnlyList<string> ActionPrefixes { get; init; } = Array.Empty<string>();
}

public sealed record AdminAuditBackupDto
{
    public DateTimeOffset CreatedAtUtc { get; init; }

    public string BackupDirectory { get; init; } = string.Empty;

    public IReadOnlyList<AdminBackupRecordDto> Files { get; init; } = Array.Empty<AdminBackupRecordDto>();
}

public sealed record AdminAuditRestorePreviewRequestDto
{
    public string BackupDirectory { get; init; } = string.Empty;
}

public sealed record AdminAuditRestoreApplyRequestDto
{
    public string BackupDirectory { get; init; } = string.Empty;

    public string? ExpectedBackupSha256Summary { get; init; }
}

public sealed record AdminAuditRestorePreviewDto
{
    public DateTimeOffset PreviewedAtUtc { get; init; }

    public string BackupDirectory { get; init; } = string.Empty;

    public string AuditLogRoot { get; init; } = string.Empty;

    public bool BackupExists { get; init; }

    public int BackupFileCount { get; init; }

    public int CurrentFileCount { get; init; }

    public long BackupSizeBytes { get; init; }

    public long CurrentSizeBytes { get; init; }

    public string BackupSha256Summary { get; init; } = string.Empty;

    public string CurrentSha256Summary { get; init; } = string.Empty;

    public string Impact { get; init; } = string.Empty;

    public bool CanRestore { get; init; }

    public string? BlockReason { get; init; }

    public IReadOnlyList<AdminAuditRestoreFileDto> Files { get; init; } = Array.Empty<AdminAuditRestoreFileDto>();
}

public sealed record AdminAuditRestoreResultDto
{
    public DateTimeOffset RestoredAtUtc { get; init; }

    public string BackupDirectory { get; init; } = string.Empty;

    public string AuditLogRoot { get; init; } = string.Empty;

    public string BackupSha256Summary { get; init; } = string.Empty;

    public IReadOnlyList<AdminBackupRecordDto> PreRestoreBackups { get; init; } = Array.Empty<AdminBackupRecordDto>();

    public int RestoredFileCount { get; init; }

    public int RemovedCurrentFileCount { get; init; }

    public string Summary { get; init; } = string.Empty;

    public IReadOnlyList<AdminAuditRestoreFileDto> Files { get; init; } = Array.Empty<AdminAuditRestoreFileDto>();
}

public sealed record AdminAuditRestoreFileDto
{
    public string FileName { get; init; } = string.Empty;

    public string CurrentPath { get; init; } = string.Empty;

    public string BackupPath { get; init; } = string.Empty;

    public bool CurrentExists { get; init; }

    public bool BackupExists { get; init; }

    public long CurrentSizeBytes { get; init; }

    public long BackupSizeBytes { get; init; }

    public string CurrentSha256 { get; init; } = string.Empty;

    public string BackupSha256 { get; init; } = string.Empty;
}

public sealed record AdminBackupRecordDto
{
    public DateTimeOffset CreatedAtUtc { get; init; }

    public string SourcePath { get; init; } = string.Empty;

    public string BackupPath { get; init; } = string.Empty;

    public string Sha256 { get; init; } = string.Empty;

    public long SizeBytes { get; init; }
}

public sealed record AdminBackupHistoryPageDto
{
    public string BackupRoot { get; init; } = string.Empty;

    public int TotalCount { get; init; }

    public IReadOnlyList<AdminBackupHistoryEntryDto> Items { get; init; } = Array.Empty<AdminBackupHistoryEntryDto>();
}

public sealed record AdminBackupHistoryEntryDto
{
    public DateTimeOffset CreatedAtUtc { get; init; }

    public string BackupKind { get; init; } = string.Empty;

    public string BatchName { get; init; } = string.Empty;

    public string RelativePath { get; init; } = string.Empty;

    public string BackupPath { get; init; } = string.Empty;

    public long SizeBytes { get; init; }
}

public sealed record AdminConfigBackupResultDto
{
    public DateTimeOffset CreatedAtUtc { get; init; }

    public string ModuleName { get; init; } = string.Empty;

    public int RequestedFileCount { get; init; }

    public int BackedUpFileCount { get; init; }

    public int SkippedFileCount { get; init; }

    public IReadOnlyList<AdminBackupRecordDto> Files { get; init; } = Array.Empty<AdminBackupRecordDto>();
}

public sealed record AdminDatabaseBackupResultDto
{
    public DateTimeOffset CreatedAtUtc { get; init; }

    public string DatabaseName { get; init; } = string.Empty;

    public string Provider { get; init; } = string.Empty;

    public int RequestedFileCount { get; init; }

    public int BackedUpFileCount { get; init; }

    public int SkippedFileCount { get; init; }

    public int TableCount { get; init; }

    public long RowCount { get; init; }

    public IReadOnlyList<string> Tables { get; init; } = Array.Empty<string>();

    public string BackupScope { get; init; } = string.Empty;

    public string Condition { get; init; } = string.Empty;

    public IReadOnlyList<AdminBackupRecordDto> Files { get; init; } = Array.Empty<AdminBackupRecordDto>();
}

public sealed record AdminDatabaseTableBackupRequestDto
{
    public string Provider { get; init; } = "SQLite";

    public IReadOnlyList<string> TableNames { get; init; } = Array.Empty<string>();
}

public sealed record AdminDatabaseConditionalBackupRequestDto
{
    public string Provider { get; init; } = "SQLite";

    public string ConditionKind { get; init; } = "CharacterName";

    public string Value { get; init; } = string.Empty;
}

public sealed record AdminDatabaseRestoreDrillRequestDto
{
    public string BackupPath { get; init; } = string.Empty;
}

public sealed record AdminDatabaseRestoreDrillResultDto
{
    public DateTimeOffset DrilledAtUtc { get; init; }

    public string BackupPath { get; init; } = string.Empty;

    public string Provider { get; init; } = string.Empty;

    public string BackupKind { get; init; } = string.Empty;

    public long SizeBytes { get; init; }

    public string Sha256 { get; init; } = string.Empty;

    public int TableCount { get; init; }

    public long RowCount { get; init; }

    public int StatementCount { get; init; }

    public string IntegrityStatus { get; init; } = string.Empty;

    public bool CanRestore { get; init; }

    public string? BlockReason { get; init; }

    public string Summary { get; init; } = string.Empty;

    public AdminDatabaseRestoreDiffPreviewDto DiffPreview { get; init; } = new();
}

public sealed record AdminDatabaseRestoreDiffPreviewDto
{
    public bool Available { get; init; }

    public string Status { get; init; } = string.Empty;

    public string Summary { get; init; } = string.Empty;

    public int CurrentTableCount { get; init; }

    public long CurrentRowCount { get; init; }

    public int BackupTableCount { get; init; }

    public long BackupRowCount { get; init; }

    public int MatchingTableCount { get; init; }

    public int AddedTableCount { get; init; }

    public int ExtraCurrentTableCount { get; init; }

    public int ChangedRowCountTableCount { get; init; }

    public IReadOnlyList<AdminDatabaseRestoreTableDiffDto> Tables { get; init; } = Array.Empty<AdminDatabaseRestoreTableDiffDto>();
}

public sealed record AdminDatabaseRestoreTableDiffDto
{
    public string TableName { get; init; } = string.Empty;

    public long? CurrentRowCount { get; init; }

    public long? BackupRowCount { get; init; }

    public long? RowDelta { get; init; }

    public string Status { get; init; } = string.Empty;
}

public sealed record AdminDatabaseRestoreApplyRequestDto
{
    public string BackupPath { get; init; } = string.Empty;

    public string? ExpectedBackupSha256 { get; init; }

    public string? ServiceStopCheckSummary { get; init; }

    public int? RunningServiceCountAtConfirmation { get; init; }

    public DateTimeOffset? ServiceStopCheckedAtUtc { get; init; }

    public bool StopRunningServicesBeforeRestore { get; init; }

    public string? DiffPreviewSummary { get; init; }
}

public sealed record AdminDatabaseRestoreResultDto
{
    public DateTimeOffset RestoredAtUtc { get; init; }

    public string Provider { get; init; } = string.Empty;

    public string BackupKind { get; init; } = string.Empty;

    public string BackupPath { get; init; } = string.Empty;

    public string BackupSha256 { get; init; } = string.Empty;

    public IReadOnlyList<AdminBackupRecordDto> PreRestoreBackups { get; init; } = Array.Empty<AdminBackupRecordDto>();

    public AdminServiceBulkControlResultDto? ServiceStopResult { get; init; }

    public int TableCount { get; init; }

    public long RowCount { get; init; }

    public int StatementCount { get; init; }

    public string Summary { get; init; } = string.Empty;
}

public sealed record AdminConfigRestorePreviewRequestDto
{
    public string BackupPath { get; init; } = string.Empty;

    public string SourcePath { get; init; } = string.Empty;
}

public sealed record AdminConfigRestoreApplyRequestDto
{
    public string BackupPath { get; init; } = string.Empty;

    public string SourcePath { get; init; } = string.Empty;

    public string? ExpectedBackupSha256 { get; init; }
}

public sealed record AdminConfigRestorePreviewDto
{
    public DateTimeOffset PreviewedAtUtc { get; init; }

    public string ModuleName { get; init; } = string.Empty;

    public string SourcePath { get; init; } = string.Empty;

    public string BackupPath { get; init; } = string.Empty;

    public bool SourceExists { get; init; }

    public bool BackupExists { get; init; }

    public long CurrentSizeBytes { get; init; }

    public long BackupSizeBytes { get; init; }

    public string CurrentSha256 { get; init; } = string.Empty;

    public string BackupSha256 { get; init; } = string.Empty;

    public int CurrentLineCount { get; init; }

    public int BackupLineCount { get; init; }

    public string DiffSummary { get; init; } = string.Empty;

    public string Impact { get; init; } = string.Empty;

    public bool CanRestore { get; init; }

    public string? BlockReason { get; init; }
}

public sealed record AdminConfigRestoreResultDto
{
    public DateTimeOffset RestoredAtUtc { get; init; }

    public string ModuleName { get; init; } = string.Empty;

    public string SourcePath { get; init; } = string.Empty;

    public string BackupPath { get; init; } = string.Empty;

    public AdminBackupRecordDto? PreRestoreBackup { get; init; }

    public string BeforeSha256 { get; init; } = string.Empty;

    public string AfterSha256 { get; init; } = string.Empty;

    public long RestoredSizeBytes { get; init; }

    public string DiffSummary { get; init; } = string.Empty;
}

public sealed record AdminConfigRestoreBatchPreviewRequestDto
{
    public string BatchName { get; init; } = string.Empty;

    public string ModuleName { get; init; } = string.Empty;

    public IReadOnlyList<AdminConfigRestorePreviewRequestDto> Files { get; init; } = Array.Empty<AdminConfigRestorePreviewRequestDto>();
}

public sealed record AdminConfigRestoreBatchApplyRequestDto
{
    public string BatchName { get; init; } = string.Empty;

    public string ModuleName { get; init; } = string.Empty;

    public IReadOnlyList<AdminConfigRestoreApplyRequestDto> Files { get; init; } = Array.Empty<AdminConfigRestoreApplyRequestDto>();
}

public sealed record AdminConfigRestoreBatchPreviewDto
{
    public DateTimeOffset PreviewedAtUtc { get; init; }

    public string BatchName { get; init; } = string.Empty;

    public string ModuleName { get; init; } = string.Empty;

    public int RequestedFileCount { get; init; }

    public int RestorableFileCount { get; init; }

    public int BlockedFileCount { get; init; }

    public long CurrentSizeBytes { get; init; }

    public long BackupSizeBytes { get; init; }

    public string Impact { get; init; } = string.Empty;

    public bool CanRestore { get; init; }

    public string? BlockReason { get; init; }

    public IReadOnlyList<AdminConfigRestorePreviewDto> Files { get; init; } = Array.Empty<AdminConfigRestorePreviewDto>();
}

public sealed record AdminConfigRestoreBatchResultDto
{
    public DateTimeOffset RestoredAtUtc { get; init; }

    public string BatchName { get; init; } = string.Empty;

    public string ModuleName { get; init; } = string.Empty;

    public int RequestedFileCount { get; init; }

    public int RestoredFileCount { get; init; }

    public string Summary { get; init; } = string.Empty;

    public IReadOnlyList<AdminConfigRestoreResultDto> Files { get; init; } = Array.Empty<AdminConfigRestoreResultDto>();
}
