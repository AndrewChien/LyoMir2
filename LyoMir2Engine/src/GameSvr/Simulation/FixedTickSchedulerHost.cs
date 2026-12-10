namespace GameSvr.Simulation;

internal static class FixedTickSchedulerFeature
{
    public static bool IsEnabled
    {
        get
        {
            var value = Environment.GetEnvironmentVariable("LYOMIR2_FIXED_TICK_SCHEDULER");
            return !string.Equals(value, "0", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(value, "false", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(value, "off", StringComparison.OrdinalIgnoreCase);
        }
    }
}

internal sealed class GameServerFixedTickSchedulerTelemetry : IFixedTickSchedulerTelemetry
{
    public static readonly GameServerFixedTickSchedulerTelemetry Instance = new();

    private GameServerFixedTickSchedulerTelemetry()
    {
    }

    public void RecordTick(TimeSpan schedulingLag, TimeSpan executionDuration, bool isCatchUp) =>
        GameServerMetrics.RecordSchedulerTick(schedulingLag, executionDuration, isCatchUp);

    public void RecordSkippedTicks(int count) =>
        GameServerMetrics.RecordSchedulerSkippedTicks(count);
}
