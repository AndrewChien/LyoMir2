using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using SystemModule;

namespace GameSvr.Scripting
{
    public sealed class EventMapRequest
    {
        public string Key { get; set; } = string.Empty;
        public string MapName { get; set; } = string.Empty;
        public string EnterLabel { get; set; } = string.Empty;
        public string LeaveLabel { get; set; } = string.Empty;
        public bool Enabled { get; set; } = true;
    }

    public sealed class EventDamageRequest
    {
        public string Key { get; set; } = string.Empty;
        public string MapName { get; set; } = string.Empty;
        public string DamageKind { get; set; } = EventDamageKinds.All;
        public EventDamageMode Mode { get; set; } = EventDamageMode.Percent;
        public int Percent { get; set; } = 100;
        public int AddDamage { get; set; }
        public int FixedDamage { get; set; }
        public bool Clear { get; set; }
    }

    public enum EventDamageMode
    {
        Percent = 0,
        Add = 1,
        Fixed = 2
    }

    public sealed class EventMapRuntimeService
    {
        private static readonly Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions { WriteIndented = true };
        private readonly ConcurrentDictionary<string, EventMapState> _eventMaps = new(StringComparer.OrdinalIgnoreCase);
        private readonly ConcurrentDictionary<string, string> _eventMapIndex = new(StringComparer.OrdinalIgnoreCase);
        private readonly ConcurrentDictionary<string, EventDamageState> _damageRules = new(StringComparer.OrdinalIgnoreCase);
        private readonly ConcurrentDictionary<string, string> _damageMapIndex = new(StringComparer.OrdinalIgnoreCase);
        private readonly SystemModule.Common.BoundedSerialExecutor _saveExecutor = new(128);
        private string _stateFilePath;

        public void Initialize(string stateFilePath = null)
        {
            _stateFilePath = string.IsNullOrWhiteSpace(stateFilePath)
                ? ResolveDefaultStateFilePath()
                : Path.GetFullPath(stateFilePath);
            Load();
        }

        public bool TrySetEventMap(EventMapRequest request, out string message)
        {
            message = string.Empty;
            request ??= new EventMapRequest();
            var mapName = (request.MapName ?? string.Empty).Trim();
            var envir = string.IsNullOrWhiteSpace(mapName) ? null : M2Share.MapManager?.FindMap(mapName);
            if (envir == null)
            {
                message = "event map not found";
                return false;
            }

            var key = NormalizeStateKey(request.Key, envir.sMapName);
            var state = new EventMapState
            {
                Key = key,
                MapName = envir.sMapName,
                EnterLabel = NormalizeLabel(request.EnterLabel),
                LeaveLabel = NormalizeLabel(request.LeaveLabel),
                Enabled = request.Enabled,
                UpdatedAtUnix = UnixNow()
            };

            if (_eventMaps.TryGetValue(key, out var oldState))
            {
                _eventMapIndex.TryRemove(NormalizeMapName(oldState.MapName), out _);
            }

            _eventMaps[key] = state;
            _eventMapIndex[NormalizeMapName(state.MapName)] = key;
            Save();
            return true;
        }

        public bool TryResetEventMap(string selector, out string message)
        {
            message = string.Empty;
            selector = (selector ?? string.Empty).Trim();
            if (IsAllSelector(selector))
            {
                _eventMaps.Clear();
                _eventMapIndex.Clear();
                Save();
                return true;
            }

            if (TryRemoveEventMap(selector, out _))
            {
                Save();
                return true;
            }

            message = "event map not found";
            return false;
        }

