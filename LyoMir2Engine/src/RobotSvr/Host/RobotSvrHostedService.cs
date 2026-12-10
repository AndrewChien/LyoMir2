using Microsoft.Extensions.Hosting;

namespace RobotSvr.Host;

public sealed class RobotSvrHostedService : BackgroundService
{
    private readonly RobotSvrHostContext _context;
    private readonly RobotSvrProcessState _processState;
    private readonly IHostApplicationLifetime _applicationLifetime;

    public RobotSvrHostedService(
        RobotSvrHostContext context,
        RobotSvrProcessState processState,
        IHostApplicationLifetime applicationLifetime)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _processState = processState ?? throw new ArgumentNullException(nameof(processState));
        _applicationLifetime = applicationLifetime ??
            throw new ArgumentNullException(nameof(applicationLifetime));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        int exitCode;
        try
        {
            exitCode = await RobotSvrApplication.ExecuteWorkloadAsync(
                _context,
                stoppingToken).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            await _context.Error.WriteLineAsync(
                $"RobotSvr HostedService 失败：{exception.Message}").ConfigureAwait(false);
            exitCode = 1;
        }
        _processState.TryComplete(exitCode);
        if (!_context.Options.WaitForShutdown)
        {
            _applicationLifetime.StopApplication();
        }
    }
}

public sealed class RobotSvrProcessState
{
    private readonly object _completionLock = new();
    private int _completed;
    private int _exitCode = 1;

    public bool IsCompleted => Volatile.Read(ref _completed) != 0;

    public int ExitCode => Volatile.Read(ref _exitCode);

    internal bool TryComplete(int exitCode)
    {
        using (var __lyoLockScope = Robot.Core.LockDiagnostics.Track(_completionLock, 86, "RobotSvr/Host/RobotSvrHostedService.cs :: _completionLock"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (_completed != 0)
                {
                    return false;
                }

                Volatile.Write(ref _exitCode, exitCode);
                Volatile.Write(ref _completed, 1);
                return true;
            }
        }
    }
}

public sealed record RobotSvrHostContext(
    RobotHostOptions Options,
    TextReader Input,
    TextWriter Output,
    TextWriter Error);
