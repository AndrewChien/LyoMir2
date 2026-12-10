using SystemModule;

namespace GameSvr
{
    internal enum MarketPersistenceTransactionState
    {
        Intent = 0,
        Prepared = 1,
        PendingPreparedJournal = 2,
        Aborted = 3
    }

    internal sealed class MarketPersistenceTransaction
    {
        private int _state;

        internal string TransactionId { get; init; }
        internal string Operation { get; init; }
        internal DateTime CreatedUtc { get; init; }
        internal string JournalFilePath { get; init; }
        internal MarketAssetTransactionPacket Packet { get; set; }
        internal int RetryCount { get; set; }

        internal MarketPersistenceTransactionState State
        {
            get => (MarketPersistenceTransactionState)Volatile.Read(ref _state);
            set => Volatile.Write(ref _state, (int)value);
        }
    }
}
