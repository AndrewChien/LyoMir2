using AdminContracts;

namespace GameSvr;

public sealed class GameAdminModerationService
{
    private const int MaxTargetLength = 64;
    private const int MaxReasonLength = 200;

    public GameServerAdminModerationStateDto GetState()
    {
        return new GameServerAdminModerationStateDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            MutedCharacters = SnapshotList(M2Share.g_DisableSendMsgList),
            DeniedAccounts = SnapshotList(M2Share.g_DenyAccountList),
            DeniedCharacters = SnapshotList(M2Share.g_DenyChrNameList)
        };
    }

    public GameServerAdminModerationActionResultDto Apply(GameServerAdminModerationActionRequestDto request)
    {
        var operation = NormalizeOperation(request?.Operation);
        var target = NormalizeText(request?.Target);
        var reason = NormalizeReason(request?.Reason);
        if (string.IsNullOrWhiteSpace(operation))
        {
            return Failed(operation, target, "处置类型不能为空。");
        }

        if (string.IsNullOrWhiteSpace(target))
        {
            return Failed(operation, target, "处置目标不能为空。");
        }

        if (target.Length > MaxTargetLength)
        {
            return Failed(operation, target, "处置目标不能超过 " + MaxTargetLength + " 个字符。");
        }

        if (reason.Length > MaxReasonLength)
        {
            return Failed(operation, target, "处置原因不能超过 " + MaxReasonLength + " 个字符。");
        }

        return operation switch
        {
            GameServerAdminModerationOperations.MuteCharacter => MuteCharacter(target, reason),
            GameServerAdminModerationOperations.UnmuteCharacter => UnmuteCharacter(target, reason),
            GameServerAdminModerationOperations.BanAccount => BanAccount(target, reason, request?.KickOnline ?? true),
            GameServerAdminModerationOperations.UnbanAccount => UnbanAccount(target, reason),
            GameServerAdminModerationOperations.BanCharacter => BanCharacter(target, reason, request?.KickOnline ?? true),
            GameServerAdminModerationOperations.UnbanCharacter => UnbanCharacter(target, reason),
            _ => Failed(operation, target, "不支持的处置类型：" + operation)
        };
    }

    private GameServerAdminModerationActionResultDto MuteCharacter(string target, string reason)
    {
        var wasMuted = Contains(M2Share.g_DisableSendMsgList, target);
        var saved = M2Share.AddDisableSendMsgList(target);
        if (!saved)
        {
            return Failed(GameServerAdminModerationOperations.MuteCharacter, target, "写入禁言名单失败。");
        }

        SetOnlineMuteFlag(target, muted: true);
        return Succeeded(
            GameServerAdminModerationOperations.MuteCharacter,
            target,
            reason,
            changed: !wasMuted,
            kickedOnlineCount: 0,
            wasMuted ? "玩家 " + target + " 已在禁言名单中。" : "已将玩家 " + target + " 加入禁言名单。");
    }

    private GameServerAdminModerationActionResultDto UnmuteCharacter(string target, string reason)
    {
        var wasMuted = Contains(M2Share.g_DisableSendMsgList, target);
        var removed = wasMuted && M2Share.RemoveDisableSendMsgList(target);
        if (wasMuted && !removed)
        {
            return Failed(GameServerAdminModerationOperations.UnmuteCharacter, target, "移除禁言名单失败。");
        }

        SetOnlineMuteFlag(target, muted: false);
        return Succeeded(
            GameServerAdminModerationOperations.UnmuteCharacter,
            target,
            reason,
            changed: removed,
            kickedOnlineCount: 0,
            wasMuted ? "已将玩家 " + target + " 从禁言名单移除。" : "玩家 " + target + " 当前不在禁言名单中。");
    }

    private GameServerAdminModerationActionResultDto BanAccount(string target, string reason, bool kickOnline)
    {
        var wasDenied = Contains(M2Share.g_DenyAccountList, target);
        var saved = M2Share.AddDenyAccountList(target, persistent: true);
        if (!saved)
        {
            return Failed(GameServerAdminModerationOperations.BanAccount, target, "写入账号封禁名单失败。");
        }

        var kicked = kickOnline ? RequestKickOnlineByAccount(target) : 0;
        return Succeeded(
            GameServerAdminModerationOperations.BanAccount,
            target,
            reason,
            changed: !wasDenied,
            kickedOnlineCount: kicked,
            wasDenied
                ? "账号 " + target + " 已在封禁名单中，在线踢下线请求数 " + kicked + "。"
                : "已将账号 " + target + " 加入封禁名单，在线踢下线请求数 " + kicked + "。");
    }

    private GameServerAdminModerationActionResultDto UnbanAccount(string target, string reason)
    {
        var wasDenied = Contains(M2Share.g_DenyAccountList, target);
        var removed = wasDenied && M2Share.RemoveDenyAccountList(target);
        if (wasDenied && !removed)
        {
            return Failed(GameServerAdminModerationOperations.UnbanAccount, target, "移除账号封禁名单失败。");
        }

        return Succeeded(
            GameServerAdminModerationOperations.UnbanAccount,
            target,
            reason,
            changed: removed,
            kickedOnlineCount: 0,
            wasDenied ? "已将账号 " + target + " 从封禁名单移除。" : "账号 " + target + " 当前不在封禁名单中。");
    }

    private GameServerAdminModerationActionResultDto BanCharacter(string target, string reason, bool kickOnline)
    {
        var wasDenied = Contains(M2Share.g_DenyChrNameList, target);
        var saved = M2Share.AddDenyChrNameList(target, persistent: true);
        if (!saved)
        {
            return Failed(GameServerAdminModerationOperations.BanCharacter, target, "写入角色封禁名单失败。");
        }

        var kicked = kickOnline ? RequestKickOnlineByCharacter(target) : 0;
        return Succeeded(
            GameServerAdminModerationOperations.BanCharacter,
            target,
            reason,
            changed: !wasDenied,
            kickedOnlineCount: kicked,
            wasDenied
                ? "角色 " + target + " 已在封禁名单中，在线踢下线请求数 " + kicked + "。"
                : "已将角色 " + target + " 加入封禁名单，在线踢下线请求数 " + kicked + "。");
    }

    private GameServerAdminModerationActionResultDto UnbanCharacter(string target, string reason)
    {
        var wasDenied = Contains(M2Share.g_DenyChrNameList, target);
        var removed = wasDenied && M2Share.RemoveDenyChrNameList(target);
        if (wasDenied && !removed)
        {
            return Failed(GameServerAdminModerationOperations.UnbanCharacter, target, "移除角色封禁名单失败。");
        }

        return Succeeded(
            GameServerAdminModerationOperations.UnbanCharacter,
            target,
            reason,
            changed: removed,
            kickedOnlineCount: 0,
            wasDenied ? "已将角色 " + target + " 从封禁名单移除。" : "角色 " + target + " 当前不在封禁名单中。");
    }

    private static void SetOnlineMuteFlag(string characterName, bool muted)
    {
        var playObject = M2Share.UserEngine?.GetPlayObject(characterName);
        if (playObject != null)
        {
            playObject.m_boFilterSendMsg = muted;
        }
    }

    private static int RequestKickOnlineByCharacter(string characterName)
    {
        var playObject = M2Share.UserEngine?.GetPlayObject(characterName);
        if (playObject == null)
        {
            return 0;
        }

        playObject.RecordKickOffline();
        playObject.m_boKickFlag = true;
        playObject.m_boEmergencyClose = true;
        return 1;
    }

    private static int RequestKickOnlineByAccount(string account)
    {
        var engine = M2Share.UserEngine;
        if (engine == null)
        {
            return 0;
        }

        var affected = 0;
        foreach (var playObject in engine.PlayObjects)
        {
            if (playObject == null
                || playObject.m_boGhost
                || !string.Equals((playObject.m_sUserID ?? string.Empty).Trim(), account, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            playObject.RecordKickOffline();
            playObject.m_boKickFlag = true;
            playObject.m_boEmergencyClose = true;
            affected++;
        }

        return affected;
    }

    private static GameServerAdminModerationActionResultDto Succeeded(
        string operation,
        string target,
        string reason,
        bool changed,
        int kickedOnlineCount,
        string summary)
    {
        return new GameServerAdminModerationActionResultDto
        {
            Success = true,
            Changed = changed,
            AppliedAtUtc = DateTimeOffset.UtcNow,
            Operation = operation,
            Target = target,
            Reason = reason,
            KickedOnlineCount = kickedOnlineCount,
            Summary = summary
        };
    }

    private static GameServerAdminModerationActionResultDto Failed(string operation, string target, string summary)
    {
        return new GameServerAdminModerationActionResultDto
        {
            Success = false,
            AppliedAtUtc = DateTimeOffset.UtcNow,
            Operation = operation ?? string.Empty,
            Target = target ?? string.Empty,
            Reason = summary,
            Summary = summary
        };
    }

    private static IReadOnlyList<string> SnapshotList(IEnumerable<string> values)
    {
        return (values ?? Array.Empty<string>())
            .Select(NormalizeText)
            .Where(static item => !string.IsNullOrWhiteSpace(item))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(static item => item, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static bool Contains(IEnumerable<string> values, string target)
    {
        var normalized = NormalizeText(target);
        return (values ?? Array.Empty<string>())
            .Any(item => string.Equals(NormalizeText(item), normalized, StringComparison.OrdinalIgnoreCase));
    }

    private static string NormalizeOperation(string value)
    {
        return (value ?? string.Empty).Trim();
    }

    private static string NormalizeText(string value)
    {
        return (value ?? string.Empty).Trim();
    }

    private static string NormalizeReason(string value)
    {
        return (value ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n').Trim();
    }
}
