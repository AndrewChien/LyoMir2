using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text.Json;
using GameSvr;
using Robot.Core;
using RobotSvr.Host;

namespace Performance.LoadTests.Capacity;

internal static class CapacityMemoryWorkerCommand
{
    public static async Task<int> RunAsync(string[] args)
    {
        string? profileId = ReadOption(args, "--capacity-memory-worker");
        if (profileId is null)
        {
            return -1;
        }

        string outputPath = RequireOption(args, "--output");
        int count = ReadPositiveIntOption(args, "--count");
        CapacityMemoryWorkerResult result;
        try
        {
            EnsureProbeConfigurationFiles();
            result = await CapacityMemoryProbe.MeasureAsync(profileId, count).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            result = new CapacityMemoryWorkerResult(
                SchemaVersion: 1,
                profileId,
                count,
                ManagedBytesBefore: 0,
                ManagedBytesAfter: 0,
                PrivateBytesBefore: 0,
                PrivateBytesAfter: 0,
                ThreadCountBefore: 0,
                ThreadCountAfter: 0,
                Checksum: 0,
                Passed: false,
                Failure: ex.ToString());
        }

        string fullPath = Path.GetFullPath(outputPath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath) ?? Environment.CurrentDirectory);
        await File.WriteAllTextAsync(
            fullPath,
            JsonSerializer.Serialize(
                result,
                CapacityModelReport.CapacityModelJsonContext.Default.CapacityMemoryWorkerResult)
                + "\n",
            new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false)).ConfigureAwait(false);
        return result.Passed ? 0 : 3;
    }

    private static void EnsureProbeConfigurationFiles()
    {
        string[] names = ["Server.conf", "Command.conf", "String.conf", "Exps.conf", "Global.conf"];
        foreach (string name in names)
        {
            string path = Path.Combine(AppContext.BaseDirectory, name);
            if (!File.Exists(path) || new FileInfo(path).Length == 0)
            {
                File.WriteAllText(
                    path,
                    "[CapacityProbe]\r\nEnabled=1\r\n",
                    new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            }
        }
    }

    private static string RequireOption(string[] args, string name) =>
        ReadOption(args, name) ?? throw new ArgumentException($"Missing {name}.", name);

    private static int ReadPositiveIntOption(string[] args, string name)
    {
        string value = RequireOption(args, name);
        if (!int.TryParse(value, System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture, out int parsed)
            || parsed <= 0)
        {
            throw new ArgumentException($"{name} must be a positive integer.", name);
        }

        return parsed;
    }

    private static string? ReadOption(string[] args, string name)
    {
        int index = Array.FindIndex(args, item => item.Equals(name, StringComparison.OrdinalIgnoreCase));
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }
}

internal static class CapacityMemoryProbe
{
    private const int WarmupCount = 8;

    public static async Task<CapacityMemoryWorkerResult> MeasureAsync(string profileId, int sessionCount)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(profileId);
        ArgumentOutOfRangeException.ThrowIfLessThan(sessionCount, 1);
        await using (ICapacityMemoryRoot warmup = CreateRoot(profileId, WarmupCount))
        {
            _ = warmup.Checksum;
        }

        ForceCollection();
        using Process process = Process.GetCurrentProcess();
        Refresh(process);
        long managedBefore = GC.GetTotalMemory(forceFullCollection: true);
        Refresh(process);
        long privateBefore = process.PrivateMemorySize64;
        int threadCountBefore = process.Threads.Count;

        await using ICapacityMemoryRoot root = CreateRoot(profileId, sessionCount);
        ForceCollection();
        long managedAfter = GC.GetTotalMemory(forceFullCollection: true);
        Refresh(process);
        long privateAfter = process.PrivateMemorySize64;
        int threadCountAfter = process.Threads.Count;
        long checksum = root.Checksum;
        GC.KeepAlive(root);

        bool passed = managedAfter > managedBefore && checksum != 0;
        return new CapacityMemoryWorkerResult(
            SchemaVersion: 1,
            profileId,
            sessionCount,
            managedBefore,
            managedAfter,
            privateBefore,
            privateAfter,
            threadCountBefore,
            threadCountAfter,
            checksum,
            passed,
            passed ? null : "The retained managed-memory delta or root checksum was not positive.");
    }

    private static ICapacityMemoryRoot CreateRoot(string profileId, int count) => profileId switch
    {
        CapacityMemoryProfiles.HumanPlayer => ObjectCapacityMemoryRoot<TPlayObject>.Create(
            count,
            static () => new TPlayObject()),
        CapacityMemoryProfiles.InProcessRobot => ObjectCapacityMemoryRoot<RobotPlayObject>.Create(
            count,
            static () => new RobotPlayObject()),
        CapacityMemoryProfiles.ProtocolRobot => new ProtocolRobotCapacityMemoryRoot(count),
        _ => throw new ArgumentOutOfRangeException(nameof(profileId), profileId, "Unknown memory profile.")
    };

    private static void ForceCollection()
    {
        GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
        GC.WaitForPendingFinalizers();
        GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
    }

    private static void Refresh(Process process) => process.Refresh();
}

