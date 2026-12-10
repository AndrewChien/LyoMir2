using System.Text;
using SystemModule.Common;

namespace GameSvr.Scripting
{
    public sealed class NationRuntimeService
    {
        public const int MaxNationId = 100;
        public const int NationValueCount = 7;

        private const string NamesSection = "Names";
        private const string KingsSection = "Kings";
        private const string ValuesSection = "Values";
        private const string WarsSection = "Wars";

        private readonly object _syncRoot = new();
        private readonly string[] _names = new string[MaxNationId + 1];
        private readonly string[] _kings = new string[MaxNationId + 1];
        private readonly int[,] _values = new int[MaxNationId + 1, NationValueCount];
        private readonly bool[,] _wars = new bool[MaxNationId + 1, MaxNationId + 1];
        private bool _loaded;
        private string _filePath;
        private ConfigTextEncodingInfo _encodingInfo;

        public void Initialize(string filePath = null)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_syncRoot, 38, "GameSvr/Scripting/NationRuntimeService.cs :: _syncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    _filePath = string.IsNullOrWhiteSpace(filePath)
                        ? ResolveDefaultFilePath()
                        : Path.GetFullPath(filePath);
                    LoadCore();
                }
            }
        }

        public string GetNationName(int nationId)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_syncRoot, 38, "GameSvr/Scripting/NationRuntimeService.cs :: _syncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    EnsureLoadedCore();
                    return IsValidNationId(nationId) ? _names[nationId] ?? string.Empty : string.Empty;
                }
            }
        }

        public bool NationNameExists(string nationName)
        {
            nationName = (nationName ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(nationName))
            {
                return false;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_syncRoot, 38, "GameSvr/Scripting/NationRuntimeService.cs :: _syncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    EnsureLoadedCore();
                    for (var i = 1; i <= MaxNationId; i++)
                    {
                        if (string.Equals(_names[i], nationName, StringComparison.OrdinalIgnoreCase))
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        public bool TrySetNationName(int nationId, string nationName)
        {
            if (!IsValidNationId(nationId))
            {
                return false;
            }

            nationName = (nationName ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(nationName))
            {
                return false;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_syncRoot, 38, "GameSvr/Scripting/NationRuntimeService.cs :: _syncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    EnsureLoadedCore();
                    _names[nationId] = nationName;
                    SaveCore();
                    return true;
                }
            }
        }

        public bool TryJoinNation(TPlayObject playObject, int nationId)
        {
            if (playObject == null || !IsValidNationId(nationId))
            {
                return false;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_syncRoot, 38, "GameSvr/Scripting/NationRuntimeService.cs :: _syncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    EnsureLoadedCore();
                    if (string.IsNullOrWhiteSpace(_names[nationId]))
                    {
                        return false;
                    }
                }
            }

            playObject.SetScriptNationId(nationId);
            return true;
        }

        public void ExitNation(TPlayObject playObject)
        {
            playObject?.SetScriptNationId(0);
        }

        public bool IsNationKing(string playerName, int nationId)
        {
            playerName = (playerName ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(playerName))
            {
                return false;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_syncRoot, 38, "GameSvr/Scripting/NationRuntimeService.cs :: _syncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    EnsureLoadedCore();
                    if (nationId > 0)
                    {
                        return IsValidNationId(nationId)
                            && string.Equals(_kings[nationId], playerName, StringComparison.OrdinalIgnoreCase);
                    }

                    for (var i = 1; i <= MaxNationId; i++)
                    {
                        if (string.Equals(_kings[i], playerName, StringComparison.OrdinalIgnoreCase))
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        public bool TrySetNationKing(int nationId, string playerName)
        {
            if (!IsValidNationId(nationId))
            {
                return false;
            }

            playerName = (playerName ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(playerName))
            {
                return false;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_syncRoot, 38, "GameSvr/Scripting/NationRuntimeService.cs :: _syncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    EnsureLoadedCore();
                    _kings[nationId] = playerName;
                    SaveCore();
                    return true;
                }
            }
        }

        public bool TryDeclareNationWar(TPlayObject playObject, int targetNationId)
        {
            if (playObject == null || !IsValidNationId(targetNationId))
            {
                return false;
            }

            var sourceNationId = playObject.GetScriptNationId();
            if (!IsValidNationId(sourceNationId) || sourceNationId == targetNationId)
            {
                return false;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_syncRoot, 38, "GameSvr/Scripting/NationRuntimeService.cs :: _syncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    EnsureLoadedCore();
                    if (string.IsNullOrWhiteSpace(_names[sourceNationId])
                        || string.IsNullOrWhiteSpace(_names[targetNationId])
                        || !string.Equals(_kings[sourceNationId], playObject.m_sCharName, StringComparison.OrdinalIgnoreCase))
                    {
                        return false;
                    }

                    _wars[sourceNationId, targetNationId] = true;
                    _wars[targetNationId, sourceNationId] = true;
                    SaveCore();
                    return true;
                }
            }
        }

        public bool AreNationsAtWar(int nationId, int targetNationId)
        {
            if (!IsValidNationId(nationId)
                || !IsValidNationId(targetNationId)
                || nationId == targetNationId)
            {
                return false;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_syncRoot, 38, "GameSvr/Scripting/NationRuntimeService.cs :: _syncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    EnsureLoadedCore();
                    return _wars[nationId, targetNationId];
                }
            }
        }

        public int GetNationValue(int nationId, int valueIndex)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_syncRoot, 38, "GameSvr/Scripting/NationRuntimeService.cs :: _syncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    EnsureLoadedCore();
                    return IsValidNationId(nationId) && IsValidValueIndex(valueIndex)
                        ? _values[nationId, valueIndex]
                        : 0;
                }
            }
        }

        public bool TrySetNationValue(TPlayObject playObject, int nationId, int valueIndex, char method, int value)
        {
            if (nationId == 0)
            {
                nationId = playObject?.GetScriptNationId() ?? 0;
            }

            if (!IsValidNationId(nationId) || !IsValidValueIndex(valueIndex))
            {
                return false;
            }

            if (method == '>')
            {
                method = '+';
            }

            if (method != '=' && method != '+' && method != '-')
            {
                return false;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_syncRoot, 38, "GameSvr/Scripting/NationRuntimeService.cs :: _syncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    EnsureLoadedCore();
                    var currentValue = _values[nationId, valueIndex];
                    var nextValue = method switch
                    {
                        '=' => value,
                        '+' => ClampToInt((long)currentValue + value),
                        '-' => ClampToInt((long)currentValue - value),
                        _ => currentValue
                    };

                    _values[nationId, valueIndex] = nextValue;
                    SaveCore();
                    return true;
                }
            }
        }

        public int GetNationPeopleCount(int nationId)
        {
            if (!IsValidNationId(nationId) || M2Share.UserEngine == null)
            {
                return 0;
            }

            var count = 0;
            foreach (var playObject in M2Share.UserEngine.PlayObjects ?? Enumerable.Empty<TPlayObject>())
            {
                if (IsActiveNationPlayer(playObject, nationId))
                {
                    count++;
                }
            }

            foreach (var playObject in M2Share.UserEngine.SnapshotActiveAIPlayObjects())
            {
                if (IsActiveNationPlayer(playObject, nationId))
                {
                    count++;
                }
            }

            return count;
        }

        private void EnsureLoadedCore()
        {
            if (!_loaded)
            {
                _filePath = string.IsNullOrWhiteSpace(_filePath) ? ResolveDefaultFilePath() : _filePath;
                LoadCore();
            }
        }

        private void LoadCore()
        {
            Array.Clear(_names, 0, _names.Length);
            Array.Clear(_kings, 0, _kings.Length);
            Array.Clear(_values, 0, _values.Length);
            Array.Clear(_wars, 0, _wars.Length);

            _filePath = string.IsNullOrWhiteSpace(_filePath) ? ResolveDefaultFilePath() : _filePath;
            _encodingInfo = File.Exists(_filePath)
                ? ConfigTextEncoding.DetectFile(_filePath)
                : ConfigTextEncoding.Utf8WithoutBom;

            if (!File.Exists(_filePath))
            {
                _loaded = true;
                return;
            }

            var section = string.Empty;
            foreach (var line in File.ReadAllLines(_filePath, _encodingInfo.Encoding))
            {
                var trimmed = line.Trim();
                if (string.IsNullOrWhiteSpace(trimmed) || trimmed.StartsWith(';'))
                {
                    continue;
                }

                if (TryReadSectionName(trimmed, out var sectionName))
                {
                    section = sectionName;
                    continue;
                }

                var equalIndex = trimmed.IndexOf('=');
                if (equalIndex <= 0)
                {
                    continue;
                }

                var key = trimmed[..equalIndex].Trim();
                var value = trimmed[(equalIndex + 1)..].Trim();
                if (string.Equals(section, NamesSection, StringComparison.OrdinalIgnoreCase)
                    && TryParseNumberedKey(key, "NationalNames", 1, MaxNationId, out var nationId))
                {
                    _names[nationId] = value;
                    continue;
                }

                if (string.Equals(section, KingsSection, StringComparison.OrdinalIgnoreCase)
                    && TryParseNumberedKey(key, "King", 1, MaxNationId, out nationId))
                {
                    _kings[nationId] = value;
                    continue;
                }

                if (string.Equals(section, ValuesSection, StringComparison.OrdinalIgnoreCase)
                    && TryParseNationValueKey(key, out nationId, out var valueIndex)
                    && int.TryParse(value, out var nationValue))
                {
                    _values[nationId, valueIndex] = nationValue;
                    continue;
                }

                if (string.Equals(section, WarsSection, StringComparison.OrdinalIgnoreCase)
                    && TryParseNumberedKey(key, "War", 1, MaxNationId, out nationId))
                {
                    foreach (var targetText in value.Split(new[] { ',', ';', ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        if (int.TryParse(targetText.Trim(), out var targetNationId)
                            && IsValidNationId(targetNationId)
                            && targetNationId != nationId)
                        {
                            _wars[nationId, targetNationId] = true;
                            _wars[targetNationId, nationId] = true;
                        }
                    }
                }
            }

            _loaded = true;
        }

        private void SaveCore()
        {
            _filePath = string.IsNullOrWhiteSpace(_filePath) ? ResolveDefaultFilePath() : _filePath;
            _encodingInfo ??= File.Exists(_filePath)
                ? ConfigTextEncoding.DetectFile(_filePath)
                : ConfigTextEncoding.Utf8WithoutBom;

            var directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var lines = new List<string>();
            if (File.Exists(_filePath))
            {
                var section = string.Empty;
                foreach (var line in File.ReadAllLines(_filePath, _encodingInfo.Encoding))
                {
                    var trimmed = line.Trim();
                    if (TryReadSectionName(trimmed, out var sectionName))
                    {
                        section = sectionName;
                    }

                    if (IsManagedSection(section))
                    {
                        continue;
                    }

                    lines.Add(line);
                }

                while (lines.Count > 0 && string.IsNullOrWhiteSpace(lines[^1]))
                {
                    lines.RemoveAt(lines.Count - 1);
                }

                if (lines.Count > 0)
                {
                    lines.Add(string.Empty);
                }
            }

            AppendNames(lines);
            AppendKings(lines);
            AppendValues(lines);
            AppendWars(lines);

            using var writer = new StreamWriter(
                File.Open(_filePath, FileMode.Create, FileAccess.Write, FileShare.ReadWrite),
                _encodingInfo.Encoding);
            foreach (var line in lines)
            {
                writer.WriteLine(line);
            }
        }

        private void AppendNames(List<string> lines)
        {
            lines.Add("[" + NamesSection + "]");
            for (var i = 1; i <= MaxNationId; i++)
            {
                lines.Add("NationalNames" + i + "=" + (_names[i] ?? string.Empty));
            }
        }

        private void AppendKings(List<string> lines)
        {
            var hasKing = false;
            for (var i = 1; i <= MaxNationId; i++)
            {
                if (!string.IsNullOrWhiteSpace(_kings[i]))
                {
                    hasKing = true;
                    break;
                }
            }

            if (!hasKing)
            {
                return;
            }

            lines.Add(string.Empty);
            lines.Add("[" + KingsSection + "]");
            for (var i = 1; i <= MaxNationId; i++)
            {
                if (!string.IsNullOrWhiteSpace(_kings[i]))
                {
                    lines.Add("King" + i + "=" + _kings[i]);
                }
            }
        }

        private void AppendValues(List<string> lines)
        {
            var hasValue = false;
            for (var nationId = 1; nationId <= MaxNationId && !hasValue; nationId++)
            {
                for (var valueIndex = 0; valueIndex < NationValueCount; valueIndex++)
                {
                    if (_values[nationId, valueIndex] != 0)
                    {
                        hasValue = true;
                        break;
                    }
                }
            }

            if (!hasValue)
            {
                return;
            }

            lines.Add(string.Empty);
            lines.Add("[" + ValuesSection + "]");
            for (var nationId = 1; nationId <= MaxNationId; nationId++)
            {
                for (var valueIndex = 0; valueIndex < NationValueCount; valueIndex++)
                {
                    if (_values[nationId, valueIndex] != 0)
                    {
                        lines.Add("Nation" + nationId + "Value" + valueIndex + "=" + _values[nationId, valueIndex]);
                    }
                }
            }
        }

        private void AppendWars(List<string> lines)
        {
            var hasWar = false;
            for (var nationId = 1; nationId <= MaxNationId && !hasWar; nationId++)
            {
                for (var targetNationId = 1; targetNationId <= MaxNationId; targetNationId++)
                {
                    if (_wars[nationId, targetNationId])
                    {
                        hasWar = true;
                        break;
                    }
                }
            }

            if (!hasWar)
            {
                return;
            }

            lines.Add(string.Empty);
            lines.Add("[" + WarsSection + "]");
            for (var nationId = 1; nationId <= MaxNationId; nationId++)
            {
                var targets = new List<int>();
                for (var targetNationId = 1; targetNationId <= MaxNationId; targetNationId++)
                {
                    if (_wars[nationId, targetNationId])
                    {
                        targets.Add(targetNationId);
                    }
                }

                if (targets.Count > 0)
                {
                    lines.Add("War" + nationId + "=" + string.Join(",", targets));
                }
            }
        }

        private static bool IsActiveNationPlayer(TPlayObject playObject, int nationId)
        {
            return playObject != null
                && !playObject.m_boGhost
                && !string.IsNullOrWhiteSpace(playObject.m_sCharName)
                && playObject.GetScriptNationId() == nationId;
        }

        private static bool IsValidNationId(int nationId)
        {
            return nationId >= 1 && nationId <= MaxNationId;
        }

        private static bool IsValidValueIndex(int valueIndex)
        {
            return valueIndex >= 0 && valueIndex < NationValueCount;
        }

        private static bool IsManagedSection(string section)
        {
            return string.Equals(section, NamesSection, StringComparison.OrdinalIgnoreCase)
                || string.Equals(section, KingsSection, StringComparison.OrdinalIgnoreCase)
                || string.Equals(section, ValuesSection, StringComparison.OrdinalIgnoreCase)
                || string.Equals(section, WarsSection, StringComparison.OrdinalIgnoreCase);
        }

        private static bool TryReadSectionName(string text, out string sectionName)
        {
            sectionName = string.Empty;
            if (string.IsNullOrWhiteSpace(text) || text.Length < 3 || text[0] != '[' || text[^1] != ']')
            {
                return false;
            }

            sectionName = text[1..^1].Trim();
            return !string.IsNullOrWhiteSpace(sectionName);
        }

        private static bool TryParseNumberedKey(string key, string prefix, int minValue, int maxValue, out int number)
        {
            number = 0;
            if (string.IsNullOrWhiteSpace(key)
                || !key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return int.TryParse(key[prefix.Length..], out number)
                && number >= minValue
                && number <= maxValue;
        }

        private static bool TryParseNationValueKey(string key, out int nationId, out int valueIndex)
        {
            nationId = 0;
            valueIndex = 0;
            if (string.IsNullOrWhiteSpace(key)
                || !key.StartsWith("Nation", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var valueTextIndex = key.IndexOf("Value", "Nation".Length, StringComparison.OrdinalIgnoreCase);
            if (valueTextIndex <= "Nation".Length)
            {
                return false;
            }

            return int.TryParse(key["Nation".Length..valueTextIndex], out nationId)
                && int.TryParse(key[(valueTextIndex + "Value".Length)..], out valueIndex)
                && IsValidNationId(nationId)
                && IsValidValueIndex(valueIndex);
        }

        private static int ClampToInt(long value)
        {
            if (value > int.MaxValue)
            {
                return int.MaxValue;
            }

            if (value < int.MinValue)
            {
                return int.MinValue;
            }

            return (int)value;
        }

        private static string ResolveDefaultFilePath()
        {
            var basePath = string.IsNullOrWhiteSpace(M2Share.sConfigPath)
                ? AppContext.BaseDirectory
                : M2Share.sConfigPath;
            var envirDir = M2Share.g_Config?.sEnvirDir ?? "Envir";
            return Path.Combine(basePath, envirDir, "Nations", "Nations.ini");
        }
    }
}
