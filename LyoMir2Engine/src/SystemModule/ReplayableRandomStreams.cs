using System;
using System.Threading;

namespace SystemModule
{
    public enum RandomStreamRolloutMode : byte
    {
        Disabled = 0,
        Shadow = 1,
        Authority = 2
    }

    public enum RandomStreamSystem : byte
    {
        Utility = 0,
        World = 1,
        Ai = 2,
        Combat = 3,
        Loot = 4,
        Script = 5,
        Network = 6,
        Persistence = 7
    }

    public readonly struct RandomStreamSnapshot
    {
        public RandomStreamSnapshot(ulong streamKey, ulong state0, ulong state1, ulong state2, ulong state3, ulong drawCount)
        {
            StreamKey = streamKey;
            State0 = state0;
            State1 = state1;
            State2 = state2;
            State3 = state3;
            DrawCount = drawCount;
        }

        public ulong StreamKey { get; }
        public ulong State0 { get; }
        public ulong State1 { get; }
        public ulong State2 { get; }
        public ulong State3 { get; }
        public ulong DrawCount { get; }
    }

    public readonly struct RandomStreamMetricsSnapshot
    {
        public RandomStreamMetricsSnapshot(long draws, long activeStreams, long streamRejections, long legacyFallbacks,
            long shadowChecks, long shadowMismatches, long crossThreadRejections, long replayRestores)
        {
            Draws = draws;
            ActiveStreams = activeStreams;
            StreamRejections = streamRejections;
            LegacyFallbacks = legacyFallbacks;
            ShadowChecks = shadowChecks;
            ShadowMismatches = shadowMismatches;
            CrossThreadRejections = crossThreadRejections;
            ReplayRestores = replayRestores;
        }

        public long Draws { get; }
        public long ActiveStreams { get; }
        public long StreamRejections { get; }
        public long LegacyFallbacks { get; }
        public long ShadowChecks { get; }
        public long ShadowMismatches { get; }
        public long CrossThreadRejections { get; }
        public long ReplayRestores { get; }
    }

    public sealed class RandomStreamOptions
    {
        public const int DefaultCapacity = 4096;
        public const ulong DefaultRootSeed = 0x4C796F4D697232UL;

