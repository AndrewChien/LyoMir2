#nullable enable

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading;

namespace LyoMicroServer.Shared.Diagnostics;

public enum LockDiagnosticsMode
{
    Disabled = 0,
    OrderOnly = 1,
    Full = 2
}

public readonly struct LockDiagnosticRecord
{
    public LockDiagnosticRecord(
        long sequence,
        string name,
        int orderRank,
        int managedThreadId,
        double waitMilliseconds,
        double holdMilliseconds,
        DateTimeOffset observedAtUtc)
    {
        Sequence = sequence;
        Name = name;
        OrderRank = orderRank;
        ManagedThreadId = managedThreadId;
        WaitMilliseconds = waitMilliseconds;
        HoldMilliseconds = holdMilliseconds;
        ObservedAtUtc = observedAtUtc;
    }

    public long Sequence { get; }

    public string Name { get; }

    public int OrderRank { get; }

    public int ManagedThreadId { get; }

    public double WaitMilliseconds { get; }

    public double HoldMilliseconds { get; }

    public DateTimeOffset ObservedAtUtc { get; }
}

public readonly struct LockDiagnosticsStatistics
{
    public LockDiagnosticsStatistics(long acquisitions, long orderViolations, long longHolds, long recordedEvents)
    {
        Acquisitions = acquisitions;
        OrderViolations = orderViolations;
        LongHolds = longHolds;
        RecordedEvents = recordedEvents;
    }

    public long Acquisitions { get; }

    public long OrderViolations { get; }

    public long LongHolds { get; }

    public long RecordedEvents { get; }
}

public sealed class LockOrderViolationException : InvalidOperationException
{
    public LockOrderViolationException(string message)
        : base(message)
    {
    }
}

public static class LockDiagnostics
{
    private const string GlobalStateKey = "LyoMir2.LockDiagnostics.GlobalState.v1";
    private const int DefaultLongHoldMilliseconds = 50;
    private const int DefaultRecordCapacity = 256;
    private const int MaximumRecordCapacity = 16_384;

    private const int ConfigurationModeIndex = 0;
    private const int ConfigurationThresholdIndex = 1;
    private const int ConfigurationCapacityIndex = 2;

    private const int CounterAcquisitionsIndex = 0;
    private const int CounterOrderViolationsIndex = 1;
    private const int CounterLongHoldsIndex = 2;
    private const int CounterRecordCountIndex = 3;
    private const int CounterSequenceIndex = 4;

    [ThreadStatic]
    private static int _generation;

    private static readonly object OwnerToken = new();

    private static object[] GlobalState => GetOrCreateGlobalState();

    public static LockDiagnosticsMode Mode => (LockDiagnosticsMode)Volatile.Read(ref Configuration[ConfigurationModeIndex]);

    public static int LongHoldMilliseconds => Volatile.Read(ref Configuration[ConfigurationThresholdIndex]);

    public static int RecordCapacity => Volatile.Read(ref Configuration[ConfigurationCapacityIndex]);

    private static ThreadLocal<Stack<(object Target, int Rank, string Name, int Generation, object Owner, int CeilingRank, string CeilingName)>> HeldLocks =>
        (ThreadLocal<Stack<(object Target, int Rank, string Name, int Generation, object Owner, int CeilingRank, string CeilingName)>>)GlobalState[0];

    private static ConcurrentQueue<object[]> Records => (ConcurrentQueue<object[]>)GlobalState[1];

    private static int[] Configuration => (int[])GlobalState[2];

    private static long[] Counters => (long[])GlobalState[3];

    private static object RecordsGate => GlobalState[4];

    public static void Configure(LockDiagnosticsMode mode, int longHoldMilliseconds = DefaultLongHoldMilliseconds, int recordCapacity = DefaultRecordCapacity)
    {
        if (!Enum.IsDefined(typeof(LockDiagnosticsMode), mode))
        {
            throw new ArgumentOutOfRangeException(nameof(mode));
        }

        if (longHoldMilliseconds <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(longHoldMilliseconds));
        }

        if (recordCapacity <= 0 || recordCapacity > MaximumRecordCapacity)
        {
            throw new ArgumentOutOfRangeException(nameof(recordCapacity));
        }

