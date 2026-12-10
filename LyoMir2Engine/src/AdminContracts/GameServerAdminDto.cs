namespace AdminContracts;

public sealed record GameServerAdminStatusDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public bool IsRunning { get; init; }

    public bool IsStartReady { get; init; }

    public int OnlinePlayerCount { get; init; }

    public int LoadedMapCount { get; init; }

    public int LoadedMonsterCount { get; init; }

    public int LoadedMerchantCount { get; init; }

    public int LoadedNpcCount { get; init; }

    public string DatabaseProvider { get; init; } = string.Empty;

    public string Version { get; init; } = string.Empty;
}
