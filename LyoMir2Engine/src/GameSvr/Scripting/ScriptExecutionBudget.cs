using System.Diagnostics;
using System.Threading;

namespace GameSvr.Scripting
{
    internal enum ScriptBudgetRejectionReason
    {
        None = 0,
        InstructionLimit = 1,
        WorldTickTimeLimit = 2,
        RecursionDepthLimit = 3,
        EventQueueCapacity = 4,
        EventTickLimit = 5
    }

    public sealed class ScriptExecutionBudgetSnapshot
    {
        public long InstructionLimitRejected { get; init; }
        public long WorldTickTimeLimitRejected { get; init; }
        public long RecursionDepthLimitRejected { get; init; }
        public long EventQueueCapacityRejected { get; init; }
        public long EventTickLimitRejected { get; init; }
        public long WorldTicksObserved { get; init; }
        public int MaxObservedInstructionsPerInvocation { get; init; }
        public int MaxObservedRecursionDepth { get; init; }
        public int MaxObservedEventQueueDepth { get; init; }
        public int CurrentEventQueueDepth { get; init; }
        public double MaxObservedScriptMillisecondsPerWorldTick { get; init; }
    }

    /// <summary>
    /// 为同步 C#/TXT 脚本提供统一的合作式预算边界。预算只能在脚本调度、条件和动作边界停止执行，
    /// 无法抢占正在运行的单个 C# 委托；超过单 Tick 耗时后，当前委托返回时会阻止后续脚本工作。
    /// </summary>
    public static class ScriptExecutionBudget
    {
        internal sealed class InvocationState
        {
            public int Depth;
            public int Instructions;
            public bool InstructionLimitRecorded;
            public bool StopRequested;
            public long StartedTimestamp;
            public WorldTickState WorldTick;
        }

        internal sealed class WorldTickState
        {
            public long ConsumedTimestampTicks;
            public int EventsAccepted;
            public int DeferredEventsProcessed;
        }

        [ThreadStatic]
        private static InvocationState _currentInvocation;

        [ThreadStatic]
        private static WorldTickState _currentWorldTick;

        [ThreadStatic]
        private static int _worldTickDepth;

        private static long _instructionLimitRejected;
        private static long _worldTickTimeLimitRejected;
        private static long _recursionDepthLimitRejected;
        private static long _eventQueueCapacityRejected;
        private static long _eventTickLimitRejected;
        private static long _worldTicksObserved;
        private static int _eventQueueDepth;
        private static int _maxObservedInstructionsPerInvocation;
        private static int _maxObservedRecursionDepth;
        private static int _maxObservedEventQueueDepth;
        private static long _maxObservedScriptTimestampTicksPerWorldTick;

        public static bool IsEnabled => M2Share.g_Config?.ScriptsExecutionBudgetEnabled ?? true;

        internal static bool IsCurrentInvocationStopRequested => _currentInvocation?.StopRequested ?? false;

        public static WorldTickScope EnterWorldTick()
        {
            if (_worldTickDepth == 0)
            {
                _currentWorldTick = new WorldTickState();
            }

            _worldTickDepth++;
            return new WorldTickScope(true);
        }

        internal static WorldTickState CaptureCurrentWorldTickState() => _currentWorldTick;

        internal static SharedWorldTickScope EnterSharedWorldTick(WorldTickState sharedState)
        {
            ArgumentNullException.ThrowIfNull(sharedState);
            WorldTickState previousState = _currentWorldTick;
            int previousDepth = _worldTickDepth;
            _currentWorldTick = sharedState;
            _worldTickDepth = previousDepth + 1;
            return new SharedWorldTickScope(previousState, previousDepth);
        }

