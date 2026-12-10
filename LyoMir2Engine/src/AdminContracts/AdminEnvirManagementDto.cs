namespace AdminContracts;

public sealed record AdminEnvirOverviewDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public string RootLabel { get; init; } = string.Empty;

    public bool RootExists { get; init; }

    public AdminEnvirSummaryDto Summary { get; init; } = new();

    public IReadOnlyList<AdminEnvirDirectoryDto> Directories { get; init; } = Array.Empty<AdminEnvirDirectoryDto>();

    public IReadOnlyList<AdminEnvirFileDto> Files { get; init; } = Array.Empty<AdminEnvirFileDto>();

    public IReadOnlyList<string> TypeFilters { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
}

public sealed record AdminEnvirSummaryDto
{
    public int TotalFileCount { get; init; }

    public int DirectoryCount { get; init; }

    public int TextFileCount { get; init; }

    public int CSharpScriptCount { get; init; }

    public int JsonFileCount { get; init; }

    public int BinaryFileCount { get; init; }

    public int EditableCandidateCount { get; init; }

    public int ReadOnlyFileCount { get; init; }

    public DateTimeOffset? LatestModifiedUtc { get; init; }
}

public sealed record AdminEnvirDirectoryDto
{
    public string RelativePath { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;

    public int Depth { get; init; }

    public int FileCount { get; init; }

    public int TextFileCount { get; init; }

    public int CSharpScriptCount { get; init; }

    public int EditableCandidateCount { get; init; }

    public int ReadOnlyFileCount { get; init; }

    public DateTimeOffset? LatestModifiedUtc { get; init; }

    public string ManagedScope { get; init; } = string.Empty;

    public string AccessMode { get; init; } = string.Empty;
}

public sealed record AdminEnvirFileDto
{
    public string RelativePath { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;

    public string DirectoryPath { get; init; } = string.Empty;

    public string Extension { get; init; } = string.Empty;

    public string TypeLabel { get; init; } = string.Empty;

    public string AssetKind { get; init; } = string.Empty;

    public string ManagedScope { get; init; } = string.Empty;

    public string AccessMode { get; init; } = string.Empty;

    public bool IsEditableCandidate { get; init; }

    public bool RequiresBackupBeforeWrite { get; init; }

    public long SizeBytes { get; init; }

    public DateTimeOffset? LastModifiedUtc { get; init; }

    public string EncodingRisk { get; init; } = string.Empty;

    public string Notes { get; init; } = string.Empty;
}

public sealed record AdminEnvirFilePreviewDto
{
    public string RelativePath { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;

    public bool Exists { get; init; }

    public bool IsText { get; init; }

    public string EncodingName { get; init; } = string.Empty;

    public int TotalLines { get; init; }

    public int PreviewLineCount { get; init; }

    public bool Truncated { get; init; }

    public string ContentPreview { get; init; } = string.Empty;

    public long SizeBytes { get; init; }

    public DateTimeOffset? LastModifiedUtc { get; init; }

    public string Sha256 { get; init; } = string.Empty;

    public string AssetKind { get; init; } = string.Empty;

    public string ManagedScope { get; init; } = string.Empty;

    public string AccessMode { get; init; } = string.Empty;

    public string Notes { get; init; } = string.Empty;
}

public sealed record AdminEnvirTextDocumentDto
{
    public string RelativePath { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;

    public bool Exists { get; init; }

    public bool Editable { get; init; }

    public string? BlockReason { get; init; }

    public string EncodingName { get; init; } = string.Empty;

    public string NewLineKind { get; init; } = string.Empty;

    public int TotalLines { get; init; }

    public string Content { get; init; } = string.Empty;

    public string Sha256 { get; init; } = string.Empty;

    public long SizeBytes { get; init; }

    public DateTimeOffset? LastModifiedUtc { get; init; }

    public string AssetKind { get; init; } = string.Empty;

    public string ManagedScope { get; init; } = string.Empty;

    public string AccessMode { get; init; } = string.Empty;

    public string Notes { get; init; } = string.Empty;

    public bool RequiresSyntaxValidation { get; init; }
}

public sealed record AdminEnvirSavePreviewRequestDto
{
    public string RelativePath { get; init; } = string.Empty;

    public string ExpectedSha256 { get; init; } = string.Empty;

    public string Content { get; init; } = string.Empty;
}

public sealed record AdminEnvirSavePreviewDto
{
    public DateTimeOffset PreviewedAtUtc { get; init; }

