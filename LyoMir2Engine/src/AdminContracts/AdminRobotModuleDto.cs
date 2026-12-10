namespace AdminContracts;

public sealed record AdminRobotModuleFileDto
{
    public string Category { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;

    public string RelativePath { get; init; } = string.Empty;

    public string FullPath { get; init; } = string.Empty;

    public string SourceKind { get; init; } = string.Empty;

    public bool Exists { get; init; }

    public long SizeBytes { get; init; }

    public DateTimeOffset? LastModifiedUtc { get; init; }

    public string Notes { get; init; } = string.Empty;
}

public sealed record AdminRobotModuleOverviewDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public int ManagedConfigCount { get; init; }

    public int ExistingConfigCount { get; init; }

    public int RobotIniFileCount { get; init; }

    public int ScriptFileCount { get; init; }

    public AdminRobotRuntimeLogPanelDto RuntimeLogPanel { get; init; } = new();

    public AdminRobotControlLogPanelDto ControlLogPanel { get; init; } = new();

    public AdminRobotSaveAlertPanelDto SaveAlertPanel { get; init; } = new();

    public AdminRobotUnifiedEventPanelDto UnifiedEventPanel { get; init; } = new();

    public AdminRobotConfigCenterDto ConfigCenter { get; init; } = new();

    public IReadOnlyList<AdminRobotModuleFileDto> ManagedConfigFiles { get; init; } = Array.Empty<AdminRobotModuleFileDto>();

    public IReadOnlyList<AdminRobotModuleFileDto> RobotIniFiles { get; init; } = Array.Empty<AdminRobotModuleFileDto>();

    public IReadOnlyList<AdminRobotModuleFileDto> ScriptFiles { get; init; } = Array.Empty<AdminRobotModuleFileDto>();
}

public sealed record AdminRobotConfigCenterDto
{
    public int AccountPoolCount { get; init; }

    public int NamePoolCount { get; init; }

    public int ScriptBindingCount { get; init; }

    public int NoAttackRuleCount { get; init; }

    public int AutoWearRuleCount { get; init; }

    public int RobotStrategyTemplateCount { get; init; }

    public int StartPointCount { get; init; }

    public int RandomMapCount { get; init; }

    public int GlobalSettingCount { get; init; }

    public IReadOnlyList<string> StrategyHighlights { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();

    public IReadOnlyList<AdminRobotAccountPoolEntryDto> AccountPool { get; init; } = Array.Empty<AdminRobotAccountPoolEntryDto>();

    public IReadOnlyList<AdminRobotScriptBindingDto> ScriptBindings { get; init; } = Array.Empty<AdminRobotScriptBindingDto>();

    public IReadOnlyList<AdminRobotStrategyTemplateDto> StrategyTemplates { get; init; } = Array.Empty<AdminRobotStrategyTemplateDto>();

    public IReadOnlyList<AdminRobotAutoWearRuleDto> AutoWearRules { get; init; } = Array.Empty<AdminRobotAutoWearRuleDto>();

    public IReadOnlyList<AdminRobotNoAttackRuleDto> NoAttackRules { get; init; } = Array.Empty<AdminRobotNoAttackRuleDto>();

    public IReadOnlyList<AdminRobotStartPointDto> StartPoints { get; init; } = Array.Empty<AdminRobotStartPointDto>();

    public IReadOnlyList<AdminRobotMapStrategyDto> MapStrategies { get; init; } = Array.Empty<AdminRobotMapStrategyDto>();

    public IReadOnlyList<AdminRobotGlobalSettingDto> GlobalSettings { get; init; } = Array.Empty<AdminRobotGlobalSettingDto>();

    public AdminRobotMapGroupingSummaryDto MapGroupingSummary { get; init; } = new();

    public AdminRobotMapPoolSummaryDto MapPoolSummary { get; init; } = new();

    public AdminRobotMapLinkageSummaryDto MapLinkageSummary { get; init; } = new();

    public AdminRobotAutoLoginMapHealthDto AutoLoginMapHealth { get; init; } = new();

    public AdminRobotBindingHealthDto BindingHealth { get; init; } = new();

    public AdminRobotBehaviorRuleHealthDto BehaviorRuleHealth { get; init; } = new();

    public AdminRobotRiskOverviewDto RiskOverview { get; init; } = new();

    public AdminRobotLogAlertSummaryDto LogAlertSummary { get; init; } = new();
}

public sealed record AdminRobotAccountPoolEntryDto
{
    public string CharacterName { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;
}

public sealed record AdminRobotScriptBindingDto
{
    public string CharacterName { get; init; } = string.Empty;

