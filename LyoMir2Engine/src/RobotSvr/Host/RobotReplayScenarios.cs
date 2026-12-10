using System.Text.Json;
using Robot.Core;

namespace RobotSvr.Host;

internal static class RobotReplayScenarios
{
    public static string CreateSmokeJsonLines()
    {
        var frames = new[]
        {
            Frame(10, 30, 2, 4, [new RobotVisibleActor(101, 12, 10, true, true)]),
            Frame(11, 70, 1, 4, [new RobotVisibleActor(101, 11, 10, true, true)]),
            Frame(12, 80, 1, 4, items: [new RobotVisibleItem(501, 10, 11, true)]),
            Frame(13, 80, 1, 4)
        };
        return string.Join(
            Environment.NewLine,
            frames.Select(frame => JsonSerializer.Serialize(frame, RobotSvrJson.Replay.RobotReplayFrame)));
    }

    private static RobotReplayFrame Frame(
        long tick,
        int health,
        int healthItems,
        int itemSlot,
        RobotVisibleActor[]? actors = null,
        RobotVisibleItem[]? items = null) =>
        new(
            tick,
            new RobotSelfState(10, 10, health, 100, healthItems, itemSlot, true, true),
            actors,
            items);
}
