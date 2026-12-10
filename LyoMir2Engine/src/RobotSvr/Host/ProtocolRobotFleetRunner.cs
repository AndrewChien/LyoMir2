using System.Diagnostics;
using Robot.Core;

namespace RobotSvr.Host;

public sealed class ProtocolRobotFleetRunner
{
    private readonly IProtocolRobotSessionConnector _connector;

    public ProtocolRobotFleetRunner(IProtocolRobotSessionConnector? connector = null)
    {
        _connector = connector ?? new ProtocolRobotSessionConnector();
    }

    public async Task<ProtocolRobotFleetSummary> RunAsync(
        ProtocolRobotFleetOptions options,
        RobotConfiguration baseConfiguration,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(baseConfiguration);
        options.Validate(baseConfiguration);

        var stopwatch = Stopwatch.StartNew();
        using var workloadStop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        using var schedulerStop = new CancellationTokenSource();
        using var schedulerAbort = new CancellationTokenSource();
        using var admissionAbort = new CancellationTokenSource();
        using var sessionAbort = new CancellationTokenSource();
        if (options.DurationSeconds is not null)
        {
            workloadStop.CancelAfter(TimeSpan.FromSeconds(options.DurationSeconds.Value));
        }

        var admission = new ProtocolRobotLoginAdmission(
            _connector,
            Math.Min(options.StartupConcurrency, options.MaxConnections),
            options.LoginRatePerSecond,
            options.QueueCapacity);
        var scheduler = new ProtocolRobotFleetScheduler(
            options.LoginTemplate.DecisionIntervalMilliseconds,
            options.ActionRatePerSecond,
            options.QueueCapacity);
        Task admissionTask = admission.RunAsync(workloadStop.Token, admissionAbort.Token);
        Task schedulerTask = scheduler.RunAsync(schedulerStop.Token, schedulerAbort.Token);
        var tasks = new Task<ProtocolRobotSessionResult>[options.ConnectionCount];
        for (var ordinal = 0; ordinal < tasks.Length; ordinal++)
        {
            int capturedOrdinal = ordinal;
            tasks[ordinal] = RunSessionAsync(
                capturedOrdinal,
                options,
                baseConfiguration,
                admission,
                scheduler,
                workloadStop.Token,
                sessionAbort.Token,
                cancellationToken);
        }

        Task<ProtocolRobotSessionResult[]> allSessions = Task.WhenAll(tasks);
        Task workloadEnded = Task.Delay(Timeout.InfiniteTimeSpan, workloadStop.Token);
        bool gracefulShutdownCompleted;
        ProtocolRobotSessionResult[] sessions;
        try
        {
            Task first = await Task.WhenAny(allSessions, workloadEnded).ConfigureAwait(false);
            gracefulShutdownCompleted = await ShutdownInfrastructureAsync(
                options,
                admission,
                admissionTask,
                schedulerStop,
                schedulerAbort,
                schedulerTask,
                admissionAbort).ConfigureAwait(false);
            sessionAbort.Cancel();
            sessions = await allSessions.ConfigureAwait(false);
            if (ReferenceEquals(first, workloadEnded))
            {
                cancellationToken.ThrowIfCancellationRequested();
            }
        }
        finally
        {
            admission.Complete();
            schedulerStop.Cancel();
            schedulerAbort.Cancel();
            admissionAbort.Cancel();
            sessionAbort.Cancel();
            await ObserveShutdownAsync(admissionTask).ConfigureAwait(false);
            await ObserveShutdownAsync(schedulerTask).ConfigureAwait(false);
        }

        stopwatch.Stop();
        return new ProtocolRobotFleetSummary(
            options.WorkloadKind,
            options.ConnectionCount,
            sessions.Count(static result => result.Connected),
            sessions.Count(static result => result.Completed),
            sessions.Count(static result => result.Failed),
            sessions.Count(static result => result.CanceledBeforeConnect),
            sessions.Sum(static result => result.CommandCount),
            stopwatch.Elapsed,
            Array.AsReadOnly(sessions))
        {
            GracefulShutdownCompleted = gracefulShutdownCompleted,
            PeakLoginQueueDepth = admission.PeakQueueDepth,
            PeakActionQueueDepth = scheduler.PeakQueueDepth,
            ThrottledLoginCount = admission.ThrottledLoginCount,
            ThrottledActionCount = scheduler.ThrottledActionCount
        };
    }