    public string ScriptFile { get; init; } = string.Empty;

    public bool InAutoLoginPool { get; init; }
}

public sealed record AdminRobotStrategyTemplateDto
{
    public string FileName { get; init; } = string.Empty;

    public string RelativePath { get; init; } = string.Empty;

    public string Job { get; init; } = string.Empty;

    public string Gender { get; init; } = string.Empty;

    public int Level { get; init; }

    public bool ProtectMode { get; init; }

    public string AttackMode { get; init; } = string.Empty;

    public int SkillCount { get; init; }

    public int InitItemCount { get; init; }

    public int DefaultEquipmentCount { get; init; }

    public IReadOnlyList<string> UseSkills { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> InitItems { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> DefaultEquipments { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> Diagnostics { get; init; } = Array.Empty<string>();
}

public sealed record AdminRobotAutoWearRuleDto
{
    public string Job { get; init; } = string.Empty;

    public string ItemName { get; init; } = string.Empty;

    public int Weight { get; init; }
}

public sealed record AdminRobotNoAttackRuleDto
{
    public string TargetName { get; init; } = string.Empty;

    public bool Enabled { get; init; }
}

public sealed record AdminRobotStartPointDto
{
    public string MapName { get; init; } = string.Empty;

    public int X { get; init; }

    public int Y { get; init; }

    public int Range { get; init; }

    public int Type { get; init; }

    public bool NotAllowSay { get; init; }
}

public sealed record AdminRobotMapStrategyDto
{
    public string Category { get; init; } = string.Empty;

    public string MapName { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;

    public string Coordinates { get; init; } = string.Empty;

    public string Source { get; init; } = string.Empty;
}

public sealed record AdminRobotGlobalSettingDto
{
    public string Key { get; init; } = string.Empty;

    public string DefaultValue { get; init; } = string.Empty;

    public string Category { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public string Source { get; init; } = string.Empty;

    public bool IsMapSetting { get; init; }

    public IReadOnlyList<string> MapCandidates { get; init; } = Array.Empty<string>();

    public string InputKind { get; init; } = string.Empty;
}

public sealed record AdminRobotMapGroupingSummaryDto
{
    public string AssignedMapKey { get; init; } = string.Empty;

    public string AssignedMapDefaultValue { get; init; } = string.Empty;

    public bool HasHomeToggle { get; init; }

    public bool HasOutToggle { get; init; }

    public string HomeToggleDefaultValue { get; init; } = string.Empty;

    public string OutToggleDefaultValue { get; init; } = string.Empty;

    public string HangoutCountDefaultValue { get; init; } = string.Empty;

    public IReadOnlyList<string> HomeMaps { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> OutMaps { get; init; } = Array.Empty<string>();
}

public sealed record AdminRobotMapPoolSummaryDto
{
    public IReadOnlyList<string> CandidateMaps { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> StartPointMaps { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> HomeMaps { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> OutMaps { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> AssignedMaps { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> UncoveredCandidateMaps { get; init; } = Array.Empty<string>();

    public IReadOnlyList<AdminRobotMapCoverageEntryDto> CoverageEntries { get; init; } = Array.Empty<AdminRobotMapCoverageEntryDto>();
}

public sealed record AdminRobotMapCoverageEntryDto
{
    public string MapName { get; init; } = string.Empty;

    public bool InStartPoints { get; init; }

    public bool InHomeMaps { get; init; }

    public bool InOutMaps { get; init; }

    public bool InAssignedMaps { get; init; }

    public bool IsUncovered { get; init; }
}

public sealed record AdminRobotMapLinkageSummaryDto
{
    public bool HasSpecifiedMapSetting { get; init; }

    public bool HasTimerMapDispatch { get; init; }

    public bool HasHomeToggleSetting { get; init; }

    public bool HasHomeTimerDispatch { get; init; }

    public bool HasOutToggleSetting { get; init; }

    public bool HasOutTimerDispatch { get; init; }

    public bool HasNpcSpecifiedMapEntry { get; init; }

    public bool HasNpcHomeEntry { get; init; }

    public bool HasNpcOutEntry { get; init; }

    public IReadOnlyList<string> Diagnostics { get; init; } = Array.Empty<string>();
}

public sealed record AdminRobotAutoLoginMapHealthDto
{
    public int AccountCount { get; init; }

    public int StartPointCount { get; init; }

    public int ValidStartPointMapCount { get; init; }

    public int MissingStartPointMapCount { get; init; }

    public int OutOfBoundsStartPointCount { get; init; }

    public IReadOnlyList<string> Diagnostics { get; init; } = Array.Empty<string>();

    public IReadOnlyList<AdminRobotStartPointHealthDto> StartPointHealthEntries { get; init; } = Array.Empty<AdminRobotStartPointHealthDto>();
}

public sealed record AdminRobotStartPointHealthDto
{
    public string MapName { get; init; } = string.Empty;

    public int X { get; init; }

    public int Y { get; init; }

    public int Range { get; init; }

    public bool MapExists { get; init; }

    public bool CoordinatesInBounds { get; init; }

    public string Status { get; init; } = string.Empty;
}

public sealed record AdminRobotBindingHealthDto
{
    public int AccountPoolCount { get; init; }

    public int ScriptBindingCount { get; init; }

    public int BoundAccountCount { get; init; }

    public int UnboundAccountCount { get; init; }

    public int MissingTemplateBindingCount { get; init; }

    public IReadOnlyList<string> Diagnostics { get; init; } = Array.Empty<string>();

    public IReadOnlyList<AdminRobotBindingHealthEntryDto> Entries { get; init; } = Array.Empty<AdminRobotBindingHealthEntryDto>();
}

public sealed record AdminRobotBindingHealthEntryDto
{
    public string CharacterName { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;

    public string ScriptFile { get; init; } = string.Empty;

    public bool HasScriptBinding { get; init; }

    public bool InAutoLoginPool { get; init; }

    public bool HasResolvedRobotTemplate { get; init; }

    public string Status { get; init; } = string.Empty;
}

public sealed record AdminRobotBehaviorRuleHealthDto
{
    public int NoAttackRuleCount { get; init; }

    public int NoAttackMatchedAccountCount { get; init; }

    public int AutoWearRuleCount { get; init; }

    public int AutoWearCoveredJobCount { get; init; }

    public IReadOnlyList<string> Diagnostics { get; init; } = Array.Empty<string>();

    public IReadOnlyList<AdminRobotNoAttackRuleHealthEntryDto> NoAttackEntries { get; init; } = Array.Empty<AdminRobotNoAttackRuleHealthEntryDto>();

    public IReadOnlyList<AdminRobotAutoWearRuleHealthEntryDto> AutoWearEntries { get; init; } = Array.Empty<AdminRobotAutoWearRuleHealthEntryDto>();
}

public sealed record AdminRobotRiskOverviewDto
{
    public int HighRiskCount { get; init; }

    public int MediumRiskCount { get; init; }

    public IReadOnlyList<string> HighRiskItems { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> MediumRiskItems { get; init; } = Array.Empty<string>();
}

public sealed record AdminRobotLogAlertSummaryDto
{
    public bool HasRuntimeControlEntry { get; init; }

    public bool HasRobotDetailView { get; init; }

    public bool HasReloadConfigEntry { get; init; }

    public bool HasStateSnapshotEntry { get; init; }

    public bool HasStateRestoreEntry { get; init; }

    public bool HasBehaviorLogPage { get; init; }

    public bool HasDeathReviveLogPage { get; init; }

    public bool HasRecycleLogPage { get; init; }

    public bool HasSaveFailureAlertPage { get; init; }

    public IReadOnlyList<string> Diagnostics { get; init; } = Array.Empty<string>();
}

public sealed record AdminRobotRuntimeLogPanelDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public int ActiveRobotCount { get; init; }

    public int QueuedRobotCount { get; init; }

    public int ConfigLoadFailedCount { get; init; }

    public int AutoRevivePendingCount { get; init; }

    public int RuntimeStateRestoredCount { get; init; }

    public int RecentSnapshotCount { get; init; }

    public IReadOnlyList<string> Diagnostics { get; init; } = Array.Empty<string>();

    public IReadOnlyList<AdminRobotRuntimeLogEntryDto> ConfigLoadFailures { get; init; } = Array.Empty<AdminRobotRuntimeLogEntryDto>();

    public IReadOnlyList<AdminRobotRuntimeLogEntryDto> AutoReviveEntries { get; init; } = Array.Empty<AdminRobotRuntimeLogEntryDto>();

    public IReadOnlyList<AdminRobotRuntimeLogEntryDto> ReviveRecoveryEntries { get; init; } = Array.Empty<AdminRobotRuntimeLogEntryDto>();

    public IReadOnlyList<AdminRobotRuntimeLogEntryDto> BehaviorEntries { get; init; } = Array.Empty<AdminRobotRuntimeLogEntryDto>();

    public IReadOnlyList<AdminRobotRuntimeAiStatusSummaryDto> AiStatusSummaries { get; init; } = Array.Empty<AdminRobotRuntimeAiStatusSummaryDto>();

    public IReadOnlyList<AdminRobotRuntimeTargetSummaryDto> TargetSummaries { get; init; } = Array.Empty<AdminRobotRuntimeTargetSummaryDto>();

    public IReadOnlyList<AdminRobotRuntimeActiveRobotEntryDto> ActiveRobotEntries { get; init; } = Array.Empty<AdminRobotRuntimeActiveRobotEntryDto>();

    public IReadOnlyList<AdminRobotRuntimeSnapshotEntryDto> RecentSnapshots { get; init; } = Array.Empty<AdminRobotRuntimeSnapshotEntryDto>();
}

public sealed record AdminRobotRuntimeLogEntryDto
{
    public string CharacterName { get; init; } = string.Empty;

    public string Account { get; init; } = string.Empty;

    public string MapName { get; init; } = string.Empty;

    public string Category { get; init; } = string.Empty;

    public string Summary { get; init; } = string.Empty;

    public string Detail { get; init; } = string.Empty;
}

public sealed record AdminRobotLogArchiveDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public int TotalHistoryCount { get; init; }

    public IReadOnlyList<AdminRobotLogArchiveEntryDto> Items { get; init; } = Array.Empty<AdminRobotLogArchiveEntryDto>();
}

public sealed record AdminRobotLogArchiveCaptureResultDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public int SubmittedCount { get; init; }

    public int AddedCount { get; init; }

    public int SkippedDuplicateCount { get; init; }
}

public sealed record AdminRobotLogArchiveEntryDto
{
    public DateTimeOffset ArchivedAtUtc { get; init; }

    public DateTimeOffset ObservedAtUtc { get; init; }

    public string Signature { get; init; } = string.Empty;

    public string TypeName { get; init; } = string.Empty;

    public string Stage { get; init; } = string.Empty;

    public string Category { get; init; } = string.Empty;

    public string Source { get; init; } = string.Empty;

    public string Target { get; init; } = string.Empty;

    public string Severity { get; init; } = string.Empty;

    public string Summary { get; init; } = string.Empty;

    public string Detail { get; init; } = string.Empty;

    public string SourceKind { get; init; } = string.Empty;
}

public sealed record AdminRobotRuntimeAiStatusSummaryDto
{
    public string Status { get; init; } = string.Empty;

    public int RobotCount { get; init; }

    public int WarningCount { get; init; }

    public string SampleCharacterName { get; init; } = string.Empty;

    public string SampleMapName { get; init; } = string.Empty;

    public string SampleDetail { get; init; } = string.Empty;
}

public sealed record AdminRobotRuntimeTargetSummaryDto
{
    public string Target { get; init; } = string.Empty;

    public int RobotCount { get; init; }

    public int ProtectOfftrackCount { get; init; }

    public int AutoRevivePendingCount { get; init; }

    public int RestoredCount { get; init; }

    public string SampleCharacterName { get; init; } = string.Empty;

    public string SampleDetail { get; init; } = string.Empty;
}

public sealed record AdminRobotRuntimeActiveRobotEntryDto
{
    public string CharacterName { get; init; } = string.Empty;

    public string Account { get; init; } = string.Empty;

    public string MapName { get; init; } = string.Empty;

    public int X { get; init; }

    public int Y { get; init; }

    public string AiStatus { get; init; } = string.Empty;

    public string CurrentTarget { get; init; } = string.Empty;

    public string LastBehavior { get; init; } = string.Empty;

    public string ConfigFileName { get; init; } = string.Empty;

    public string AiConfigFileName { get; init; } = string.Empty;

    public string RuntimeFlags { get; init; } = string.Empty;
}

public sealed record AdminRobotRuntimeSnapshotEntryDto
{
    public DateTimeOffset CreatedAtUtc { get; init; }

    public string Action { get; init; } = string.Empty;

    public string Target { get; init; } = string.Empty;

    public string Actor { get; init; } = string.Empty;

    public string SnapshotId { get; init; } = string.Empty;
}

public sealed record AdminRobotRuntimeStateSnapshotDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public string StateFilePath { get; init; } = string.Empty;

    public bool Exists { get; init; }

    public int Version { get; init; }

    public DateTimeOffset? CreatedAtUtc { get; init; }

    public int EntryCount { get; init; }

    public int ActiveSourceCount { get; init; }

    public int QueuedSourceCount { get; init; }

    public IReadOnlyList<string> Diagnostics { get; init; } = Array.Empty<string>();

    public IReadOnlyList<AdminRobotRuntimeStateEntryDto> Entries { get; init; } = Array.Empty<AdminRobotRuntimeStateEntryDto>();
}

public sealed record AdminRobotRuntimeStateEntryDto
{
    public string Source { get; init; } = string.Empty;

    public string CharacterName { get; init; } = string.Empty;

    public string Account { get; init; } = string.Empty;

    public int SessionId { get; init; }

    public string MapName { get; init; } = string.Empty;

    public int X { get; init; }

    public int Y { get; init; }

    public int Direction { get; init; }

    public string ConfigFileName { get; init; } = string.Empty;

    public string HeroConfigFileName { get; init; } = string.Empty;

    public string FilePath { get; init; } = string.Empty;

    public string ConfigListFileName { get; init; } = string.Empty;

    public string HeroConfigListFileName { get; init; } = string.Empty;

    public bool HasRuntimeState { get; init; }

    public string HomeMap { get; init; } = string.Empty;

    public int HomeX { get; init; }

    public int HomeY { get; init; }

    public bool ProtectStatus { get; init; }

    public string ManagedMapName { get; init; } = string.Empty;

    public int ProtectTargetX { get; init; }

    public int ProtectTargetY { get; init; }

    public bool ProtectOK { get; init; }

    public int GotoProtectXYCount { get; init; }

    public bool AIStarted { get; init; }

    public bool Death { get; init; }

    public bool AutoRevivePending { get; init; }

    public int AutoReviveCount { get; init; }
}

public sealed record AdminRobotControlLogPanelDto
{
    public int TotalCount { get; init; }

    public int GhostRelatedCount { get; init; }

    public IReadOnlyList<string> Diagnostics { get; init; } = Array.Empty<string>();

    public IReadOnlyList<AdminRobotControlLogEntryDto> Entries { get; init; } = Array.Empty<AdminRobotControlLogEntryDto>();

    public IReadOnlyList<AdminRobotControlLogEntryDto> GhostEntries { get; init; } = Array.Empty<AdminRobotControlLogEntryDto>();
}

public sealed record AdminRobotControlLogEntryDto
{
    public DateTimeOffset OccurredAtUtc { get; init; }

    public string Action { get; init; } = string.Empty;

    public string Target { get; init; } = string.Empty;

    public string Actor { get; init; } = string.Empty;

    public string Result { get; init; } = string.Empty;

    public string Detail { get; init; } = string.Empty;
}

public sealed record AdminRobotSaveAlertPanelDto
{
    public int AlertCount { get; init; }

    public IReadOnlyList<string> Diagnostics { get; init; } = Array.Empty<string>();

    public IReadOnlyList<AdminRobotSaveAlertEntryDto> Entries { get; init; } = Array.Empty<AdminRobotSaveAlertEntryDto>();
}

public sealed record AdminRobotSaveAlertEntryDto
{
    public DateTimeOffset OccurredAtUtc { get; init; }

    public string Source { get; init; } = string.Empty;

    public string Target { get; init; } = string.Empty;

    public string Severity { get; init; } = string.Empty;

    public string Summary { get; init; } = string.Empty;

    public string Detail { get; init; } = string.Empty;
}

public sealed record AdminRobotLatestSaveErrorDto
{
    public DateTimeOffset OccurredAtUtc { get; init; }

    public string Source { get; init; } = string.Empty;

    public string Target { get; init; } = string.Empty;

    public string Summary { get; init; } = string.Empty;

    public string Detail { get; init; } = string.Empty;
}

public sealed record AdminRobotUnifiedEventPanelDto
{
    public int TotalCount { get; init; }

    public int DistinctCategoryCount { get; init; }

    public int DistinctSourceCount { get; init; }

    public int DistinctTargetCount { get; init; }

    public IReadOnlyList<string> Categories { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> Sources { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> Targets { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> Diagnostics { get; init; } = Array.Empty<string>();

    public IReadOnlyList<AdminRobotUnifiedEventActorSummaryDto> ActorSummaries { get; init; } = Array.Empty<AdminRobotUnifiedEventActorSummaryDto>();

    public IReadOnlyList<AdminRobotUnifiedEventTargetSummaryDto> TargetSummaries { get; init; } = Array.Empty<AdminRobotUnifiedEventTargetSummaryDto>();

    public IReadOnlyList<AdminRobotUnifiedEventStageSummaryDto> StageSummaries { get; init; } = Array.Empty<AdminRobotUnifiedEventStageSummaryDto>();

    public IReadOnlyList<AdminRobotUnifiedEventEntryDto> Entries { get; init; } = Array.Empty<AdminRobotUnifiedEventEntryDto>();
}

public sealed record AdminRobotUnifiedEventActorSummaryDto
{
    public string Source { get; init; } = string.Empty;

    public int EventCount { get; init; }

    public int WarningCount { get; init; }

    public int ErrorCount { get; init; }

    public string RecentCategory { get; init; } = string.Empty;

    public string RecentTarget { get; init; } = string.Empty;

    public string RecentSummary { get; init; } = string.Empty;

    public DateTimeOffset LastOccurredAtUtc { get; init; }
}

public sealed record AdminRobotUnifiedEventTargetSummaryDto
{
    public string Target { get; init; } = string.Empty;

    public int EventCount { get; init; }

    public int WarningCount { get; init; }

    public int ErrorCount { get; init; }

    public int DistinctSourceCount { get; init; }

    public string RecentCategory { get; init; } = string.Empty;

    public string RecentSource { get; init; } = string.Empty;

    public string RecentSummary { get; init; } = string.Empty;

    public DateTimeOffset LastOccurredAtUtc { get; init; }
}

public sealed record AdminRobotUnifiedEventStageSummaryDto
{
    public string Stage { get; init; } = string.Empty;

    public int EventCount { get; init; }

    public int WarningCount { get; init; }

    public int ErrorCount { get; init; }

    public int DistinctSourceCount { get; init; }

    public int DistinctTargetCount { get; init; }

    public string RecentCategory { get; init; } = string.Empty;

    public string RecentSource { get; init; } = string.Empty;

    public string RecentTarget { get; init; } = string.Empty;

    public DateTimeOffset LastOccurredAtUtc { get; init; }
}

public sealed record AdminRobotUnifiedEventEntryDto
{
    public DateTimeOffset OccurredAtUtc { get; init; }

    public string Stage { get; init; } = string.Empty;

    public string Category { get; init; } = string.Empty;

    public string Source { get; init; } = string.Empty;

    public string Target { get; init; } = string.Empty;

    public string Severity { get; init; } = string.Empty;

    public string Summary { get; init; } = string.Empty;

    public string Detail { get; init; } = string.Empty;
}

public sealed record AdminRobotNoAttackRuleHealthEntryDto
{
    public string TargetName { get; init; } = string.Empty;

    public bool Enabled { get; init; }

    public bool MatchesAccountPool { get; init; }

    public string Status { get; init; } = string.Empty;
}

public sealed record AdminRobotAutoWearRuleHealthEntryDto
{
    public string Job { get; init; } = string.Empty;

    public string ItemName { get; init; } = string.Empty;

    public int Weight { get; init; }

    public bool CoversKnownJob { get; init; }

    public string Status { get; init; } = string.Empty;
}

public sealed record AdminTextFilePreviewDto
{
    public string DisplayName { get; init; } = string.Empty;

    public string FullPath { get; init; } = string.Empty;

    public bool Exists { get; init; }

    public string EncodingName { get; init; } = string.Empty;

    public int TotalLines { get; init; }

    public bool Truncated { get; init; }

    public string ContentPreview { get; init; } = string.Empty;
}

public sealed record AdminTextFileDocumentDto
{
    public string DisplayName { get; init; } = string.Empty;

    public string FullPath { get; init; } = string.Empty;

    public bool Exists { get; init; }

    public bool Editable { get; init; }

    public string EncodingName { get; init; } = string.Empty;

    public int TotalLines { get; init; }

    public string Content { get; init; } = string.Empty;
}

public sealed record AdminStructuredTableRowDto
{
    public int LineNumber { get; init; }

    public IReadOnlyList<string> Values { get; init; } = Array.Empty<string>();
}

public sealed record AdminStructuredTableDocumentDto
{
    public string DisplayName { get; init; } = string.Empty;

    public string Kind { get; init; } = string.Empty;

    public bool Available { get; init; }

    public IReadOnlyList<string> Columns { get; init; } = Array.Empty<string>();

    public IReadOnlyList<AdminStructuredTableRowDto> Rows { get; init; } = Array.Empty<AdminStructuredTableRowDto>();

    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
}

public sealed record AdminRobotModuleSaveRequestDto
{
    public string FullPath { get; init; } = string.Empty;

    public string Content { get; init; } = string.Empty;
}

public sealed record AdminRobotStructuredSaveRequestDto
{
    public string FullPath { get; init; } = string.Empty;

    public string Kind { get; init; } = string.Empty;

    public IReadOnlyList<IReadOnlyList<string>> Rows { get; init; } = Array.Empty<IReadOnlyList<string>>();
}

public sealed record AdminRobotModuleSaveResultDto
{
    public string DisplayName { get; init; } = string.Empty;

    public string FullPath { get; init; } = string.Empty;

    public bool CreatedNewFile { get; init; }

    public string? BackupPath { get; init; }

    public int LineCount { get; init; }

    public string DiffSummary { get; init; } = string.Empty;
}

public sealed record AdminRobotDispositionLedgerDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public int TotalHistoryCount { get; init; }

    public int ActiveRecordCount { get; init; }

    public int WaitingCount { get; init; }

    public int InProgressCount { get; init; }

    public int RetryCount { get; init; }

    public int ObservingCount { get; init; }

    public int ClosedCount { get; init; }

    public int OverdueCount { get; init; }

    public IReadOnlyList<AdminRobotDispositionRecordDto> Items { get; init; } = Array.Empty<AdminRobotDispositionRecordDto>();

    public IReadOnlyList<AdminRobotDispositionRecordDto> RecentEvents { get; init; } = Array.Empty<AdminRobotDispositionRecordDto>();
}

public sealed record AdminRobotDispositionRecordDto
{
    public string DispositionId { get; init; } = string.Empty;

    public int Version { get; init; }

    public DateTimeOffset CreatedAtUtc { get; init; }

    public DateTimeOffset UpdatedAtUtc { get; init; }

    public string ObjectKey { get; init; } = string.Empty;

    public string Lane { get; init; } = string.Empty;

    public string Severity { get; init; } = string.Empty;

    public string Status { get; init; } = string.Empty;

    public int Priority { get; init; }

    public string Summary { get; init; } = string.Empty;

    public string SuggestedAction { get; init; } = string.Empty;

    public string Note { get; init; } = string.Empty;

    public string EvidenceSummary { get; init; } = string.Empty;

    public string SourceSignature { get; init; } = string.Empty;

    public DateTimeOffset? SourceOccurredAtUtc { get; init; }

    public DateTimeOffset? FollowUpAtUtc { get; init; }

    public string LastActor { get; init; } = string.Empty;
}

public sealed record AdminRobotDispositionUpdateRequestDto
{
    public string ObjectKey { get; init; } = string.Empty;

    public string Lane { get; init; } = string.Empty;

    public string Severity { get; init; } = string.Empty;

    public string Status { get; init; } = string.Empty;

    public int Priority { get; init; }

    public string Summary { get; init; } = string.Empty;

    public string SuggestedAction { get; init; } = string.Empty;

    public string Note { get; init; } = string.Empty;

    public string EvidenceSummary { get; init; } = string.Empty;

    public string SourceSignature { get; init; } = string.Empty;

    public DateTimeOffset? SourceOccurredAtUtc { get; init; }

    public DateTimeOffset? FollowUpAtUtc { get; init; }
}

public sealed record AdminRobotOperationBatchLedgerDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public int TotalHistoryCount { get; init; }

    public int ActiveRecordCount { get; init; }

    public int ReviewCount { get; init; }

    public int InProgressCount { get; init; }

    public int RetryCount { get; init; }

    public int ClosedCount { get; init; }

    public int OverdueCount { get; init; }

    public IReadOnlyList<AdminRobotOperationBatchRecordDto> Items { get; init; } = Array.Empty<AdminRobotOperationBatchRecordDto>();

    public IReadOnlyList<AdminRobotOperationBatchRecordDto> RecentEvents { get; init; } = Array.Empty<AdminRobotOperationBatchRecordDto>();
}

public sealed record AdminRobotOperationBatchRecordDto
{
    public string BatchId { get; init; } = string.Empty;

    public int Version { get; init; }

    public DateTimeOffset CreatedAtUtc { get; init; }

    public DateTimeOffset UpdatedAtUtc { get; init; }

    public long AuditId { get; init; }

    public DateTimeOffset OccurredAtUtc { get; init; }

    public string ActionName { get; init; } = string.Empty;

    public string Target { get; init; } = string.Empty;

    public string ResultName { get; init; } = string.Empty;

    public string BatchKind { get; init; } = string.Empty;

    public string Status { get; init; } = string.Empty;

    public int Priority { get; init; }

    public int TotalItemCount { get; init; }

    public int SuccessItemCount { get; init; }

    public int WarningItemCount { get; init; }

    public int FailedItemCount { get; init; }

    public string Summary { get; init; } = string.Empty;

    public string Note { get; init; } = string.Empty;

    public string EvidenceSummary { get; init; } = string.Empty;

    public DateTimeOffset? FollowUpAtUtc { get; init; }

    public string LastActor { get; init; } = string.Empty;
}

public sealed record AdminRobotOperationBatchUpdateRequestDto
{
    public long AuditId { get; init; }

    public DateTimeOffset OccurredAtUtc { get; init; }

    public string ActionName { get; init; } = string.Empty;

    public string Target { get; init; } = string.Empty;

    public string ResultName { get; init; } = string.Empty;

    public string BatchKind { get; init; } = string.Empty;

    public string Status { get; init; } = string.Empty;

    public int Priority { get; init; }

    public int TotalItemCount { get; init; }

    public int SuccessItemCount { get; init; }

    public int WarningItemCount { get; init; }

    public int FailedItemCount { get; init; }

    public string Summary { get; init; } = string.Empty;

    public string Note { get; init; } = string.Empty;

    public string EvidenceSummary { get; init; } = string.Empty;

    public DateTimeOffset? FollowUpAtUtc { get; init; }
}

public sealed record AdminRobotOperationRetryQueueDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public AdminRobotOperationRetryControlDto Control { get; init; } = new();

    public int TotalHistoryCount { get; init; }

    public int PendingCount { get; init; }

    public int RunningCount { get; init; }

    public int CompletedCount { get; init; }

    public int FailedCount { get; init; }

    public int CancelledCount { get; init; }

    public int DueCount { get; init; }

    public IReadOnlyList<AdminRobotOperationRetryJobDto> Items { get; init; } = Array.Empty<AdminRobotOperationRetryJobDto>();

    public IReadOnlyList<AdminRobotOperationRetryJobDto> RecentEvents { get; init; } = Array.Empty<AdminRobotOperationRetryJobDto>();
}

public sealed record AdminRobotOperationRetryJobDto
{
    public string JobId { get; init; } = string.Empty;

    public int Version { get; init; }

    public long OriginalAuditId { get; init; }

    public DateTimeOffset CreatedAtUtc { get; init; }

    public DateTimeOffset UpdatedAtUtc { get; init; }

    public DateTimeOffset DueAtUtc { get; init; }

    public DateTimeOffset? StartedAtUtc { get; init; }

    public DateTimeOffset? CompletedAtUtc { get; init; }

    public string Status { get; init; } = string.Empty;

    public string RequestKind { get; init; } = string.Empty;

    public string RequestJson { get; init; } = string.Empty;

    public string ActionName { get; init; } = string.Empty;

    public string Target { get; init; } = string.Empty;

    public string ResultName { get; init; } = string.Empty;

    public string BatchKind { get; init; } = string.Empty;

    public int Priority { get; init; }

    public int TotalItemCount { get; init; }

    public int SuccessItemCount { get; init; }

    public int WarningItemCount { get; init; }

    public int FailedItemCount { get; init; }

    public int AttemptCount { get; init; }

    public int MaxAttempts { get; init; } = 3;

    public string Summary { get; init; } = string.Empty;

    public string EvidenceSummary { get; init; } = string.Empty;

    public string LastResultName { get; init; } = string.Empty;

    public string LastMessage { get; init; } = string.Empty;

    public string LastActor { get; init; } = string.Empty;
}

public sealed record AdminRobotOperationRetryEnqueueRequestDto
{
    public long OriginalAuditId { get; init; }

    public DateTimeOffset? DueAtUtc { get; init; }

    public string RequestKind { get; init; } = string.Empty;

    public string RequestJson { get; init; } = string.Empty;

    public string ActionName { get; init; } = string.Empty;

    public string Target { get; init; } = string.Empty;

    public string ResultName { get; init; } = string.Empty;

    public string BatchKind { get; init; } = string.Empty;

    public int Priority { get; init; }

    public int TotalItemCount { get; init; }

    public int SuccessItemCount { get; init; }

    public int WarningItemCount { get; init; }

    public int FailedItemCount { get; init; }

    public int MaxAttempts { get; init; } = 3;

    public string Summary { get; init; } = string.Empty;

    public string EvidenceSummary { get; init; } = string.Empty;
}

public sealed record AdminRobotOperationRetryCancelRequestDto
{
    public string JobId { get; init; } = string.Empty;

    public string Reason { get; init; } = string.Empty;
}

public sealed record AdminRobotOperationRetryControlDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public bool IsPaused { get; init; }

    public DateTimeOffset UpdatedAtUtc { get; init; }

    public string UpdatedBy { get; init; } = string.Empty;

    public string Reason { get; init; } = string.Empty;
}

public sealed record AdminRobotOperationRetryControlRequestDto
{
    public bool IsPaused { get; init; }

    public string Reason { get; init; } = string.Empty;
}
