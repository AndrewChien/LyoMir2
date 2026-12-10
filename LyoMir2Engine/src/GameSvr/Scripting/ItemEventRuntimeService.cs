using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using SystemModule;

namespace GameSvr.Scripting
{
    public sealed class ItemEventRequest
    {
        public string Key { get; set; } = string.Empty;
        public string ItemName { get; set; } = string.Empty;
        public string EventType { get; set; } = ItemEventTypes.Any;
        public string Label { get; set; } = string.Empty;
        public string MapName { get; set; } = string.Empty;
        public string NpcName { get; set; } = string.Empty;
        public bool Enabled { get; set; } = true;
        public int MaxTriggerCount { get; set; }
        public bool RemoveAfterTrigger { get; set; }
    }

    public sealed class ItemEventRuntimeService
    {
        private const string DefaultLabelPrefix = "@ItemEvent";
        private static readonly Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions { WriteIndented = true };
        private readonly ConcurrentDictionary<string, ItemEventState> _events = new(StringComparer.OrdinalIgnoreCase);
        private readonly SystemModule.Common.BoundedSerialExecutor _saveExecutor = new(128);
        private string _stateFilePath;

        public void Initialize(string stateFilePath = null)
        {
            _stateFilePath = string.IsNullOrWhiteSpace(stateFilePath)
                ? ResolveDefaultStateFilePath()
                : Path.GetFullPath(stateFilePath);
            Load();
        }

        public bool TrySetItemEvent(ItemEventRequest request, out string message)
        {
            message = string.Empty;
            request ??= new ItemEventRequest();
            var itemName = NormalizeItemName(request.ItemName);
            if (string.IsNullOrWhiteSpace(itemName))
            {
                message = "item event item name is empty";
                return false;
            }

            if (!IsAnySelector(itemName) && M2Share.UserEngine?.GetStdItem(itemName) == null)
            {
                message = "item event item not found";
                return false;
            }

            var eventType = NormalizeEventType(request.EventType);
            var label = NormalizeLabel(request.Label);
            if (string.IsNullOrWhiteSpace(label))
            {
                label = BuildDefaultLabel(itemName, eventType);
            }

            var mapName = NormalizeMapName(request.MapName);
            if (!string.IsNullOrWhiteSpace(mapName) && M2Share.MapManager?.FindMap(mapName) == null)
            {
                message = "item event map not found";
                return false;
            }

            var key = NormalizeKey(request.Key);
            if (string.IsNullOrWhiteSpace(key))
            {
                key = BuildRuleKey(itemName, eventType, mapName, request.NpcName);
            }

            _events[key] = new ItemEventState
            {
                Key = key,
                ItemName = itemName,
                EventType = eventType,
                Label = label,
                MapName = mapName,
                NpcName = (request.NpcName ?? string.Empty).Trim(),
                Enabled = request.Enabled,
                MaxTriggerCount = Math.Max(0, request.MaxTriggerCount),
                RemoveAfterTrigger = request.RemoveAfterTrigger,
                UpdatedAtUnix = UnixNow()
            };
            Save();
            return true;
        }

        public bool TryRemoveItemEvent(string selector, out string message)
        {
            message = string.Empty;
            selector = (selector ?? string.Empty).Trim();
            if (IsAllSelector(selector))
            {
                _events.Clear();
                Save();
                return true;
            }

            var removed = 0;
            if (!string.IsNullOrWhiteSpace(selector) && _events.TryRemove(NormalizeKey(selector), out _))
            {
                removed++;
            }

            if (removed == 0 && !string.IsNullOrWhiteSpace(selector))
            {
                var itemName = NormalizeItemName(selector);
                foreach (var pair in _events.ToArray())
                {
                    if (string.Equals(pair.Value.ItemName, itemName, StringComparison.OrdinalIgnoreCase)
                        && _events.TryRemove(pair.Key, out _))
                    {
                        removed++;
                    }
                }
            }

            if (removed <= 0)
            {
                message = "item event not found";
                return false;
            }

            Save();
            return true;
        }

        public int TriggerItemEvent(TPlayObject player, TUserItem userItem, string eventType, string source = "", Envirnoment envir = null, string mapName = "")
        {
            if (player == null || userItem == null || userItem.wIndex <= 0)
            {
                return 0;
            }

            var itemName = M2Share.UserEngine?.GetStdItemName(userItem.wIndex);
            if (string.IsNullOrWhiteSpace(itemName))
            {
                return 0;
            }

            return TriggerItemEvent(player, itemName, userItem.MakeIndex, eventType, source, envir, mapName);
        }

