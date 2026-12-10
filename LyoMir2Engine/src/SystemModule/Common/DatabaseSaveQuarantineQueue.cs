using System;
using System.Collections.Generic;

namespace SystemModule.Common
{
    public sealed class DatabaseSaveQuarantineEntry
    {
        internal DatabaseSaveQuarantineEntry(
            long sequence,
            DateTime firstSeenUtc,
            DateTime lastSeenUtc,
            string provider,
            string domain,
            string operation,
            string errorType,
            string errorMessage,
            string key,
            int occurrences)
        {
            Sequence = sequence;
            FirstSeenUtc = firstSeenUtc;
            LastSeenUtc = lastSeenUtc;
            Provider = provider;
            Domain = domain;
            Operation = operation;
            ErrorType = errorType;
            ErrorMessage = errorMessage;
            Key = key;
            Occurrences = occurrences;
        }

        public long Sequence { get; }

        public DateTime FirstSeenUtc { get; }

        public DateTime LastSeenUtc { get; }

        public string Provider { get; }

        public string Domain { get; }

        public string Operation { get; }

        public string ErrorType { get; }

        public string ErrorMessage { get; }

        public int Occurrences { get; }

        internal string Key { get; }

        internal DatabaseSaveQuarantineEntry Increment(DateTime nowUtc)
        {
            return new DatabaseSaveQuarantineEntry(
                Sequence,
                FirstSeenUtc,
                nowUtc,
                Provider,
                Domain,
                Operation,
                ErrorType,
                ErrorMessage,
                Key,
                Occurrences + 1);
        }
    }

    public readonly struct DatabaseSaveQuarantineMetrics
    {
        public DatabaseSaveQuarantineMetrics(
            int capacity,
            int depth,
            long received,
            long distinctEntries,
            long coalesced,
            long evicted)
        {
            Capacity = capacity;
            Depth = depth;
            Received = received;
            DistinctEntries = distinctEntries;
            Coalesced = coalesced;
            Evicted = evicted;
        }

        public int Capacity { get; }

        public int Depth { get; }

        public long Received { get; }

        public long DistinctEntries { get; }

        public long Coalesced { get; }

        public long Evicted { get; }
    }

    public sealed class DatabaseSaveQuarantineQueue
    {
        private readonly object _gate = new object();
        private readonly int _capacity;
        private readonly LinkedList<DatabaseSaveQuarantineEntry> _entries = new LinkedList<DatabaseSaveQuarantineEntry>();
        private readonly Dictionary<string, LinkedListNode<DatabaseSaveQuarantineEntry>> _entriesByKey =
            new Dictionary<string, LinkedListNode<DatabaseSaveQuarantineEntry>>(StringComparer.Ordinal);
        private long _sequence;
        private long _received;
        private long _distinctEntries;
        private long _coalesced;
        private long _evicted;

        public DatabaseSaveQuarantineQueue(int capacity)
        {
            if (capacity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity));
            }

            _capacity = capacity;
        }

        public DatabaseSaveQuarantineEntry Enqueue(
            DateTime nowUtc,
            string provider,
            string domain,
            string operation,
            string errorType,
            string errorMessage)
        {
            provider ??= string.Empty;
            domain ??= string.Empty;
            operation ??= string.Empty;
            errorType ??= string.Empty;
            errorMessage ??= string.Empty;
            string key = provider + "\n" + domain + "\n" + operation + "\n" + errorType + "\n" + errorMessage;

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 87, "SystemModule/Common/DatabaseSaveQuarantineQueue.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    _received++;
                    if (_entriesByKey.TryGetValue(key, out LinkedListNode<DatabaseSaveQuarantineEntry> existingNode))
                    {
                        DatabaseSaveQuarantineEntry updated = existingNode.Value.Increment(nowUtc);
                        existingNode.Value = updated;
                        _coalesced++;
                        return updated;
                    }

                    if (_entries.Count >= _capacity)
                    {
                        LinkedListNode<DatabaseSaveQuarantineEntry> oldest = _entries.First;
                        _entries.RemoveFirst();
                        _entriesByKey.Remove(oldest.Value.Key);
                        _evicted++;
                    }

                    var entry = new DatabaseSaveQuarantineEntry(
                        ++_sequence,
                        nowUtc,
                        nowUtc,
                        provider,
                        domain,
                        operation,
                        errorType,
                        errorMessage,
                        key,
                        1);
                    LinkedListNode<DatabaseSaveQuarantineEntry> node = _entries.AddLast(entry);
                    _entriesByKey.Add(key, node);
                    _distinctEntries++;
                    return entry;
                }
            }
        }

        public DatabaseSaveQuarantineMetrics GetMetrics()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 87, "SystemModule/Common/DatabaseSaveQuarantineQueue.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    return new DatabaseSaveQuarantineMetrics(
                        _capacity,
                        _entries.Count,
                        _received,
                        _distinctEntries,
                        _coalesced,
                        _evicted);
                }
            }
        }

        public IReadOnlyList<DatabaseSaveQuarantineEntry> Snapshot()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 87, "SystemModule/Common/DatabaseSaveQuarantineQueue.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    var result = new DatabaseSaveQuarantineEntry[_entries.Count];
                    _entries.CopyTo(result, 0);
                    return result;
                }
            }
        }

        public void Reset()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 87, "SystemModule/Common/DatabaseSaveQuarantineQueue.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    _entries.Clear();
                    _entriesByKey.Clear();
                    _sequence = 0;
                    _received = 0;
                    _distinctEntries = 0;
                    _coalesced = 0;
                    _evicted = 0;
                }
            }
        }
    }
}
