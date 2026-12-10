using System.Collections.ObjectModel;

namespace GameSvr
{
    internal sealed class GuildWarExpirationCommitResult
    {
        internal GuildWarExpirationCommitResult(
            IReadOnlyList<Association> expiredGuilds,
            GuildRosterSnapshot roster,
            GuildRelationsSnapshot relations)
        {
            Association[] detachedGuilds = expiredGuilds?.ToArray() ?? Array.Empty<Association>();
            ExpiredGuilds = Array.AsReadOnly(detachedGuilds);
            Roster = roster ?? throw new ArgumentNullException(nameof(roster));
            Relations = relations ?? throw new ArgumentNullException(nameof(relations));
        }

        internal ReadOnlyCollection<Association> ExpiredGuilds { get; }

        internal GuildRosterSnapshot Roster { get; }

        internal GuildRelationsSnapshot Relations { get; }

        internal bool HasExpiredWars => ExpiredGuilds.Count > 0;
    }
}
