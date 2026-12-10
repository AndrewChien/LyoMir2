namespace AdminContracts;

public sealed record AdminAccountSearchResultDto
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

    public int DisabledCount { get; init; }

    public int ReturnedCount { get; init; }

    public bool CharacterCountAvailable { get; init; }

    public IReadOnlyList<AdminAccountListItemDto> Items { get; init; } = Array.Empty<AdminAccountListItemDto>();
}

public sealed record AdminAccountListItemDto
{
    public long Id { get; init; }

    public string LoginId { get; init; } = string.Empty;

    public string UserName { get; init; } = string.Empty;

    public bool IsDisabled { get; init; }

    public int ErrorCount { get; init; }

    public DateTimeOffset? CreatedAtUtc { get; init; }

    public DateTimeOffset? LastUpdatedAtUtc { get; init; }

    public string MaskedPhone { get; init; } = string.Empty;

    public string MaskedMobilePhone { get; init; } = string.Empty;

    public string MaskedEmail { get; init; } = string.Empty;

    public int CharacterCount { get; init; }
}

public sealed record AdminAccountDetailDto
{
    public AdminAccountListItemDto Account { get; init; } = new();

    public string PhoneMasked { get; init; } = string.Empty;

    public string MobilePhoneMasked { get; init; } = string.Empty;

    public string EmailMasked { get; init; } = string.Empty;

    public string Quiz1Masked { get; init; } = string.Empty;

    public string Quiz2Masked { get; init; } = string.Empty;

    public int CharacterCount { get; init; }

    public IReadOnlyList<AdminAccountCharacterSummaryDto> Characters { get; init; } = Array.Empty<AdminAccountCharacterSummaryDto>();
}

public sealed record AdminAccountCharacterSummaryDto
{
    public long Id { get; init; }

    public string CharacterName { get; init; } = string.Empty;

    public int Level { get; init; }

    public string MapName { get; init; } = string.Empty;

    public int X { get; init; }

    public int Y { get; init; }

    public bool IsDeleted { get; init; }
}

public sealed record AdminAccountStatusChangeRequestDto
{
    public bool IsDisabled { get; init; }

    public string Reason { get; init; } = string.Empty;
}

public sealed record AdminAccountPasswordChangeRequestDto
{
    public string NewPassword { get; init; } = string.Empty;

    public string Reason { get; init; } = string.Empty;
}

public sealed record AdminAccountRemarkRequestDto
{
    public string Remark { get; init; } = string.Empty;
}

public sealed record AdminAccountOperationResultDto
{
    public DateTimeOffset OccurredAtUtc { get; init; }

    public string Account { get; init; } = string.Empty;

    public string Operation { get; init; } = string.Empty;

    public string Result { get; init; } = string.Empty;

    public string Message { get; init; } = string.Empty;

    public int BackupFileCount { get; init; }
}