        internal static bool TryEnterInvocation(string operation, out InvocationScope scope)
        {
            scope = default;
            if (!IsEnabled)
            {
                scope = InvocationScope.Disabled;
                return true;
            }

            var state = _currentInvocation;
            if (IsWorldTickTimeLimitExceeded(state))
            {
                if (state != null)
                {
                    state.StopRequested = true;
                }

                RecordRejection(ScriptBudgetRejectionReason.WorldTickTimeLimit);
                return false;
            }

            var isRoot = state == null;
            if (isRoot)
            {
                state = new InvocationState
                {
                    StartedTimestamp = Stopwatch.GetTimestamp(),
                    WorldTick = _currentWorldTick
                };
                _currentInvocation = state;
            }

            var maxDepth = Math.Max(1, M2Share.g_Config?.ScriptsMaxRecursionDepth ?? 32);
            if (state.Depth >= maxDepth)
            {
                RecordRejection(ScriptBudgetRejectionReason.RecursionDepthLimit);
                if (isRoot)
                {
                    _currentInvocation = null;
                }

                return false;
            }

            state.Depth++;
            UpdateMaximum(ref _maxObservedRecursionDepth, state.Depth);
            if (!TryConsumeInstructionCore(state))
            {
                state.Depth--;
                if (isRoot)
                {
                    _currentInvocation = null;
                }

                return false;
            }

            scope = new InvocationScope(state, isRoot, operation ?? string.Empty);
            return true;
        }

        internal static bool TryConsumeInstruction(string operation = null)
        {
            if (!IsEnabled)
            {
                return true;
            }

            var state = _currentInvocation;
            if (state == null)
            {
                return true;
            }

            if (IsWorldTickTimeLimitExceeded(state))
            {
                state.StopRequested = true;
                RecordRejection(ScriptBudgetRejectionReason.WorldTickTimeLimit);
                return false;
            }

            return TryConsumeInstructionCore(state);
        }

        internal static bool TryEnterEventQueue(out EventQueueScope scope)
        {
            scope = default;
            if (!IsEnabled)
            {
                scope = EventQueueScope.Disabled;
                return true;
            }

            var capacity = Math.Max(1, M2Share.g_Config?.ScriptsEventQueueCapacity ?? 1024);
            while (true)
            {
                var current = Volatile.Read(ref _eventQueueDepth);
                if (current >= capacity)
                {
                    RecordRejection(ScriptBudgetRejectionReason.EventQueueCapacity);
                    return false;
                }

                if (Interlocked.CompareExchange(ref _eventQueueDepth, current + 1, current) == current)
                {
                    UpdateMaximum(ref _maxObservedEventQueueDepth, current + 1);
                    break;
                }
            }

            var worldTick = _currentWorldTick;
            if (worldTick != null)
            {
                var maxEvents = Math.Max(1, M2Share.g_Config?.ScriptsMaxEventsPerWorldTick ?? 256);
                int accepted = Interlocked.Increment(ref worldTick.EventsAccepted);
                if (accepted > maxEvents)
                {
                    Interlocked.Decrement(ref worldTick.EventsAccepted);
                    Interlocked.Decrement(ref _eventQueueDepth);
                    RecordRejection(ScriptBudgetRejectionReason.EventTickLimit);
                    return false;
                }
            }

            scope = new EventQueueScope(true);
            return true;
        }

        internal static bool TryConsumeDeferredEventExecutionSlot(int maxPerWorldTick)
        {
            var worldTick = _currentWorldTick;
            if (worldTick == null)
            {
                return true;
            }

            var maxEvents = Math.Max(1, maxPerWorldTick);
            int processed = Interlocked.Increment(ref worldTick.DeferredEventsProcessed);
            if (processed > maxEvents)
            {
                Interlocked.Decrement(ref worldTick.DeferredEventsProcessed);
                return false;
            }
            return true;
        }
        public static ScriptExecutionBudgetSnapshot Snapshot()
        {
            return new ScriptExecutionBudgetSnapshot
            {
                InstructionLimitRejected = Volatile.Read(ref _instructionLimitRejected),
                WorldTickTimeLimitRejected = Volatile.Read(ref _worldTickTimeLimitRejected),
                RecursionDepthLimitRejected = Volatile.Read(ref _recursionDepthLimitRejected),
                EventQueueCapacityRejected = Volatile.Read(ref _eventQueueCapacityRejected),
                EventTickLimitRejected = Volatile.Read(ref _eventTickLimitRejected),
                WorldTicksObserved = Volatile.Read(ref _worldTicksObserved),
                MaxObservedInstructionsPerInvocation = Volatile.Read(ref _maxObservedInstructionsPerInvocation),
                MaxObservedRecursionDepth = Volatile.Read(ref _maxObservedRecursionDepth),
                MaxObservedEventQueueDepth = Volatile.Read(ref _maxObservedEventQueueDepth),
                CurrentEventQueueDepth = Volatile.Read(ref _eventQueueDepth),
                MaxObservedScriptMillisecondsPerWorldTick = TimestampTicksToMilliseconds(
                    Volatile.Read(ref _maxObservedScriptTimestampTicksPerWorldTick))
            };
        }

