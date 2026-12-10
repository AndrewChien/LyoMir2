using AdminContracts;

namespace GameSvr;

public sealed class GameAdminOverloadAuditService
{
    private readonly GameOverloadAuditLedger _ledger;

    public GameAdminOverloadAuditService()
        : this(M2Share.OverloadAuditLedger)
    {
    }

    internal GameAdminOverloadAuditService(GameOverloadAuditLedger ledger)
    {
        _ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
    }

    public GameServerOverloadAuditSnapshotDto GetRecent(int take) =>
        _ledger.GetSnapshot(Math.Clamp(take, 1, 500));
}
