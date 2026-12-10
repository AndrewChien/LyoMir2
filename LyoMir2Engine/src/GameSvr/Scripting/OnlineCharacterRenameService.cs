using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using SystemModule;
using SystemModule.Common;

namespace GameSvr.Scripting
{
    internal static class OnlineCharacterRenameService
    {
        private static readonly BoundedSerialExecutor RenameExecutor = new(32);
        private const int MaxClientNameBytes = 20;

        private const string MessageTargetEmpty = "\u5728\u7ebf\u6539\u540d\u76ee\u6807\u4e3a\u7a7a\u3002";
        private const string MessageOnlineNameExists = "\u76ee\u6807\u89d2\u8272\u540d\u5df2\u6709\u5728\u7ebf\u73a9\u5bb6\u4f7f\u7528\u3002";
        private const string MessageDbRollbackFailed = " \u6570\u636e\u5e93\u56de\u6eda\u5931\u8d25: ";
        private const string MessageRuntimeRollbackFailed = "[CHANGEUSERNAME] \u8fd0\u884c\u65f6\u56de\u6eda\u5931\u8d25: ";
        private const string MessageGuildSaveFailed = "\u884c\u4f1a\u6587\u4ef6\u4fdd\u5b58\u5931\u8d25\u3002";
        private const string MessageOldNameEmpty = "\u5f53\u524d\u89d2\u8272\u540d\u4e3a\u7a7a\u3002";
        private const string MessageNewNameTooShort = "\u76ee\u6807\u89d2\u8272\u540d\u957f\u5ea6\u4e0d\u8db3\u3002";
        private const string MessageNewNameTooLong = "\u76ee\u6807\u89d2\u8272\u540d\u8d85\u8fc7\u5ba2\u6237\u7aef\u663e\u793a\u957f\u5ea6\u3002";
        private const string MessageNewNameDenied = "\u76ee\u6807\u89d2\u8272\u540d\u4f4d\u4e8e\u7981\u6b62\u89d2\u8272\u540d\u5217\u8868\u3002";
        private const string MessageNewNameIllegal = "\u76ee\u6807\u89d2\u8272\u540d\u5305\u542b\u975e\u6cd5\u5b57\u7b26\u3002";