        internal static void ResetForTests()
        {
            _currentInvocation = null;
            _currentWorldTick = null;
            _worldTickDepth = 0;
            Interlocked.Exchange(ref _instructionLimitRejected, 0);
            Interlocked.Exchange(ref _worldTickTimeLimitRejected, 0);
            Interlocked.Exchange(ref _recursionDepthLimitRejected, 0);
            Interlocked.Exchange(ref _eventQueueCapacityRejected, 0);
            Interlocked.Exchange(ref _eventTickLimitRejected, 0);
            Interlocked.Exchange(ref _worldTicksObserved, 0);
            Interlocked.Exchange(ref _eventQueueDepth, 0);
            Interlocked.Exchange(ref _maxObservedInstructionsPerInvocation, 0);
            Interlocked.Exchange(ref _maxObservedRecursionDepth, 0);
            Interlocked.Exchange(ref _maxObservedEventQueueDepth, 0);
            Interlocked.Exchange(ref _maxObservedScriptTimestampTicksPerWorldTick, 0);
        }

        private static bool TryConsumeInstructionCore(InvocationState state)
        {
            var maxInstructions = Math.Max(1, M2Share.g_Config?.ScriptsMaxInstructionsPerInvocation ?? 4096);
            if (state.Instructions >= maxInstructions)
            {
                state.StopRequested = true;
                if (!state.InstructionLimitRecorded)
                {
                    state.InstructionLimitRecorded = true;
                    RecordRejection(ScriptBudgetRejectionReason.InstructionLimit);
                }

                return false;
            }

            state.Instructions++;
            UpdateMaximum(ref _maxObservedInstructionsPerInvocation, state.Instructions);
            return true;
        }

        private static bool IsWorldTickTimeLimitExceeded(InvocationState invocation)
        {
            var worldTick = _currentWorldTick;
            if (worldTick == null)
            {
                return false;
            }

            var consumed = Volatile.Read(ref worldTick.ConsumedTimestampTicks);
            if (invocation != null && ReferenceEquals(invocation.WorldTick, worldTick))
            {
                consumed = SaturatingAdd(consumed, Math.Max(0, Stopwatch.GetTimestamp() - invocation.StartedTimestamp));
            }

            return consumed >= GetWorldTickTimeLimitTimestampTicks();
        }

        private static long GetWorldTickTimeLimitTimestampTicks()
        {
            var milliseconds = Math.Max(1, M2Share.g_Config?.ScriptsMaxWorldTickMilliseconds ?? 8);
            var ticks = milliseconds * (double)Stopwatch.Frequency / 1000d;
            return ticks >= long.MaxValue ? long.MaxValue : Math.Max(1L, (long)Math.Ceiling(ticks));
        }

        private static void ExitInvocation(InvocationState state, bool isRoot)
        {
            if (state == null)
            {
                return;
            }

            if (state.Depth > 0)
            {
                state.Depth--;
            }

            if (!isRoot)
            {
                return;
            }

            if (state.WorldTick != null)
            {
                var elapsed = Math.Max(0, Stopwatch.GetTimestamp() - state.StartedTimestamp);
                SaturatingInterlockedAdd(ref state.WorldTick.ConsumedTimestampTicks, elapsed);
            }

            if (ReferenceEquals(_currentInvocation, state))
            {
                _currentInvocation = null;
            }
        }

        private static void ExitWorldTick()
        {
            if (_worldTickDepth <= 0)
            {
                return;
            }

            _worldTickDepth--;
            if (_worldTickDepth != 0)
            {
                return;
            }

            var worldTick = _currentWorldTick;
            _currentWorldTick = null;
            if (worldTick == null)
            {
                return;
            }

            Interlocked.Increment(ref _worldTicksObserved);
            UpdateMaximum(
                ref _maxObservedScriptTimestampTicksPerWorldTick,
                Volatile.Read(ref worldTick.ConsumedTimestampTicks));
        }

