using System.Text.Json;
using AdminContracts;

namespace RobotSvr.Host;

public sealed class ProtocolRobotTelemetryPublisher
{
    private readonly string _statusFilePath;
    private readonly SemaphoreSlim _writeLock = new(1, 1);

    public ProtocolRobotTelemetryPublisher(string? statusFilePath = null)
    {
        _statusFilePath = ProtocolRobotTelemetryContract.ResolveStatusFilePath(statusFilePath);
    }

    public string StatusFilePath => _statusFilePath;

    public async Task PublishAsync(
        ProtocolRobotTelemetryDocument document,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        byte[] payload = JsonSerializer.SerializeToUtf8Bytes(
            document,
            RobotSvrJson.Telemetry.ProtocolRobotTelemetryDocument);
        string? directory = Path.GetDirectoryName(_statusFilePath);
        if (string.IsNullOrWhiteSpace(directory))
        {
            throw new InvalidOperationException("协议机器人遥测文件缺少有效目录。");
        }

        Directory.CreateDirectory(directory);
        string temporaryPath = Path.Combine(
            directory,
            $".{Path.GetFileName(_statusFilePath)}.{Environment.ProcessId}.{Guid.NewGuid():N}.tmp");

        await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            try
            {
                await using (var stream = new FileStream(
                    temporaryPath,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None,
                    bufferSize: 16 * 1024,
                    FileOptions.Asynchronous | FileOptions.WriteThrough))
                {
                    await stream.WriteAsync(payload, cancellationToken).ConfigureAwait(false);
                    await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
                    stream.Flush(flushToDisk: true);
                }

                File.Move(temporaryPath, _statusFilePath, overwrite: true);
            }
            finally
            {
                if (File.Exists(temporaryPath))
                {
                    File.Delete(temporaryPath);
                }
            }
        }
        finally
        {
            _writeLock.Release();
        }
    }

    public async Task RunHeartbeatAsync(
        ProtocolRobotTelemetryDocument runningDocument,
        TimeSpan interval,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(runningDocument);
        if (interval < TimeSpan.FromMilliseconds(250))
        {
            throw new ArgumentOutOfRangeException(nameof(interval));
        }

        using var timer = new PeriodicTimer(interval);
        while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false))
        {
            await PublishAsync(
                runningDocument with { HeartbeatAtUtc = DateTimeOffset.UtcNow },
                cancellationToken).ConfigureAwait(false);
        }
    }
}
