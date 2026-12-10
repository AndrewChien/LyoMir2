namespace AdminContracts;

public sealed record AdminCharacterSearchResultDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public string Provider { get; init; } = string.Empty;

    public string SourceName { get; init; } = string.Empty;

    public string SourceStatus { get; init; } = string.Empty;

    public string Keyword { get; init; } = string.Empty;

    public string Status { get; init; } = "All";

    public int Take { get; init; }

    public int TotalMatchedCount { get; init; }

    public int ActiveCount { get; init; }

    public int DeletedCount { get; init; }

    public int ReturnedCount { get; init; }

    public bool AbilityAvailable { get; init; }

    public bool BackpackAvailable { get; init; }

    public bool WarehouseAvailable { get; init; }

    public bool ItemNameAvailable { get; init; }

    public bool GameGoldAvailable { get; init; }

    public IReadOnlyList<AdminCharacterListItemDto> Items { get; init; } = Array.Empty<AdminCharacterListItemDto>();
}

public sealed record AdminCharacterLeaderboardDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public string Provider { get; init; } = string.Empty;

    public string SourceName { get; init; } = string.Empty;

    public string SourceStatus { get; init; } = string.Empty;

    public string BoardKey { get; init; } = string.Empty;

    public string BoardName { get; init; } = string.Empty;

    public string Keyword { get; init; } = string.Empty;

    public int Take { get; init; }

    public int ActiveCount { get; init; }

    public int TotalMatchedCount { get; init; }

    public int ReturnedCount { get; init; }

    public bool GameGoldAvailable { get; init; }

    public bool AbilityExperienceAvailable { get; init; }

    public IReadOnlyList<AdminCharacterLeaderboardBoardDto> Boards { get; init; } = Array.Empty<AdminCharacterLeaderboardBoardDto>();

    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();

    public IReadOnlyList<AdminCharacterLeaderboardItemDto> Items { get; init; } = Array.Empty<AdminCharacterLeaderboardItemDto>();
}

