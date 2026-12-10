namespace AdminContracts;

public sealed record AdminSecretEntryDto
{
    public string Name { get; init; } = string.Empty;

    public string Category { get; init; } = string.Empty;

    public string Source { get; init; } = string.Empty;

    public string DisplayValue { get; init; } = string.Empty;

    public bool CanReset { get; init; }

    public bool CanEdit { get; init; }

    public bool CanClear { get; init; }

    public bool AcceptsManualValue { get; init; }

    public bool IsConfigured { get; init; }

    public bool RequiresRestart { get; init; }

    public string ValidationMode { get; init; } = string.Empty;

    public string Notes { get; init; } = string.Empty;
}

public sealed record AdminSecretOverviewDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public IReadOnlyList<AdminSecretEntryDto> Items { get; init; } = Array.Empty<AdminSecretEntryDto>();
}

public sealed record AdminSecretResetRequestDto
{
    public string SecretName { get; init; } = string.Empty;

    public string ChallengeId { get; init; } = string.Empty;
}

public sealed record AdminSecretResetResultDto
{
    public string SecretName { get; init; } = string.Empty;

    public string NewValue { get; init; } = string.Empty;

    public DateTimeOffset ResetAtUtc { get; init; }
}

public sealed record AdminSecretUpdatePreviewRequestDto
{
    public string SecretName { get; init; } = string.Empty;

    public string NewValue { get; init; } = string.Empty;

    public bool ClearValue { get; init; }
}

public sealed record AdminSecretUpdatePreviewDto
{
    public string SecretName { get; init; } = string.Empty;

    public string CurrentDisplayValue { get; init; } = string.Empty;

    public string NewDisplayValue { get; init; } = string.Empty;

    public bool IsConfiguredAfterSave { get; init; }

    public bool RequiresRestart { get; init; }

    public bool CanSave { get; init; }

    public string Summary { get; init; } = string.Empty;

    public string ValidationSummary { get; init; } = string.Empty;

    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
}

public sealed record AdminSecretUpdateRequestDto
{
    public string SecretName { get; init; } = string.Empty;

    public string NewValue { get; init; } = string.Empty;

    public bool ClearValue { get; init; }

    public string ChallengeId { get; init; } = string.Empty;
}

public sealed record AdminSecretUpdateResultDto
{
    public string SecretName { get; init; } = string.Empty;

    public string DisplayValue { get; init; } = string.Empty;

    public DateTimeOffset UpdatedAtUtc { get; init; }

    public string BackupPath { get; init; } = string.Empty;

    public bool RequiresRestart { get; init; }

    public string Message { get; init; } = string.Empty;
}
