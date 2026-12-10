namespace RobotSvr.Host;

public sealed record ProtocolLoginOptions(
    string LoginHost,
    int LoginPort,
    string Account,
    string Password,
    string Character,
    string? ServerName,
    int DecisionIntervalMilliseconds,
    int OperationTimeoutMilliseconds = 10000,
    int ReconnectMaxAttempts = 5,
    int ReconnectBaseDelayMilliseconds = 250)
{
    public void Validate()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(LoginHost);
        ArgumentOutOfRangeException.ThrowIfLessThan(LoginPort, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(LoginPort, ushort.MaxValue);
        ArgumentException.ThrowIfNullOrWhiteSpace(Account);
        ArgumentException.ThrowIfNullOrWhiteSpace(Password);
        ArgumentException.ThrowIfNullOrWhiteSpace(Character);
        ArgumentOutOfRangeException.ThrowIfLessThan(DecisionIntervalMilliseconds, 10);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(DecisionIntervalMilliseconds, 60000);
        ArgumentOutOfRangeException.ThrowIfLessThan(OperationTimeoutMilliseconds, 100);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(OperationTimeoutMilliseconds, 120000);
        ArgumentOutOfRangeException.ThrowIfLessThan(ReconnectMaxAttempts, 0);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(ReconnectMaxAttempts, 100);
        ArgumentOutOfRangeException.ThrowIfLessThan(ReconnectBaseDelayMilliseconds, 10);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(ReconnectBaseDelayMilliseconds, 60000);
    }
}
