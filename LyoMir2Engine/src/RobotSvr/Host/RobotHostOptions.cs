using System.Globalization;
using Robot.Core;

namespace RobotSvr.Host;

public sealed record RobotHostOptions(
    string? ReplayPath,
    string? OutputPath,
    RobotConfiguration Robot,
    int RepeatCount,
    bool UseBuiltInScenario,
    bool WaitForShutdown,
    bool ShowHelp,
    ProtocolRobotFleetOptions? Live)
{
    public const string Usage = """
RobotSvr - 共享 Robot.Core 的无界面协议机器人/回放宿主

用法：
  RobotSvr                                  启动常驻待命服务，直到收到停止信号
  RobotSvr --standby                        显式启动常驻待命服务
  RobotSvr --smoke                          运行内置确定性四帧冒烟场景后退出
  RobotSvr --replay <jsonl>                 回放观察快照并逐行输出协议命令
  RobotSvr --replay -                       从标准输入读取 JSONL
  RobotSvr --live --account <模板> --password <模板> --character <模板>
                                            通过真实 LoginGate/SelGate/GameGate 运行
  RobotSvr --connections <1..10000>         真实协议会话数（默认 1）
  RobotSvr --start-index <0..int.MaxValue>  凭据模板 {0} 与身份的起始索引（默认 0）
  RobotSvr --startup-concurrency <1..512>   同时登录握手数上限（默认 16）
  RobotSvr --max-connections <1..10000>     允许的最大连接数（默认 10000）
  RobotSvr --login-rate <1..100000>         全局每秒登录启动上限（默认 1000）
  RobotSvr --action-rate <1..100000>        全局每秒决策/动作上限（默认 10000）
  RobotSvr --queue-capacity <1..100000>     登录与动作有界队列容量（默认 1024）
  RobotSvr --shutdown-grace-seconds <1..300> 停止接入后的排空时限（默认 10）
  RobotSvr --duration-seconds <1..86400>    验证/压测时长；多会话时必填
  RobotSvr --login-host <host>              LoginGate 地址（默认 127.0.0.1）
  RobotSvr --login-port <1..65535>          LoginGate 端口（默认 7000）
  RobotSvr --server <name>                  显式选择服务器（默认使用网关首项）
  RobotSvr --decision-interval-ms <10..60000> 决策发送间隔（默认 250）
  RobotSvr --reconnect-max-attempts <0..100> 断线重连次数（默认 5，0=禁用）
  RobotSvr --reconnect-base-delay-ms <10..60000> 重连指数退避基数（默认 250）
  RobotSvr --output <jsonl>                 将回放命令写入文件（默认标准输出）
  RobotSvr --robot-id <long>                设置统一机器人基础身份（必须大于 0）
  RobotSvr --seed <uint>                    设置统一配置中的基础确定性随机种子
  RobotSvr --repeat <1..100000>             重复输入流，用于无客户端决策负载
  RobotSvr --help                           显示帮助

真实模式定位：单会话无时长=独立宿主；单会话有限时长=协议/端到端验证；多会话有限时长=外部压测。
凭据参数使用 .NET 复合格式，例如 --account "robot{0:D4}" --character "机器人{0:D4}"。
""";

    public static bool TryParse(string[] args, out RobotHostOptions options, out string error)
    {
        string? replayPath = null;
        string? outputPath = null;
        string loginHost = "127.0.0.1";
        int loginPort = 7000;
        string? account = null;
        string? password = null;
        string? character = null;
        string? serverName = null;
        long robotId = 1;
        uint seed = 20260712;
        var repeat = 1;
        var decisionInterval = 250;
        var reconnectMaxAttempts = 5;
        var reconnectBaseDelayMilliseconds = 250;
        var connectionCount = 1;
        var startIndex = 0;
        var startupConcurrency = 16;
        var maxConnections = ProtocolRobotFleetOptions.MaximumConnections;
        var loginRate = 1000;
        var actionRate = 10000;
        var queueCapacity = 1024;
        var shutdownGraceSeconds = 10;
        int? durationSeconds = null;
        var showHelp = false;
        var live = false;
        var replay = false;
        var smoke = false;
        var standby = false;
        var liveOptionSeen = false;
        var repeatSeen = false;

        for (var index = 0; index < args.Length; index++)
        {
            switch (args[index])
            {
                case "--help":
                case "-h":
                    showHelp = true;
                    break;
                case "--live":
                    live = true;
                    break;
                case "--smoke":
                    smoke = true;
                    break;
                case "--standby":
                    standby = true;
                    break;
                case "--replay":
                    replay = true;
                    if (!TryReadValue(args, ref index, out replayPath, out error))
                    {
                        options = default!;
                        return false;
                    }
                    break;
                case "--output":
                    if (!TryReadValue(args, ref index, out outputPath, out error))
                    {
                        options = default!;
                        return false;
                    }
                    break;
                case "--login-host":
                    liveOptionSeen = true;
                    if (!TryReadValue(args, ref index, out loginHost, out error))
                    {
                        options = default!;
                        return false;
                    }
                    break;
                case "--login-port":
                    liveOptionSeen = true;
                    if (!TryReadValue(args, ref index, out var portText, out error) ||
                        !int.TryParse(portText, NumberStyles.None, CultureInfo.InvariantCulture, out loginPort) ||
                        loginPort is < 1 or > ushort.MaxValue)
                    {
                        options = default!;
                        error = "--login-port 必须在 1..65535 范围内。";
                        return false;
                    }
                    break;
                case "--account":
                    liveOptionSeen = true;
                    if (!TryReadValue(args, ref index, out account, out error))
                    {
                        options = default!;
                        return false;
                    }
                    break;
                case "--password":
                    liveOptionSeen = true;
                    if (!TryReadValue(args, ref index, out password, out error))
                    {
                        options = default!;
                        return false;
                    }
                    break;
                case "--character":
                    liveOptionSeen = true;
                    if (!TryReadValue(args, ref index, out character, out error))
                    {
                        options = default!;
                        return false;
                    }
                    break;
                case "--server":
                    liveOptionSeen = true;
                    if (!TryReadValue(args, ref index, out serverName, out error))
                    {
                        options = default!;
                        return false;
                    }
                    break;
                case "--decision-interval-ms":
                    liveOptionSeen = true;
                    if (!TryReadValue(args, ref index, out var intervalText, out error) ||
                        !int.TryParse(intervalText, NumberStyles.None, CultureInfo.InvariantCulture, out decisionInterval) ||
                        decisionInterval is < 10 or > 60000)
                    {
                        options = default!;
                        error = "--decision-interval-ms 必须在 10..60000 范围内。";
                        return false;
                    }
                    break;
                case "--reconnect-max-attempts":
                    liveOptionSeen = true;
                    if (!TryReadValue(args, ref index, out var reconnectAttemptsText, out error) ||
                        !int.TryParse(reconnectAttemptsText, NumberStyles.None, CultureInfo.InvariantCulture, out reconnectMaxAttempts) ||
                        reconnectMaxAttempts is < 0 or > 100)
                    {
                        options = default!;
                        error = "--reconnect-max-attempts 必须在 0..100 范围内。";
                        return false;
                    }
                    break;
                case "--reconnect-base-delay-ms":
                    liveOptionSeen = true;
                    if (!TryReadValue(args, ref index, out var reconnectDelayText, out error) ||
                        !int.TryParse(reconnectDelayText, NumberStyles.None, CultureInfo.InvariantCulture, out reconnectBaseDelayMilliseconds) ||
                        reconnectBaseDelayMilliseconds is < 10 or > 60000)
                    {
                        options = default!;
                        error = "--reconnect-base-delay-ms 必须在 10..60000 范围内。";
                        return false;
                    }
                    break;                case "--connections":
                    liveOptionSeen = true;
                    if (!TryReadValue(args, ref index, out var connectionText, out error) ||
                        !int.TryParse(connectionText, NumberStyles.None, CultureInfo.InvariantCulture, out connectionCount) ||
                        connectionCount is < 1 or > ProtocolRobotFleetOptions.MaximumConnections)
                    {
                        options = default!;
                        error = $"--connections 必须在 1..{ProtocolRobotFleetOptions.MaximumConnections} 范围内。";
                        return false;
                    }
                    break;
                case "--start-index":
                    liveOptionSeen = true;
                    if (!TryReadValue(args, ref index, out var startIndexText, out error) ||
                        !int.TryParse(startIndexText, NumberStyles.None, CultureInfo.InvariantCulture, out startIndex) ||
                        startIndex < 0)
                    {
                        options = default!;
                        error = "--start-index 必须是非负 int。";
                        return false;
                    }
                    break;
                case "--startup-concurrency":
                    liveOptionSeen = true;
                    if (!TryReadValue(args, ref index, out var concurrencyText, out error) ||
                        !int.TryParse(concurrencyText, NumberStyles.None, CultureInfo.InvariantCulture, out startupConcurrency) ||
                        startupConcurrency is < 1 or > ProtocolRobotFleetOptions.MaximumStartupConcurrency)
                    {
                        options = default!;
                        error = $"--startup-concurrency 必须在 1..{ProtocolRobotFleetOptions.MaximumStartupConcurrency} 范围内。";
                        return false;
                    }
                    break;
                case "--max-connections":
                    liveOptionSeen = true;
                    if (!TryReadValue(args, ref index, out var maxConnectionsText, out error) ||
                        !int.TryParse(maxConnectionsText, NumberStyles.None, CultureInfo.InvariantCulture, out maxConnections) ||
                        maxConnections is < 1 or > ProtocolRobotFleetOptions.MaximumConnections)
                    {
                        options = default!;
                        error = $"--max-connections 必须在 1..{ProtocolRobotFleetOptions.MaximumConnections} 范围内。";
                        return false;
                    }
                    break;
                case "--login-rate":
                    liveOptionSeen = true;
                    if (!TryReadValue(args, ref index, out var loginRateText, out error) ||
                        !int.TryParse(loginRateText, NumberStyles.None, CultureInfo.InvariantCulture, out loginRate) ||
                        loginRate is < 1 or > ProtocolRobotFleetOptions.MaximumRatePerSecond)
                    {
                        options = default!;
                        error = $"--login-rate 必须在 1..{ProtocolRobotFleetOptions.MaximumRatePerSecond} 范围内。";
                        return false;
                    }
                    break;
                case "--action-rate":
                    liveOptionSeen = true;
                    if (!TryReadValue(args, ref index, out var actionRateText, out error) ||
                        !int.TryParse(actionRateText, NumberStyles.None, CultureInfo.InvariantCulture, out actionRate) ||
                        actionRate is < 1 or > ProtocolRobotFleetOptions.MaximumRatePerSecond)
                    {
                        options = default!;
                        error = $"--action-rate 必须在 1..{ProtocolRobotFleetOptions.MaximumRatePerSecond} 范围内。";
                        return false;
                    }
                    break;
                case "--queue-capacity":
                    liveOptionSeen = true;
                    if (!TryReadValue(args, ref index, out var queueCapacityText, out error) ||
                        !int.TryParse(queueCapacityText, NumberStyles.None, CultureInfo.InvariantCulture, out queueCapacity) ||
                        queueCapacity is < 1 or > ProtocolRobotFleetOptions.MaximumQueueCapacity)
                    {
                        options = default!;
                        error = $"--queue-capacity 必须在 1..{ProtocolRobotFleetOptions.MaximumQueueCapacity} 范围内。";
                        return false;
                    }
                    break;
                case "--shutdown-grace-seconds":
                    liveOptionSeen = true;
                    if (!TryReadValue(args, ref index, out var shutdownGraceText, out error) ||
                        !int.TryParse(shutdownGraceText, NumberStyles.None, CultureInfo.InvariantCulture, out shutdownGraceSeconds) ||
                        shutdownGraceSeconds is < 1 or > ProtocolRobotFleetOptions.MaximumShutdownGraceSeconds)
                    {
                        options = default!;
                        error = $"--shutdown-grace-seconds 必须在 1..{ProtocolRobotFleetOptions.MaximumShutdownGraceSeconds} 范围内。";
                        return false;
                    }
                    break;
                case "--duration-seconds":
                    liveOptionSeen = true;
                    if (!TryReadValue(args, ref index, out var durationText, out error) ||
                        !int.TryParse(durationText, NumberStyles.None, CultureInfo.InvariantCulture, out var parsedDuration) ||
                        parsedDuration is < 1 or > ProtocolRobotFleetOptions.MaximumDurationSeconds)
                    {
                        options = default!;
                        error = $"--duration-seconds 必须在 1..{ProtocolRobotFleetOptions.MaximumDurationSeconds} 范围内。";
                        return false;
                    }
                    durationSeconds = parsedDuration;
                    break;
                case "--robot-id":
                    if (!TryReadValue(args, ref index, out var robotIdText, out error) ||
                        !long.TryParse(robotIdText, NumberStyles.None, CultureInfo.InvariantCulture, out robotId) ||
                        robotId <= 0)
                    {
                        options = default!;
                        error = "--robot-id 必须是大于 0 的 long。";
                        return false;
                    }
                    break;
                case "--seed":
                    if (!TryReadValue(args, ref index, out var seedText, out error) ||
                        !uint.TryParse(seedText, NumberStyles.None, CultureInfo.InvariantCulture, out seed))
                    {
                        options = default!;
                        error = "--seed 必须是 uint。";
                        return false;
                    }
                    break;
                case "--repeat":
                    repeatSeen = true;
                    if (!TryReadValue(args, ref index, out var repeatText, out error) ||
                        !int.TryParse(repeatText, NumberStyles.None, CultureInfo.InvariantCulture, out repeat) ||
                        repeat is < 1 or > 100000)
                    {
                        options = default!;
                        error = "--repeat 必须在 1..100000 范围内。";
                        return false;
                    }
                    break;
                default:
                    options = default!;
                    error = $"未知参数：{args[index]}";
                    return false;
            }
        }

        int selectedModes = (live ? 1 : 0)
            + (replay ? 1 : 0)
            + (smoke ? 1 : 0)
            + (standby ? 1 : 0);
        if (selectedModes > 1)
        {
            options = default!;
            error = "--standby、--smoke、--replay 与 --live 互斥。";
            return false;
        }

        bool waitForShutdown = standby || selectedModes == 0;

        if (!live && liveOptionSeen)
        {
            options = default!;
            error = "登录、批量和网关参数只能与显式 --live 一起使用。";
            return false;
        }

        if (live && (!string.IsNullOrWhiteSpace(outputPath) || repeatSeen))
        {
            options = default!;
            error = "--live 不接受 --output 或 --repeat。";
            return false;
        }

        if (waitForShutdown && (!string.IsNullOrWhiteSpace(outputPath) || repeatSeen))
        {
            options = default!;
            error = "--output 与 --repeat 只能用于显式 --smoke 或 --replay。";
            return false;
        }

        if (live && (string.IsNullOrWhiteSpace(account) ||
                     string.IsNullOrWhiteSpace(password) ||
                     string.IsNullOrWhiteSpace(character)))
        {
            options = default!;
            error = "--live 必须同时提供 --account、--password 与 --character。";
            return false;
        }

        if (live && connectionCount > 1 && durationSeconds is null)
        {
            options = default!;
            error = "多个真实协议会话必须设置 --duration-seconds；无时长独立宿主仅允许单会话。";
            return false;
        }

        if (replayPath == "-")
        {
            replayPath = null;
        }

        try
        {
            var robot = new RobotConfiguration(new RobotIdentity(robotId), seed);
            ProtocolRobotFleetOptions? fleet = live
                ? new ProtocolRobotFleetOptions(
                    new ProtocolLoginOptions(
                        loginHost,
                        loginPort,
                        account!,
                        password!,
                        character!,
                        serverName,
                        decisionInterval,
                        ReconnectMaxAttempts: reconnectMaxAttempts,
                        ReconnectBaseDelayMilliseconds: reconnectBaseDelayMilliseconds),
                    connectionCount,
                    startIndex,
                    startupConcurrency,
                    durationSeconds)
                {
                    MaxConnections = maxConnections,
                    LoginRatePerSecond = loginRate,
                    ActionRatePerSecond = actionRate,
                    QueueCapacity = queueCapacity,
                    ShutdownGraceSeconds = shutdownGraceSeconds
                }
                : null;
            fleet?.Validate(robot);
            options = new RobotHostOptions(
                replayPath,
                outputPath,
                robot,
                repeat,
                UseBuiltInScenario: smoke,
                WaitForShutdown: waitForShutdown,
                showHelp,
                fleet);
            error = string.Empty;
            return true;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or OverflowException)
        {
            options = default!;
            error = $"真实协议宿主配置无效：{exception.Message}";
            return false;
        }
    }

    private static bool TryReadValue(
        string[] args,
        ref int index,
        out string value,
        out string error)
    {
        if (index + 1 >= args.Length || args[index + 1].StartsWith("--", StringComparison.Ordinal))
        {
            value = string.Empty;
            error = $"参数 {args[index]} 缺少值。";
            return false;
        }

        value = args[++index];
        error = string.Empty;
        return true;
    }
}