public sealed record AdminCharacterLeaderboardBoardDto
{
    public string Key { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string ValueLabel { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public bool Available { get; init; }

    public string UnavailableReason { get; init; } = string.Empty;
}

public sealed record AdminCharacterLeaderboardItemDto
{
    public int Rank { get; init; }

    public long CharacterId { get; init; }

    public string LoginId { get; init; } = string.Empty;

    public string CharacterName { get; init; } = string.Empty;

    public int Level { get; init; }

    public int ReLevel { get; init; }

    public string JobName { get; init; } = string.Empty;

    public string MapName { get; init; } = string.Empty;

    public long BoardValue { get; init; }

    public string BoardValueText { get; init; } = string.Empty;

    public long Gold { get; init; }

    public long GameGold { get; init; }

    public long GamePoint { get; init; }

    public int PkPoint { get; init; }

    public DateTimeOffset? LastUpdatedAtUtc { get; init; }
}

public sealed record AdminCharacterListItemDto
{
    public long Id { get; init; }

    public string LoginId { get; init; } = string.Empty;

    public string CharacterName { get; init; } = string.Empty;

    public bool IsDeleted { get; init; }

    public int Level { get; init; }

    public int ReLevel { get; init; }

    public int Sex { get; init; }

    public string SexName { get; init; } = string.Empty;

    public int Job { get; init; }

    public string JobName { get; init; } = string.Empty;

    public string MapName { get; init; } = string.Empty;

    public int X { get; init; }

    public int Y { get; init; }

    public long Gold { get; init; }

    public long GameGold { get; init; }

    public long GamePoint { get; init; }

    public int PkPoint { get; init; }

    public DateTimeOffset? CreatedAtUtc { get; init; }

    public DateTimeOffset? LastUpdatedAtUtc { get; init; }
}

public sealed record AdminCharacterDetailDto
{
    public AdminCharacterListItemDto Character { get; init; } = new();

    public string HomeMapName { get; init; } = string.Empty;

    public int HomeX { get; init; }

    public int HomeY { get; init; }

    public int Direction { get; init; }

    public int Hair { get; init; }

    public int AttackMode { get; init; }

    public int FightZoneDieCount { get; init; }

    public int BodyLuck { get; init; }

    public int IncHealth { get; init; }

    public int IncSpell { get; init; }

    public int IncHealing { get; init; }

    public int CreditPoint { get; init; }

    public int BonusPoint { get; init; }

    public int HungerStatus { get; init; }

    public int PaymentPoint { get; init; }

    public int LockLogon { get; init; }

    public int MarryCount { get; init; }

    public bool AllowGroup { get; init; }

    public bool AllowGroupRecall { get; init; }

    public int GroupRecallTime { get; init; }

    public bool AllowGuildRecall { get; init; }

    public bool IsMaster { get; init; }

    public string MasterName { get; init; } = string.Empty;

    public string DearName { get; init; } = string.Empty;

    public string StoragePasswordStatus { get; init; } = string.Empty;

    public bool AbilityAvailable { get; init; }

    public bool BackpackAvailable { get; init; }

    public bool WarehouseAvailable { get; init; }

    public bool ItemNameAvailable { get; init; }

    public bool GameGoldAvailable { get; init; }

    public AdminCharacterAbilityDto? Ability { get; init; }

    public IReadOnlyList<AdminCharacterItemDto> BackpackItems { get; init; } = Array.Empty<AdminCharacterItemDto>();

    public IReadOnlyList<AdminCharacterItemDto> WarehouseItems { get; init; } = Array.Empty<AdminCharacterItemDto>();

    public IReadOnlyList<AdminCharacterItemCatalogItemDto> AvailableItems { get; init; } = Array.Empty<AdminCharacterItemCatalogItemDto>();

    public IReadOnlyList<AdminCharacterRecoveryPackageDto> RecoveryPackages { get; init; } = Array.Empty<AdminCharacterRecoveryPackageDto>();
}

public sealed record AdminCharacterRecoveryPackagePageDto
{
    public string BackupRoot { get; init; } = string.Empty;

    public int ReturnedCount { get; init; }

    public IReadOnlyList<AdminCharacterRecoveryPackageDto> Items { get; init; } = Array.Empty<AdminCharacterRecoveryPackageDto>();
}

public sealed record AdminCharacterRecoveryPackageDto
{
    public string BackupPath { get; init; } = string.Empty;

    public string FileName { get; init; } = string.Empty;

    public long CharacterId { get; init; }

    public string CharacterName { get; init; } = string.Empty;

    public DateTimeOffset? CreatedAtUtc { get; init; }

    public long SizeBytes { get; init; }

    public string Sha256 { get; init; } = string.Empty;

    public int StatementCount { get; init; }

    public string Summary { get; init; } = string.Empty;
}

public sealed record AdminCharacterRecoveryPreviewRequestDto
{
    public string BackupPath { get; init; } = string.Empty;
}

public sealed record AdminCharacterRecoveryApplyRequestDto
{
    public string BackupPath { get; init; } = string.Empty;

    public string ExpectedSha256 { get; init; } = string.Empty;

    public string Reason { get; init; } = string.Empty;
}

public sealed record AdminCharacterRecoveryPreviewDto
{
    public string BackupPath { get; init; } = string.Empty;

    public long CharacterId { get; init; }

    public string CharacterName { get; init; } = string.Empty;

    public DateTimeOffset? CreatedAtUtc { get; init; }

    public long SizeBytes { get; init; }

    public string Sha256 { get; init; } = string.Empty;

    public int StatementCount { get; init; }

    public IReadOnlyList<string> SqlStatements { get; init; } = Array.Empty<string>();

    public bool CanRestore { get; init; }

    public string BlockReason { get; init; } = string.Empty;

    public string Summary { get; init; } = string.Empty;
}

public sealed record AdminCharacterAbilityDto
{
    public int Level { get; init; }

    public int Ac { get; init; }

    public int Mac { get; init; }

    public int Dc { get; init; }

    public int Mc { get; init; }

    public int Sc { get; init; }

    public int Hp { get; init; }

    public int Mp { get; init; }

    public int MaxHp { get; init; }

    public int MaxMp { get; init; }

    public long Exp { get; init; }

    public long MaxExp { get; init; }

    public int Weight { get; init; }

    public int MaxWeight { get; init; }

    public int WearWeight { get; init; }

    public int MaxWearWeight { get; init; }

    public int HandWeight { get; init; }

    public int MaxHandWeight { get; init; }

    public DateTimeOffset? ModifyTimeUtc { get; init; }
}

public sealed record AdminCharacterItemDto
{
    public string Area { get; init; } = string.Empty;

    public long PlayerId { get; init; }

    public string CharacterName { get; init; } = string.Empty;

    public int Position { get; init; }

    public long MakeIndex { get; init; }

    public int StdIndex { get; init; }

    public string ItemName { get; init; } = string.Empty;

    public int Dura { get; init; }

    public int DuraMax { get; init; }

    public IReadOnlyList<int> Values { get; init; } = Array.Empty<int>();
}

public sealed record AdminCharacterItemCatalogItemDto
{
    public int StdIndex { get; init; }

    public string ItemName { get; init; } = string.Empty;

    public int DuraMax { get; init; }
}

public sealed record AdminCharacterBasicUpdateRequestDto
{
    public int Level { get; init; }

    public int ReLevel { get; init; }

    public int Sex { get; init; }

    public int Job { get; init; }

    public int PkPoint { get; init; }

    public int Hair { get; init; }

    public int Direction { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public sealed record AdminCharacterAbilityUpdateRequestDto
{
    public int Hp { get; init; }

    public int Mp { get; init; }

    public int MaxHp { get; init; }

    public int MaxMp { get; init; }

    public long Exp { get; init; }

    public long MaxExp { get; init; }

    public int Ac { get; init; }

    public int Mac { get; init; }

    public int Dc { get; init; }

    public int Mc { get; init; }

    public int Sc { get; init; }

    public int Weight { get; init; }

    public int MaxWeight { get; init; }

    public int WearWeight { get; init; }

    public int MaxWearWeight { get; init; }

    public int HandWeight { get; init; }

    public int MaxHandWeight { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public sealed record AdminCharacterExtendedUpdateRequestDto
{
    public int AttackMode { get; init; }

    public int FightZoneDieCount { get; init; }

    public int BodyLuck { get; init; }

    public int IncHealth { get; init; }

    public int IncSpell { get; init; }

    public int IncHealing { get; init; }

    public int CreditPoint { get; init; }

    public int BonusPoint { get; init; }

    public int HungerStatus { get; init; }

    public int PaymentPoint { get; init; }

    public int LockLogon { get; init; }

    public int MarryCount { get; init; }

    public bool AllowGroup { get; init; }

    public bool AllowGroupRecall { get; init; }

    public int GroupRecallTime { get; init; }

    public bool AllowGuildRecall { get; init; }

    public bool IsMaster { get; init; }

    public string MasterName { get; init; } = string.Empty;

    public string DearName { get; init; } = string.Empty;

    public string Reason { get; init; } = string.Empty;
}

public sealed record AdminCharacterStoragePasswordResetRequestDto
{
    public string Reason { get; init; } = string.Empty;
}

public sealed record AdminCharacterPositionUpdateRequestDto
{
    public string MapName { get; init; } = string.Empty;

    public int X { get; init; }

    public int Y { get; init; }

    public bool UpdateHomePosition { get; init; }

    public string HomeMapName { get; init; } = string.Empty;

    public int HomeX { get; init; }

    public int HomeY { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public sealed record AdminCharacterCurrencyUpdateRequestDto
{
    public long Gold { get; init; }

    public long? GameGold { get; init; }

    public long GamePoint { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public sealed record AdminCharacterItemUpdateRequestDto
{
    public string Area { get; init; } = string.Empty;

    public int Position { get; init; }

    public long MakeIndex { get; init; }

    public int StdIndex { get; init; }

    public int Dura { get; init; }

    public int DuraMax { get; init; }

    public IReadOnlyList<int> Values { get; init; } = Array.Empty<int>();

    public string Reason { get; init; } = string.Empty;
}

public sealed record AdminCharacterItemDeleteRequestDto
{
    public string Area { get; init; } = string.Empty;

    public int Position { get; init; }

    public long MakeIndex { get; init; }

    public int StdIndex { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public sealed record AdminCharacterItemAddRequestDto
{
    public string Area { get; init; } = string.Empty;

    public int Position { get; init; }

    public int StdIndex { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public sealed record AdminCharacterItemMoveRequestDto
{
    public string Area { get; init; } = string.Empty;

    public int SourcePosition { get; init; }

    public long MakeIndex { get; init; }

    public int StdIndex { get; init; }

    public string TargetArea { get; init; } = string.Empty;

    public int TargetPosition { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public sealed record AdminCharacterOperationResultDto
{
    public DateTimeOffset OccurredAtUtc { get; init; }

    public long CharacterId { get; init; }

    public string CharacterName { get; init; } = string.Empty;

    public string Operation { get; init; } = string.Empty;

    public string Result { get; init; } = string.Empty;

    public string Message { get; init; } = string.Empty;

    public int BackupFileCount { get; init; }
}
