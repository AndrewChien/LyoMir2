using GameSvr.Simulation;

namespace GameSvr;

public partial class UserEngine
{
    private readonly bool _crossMapTransactionsEnabled;
    private ProductionCrossMapTransferService _crossMapTransferService;

    internal bool CrossMapTransactionsEnabled => _crossMapTransactionsEnabled;

    internal bool TryExecuteCrossMapTransfer(
        TBaseObject actor,
        Envirnoment target,
        short targetX,
        short targetY,
        Func<bool> validateRoute)
    {
        if (!_crossMapTransactionsEnabled)
        {
            return false;
        }

        EnsureMapShardRuntime();
        return _crossMapTransferService.TryTransfer(
                   actor,
                   target,
                   targetX,
                   targetY,
                   Volatile.Read(ref _currentWorldTick),
                   validateRoute);
    }
}