    public string RelativePath { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;

    public bool CanSave { get; init; }

    public string? BlockReason { get; init; }

    public string ExpectedSha256 { get; init; } = string.Empty;

    public string CurrentSha256 { get; init; } = string.Empty;

    public string EncodingName { get; init; } = string.Empty;

    public string NewLineKind { get; init; } = string.Empty;

    public int OldLineCount { get; init; }

    public int NewLineCount { get; init; }

    public int ChangedLineCount { get; init; }

    public IReadOnlyList<int> FirstDiffLines { get; init; } = Array.Empty<int>();

    public string DiffSummary { get; init; } = string.Empty;

    public string Impact { get; init; } = string.Empty;

    public string ValidationStatus { get; init; } = string.Empty;

    public int ValidationErrorCount { get; init; }

    public IReadOnlyList<string> ValidationMessages { get; init; } = Array.Empty<string>();
}

public sealed record AdminEnvirSaveRequestDto
{
    public string RelativePath { get; init; } = string.Empty;

    public string ExpectedSha256 { get; init; } = string.Empty;

    public string Content { get; init; } = string.Empty;
}

public sealed record AdminEnvirSaveResultDto
{
    public DateTimeOffset SavedAtUtc { get; init; }

    public string RelativePath { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;

    public AdminBackupRecordDto? Backup { get; init; }

    public string BeforeSha256 { get; init; } = string.Empty;

    public string AfterSha256 { get; init; } = string.Empty;

    public string EncodingName { get; init; } = string.Empty;

    public string NewLineKind { get; init; } = string.Empty;

    public int OldLineCount { get; init; }

    public int NewLineCount { get; init; }

    public int ChangedLineCount { get; init; }

    public string DiffSummary { get; init; } = string.Empty;

    public string ValidationStatus { get; init; } = string.Empty;

    public int ValidationErrorCount { get; init; }

    public IReadOnlyList<string> ValidationMessages { get; init; } = Array.Empty<string>();
}

public sealed record AdminEnvirScriptDebugRequestDto
{
    public string RelativePath { get; init; } = string.Empty;

    public string ExpectedSha256 { get; init; } = string.Empty;

    public string Content { get; init; } = string.Empty;

    public string Reason { get; init; } = string.Empty;
}

public sealed record AdminEnvirScriptDebugResultDto
{
    public DateTimeOffset DebuggedAtUtc { get; init; }

