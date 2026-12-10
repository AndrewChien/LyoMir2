namespace AdminContracts;

public sealed record GameServerAdminCommandRequestDto
{
    public string CommandLine { get; init; } = string.Empty;
}

public sealed record GameServerAdminCommandResultDto
{
    public bool Success { get; init; }

    public bool Accepted { get; init; }

    public string CommandName { get; init; } = string.Empty;

    public string Output { get; init; } = string.Empty;

    public string Reason { get; init; } = string.Empty;
}
