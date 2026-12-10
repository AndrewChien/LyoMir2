using Robot.Core;

namespace GameSvr;

public partial class AIObjectConf
{
    internal RobotBehaviorConfig LoadRobotCoreBehaviorConfig(RobotBehaviorConfig defaults)
    {
        ArgumentNullException.ThrowIfNull(defaults);
        var behavior = defaults with
        {
            HealthItemThresholdPercent = ReadIntClamped(
                "RobotCore", "HealthItemThresholdPercent", defaults.HealthItemThresholdPercent, 0, 100),
            HealthItemCooldownTicks = ReadIntClamped(
                "RobotCore", "HealthItemCooldownTicks", defaults.HealthItemCooldownTicks, 0, 1_000_000),
            AttackRange = ReadIntClamped(
                "RobotCore", "AttackRange", defaults.AttackRange, 0, 65_535),
            PickUpRange = ReadIntClamped(
                "RobotCore", "PickUpRange", defaults.PickUpRange, 0, 65_535),
            SearchRange = ReadIntClamped(
                "RobotCore", "SearchRange", defaults.SearchRange, 0, 65_535),
            EnableItemPickup = ReadBoolDiagnostic(
                "RobotCore", "EnableItemPickup", defaults.EnableItemPickup),
            EnableWander = ReadBoolDiagnostic(
                "RobotCore", "EnableWander", defaults.EnableWander),
            WanderRadius = ReadIntClamped(
                "RobotCore", "WanderRadius", defaults.WanderRadius, 0, 65_535),
            WanderIntervalTicks = ReadIntClamped(
                "RobotCore", "WanderIntervalTicks", defaults.WanderIntervalTicks, 1, 1_000_000)
        };
        behavior.Validate();
        return behavior;
    }
}