    public string RelativePath { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;

    public string ExpectedSha256 { get; init; } = string.Empty;

    public string CurrentSha256 { get; init; } = string.Empty;

    public string EncodingName { get; init; } = string.Empty;

    public int LineCount { get; init; }

    public bool AnalyzedUnsavedContent { get; init; }

    public bool CanPassRuntimeValidation { get; init; }

    public string Status { get; init; } = string.Empty;

    public string Summary { get; init; } = string.Empty;

    public int SyntaxErrorCount { get; init; }

    public int SyntaxWarningCount { get; init; }

    public int ClassCount { get; init; }

    public int MethodCount { get; init; }

    public int RegisterMethodCount { get; init; }

    public int ScriptModuleAttributeCount { get; init; }

    public AdminBackupRecordDto SnapshotBackup { get; init; } = new();

    public string Reason { get; init; } = string.Empty;

    public IReadOnlyList<string> Diagnostics { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> ModuleHints { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> EntryPointHints { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> RegistryOperationHints { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> RiskMessages { get; init; } = Array.Empty<string>();
}

public sealed record AdminEnvirScriptDebugHistoryDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public string RelativePath { get; init; } = string.Empty;

    public int Take { get; init; }

    public int TotalMatchedCount { get; init; }

    public int ReturnedCount { get; init; }

    public IReadOnlyList<AdminEnvirScriptDebugHistoryItemDto> Items { get; init; } = Array.Empty<AdminEnvirScriptDebugHistoryItemDto>();
}

public sealed record AdminEnvirScriptDebugHistoryItemDto
{
    public long AuditId { get; init; }

    public DateTimeOffset OccurredAtUtc { get; init; }

    public string Actor { get; init; } = string.Empty;

    public string ClientIp { get; init; } = string.Empty;

    public string Result { get; init; } = string.Empty;

    public string RelativePath { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;

    public string Status { get; init; } = string.Empty;

    public string Summary { get; init; } = string.Empty;

    public bool CanPassRuntimeValidation { get; init; }

    public bool AnalyzedUnsavedContent { get; init; }

    public int SyntaxErrorCount { get; init; }

    public int SyntaxWarningCount { get; init; }

    public int RegisterMethodCount { get; init; }

    public string Reason { get; init; } = string.Empty;

    public string SnapshotBackupPath { get; init; } = string.Empty;

    public string Error { get; init; } = string.Empty;
}

public sealed record AdminEnvirRenameRequestDto
{
    public string RelativePath { get; init; } = string.Empty;

    public string ExpectedSha256 { get; init; } = string.Empty;

    public string NewFileName { get; init; } = string.Empty;

    public string Reason { get; init; } = string.Empty;
}

public sealed record AdminEnvirDeleteRequestDto
{
    public string RelativePath { get; init; } = string.Empty;

    public string ExpectedSha256 { get; init; } = string.Empty;

    public string Reason { get; init; } = string.Empty;
}

public sealed record AdminEnvirResourceOperationResultDto
{
    public DateTimeOffset OperatedAtUtc { get; init; }

    public string Operation { get; init; } = string.Empty;

    public string RelativePath { get; init; } = string.Empty;

    public string? NewRelativePath { get; init; }

    public string DisplayName { get; init; } = string.Empty;

    public AdminBackupRecordDto Backup { get; init; } = new();

    public string BeforeSha256 { get; init; } = string.Empty;

    public string? AfterSha256 { get; init; }

    public string AssetKind { get; init; } = string.Empty;

    public string Reason { get; init; } = string.Empty;
}

public sealed record AdminEnvirImportFileDto
{
    public string FileName { get; init; } = string.Empty;

    public byte[] Content { get; init; } = Array.Empty<byte>();
}

public sealed record AdminEnvirImportPreviewRequestDto
{
    public string TargetDirectory { get; init; } = string.Empty;

    public bool OverwriteExisting { get; init; }

    public IReadOnlyList<AdminEnvirImportFileDto> Files { get; init; } = Array.Empty<AdminEnvirImportFileDto>();
}

public sealed record AdminEnvirImportApplyRequestDto
{
    public string TargetDirectory { get; init; } = string.Empty;

    public bool OverwriteExisting { get; init; }

    public string Reason { get; init; } = string.Empty;

    public IReadOnlyList<AdminEnvirImportFileDto> Files { get; init; } = Array.Empty<AdminEnvirImportFileDto>();
}

public sealed record AdminEnvirImportPreviewDto
{
    public DateTimeOffset PreviewedAtUtc { get; init; }

    public string TargetDirectory { get; init; } = string.Empty;

    public bool OverwriteExisting { get; init; }

    public int RequestedFileCount { get; init; }

    public int ImportableFileCount { get; init; }

    public int BlockedFileCount { get; init; }

    public int NewFileCount { get; init; }

    public int OverwriteFileCount { get; init; }

    public long TotalSizeBytes { get; init; }

    public bool CanImport { get; init; }

    public string? BlockReason { get; init; }

    public string Impact { get; init; } = string.Empty;

    public IReadOnlyList<AdminEnvirImportFilePreviewDto> Files { get; init; } = Array.Empty<AdminEnvirImportFilePreviewDto>();
}

public sealed record AdminEnvirImportFilePreviewDto
{
    public string FileName { get; init; } = string.Empty;

    public string TargetRelativePath { get; init; } = string.Empty;

    public bool Exists { get; init; }

    public bool CanImport { get; init; }

    public string? BlockReason { get; init; }

    public string Extension { get; init; } = string.Empty;

    public string TypeLabel { get; init; } = string.Empty;

    public string AssetKind { get; init; } = string.Empty;

    public long SizeBytes { get; init; }

    public string EncodingName { get; init; } = string.Empty;

    public int LineCount { get; init; }

    public string ContentSha256 { get; init; } = string.Empty;

    public string? CurrentSha256 { get; init; }

    public bool RequiresSyntaxValidation { get; init; }

    public string ValidationStatus { get; init; } = string.Empty;

    public int ValidationErrorCount { get; init; }

    public IReadOnlyList<string> ValidationMessages { get; init; } = Array.Empty<string>();
}

public sealed record AdminEnvirImportResultDto
{
    public DateTimeOffset ImportedAtUtc { get; init; }

    public string TargetDirectory { get; init; } = string.Empty;

    public bool OverwriteExisting { get; init; }

    public int RequestedFileCount { get; init; }

    public int ImportedFileCount { get; init; }

    public int NewFileCount { get; init; }

    public int OverwriteFileCount { get; init; }

    public long TotalSizeBytes { get; init; }

    public AdminBackupRecordDto BatchManifestBackup { get; init; } = new();

    public string Reason { get; init; } = string.Empty;

    public IReadOnlyList<AdminEnvirImportFileResultDto> Files { get; init; } = Array.Empty<AdminEnvirImportFileResultDto>();
}

public sealed record AdminEnvirImportFileResultDto
{
    public string FileName { get; init; } = string.Empty;

    public string TargetRelativePath { get; init; } = string.Empty;

    public string Operation { get; init; } = string.Empty;

    public AdminBackupRecordDto? PreImportBackup { get; init; }

    public string? BeforeSha256 { get; init; }

    public string AfterSha256 { get; init; } = string.Empty;

    public long SizeBytes { get; init; }

    public string EncodingName { get; init; } = string.Empty;

    public string ValidationStatus { get; init; } = string.Empty;
}

public sealed record AdminEnvirMapConfigurationDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public bool Exists { get; init; }

    public string RelativePath { get; init; } = string.Empty;

    public string EncodingName { get; init; } = string.Empty;

    public string Sha256 { get; init; } = string.Empty;

    public int TotalLineCount { get; init; }

    public int MapCount { get; init; }

    public int TeleportCount { get; init; }

    public int UnparsedLineCount { get; init; }

    public int SafeMapCount { get; init; }

    public int FightMapCount { get; init; }

    public int NoReconnectMapCount { get; init; }

    public int DayMapCount { get; init; }

    public int NoRecallMapCount { get; init; }

    public int NoRandomMoveMapCount { get; init; }

    public int NoPositionMoveMapCount { get; init; }

    public int StallMapCount { get; init; }

    public int StructuredRuleMapCount { get; init; }

    public int ExtraRuleMapCount { get; init; }

    public IReadOnlyList<AdminEnvirMapEntryDto> Maps { get; init; } = Array.Empty<AdminEnvirMapEntryDto>();

    public IReadOnlyList<AdminEnvirMapTeleportDto> Teleports { get; init; } = Array.Empty<AdminEnvirMapTeleportDto>();

    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
}

public sealed record AdminEnvirMapEntryDto
{
    public int LineNumber { get; init; }

    public string MapCode { get; init; } = string.Empty;

    public string TemplateCode { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;

    public string RawOptions { get; init; } = string.Empty;

    public IReadOnlyList<string> OptionTags { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> ExtraOptionTags { get; init; } = Array.Empty<string>();

    public int StructuredRuleCount { get; init; }

    public int ExtraRuleCount { get; init; }

    public bool IsSafe { get; init; }

    public bool IsFight { get; init; }

    public bool IsDay { get; init; }

    public bool NoReconnect { get; init; }

    public string NoReconnectTarget { get; init; } = string.Empty;

    public bool NoRecall { get; init; }

    public bool NoRandomMove { get; init; }

    public bool NoPositionMove { get; init; }

    public bool Stall { get; init; }

    public string RawLine { get; init; } = string.Empty;
}

public sealed record AdminEnvirMapTeleportDto
{
    public int LineNumber { get; init; }

    public string FromMapCode { get; init; } = string.Empty;

    public int FromX { get; init; }

    public int FromY { get; init; }

    public string ToMapCode { get; init; } = string.Empty;

    public int ToX { get; init; }

    public int ToY { get; init; }

    public string RawLine { get; init; } = string.Empty;
}

public sealed record AdminEnvirStartPointConfigurationDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public bool Exists { get; init; }

    public string RelativePath { get; init; } = string.Empty;

    public string EncodingName { get; init; } = string.Empty;

    public string Sha256 { get; init; } = string.Empty;

    public int TotalLineCount { get; init; }

    public int StartPointCount { get; init; }

    public int MapCount { get; init; }

    public int CommentLineCount { get; init; }

    public int UnparsedLineCount { get; init; }

    public IReadOnlyList<AdminEnvirStartPointEntryDto> StartPoints { get; init; } = Array.Empty<AdminEnvirStartPointEntryDto>();

    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
}

public sealed record AdminEnvirStartPointEntryDto
{
    public int LineNumber { get; init; }

    public string MapCode { get; init; } = string.Empty;

    public int X { get; init; }

    public int Y { get; init; }

    public string RawLine { get; init; } = string.Empty;
}

public sealed record AdminEnvirMiniMapConfigurationDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public bool Exists { get; init; }

    public string RelativePath { get; init; } = string.Empty;

    public string EncodingName { get; init; } = string.Empty;

    public string Sha256 { get; init; } = string.Empty;

    public int TotalLineCount { get; init; }

    public int EntryCount { get; init; }

    public int MapCount { get; init; }

    public int MiniMapIdCount { get; init; }

    public int CommentLineCount { get; init; }

    public int UnparsedLineCount { get; init; }

    public IReadOnlyList<AdminEnvirMiniMapEntryDto> Entries { get; init; } = Array.Empty<AdminEnvirMiniMapEntryDto>();

    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
}

public sealed record AdminEnvirMiniMapEntryDto
{
    public int LineNumber { get; init; }

    public string MapCode { get; init; } = string.Empty;

    public int MiniMapId { get; init; }

    public string RawLine { get; init; } = string.Empty;
}

public sealed record AdminEnvirGuardConfigurationDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public bool Exists { get; init; }

    public string RelativePath { get; init; } = string.Empty;

    public string EncodingName { get; init; } = string.Empty;

    public string Sha256 { get; init; } = string.Empty;

    public int TotalLineCount { get; init; }

    public int GuardCount { get; init; }

    public int MapCount { get; init; }

    public int MonsterNameCount { get; init; }

    public int DirectionCount { get; init; }

    public int CommentLineCount { get; init; }

    public int UnparsedLineCount { get; init; }

    public IReadOnlyList<AdminEnvirGuardEntryDto> Guards { get; init; } = Array.Empty<AdminEnvirGuardEntryDto>();

    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
}

public sealed record AdminEnvirGuardEntryDto
{
    public int LineNumber { get; init; }

    public string MonsterName { get; init; } = string.Empty;

    public string MapCode { get; init; } = string.Empty;

    public int X { get; init; }

    public int Y { get; init; }

    public int Direction { get; init; }

    public string RawLine { get; init; } = string.Empty;
}

public sealed record AdminEnvirNoClearMonsterConfigurationDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public bool Exists { get; init; }

    public string RelativePath { get; init; } = string.Empty;

    public string EncodingName { get; init; } = string.Empty;

    public string Sha256 { get; init; } = string.Empty;

    public int TotalLineCount { get; init; }

    public int EntryCount { get; init; }

    public int UniqueMonsterNameCount { get; init; }

    public int DuplicateNameCount { get; init; }

    public int CommentLineCount { get; init; }

    public IReadOnlyList<AdminEnvirNoClearMonsterEntryDto> Entries { get; init; } = Array.Empty<AdminEnvirNoClearMonsterEntryDto>();

    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
}

public sealed record AdminEnvirNoClearMonsterEntryDto
{
    public int LineNumber { get; init; }

    public string MonsterName { get; init; } = string.Empty;

    public bool IsDuplicate { get; init; }

    public string RawLine { get; init; } = string.Empty;
}

public sealed record AdminEnvirHintItemListConfigurationDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public bool Exists { get; init; }

    public string RelativePath { get; init; } = string.Empty;

    public string EncodingName { get; init; } = string.Empty;

    public string Sha256 { get; init; } = string.Empty;

    public int TotalLineCount { get; init; }

    public int EntryCount { get; init; }

    public int UniqueItemNameCount { get; init; }

    public int DuplicateNameCount { get; init; }

    public int CommentLineCount { get; init; }

    public IReadOnlyList<AdminEnvirHintItemListEntryDto> Entries { get; init; } = Array.Empty<AdminEnvirHintItemListEntryDto>();

    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
}

public sealed record AdminEnvirHintItemListEntryDto
{
    public int LineNumber { get; init; }

