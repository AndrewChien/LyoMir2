namespace AdminContracts;

public sealed record AdminLocalApiTokenDto
{
    public string AccessToken { get; init; } = string.Empty;

    public DateTimeOffset ExpiresAtUtc { get; init; }

    public IReadOnlyList<string> Scopes { get; init; } = Array.Empty<string>();
}

public sealed record AdminLocalApiIssueRequestDto
{
    public IReadOnlyList<string> Scopes { get; init; } = Array.Empty<string>();
}

public sealed record AdminLocalApiCatalogSummaryDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public int ConfigurationOptionCount { get; init; }

    public int DataFileCount { get; init; }

    public int ScriptFileCount { get; init; }

    public int DatabaseTableCount { get; init; }

    public int CommandCount { get; init; }
}
