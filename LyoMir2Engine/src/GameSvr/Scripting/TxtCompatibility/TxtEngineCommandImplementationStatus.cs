namespace GameSvr.Scripting
{
    public enum TxtEngineCommandImplementationStatus
    {
        NotEvaluated = 0,
        Implemented = 1,
        AliasOnly = 2,
        Partial = 3,
        NeedsImplementation = 4,
        NoOpCompatible = 5,
        Deferred = 6,
        UnsupportedWithReason = 7
    }
}
