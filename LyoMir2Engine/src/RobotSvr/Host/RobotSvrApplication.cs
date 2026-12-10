using System.Globalization;
using AdminContracts;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace RobotSvr.Host;

public static class RobotSvrApplication
{
    public static async Task<int> RunAsync(
        string[] args,
        TextReader input,
        TextWriter output,
        TextWriter error,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);

        if (!RobotHostOptions.TryParse(args, out RobotHostOptions options, out string parseError))
        {
            await error.WriteLineAsync(parseError).ConfigureAwait(false);
            await error.WriteLineAsync(RobotHostOptions.Usage).ConfigureAwait(false);
            return 2;
        }

        if (options.ShowHelp)
        {
            await output.WriteLineAsync(RobotHostOptions.Usage).ConfigureAwait(false);
            return 0;
        }

        using IHost host = CreateHost(options, input, output, error);
        RobotSvrProcessState processState = host.Services.GetRequiredService<RobotSvrProcessState>();
        try
        {
            await host.RunAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            if (processState.TryComplete(130))
            {
                await error.WriteLineAsync("RobotSvr 已取消。").ConfigureAwait(false);
            }
        }

        if (cancellationToken.IsCancellationRequested && processState.TryComplete(130))
        {
            await error.WriteLineAsync("RobotSvr 已取消。").ConfigureAwait(false);
        }