    public string ItemName { get; init; } = string.Empty;

    public bool IsDuplicate { get; init; }

    public string RawLine { get; init; } = string.Empty;
}

public sealed record AdminEnvirMapEventConfigurationDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public bool Exists { get; init; }

    public string RelativePath { get; init; } = string.Empty;

    public string EncodingName { get; init; } = string.Empty;

    public string Sha256 { get; init; } = string.Empty;

    public int TotalLineCount { get; init; }

    public int EntryCount { get; init; }

    public int UniqueEventTextCount { get; init; }

    public int DuplicateTextCount { get; init; }

    public int CommentLineCount { get; init; }

    public IReadOnlyList<AdminEnvirMapEventEntryDto> Entries { get; init; } = Array.Empty<AdminEnvirMapEventEntryDto>();

    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
}

public sealed record AdminEnvirMapEventEntryDto
{
    public int LineNumber { get; init; }

    public string EventText { get; init; } = string.Empty;

    public bool IsDuplicate { get; init; }

    public string RawLine { get; init; } = string.Empty;
}

public sealed record AdminEnvirGuildRankNameFilterConfigurationDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public bool Exists { get; init; }

    public string RelativePath { get; init; } = string.Empty;

    public string EncodingName { get; init; } = string.Empty;

    public string Sha256 { get; init; } = string.Empty;

