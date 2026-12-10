using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using SystemModule;

namespace GameSvr.Scripting
{
    public sealed class GmeRuntimeSnapshot
    {
        internal GmeRuntimeSnapshot(GmeActivityState state, long now)
        {
            Key = state.Key;
            MapName = state.MapName;
            PointX = state.PointX;
            PointY = state.PointY;
            HasPoint = state.HasPoint;
            Open = state.Open;
            Paused = state.Paused;
            DurationSeconds = state.DurationSeconds;
            PlayTimeSeconds = state.PlayTimeSeconds;
            PauseTimeSeconds = state.PauseTimeSeconds;
            LimitUser = state.LimitUser;
            StartedAtUnix = state.StartedAtUnix;
            EndsAtUnix = state.EndsAtUnix;
            OpenUserCount = state.Open ? state.JoinedUsers.Count : 0;
            RemainingSeconds = state.Open && state.EndsAtUnix > 0
                ? Math.Max(0, state.EndsAtUnix - now)
                : 0;
        }

        public string Key { get; }
        public string MapName { get; }
        public short PointX { get; }
        public short PointY { get; }
        public bool HasPoint { get; }
        public bool Open { get; }
        public bool Paused { get; }
        public int DurationSeconds { get; }
        public int PlayTimeSeconds { get; }
        public int PauseTimeSeconds { get; }
        public int LimitUser { get; }
        public long StartedAtUnix { get; }
        public long EndsAtUnix { get; }
        public int OpenUserCount { get; }
        public long RemainingSeconds { get; }
    }

    public sealed class GmeRuntimeService
    {
        private const string DefaultKey = "default";
        private const int DefaultDurationSeconds = 3600;
        private static readonly Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions { WriteIndented = true };
        private readonly ConcurrentDictionary<string, GmeActivityState> _activities = new(StringComparer.OrdinalIgnoreCase);
        private readonly SystemModule.Common.BoundedSerialExecutor _saveExecutor = new(128);
        private string _stateFilePath;

        public void Initialize(string stateFilePath = null)
        {
            _stateFilePath = string.IsNullOrWhiteSpace(stateFilePath)
                ? ResolveDefaultStateFilePath()
                : Path.GetFullPath(stateFilePath);
            Load();
        }

        public bool TrySetMap(string key, string mapName, out string message)
        {
            message = string.Empty;
            var state = GetOrAdd(key);
            mapName = (mapName ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(mapName) || M2Share.MapManager?.FindMap(mapName) == null)
            {
                message = "GME map not found";
                return false;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(state.SyncRoot, 34, "GameSvr/Scripting/GmeRuntimeService.cs :: state.SyncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    state.MapName = mapName;
                    state.UpdatedAtUnix = UnixNow();
                }
            }

            Save();
            return true;
        }

        public bool TrySetPoint(string key, string mapName, int x, int y, out string message)
        {
            message = string.Empty;
            var state = GetOrAdd(key);
            mapName = string.IsNullOrWhiteSpace(mapName) ? state.MapName : mapName.Trim();
            var envir = string.IsNullOrWhiteSpace(mapName) ? null : M2Share.MapManager?.FindMap(mapName);
            if (envir == null)
            {
                message = "GME map not found";
                return false;
            }

            if (!TryNormalizePoint(envir, x, y, out var mapX, out var mapY))
            {
                message = "GME point invalid";
                return false;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(state.SyncRoot, 34, "GameSvr/Scripting/GmeRuntimeService.cs :: state.SyncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    state.MapName = envir.sMapName;
                    state.PointX = mapX;
                    state.PointY = mapY;
                    state.HasPoint = true;
                    state.UpdatedAtUnix = UnixNow();
                }
            }

            Save();
            return true;
        }

        public bool TrySetTime(string key, int seconds, out string message)
        {
            message = string.Empty;
            if (seconds <= 0)
            {
                message = "GME time invalid";
                return false;
            }

            var state = GetOrAdd(key);
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(state.SyncRoot, 34, "GameSvr/Scripting/GmeRuntimeService.cs :: state.SyncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    state.DurationSeconds = seconds;
                    if (state.Open && !state.Paused)
                    {
                        state.EndsAtUnix = UnixNow() + seconds;
                    }

                    state.UpdatedAtUnix = UnixNow();
                }
            }

            Save();
            return true;
        }

