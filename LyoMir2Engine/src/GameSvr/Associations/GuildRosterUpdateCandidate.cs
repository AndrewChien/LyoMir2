using System.Collections.ObjectModel;

namespace GameSvr
{
    internal sealed class GuildRosterUpdateCandidate
    {
        internal GuildRosterUpdateCandidate(IReadOnlyList<GuildRankUpdateCandidate> ranks)
        {
            Ranks = Array.AsReadOnly(ranks?.ToArray() ?? Array.Empty<GuildRankUpdateCandidate>());
        }

        internal ReadOnlyCollection<GuildRankUpdateCandidate> Ranks { get; }
    }

    internal sealed class GuildRankUpdateCandidate
    {
        internal GuildRankUpdateCandidate(
            int rankNo,
            string rankName,
            IReadOnlyList<GuildMemberUpdateCandidate> members)
        {
            RankNo = rankNo;
            RankName = rankName ?? string.Empty;
            Members = Array.AsReadOnly(members?.ToArray() ?? Array.Empty<GuildMemberUpdateCandidate>());
        }

        internal int RankNo { get; }

        internal string RankName { get; }

        internal ReadOnlyCollection<GuildMemberUpdateCandidate> Members { get; }
    }

    internal sealed class GuildMemberUpdateCandidate
    {
        internal GuildMemberUpdateCandidate(string memberName, TPlayObject playObject)
        {
            MemberName = memberName ?? string.Empty;
            PlayObject = playObject;
        }

        internal string MemberName { get; }

        internal TPlayObject PlayObject { get; }
    }

    internal readonly struct GuildRosterUpdateCommitResult
    {
        internal GuildRosterUpdateCommitResult(int resultCode, GuildRosterSnapshot roster)
        {
            ResultCode = resultCode;
            Roster = roster ?? GuildRosterSnapshot.Empty;
        }

        internal int ResultCode { get; }

        internal GuildRosterSnapshot Roster { get; }
    }
}