        return processState.ExitCode;
    }

    public static IHost CreateHost(
        RobotHostOptions options,
        TextReader input,
        TextWriter output,
        TextWriter error)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);

        HostApplicationBuilder builder = Microsoft.Extensions.Hosting.Host.CreateApplicationBuilder(
            new HostApplicationBuilderSettings
            {
                Args = [],
                EnvironmentName = Environments.Production
            });
        builder.Logging.ClearProviders();
        builder.Services.AddSingleton(new RobotSvrHostContext(options, input, output, error));
        builder.Services.AddSingleton<RobotSvrProcessState>();
        builder.Services.AddHostedService<RobotSvrHostedService>();
        return builder.Build();
    }

    internal static async Task<int> ExecuteWorkloadAsync(
        RobotSvrHostContext context,
        CancellationToken cancellationToken)
    {
        RobotHostOptions options = context.Options;
        TextReader source = context.Input;
        TextWriter destination = context.Output;
        bool disposeSource = false;
        bool disposeDestination = false;
        try
        {
            if (options.Live is not null)
            {
                return await RunLiveProtocolWorkloadAsync(context, options, cancellationToken)
                    .ConfigureAwait(false);
            }
            if (options.WaitForShutdown)
            {
                await context.Output.WriteLineAsync(
                    "RobotSvr 常驻服务已启动，当前未配置外部协议工作负载，正在等待停止信号。")
                    .ConfigureAwait(false);
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken).ConfigureAwait(false);
                return 0;
            }
            if (!string.IsNullOrWhiteSpace(options.ReplayPath))
            {
                source = new StreamReader(options.ReplayPath);
                disposeSource = true;
            }
            else if (options.UseBuiltInScenario)
            {
                source = new StringReader(RobotReplayScenarios.CreateSmokeJsonLines());
                disposeSource = true;
            }

            if (!string.IsNullOrWhiteSpace(options.OutputPath))
            {
                destination = new StreamWriter(options.OutputPath, append: false);
                disposeDestination = true;
            }

            var runner = new RobotReplayRunner(options.Robot);
            RobotReplaySummary summary = await runner.RunAsync(
                source,
                destination,
                options.RepeatCount,
                cancellationToken).ConfigureAwait(false);
            await destination.FlushAsync(cancellationToken).ConfigureAwait(false);
            await context.Error.WriteLineAsync(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"RobotSvr 完成：frames={summary.FrameCount}, decisions={summary.DecisionCount}, hash={summary.Sha256}"))
                .ConfigureAwait(false);
            return 0;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            await context.Error.WriteLineAsync("RobotSvr 已取消。").ConfigureAwait(false);
            return 130;
        }
        catch (Exception exception)
        {
            await context.Error.WriteLineAsync($"RobotSvr 失败：{exception.Message}").ConfigureAwait(false);
            return 1;
        }
        finally
        {
            if (disposeSource)
            {
                source.Dispose();
            }

            if (disposeDestination)
            {
                await destination.DisposeAsync().ConfigureAwait(false);
            }
        }
    }
    private static async Task<int> RunLiveProtocolWorkloadAsync(
        RobotSvrHostContext context,
        RobotHostOptions options,
        CancellationToken cancellationToken)
    {
        ProtocolRobotFleetOptions live = options.Live
            ?? throw new InvalidOperationException("缺少真实协议负载配置。");
        DateTimeOffset startedAtUtc = DateTimeOffset.UtcNow;
        var publisher = new ProtocolRobotTelemetryPublisher();
        var running = new ProtocolRobotTelemetryDocument
        {
            ProcessId = Environment.ProcessId,
            State = "Running",
            WorkloadKind = live.WorkloadKind.ToString(),
            StartedAtUtc = startedAtUtc,
            HeartbeatAtUtc = startedAtUtc,
            Endpoint = $"{live.LoginHost}:{live.LoginPort}",
            RequestedCount = live.ConnectionCount,
            MaxConnections = live.MaxConnections,
            LoginRatePerSecond = live.LoginRatePerSecond,
            ActionRatePerSecond = live.ActionRatePerSecond,
            QueueCapacity = live.QueueCapacity,
            ShutdownGraceSeconds = live.ShutdownGraceSeconds
        };

        await publisher.PublishAsync(running, cancellationToken).ConfigureAwait(false);
        using var heartbeatCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Task heartbeatTask = publisher.RunHeartbeatAsync(
            running,
            TimeSpan.FromSeconds(2),
            heartbeatCancellation.Token);

        try
        {
            await context.Output.WriteLineAsync(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"RobotSvr 真实协议模式：kind={live.WorkloadKind}, endpoint={live.LoginHost}:{live.LoginPort}, connections={live.ConnectionCount}, maxConnections={live.MaxConnections}, loginRate={live.LoginRatePerSecond}/s, actionRate={live.ActionRatePerSecond}/s, queueCapacity={live.QueueCapacity}, shutdownGrace={live.ShutdownGraceSeconds}s, telemetry={publisher.StatusFilePath}。"))
                .ConfigureAwait(false);

            var fleetRunner = new ProtocolRobotFleetRunner();
            ProtocolRobotFleetSummary fleet = await fleetRunner.RunAsync(
                live,
                options.Robot,
                cancellationToken).ConfigureAwait(false);

            await StopHeartbeatAsync(heartbeatCancellation, heartbeatTask).ConfigureAwait(false);
            DateTimeOffset finishedAtUtc = DateTimeOffset.UtcNow;
            string state = fleet.FailedCount == 0 && fleet.CanceledBeforeConnectCount == 0
                ? "Completed"
                : "Faulted";
            await publisher.PublishAsync(
                running with
                {
                    State = state,
                    HeartbeatAtUtc = finishedAtUtc,
                    FinishedAtUtc = finishedAtUtc,
                    ConnectedCount = fleet.ConnectedCount,
                    CompletedCount = fleet.CompletedCount,
                    FailedCount = fleet.FailedCount,
                    CanceledBeforeConnectCount = fleet.CanceledBeforeConnectCount,
                    CommandCount = fleet.CommandCount,
                    ElapsedMilliseconds = (long)fleet.Elapsed.TotalMilliseconds,
                    GracefulShutdownCompleted = fleet.GracefulShutdownCompleted,
                    PeakLoginQueueDepth = fleet.PeakLoginQueueDepth,
                    PeakActionQueueDepth = fleet.PeakActionQueueDepth,
                    ThrottledLoginCount = fleet.ThrottledLoginCount,
                    ThrottledActionCount = fleet.ThrottledActionCount,
                    LastError = fleet.Sessions.FirstOrDefault(static result => result.Failed)?.Error ?? string.Empty,
                    SessionFaults = fleet.Sessions
                        .Where(static result => result.Failed)
                        .Select(static result => new ProtocolRobotTelemetrySessionFaultDto
                        {
                            Ordinal = result.Ordinal,
                            RobotId = result.RobotId,
                            Account = result.Account,
                            Character = result.Character,
                            Error = result.Error ?? string.Empty
                        })
                        .ToArray()
                },
                CancellationToken.None).ConfigureAwait(false);

            await context.Output.WriteLineAsync(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"RobotSvr 真实协议完成：requested={fleet.RequestedCount}, connected={fleet.ConnectedCount}, completed={fleet.CompletedCount}, failed={fleet.FailedCount}, notStarted={fleet.CanceledBeforeConnectCount}, commands={fleet.CommandCount}, graceful={fleet.GracefulShutdownCompleted}, peakLoginQueue={fleet.PeakLoginQueueDepth}, peakActionQueue={fleet.PeakActionQueueDepth}, throttledLogins={fleet.ThrottledLoginCount}, throttledActions={fleet.ThrottledActionCount}, elapsedMs={fleet.Elapsed.TotalMilliseconds:F0}。"))
                .ConfigureAwait(false);

            foreach (ProtocolRobotSessionResult failed in fleet.Sessions.Where(static result => result.Failed))
            {
                await context.Error.WriteLineAsync(
                    $"RobotSvr 会话失败：ordinal={failed.Ordinal}, robotId={failed.RobotId}, account={failed.Account}, character={failed.Character}, error={failed.Error}")
                    .ConfigureAwait(false);
            }

            return state == "Completed" ? 0 : 1;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            await StopHeartbeatAsync(heartbeatCancellation, heartbeatTask).ConfigureAwait(false);
            DateTimeOffset finishedAtUtc = DateTimeOffset.UtcNow;
            await publisher.PublishAsync(
                running with
                {
                    State = "Canceled",
                    HeartbeatAtUtc = finishedAtUtc,
                    FinishedAtUtc = finishedAtUtc,
                    ElapsedMilliseconds = (long)(finishedAtUtc - startedAtUtc).TotalMilliseconds,
                    LastError = "RobotSvr 已取消。"
                },
                CancellationToken.None).ConfigureAwait(false);
            throw;
        }
        catch (Exception exception)
        {
            await StopHeartbeatAsync(heartbeatCancellation, heartbeatTask).ConfigureAwait(false);
            DateTimeOffset finishedAtUtc = DateTimeOffset.UtcNow;
            await publisher.PublishAsync(
                running with
                {
                    State = "Faulted",
                    HeartbeatAtUtc = finishedAtUtc,
                    FinishedAtUtc = finishedAtUtc,
                    ElapsedMilliseconds = (long)(finishedAtUtc - startedAtUtc).TotalMilliseconds,
                    FailedCount = 1,
                    LastError = exception.Message
                },
                CancellationToken.None).ConfigureAwait(false);
            throw;
        }
    }

    private static async Task StopHeartbeatAsync(
        CancellationTokenSource cancellation,
        Task heartbeatTask)
    {
        cancellation.Cancel();
        try
        {
            await heartbeatTask.ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
        }
    }
}