        public static bool TryRename(TPlayObject player, string requestedNewName, out string message)
        {
            message = string.Empty;
            if (player == null)
            {
                message = MessageTargetEmpty;
                return false;
            }

            var oldName = NormalizeName(player.m_sCharName);
            var newName = NormalizeName(requestedNewName);
            if (!ValidateNewName(oldName, newName, out message))
            {
                return false;
            }

            if (string.Equals(oldName, newName, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            var operationMessage = string.Empty;
            var success = RenameExecutor.Execute(() =>
            {
                oldName = NormalizeName(player.m_sCharName);
                if (!ValidateNewName(oldName, newName, out operationMessage))
                {
                    return false;
                }

                if (M2Share.UserEngine?.GetPlayObject(newName) != null)
                {
                    operationMessage = MessageOnlineNameExists;
                    return false;
                }

                if (!TryRenameDatabaseThroughDbSvr(oldName, newName, out var playerId, out operationMessage))
                {
                    return false;
                }

                if (!RenamePendingSaveRecords(oldName, newName, out operationMessage))
                {
                    RenamePendingSaveRecords(newName, oldName, out _);
                    TryRenameDatabaseThroughDbSvr(newName, oldName, out _, out var pendingRollbackMessage);
                    if (!string.IsNullOrWhiteSpace(pendingRollbackMessage))
                    {
                        operationMessage += MessageDbRollbackFailed + pendingRollbackMessage;
                    }

                    return false;
                }

                if (TryApplyRuntimeRename(player, oldName, newName, out var runtimeSnapshot, out operationMessage))
                {
                    M2Share.MainOutMessage("[CHANGEUSERNAME] " + oldName + " -> " + newName + " PlayerId=" + playerId.ToString(CultureInfo.InvariantCulture));
                    return true;
                }

                TryRestoreRuntimeRename(runtimeSnapshot);
                if (!RenamePendingSaveRecords(newName, oldName, out var pendingRestoreMessage))
                {
                    operationMessage += " " + pendingRestoreMessage;
                }

                if (!TryRenameDatabaseThroughDbSvr(newName, oldName, out _, out var rollbackMessage))
                {
                    operationMessage += MessageDbRollbackFailed + rollbackMessage;
                }

                return false;
            });

            message = operationMessage;
            return success;
        }

        private static bool TryRenameDatabaseThroughDbSvr(string oldName, string newName, out int playerId, out string message)
        {
            return HumDataService.RenameHumRcdInDB(oldName, newName, out playerId, out message);
        }

        private static bool RenamePendingSaveRecords(string oldName, string newName, out string message)
        {
            message = string.Empty;
            if (M2Share.FrontEngine == null)
            {
                return true;
            }

            if (M2Share.FrontEngine.RenamePendingSaveRecords(oldName, newName))
            {
                return true;
            }

            message = "\u91cd\u547d\u540d\u5f85\u4fdd\u5b58\u89d2\u8272\u5feb\u7167\u5931\u8d25\u3002";
            return false;
        }

        private static bool TryApplyRuntimeRename(
            TPlayObject player,
            string oldName,
            string newName,
            out RenameRuntimeSnapshot snapshot,
            out string message)
        {
            message = string.Empty;
            snapshot = RenameRuntimeSnapshot.Capture(player, oldName, newName);
            try
            {
                player.m_sCharName = newName;
                UpdateOnlineRelations(oldName, newName);
                if (!TryUpdateGuildMembership(player, oldName, newName, out message))
                {
                    return false;
                }

                player.RefShowName();
                if (player.m_MyGuild != null)
                {
                    player.m_sGuildRankName = player.m_MyGuild.GetRankName(player, ref player.m_nGuildRankNo);
                    player.RefRankInfo(player.m_nGuildRankNo, player.m_sGuildRankName);
                    player.m_MyGuild.RefMemberName();
                }

                return true;
            }
            catch (Exception ex)
            {
                message = ex.Message;
                return false;
            }
        }

        private static void TryRestoreRuntimeRename(RenameRuntimeSnapshot snapshot)
        {
            if (snapshot.Player == null)
            {
                return;
            }

            try
            {
                snapshot.Player.m_sCharName = snapshot.OldName;
                snapshot.Player.m_sDearName = snapshot.OldDearName;
                snapshot.Player.m_sMasterName = snapshot.OldMasterName;
                snapshot.Player.m_DearHuman = snapshot.OldDearHuman;
                snapshot.Player.m_MasterHuman = snapshot.OldMasterHuman;
                snapshot.Player.m_MyGuild = snapshot.OldGuild;
                snapshot.Player.m_sGuildRankName = snapshot.OldGuildRankName;
                snapshot.Player.m_nGuildRankNo = snapshot.OldGuildRankNo;
                snapshot.Player.m_MasterList.Clear();
                foreach (var item in snapshot.OldMasterList)
                {
                    snapshot.Player.m_MasterList.Add(item);
                }

                foreach (var relation in snapshot.Relations)
                {
                    relation.Restore();
                }

                foreach (var guildChange in snapshot.GuildChanges)
                {
                    guildChange.Guild.TryRenameMember(
                        guildChange.NewName,
                        guildChange.OldName,
                        guildChange.OldPlayObject);
                    guildChange.Guild.TrySaveGuildInfoFile();
                }

                snapshot.Player.RefShowName();
                snapshot.Player.m_MyGuild?.RefMemberName();
                if (snapshot.Player.m_MyGuild != null)
                {
                    snapshot.Player.RefRankInfo(snapshot.Player.m_nGuildRankNo, snapshot.Player.m_sGuildRankName);
                }
            }
            catch (Exception ex)
            {
                M2Share.MainOutMessage(MessageRuntimeRollbackFailed + ex.Message);
            }
        }

        private static void UpdateOnlineRelations(string oldName, string newName)
        {
            if (M2Share.UserEngine == null)
            {
                return;
            }

            foreach (var online in M2Share.UserEngine.PlayObjects)
            {
                if (online == null)
                {
                    continue;
                }

                if (string.Equals(online.m_sDearName, oldName, StringComparison.OrdinalIgnoreCase))
                {
                    online.m_sDearName = newName;
                    online.m_DearHuman = M2Share.UserEngine.GetPlayObject(newName);
                    online.RefShowName();
                }

                if (string.Equals(online.m_sMasterName, oldName, StringComparison.OrdinalIgnoreCase))
                {
                    online.m_sMasterName = newName;
                    online.m_MasterHuman = M2Share.UserEngine.GetPlayObject(newName);
                    online.RefShowName();
                }
            }
        }

        private static bool TryUpdateGuildMembership(TPlayObject player, string oldName, string newName, out string message)
        {
            message = string.Empty;
            var guild = player.m_MyGuild ?? M2Share.GuildManager?.MemberOfGuild(oldName);
            if (guild == null)
            {
                return true;
            }

            GuildMemberRenameResult renameResult = guild.TryRenameMember(oldName, newName, player);
            if (renameResult == GuildMemberRenameResult.NotFound)
            {
                return true;
            }

            if (renameResult == GuildMemberRenameResult.TargetExists)
            {
                message = MessageOnlineNameExists;
                return false;
            }

            if (!guild.TrySaveGuildInfoFile())
            {
                message = MessageGuildSaveFailed;
                return false;
            }

            player.m_MyGuild = guild;
            player.m_sGuildRankName = guild.GetRankName(player, ref player.m_nGuildRankNo);
            return true;
        }

        private static bool ValidateNewName(string oldName, string newName, out string message)
        {
            message = string.Empty;
            if (string.IsNullOrWhiteSpace(oldName))
            {
                message = MessageOldNameEmpty;
                return false;
            }

            if (string.IsNullOrWhiteSpace(newName) || newName.Length < 2)
            {
                message = MessageNewNameTooShort;
                return false;
            }

            if (LegacyProtocolEncoding.Gb2312.GetByteCount(newName) > MaxClientNameBytes)
            {
                message = MessageNewNameTooLong;
                return false;
            }

            if (M2Share.g_DenyChrNameList != null &&
                M2Share.g_DenyChrNameList.Any(item => string.Equals(item, newName, StringComparison.OrdinalIgnoreCase)))
            {
                message = MessageNewNameDenied;
                return false;
            }

            if (newName.IndexOfAny(new[] { '/', '\\', '@', '\t', '\r', '\n', '\0' }) >= 0)
            {
                message = MessageNewNameIllegal;
                return false;
            }

            return true;
        }

        private static string NormalizeName(string value)
        {
            return (value ?? string.Empty).Trim();
        }

        private sealed class RenameRuntimeSnapshot
        {
            public TPlayObject Player { get; init; }
            public string OldName { get; init; }
            public string OldDearName { get; init; }
            public string OldMasterName { get; init; }
            public TPlayObject OldDearHuman { get; init; }
            public TPlayObject OldMasterHuman { get; init; }
            public Association OldGuild { get; init; }
            public string OldGuildRankName { get; init; }
            public int OldGuildRankNo { get; init; }
            public List<TPlayObject> OldMasterList { get; init; } = new List<TPlayObject>();
            public List<RelationSnapshot> Relations { get; init; } = new List<RelationSnapshot>();
            public List<GuildMemberSnapshot> GuildChanges { get; init; } = new List<GuildMemberSnapshot>();

            public static RenameRuntimeSnapshot Capture(TPlayObject player, string oldName, string newName)
            {
                var snapshot = new RenameRuntimeSnapshot
                {
                    Player = player,
                    OldName = oldName,
                    OldDearName = player.m_sDearName,
                    OldMasterName = player.m_sMasterName,
                    OldDearHuman = player.m_DearHuman,
                    OldMasterHuman = player.m_MasterHuman,
                    OldGuild = player.m_MyGuild,
                    OldGuildRankName = player.m_sGuildRankName,
                    OldGuildRankNo = player.m_nGuildRankNo,
                    OldMasterList = new List<TPlayObject>(player.m_MasterList)
                };

                if (M2Share.UserEngine != null)
                {
                    foreach (var online in M2Share.UserEngine.PlayObjects)
                    {
                        if (online == null || online == player)
                        {
                            continue;
                        }

                        if (string.Equals(online.m_sDearName, oldName, StringComparison.OrdinalIgnoreCase)
                            || string.Equals(online.m_sMasterName, oldName, StringComparison.OrdinalIgnoreCase))
                        {
                            snapshot.Relations.Add(RelationSnapshot.Capture(online));
                        }
                    }
                }

                var guild = player.m_MyGuild ?? M2Share.GuildManager?.MemberOfGuild(oldName);
                if (guild != null)
                {
                    GuildRosterSnapshot roster = guild.GetRosterSnapshot();
                    var found = false;
                    for (var rankIndex = 0; rankIndex < roster.Ranks.Count && !found; rankIndex++)
                    {
                        GuildRankSnapshot rank = roster.Ranks[rankIndex];
                        for (var memberIndex = 0; memberIndex < rank.Members.Count; memberIndex++)
                        {
                            GuildRosterMemberSnapshot member = rank.Members[memberIndex];
                            if (string.Equals(member.MemberName, oldName, StringComparison.OrdinalIgnoreCase))
                            {
                                snapshot.GuildChanges.Add(new GuildMemberSnapshot
                                {
                                    Guild = guild,
                                    OldName = member.MemberName,
                                    NewName = newName,
                                    OldPlayObject = member.PlayObject
                                });
                                found = true;
                                break;
                            }
                        }
                    }
                }

                return snapshot;
            }
        }

        private sealed class RelationSnapshot
        {
            public TPlayObject Player { get; init; }
            public string DearName { get; init; }
            public string MasterName { get; init; }
            public TPlayObject DearHuman { get; init; }
            public TPlayObject MasterHuman { get; init; }

            public static RelationSnapshot Capture(TPlayObject player)
            {
                return new RelationSnapshot
                {
                    Player = player,
                    DearName = player.m_sDearName,
                    MasterName = player.m_sMasterName,
                    DearHuman = player.m_DearHuman,
                    MasterHuman = player.m_MasterHuman
                };
            }

            public void Restore()
            {
                if (Player == null)
                {
                    return;
                }

                Player.m_sDearName = DearName;
                Player.m_sMasterName = MasterName;
                Player.m_DearHuman = DearHuman;
                Player.m_MasterHuman = MasterHuman;
                Player.RefShowName();
            }
        }

        private sealed class GuildMemberSnapshot
        {
            public Association Guild { get; init; }
            public string OldName { get; init; }
            public string NewName { get; init; }
            public TPlayObject OldPlayObject { get; init; }
        }
    }
}