        public int TriggerItemEvent(TPlayObject player, string itemName, int makeIndex, string eventType, string source = "", Envirnoment envir = null, string mapName = "")
        {
            if (player == null)
            {
                return 0;
            }

            itemName = NormalizeItemName(itemName);
            if (string.IsNullOrWhiteSpace(itemName))
            {
                return 0;
            }

            var normalizedType = NormalizeEventType(eventType);
            var currentMap = NormalizeMapName(mapName);
            if (string.IsNullOrWhiteSpace(currentMap))
            {
                currentMap = NormalizeMapName(envir?.sMapName ?? player.m_PEnvir?.sMapName ?? player.m_sMapName);
            }

            var triggered = 0;
            foreach (var pair in _events.ToArray())
            {
                var state = pair.Value;
                if (!Matches(state, itemName, normalizedType, currentMap))
                {
                    continue;
                }

                if (TriggerState(player, state, itemName, makeIndex, normalizedType, currentMap, source))
                {
                    triggered++;
                }
            }

            return triggered;
        }

        private bool TriggerState(
            TPlayObject player,
            ItemEventState state,
            string itemName,
            int makeIndex,
            string eventType,
            string mapName,
            string source)
        {
            var targetNpc = ResolveTargetNpc(state);
            if (player == null || state == null || targetNpc == null)
            {
                LogTriggerFailure(player, state, itemName, eventType, mapName, source, "target npc not ready");
                return false;
            }

            if (string.IsNullOrWhiteSpace(state.Label))
            {
                LogTriggerFailure(player, state, itemName, eventType, mapName, source, "label is empty");
                return false;
            }

            if (state.MaxTriggerCount > 0 && state.TriggerCount >= state.MaxTriggerCount)
            {
                return false;
            }

            var oldKey = player.m_sItemEventKey;
            var oldName = player.m_sItemEventName;
            var oldType = player.m_sItemEventType;
            var oldLabel = player.m_sItemEventLabel;
            var oldMap = player.m_sItemEventMapName;
            var oldNpc = player.m_sItemEventNpcName;
            var oldSource = player.m_sItemEventSource;
            var oldMakeIndex = player.m_nItemEventMakeIndex;
            try
            {
                player.m_sItemEventKey = state.Key;
                player.m_sItemEventName = itemName;
                player.m_sItemEventType = eventType;
                player.m_sItemEventLabel = state.Label;
                player.m_sItemEventMapName = mapName;
                player.m_sItemEventNpcName = state.NpcName;
                player.m_sItemEventSource = source ?? string.Empty;
                player.m_nItemEventMakeIndex = makeIndex;

                targetNpc.GotoLable(player, state.Label, false);
                state.TriggerCount++;
                state.LastTriggeredAtUnix = UnixNow();
                state.UpdatedAtUnix = state.LastTriggeredAtUnix;
                if (state.RemoveAfterTrigger || (state.MaxTriggerCount > 0 && state.TriggerCount >= state.MaxTriggerCount))
                {
                    _events.TryRemove(state.Key, out _);
                }

                Save();
                return true;
            }
            catch (Exception ex)
            {
                LogTriggerFailure(player, state, itemName, eventType, mapName, source, ex.Message);
                return false;
            }
            finally
            {
                player.m_sItemEventKey = oldKey;
                player.m_sItemEventName = oldName;
                player.m_sItemEventType = oldType;
                player.m_sItemEventLabel = oldLabel;
                player.m_sItemEventMapName = oldMap;
                player.m_sItemEventNpcName = oldNpc;
                player.m_sItemEventSource = oldSource;
                player.m_nItemEventMakeIndex = oldMakeIndex;
            }
        }