    public int TotalLineCount { get; init; }

    public int EntryCount { get; init; }

    public int UniqueNameCount { get; init; }

    public int DuplicateNameCount { get; init; }

    public int CommentLineCount { get; init; }

    public IReadOnlyList<AdminEnvirGuildRankNameFilterEntryDto> Entries { get; init; } = Array.Empty<AdminEnvirGuildRankNameFilterEntryDto>();

    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
}

public sealed record AdminEnvirGuildRankNameFilterEntryDto
{
    public int LineNumber { get; init; }

    public string Name { get; init; } = string.Empty;

    public bool IsDuplicate { get; init; }

    public string RawLine { get; init; } = string.Empty;
}

public sealed record AdminEnvirMonsterAbilityConfigurationDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public bool HasAnyFile { get; init; }

    public int AttackTriggerCount { get; init; }

    public int SpecialAbilityCount { get; init; }

    public int UniqueMonsterNameCount { get; init; }

    public int CommentLineCount { get; init; }

    public int UnparsedLineCount { get; init; }

    public IReadOnlyList<AdminEnvirMonsterAbilitySourceFileDto> SourceFiles { get; init; } = Array.Empty<AdminEnvirMonsterAbilitySourceFileDto>();

    public IReadOnlyList<AdminEnvirMonsterAttackTriggerEntryDto> AttackTriggers { get; init; } = Array.Empty<AdminEnvirMonsterAttackTriggerEntryDto>();

