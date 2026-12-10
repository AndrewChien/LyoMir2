namespace GameSvr.Scripting
{
    public sealed class DeferredScriptEventQueueSnapshot
    {
        public int Pending { get; init; }
        public int HighWatermark { get; init; }
        public long Enqueued { get; init; }
        public long Executed { get; init; }
        public long Rejected { get; init; }
        public long DroppedStalePlayer { get; init; }
        public long DroppedMissingHandler { get; init; }
        public long DroppedOnStop { get; init; }
    }
}
