using System.Collections.ObjectModel;

namespace GameSvr
{
    public sealed class GuildRosterSnapshot
    {
        private static readonly ReadOnlyCollection<GuildRankSnapshot> EmptyRanks =
            Array.AsReadOnly(Array.Empty<GuildRankSnapshot>());

        internal static readonly GuildRosterSnapshot Empty = new(EmptyRanks, 0);

        private GuildRosterSnapshot(
            ReadOnlyCollection<GuildRankSnapshot> ranks,
            int memberCount)
        {
            Ranks = ranks;
            MemberCount = memberCount;
        }

        public IReadOnlyList<GuildRankSnapshot> Ranks { get; }

        public int MemberCount { get; }

        internal static GuildRosterSnapshot Create(IList<TGuildRank> ranks)
        {
            if (ranks == null || ranks.Count == 0)
            {
                return Empty;
            }

            var rankSnapshots = new GuildRankSnapshot[ranks.Count];
            var memberCount = 0;
            for (var rankIndex = 0; rankIndex < ranks.Count; rankIndex++)
            {
                TGuildRank rank = ranks[rankIndex];
                if (rank == null)
                {
                    rankSnapshots[rankIndex] = GuildRankSnapshot.Empty;
                    continue;
                }

                IList<TGuildMember> members = rank.MemberList;
                var memberSnapshots = members == null
                    ? Array.Empty<GuildRosterMemberSnapshot>()
                    : new GuildRosterMemberSnapshot[members.Count];
                for (var memberIndex = 0; memberIndex < memberSnapshots.Length; memberIndex++)
                {
                    TGuildMember member = members[memberIndex];
                    memberSnapshots[memberIndex] = member == null
                        ? GuildRosterMemberSnapshot.Empty
                        : new GuildRosterMemberSnapshot(member.sMemberName, member.PlayObject);
                }

                memberCount += memberSnapshots.Length;
                rankSnapshots[rankIndex] = new GuildRankSnapshot(
                    rank.nRankNo,
                    rank.sRankName,
                    Array.AsReadOnly(memberSnapshots));
            }

            return new GuildRosterSnapshot(Array.AsReadOnly(rankSnapshots), memberCount);
        }
    }

    public sealed class GuildRankSnapshot
    {
        private static readonly ReadOnlyCollection<GuildRosterMemberSnapshot> EmptyMembers =
            Array.AsReadOnly(Array.Empty<GuildRosterMemberSnapshot>());

        internal static readonly GuildRankSnapshot Empty = new(0, string.Empty, EmptyMembers);

        internal GuildRankSnapshot(
            int rankNo,
            string rankName,
            ReadOnlyCollection<GuildRosterMemberSnapshot> members)
        {
            RankNo = rankNo;
            RankName = rankName ?? string.Empty;
            Members = members;
        }

        public int RankNo { get; }

        public string RankName { get; }

        public IReadOnlyList<GuildRosterMemberSnapshot> Members { get; }
    }

    public sealed class GuildRosterMemberSnapshot
    {
        internal static readonly GuildRosterMemberSnapshot Empty = new(string.Empty, null);

        internal GuildRosterMemberSnapshot(string memberName, TPlayObject playObject)
        {
            MemberName = memberName ?? string.Empty;
            PlayObject = playObject;
        }

        public string MemberName { get; }

        public TPlayObject PlayObject { get; }
    }
}
