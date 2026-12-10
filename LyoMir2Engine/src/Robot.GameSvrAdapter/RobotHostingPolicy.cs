namespace Robot.GameSvrAdapter;

public enum RobotHostMode
{
    InProcess = 0,
    Protocol = 1
}

public readonly record struct RobotHostSelection(
    RobotHostMode Mode,
    bool IsExplicit,
    bool IsValid,
    string? ConfiguredValue)
{
    public bool UsesInProcessAdapter => Mode == RobotHostMode.InProcess;

    public bool UsesProtocolAdapter => Mode == RobotHostMode.Protocol;
}

public static class RobotHostingPolicy
{
    public const string EnvironmentVariableName = "LYOMIR_ROBOT_HOST_MODE";

    public static RobotHostSelection FromEnvironment() =>
        Resolve(Environment.GetEnvironmentVariable(EnvironmentVariableName));

    public static RobotHostSelection Resolve(string? value)
    {
        string? normalized = value?.Trim().ToLowerInvariant();
        return normalized switch
        {
            null or "" => new RobotHostSelection(
                RobotHostMode.InProcess,
                IsExplicit: false,
                IsValid: true,
                ConfiguredValue: value),
            "inprocess" or "in-process" or "gamesvr" or "local" => new RobotHostSelection(
                RobotHostMode.InProcess,
                IsExplicit: true,
                IsValid: true,
                ConfiguredValue: value),
            "protocol" or "robotsvr" or "external" => new RobotHostSelection(
                RobotHostMode.Protocol,
                IsExplicit: true,
                IsValid: true,
                ConfiguredValue: value),
            _ => new RobotHostSelection(
                RobotHostMode.InProcess,
                IsExplicit: true,
                IsValid: false,
                ConfiguredValue: value)
        };
    }
}
