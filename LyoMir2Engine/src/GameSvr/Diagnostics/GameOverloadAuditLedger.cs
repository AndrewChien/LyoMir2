using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using AdminContracts;
using Microsoft.Extensions.Hosting;

namespace GameSvr;

internal sealed record GameOverloadAuditOptions
{
    public string DirectoryPath { get; init; } = Path.Combine(
        AppContext.BaseDirectory,
        "App_Data",
        "OverloadAudit");

    public int QueueCapacity { get; init; } = 1024;

    public int RecentCapacity { get; init; } = 256;

    public long MaxFileBytes { get; init; } = 4L * 1024 * 1024;

    public int RetainedFileCount { get; init; } = 8;

    public static GameOverloadAuditOptions FromEnvironment()
    {
        string configuredDirectory = Environment.GetEnvironmentVariable("LYOMIR2_OVERLOAD_AUDIT_DIRECTORY");
        return new GameOverloadAuditOptions
        {
            DirectoryPath = string.IsNullOrWhiteSpace(configuredDirectory)
                ? Path.Combine(AppContext.BaseDirectory, "App_Data", "OverloadAudit")
                : Path.GetFullPath(configuredDirectory),
            QueueCapacity = ReadBoundedInt("LYOMIR2_OVERLOAD_AUDIT_QUEUE_CAPACITY", 1024, 16, 65_536),
            RecentCapacity = ReadBoundedInt("LYOMIR2_OVERLOAD_AUDIT_RECENT_CAPACITY", 256, 16, 4096),
            MaxFileBytes = ReadBoundedLong("LYOMIR2_OVERLOAD_AUDIT_FILE_BYTES", 4L * 1024 * 1024, 64 * 1024, 64L * 1024 * 1024),
            RetainedFileCount = ReadBoundedInt("LYOMIR2_OVERLOAD_AUDIT_FILE_COUNT", 8, 2, 64)
        };
    }

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(DirectoryPath)) throw new ArgumentException("审计目录不能为空。", nameof(DirectoryPath));
        if (QueueCapacity <= 0) throw new ArgumentOutOfRangeException(nameof(QueueCapacity));
        if (RecentCapacity <= 0) throw new ArgumentOutOfRangeException(nameof(RecentCapacity));
        if (MaxFileBytes <= 0) throw new ArgumentOutOfRangeException(nameof(MaxFileBytes));
        if (RetainedFileCount < 2) throw new ArgumentOutOfRangeException(nameof(RetainedFileCount));
    }

    private static int ReadBoundedInt(string name, int fallback, int minimum, int maximum) =>
        int.TryParse(Environment.GetEnvironmentVariable(name), out int value)
        && value >= minimum
        && value <= maximum
            ? value
            : fallback;

    private static long ReadBoundedLong(string name, long fallback, long minimum, long maximum) =>
        long.TryParse(Environment.GetEnvironmentVariable(name), out long value)
        && value >= minimum
        && value <= maximum
            ? value
            : fallback;
}