        private static bool Matches(ItemEventState state, string itemName, string eventType, string mapName)
        {
            if (state == null || !state.Enabled)
            {
                return false;
            }

            if (!IsAnySelector(state.ItemName) && !string.Equals(state.ItemName, itemName, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (!MatchesEventType(state.EventType, eventType))
            {
                return false;
            }

            if (!string.IsNullOrWhiteSpace(state.MapName)
                && !string.Equals(NormalizeMapName(state.MapName), mapName, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return true;
        }

        private static NormNpc ResolveTargetNpc(ItemEventState state)
        {
            var npcName = (state?.NpcName ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(npcName))
            {
                return M2Share.g_FunctionNPC;
            }

            return FindNpcByName(M2Share.UserEngine?.m_MerchantList, npcName)
                ?? FindNpcByName(M2Share.UserEngine?.QuestNPCList, npcName)
                ?? (string.Equals(M2Share.g_FunctionNPC?.m_sCharName, npcName, StringComparison.OrdinalIgnoreCase)
                    ? M2Share.g_FunctionNPC
                    : null);
        }

        private static NormNpc FindNpcByName<TNpc>(IEnumerable<TNpc> npcs, string npcName)
            where TNpc : NormNpc
        {
            if (npcs == null || string.IsNullOrWhiteSpace(npcName))
            {
                return null;
            }

            foreach (var npc in npcs)
            {
                if (npc != null && string.Equals(npc.m_sCharName, npcName, StringComparison.OrdinalIgnoreCase))
                {
                    return npc;
                }
            }

            return null;
        }

        public static string NormalizeEventType(string eventType)
        {
            var text = (eventType ?? string.Empty).Trim().ToUpperInvariant();
            return text switch
            {
                "" => ItemEventTypes.Any,
                "*" => ItemEventTypes.Any,
                "ALL" => ItemEventTypes.Any,
                "ANY" => ItemEventTypes.Any,
                "USEITEM" => ItemEventTypes.Use,
                "EAT" => ItemEventTypes.Use,
                "EQUIP" => ItemEventTypes.TakeOn,
                "TAKEON" => ItemEventTypes.TakeOn,
                "TAKEOFF" => ItemEventTypes.TakeOff,
                "PICKUP" => ItemEventTypes.PickUp,
                "PICK" => ItemEventTypes.PickUp,
                "DROP" => ItemEventTypes.Drop,
                "THROW" => ItemEventTypes.Drop,
                "WALK" => ItemEventTypes.MapTouch,
                "TOUCH" => ItemEventTypes.MapTouch,
                "MAP" => ItemEventTypes.MapTouch,
                _ => text
            };
        }

        public static string NormalizeLabel(string label)
        {
            label = (label ?? string.Empty).Trim();
            if (label.Length == 0)
            {
                return string.Empty;
            }

            return label[0] == '@' ? label : "@" + label;
        }

        public static string NormalizeKey(string key)
        {
            return (key ?? string.Empty).Trim();
        }

        private static bool MatchesEventType(string expected, string actual)
        {
            expected = NormalizeEventType(expected);
            actual = NormalizeEventType(actual);
            return string.Equals(expected, ItemEventTypes.Any, StringComparison.OrdinalIgnoreCase)
                || string.Equals(actual, ItemEventTypes.Any, StringComparison.OrdinalIgnoreCase)
                || string.Equals(expected, actual, StringComparison.OrdinalIgnoreCase);
        }

        private static string NormalizeItemName(string itemName)
        {
            return (itemName ?? string.Empty).Trim();
        }

        private static string NormalizeMapName(string mapName)
        {
            return (mapName ?? string.Empty).Trim();
        }

        private static string BuildDefaultLabel(string itemName, string eventType)
        {
            return DefaultLabelPrefix + eventType + itemName;
        }

        private static string BuildRuleKey(string itemName, string eventType, string mapName, string npcName)
        {
            var suffix = string.IsNullOrWhiteSpace(mapName) ? string.Empty : ":" + mapName.Trim();
            if (!string.IsNullOrWhiteSpace(npcName))
            {
                suffix += ":" + npcName.Trim();
            }

            return itemName + ":" + eventType + suffix;
        }

        private static bool IsAllSelector(string selector)
        {
            return string.IsNullOrWhiteSpace(selector)
                || string.Equals(selector, "*", StringComparison.OrdinalIgnoreCase)
                || string.Equals(selector, "ALL", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsAnySelector(string selector)
        {
            return string.Equals(selector, "*", StringComparison.OrdinalIgnoreCase)
                || string.Equals(selector, "ALL", StringComparison.OrdinalIgnoreCase)
                || string.Equals(selector, ItemEventTypes.Any, StringComparison.OrdinalIgnoreCase);
        }

        private static long UnixNow()
        {
            return DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }

        private void Load()
        {
            _events.Clear();
            if (string.IsNullOrWhiteSpace(_stateFilePath) || !File.Exists(_stateFilePath))
            {
                return;
            }

            try
            {
                var json = File.ReadAllText(_stateFilePath, Utf8NoBom);
                var document = JsonSerializer.Deserialize<ItemEventRuntimeDocument>(json, JsonOptions);
                if (document?.Events == null)
                {
                    return;
                }

                foreach (var state in document.Events)
                {
                    state.Normalize();
                    if (!string.IsNullOrWhiteSpace(state.Key) && !string.IsNullOrWhiteSpace(state.ItemName))
                    {
                        _events[state.Key] = state;
                    }
                }
            }
            catch (Exception ex)
            {
                M2Share.MainOutMessage("[ItemEventRuntime] load failed: " + ex.Message);
            }
        }

        private void Save()
        {
            if (string.IsNullOrWhiteSpace(_stateFilePath))
            {
                return;
            }

            _saveExecutor.Execute(() =>
            {
                try
                {
                    var directory = Path.GetDirectoryName(_stateFilePath);
                    if (!string.IsNullOrWhiteSpace(directory))
                    {
                        Directory.CreateDirectory(directory);
                    }

                    var document = new ItemEventRuntimeDocument
                    {
                        Events = _events.Values.OrderBy(item => item.Key, StringComparer.OrdinalIgnoreCase).ToList()
                    };
                    var json = JsonSerializer.Serialize(document, JsonOptions);
                    File.WriteAllText(_stateFilePath, json, Utf8NoBom);
                }
                catch (Exception ex)
                {
                    M2Share.MainOutMessage("[ItemEventRuntime] save failed: " + ex.Message);
                }
            });
        }

        private static string ResolveDefaultStateFilePath()
        {
            var envirRoot = !string.IsNullOrWhiteSpace(M2Share.sConfigPath) && M2Share.g_Config != null
                ? Path.Combine(M2Share.sConfigPath, M2Share.g_Config.sEnvirDir ?? string.Empty)
                : AppContext.BaseDirectory;
            return Path.Combine(Path.GetFullPath(envirRoot), "RuntimeState", "item-event-state.json");
        }

        private static void LogTriggerFailure(
            TPlayObject player,
            ItemEventState state,
            string itemName,
            string eventType,
            string mapName,
            string source,
            string reason)
        {
            M2Share.MainOutMessage(
                "[ItemEventRuntime] trigger failed"
                + " player=" + (player?.m_sCharName ?? string.Empty)
                + " key=" + (state?.Key ?? string.Empty)
                + " item=" + itemName
                + " type=" + eventType
                + " map=" + mapName
                + " source=" + (source ?? string.Empty)
                + " reason=" + (reason ?? string.Empty));
        }
    }

    public static class ItemEventTypes
    {
        public const string Any = "ANY";
        public const string Use = "USE";
        public const string TakeOn = "TAKEON";
        public const string TakeOff = "TAKEOFF";
        public const string PickUp = "PICKUP";
        public const string Drop = "DROP";
        public const string MapTouch = "MAPTOUCH";
    }

    internal sealed class ItemEventRuntimeDocument
    {
        public List<ItemEventState> Events { get; set; } = new();
    }

    internal sealed class ItemEventState
    {
        public string Key { get; set; } = string.Empty;
        public string ItemName { get; set; } = string.Empty;
        public string EventType { get; set; } = ItemEventTypes.Any;
        public string Label { get; set; } = string.Empty;
        public string MapName { get; set; } = string.Empty;
        public string NpcName { get; set; } = string.Empty;
        public bool Enabled { get; set; } = true;
        public int MaxTriggerCount { get; set; }
        public int TriggerCount { get; set; }
        public bool RemoveAfterTrigger { get; set; }
        public long UpdatedAtUnix { get; set; }
        public long LastTriggeredAtUnix { get; set; }

        public void Normalize()
        {
            Key = ItemEventRuntimeService.NormalizeKey(Key);
            ItemName = (ItemName ?? string.Empty).Trim();
            EventType = ItemEventRuntimeService.NormalizeEventType(EventType);
            Label = ItemEventRuntimeService.NormalizeLabel(Label);
            MapName = (MapName ?? string.Empty).Trim();
            NpcName = (NpcName ?? string.Empty).Trim();
            MaxTriggerCount = Math.Max(0, MaxTriggerCount);
            TriggerCount = Math.Max(0, TriggerCount);
        }
    }
}
