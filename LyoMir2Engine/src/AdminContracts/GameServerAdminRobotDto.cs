namespace AdminContracts;

public sealed record GameServerAdminQueuedRobotDto
{
    public string CharacterName { get; init; } = string.Empty;

    public string Account { get; init; } = string.Empty;

    public int SessionId { get; init; }

    public string MapName { get; init; } = string.Empty;

    public int X { get; init; }

    public int Y { get; init; }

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

    public bool ProtectOk { get; init; }

    public int GotoProtectXYCount { get; init; }

    public int AutoReviveCount { get; init; }
}

public sealed record GameServerAdminActiveRobotDto
{
    public string CharacterName { get; init; } = string.Empty;

    public string Account { get; init; } = string.Empty;

    public int SessionId { get; init; }

    public string MapName { get; init; } = string.Empty;

    public int X { get; init; }

    public int Y { get; init; }

    public int Level { get; init; }

    public int Job { get; init; }

    public int Gender { get; init; }

    public bool AiStarted { get; init; }

    public string ManagedMapName { get; init; } = string.Empty;

    public bool ProtectStatus { get; init; }

    public int ProtectTargetX { get; init; }

    public int ProtectTargetY { get; init; }

    public bool ProtectOk { get; init; }

    public int GotoProtectXYCount { get; init; }

    public bool AutoRevivePending { get; init; }

    public int AutoReviveCount { get; init; }

    public bool CharacterStateRestored { get; init; }

    public bool AiConfigLoaded { get; init; }

    public string AiConfigResolvedFileName { get; init; } = string.Empty;

    public string AiConfigLoadMessage { get; init; } = string.Empty;

    public int AiConfigWarningCount { get; init; }

    public string ConfigFileName { get; init; } = string.Empty;

    public string HeroConfigFileName { get; init; } = string.Empty;

    public string FilePath { get; init; } = string.Empty;

    public string ConfigListFileName { get; init; } = string.Empty;

    public string HeroConfigListFileName { get; init; } = string.Empty;
}

public sealed record GameServerAdminRobotListDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public int QueueCount { get; init; }

    public int ActiveCount { get; init; }

    public GameServerAdminRobotHostOverviewDto HostOverview { get; init; } = new();

    public IReadOnlyList<GameServerAdminQueuedRobotDto> Queued { get; init; } = Array.Empty<GameServerAdminQueuedRobotDto>();

    public IReadOnlyList<GameServerAdminActiveRobotDto> Active { get; init; } = Array.Empty<GameServerAdminActiveRobotDto>();
}
