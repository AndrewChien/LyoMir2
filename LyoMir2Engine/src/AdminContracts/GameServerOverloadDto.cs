namespace AdminContracts;

public sealed record GameServerOverloadSnapshotDto
{
    public DateTimeOffset GeneratedAtUtc { get; init; }

    public long RequestedVersion { get; init; }

    public long AppliedVersion { get; init; }

    public bool Pending { get; init; }

    public int RequestedLevel { get; init; }

    public string RequestedState { get; init; } = "Normal";

    public int AppliedLevel { get; init; }

    public string AppliedState { get; init; } = "Normal";

    public int DesiredLevel { get; init; }

    public string DesiredState { get; init; } = "Normal";

    public DateTimeOffset RequestedAtUtc { get; init; }

    public DateTimeOffset AppliedAtUtc { get; init; }

    public long AppliedAtWorldTick { get; init; }

    public DateTimeOffset? CandidateSinceUtc { get; init; }

    public DateTimeOffset? RecoverySinceUtc { get; init; }

    public double CandidateDurationSeconds { get; init; }

    public double RecoveryDurationSeconds { get; init; }

    public string Reason { get; init; } = string.Empty;

    public IReadOnlyList<string> Signals { get; init; } = Array.Empty<string>();

    public GameServerOverloadActionsDto AppliedActions { get; init; } = new();

    public GameServerOverloadPolicyDto Policy { get; init; } = new();

    public GameServerOverloadCountersDto Counters { get; init; } = new();
}

public sealed record GameServerOverloadPolicyDto
{
    public double LightEntrySeconds { get; init; }

    public double HeavyEntrySeconds { get; init; }

    public double ProtectiveEntrySeconds { get; init; }

    public double RecoveryStepSeconds { get; init; }

    public IReadOnlyList<GameServerOverloadLevelPolicyDto> Levels { get; init; } =
        Array.Empty<GameServerOverloadLevelPolicyDto>();
}

public sealed record GameServerOverloadLevelPolicyDto
{
    public int Level { get; init; }

    public string State { get; init; } = "Normal";

    public string DisplayName { get; init; } = string.Empty;

    public int AiBudgetPercent { get; init; }

    public int AiDecisionCap { get; init; }

    public int MonsterSpawnCapPerTick { get; init; }

    public int MinimumBroadcastBatchBytes { get; init; }

    public int MinimumBroadcastBatchMessages { get; init; }

    public bool AllowRobotLogin { get; init; }

    public int HumanLoginRatePerSecond { get; init; }

    public bool RejectNewHumanLogins { get; init; }
}

public sealed record GameServerOverloadActionsDto
{
    public int NonCriticalAiDecisionsPerTick { get; init; }

    public int BroadcastMaxBatchBytes { get; init; }

    public int BroadcastMaxBatchMessages { get; init; }

    public int MaxMonsterSpawnsPerTick { get; init; }

    public bool AllowRobotLogin { get; init; } = true;

    public int HumanLoginRatePerSecond { get; init; }

    public bool RejectNewHumanLogins { get; init; }
}

public sealed record GameServerOverloadCountersDto
{
    public long TransitionsTotal { get; init; }

    public long HumanLoginsAdmittedTotal { get; init; }

    public long HumanLoginsThrottledTotal { get; init; }

    public long HumanLoginsProtectiveRejectedTotal { get; init; }

    public long RobotLoginDeferralsTotal { get; init; }
}
