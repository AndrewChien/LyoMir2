namespace GameSvr
{
    public enum CastleTreasurySpendResult
    {
        InsufficientFunds,
        SideEffectRejected,
        Committed
    }

    public sealed class CastleTreasurySnapshot
    {
        internal static readonly CastleTreasurySnapshot Empty = new(0, 0);

        internal CastleTreasurySnapshot(int totalGold, int todayIncome)
        {
            TotalGold = totalGold;
            TodayIncome = todayIncome;
        }

        public int TotalGold { get; }

        public int TodayIncome { get; }
    }
}
