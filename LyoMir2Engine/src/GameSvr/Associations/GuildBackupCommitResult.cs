namespace GameSvr
{
    internal sealed class GuildBackupCommitResult
    {
        internal GuildBackupCommitResult(
            GuildRosterSnapshot rosterBefore,
            GuildRelationsSnapshot relationsBefore,
            GuildDynamicVariablesSnapshot dynamicVariablesBefore,
            GuildRosterSnapshot rosterAfter,
            GuildRelationsSnapshot relationsAfter,
            GuildDynamicVariablesSnapshot dynamicVariablesAfter)
        {
            RosterBefore = rosterBefore ?? throw new ArgumentNullException(nameof(rosterBefore));
            RelationsBefore = relationsBefore ?? throw new ArgumentNullException(nameof(relationsBefore));
            DynamicVariablesBefore = dynamicVariablesBefore
                ?? throw new ArgumentNullException(nameof(dynamicVariablesBefore));
            RosterAfter = rosterAfter ?? throw new ArgumentNullException(nameof(rosterAfter));
            RelationsAfter = relationsAfter ?? throw new ArgumentNullException(nameof(relationsAfter));
            DynamicVariablesAfter = dynamicVariablesAfter
                ?? throw new ArgumentNullException(nameof(dynamicVariablesAfter));
        }

        internal GuildRosterSnapshot RosterBefore { get; }

        internal GuildRelationsSnapshot RelationsBefore { get; }

        internal GuildDynamicVariablesSnapshot DynamicVariablesBefore { get; }

        internal GuildRosterSnapshot RosterAfter { get; }

        internal GuildRelationsSnapshot RelationsAfter { get; }

        internal GuildDynamicVariablesSnapshot DynamicVariablesAfter { get; }
    }
}
