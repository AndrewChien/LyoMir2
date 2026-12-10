namespace AdminContracts;

public sealed record AdminHeroSearchResultDto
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

    public int SealedCount { get; init; }

    public int OwnerCount { get; init; }

    public int ReturnedCount { get; init; }

    public IReadOnlyList<AdminHeroListItemDto> Items { get; init; } = Array.Empty<AdminHeroListItemDto>();
}

public sealed record AdminHeroListItemDto
{
    public long Id { get; init; }

    public long PlayerId { get; init; }

    public int Slot { get; init; }

    public string HeroName { get; init; } = string.Empty;

    public bool IsSealed { get; init; }

    public int Job { get; init; }

    public string JobName { get; init; } = string.Empty;

    public int Level { get; init; }

    public string MapName { get; init; } = string.Empty;

    public int X { get; init; }

    public int Y { get; init; }

    public string OwnerLoginId { get; init; } = string.Empty;

    public string OwnerCharacterName { get; init; } = string.Empty;

    public bool OwnerIsDeleted { get; init; }

    public int OwnerLevel { get; init; }

    public string OwnerMapName { get; init; } = string.Empty;

    public int OwnerX { get; init; }

    public int OwnerY { get; init; }

    public bool SnapshotAvailable { get; init; }

    public int SnapshotSizeBytes { get; init; }

    public string SnapshotSha256 { get; init; } = string.Empty;

    public DateTimeOffset? UpdatedAtUtc { get; init; }
}

public sealed record AdminHeroDetailDto
{
    public AdminHeroListItemDto Hero { get; init; } = new();

    public AdminHeroSnapshotDetailDto? Snapshot { get; init; }

    public IReadOnlyList<AdminHeroMagicCatalogItemDto> AvailableMagics { get; init; } = Array.Empty<AdminHeroMagicCatalogItemDto>();

    public IReadOnlyList<AdminHeroItemCatalogItemDto> AvailableItems { get; init; } = Array.Empty<AdminHeroItemCatalogItemDto>();

    public IReadOnlyList<AdminHeroRecoveryPackageDto> RecoveryPackages { get; init; } = Array.Empty<AdminHeroRecoveryPackageDto>();

    public string SourceNote { get; init; } = string.Empty;

    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
}

public sealed record AdminHeroMagicCatalogItemDto
{
    public int MagicId { get; init; }

    public string MagicName { get; init; } = string.Empty;
}

public sealed record AdminHeroItemCatalogItemDto
{
    public int StdIndex { get; init; }

    public string ItemName { get; init; } = string.Empty;

    public int DuraMax { get; init; }
}

public sealed record AdminHeroRecoveryPackagePageDto
{
    public string BackupRoot { get; init; } = string.Empty;

    public int ReturnedCount { get; init; }

    public IReadOnlyList<AdminHeroRecoveryPackageDto> Items { get; init; } = Array.Empty<AdminHeroRecoveryPackageDto>();
}

public sealed record AdminHeroRecoveryPackageDto
{
    public string BackupPath { get; init; } = string.Empty;

    public string FileName { get; init; } = string.Empty;

    public long HeroId { get; init; }

    public string HeroName { get; init; } = string.Empty;

    public DateTimeOffset? CreatedAtUtc { get; init; }

    public long SizeBytes { get; init; }

    public string Sha256 { get; init; } = string.Empty;

    public int StatementCount { get; init; }

    public string Summary { get; init; } = string.Empty;
}

public sealed record AdminHeroRecoveryPreviewRequestDto
{
    public string BackupPath { get; init; } = string.Empty;
}

public sealed record AdminHeroRecoveryApplyRequestDto
{
    public string BackupPath { get; init; } = string.Empty;

    public string ExpectedSha256 { get; init; } = string.Empty;

    public string Reason { get; init; } = string.Empty;
}

public sealed record AdminHeroRecoveryPreviewDto
{
    public string BackupPath { get; init; } = string.Empty;

    public long HeroId { get; init; }

    public string HeroName { get; init; } = string.Empty;

    public DateTimeOffset? CreatedAtUtc { get; init; }

    public long SizeBytes { get; init; }

    public string Sha256 { get; init; } = string.Empty;

    public int StatementCount { get; init; }

    public IReadOnlyList<string> SqlStatements { get; init; } = Array.Empty<string>();

    public bool CanRestore { get; init; }

    public string BlockReason { get; init; } = string.Empty;

    public string Summary { get; init; } = string.Empty;
}

public sealed record AdminHeroSnapshotDetailDto
{
    public bool Parsed { get; init; }

    public string ParseStatus { get; init; } = string.Empty;

    public int Slot { get; init; }

    public string HeroName { get; init; } = string.Empty;

    public bool IsSealed { get; init; }

    public string MapName { get; init; } = string.Empty;

    public int X { get; init; }

    public int Y { get; init; }

    public int Direction { get; init; }

    public int Sex { get; init; }

    public int Job { get; init; }

    public string JobName { get; init; } = string.Empty;

    public DateTimeOffset? UpdatedAtUtc { get; init; }

    public AdminHeroSnapshotAbilityDto? Ability { get; init; }

    public AdminHeroSnapshotAbilityDto? WorkAbility { get; init; }

    public int EquippedItemCount { get; init; }

    public int BackpackItemCount { get; init; }

    public int StorageItemCount { get; init; }

    public int MagicCount { get; init; }