        public bool TrySetPlayTime(string key, int seconds, out string message)
        {
            message = string.Empty;
            if (seconds < 0)
            {
                message = "GME play time invalid";
                return false;
            }

            var state = GetOrAdd(key);
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(state.SyncRoot, 34, "GameSvr/Scripting/GmeRuntimeService.cs :: state.SyncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    state.PlayTimeSeconds = seconds;
                    state.UpdatedAtUnix = UnixNow();
                }
            }

            Save();
            return true;
        }

        public bool TrySetPauseTime(string key, int seconds, out string message)
        {
            message = string.Empty;
            if (seconds < 0)
            {
                message = "GME pause time invalid";
                return false;
            }

            var state = GetOrAdd(key);
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(state.SyncRoot, 34, "GameSvr/Scripting/GmeRuntimeService.cs :: state.SyncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    state.PauseTimeSeconds = seconds;
                    state.UpdatedAtUnix = UnixNow();
                }
            }

            Save();
            return true;
        }

        public bool TrySetLimitUser(string key, int limitUser, out string message)
        {
            message = string.Empty;
            if (limitUser < 0)
            {
                message = "GME user limit invalid";
                return false;
            }

            var state = GetOrAdd(key);
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(state.SyncRoot, 34, "GameSvr/Scripting/GmeRuntimeService.cs :: state.SyncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    state.LimitUser = limitUser;
                    state.UpdatedAtUnix = UnixNow();
                }
            }

            Save();
            return true;
        }

        public bool TryStart(string key, out string message)
        {
            message = string.Empty;
            var state = GetOrAdd(key);
            if (!ValidateConfigured(state, out message))
            {
                return false;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(state.SyncRoot, 34, "GameSvr/Scripting/GmeRuntimeService.cs :: state.SyncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    var now = UnixNow();
                    state.Open = true;
                    state.Paused = false;
                    state.StartedAtUnix = now;
                    state.EndsAtUnix = now + Math.Max(1, state.DurationSeconds);
                    state.JoinedUsers.Clear();
                    state.UpdatedAtUnix = now;
                }
            }

            Save();
            return true;
        }

        public bool TryFinish(string key, out string message)
        {
            message = string.Empty;
            var state = GetOrAdd(key);
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(state.SyncRoot, 34, "GameSvr/Scripting/GmeRuntimeService.cs :: state.SyncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    var now = UnixNow();
                    state.Open = false;
                    state.Paused = false;
                    state.EndsAtUnix = 0;
                    state.JoinedUsers.Clear();
                    state.UpdatedAtUnix = now;
                }
            }

            Save();
            return true;
        }

        public bool TryContinue(string key, out string message)
        {
            message = string.Empty;
            var state = GetOrAdd(key);
            if (!ValidateConfigured(state, out message))
            {
                return false;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(state.SyncRoot, 34, "GameSvr/Scripting/GmeRuntimeService.cs :: state.SyncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    var now = UnixNow();
                    state.Open = true;
                    if (state.Paused)
                    {
                        var remaining = state.EndsAtUnix > now ? state.EndsAtUnix - now : Math.Max(1, state.DurationSeconds);
                        state.EndsAtUnix = now + remaining;
                    }
                    else if (state.EndsAtUnix <= now)
                    {
                        state.EndsAtUnix = now + Math.Max(1, state.DurationSeconds);
                    }

                    if (state.StartedAtUnix <= 0)
                    {
                        state.StartedAtUnix = now;
                    }

                    state.Paused = false;
                    state.UpdatedAtUnix = now;
                }
            }

            Save();
            return true;
        }

        public bool TryPause(string key, out string message)
        {
            message = string.Empty;
            var state = GetOrAdd(key);
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(state.SyncRoot, 34, "GameSvr/Scripting/GmeRuntimeService.cs :: state.SyncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (!state.Open)
                    {
                        message = "GME is not open";
                        return false;
                    }

                    state.Paused = true;
                    state.UpdatedAtUnix = UnixNow();
                }
            }

            Save();
            return true;
        }

        public bool CheckOpen(string key)
        {
            return TryGetSnapshot(key, out var snapshot) && snapshot.Open && !snapshot.Paused && !IsExpired(snapshot);
        }

        public bool CanEnter(TPlayObject player, string key, out string message)
        {
            message = string.Empty;
            var state = GetOrAdd(key);
            GmeRuntimeSnapshot snapshot;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(state.SyncRoot, 34, "GameSvr/Scripting/GmeRuntimeService.cs :: state.SyncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    snapshot = new GmeRuntimeSnapshot(state, UnixNow());
                }
            }

            if (!snapshot.Open || snapshot.Paused || IsExpired(snapshot))
            {
                message = "GME is not open";
                return false;
            }

            if (string.IsNullOrWhiteSpace(snapshot.MapName) || !snapshot.HasPoint)
            {
                message = "GME target is not configured";
                return false;
            }

            if (snapshot.LimitUser > 0 && snapshot.OpenUserCount >= snapshot.LimitUser && !IsJoined(state, player))
            {
                message = "GME user limit reached";
                return false;
            }

            return true;
        }

        public bool TryEnter(TPlayObject player, string key, out string message)
        {
            message = string.Empty;
            if (player == null)
            {
                message = "player not found";
                return false;
            }

            var state = GetOrAdd(key);
            if (!CanEnter(player, key, out message))
            {
                return false;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(state.SyncRoot, 34, "GameSvr/Scripting/GmeRuntimeService.cs :: state.SyncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    state.JoinedUsers.Add(GetPlayerJoinKey(player));
                    state.UpdatedAtUnix = UnixNow();
                }
            }

            Save();
            player.SendRefMsg(Grobal2.RM_SPACEMOVE_FIRE, 0, 0, 0, 0, "");
            player.SpaceMove(state.MapName, state.PointX, state.PointY, 0);
            return true;
        }

        public bool TryGetSnapshot(string key, out GmeRuntimeSnapshot snapshot)
        {
            var state = GetOrAdd(key);
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(state.SyncRoot, 34, "GameSvr/Scripting/GmeRuntimeService.cs :: state.SyncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    snapshot = new GmeRuntimeSnapshot(state, UnixNow());
                }
            }

            return true;
        }

        public static string NormalizeKey(string key)
        {
            return string.IsNullOrWhiteSpace(key) ? DefaultKey : key.Trim();
        }

        private GmeActivityState GetOrAdd(string key)
        {
            key = NormalizeKey(key);
            return _activities.GetOrAdd(key, static value => new GmeActivityState
            {
                Key = value,
                DurationSeconds = DefaultDurationSeconds
            });
        }

        private bool ValidateConfigured(GmeActivityState state, out string message)
        {
            message = string.Empty;
            if (state == null || string.IsNullOrWhiteSpace(state.MapName) || M2Share.MapManager?.FindMap(state.MapName) == null)
            {
                message = "GME map not found";
                return false;
            }

            if (!state.HasPoint)
            {
                message = "GME point not configured";
                return false;
            }

            return true;
        }

        private static bool IsExpired(GmeRuntimeSnapshot snapshot)
        {
            return snapshot.EndsAtUnix > 0 && snapshot.RemainingSeconds <= 0;
        }

        private static bool IsJoined(GmeActivityState state, TPlayObject player)
        {
            if (state == null || player == null)
            {
                return false;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(state.SyncRoot, 34, "GameSvr/Scripting/GmeRuntimeService.cs :: state.SyncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    return state.JoinedUsers.Contains(GetPlayerJoinKey(player));
                }
            }
        }

        private static string GetPlayerJoinKey(TPlayObject player)
        {
            if (player == null)
            {
                return string.Empty;
            }

            return !string.IsNullOrWhiteSpace(player.m_sCharName)
                ? player.m_sCharName.Trim()
                : player.ObjectId.ToString();
        }

        private static bool TryNormalizePoint(Envirnoment envir, int x, int y, out short mapX, out short mapY)
        {
            mapX = 0;
            mapY = 0;
            if (envir == null || x < 0 || y < 0 || x >= envir.wWidth || y >= envir.wHeight)
            {
                return false;
            }

            mapX = (short)x;
            mapY = (short)y;
            return true;
        }

        private void Load()
        {
            if (string.IsNullOrWhiteSpace(_stateFilePath) || !File.Exists(_stateFilePath))
            {
                return;
            }

            try
            {
                var json = File.ReadAllText(_stateFilePath, Encoding.UTF8);
                var document = JsonSerializer.Deserialize<GmeRuntimeDocument>(json, JsonOptions);
                foreach (var state in document?.Activities ?? new List<GmeActivityState>())
                {
                    if (string.IsNullOrWhiteSpace(state.Key))
                    {
                        continue;
                    }

                    state.NormalizeAfterLoad();
                    _activities[state.Key] = state;
                }
            }
            catch (Exception ex)
            {
                M2Share.MainOutMessage("[GME] load failed: " + ex.Message);
            }
        }

        private void Save()
        {
            if (string.IsNullOrWhiteSpace(_stateFilePath))
            {
                return;
            }

            try
            {
                var fullPath = Path.GetFullPath(_stateFilePath);
                Directory.CreateDirectory(Path.GetDirectoryName(fullPath) ?? ".");
                var document = new GmeRuntimeDocument
                {
                    Version = 1,
                    Activities = _activities.Values
                        .OrderBy(static activity => activity.Key, StringComparer.OrdinalIgnoreCase)
                        .Select(static activity => activity.CloneForPersistence())
                        .ToList()
                };
                var json = JsonSerializer.Serialize(document, JsonOptions);
                _saveExecutor.Execute(() =>
                {
                    var tempPath = fullPath + ".tmp";
                    File.WriteAllText(tempPath, json, Utf8NoBom);
                    File.Move(tempPath, fullPath, overwrite: true);
                });
            }
            catch (Exception ex)
            {
                M2Share.MainOutMessage("[GME] save failed: " + ex.Message);
            }
        }

        private static string ResolveDefaultStateFilePath()
        {
            var envirRoot = !string.IsNullOrWhiteSpace(M2Share.sConfigPath) && M2Share.g_Config != null
                ? Path.Combine(M2Share.sConfigPath, M2Share.g_Config.sEnvirDir ?? string.Empty)
                : AppContext.BaseDirectory;
            return Path.Combine(Path.GetFullPath(envirRoot), "RuntimeState", "gme-state.json");
        }

        private static long UnixNow()
        {
            return DateTimeOffset.Now.ToUnixTimeSeconds();
        }
    }

    internal sealed class GmeRuntimeDocument
    {
        public int Version { get; set; }
        public List<GmeActivityState> Activities { get; set; } = new();
    }

    internal sealed class GmeActivityState
    {
        internal readonly object SyncRoot = new();

        public string Key { get; set; } = string.Empty;
        public string MapName { get; set; } = string.Empty;
        public short PointX { get; set; }
        public short PointY { get; set; }
        public bool HasPoint { get; set; }
        public bool Open { get; set; }
        public bool Paused { get; set; }
        public int DurationSeconds { get; set; }
        public int PlayTimeSeconds { get; set; }
        public int PauseTimeSeconds { get; set; }
        public int LimitUser { get; set; }
        public long StartedAtUnix { get; set; }
        public long EndsAtUnix { get; set; }
        public long UpdatedAtUnix { get; set; }
        public HashSet<string> JoinedUsers { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        public void NormalizeAfterLoad()
        {
            Key = GmeRuntimeService.NormalizeKey(Key);
            MapName = MapName?.Trim() ?? string.Empty;
            if (DurationSeconds <= 0)
            {
                DurationSeconds = 3600;
            }

            if (LimitUser < 0)
            {
                LimitUser = 0;
            }

            JoinedUsers = new HashSet<string>(JoinedUsers ?? new HashSet<string>(), StringComparer.OrdinalIgnoreCase);
        }

        public GmeActivityState CloneForPersistence()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(SyncRoot, 35, "GameSvr/Scripting/GmeRuntimeService.cs :: SyncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    return new GmeActivityState
                    {
                        Key = Key,
                        MapName = MapName,
                        PointX = PointX,
                        PointY = PointY,
                        HasPoint = HasPoint,
                        Open = Open,
                        Paused = Paused,
                        DurationSeconds = DurationSeconds,
                        PlayTimeSeconds = PlayTimeSeconds,
                        PauseTimeSeconds = PauseTimeSeconds,
                        LimitUser = LimitUser,
                        StartedAtUnix = StartedAtUnix,
                        EndsAtUnix = EndsAtUnix,
                        UpdatedAtUnix = UpdatedAtUnix,
                        JoinedUsers = new HashSet<string>(JoinedUsers, StringComparer.OrdinalIgnoreCase)
                    };
                }
            }
        }
    }
}