        public RandomStreamOptions(RandomStreamRolloutMode mode, ulong rootSeed, int capacity)
        {
            if (capacity < 16 || capacity > 65536)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity));
            }

            Mode = mode;
            RootSeed = rootSeed;
            Capacity = RoundUpPowerOfTwo(capacity);
        }

        public RandomStreamRolloutMode Mode { get; }
        public ulong RootSeed { get; }
        public int Capacity { get; }

        public static RandomStreamOptions FromEnvironment()
        {
            string modeValue = Environment.GetEnvironmentVariable("LYOMIR_RANDOM_STREAM_MODE") ?? string.Empty;
            RandomStreamRolloutMode mode;
            switch (modeValue.Trim().ToUpperInvariant())
            {
                case "SHADOW":
                    mode = RandomStreamRolloutMode.Shadow;
                    break;
                case "AUTHORITY":
                    mode = RandomStreamRolloutMode.Authority;
                    break;
                default:
                    mode = RandomStreamRolloutMode.Disabled;
                    break;
            }

            ulong rootSeed = DefaultRootSeed;
            string seedValue = Environment.GetEnvironmentVariable("LYOMIR_RANDOM_ROOT_SEED");
            if (!string.IsNullOrWhiteSpace(seedValue))
            {
                bool parsed;
                ulong parsedSeed;
                if (seedValue.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                {
                    parsed = ulong.TryParse(seedValue.Substring(2), System.Globalization.NumberStyles.HexNumber,
                        System.Globalization.CultureInfo.InvariantCulture, out parsedSeed);
                }
                else
                {
                    parsed = ulong.TryParse(seedValue, out parsedSeed);
                }
                if (parsed)
                {
                    rootSeed = parsedSeed;
                }
            }

            int capacity = DefaultCapacity;
            string capacityValue = Environment.GetEnvironmentVariable("LYOMIR_RANDOM_MAX_STREAMS");
            if (!int.TryParse(capacityValue, out int parsedCapacity) || parsedCapacity < 16 || parsedCapacity > 65536)
            {
                parsedCapacity = DefaultCapacity;
            }
            capacity = parsedCapacity;
            return new RandomStreamOptions(mode, rootSeed, capacity);
        }

        private static int RoundUpPowerOfTwo(int value)
        {
            value--;
            value |= value >> 1;
            value |= value >> 2;
            value |= value >> 4;
            value |= value >> 8;
            value |= value >> 16;
            return value + 1;
        }
    }

    public static class RandomStreamContext
    {
        private const ulong GlobalShardKey = 0xA3F17C29D84E650BUL;
        [ThreadStatic] private static ulong _shardKey;
        [ThreadStatic] private static RandomStreamSystem _system;
        [ThreadStatic] private static int _depth;

        public static Scope Enter(string shardId, RandomStreamSystem system)
        {
            if (shardId == null)
            {
                throw new ArgumentNullException(nameof(shardId));
            }
            return Enter(StableHash(shardId), system);
        }

        public static Scope EnterGlobal(RandomStreamSystem system)
        {
            return Enter(GlobalShardKey, system);
        }

        public static Scope EnterSystem(RandomStreamSystem system)
        {
            GetCurrent(out ulong shardKey, out RandomStreamSystem _);
            return Enter(shardKey, system);
        }

        public static Scope Enter(ulong shardKey, RandomStreamSystem system)
        {
            ulong previousShardKey = _shardKey;
            RandomStreamSystem previousSystem = _system;
            int previousDepth = _depth;
            _shardKey = shardKey == 0 ? GlobalShardKey : shardKey;
            _system = system;
            _depth = previousDepth + 1;
            return new Scope(previousShardKey, previousSystem, previousDepth);
        }

        internal static void GetCurrent(out ulong shardKey, out RandomStreamSystem system)
        {
            if (_depth == 0)
            {
                shardKey = GlobalShardKey;
                system = RandomStreamSystem.Utility;
                return;
            }
            shardKey = _shardKey;
            system = _system;
        }

        public static ulong StableHash(string value)
        {
            if (value == null)
            {
                throw new ArgumentNullException(nameof(value));
            }

            const ulong offset = 14695981039346656037UL;
            const ulong prime = 1099511628211UL;
            ulong hash = offset;
            for (int index = 0; index < value.Length; index++)
            {
                char character = value[index];
                hash ^= (byte)character;
                hash *= prime;
                hash ^= (byte)(character >> 8);
                hash *= prime;
            }
            return hash == 0 ? GlobalShardKey : hash;
        }

        public readonly struct Scope : IDisposable
        {
            private readonly ulong _previousShardKey;
            private readonly RandomStreamSystem _previousSystem;
            private readonly int _previousDepth;

            internal Scope(ulong previousShardKey, RandomStreamSystem previousSystem, int previousDepth)
            {
                _previousShardKey = previousShardKey;
                _previousSystem = previousSystem;
                _previousDepth = previousDepth;
            }

            public void Dispose()
            {
                _shardKey = _previousShardKey;
                _system = _previousSystem;
                _depth = _previousDepth;
            }
        }
    }

    public static class RandomStreamRuntime
    {
        private static RuntimeState _state = new RuntimeState(RandomStreamOptions.FromEnvironment());

        public static RandomStreamRolloutMode Mode => Volatile.Read(ref _state).Options.Mode;

        public static void Configure(RandomStreamOptions options)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }
            Volatile.Write(ref _state, new RuntimeState(options));
        }

        public static void ReloadFromEnvironment()
        {
            Configure(RandomStreamOptions.FromEnvironment());
        }

        public static RandomStreamMetricsSnapshot GetMetrics()
        {
            ReplayableRandomRegistry registry = Volatile.Read(ref _state).Registry;
            return registry == null ? default(RandomStreamMetricsSnapshot) : registry.GetMetrics();
        }

        public static bool TryCaptureCurrent(out RandomStreamSnapshot snapshot)
        {
            RuntimeState state = Volatile.Read(ref _state);
            if (state.Registry == null)
            {
                snapshot = default(RandomStreamSnapshot);
                return false;
            }
            RandomStreamContext.GetCurrent(out ulong shardKey, out RandomStreamSystem system);
            return state.Registry.TryCapture(ComposeKey(shardKey, system), out snapshot);
        }

        public static bool TryRestoreCurrent(in RandomStreamSnapshot snapshot)
        {
            RuntimeState state = Volatile.Read(ref _state);
            if (state.Registry == null)
            {
                return false;
            }
            RandomStreamContext.GetCurrent(out ulong shardKey, out RandomStreamSystem system);
            return state.Registry.TryRestore(ComposeKey(shardKey, system), in snapshot);
        }

        internal static int Next(Func<int> legacy)
        {
            RuntimeState state = Volatile.Read(ref _state);
            if (state.Options.Mode == RandomStreamRolloutMode.Disabled)
            {
                return legacy();
            }

            RandomStreamContext.GetCurrent(out ulong shardKey, out RandomStreamSystem system);
            ulong streamKey = ComposeKey(shardKey, system);
            if (state.Options.Mode == RandomStreamRolloutMode.Shadow)
            {
                int value = legacy();
                if (state.Registry.TryNext(streamKey, 0, int.MaxValue, false, out int shadowValue))
                {
                    state.Registry.RecordShadowCheck(shadowValue, 0, int.MaxValue, false);
                }
                else
                {
                    state.Registry.RecordShadowFailure();
                }
                return value;
            }

            if (state.Registry.TryNext(streamKey, 0, int.MaxValue, false, out int authorityValue))
            {
                return authorityValue;
            }

            state.Registry.RecordLegacyFallback();
            return legacy();
        }
        internal static int Next(int maxValue, Func<int, int> legacy)
        {
            if (maxValue < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxValue));
            }
            if (maxValue == 0)
            {
                return 0;
            }

            RuntimeState state = Volatile.Read(ref _state);
            if (state.Options.Mode == RandomStreamRolloutMode.Disabled)
            {
                return legacy(maxValue);
            }

            RandomStreamContext.GetCurrent(out ulong shardKey, out RandomStreamSystem system);
            ulong streamKey = ComposeKey(shardKey, system);
            if (state.Options.Mode == RandomStreamRolloutMode.Shadow)
            {
                int value = legacy(maxValue);
                if (state.Registry.TryNext(streamKey, 0, maxValue, false, out int shadowValue))
                {
                    state.Registry.RecordShadowCheck(shadowValue, 0, maxValue, false);
                }
                else
                {
                    state.Registry.RecordShadowFailure();
                }
                return value;
            }

            if (state.Registry.TryNext(streamKey, 0, maxValue, false, out int authorityValue))
            {
                return authorityValue;
            }

            state.Registry.RecordLegacyFallback();
            return legacy(maxValue);
        }

        internal static int Next(int minValue, int maxValue, Func<int, int, int> legacy)
        {
            if (minValue > maxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(minValue));
            }
            if (minValue == maxValue)
            {
                return minValue;
            }
            return NextCore(minValue, maxValue, false, legacy);
        }

        internal static int NextInclusive(int minValue, int maxValue, Func<int, int, int> legacy)
        {
            if (minValue > maxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(minValue));
            }
            return NextCore(minValue, maxValue, true, legacy);
        }

        private static int NextCore(int minValue, int maxValue, bool inclusive, Func<int, int, int> legacy)
        {
            RuntimeState state = Volatile.Read(ref _state);
            if (state.Options.Mode == RandomStreamRolloutMode.Disabled)
            {
                return legacy(minValue, inclusive ? unchecked(maxValue + 1) : maxValue);
            }

            RandomStreamContext.GetCurrent(out ulong shardKey, out RandomStreamSystem system);
            ulong streamKey = ComposeKey(shardKey, system);
            if (state.Options.Mode == RandomStreamRolloutMode.Shadow)
            {
                int value = legacy(minValue, inclusive ? unchecked(maxValue + 1) : maxValue);
                if (state.Registry.TryNext(streamKey, minValue, maxValue, inclusive, out int shadowValue))
                {
                    state.Registry.RecordShadowCheck(shadowValue, minValue, maxValue, inclusive);
                }
                else
                {
                    state.Registry.RecordShadowFailure();
                }
                return value;
            }

            if (state.Registry.TryNext(streamKey, minValue, maxValue, inclusive, out int authorityValue))
            {
                return authorityValue;
            }

            state.Registry.RecordLegacyFallback();
            return legacy(minValue, inclusive ? unchecked(maxValue + 1) : maxValue);
        }

        private static ulong ComposeKey(ulong shardKey, RandomStreamSystem system)
        {
            ulong value = shardKey ^ ((ulong)system + 0x9E3779B97F4A7C15UL);
            value ^= value >> 30;
            value *= 0xBF58476D1CE4E5B9UL;
            value ^= value >> 27;
            value *= 0x94D049BB133111EBUL;
            value ^= value >> 31;
            return value == 0 ? 0xD1B54A32D192ED03UL : value;
        }

        private sealed class RuntimeState
        {
            public RuntimeState(RandomStreamOptions options)
            {
                Options = options;
                Registry = options.Mode == RandomStreamRolloutMode.Disabled
                    ? null
                    : new ReplayableRandomRegistry(options.RootSeed, options.Capacity);
            }

            public RandomStreamOptions Options { get; }
            public ReplayableRandomRegistry Registry { get; }
        }
    }

    internal sealed class ReplayableRandomRegistry
    {
        private readonly ulong _rootSeed;
        private readonly ReplayableRandomStream[] _streams;
        private readonly long[] _keys;
        private readonly int[] _initialized;
        private readonly int _mask;
        private long _draws;
        private long _activeStreams;
        private long _streamRejections;
        private long _legacyFallbacks;
        private long _shadowChecks;
        private long _shadowMismatches;
        private long _crossThreadRejections;
        private long _replayRestores;

        public ReplayableRandomRegistry(ulong rootSeed, int capacity)
        {
            _rootSeed = rootSeed;
            _streams = new ReplayableRandomStream[capacity];
            _keys = new long[capacity];
            _initialized = new int[capacity];
            _mask = capacity - 1;
            for (int index = 0; index < capacity; index++)
            {
                _streams[index] = new ReplayableRandomStream();
            }
        }

        public bool TryNext(ulong key, int minValue, int maxValue, bool inclusive, out int value)
        {
            if (!TryGetStream(key, out ReplayableRandomStream stream))
            {
                value = 0;
                return false;
            }
            if (!stream.TryNext(minValue, maxValue, inclusive, out value))
            {
                Interlocked.Increment(ref _crossThreadRejections);
                return false;
            }
            Interlocked.Increment(ref _draws);
            return true;
        }

        public bool TryCapture(ulong key, out RandomStreamSnapshot snapshot)
        {
            if (!TryFindStream(key, out ReplayableRandomStream stream))
            {
                snapshot = default(RandomStreamSnapshot);
                return false;
            }
            return stream.TryCapture(key, out snapshot);
        }

        public bool TryRestore(ulong key, in RandomStreamSnapshot snapshot)
        {
            if (snapshot.StreamKey != key || !TryGetStream(key, out ReplayableRandomStream stream))
            {
                return false;
            }
            if (!stream.TryRestore(in snapshot))
            {
                Interlocked.Increment(ref _crossThreadRejections);
                return false;
            }
            Interlocked.Increment(ref _replayRestores);
            return true;
        }

        public void RecordShadowCheck(int value, int minValue, int maxValue, bool inclusive)
        {
            Interlocked.Increment(ref _shadowChecks);
            bool invalid = value < minValue || (inclusive ? value > maxValue : value >= maxValue);
            if (invalid)
            {
                Interlocked.Increment(ref _shadowMismatches);
            }
        }

        public void RecordShadowFailure()
        {
            Interlocked.Increment(ref _shadowChecks);
            Interlocked.Increment(ref _shadowMismatches);
        }

        public void RecordLegacyFallback()
        {
            Interlocked.Increment(ref _legacyFallbacks);
        }

        public RandomStreamMetricsSnapshot GetMetrics()
        {
            return new RandomStreamMetricsSnapshot(
                Interlocked.Read(ref _draws),
                Interlocked.Read(ref _activeStreams),
                Interlocked.Read(ref _streamRejections),
                Interlocked.Read(ref _legacyFallbacks),
                Interlocked.Read(ref _shadowChecks),
                Interlocked.Read(ref _shadowMismatches),
                Interlocked.Read(ref _crossThreadRejections),
                Interlocked.Read(ref _replayRestores));
        }

        private bool TryGetStream(ulong key, out ReplayableRandomStream stream)
        {
            int start = (int)key & _mask;
            long signedKey = unchecked((long)key);
            for (int probe = 0; probe < _streams.Length; probe++)
            {
                int index = (start + probe) & _mask;
                long observed = Volatile.Read(ref _keys[index]);
                if (observed == signedKey)
                {
                    WaitUntilInitialized(index);
                    stream = _streams[index];
                    return true;
                }
                if (observed == 0 && Interlocked.CompareExchange(ref _keys[index], signedKey, 0) == 0)
                {
                    _streams[index].Initialize(DeriveSeed(_rootSeed, key));
                    Volatile.Write(ref _initialized[index], 1);
                    Interlocked.Increment(ref _activeStreams);
                    stream = _streams[index];
                    return true;
                }
            }
            Interlocked.Increment(ref _streamRejections);
            stream = null;
            return false;
        }

        private bool TryFindStream(ulong key, out ReplayableRandomStream stream)
        {
            int start = (int)key & _mask;
            long signedKey = unchecked((long)key);
            for (int probe = 0; probe < _streams.Length; probe++)
            {
                int index = (start + probe) & _mask;
                long observed = Volatile.Read(ref _keys[index]);
                if (observed == signedKey)
                {
                    WaitUntilInitialized(index);
                    stream = _streams[index];
                    return true;
                }
                if (observed == 0)
                {
                    break;
                }
            }
            stream = null;
            return false;
        }

        private void WaitUntilInitialized(int index)
        {
            SpinWait spinner = default(SpinWait);
            while (Volatile.Read(ref _initialized[index]) == 0)
            {
                spinner.SpinOnce();
            }
        }

        private static ulong DeriveSeed(ulong rootSeed, ulong key)
        {
            ulong value = rootSeed ^ key ^ 0x9E3779B97F4A7C15UL;
            value ^= value >> 30;
            value *= 0xBF58476D1CE4E5B9UL;
            value ^= value >> 27;
            value *= 0x94D049BB133111EBUL;
            return value ^ (value >> 31);
        }
    }

    internal sealed class ReplayableRandomStream
    {
        private ulong _state0;
        private ulong _state1;
        private ulong _state2;
        private ulong _state3;
        private ulong _drawCount;
        private int _ownerThreadId;

        public void Initialize(ulong seed)
        {
            ulong splitMixState = seed;
            _state0 = SplitMix64(ref splitMixState);
            _state1 = SplitMix64(ref splitMixState);
            _state2 = SplitMix64(ref splitMixState);
            _state3 = SplitMix64(ref splitMixState);
            if ((_state0 | _state1 | _state2 | _state3) == 0)
            {
                _state0 = 0x9E3779B97F4A7C15UL;
            }
        }

        public bool TryNext(int minValue, int maxValue, bool inclusive, out int value)
        {
            if (!TryOwn())
            {
                value = 0;
                return false;
            }

            ulong range = inclusive
                ? (ulong)((long)maxValue - minValue) + 1UL
                : (ulong)((long)maxValue - minValue);
            ulong offset = NextBounded(range);
            value = (int)((long)minValue + (long)offset);
            return true;
        }

        public bool TryCapture(ulong key, out RandomStreamSnapshot snapshot)
        {
            if (!TryOwn())
            {
                snapshot = default(RandomStreamSnapshot);
                return false;
            }
            snapshot = new RandomStreamSnapshot(key, _state0, _state1, _state2, _state3, _drawCount);
            return true;
        }

        public bool TryRestore(in RandomStreamSnapshot snapshot)
        {
            if ((snapshot.State0 | snapshot.State1 | snapshot.State2 | snapshot.State3) == 0 || !TryOwn())
            {
                return false;
            }
            _state0 = snapshot.State0;
            _state1 = snapshot.State1;
            _state2 = snapshot.State2;
            _state3 = snapshot.State3;
            _drawCount = snapshot.DrawCount;
            return true;
        }

        private bool TryOwn()
        {
            int currentThreadId = Environment.CurrentManagedThreadId;
            int owner = Volatile.Read(ref _ownerThreadId);
            return owner == currentThreadId || (owner == 0 && Interlocked.CompareExchange(ref _ownerThreadId, currentThreadId, 0) == 0);
        }

        private ulong NextBounded(ulong bound)
        {
            if (bound == 0)
            {
                return NextUInt64();
            }
            ulong threshold = unchecked(0UL - bound) % bound;
            ulong value;
            do
            {
                value = NextUInt64();
            }
            while (value < threshold);
            return value % bound;
        }

        private ulong NextUInt64()
        {
            ulong result = RotateLeft(_state1 * 5UL, 7) * 9UL;
            ulong temporary = _state1 << 17;
            _state2 ^= _state0;
            _state3 ^= _state1;
            _state1 ^= _state2;
            _state0 ^= _state3;
            _state2 ^= temporary;
            _state3 = RotateLeft(_state3, 45);
            _drawCount++;
            return result;
        }

        private static ulong SplitMix64(ref ulong state)
        {
            ulong value = (state += 0x9E3779B97F4A7C15UL);
            value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9UL;
            value = (value ^ (value >> 27)) * 0x94D049BB133111EBUL;
            return value ^ (value >> 31);
        }

        private static ulong RotateLeft(ulong value, int offset)
        {
            return (value << offset) | (value >> (64 - offset));
        }
    }
}