    public IReadOnlyList<AdminEnvirMonsterSpecialAbilityEntryDto> SpecialAbilities { get; init; } = Array.Empty<AdminEnvirMonsterSpecialAbilityEntryDto>();

    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
}

public sealed record AdminEnvirMonsterAbilitySourceFileDto
{
    public string RelativePath { get; init; } = string.Empty;

    public bool Exists { get; init; }

    public string EncodingName { get; init; } = string.Empty;

    public string Sha256 { get; init; } = string.Empty;

    public int TotalLineCount { get; init; }

    public int ParsedCount { get; init; }

    public int CommentLineCount { get; init; }

    public int UnparsedLineCount { get; init; }
}

public sealed record AdminEnvirMonsterAttackTriggerEntryDto
{
    public int LineNumber { get; init; }

    public string MonsterName { get; init; } = string.Empty;

    public bool IsDuplicate { get; init; }

    public string RawLine { get; init; } = string.Empty;
}

public sealed record AdminEnvirMonsterSpecialAbilityEntryDto
{
    public int LineNumber { get; init; }

    public string MonsterName { get; init; } = string.Empty;

    public int IgnoreDefenseRate { get; init; }

    public int ExtraDamage { get; init; }

    public int DamageReflectRate { get; init; }

    public int PhysicalDamageReduceRate { get; init; }

    public int MagicDamageReduceRate { get; init; }

    public int Paralysis { get; init; }

    public int AntiParalysis { get; init; }

    public int AntiAllPoison { get; init; }

    public int BreakRevival { get; init; }

    public int BreakMagicShield { get; init; }

    public IReadOnlyList<string> ExtraValues { get; init; } = Array.Empty<string>();

    public string RawLine { get; init; } = string.Empty;
}

public sealed record AdminEnvirNpcConfigurationDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public bool HasAnyFile { get; init; }

    public int TotalNpcCount { get; init; }

    public int FixedNpcCount { get; init; }

    public int MerchantNpcCount { get; init; }

    public int MapCount { get; init; }

    public int ScriptBindingCount { get; init; }

    public int ScriptLinkMatchedCount { get; init; }

    public int ScriptLinkReviewCount { get; init; }

    public int ScriptLinkMissingCount { get; init; }

    public int ScriptLinkUnresolvedCount { get; init; }

    public int FieldModelCoveredCount { get; init; }

    public int ExtraFieldNpcCount { get; init; }

    public int CommentLineCount { get; init; }

    public int UnparsedLineCount { get; init; }

    public IReadOnlyList<AdminEnvirNpcSourceFileDto> SourceFiles { get; init; } = Array.Empty<AdminEnvirNpcSourceFileDto>();

    public IReadOnlyList<AdminEnvirNpcEntryDto> Npcs { get; init; } = Array.Empty<AdminEnvirNpcEntryDto>();

    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
}

public sealed record AdminEnvirNpcSourceFileDto
{
    public string RelativePath { get; init; } = string.Empty;

    public bool Exists { get; init; }

    public string EncodingName { get; init; } = string.Empty;

    public string Sha256 { get; init; } = string.Empty;

    public int ParsedCount { get; init; }

    public int UnparsedLineCount { get; init; }

    public int CommentLineCount { get; init; }
}

public sealed record AdminEnvirNpcEntryDto
{
    public string SourceKind { get; init; } = string.Empty;

    public string SourceFile { get; init; } = string.Empty;

    public int LineNumber { get; init; }

    public string GroupName { get; init; } = string.Empty;

    public string NpcName { get; init; } = string.Empty;

    public string MapCode { get; init; } = string.Empty;

    public int X { get; init; }

    public int Y { get; init; }

    public string ScriptName { get; init; } = string.Empty;

    public string ScriptLookupKey { get; init; } = string.Empty;

    public string ScriptLinkStatus { get; init; } = string.Empty;

    public string ScriptLinkSourceFile { get; init; } = string.Empty;

    public int ScriptLinkLineNumber { get; init; }

    public string ScriptLinkEvidence { get; init; } = string.Empty;

    public string FieldModelKind { get; init; } = string.Empty;

    public int StructuredFieldCount { get; init; }

    public int ExtraFieldCount { get; init; }

    public string Direction { get; init; } = string.Empty;

    public string Image { get; init; } = string.Empty;

    public string Range { get; init; } = string.Empty;

    public IReadOnlyList<string> ExtraValues { get; init; } = Array.Empty<string>();

    public string RawLine { get; init; } = string.Empty;
}

public sealed record AdminEnvirMonsterConfigurationDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public bool HasAnyFile { get; init; }

    public int TotalSpawnCount { get; init; }

    public int MapCount { get; init; }

    public int MonsterNameCount { get; init; }

    public int TotalConfiguredCount { get; init; }

    public int MissionSpawnCount { get; init; }