        public bool TrySetEventDamage(EventDamageRequest request, out string message)
        {
            message = string.Empty;
            request ??= new EventDamageRequest();
            if (request.Clear)
            {
                return TryResetEventDamage(!string.IsNullOrWhiteSpace(request.Key) ? request.Key : request.MapName, out message);
            }

            var mapName = (request.MapName ?? string.Empty).Trim();
            var envir = string.IsNullOrWhiteSpace(mapName) ? null : M2Share.MapManager?.FindMap(mapName);
            if (envir == null)
            {
                message = "event damage map not found";
                return false;
            }

            if (request.Percent < 0)
            {
                message = "event damage percent invalid";
                return false;
            }

            if (request.FixedDamage < 0)
            {
                message = "event damage fixed value invalid";
                return false;
            }

            var key = NormalizeStateKey(request.Key, envir.sMapName);
            var state = new EventDamageState
            {
                Key = key,
                MapName = envir.sMapName,
                DamageKind = NormalizeDamageKind(request.DamageKind),
                Mode = request.Mode,
                Percent = Math.Clamp(request.Percent, 0, 10000),
                AddDamage = request.AddDamage,
                FixedDamage = request.FixedDamage,
                UpdatedAtUnix = UnixNow()
            };

            if (_damageRules.TryGetValue(key, out var oldState))
            {
                _damageMapIndex.TryRemove(NormalizeMapName(oldState.MapName), out _);
            }

            _damageRules[key] = state;
            _damageMapIndex[NormalizeMapName(state.MapName)] = key;
            Save();
            return true;
        }

        public bool TryResetEventDamage(string selector, out string message)
        {
            message = string.Empty;
            selector = (selector ?? string.Empty).Trim();
            if (IsAllSelector(selector))
            {
                _damageRules.Clear();
                _damageMapIndex.Clear();
                Save();
                return true;
            }

            if (TryRemoveEventDamage(selector, out _))
            {
                Save();
                return true;
            }

            message = "event damage rule not found";
            return false;
        }

