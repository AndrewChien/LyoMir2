using System.Text.Json;
using System.Text.Json.Serialization;
using AdminContracts;
using Robot.Core;

namespace RobotSvr.Host;

internal static class RobotSvrJson
{
    public static readonly RobotSvrJsonContext Replay = new(CreateReplayOptions());

    public static readonly RobotSvrJsonContext Telemetry = new(new JsonSerializerOptions(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    });

    private static JsonSerializerOptions CreateReplayOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            PropertyNameCaseInsensitive = true
        };
        options.Converters.Add(new JsonStringEnumConverter<RobotDecisionKind>(JsonNamingPolicy.CamelCase));
        return options;
    }
}

[JsonSerializable(typeof(ProtocolRobotTelemetryDocument))]
[JsonSerializable(typeof(RobotReplayFrame))]
[JsonSerializable(typeof(RobotCommandFrame))]
internal partial class RobotSvrJsonContext : JsonSerializerContext;
