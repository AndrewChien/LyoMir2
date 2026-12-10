using Robot.Core;

namespace RobotSvr.Host;

public interface IProtocolRobotSession : IAsyncDisposable
{
    long CommandCount { get; }

    Task RunReceiveAsync(CancellationToken cancellationToken = default);

    Task<bool> RunDecisionOnceAsync(CancellationToken cancellationToken = default);
}

public interface IProtocolRobotSessionConnector
{
    Task<IProtocolRobotSession> ConnectAsync(
        ProtocolLoginOptions login,
        RobotConfiguration configuration,
        CancellationToken cancellationToken = default);
}

public sealed class ProtocolRobotSessionConnector : IProtocolRobotSessionConnector
{
    public async Task<IProtocolRobotSession> ConnectAsync(
        ProtocolLoginOptions login,
        RobotConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        return await ResilientProtocolRobotSession.ConnectAsync(login, configuration, cancellationToken)
            .ConfigureAwait(false);
    }
}
