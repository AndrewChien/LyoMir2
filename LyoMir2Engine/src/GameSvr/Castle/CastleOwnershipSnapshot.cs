namespace GameSvr
{
    public sealed class CastleOwnershipSnapshot
    {
        internal static readonly CastleOwnershipSnapshot Empty = new(
            null,
            string.Empty,
            DateTime.MinValue);

        internal CastleOwnershipSnapshot(
            Association ownerGuild,
            string ownerGuildName,
            DateTime changeDate)
        {
            OwnerGuild = ownerGuild;
            OwnerGuildName = ownerGuildName ?? string.Empty;
            ChangeDate = changeDate;
        }

        public Association OwnerGuild { get; }

        public string OwnerGuildName { get; }

        public DateTime ChangeDate { get; }
    }

    internal sealed class CastleOwnershipCommitResult
    {
        internal CastleOwnershipCommitResult(
            CastleOwnershipSnapshot before,
            CastleOwnershipSnapshot after,
            bool changed)
        {
            Before = before ?? CastleOwnershipSnapshot.Empty;
            After = after ?? CastleOwnershipSnapshot.Empty;
            Changed = changed;
        }

        internal CastleOwnershipSnapshot Before { get; }

        internal CastleOwnershipSnapshot After { get; }

        internal bool Changed { get; }
    }
}
