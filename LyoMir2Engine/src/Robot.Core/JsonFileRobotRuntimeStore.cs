using System.Text.Json;

namespace Robot.Core;

public sealed class JsonFileRobotRuntimeStore : IRobotRuntimeStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.General)
    {
        WriteIndented = true
    };

    private readonly BoundedSerialExecutor _io = new(128);
    private readonly string _directoryPath;

    public JsonFileRobotRuntimeStore(string directoryPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directoryPath);
        _directoryPath = Path.GetFullPath(directoryPath);
    }

    public string DirectoryPath => _directoryPath;

    public bool TryLoad(RobotIdentity identity, out RobotRuntimeSnapshot snapshot)
    {
        string path = ResolvePath(identity);
        (bool Found, RobotRuntimeSnapshot Snapshot) result = _io.Execute(() =>
        {
            if (!File.Exists(path))
            {
                return (false, default(RobotRuntimeSnapshot));
            }

            PersistedSnapshot? persisted = JsonSerializer.Deserialize<PersistedSnapshot>(
                File.ReadAllText(path),
                JsonOptions);
            if (persisted is null)
            {
                throw new InvalidDataException($"Robot runtime snapshot is empty: {path}");
            }

            RobotRuntimeSnapshot loaded = persisted.ToSnapshot();
            loaded.Validate();
            if (loaded.Configuration.Identity != identity)
            {
                throw new InvalidDataException(
                    $"Robot runtime snapshot identity {loaded.Configuration.Identity} does not match requested identity {identity}.");
            }

            return (true, loaded);
        });
        snapshot = result.Snapshot;
        return result.Found;
    }

    public void Save(in RobotRuntimeSnapshot snapshot)
    {
        snapshot.Validate();
        RobotRuntimeSnapshot captured = snapshot;
        string path = ResolvePath(captured.Configuration.Identity);
        _io.Execute(() =>
        {
            Directory.CreateDirectory(_directoryPath);
            string temporaryPath = string.Concat(
                path,
                ".",
                Environment.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ".",
                Guid.NewGuid().ToString("N"),
                ".tmp");
            try
            {
                byte[] payload = JsonSerializer.SerializeToUtf8Bytes(
                    PersistedSnapshot.FromSnapshot(captured),
                    JsonOptions);
                using (var stream = new FileStream(
                    temporaryPath,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None,
                    bufferSize: 4096,
                    FileOptions.WriteThrough))
                {
                    stream.Write(payload);
                    stream.Flush(flushToDisk: true);
                }

                File.Move(temporaryPath, path, overwrite: true);
            }
            finally
            {
                if (File.Exists(temporaryPath))
                {
                    File.Delete(temporaryPath);
                }
            }
        });
    }

    public bool Remove(RobotIdentity identity)
    {
        string path = ResolvePath(identity);
        return _io.Execute(() =>
        {
            if (!File.Exists(path))
            {
                return false;
            }

            File.Delete(path);
            return true;
        });
    }

    private string ResolvePath(RobotIdentity identity)
    {
        _ = new RobotIdentity(identity.Value);
        return Path.Combine(
            _directoryPath,
            string.Concat(
                "robot-",
                identity.Value.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ".json"));
    }

    private sealed record PersistedSnapshot(
        int SchemaVersion,
        int ConfigurationSchemaVersion,
        long Identity,
        uint RandomSeed,
        RobotBehaviorConfig Behavior,
        RobotLifecyclePhase Phase,
        long LastObservedTick,
        long StartCount,
        RobotBlackboard Blackboard)
    {
        public static PersistedSnapshot FromSnapshot(in RobotRuntimeSnapshot snapshot)
        {
            return new PersistedSnapshot(
                snapshot.SchemaVersion,
                snapshot.Configuration.SchemaVersion,
                snapshot.Configuration.Identity.Value,
                snapshot.Configuration.RandomSeed,
                snapshot.Configuration.Behavior,
                snapshot.State.Phase,
                snapshot.State.LastObservedTick,
                snapshot.State.StartCount,
                snapshot.State.Blackboard);
        }

        public RobotRuntimeSnapshot ToSnapshot()
        {
            ArgumentNullException.ThrowIfNull(Behavior);
            var configuration = new RobotConfiguration(
                new RobotIdentity(Identity),
                RandomSeed,
                Behavior,
                ConfigurationSchemaVersion);
            var state = new RobotRuntimeState(
                Phase,
                LastObservedTick,
                StartCount,
                Blackboard);
            return new RobotRuntimeSnapshot(SchemaVersion, configuration, state);
        }
    }
}