internal sealed class GameOverloadAuditLedger : BackgroundService
{
    private const string ActiveFileName = "overload-audit-current.jsonl";
    private static readonly Encoding Utf8NoBom = new UTF8Encoding(false, true);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = false
    };

    private readonly GameOverloadAuditOptions _options;
    private readonly Channel<GameServerOverloadAuditEventDto> _channel;
    private RecentState _recent = RecentState.Empty;
    private int _queueDepth;
    private int _loadedExisting;
    private long _sequence;
    private long _enqueued;
    private long _written;
    private long _dropped;
    private long _writeFailures;
    private long _malformedRecords;
    private long _lastWriteUtcTicks;
    private long _lastFailureUtcTicks;
    private string _lastFailure = string.Empty;

    public GameOverloadAuditLedger()
        : this(GameOverloadAuditOptions.FromEnvironment())
    {
    }

    internal GameOverloadAuditLedger(GameOverloadAuditOptions options)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _options.Validate();
        _channel = Channel.CreateBounded<GameServerOverloadAuditEventDto>(new BoundedChannelOptions(_options.QueueCapacity)
        {
            SingleReader = true,
            SingleWriter = false,
            FullMode = BoundedChannelFullMode.Wait,
            AllowSynchronousContinuations = false
        });
    }

    public GameServerOverloadAuditEventDto CreateEvent(
        string stage,
        long version,
        GameOverloadLevel before,
        GameOverloadLevel after,
        long worldTick,
        string reason,
        IReadOnlyList<string> signals,
        GameServerOverloadActionsDto appliedActions = null)
    {
        long sequence = Interlocked.Increment(ref _sequence);
        DateTimeOffset now = DateTimeOffset.UtcNow;
        return new GameServerOverloadAuditEventDto
        {
            EventId = $"{now:yyyyMMddHHmmssfffffff}-{Environment.ProcessId}-{sequence}",
            Sequence = sequence,
            OccurredAtUtc = now,
            ProcessId = Environment.ProcessId,
            Stage = stage,
            Version = version,
            BeforeLevel = (int)before,
            BeforeState = GameOverloadProtection.StateKey(before),
            AfterLevel = (int)after,
            AfterState = GameOverloadProtection.StateKey(after),
            Recovery = after < before,
            WorldTick = worldTick,
            Reason = reason ?? string.Empty,
            Signals = signals ?? Array.Empty<string>(),
            AppliedActions = appliedActions
        };
    }

    public bool TryEnqueue(GameServerOverloadAuditEventDto auditEvent)
    {
        ArgumentNullException.ThrowIfNull(auditEvent);
        Interlocked.Increment(ref _queueDepth);
        if (_channel.Writer.TryWrite(auditEvent))
        {
            Interlocked.Increment(ref _enqueued);
            return true;
        }

        Interlocked.Decrement(ref _queueDepth);
        Interlocked.Increment(ref _dropped);
        return false;
    }

    public GameServerOverloadAuditSnapshotDto GetSnapshot(int take)
    {
        RecentState recent = Volatile.Read(ref _recent);
        int count = Math.Clamp(take, 1, _options.RecentCapacity);
        GameServerOverloadAuditEventDto[] items = recent.Items
            .Reverse()
            .Take(count)
            .ToArray();
        long failures = Interlocked.Read(ref _writeFailures);
        long dropped = Interlocked.Read(ref _dropped);
        long malformed = Interlocked.Read(ref _malformedRecords);
        return new GameServerOverloadAuditSnapshotDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            Status = Volatile.Read(ref _loadedExisting) == 0
                ? "Starting"
                : failures > 0 || dropped > 0 || malformed > 0
                    ? "Degraded"
                    : "Ready",
            LoadedExistingRecords = Volatile.Read(ref _loadedExisting) != 0,
            QueueCapacity = _options.QueueCapacity,
            QueueDepth = Math.Max(0, Volatile.Read(ref _queueDepth)),
            MaxFileBytes = _options.MaxFileBytes,
            RetainedFileCount = _options.RetainedFileCount,
            ActiveFileBytes = GetActiveFileBytes(),
            EnqueuedTotal = Interlocked.Read(ref _enqueued),
            WrittenTotal = Interlocked.Read(ref _written),
            DroppedTotal = dropped,
            WriteFailuresTotal = failures,
            MalformedRecordsTotal = malformed,
            LastWriteAtUtc = ToDateTimeOffset(Interlocked.Read(ref _lastWriteUtcTicks)),
            LastFailureAtUtc = ToDateTimeOffset(Interlocked.Read(ref _lastFailureUtcTicks)),
            LastFailure = Volatile.Read(ref _lastFailure) ?? string.Empty,
            Items = items
        };
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        LoadExistingRecords();
        Volatile.Write(ref _loadedExisting, 1);
        try
        {
            while (await _channel.Reader.WaitToReadAsync(stoppingToken).ConfigureAwait(false))
            {
                while (_channel.Reader.TryRead(out GameServerOverloadAuditEventDto auditEvent))
                {
                    Interlocked.Decrement(ref _queueDepth);
                    WriteOne(auditEvent);
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
        finally
        {
            while (_channel.Reader.TryRead(out GameServerOverloadAuditEventDto auditEvent))
            {
                Interlocked.Decrement(ref _queueDepth);
                WriteOne(auditEvent);
            }
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _channel.Writer.TryComplete();
        await base.StopAsync(cancellationToken).ConfigureAwait(false);
    }

    private void WriteOne(GameServerOverloadAuditEventDto auditEvent)
    {
        try
        {
            Directory.CreateDirectory(_options.DirectoryPath);
            byte[] payload = Utf8NoBom.GetBytes(JsonSerializer.Serialize(auditEvent, JsonOptions) + "\n");
            string activePath = ActivePath();
            long currentLength = File.Exists(activePath) ? new FileInfo(activePath).Length : 0;
            if (currentLength > 0 && currentLength + payload.Length > _options.MaxFileBytes)
            {
                RotateFiles(activePath);
            }

            using var stream = new FileStream(
                activePath,
                FileMode.Append,
                FileAccess.Write,
                FileShare.Read,
                bufferSize: 4096,
                FileOptions.WriteThrough);
            stream.Write(payload);
            stream.Flush(flushToDisk: true);
            Interlocked.Increment(ref _written);
            Interlocked.Exchange(ref _lastWriteUtcTicks, DateTimeOffset.UtcNow.UtcDateTime.Ticks);
            PublishRecent(auditEvent);
        }
        catch (Exception exception)
        {
            Interlocked.Increment(ref _writeFailures);
            Interlocked.Exchange(ref _lastFailureUtcTicks, DateTimeOffset.UtcNow.UtcDateTime.Ticks);
            Volatile.Write(ref _lastFailure, exception.GetType().Name + ": " + exception.Message);
        }
    }

    private void LoadExistingRecords()
    {
        try
        {
            Directory.CreateDirectory(_options.DirectoryPath);
            var loaded = new List<GameServerOverloadAuditEventDto>(_options.RecentCapacity);
            foreach (string path in EnumerateFilesOldestFirst())
            {
                if (!File.Exists(path))
                {
                    continue;
                }

                foreach (string line in File.ReadLines(path, Utf8NoBom))
                {
                    if (string.IsNullOrWhiteSpace(line))
                    {
                        continue;
                    }

                    try
                    {
                        GameServerOverloadAuditEventDto item = JsonSerializer.Deserialize<GameServerOverloadAuditEventDto>(line, JsonOptions);
                        if (item == null)
                        {
                            Interlocked.Increment(ref _malformedRecords);
                            continue;
                        }

                        loaded.Add(item);
                        if (loaded.Count > _options.RecentCapacity)
                        {
                            loaded.RemoveAt(0);
                        }
                        if (item.ProcessId == Environment.ProcessId)
                        {
                            UpdateMaximum(ref _sequence, item.Sequence);
                        }
                    }
                    catch (JsonException)
                    {
                        Interlocked.Increment(ref _malformedRecords);
                    }
                }
            }

            Volatile.Write(ref _recent, new RecentState(loaded.ToArray()));
        }
        catch (Exception exception)
        {
            Interlocked.Increment(ref _writeFailures);
            Interlocked.Exchange(ref _lastFailureUtcTicks, DateTimeOffset.UtcNow.UtcDateTime.Ticks);
            Volatile.Write(ref _lastFailure, exception.GetType().Name + ": " + exception.Message);
        }
    }

    private void PublishRecent(GameServerOverloadAuditEventDto auditEvent)
    {
        GameServerOverloadAuditEventDto[] current = Volatile.Read(ref _recent).Items;
        int retained = Math.Min(current.Length, _options.RecentCapacity - 1);
        var next = new GameServerOverloadAuditEventDto[retained + 1];
        if (retained > 0)
        {
            Array.Copy(current, current.Length - retained, next, 0, retained);
        }
        next[^1] = auditEvent;
        Volatile.Write(ref _recent, new RecentState(next));
    }

    private void RotateFiles(string activePath)
    {
        int archiveCount = _options.RetainedFileCount - 1;
        string oldest = ArchivePath(archiveCount);
        if (File.Exists(oldest))
        {
            File.Delete(oldest);
        }

        for (int index = archiveCount - 1; index >= 1; index--)
        {
            string source = ArchivePath(index);
            if (File.Exists(source))
            {
                File.Move(source, ArchivePath(index + 1), overwrite: true);
            }
        }

        if (File.Exists(activePath))
        {
            File.Move(activePath, ArchivePath(1), overwrite: true);
        }
    }

    private IEnumerable<string> EnumerateFilesOldestFirst()
    {
        for (int index = _options.RetainedFileCount - 1; index >= 1; index--)
        {
            yield return ArchivePath(index);
        }
        yield return ActivePath();
    }

    private long GetActiveFileBytes()
    {
        try
        {
            string path = ActivePath();
            return File.Exists(path) ? new FileInfo(path).Length : 0;
        }
        catch
        {
            return 0;
        }
    }

    private string ActivePath() => Path.Combine(_options.DirectoryPath, ActiveFileName);

    private string ArchivePath(int index) => Path.Combine(
        _options.DirectoryPath,
        $"overload-audit-{index:D3}.jsonl");

    private static DateTimeOffset? ToDateTimeOffset(long utcTicks) =>
        utcTicks > 0 ? new DateTimeOffset(utcTicks, TimeSpan.Zero) : null;

    private static void UpdateMaximum(ref long target, long candidate)
    {
        long current = Volatile.Read(ref target);
        while (candidate > current)
        {
            long observed = Interlocked.CompareExchange(ref target, candidate, current);
            if (observed == current)
            {
                return;
            }
            current = observed;
        }
    }

    private sealed record RecentState(GameServerOverloadAuditEventDto[] Items)
    {
        public static RecentState Empty { get; } = new(Array.Empty<GameServerOverloadAuditEventDto>());
    }
}
