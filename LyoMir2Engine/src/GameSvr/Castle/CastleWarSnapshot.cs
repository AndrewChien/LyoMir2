namespace GameSvr
{
    public sealed class CastleAttackApplicationSnapshot
    {
        internal CastleAttackApplicationSnapshot(
            Association guild,
            string guildName,
            DateTime attackDate)
        {
            Guild = guild;
            GuildName = guildName ?? string.Empty;
            AttackDate = attackDate;
        }

        public Association Guild { get; }

        public string GuildName { get; }

        public DateTime AttackDate { get; }
    }

    public sealed class CastleWarSnapshot
    {
        internal static readonly CastleWarSnapshot Empty = new(
            false,
            false,
            false,
            DateTime.MinValue,
            0,
            Array.Empty<CastleAttackApplicationSnapshot>(),
            Array.Empty<Association>());

        internal CastleWarSnapshot(
            bool startChecked,
            bool underWar,
            bool showOverMessage,
            DateTime warDate,
            int startTick,
            IReadOnlyList<CastleAttackApplicationSnapshot> pendingApplications,
            IReadOnlyList<Association> activeGuilds)
        {
            StartChecked = startChecked;
            IsUnderWar = underWar;
            ShowOverMessage = showOverMessage;
            WarDate = warDate;
            StartTick = startTick;
            PendingApplications = Array.AsReadOnly(
                pendingApplications?.ToArray() ?? Array.Empty<CastleAttackApplicationSnapshot>());
            ActiveGuilds = Array.AsReadOnly(
                activeGuilds?.ToArray() ?? Array.Empty<Association>());
        }

        public bool StartChecked { get; }

        public bool IsUnderWar { get; }

        public bool ShowOverMessage { get; }

        public DateTime WarDate { get; }

        public int StartTick { get; }

        public IReadOnlyList<CastleAttackApplicationSnapshot> PendingApplications { get; }

        public IReadOnlyList<Association> ActiveGuilds { get; }
    }

    internal sealed class CastleWarMaintenanceResult
    {
        internal CastleWarMaintenanceResult(
            CastleWarSnapshot before,
            CastleWarSnapshot after,
            bool started,
            bool showEndingWarning,
            bool stopped,
            bool applicationsChanged)
        {
            Before = before ?? CastleWarSnapshot.Empty;
            After = after ?? CastleWarSnapshot.Empty;
            Started = started;
            ShowEndingWarning = showEndingWarning;
            Stopped = stopped;
            ApplicationsChanged = applicationsChanged;
        }

        internal CastleWarSnapshot Before { get; }

        internal CastleWarSnapshot After { get; }

        internal bool Started { get; }

        internal bool ShowEndingWarning { get; }

        internal bool Stopped { get; }

        internal bool ApplicationsChanged { get; }
    }
}
