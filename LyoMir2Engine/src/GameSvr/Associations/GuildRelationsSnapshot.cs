using System.Collections.ObjectModel;

namespace GameSvr
{
    public sealed class GuildRelationsSnapshot
    {
        private static readonly ReadOnlyCollection<string> EmptyStrings = Array.AsReadOnly(Array.Empty<string>());
        private static readonly ReadOnlyCollection<Association> EmptyGuilds = Array.AsReadOnly(Array.Empty<Association>());
        private static readonly ReadOnlyCollection<GuildWarSnapshot> EmptyWars = Array.AsReadOnly(Array.Empty<GuildWarSnapshot>());

        internal static readonly GuildRelationsSnapshot Empty = new(
            EmptyStrings,
            EmptyGuilds,
            EmptyWars,
            EmptyStrings);

        private GuildRelationsSnapshot(
            ReadOnlyCollection<string> notices,
            ReadOnlyCollection<Association> allies,
            ReadOnlyCollection<GuildWarSnapshot> wars,
            ReadOnlyCollection<string> contestMembers)
        {
            Notices = notices;
            Allies = allies;
            Wars = wars;
            ContestMembers = contestMembers;
        }

        public IReadOnlyList<string> Notices { get; }

        public IReadOnlyList<Association> Allies { get; }

        public IReadOnlyList<GuildWarSnapshot> Wars { get; }

        public IReadOnlyList<string> ContestMembers { get; }

        internal static GuildRelationsSnapshot Create(
            IList<string> notices,
            IList<Association> allies,
            IList<TWarGuild> wars,
            IList<string> contestMembers)
        {
            string[] noticeSnapshot = notices?.ToArray() ?? Array.Empty<string>();
            Association[] allySnapshot = allies?.ToArray() ?? Array.Empty<Association>();
            string[] contestMemberSnapshot = contestMembers?.ToArray() ?? Array.Empty<string>();
            if (wars == null || wars.Count == 0)
            {
                return new GuildRelationsSnapshot(
                    Array.AsReadOnly(noticeSnapshot),
                    Array.AsReadOnly(allySnapshot),
                    EmptyWars,
                    Array.AsReadOnly(contestMemberSnapshot));
            }

            var warSnapshot = new List<GuildWarSnapshot>(wars.Count);
            for (var index = 0; index < wars.Count; index++)
            {
                TWarGuild war = wars[index];
                if (war?.Guild == null)
                {
                    continue;
                }

                warSnapshot.Add(new GuildWarSnapshot(
                    war.Guild,
                    war.dwWarTick,
                    war.dwWarTime));
            }

            return new GuildRelationsSnapshot(
                Array.AsReadOnly(noticeSnapshot),
                Array.AsReadOnly(allySnapshot),
                Array.AsReadOnly(warSnapshot.ToArray()),
                Array.AsReadOnly(contestMemberSnapshot));
        }
    }

    public sealed class GuildWarSnapshot
    {
        internal GuildWarSnapshot(Association guild, int startTick, int duration)
        {
            Guild = guild;
            StartTick = startTick;
            Duration = duration;
        }

        public Association Guild { get; }

        public int StartTick { get; }

        public int Duration { get; }

        public override string ToString()
        {
            return Guild?.sGuildName ?? string.Empty;
        }
    }
}
