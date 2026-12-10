namespace Robot.GameSvrAdapter;

public sealed class RobotCoreAuthorityMetrics
{
    private long _decisions;
    private long _commandsAccepted;
    private long _commandsRejected;

    public void RecordDecision() => Interlocked.Increment(ref _decisions);

    public void RecordCommand(bool accepted)
    {
        if (accepted)
        {
            Interlocked.Increment(ref _commandsAccepted);
        }
        else
        {
            Interlocked.Increment(ref _commandsRejected);
        }
    }

    public RobotCoreAuthorityMetricSnapshot Snapshot() =>
        new(
            Interlocked.Read(ref _decisions),
            Interlocked.Read(ref _commandsAccepted),
            Interlocked.Read(ref _commandsRejected));
}

public readonly record struct RobotCoreAuthorityMetricSnapshot(
    long Decisions,
    long CommandsAccepted,
    long CommandsRejected);