    public int ZeroRangeCount { get; init; }

    public int FastRespawnCount { get; init; }

    public int MapBoundaryOkCount { get; init; }

    public int MapBoundaryMissingMapCount { get; init; }

    public int MapBoundaryOutOfBoundsCount { get; init; }

    public int MapBoundaryUnknownSizeCount { get; init; }

    public int CommentLineCount { get; init; }

    public int LoadGenReferenceCount { get; init; }

    public int UnparsedLineCount { get; init; }

    public IReadOnlyList<AdminEnvirMonsterSourceFileDto> SourceFiles { get; init; } = Array.Empty<AdminEnvirMonsterSourceFileDto>();

    public IReadOnlyList<AdminEnvirMonsterMapBoundaryDto> MapBoundaries { get; init; } = Array.Empty<AdminEnvirMonsterMapBoundaryDto>();

    public IReadOnlyList<AdminEnvirMonsterSpawnDto> Spawns { get; init; } = Array.Empty<AdminEnvirMonsterSpawnDto>();

    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
}

public sealed record AdminEnvirMonsterSourceFileDto
{
    public string RelativePath { get; init; } = string.Empty;

    public bool Exists { get; init; }

    public string EncodingName { get; init; } = string.Empty;

    public string Sha256 { get; init; } = string.Empty;

    public int ParsedCount { get; init; }

    public int LoadGenReferenceCount { get; init; }

    public int UnparsedLineCount { get; init; }

    public int CommentLineCount { get; init; }
}

public sealed record AdminEnvirMonsterMapBoundaryDto
{
    public string MapCode { get; init; } = string.Empty;

    public string TemplateCode { get; init; } = string.Empty;

    public int MapWidth { get; init; }

    public int MapHeight { get; init; }

    public string MapSizeSource { get; init; } = string.Empty;

    public string MapBoundaryStatus { get; init; } = string.Empty;

    public string MapBoundaryDetail { get; init; } = string.Empty;
}

public sealed record AdminEnvirMonsterSpawnDto
{
    public string SourceFile { get; init; } = string.Empty;

    public int LineNumber { get; init; }

    public string MapCode { get; init; } = string.Empty;

    public int X { get; init; }

    public int Y { get; init; }

    public string MonsterName { get; init; } = string.Empty;

    public int Range { get; init; }

    public int Count { get; init; }

    public int RespawnMinutes { get; init; }

    public int MissionGenRate { get; init; }

    public bool MapExists { get; init; }

    public int MapWidth { get; init; }

    public int MapHeight { get; init; }

    public string MapSizeSource { get; init; } = string.Empty;

    public string MapBoundaryStatus { get; init; } = string.Empty;

    public string MapBoundaryDetail { get; init; } = string.Empty;

    public IReadOnlyList<string> ExtraValues { get; init; } = Array.Empty<string>();

    public string RawLine { get; init; } = string.Empty;
}

public sealed record AdminEnvirDropConfigurationDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public bool HasDropsDirectory { get; init; }

    public string DropsDirectory { get; init; } = string.Empty;

    public int SourceFileCount { get; init; }

    public int TableCount { get; init; }

    public int DistinctTableKeyCount { get; init; }

    public int EntryCount { get; init; }

    public int ItemEntryCount { get; init; }

    public int GoldEntryCount { get; init; }

    public int GroupEntryCount { get; init; }

    public int QuestRequiredEntryCount { get; init; }

    public int UniqueItemCount { get; init; }

    public int ItemConfigSourceCount { get; init; }

    public int ExistingItemConfigSourceCount { get; init; }

    public int SyntaxErrorCount { get; init; }

    public int UnparsedEntryCount { get; init; }

    public IReadOnlyList<AdminEnvirDropSourceFileDto> SourceFiles { get; init; } = Array.Empty<AdminEnvirDropSourceFileDto>();

    public IReadOnlyList<AdminEnvirDropTableDto> Tables { get; init; } = Array.Empty<AdminEnvirDropTableDto>();

    public IReadOnlyList<AdminEnvirDropEntryDto> Entries { get; init; } = Array.Empty<AdminEnvirDropEntryDto>();

    public IReadOnlyList<AdminEnvirItemConfigSourceDto> ItemConfigSources { get; init; } = Array.Empty<AdminEnvirItemConfigSourceDto>();

    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
}

public sealed record AdminEnvirDropSourceFileDto
{
    public string RelativePath { get; init; } = string.Empty;

    public bool Exists { get; init; }

    public string EncodingName { get; init; } = string.Empty;

    public string Sha256 { get; init; } = string.Empty;

    public long SizeBytes { get; init; }

    public int TableCount { get; init; }

    public int EntryCount { get; init; }

    public int ItemEntryCount { get; init; }

    public int GoldEntryCount { get; init; }

    public int GroupEntryCount { get; init; }

