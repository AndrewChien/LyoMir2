namespace GameSvr.Scripting
{
    internal readonly struct ScriptVariableId
    {
        private readonly int _encodedValue;

        private ScriptVariableId(int value)
        {
            _encodedValue = value + 1;
        }

        public bool IsValid => _encodedValue > 0;

        public int Value => _encodedValue - 1;

        public static ScriptVariableId Parse(string variableName)
        {
            if (string.IsNullOrEmpty(variableName))
            {
                return default;
            }

            var value = M2Share.ParseValNameNo(variableName);
            return value >= 0 ? new ScriptVariableId(value) : default;
        }
    }

    internal readonly struct ScriptVariableParameter
    {
        public ScriptVariableParameter(string source, ScriptVariableId id)
        {
            Source = source;
            Id = id;
        }

        public string Source { get; }

        public ScriptVariableId Id { get; }
    }

    internal struct ScriptVariableParameterIds
    {
        public ScriptVariableParameter Param1;
        public ScriptVariableParameter Param2;
        public ScriptVariableParameter Param3;
        public ScriptVariableParameter Param4;
        public ScriptVariableParameter Param5;
        public ScriptVariableParameter Param6;
        public ScriptVariableParameter Param7;
        public ScriptVariableParameter Param8;
        public ScriptVariableParameter Param9;

        public readonly ScriptVariableParameter Get(int parameterIndex)
        {
            return parameterIndex switch
            {
                1 => Param1,
                2 => Param2,
                3 => Param3,
                4 => Param4,
                5 => Param5,
                6 => Param6,
                7 => Param7,
                8 => Param8,
                9 => Param9,
                _ => default
            };
        }
    }

    internal readonly struct ScriptVariableAccessSnapshot
    {
        public ScriptVariableAccessSnapshot(long preparedIds, long indexedResolutions, long fallbackResolutions)
        {
            PreparedIds = preparedIds;
            IndexedResolutions = indexedResolutions;
            FallbackResolutions = fallbackResolutions;
        }

        public long PreparedIds { get; }

        public long IndexedResolutions { get; }

        public long FallbackResolutions { get; }
    }

    internal static class ScriptVariableAccess
    {
        private static long _preparedIds;
        private static long _indexedResolutions;
        private static long _fallbackResolutions;

        public static void Prepare(TQuestActionInfo info)
        {
            if (info == null)
            {
                return;
            }

            info.VariableIds = new ScriptVariableParameterIds
            {
                Param1 = Prepare(info.sParam1),
                Param2 = Prepare(info.sParam2),
                Param3 = Prepare(info.sParam3),
                Param4 = Prepare(info.sParam4),
                Param5 = Prepare(info.sParam5),
                Param6 = Prepare(info.sParam6),
                Param7 = Prepare(info.sParam7),
                Param8 = Prepare(info.sParam8),
                Param9 = Prepare(info.sParam9)
            };
        }

        public static void Prepare(TQuestConditionInfo info)
        {
            if (info == null)
            {
                return;
            }

            info.VariableIds = new ScriptVariableParameterIds
            {
                Param1 = Prepare(info.sParam1),
                Param2 = Prepare(info.sParam2),
                Param3 = Prepare(info.sParam3),
                Param4 = Prepare(info.sParam4),
                Param5 = Prepare(info.sParam5),
                Param6 = Prepare(info.sParam6),
                Param7 = Prepare(info.sParam7),
                Param8 = Prepare(info.sParam8)
            };
        }

        public static bool TryResolvePrepared(TQuestActionInfo info, int parameterIndex, string currentName, out int value)
        {
            return TryResolvePrepared(info?.VariableIds.Get(parameterIndex) ?? default, currentName, out value);
        }

        public static bool TryResolvePrepared(TQuestConditionInfo info, int parameterIndex, string currentName, out int value)
        {
            return TryResolvePrepared(info?.VariableIds.Get(parameterIndex) ?? default, currentName, out value);
        }

        public static int Resolve(TQuestActionInfo info, int parameterIndex, string currentName)
        {
            if (TryResolvePrepared(info, parameterIndex, currentName, out var value))
            {
                return value;
            }

            return ResolveFallback(currentName);
        }

        public static int Resolve(TQuestConditionInfo info, int parameterIndex, string currentName)
        {
            if (TryResolvePrepared(info, parameterIndex, currentName, out var value))
            {
                return value;
            }

            return ResolveFallback(currentName);
        }

        public static ScriptVariableAccessSnapshot Snapshot()
        {
            return new ScriptVariableAccessSnapshot(
                Interlocked.Read(ref _preparedIds),
                Interlocked.Read(ref _indexedResolutions),
                Interlocked.Read(ref _fallbackResolutions));
        }

        internal static void ResetForTests()
        {
            Interlocked.Exchange(ref _preparedIds, 0);
            Interlocked.Exchange(ref _indexedResolutions, 0);
            Interlocked.Exchange(ref _fallbackResolutions, 0);
        }

        private static ScriptVariableParameter Prepare(string variableName)
        {
            var id = ScriptVariableId.Parse(variableName);
            if (!id.IsValid)
            {
                return default;
            }

            Interlocked.Increment(ref _preparedIds);
            return new ScriptVariableParameter(variableName, id);
        }

        private static bool TryResolvePrepared(ScriptVariableParameter parameter, string currentName, out int value)
        {
            if (IsEnabled()
                && parameter.Id.IsValid
                && (ReferenceEquals(parameter.Source, currentName)
                    || string.Equals(parameter.Source, currentName, StringComparison.OrdinalIgnoreCase)))
            {
                Interlocked.Increment(ref _indexedResolutions);
                value = parameter.Id.Value;
                return true;
            }

            value = -1;
            return false;
        }

        private static int ResolveFallback(string currentName)
        {
            Interlocked.Increment(ref _fallbackResolutions);
            return M2Share.GetValNameNo(currentName ?? string.Empty);
        }

        private static bool IsEnabled()
        {
            return M2Share.g_Config?.TxtScriptsVariableIntegerIdsEnabled ?? true;
        }
    }
}