internal static class CapacityMemoryProfiles
{
    public const string HumanPlayer = "human-player-empty";
    public const string InProcessRobot = "in-process-robot-empty";
    public const string ProtocolRobot = "protocol-robot-logic-session";

    public static readonly string[] All = [HumanPlayer, InProcessRobot, ProtocolRobot];
}

internal interface ICapacityMemoryRoot : IAsyncDisposable
{
    long Checksum { get; }
}

internal sealed class ObjectCapacityMemoryRoot<T> : ICapacityMemoryRoot where T : class
{
    private T[]? _items;

    private ObjectCapacityMemoryRoot(T[] items) => _items = items;

    public long Checksum
    {
        get
        {
            T[] items = _items ?? throw new ObjectDisposedException(nameof(ObjectCapacityMemoryRoot<T>));
            return items.Length
                + RuntimeHelpers.GetHashCode(items[0])
                + RuntimeHelpers.GetHashCode(items[^1]);
        }
    }

    public static ObjectCapacityMemoryRoot<T> Create(int count, Func<T> factory)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
        ArgumentNullException.ThrowIfNull(factory);
        T[] items = new T[count];
        for (int index = 0; index < items.Length; index++)
        {
            items[index] = factory();
        }

        return new ObjectCapacityMemoryRoot<T>(items);
    }

    public ValueTask DisposeAsync()
    {
        _items = null;
        return ValueTask.CompletedTask;
    }
}

internal sealed class ProtocolRobotCapacityMemoryRoot : ICapacityMemoryRoot
{
    private readonly ProtocolRobotFleetScheduler _scheduler;
    private ProbeProtocolRobotSession[]? _sessions;
    private ProtocolRobotFleetScheduler.ProtocolRobotFleetRegistration[]? _registrations;

    public ProtocolRobotCapacityMemoryRoot(int count)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
        _scheduler = new ProtocolRobotFleetScheduler(
            decisionIntervalMilliseconds: 50,
            actionRatePerSecond: 100_000,
            queueCapacity: count);
        _sessions = new ProbeProtocolRobotSession[count];
        _registrations = new ProtocolRobotFleetScheduler.ProtocolRobotFleetRegistration[count];
        for (int index = 0; index < count; index++)
        {
            var session = new ProbeProtocolRobotSession(index + 1);
            _sessions[index] = session;
            _registrations[index] = _scheduler.Register(session);
        }
    }

    public long Checksum
    {
        get
        {
            ProbeProtocolRobotSession[] sessions = _sessions
                ?? throw new ObjectDisposedException(nameof(ProtocolRobotCapacityMemoryRoot));
            return sessions.Length
                + RuntimeHelpers.GetHashCode(sessions[0])
                + RuntimeHelpers.GetHashCode(sessions[^1])
                + _scheduler.ActiveSessionCount;
        }
    }

    public async ValueTask DisposeAsync()
    {
        ProtocolRobotFleetScheduler.ProtocolRobotFleetRegistration[]? registrations = _registrations;
        ProbeProtocolRobotSession[]? sessions = _sessions;
        _registrations = null;
        _sessions = null;
        if (registrations is not null)
        {
            for (int index = registrations.Length - 1; index >= 0; index--)
            {
                await registrations[index].DisposeAsync().ConfigureAwait(false);
            }
        }

        if (sessions is not null)
        {
            for (int index = sessions.Length - 1; index >= 0; index--)
            {
                await sessions[index].DisposeAsync().ConfigureAwait(false);
            }
        }
    }

    private sealed class ProbeProtocolRobotSession : IProtocolRobotSession
    {
        private readonly RobotRuntime _runtime;
        private bool _disposed;

        public ProbeProtocolRobotSession(int identity)
        {
            _runtime = new RobotRuntime(new RobotConfiguration(
                new RobotIdentity(identity),
                randomSeed: checked((uint)(20260714 + identity)),
                new RobotBehaviorConfig()));
            _runtime.Start();
        }

        public long CommandCount => 0;

        public Task RunReceiveAsync(CancellationToken cancellationToken = default) =>
            Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);

        public Task<bool> RunDecisionOnceAsync(CancellationToken cancellationToken = default)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(false);
        }

        public ValueTask DisposeAsync()
        {
            if (!_disposed)
            {
                _disposed = true;
                _runtime.Stop();
            }

            return ValueTask.CompletedTask;
        }
    }
}
