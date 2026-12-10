namespace AdminContracts;

public sealed record AdminGuildSocialOverviewDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public string SourceStatus { get; init; } = string.Empty;

    public string GuildListPath { get; init; } = string.Empty;

    public string GuildDirectoryPath { get; init; } = string.Empty;

    public bool GuildListExists { get; init; }

    public bool GuildDirectoryExists { get; init; }

    public string Keyword { get; init; } = string.Empty;

    public int Take { get; init; }

    public int GuildCount { get; init; }

    public int TotalMatchedCount { get; init; }

    public int ReturnedCount { get; init; }

    public int TotalMemberCount { get; init; }

    public int TotalRankCount { get; init; }

    public int TotalNoticeLineCount { get; init; }

    public int TotalAllyRelationCount { get; init; }

    public int TotalWarRelationCount { get; init; }

    public int MissingGuildFileCount { get; init; }

    public int MissingConfigFileCount { get; init; }

    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();

    public IReadOnlyList<AdminGuildListItemDto> Items { get; init; } = Array.Empty<AdminGuildListItemDto>();
}

public sealed record AdminGuildListItemDto
{
    public string GuildName { get; init; } = string.Empty;

    public string ChiefName { get; init; } = string.Empty;

    public int MemberCount { get; init; }

    public int RankCount { get; init; }

    public int NoticeLineCount { get; init; }

    public int AllyGuildCount { get; init; }

    public int WarGuildCount { get; init; }

    public bool StorageSupported { get; init; }

    public int StorageItemCount { get; init; }

    public string StorageStatus { get; init; } = string.Empty;

    public int BuildPoint { get; init; }

    public int Aurae { get; init; }

    public int Stability { get; init; }

    public int Flourishing { get; init; }

    public int ChiefItemCount { get; init; }

    public long Experience { get; init; }

    public bool GuildFileExists { get; init; }

    public bool GuildConfigExists { get; init; }

    public long GuildFileSizeBytes { get; init; }

    public long GuildConfigSizeBytes { get; init; }

    public DateTimeOffset? GuildFileLastWriteUtc { get; init; }

    public DateTimeOffset? GuildConfigLastWriteUtc { get; init; }

    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
}

public sealed record AdminGuildDetailDto
{
    public AdminGuildListItemDto Guild { get; init; } = new();

    public string SourceNote { get; init; } = string.Empty;

    public IReadOnlyList<string> Notices { get; init; } = Array.Empty<string>();

    public IReadOnlyList<AdminGuildRankDto> Ranks { get; init; } = Array.Empty<AdminGuildRankDto>();

    public IReadOnlyList<AdminGuildRelationDto> AllyGuilds { get; init; } = Array.Empty<AdminGuildRelationDto>();

    public IReadOnlyList<AdminGuildWarDto> WarGuilds { get; init; } = Array.Empty<AdminGuildWarDto>();

    public AdminGuildStorageDto Storage { get; init; } = new();

    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
}

public sealed record AdminGuildRankDto
{
    public int RankNo { get; init; }

    public string RankName { get; init; } = string.Empty;

    public int MemberCount { get; init; }

    public IReadOnlyList<string> Members { get; init; } = Array.Empty<string>();
}

public sealed record AdminGuildRelationDto
{
    public string GuildName { get; init; } = string.Empty;
}

public sealed record AdminGuildWarDto
{
    public string GuildName { get; init; } = string.Empty;

    public long RemainingMilliseconds { get; init; }
}

public sealed record AdminGuildStorageDto
{
    public bool IsSupported { get; init; }

    public string Status { get; init; } = string.Empty;

    public string SourceKind { get; init; } = string.Empty;

    public string SourcePath { get; init; } = string.Empty;

    public long Gold { get; init; }

    public int ItemCount { get; init; }

    public int Capacity { get; init; }

    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();

    public IReadOnlyList<AdminGuildStorageItemDto> Items { get; init; } = Array.Empty<AdminGuildStorageItemDto>();
}

public sealed record AdminGuildStorageItemDto
{
    public int Slot { get; init; }

    public string ItemName { get; init; } = string.Empty;

    public int ItemIndex { get; init; }

    public int MakeIndex { get; init; }

    public long OwnerId { get; init; }
}

public sealed record AdminGuildAllianceUpdateRequestDto
{
    public string AllyGuildName { get; init; } = string.Empty;

    public bool IsAllied { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public sealed record AdminGuildWarUpdateRequestDto
{
    public string TargetGuildName { get; init; } = string.Empty;

    public bool IsWarActive { get; init; }

    public int DurationMinutes { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public sealed record AdminGuildMemberRankUpdateRequestDto
{
    public string MemberName { get; init; } = string.Empty;

    public int TargetRankNo { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public sealed record AdminGuildMemberUpdateRequestDto
{
    public string MemberName { get; init; } = string.Empty;

    public int? RankNo { get; init; }

    public bool IsMemberActive { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public sealed record AdminGuildRankUpdateRequestDto
{
    public string Operation { get; init; } = string.Empty;

    public int RankNo { get; init; }

    public string RankName { get; init; } = string.Empty;

    public int? MoveMembersToRankNo { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public sealed record AdminGuildCreateRequestDto
{
    public string GuildName { get; init; } = string.Empty;

    public string ChiefName { get; init; } = string.Empty;

    public string Reason { get; init; } = string.Empty;
}

public sealed record AdminGuildDisbandRequestDto
{
    public string Reason { get; init; } = string.Empty;
}

public sealed record AdminGuildNoticeUpdateRequestDto
{
    public IReadOnlyList<string> Notices { get; init; } = Array.Empty<string>();

    public string Reason { get; init; } = string.Empty;
}

public sealed record AdminGuildConfigUpdateRequestDto
{
    public int BuildPoint { get; init; }

    public int Aurae { get; init; }

    public int Stability { get; init; }

    public int Flourishing { get; init; }

    public int ChiefItemCount { get; init; }

    public long Experience { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public sealed record AdminGuildOperationResultDto
{
    public DateTimeOffset OccurredAtUtc { get; init; }

    public string GuildName { get; init; } = string.Empty;

    public string Operation { get; init; } = string.Empty;

    public string Result { get; init; } = string.Empty;

    public string Message { get; init; } = string.Empty;

    public int BackupFileCount { get; init; }
}