    private async Task<ProtocolRobotSessionResult> RunSessionAsync(
        int ordinal,
        ProtocolRobotFleetOptions options,
        RobotConfiguration baseConfiguration,
        ProtocolRobotLoginAdmission admission,
        ProtocolRobotFleetScheduler scheduler,
        CancellationToken workloadCancellation,
        CancellationToken sessionAbort,
        CancellationToken callerCancellation)
    {
        var stopwatch = Stopwatch.StartNew();
        ProtocolLoginOptions login = options.CreateLoginOptions(ordinal);
        RobotConfiguration configuration = CreateConfiguration(baseConfiguration, options.StartIndex, ordinal);
        IProtocolRobotSession? session = null;
        try
        {
            session = await admission.ConnectAsync(login, configuration, workloadCancellation)
                .ConfigureAwait(false);

            using var sessionCancellation =
                CancellationTokenSource.CreateLinkedTokenSource(sessionAbort);
            await using ProtocolRobotFleetScheduler.ProtocolRobotFleetRegistration registration =
                scheduler.Register(session);
            Task receive = session.RunReceiveAsync(sessionCancellation.Token);
            Task<Exception> decisionFailureTask = registration.Failure;
            Task completed = await Task.WhenAny(receive, decisionFailureTask).ConfigureAwait(false);
            if (ReferenceEquals(completed, decisionFailureTask))
            {
                Exception decisionFailure = await decisionFailureTask.ConfigureAwait(false);
                sessionCancellation.Cancel();
                await ObserveReceiveShutdownAsync(receive).ConfigureAwait(false);
                throw new InvalidOperationException(
                    $"机器人 {configuration.Identity.Value} 的共享决策调度失败：{decisionFailure.Message}",
                    decisionFailure);
            }

            await receive.ConfigureAwait(false);
            return CreateResult(connected: true, canceledBeforeConnect: false, error: null);
        }
        catch (OperationCanceledException) when (!callerCancellation.IsCancellationRequested && workloadCancellation.IsCancellationRequested)
        {
            return CreateResult(
                connected: session is not null,
                canceledBeforeConnect: session is null,
                error: null);
        }
        catch (OperationCanceledException exception) when (!callerCancellation.IsCancellationRequested)
        {
            return CreateResult(
                connected: session is not null,
                canceledBeforeConnect: false,
                error: string.IsNullOrWhiteSpace(exception.Message)
                    ? "会话在工作负载结束前被取消。"
                    : exception.Message);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return CreateResult(
                connected: session is not null,
                canceledBeforeConnect: false,
                error: exception.Message);
        }
        finally
        {
            if (session is not null)
            {
                await session.DisposeAsync().ConfigureAwait(false);
            }
        }

        ProtocolRobotSessionResult CreateResult(bool connected, bool canceledBeforeConnect, string? error)
        {
            stopwatch.Stop();
            return new ProtocolRobotSessionResult(
                ordinal,
                configuration.Identity.Value,
                login.Account,
                login.Character,
                connected,
                canceledBeforeConnect,
                session?.CommandCount ?? 0,
                stopwatch.Elapsed,
                error);
        }
    }

    private static RobotConfiguration CreateConfiguration(
        RobotConfiguration baseConfiguration,
        int startIndex,
        int ordinal)
    {
        long offset = checked((long)startIndex + ordinal);
        long robotId = checked(baseConfiguration.Identity.Value + offset);
        uint seed = unchecked(baseConfiguration.RandomSeed + (uint)offset);
        return baseConfiguration.CreateForIdentity(new RobotIdentity(robotId), seed);
    }

    private static async Task<bool> ShutdownInfrastructureAsync(
        ProtocolRobotFleetOptions options,
        ProtocolRobotLoginAdmission admission,
        Task admissionTask,
        CancellationTokenSource schedulerStop,
        CancellationTokenSource schedulerAbort,
        Task schedulerTask,
        CancellationTokenSource admissionAbort)
    {
        admission.Complete();
        schedulerStop.Cancel();
        Task infrastructure = Task.WhenAll(admissionTask, schedulerTask);
        using var grace = new CancellationTokenSource(
            TimeSpan.FromSeconds(options.ShutdownGraceSeconds));
        Task completed = await Task.WhenAny(
            infrastructure,
            Task.Delay(Timeout.InfiniteTimeSpan, grace.Token)).ConfigureAwait(false);
        if (ReferenceEquals(completed, infrastructure))
        {
            await infrastructure.ConfigureAwait(false);
            return true;
        }

        schedulerAbort.Cancel();
        admissionAbort.Cancel();
        await ObserveShutdownAsync(infrastructure).ConfigureAwait(false);
        return false;
    }

    private static async Task ObserveShutdownAsync(Task task)
    {
        try
        {
            await task.ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
        }
    }

    private static async Task ObserveReceiveShutdownAsync(Task receiveTask)
    {
        try
        {
            await receiveTask.ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
        }
        catch
        {
        }
    }
}