    public int SyntaxErrorCount { get; init; }

    public int UnparsedEntryCount { get; init; }
}

public sealed record AdminEnvirDropTableDto
{
    public string TableKey { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;

    public string SourceFile { get; init; } = string.Empty;

    public int LineNumber { get; init; }

    public int EntryCount { get; init; }

    public int ItemEntryCount { get; init; }

    public int GoldEntryCount { get; init; }

    public int GroupEntryCount { get; init; }
}

public sealed record AdminEnvirDropEntryDto
{
    public string TableKey { get; init; } = string.Empty;

    public string TableName { get; init; } = string.Empty;

    public string SourceFile { get; init; } = string.Empty;

    public int LineNumber { get; init; }

    public string EntryKind { get; init; } = string.Empty;

    public int SelPoint { get; init; }

    public int Chance { get; init; }

    public string ItemName { get; init; } = string.Empty;

    public int Count { get; init; }

    public long Gold { get; init; }

    public bool QuestRequired { get; init; }

    public string RawExpression { get; init; } = string.Empty;
}

public sealed record AdminEnvirItemConfigSourceDto
{
    public string RelativePath { get; init; } = string.Empty;

    public bool Exists { get; init; }

    public string EncodingName { get; init; } = string.Empty;

    public string Sha256 { get; init; } = string.Empty;

    public long SizeBytes { get; init; }

    public int TotalLineCount { get; init; }

    public int DataLineCount { get; init; }

    public int CommentLineCount { get; init; }
}

public sealed record AdminEnvirActivityConfigurationDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public bool HasAnySource { get; init; }

    public int SourceFileCount { get; init; }

    public int EntryCount { get; init; }

    public int EventDefinitionCount { get; init; }

    public int EventHandlerCount { get; init; }

    public int MapQuestEntryCount { get; init; }

    public int QuestDefinitionCount { get; init; }

    public int QuestTaskCount { get; init; }

    public int TimerHookCount { get; init; }

    public int QuestHookCount { get; init; }

    public int NpcPageCount { get; init; }

    public int StandardFuncHookCount { get; init; }

    public int NoticeEntryCount { get; init; }

    public int GameplaySourceCount { get; init; }

    public int ExistingGameplaySourceCount { get; init; }

    public int SyntaxErrorCount { get; init; }

    public int UnparsedEntryCount { get; init; }

    public IReadOnlyList<AdminEnvirActivitySourceFileDto> SourceFiles { get; init; } = Array.Empty<AdminEnvirActivitySourceFileDto>();

    public IReadOnlyList<AdminEnvirActivityEntryDto> Entries { get; init; } = Array.Empty<AdminEnvirActivityEntryDto>();

    public IReadOnlyList<AdminEnvirActivityGameplaySourceDto> GameplaySources { get; init; } = Array.Empty<AdminEnvirActivityGameplaySourceDto>();

    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
}

public sealed record AdminEnvirActivitySourceFileDto
{
    public string RelativePath { get; init; } = string.Empty;

    public string Category { get; init; } = string.Empty;

    public string EncodingName { get; init; } = string.Empty;

    public string Sha256 { get; init; } = string.Empty;

    public long SizeBytes { get; init; }

    public int EntryCount { get; init; }

    public int SyntaxErrorCount { get; init; }

    public int UnparsedEntryCount { get; init; }
}

public sealed record AdminEnvirActivityEntryDto
{
    public string EntryKind { get; init; } = string.Empty;

    public string Category { get; init; } = string.Empty;

    public string SourceFile { get; init; } = string.Empty;

    public int LineNumber { get; init; }

    public string Key { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string Label { get; init; } = string.Empty;

    public string MapName { get; init; } = string.Empty;

    public int Flag { get; init; }

    public int Value { get; init; }

    public string MonsterName { get; init; } = string.Empty;

    public string ItemName { get; init; } = string.Empty;

    public string QuestScriptName { get; init; } = string.Empty;

    public int? TimerIndex { get; init; }

    public string HookRegistrationKey { get; init; } = string.Empty;

    public string HookName { get; init; } = string.Empty;

    public string Message { get; init; } = string.Empty;

    public IReadOnlyList<string> Lines { get; init; } = Array.Empty<string>();

    public string Summary { get; init; } = string.Empty;

    public string RawExpression { get; init; } = string.Empty;
}

public sealed record AdminEnvirActivityGameplaySourceDto
{
    public string RelativePath { get; init; } = string.Empty;

    public string SourceKind { get; init; } = string.Empty;

    public bool Exists { get; init; }

    public string EncodingName { get; init; } = string.Empty;

    public string Sha256 { get; init; } = string.Empty;

    public long SizeBytes { get; init; }

    public int FileCount { get; init; }

    public int TotalLineCount { get; init; }

    public int DataLineCount { get; init; }

    public int CommentLineCount { get; init; }
}