        public void HandlePlayerSpaceMove(
            TPlayObject player,
            string sourceMapName,
            string targetMapName,
            bool success)
        {
            if (player == null || !success)
            {
                return;
            }

            var sourceKey = NormalizeMapName(sourceMapName);
            var targetKey = NormalizeMapName(targetMapName);
            if (string.IsNullOrWhiteSpace(targetKey) || string.Equals(sourceKey, targetKey, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (!string.IsNullOrWhiteSpace(sourceKey) && TryGetEventMapByMap(sourceKey, out var sourceState))
            {
                TriggerEventLabel(player, sourceState.LeaveLabel, sourceState);
            }

            if (TryGetEventMapByMap(targetKey, out var targetState))
            {
                TriggerEventLabel(player, targetState.EnterLabel, targetState);
            }
        }

        public int ApplyEventDamage(TBaseObject attacker, TBaseObject target, int damage, string damageKind)
        {
            if (damage <= 0 || target == null)
            {
                return Math.Max(0, damage);
            }

            var targetMapName = NormalizeMapName(target.m_PEnvir?.sMapName ?? target.m_sMapName);
            if (string.IsNullOrWhiteSpace(targetMapName) || !_damageMapIndex.TryGetValue(targetMapName, out var ruleKey))
            {
                return damage;
            }

            if (!_damageRules.TryGetValue(ruleKey, out var rule) || !MatchesDamageKind(rule.DamageKind, damageKind))
            {
                return damage;
            }

            long adjusted = rule.Mode switch
            {
                EventDamageMode.Add => (long)damage + rule.AddDamage,
                EventDamageMode.Fixed => (long)rule.FixedDamage + rule.AddDamage,
                _ => (long)damage * rule.Percent / 100 + rule.AddDamage
            };

            if (adjusted <= 0)
            {
                return 0;
            }

            return adjusted > int.MaxValue ? int.MaxValue : (int)adjusted;
        }

        public static string NormalizeDamageKind(string damageKind)
        {
            switch ((damageKind ?? string.Empty).Trim().ToUpperInvariant())
            {
                case "":
                case "ALL":
                case "*":
                    return EventDamageKinds.All;
                case "HIT":
                case "PHYSIC":
                case "PHYSICAL":
                case "PHY":
                    return EventDamageKinds.Physical;
                case "MAG":
                case "MAGIC":
                case "SPELL":
                    return EventDamageKinds.Magic;
                default:
                    return EventDamageKinds.All;
            }
        }

        private bool TryGetEventMapByMap(string normalizedMapName, out EventMapState state)
        {
            state = null;
            if (!_eventMapIndex.TryGetValue(normalizedMapName, out var key) || !_eventMaps.TryGetValue(key, out state))
            {
                return false;
            }

            return state.Enabled;
        }

        private bool TryRemoveEventMap(string selector, out EventMapState removed)
        {
            removed = null;
            if (string.IsNullOrWhiteSpace(selector))
            {
                return false;
            }

            var key = selector.Trim();
            if (!_eventMaps.TryRemove(key, out removed))
            {
                var mapKey = NormalizeMapName(selector);
                if (!_eventMapIndex.TryGetValue(mapKey, out key) || !_eventMaps.TryRemove(key, out removed))
                {
                    return false;
                }
            }

            _eventMapIndex.TryRemove(NormalizeMapName(removed.MapName), out _);
            return true;
        }

        private bool TryRemoveEventDamage(string selector, out EventDamageState removed)
        {
            removed = null;
            if (string.IsNullOrWhiteSpace(selector))
            {
                return false;
            }

            var key = selector.Trim();
            if (!_damageRules.TryRemove(key, out removed))
            {
                var mapKey = NormalizeMapName(selector);
                if (!_damageMapIndex.TryGetValue(mapKey, out key) || !_damageRules.TryRemove(key, out removed))
                {
                    return false;
                }
            }

            _damageMapIndex.TryRemove(NormalizeMapName(removed.MapName), out _);
            return true;
        }

        private static void TriggerEventLabel(TPlayObject player, string label, EventMapState state)
        {
            if (player == null || state == null || string.IsNullOrWhiteSpace(label) || M2Share.g_FunctionNPC == null)
            {
                return;
            }

            try
            {
                M2Share.g_FunctionNPC.GotoLable(player, label, false);
            }
            catch (Exception ex)
            {
                M2Share.MainOutMessage("[EventMap] label failed: " + state.Key + " " + label + " " + ex.Message);
            }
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
                var document = JsonSerializer.Deserialize<EventMapRuntimeDocument>(json, JsonOptions);
                foreach (var state in document?.EventMaps ?? new List<EventMapState>())
                {
                    state.NormalizeAfterLoad();
                    if (string.IsNullOrWhiteSpace(state.Key) || string.IsNullOrWhiteSpace(state.MapName))
                    {
                        continue;
                    }

                    _eventMaps[state.Key] = state;
                    _eventMapIndex[NormalizeMapName(state.MapName)] = state.Key;
                }

                foreach (var state in document?.DamageRules ?? new List<EventDamageState>())
                {
                    state.NormalizeAfterLoad();
                    if (string.IsNullOrWhiteSpace(state.Key) || string.IsNullOrWhiteSpace(state.MapName))
                    {
                        continue;
                    }

                    _damageRules[state.Key] = state;
                    _damageMapIndex[NormalizeMapName(state.MapName)] = state.Key;
                }
            }
            catch (Exception ex)
            {
                M2Share.MainOutMessage("[EventMap] load failed: " + ex.Message);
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
                var document = new EventMapRuntimeDocument
                {
                    Version = 1,
                    EventMaps = _eventMaps.Values
                        .OrderBy(static state => state.Key, StringComparer.OrdinalIgnoreCase)
                        .Select(static state => state.CloneForPersistence())
                        .ToList(),
                    DamageRules = _damageRules.Values
                        .OrderBy(static state => state.Key, StringComparer.OrdinalIgnoreCase)
                        .Select(static state => state.CloneForPersistence())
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
                M2Share.MainOutMessage("[EventMap] save failed: " + ex.Message);
            }
        }

        private static string NormalizeStateKey(string key, string mapName)
        {
            return string.IsNullOrWhiteSpace(key) ? NormalizeMapName(mapName) : key.Trim();
        }

        private static string NormalizeMapName(string mapName)
        {
            return (mapName ?? string.Empty).Trim();
        }

        private static string NormalizeLabel(string label)
        {
            label = (label ?? string.Empty).Trim();
            return label == "-" || label.Equals("NONE", StringComparison.OrdinalIgnoreCase)
                ? string.Empty
                : label;
        }

        private static bool IsAllSelector(string selector)
        {
            return string.IsNullOrWhiteSpace(selector)
                || selector == "*"
                || selector.Equals("ALL", StringComparison.OrdinalIgnoreCase);
        }

        private static bool MatchesDamageKind(string ruleKind, string damageKind)
        {
            ruleKind = NormalizeDamageKind(ruleKind);
            damageKind = NormalizeDamageKind(damageKind);
            return ruleKind == EventDamageKinds.All || ruleKind == damageKind;
        }

        private static long UnixNow()
        {
            return DateTimeOffset.Now.ToUnixTimeSeconds();
        }

        private static string ResolveDefaultStateFilePath()
        {
            var envirRoot = !string.IsNullOrWhiteSpace(M2Share.sConfigPath) && M2Share.g_Config != null
                ? Path.Combine(M2Share.sConfigPath, M2Share.g_Config.sEnvirDir ?? string.Empty)
                : AppContext.BaseDirectory;
            return Path.Combine(Path.GetFullPath(envirRoot), "RuntimeState", "event-map-state.json");
        }
    }

    internal static class EventDamageKinds
    {
        public const string All = "ALL";
        public const string Physical = "PHYSICAL";
        public const string Magic = "MAGIC";
    }

    internal sealed class EventMapRuntimeDocument
    {
        public int Version { get; set; }
        public List<EventMapState> EventMaps { get; set; } = new();
        public List<EventDamageState> DamageRules { get; set; } = new();
    }

    internal sealed class EventMapState
    {
        public string Key { get; set; } = string.Empty;
        public string MapName { get; set; } = string.Empty;
        public string EnterLabel { get; set; } = string.Empty;
        public string LeaveLabel { get; set; } = string.Empty;
        public bool Enabled { get; set; } = true;
        public long UpdatedAtUnix { get; set; }

        public void NormalizeAfterLoad()
        {
            Key = string.IsNullOrWhiteSpace(Key) ? MapName?.Trim() ?? string.Empty : Key.Trim();
            MapName = MapName?.Trim() ?? string.Empty;
            EnterLabel = EnterLabel?.Trim() ?? string.Empty;
            LeaveLabel = LeaveLabel?.Trim() ?? string.Empty;
        }

        public EventMapState CloneForPersistence()
        {
            return new EventMapState
            {
                Key = Key,
                MapName = MapName,
                EnterLabel = EnterLabel,
                LeaveLabel = LeaveLabel,
                Enabled = Enabled,
                UpdatedAtUnix = UpdatedAtUnix
            };
        }
    }

    internal sealed class EventDamageState
    {
        public string Key { get; set; } = string.Empty;
        public string MapName { get; set; } = string.Empty;
        public string DamageKind { get; set; } = EventDamageKinds.All;
        public EventDamageMode Mode { get; set; } = EventDamageMode.Percent;
        public int Percent { get; set; } = 100;
        public int AddDamage { get; set; }
        public int FixedDamage { get; set; }
        public long UpdatedAtUnix { get; set; }

        public void NormalizeAfterLoad()
        {
            Key = string.IsNullOrWhiteSpace(Key) ? MapName?.Trim() ?? string.Empty : Key.Trim();
            MapName = MapName?.Trim() ?? string.Empty;
            DamageKind = EventMapRuntimeService.NormalizeDamageKind(DamageKind);
            Percent = Math.Clamp(Percent, 0, 10000);
            if (FixedDamage < 0)
            {
                FixedDamage = 0;
            }
        }

        public EventDamageState CloneForPersistence()
        {
            return new EventDamageState
            {
                Key = Key,
                MapName = MapName,
                DamageKind = DamageKind,
                Mode = Mode,
                Percent = Percent,
                AddDamage = AddDamage,
                FixedDamage = FixedDamage,
                UpdatedAtUnix = UpdatedAtUnix
            };
        }
    }
}
