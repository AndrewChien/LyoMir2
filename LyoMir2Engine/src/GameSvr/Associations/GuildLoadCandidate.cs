using System.Collections.ObjectModel;

namespace GameSvr
{
    internal sealed class GuildLoadCandidate
    {
        internal GuildLoadCandidate(
            IReadOnlyList<string> notices,
            IReadOnlyList<GuildWarLoadCandidate> wars,
            IReadOnlyList<Association> allies,
            IReadOnlyList<GuildRankUpdateCandidate> ranks)
        {
            Notices = Array.AsReadOnly(notices?.ToArray() ?? Array.Empty<string>());
            Wars = Array.AsReadOnly(wars?.ToArray() ?? Array.Empty<GuildWarLoadCandidate>());
            Allies = Array.AsReadOnly(allies?.ToArray() ?? Array.Empty<Association>());
            Ranks = Array.AsReadOnly(ranks?.ToArray() ?? Array.Empty<GuildRankUpdateCandidate>());
        }

        internal ReadOnlyCollection<string> Notices { get; }

        internal ReadOnlyCollection<GuildWarLoadCandidate> Wars { get; }

        internal ReadOnlyCollection<Association> Allies { get; }

        internal ReadOnlyCollection<GuildRankUpdateCandidate> Ranks { get; }
    }

    internal readonly struct GuildWarLoadCandidate
    {
        internal GuildWarLoadCandidate(Association guild, int startTick, int duration)
        {
            Guild = guild;
            StartTick = startTick;
            Duration = duration;
        }

        internal Association Guild { get; }

        internal int StartTick { get; }

        internal int Duration { get; }
    }

    internal sealed class GuildLoadRankBuilder
    {
        internal GuildLoadRankBuilder(int rankNo, string rankName)
        {
            RankNo = rankNo;
            RankName = rankName ?? string.Empty;
            Members = new List<GuildMemberUpdateCandidate>();
        }

        internal int RankNo { get; }

        internal string RankName { get; }

        internal List<GuildMemberUpdateCandidate> Members { get; }
    }

    internal readonly struct GuildConfigurationLoadCandidate
    {
        internal GuildConfigurationLoadCandidate(
            int buildPoint,
            int aurae,
            int stability,
            int flourishing,
            int chiefItemCount,
            long experience)
        {
            BuildPoint = buildPoint;
            Aurae = aurae;
            Stability = stability;
            Flourishing = flourishing;
            ChiefItemCount = chiefItemCount;
            Experience = experience;
        }

        internal int BuildPoint { get; }

        internal int Aurae { get; }

        internal int Stability { get; }

        internal int Flourishing { get; }

        internal int ChiefItemCount { get; }

        internal long Experience { get; }
    }

    internal readonly struct PreparedGuildLoadCandidate
    {
        internal PreparedGuildLoadCandidate(
            bool fileLoaded,
            GuildLoadCandidate guild,
            GuildConfigurationLoadCandidate? configuration)
        {
            FileLoaded = fileLoaded;
            Guild = guild;
            Configuration = configuration;
        }

        internal bool FileLoaded { get; }

        internal GuildLoadCandidate Guild { get; }

        internal GuildConfigurationLoadCandidate? Configuration { get; }
    }
}
