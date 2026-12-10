using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Robot.Core;
using Robot.ProtocolAdapter;

namespace RobotSvr.Host;

public sealed class RobotReplayRunner
{
    private readonly RobotConfiguration _configuration;

    public RobotReplayRunner(RobotConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        configuration.Validate();
        _configuration = configuration with { };
    }

    public async Task<RobotReplaySummary> RunAsync(
        TextReader source,
        TextWriter destination,
        int repeatCount,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentOutOfRangeException.ThrowIfLessThan(repeatCount, 1);

        var frames = await ReadFramesAsync(source, cancellationToken).ConfigureAwait(false);
        if (frames.Count == 0)
        {
            throw new InvalidDataException("回放输入不包含有效观察帧。");
        }

        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        long decisionCount = 0;
        for (var repetition = 0; repetition < repeatCount; repetition++)
        {
            var configuration = new RobotConfiguration(
                new RobotIdentity(checked(_configuration.Identity.Value + repetition)),
                unchecked(_configuration.RandomSeed + (uint)repetition),
                _configuration.Behavior);
            var runtime = new RobotRuntime(configuration);
            runtime.Start();
            var adapter = new ProtocolRobotDecisionAdapter(runtime);
            foreach (var frame in frames)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var observation = frame.ToObservation();
                var command = adapter.Decide(observation);
                var output = new RobotCommandFrame(
                    frame.Tick,
                    command.Kind,
                    command.TargetObjectId,
                    command.DestinationX,
                    command.DestinationY,
                    command.InventorySlot);
                var json = JsonSerializer.Serialize(output, RobotSvrJson.Replay.RobotCommandFrame);
                await destination.WriteLineAsync(json.AsMemory(), cancellationToken).ConfigureAwait(false);
                hash.AppendData(Encoding.UTF8.GetBytes(json));
                hash.AppendData("\n"u8);
                decisionCount++;
            }
        }

        return new RobotReplaySummary(
            frames.Count,
            decisionCount,
            Convert.ToHexString(hash.GetHashAndReset()));
    }

    private static async Task<List<RobotReplayFrame>> ReadFramesAsync(
        TextReader source,
        CancellationToken cancellationToken)
    {
        var frames = new List<RobotReplayFrame>();
        var lineNumber = 0;
        while (await source.ReadLineAsync(cancellationToken).ConfigureAwait(false) is { } line)
        {
            lineNumber++;
            if (string.IsNullOrWhiteSpace(line) || line.AsSpan().TrimStart().StartsWith("#", StringComparison.Ordinal))
            {
                continue;
            }

            try
            {
                frames.Add(JsonSerializer.Deserialize(
                    line,
                    RobotSvrJson.Replay.RobotReplayFrame) ??
                    throw new JsonException("结果为空"));
            }
            catch (JsonException exception)
            {
                throw new InvalidDataException($"第 {lineNumber} 行不是有效 RobotReplayFrame JSON。", exception);
            }
        }

        return frames;
    }
}
