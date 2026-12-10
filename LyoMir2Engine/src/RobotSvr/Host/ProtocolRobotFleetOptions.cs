using System.Globalization;

namespace RobotSvr.Host;

public enum ProtocolRobotWorkloadKind
{
    CompatibilityValidation = 0,
    ExternalLoad = 1,
    IndependentHost = 2
}

public sealed record ProtocolRobotFleetOptions(
    ProtocolLoginOptions LoginTemplate,
    int ConnectionCount,
    int StartIndex,
    int StartupConcurrency,
    int? DurationSeconds)
{
    public const int MaximumConnections = 10000;
    public const int MaximumStartupConcurrency = 512;
    public const int MaximumDurationSeconds = 86400;
    public const int MaximumRatePerSecond = 100000;
    public const int MaximumQueueCapacity = 100000;
    public const int MaximumShutdownGraceSeconds = 300;

    public int MaxConnections { get; init; } = MaximumConnections;

    public int LoginRatePerSecond { get; init; } = 1000;

    public int ActionRatePerSecond { get; init; } = 10000;

    public int QueueCapacity { get; init; } = 1024;

    public int ShutdownGraceSeconds { get; init; } = 10;

    public string LoginHost => LoginTemplate.LoginHost;

    public int LoginPort => LoginTemplate.LoginPort;

    public ProtocolRobotWorkloadKind WorkloadKind => DurationSeconds is null
        ? ProtocolRobotWorkloadKind.IndependentHost
        : ConnectionCount == 1
            ? ProtocolRobotWorkloadKind.CompatibilityValidation
            : ProtocolRobotWorkloadKind.ExternalLoad;

    public void Validate(Robot.Core.RobotConfiguration baseConfiguration)
    {
        ArgumentNullException.ThrowIfNull(LoginTemplate);
        ArgumentNullException.ThrowIfNull(baseConfiguration);
        LoginTemplate.Validate();
        baseConfiguration.Validate();
        ArgumentOutOfRangeException.ThrowIfLessThan(ConnectionCount, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(ConnectionCount, MaximumConnections);
        ArgumentOutOfRangeException.ThrowIfLessThan(MaxConnections, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(MaxConnections, MaximumConnections);
        if (ConnectionCount > MaxConnections)
        {
            throw new InvalidOperationException(
                $"请求连接数 {ConnectionCount} 超过配置的最大连接数 {MaxConnections}。");
        }

        ArgumentOutOfRangeException.ThrowIfLessThan(LoginRatePerSecond, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(LoginRatePerSecond, MaximumRatePerSecond);
        ArgumentOutOfRangeException.ThrowIfLessThan(ActionRatePerSecond, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(ActionRatePerSecond, MaximumRatePerSecond);
        ArgumentOutOfRangeException.ThrowIfLessThan(QueueCapacity, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(QueueCapacity, MaximumQueueCapacity);
        ArgumentOutOfRangeException.ThrowIfLessThan(ShutdownGraceSeconds, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(
            ShutdownGraceSeconds,
            MaximumShutdownGraceSeconds);
        ArgumentOutOfRangeException.ThrowIfNegative(StartIndex);
        ArgumentOutOfRangeException.ThrowIfLessThan(StartupConcurrency, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(StartupConcurrency, MaximumStartupConcurrency);

        if (ConnectionCount > 1 && DurationSeconds is null)
        {
            throw new InvalidOperationException("多个真实协议会话必须设置有限的 --duration-seconds，独立长期承载仅允许单会话。");
        }

        if (DurationSeconds is not null)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(DurationSeconds.Value, 1);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(DurationSeconds.Value, MaximumDurationSeconds);
        }

        long lastOffset = checked((long)StartIndex + ConnectionCount - 1L);
        _ = checked(baseConfiguration.Identity.Value + lastOffset);
        _ = Expand(LoginTemplate.Account, StartIndex, "account");
        _ = Expand(LoginTemplate.Password, StartIndex, "password");
        _ = Expand(LoginTemplate.Character, StartIndex, "character");
        _ = Expand(LoginTemplate.Account, checked(StartIndex + ConnectionCount - 1), "account");
        _ = Expand(LoginTemplate.Password, checked(StartIndex + ConnectionCount - 1), "password");
        _ = Expand(LoginTemplate.Character, checked(StartIndex + ConnectionCount - 1), "character");
    }

    public ProtocolLoginOptions CreateLoginOptions(int ordinal)
    {
        ValidateOrdinal(ordinal);
        int index = checked(StartIndex + ordinal);
        return LoginTemplate with
        {
            Account = Expand(LoginTemplate.Account, index, "account"),
            Password = Expand(LoginTemplate.Password, index, "password"),
            Character = Expand(LoginTemplate.Character, index, "character")
        };
    }

    private void ValidateOrdinal(int ordinal)
    {
        if (ordinal < 0 || ordinal >= ConnectionCount)
        {
            throw new ArgumentOutOfRangeException(nameof(ordinal));
        }
    }

    private static string Expand(string template, int index, string name)
    {
        try
        {
            string value = string.Format(CultureInfo.InvariantCulture, template, index);
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new InvalidOperationException($"{name} 模板展开后为空。");
            }

            return value;
        }
        catch (FormatException exception)
        {
            throw new InvalidOperationException($"{name} 模板格式无效：{exception.Message}", exception);
        }
    }
}