        int[] configuration = Configuration;
        Volatile.Write(ref configuration[ConfigurationThresholdIndex], longHoldMilliseconds);
        Volatile.Write(ref configuration[ConfigurationCapacityIndex], recordCapacity);
        Volatile.Write(ref configuration[ConfigurationModeIndex], (int)mode);
        bool lockTaken = false;
        try
        {
            Monitor.Enter(RecordsGate, ref lockTaken);
            TrimRecords(recordCapacity);
        }
        finally
        {
            if (lockTaken)
            {
                Monitor.Exit(RecordsGate);
            }
        }
    }

    public static void ClearRecords()
    {
        bool lockTaken = false;
        try
        {
            Monitor.Enter(RecordsGate, ref lockTaken);
            ConcurrentQueue<object[]> records = Records;
            while (records.TryDequeue(out _))
            {
            }

            long[] counters = Counters;
            Interlocked.Exchange(ref counters[CounterAcquisitionsIndex], 0);
            Interlocked.Exchange(ref counters[CounterOrderViolationsIndex], 0);
            Interlocked.Exchange(ref counters[CounterLongHoldsIndex], 0);
            Interlocked.Exchange(ref counters[CounterRecordCountIndex], 0);
            Interlocked.Exchange(ref counters[CounterSequenceIndex], 0);
        }
        finally
        {
            if (lockTaken)
            {
                Monitor.Exit(RecordsGate);
            }
        }
    }

    public static LockDiagnosticRecord[] Snapshot()
    {
        bool lockTaken = false;
        try
        {
            Monitor.Enter(RecordsGate, ref lockTaken);
            object[][] snapshot = Records.ToArray();
            var result = new LockDiagnosticRecord[snapshot.Length];
            for (int i = 0; i < snapshot.Length; i++)
            {
                object[] item = snapshot[i];
                result[i] = new LockDiagnosticRecord(
                    (long)item[0],
                    (string)item[1],
                    (int)item[2],
                    (int)item[3],
                    (double)item[4],
                    (double)item[5],
                    (DateTimeOffset)item[6]);
            }

            return result;
        }
        finally
        {
            if (lockTaken)
            {
                Monitor.Exit(RecordsGate);
            }
        }
    }

    public static LockDiagnosticsStatistics GetStatistics()
    {
        long[] counters = Counters;
        return new LockDiagnosticsStatistics(
            Interlocked.Read(ref counters[CounterAcquisitionsIndex]),
            Interlocked.Read(ref counters[CounterOrderViolationsIndex]),
            Interlocked.Read(ref counters[CounterLongHoldsIndex]),
            Interlocked.Read(ref counters[CounterRecordCountIndex]));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Scope Track(object target, int orderRank, string name)
    {
        if (target == null)
        {
            throw new ArgumentNullException(nameof(target));
        }

        if (orderRank <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(orderRank));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Lock diagnostic name is required.", nameof(name));
        }

        LockDiagnosticsMode mode = Mode;
        if (mode == LockDiagnosticsMode.Disabled)
        {
            return new Scope(target);
        }

        Stack<(object Target, int Rank, string Name, int Generation, object Owner, int CeilingRank, string CeilingName)> stack = HeldLocks.Value!;
        int ceilingRank = orderRank;
        string ceilingName = name;
        if (stack.Count > 0)
        {
            (object Target, int Rank, string Name, int Generation, object Owner, int CeilingRank, string CeilingName) current = stack.Peek();
            bool reentrant = false;
            foreach ((object Target, int Rank, string Name, int Generation, object Owner, int CeilingRank, string CeilingName) frame in stack)
            {
                if (ReferenceEquals(frame.Target, target))
                {
                    reentrant = true;
                    break;
                }
            }

            if (!reentrant && orderRank <= current.CeilingRank)
            {
                Interlocked.Increment(ref Counters[CounterOrderViolationsIndex]);
                throw new LockOrderViolationException(
                    $"Lock order violation: '{name}' (rank {orderRank}) cannot be acquired while " +
                    $"'{current.CeilingName}' (rank {current.CeilingRank}) is held. Acquire distinct locks in strictly increasing rank order.");
            }

            if (reentrant)
            {
                ceilingRank = current.CeilingRank;
                ceilingName = current.CeilingName;
            }
        }

        int generation = unchecked(++_generation);
        if (generation == 0)
        {
            generation = unchecked(++_generation);
        }

        stack.Push((target, orderRank, name, generation, OwnerToken, ceilingRank, ceilingName));
        long[]? timing = mode == LockDiagnosticsMode.Full
            ? new[] { Stopwatch.GetTimestamp(), 0L, 0L }
            : null;
        return new Scope(target, stack, orderRank, name, generation, timing);
    }

    private static object[] GetOrCreateGlobalState()
    {
        if (AppDomain.CurrentDomain.GetData(GlobalStateKey) is object[] existing)
        {
            return existing;
        }

        AppDomain domain = AppDomain.CurrentDomain;
        bool lockTaken = false;
        try
        {
            Monitor.Enter(domain, ref lockTaken);
            if (AppDomain.CurrentDomain.GetData(GlobalStateKey) is object[] initialized)
            {
                return initialized;
            }

            var created = new object[]
            {
                new ThreadLocal<Stack<(object Target, int Rank, string Name, int Generation, object Owner, int CeilingRank, string CeilingName)>>(
                    static () => new Stack<(object Target, int Rank, string Name, int Generation, object Owner, int CeilingRank, string CeilingName)>()),
                new ConcurrentQueue<object[]>(),
                new[]
                {
                    (int)ReadMode(),
                    ReadPositiveEnvironmentValue("LYOMIR2_LOCK_LONG_HOLD_MS", DefaultLongHoldMilliseconds, int.MaxValue),
                    ReadPositiveEnvironmentValue("LYOMIR2_LOCK_DIAGNOSTIC_CAPACITY", DefaultRecordCapacity, MaximumRecordCapacity)
                },
                new long[5],
                new object()
            };
            domain.SetData(GlobalStateKey, created);
            return created;
        }
        finally
        {
            if (lockTaken)
            {
                Monitor.Exit(domain);
            }
        }
    }

    private static LockDiagnosticsMode ReadMode()
    {
        string value = Environment.GetEnvironmentVariable("LYOMIR2_LOCK_DIAGNOSTICS") ?? string.Empty;
        if (value.Equals("disabled", StringComparison.OrdinalIgnoreCase) || value == "0")
        {
            return LockDiagnosticsMode.Disabled;
        }

        if (value.Equals("full", StringComparison.OrdinalIgnoreCase) || value == "2")
        {
            return LockDiagnosticsMode.Full;
        }

        return LockDiagnosticsMode.OrderOnly;
    }

    private static int ReadPositiveEnvironmentValue(string name, int fallback, int maximum)
    {
        return int.TryParse(Environment.GetEnvironmentVariable(name), out int value) && value > 0
            ? Math.Min(value, maximum)
            : fallback;
    }

    private static void TrimRecords(int capacity)
    {
        ConcurrentQueue<object[]> records = Records;
        long[] counters = Counters;
        while (Interlocked.Read(ref counters[CounterRecordCountIndex]) > capacity && records.TryDequeue(out _))
        {
            Interlocked.Decrement(ref counters[CounterRecordCountIndex]);
        }
    }

    private static void RecordLongHold(string name, int rank, long waitTicks, long holdTicks)
    {
        long[] counters = Counters;
        Interlocked.Increment(ref counters[CounterLongHoldsIndex]);
        long sequence = Interlocked.Increment(ref counters[CounterSequenceIndex]);
        double waitMilliseconds = ToMilliseconds(Math.Max(0, waitTicks));
        double holdMilliseconds = ToMilliseconds(holdTicks);
        var record = new object[]
        {
            sequence,
            name,
            rank,
            Environment.CurrentManagedThreadId,
            waitMilliseconds,
            holdMilliseconds,
            DateTimeOffset.UtcNow
        };
        bool lockTaken = false;
        try
        {
            Monitor.Enter(RecordsGate, ref lockTaken);
            Records.Enqueue(record);
            Interlocked.Increment(ref counters[CounterRecordCountIndex]);
            TrimRecords(RecordCapacity);
        }
        finally
        {
            if (lockTaken)
            {
                Monitor.Exit(RecordsGate);
            }
        }
    }

    private static double ToMilliseconds(long ticks)
    {
        return ticks * 1000d / Stopwatch.Frequency;
    }

    public readonly struct Scope : IDisposable
    {
        private readonly Stack<(object Target, int Rank, string Name, int Generation, object Owner, int CeilingRank, string CeilingName)>? _stack;
        private readonly int _rank;
        private readonly string? _name;
        private readonly int _generation;
        private readonly long[]? _timing;

        internal Scope(object target)
        {
            Target = target;
            _stack = null;
            _rank = 0;
            _name = null;
            _generation = 0;
            _timing = null;
        }

        internal Scope(
            object target,
            Stack<(object Target, int Rank, string Name, int Generation, object Owner, int CeilingRank, string CeilingName)> stack,
            int rank,
            string name,
            int generation,
            long[]? timing)
        {
            Target = target;
            _stack = stack;
            _rank = rank;
            _name = name;
            _generation = generation;
            _timing = timing;
        }

        public object Target { get; }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void MarkAcquired()
        {
            if (_stack == null)
            {
                return;
            }

            ValidateTop();
            Interlocked.Increment(ref Counters[CounterAcquisitionsIndex]);
            if (_timing != null)
            {
                long now = Stopwatch.GetTimestamp();
                _timing[1] = now;
                _timing[0] = now - _timing[0];
            }
        }

        public bool Wait()
        {
            return WaitCore(Timeout.Infinite);
        }

        public bool Wait(int millisecondsTimeout)
        {
            if (millisecondsTimeout < Timeout.Infinite)
            {
                throw new ArgumentOutOfRangeException(nameof(millisecondsTimeout));
            }

            return WaitCore(millisecondsTimeout);
        }

        public bool Wait(TimeSpan timeout)
        {
            if (_stack == null)
            {
                return Monitor.Wait(Target, timeout);
            }

            ValidateTop();
            PauseHoldTiming();
            try
            {
                return Monitor.Wait(Target, timeout);
            }
            finally
            {
                ResumeHoldTiming();
            }
        }

        private bool WaitCore(int millisecondsTimeout)
        {
            if (_stack == null)
            {
                return Monitor.Wait(Target, millisecondsTimeout);
            }

            ValidateTop();
            PauseHoldTiming();
            try
            {
                return Monitor.Wait(Target, millisecondsTimeout);
            }
            finally
            {
                ResumeHoldTiming();
            }
        }

        private void PauseHoldTiming()
        {
            if (_timing != null && _timing[1] != 0)
            {
                long now = Stopwatch.GetTimestamp();
                _timing[2] += now - _timing[1];
                _timing[1] = 0;
            }
        }

        private void ResumeHoldTiming()
        {
            if (_timing != null && Monitor.IsEntered(Target))
            {
                _timing[1] = Stopwatch.GetTimestamp();
            }
        }

        public void Dispose()
        {
            if (_stack == null)
            {
                return;
            }

            ValidateTop();
            (object Target, int Rank, string Name, int Generation, object Owner, int CeilingRank, string CeilingName) frame = _stack.Pop();
            if (_timing == null || _timing[1] == 0)
            {
                return;
            }

            long holdTicks = _timing[2] + Stopwatch.GetTimestamp() - _timing[1];
            long thresholdTicks = (long)(LongHoldMilliseconds * (double)Stopwatch.Frequency / 1000d);
            if (holdTicks >= thresholdTicks)
            {
                RecordLongHold(frame.Name, frame.Rank, _timing[0], holdTicks);
            }
        }

        private void ValidateTop()
        {
            if (_stack == null || _stack.Count == 0)
            {
                throw new InvalidOperationException("Lock diagnostic scopes must be disposed on the acquiring thread.");
            }

            (object Target, int Rank, string Name, int Generation, object Owner, int CeilingRank, string CeilingName) current = _stack.Peek();
            if (!ReferenceEquals(current.Target, Target)
                || current.Rank != _rank
                || current.Generation != _generation
                || !ReferenceEquals(current.Owner, OwnerToken))
            {
                throw new InvalidOperationException("Lock diagnostic scopes must be marked and disposed in LIFO order.");
            }
        }
    }
}
