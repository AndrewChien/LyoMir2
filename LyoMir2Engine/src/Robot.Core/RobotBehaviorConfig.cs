namespace Robot.Core;

public sealed record RobotBehaviorConfig
{
    public int HealthItemThresholdPercent { get; init; } = 40;

    public int HealthItemCooldownTicks { get; init; } = 10;

    public int AttackRange { get; init; } = 1;

    public int PickUpRange { get; init; } = 1;

    public int SearchRange { get; init; } = 12;

    public bool EnableItemPickup { get; init; } = true;

    public bool EnableWander { get; init; } = true;

    public int WanderRadius { get; init; } = 4;

    public int WanderIntervalTicks { get; init; } = 20;

    public void Validate()
    {
        ArgumentOutOfRangeException.ThrowIfNegative(HealthItemThresholdPercent);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(HealthItemThresholdPercent, 100);
        ArgumentOutOfRangeException.ThrowIfNegative(HealthItemCooldownTicks);
        ArgumentOutOfRangeException.ThrowIfNegative(AttackRange);
        ArgumentOutOfRangeException.ThrowIfNegative(PickUpRange);
        ArgumentOutOfRangeException.ThrowIfNegative(SearchRange);
        ArgumentOutOfRangeException.ThrowIfNegative(WanderRadius);
        ArgumentOutOfRangeException.ThrowIfLessThan(WanderIntervalTicks, 1);
    }
}
