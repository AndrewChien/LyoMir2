namespace AdminContracts;

public sealed record GameServerAdminScriptDiagnosticDto
{
    public string Id { get; init; } = string.Empty;

    public string Severity { get; init; } = string.Empty;

    public string Message { get; init; } = string.Empty;

    public string FilePath { get; init; } = string.Empty;

    public int Line { get; init; }

    public int Column { get; init; }
}

public sealed record GameServerAdminScriptStatusDto
{
    public bool Enabled { get; init; }

    public long Version { get; init; }

    public DateTimeOffset? LastSuccessUtc { get; init; }

    public DateTimeOffset? LastFailureUtc { get; init; }

    public string LastError { get; init; } = string.Empty;

    public int LastScriptFileCount { get; init; }

    public int LastRegisteredHandlerCount { get; init; }

    public bool HotReloadEnabled { get; init; }

    public string RuntimeStateFilePath { get; init; } = string.Empty;

    public int DiagnosticCount { get; init; }

    public IReadOnlyList<GameServerAdminScriptDiagnosticDto> Diagnostics { get; init; } = Array.Empty<GameServerAdminScriptDiagnosticDto>();
}

public sealed record GameServerAdminScriptReloadResultDto
{
    public bool Success { get; init; }

    public long PreviousVersion { get; init; }

    public long Version { get; init; }

    public string Message { get; init; } = string.Empty;

    public string LastError { get; init; } = string.Empty;

    public int DiagnosticCount { get; init; }

    public bool PreviousVersionPreserved { get; init; }

    public string RollbackSummary { get; init; } = string.Empty;
}