    public int LegacyBagSize { get; init; }

    public int LegacyBagCapacity { get; init; }

    public int LegacyUseItemSlotCount { get; init; }

    public int LegacyMagicCapacity { get; init; }

    public int LegacyMakeIndexOffset { get; init; }

    public int LegacySaveMakeIndexOffset { get; init; }

    public bool RuntimeOnlineAtSave { get; init; }

    public bool RuntimeGuardPointActive { get; init; }

    public int RuntimeGuardX { get; init; }

    public int RuntimeGuardY { get; init; }

    public int RuntimeAiMoveCount { get; init; }

    public int RuntimeAiAttackCount { get; init; }

    public int RuntimeAiSpellCount { get; init; }

    public int RuntimeAiRecallCount { get; init; }

    public int RuntimeAiSupplyCount { get; init; }

    public int RuntimeAiPickupCount { get; init; }

    public int RuntimeAiPathMoveCount { get; init; }

    public bool RuntimeJointAttackQueued { get; init; }

    public bool RuntimeJointAttackExecuted { get; init; }

    public int RuntimeJointAttackMagicId { get; init; }

    public int RuntimeJointAttackTargetId { get; init; }

    public int RuntimeJointAttackDamage { get; init; }

    public string RuntimeJointAttackLastFailReason { get; init; } = string.Empty;

    public IReadOnlyList<AdminHeroSnapshotItemDto> EquippedItems { get; init; } = Array.Empty<AdminHeroSnapshotItemDto>();

    public IReadOnlyList<AdminHeroSnapshotItemDto> BackpackItems { get; init; } = Array.Empty<AdminHeroSnapshotItemDto>();

    public IReadOnlyList<AdminHeroSnapshotItemDto> StorageItems { get; init; } = Array.Empty<AdminHeroSnapshotItemDto>();

    public IReadOnlyList<AdminHeroSnapshotMagicDto> Magics { get; init; } = Array.Empty<AdminHeroSnapshotMagicDto>();
}

public sealed record AdminHeroSnapshotAbilityDto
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
}

public sealed record AdminHeroSnapshotItemDto
{
    public string AreaKey { get; init; } = string.Empty;

    public string Area { get; init; } = string.Empty;

    public int Slot { get; init; }

    public int MakeIndex { get; init; }

    public int StdIndex { get; init; }

    public string ItemName { get; init; } = string.Empty;

    public int Dura { get; init; }

    public int DuraMax { get; init; }

    public IReadOnlyList<int> Values { get; init; } = Array.Empty<int>();
}

public sealed record AdminHeroSnapshotMagicDto
{
    public int Slot { get; init; }

    public int MagicId { get; init; }

    public string MagicName { get; init; } = string.Empty;

    public int Level { get; init; }

    public int Key { get; init; }

    public int TrainPoint { get; init; }
}

public sealed record AdminHeroStatusChangeRequestDto
{
    public bool IsSealed { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public sealed record AdminHeroRecallRequestDto
{
    public string Reason { get; init; } = string.Empty;
}

public sealed record AdminHeroDeleteRequestDto
{
    public string Reason { get; init; } = string.Empty;
}

public sealed record AdminHeroSkillUpdateRequestDto
{
    public int Slot { get; init; }

    public int MagicId { get; init; }

    public int Level { get; init; }

    public int Key { get; init; }

    public int TrainPoint { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public sealed record AdminHeroSkillAddRequestDto
{
    public int Slot { get; init; }

    public int MagicId { get; init; }

    public int Level { get; init; }

    public int Key { get; init; }

    public int TrainPoint { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public sealed record AdminHeroSkillDeleteRequestDto
{
    public int Slot { get; init; }

    public int MagicId { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public sealed record AdminHeroSkillReplaceRequestDto
{
    public int Slot { get; init; }

    public int CurrentMagicId { get; init; }

    public int NewMagicId { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public sealed record AdminHeroItemDeleteRequestDto
{
    public string AreaKey { get; init; } = string.Empty;

    public int Slot { get; init; }

    public int MakeIndex { get; init; }

    public int StdIndex { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public sealed record AdminHeroItemAddRequestDto
{
    public string TargetAreaKey { get; init; } = string.Empty;

    public int TargetSlot { get; init; }

    public int StdIndex { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public sealed record AdminHeroItemUpdateRequestDto
{
    public string AreaKey { get; init; } = string.Empty;

    public int Slot { get; init; }

    public int MakeIndex { get; init; }

    public int StdIndex { get; init; }

    public int Dura { get; init; }

    public int DuraMax { get; init; }

    public IReadOnlyList<int> Values { get; init; } = Array.Empty<int>();

    public string Reason { get; init; } = string.Empty;
}

public sealed record AdminHeroItemMoveRequestDto
{
    public string SourceAreaKey { get; init; } = string.Empty;

    public int SourceSlot { get; init; }

    public int MakeIndex { get; init; }

    public int StdIndex { get; init; }

    public string TargetAreaKey { get; init; } = string.Empty;

    public int TargetSlot { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public sealed record AdminHeroOperationResultDto
{
    public DateTimeOffset OccurredAtUtc { get; init; }

    public long HeroId { get; init; }

    public string HeroName { get; init; } = string.Empty;

    public string Operation { get; init; } = string.Empty;

    public string Result { get; init; } = string.Empty;

    public string Message { get; init; } = string.Empty;

    public int BackupFileCount { get; init; }
}