        private static void ExitEventQueue()
        {
            while (true)
            {
                var current = Volatile.Read(ref _eventQueueDepth);
                if (current <= 0)
                {
                    return;
                }

                if (Interlocked.CompareExchange(ref _eventQueueDepth, current - 1, current) == current)
                {
                    return;
                }
            }
        }

        private static void RecordRejection(ScriptBudgetRejectionReason reason)
        {
            switch (reason)
            {
                case ScriptBudgetRejectionReason.InstructionLimit:
                    Interlocked.Increment(ref _instructionLimitRejected);
                    break;
                case ScriptBudgetRejectionReason.WorldTickTimeLimit:
                    Interlocked.Increment(ref _worldTickTimeLimitRejected);
                    break;
                case ScriptBudgetRejectionReason.RecursionDepthLimit:
                    Interlocked.Increment(ref _recursionDepthLimitRejected);
                    break;
                case ScriptBudgetRejectionReason.EventQueueCapacity:
                    Interlocked.Increment(ref _eventQueueCapacityRejected);
                    break;
                case ScriptBudgetRejectionReason.EventTickLimit:
                    Interlocked.Increment(ref _eventTickLimitRejected);
                    break;
            }
        }

        private static long SaturatingAdd(long left, long right)
        {
            if (right <= 0)
            {
                return left;
            }

            return left > long.MaxValue - right ? long.MaxValue : left + right;
        }

        private static void SaturatingInterlockedAdd(ref long target, long value)
        {
            if (value <= 0)
            {
                return;
            }
            long current = Volatile.Read(ref target);
            while (true)
            {
                long next = SaturatingAdd(current, value);
                long observed = Interlocked.CompareExchange(ref target, next, current);
                if (observed == current)
                {
                    return;
                }
                current = observed;
            }
        }

        private static double TimestampTicksToMilliseconds(long timestampTicks)
        {
            return timestampTicks <= 0
                ? 0d
                : timestampTicks * 1000d / Stopwatch.Frequency;
        }

        private static void UpdateMaximum(ref int target, int candidate)
        {
            var current = Volatile.Read(ref target);
            while (candidate > current)
            {
                var observed = Interlocked.CompareExchange(ref target, candidate, current);
                if (observed == current)
                {
                    return;
                }

                current = observed;
            }
        }

        private static void UpdateMaximum(ref long target, long candidate)
        {
            var current = Volatile.Read(ref target);
            while (candidate > current)
            {
                var observed = Interlocked.CompareExchange(ref target, candidate, current);
                if (observed == current)
                {
                    return;
                }

                current = observed;
            }
        }

        public readonly struct WorldTickScope : IDisposable
        {
            private readonly bool _entered;

            internal WorldTickScope(bool entered)
            {
                _entered = entered;
            }

            public void Dispose()
            {
                if (_entered)
                {
                    ExitWorldTick();
                }
            }
        }

        internal readonly struct SharedWorldTickScope : IDisposable
        {
            private readonly WorldTickState _previousState;
            private readonly int _previousDepth;

            internal SharedWorldTickScope(WorldTickState previousState, int previousDepth)
            {
                _previousState = previousState;
                _previousDepth = previousDepth;
            }

            public void Dispose()
            {
                _currentWorldTick = _previousState;
                _worldTickDepth = _previousDepth;
            }
        }

        internal readonly struct InvocationScope : IDisposable
        {
            internal static readonly InvocationScope Disabled = new InvocationScope(null, false, string.Empty);

            private readonly InvocationState _state;
            private readonly bool _isRoot;
            private readonly string _operation;

            internal InvocationScope(InvocationState state, bool isRoot, string operation)
            {
                _state = state;
                _isRoot = isRoot;
                _operation = operation;
            }

            internal string Operation => _operation ?? string.Empty;

            public void Dispose()
            {
                ExitInvocation(_state, _isRoot);
            }
        }

        internal readonly struct EventQueueScope : IDisposable
        {
            internal static readonly EventQueueScope Disabled = new EventQueueScope(false);

            private readonly bool _entered;

            internal EventQueueScope(bool entered)
            {
                _entered = entered;
            }

            public void Dispose()
            {
                if (_entered)
                {
                    ExitEventQueue();
                }
            }
        }
    }
}
