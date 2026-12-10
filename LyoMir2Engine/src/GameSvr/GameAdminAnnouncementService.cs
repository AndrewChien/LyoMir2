using AdminContracts;
using SystemModule;

namespace GameSvr;

public sealed class GameAdminAnnouncementService
{
    private const int MaxMessageLength = 500;

    public GameServerAdminAnnouncementResultDto Send(GameServerAdminAnnouncementRequestDto request)
    {
        if (M2Share.UserEngine == null)
        {
            return Failed("UserEngine 尚未初始化，无法发送公告。");
        }

        var message = NormalizeMessage(request == null ? string.Empty : request.Message);
        if (string.IsNullOrWhiteSpace(message))
        {
            return Failed("公告内容不能为空。");
        }

        if (message.Length > MaxMessageLength)
        {
            return Failed("公告内容不能超过 " + MaxMessageLength + " 个字符。");
        }

        var messageType = NormalizeMessageType(request == null ? string.Empty : request.MessageType);
        var targetPlayerCount = M2Share.UserEngine.PlayObjects.Count(player => player != null && !player.m_boGhost);
        M2Share.UserEngine.SendBroadCastMsg(message, messageType);

        return new GameServerAdminAnnouncementResultDto
        {
            Success = true,
            SentAtUtc = DateTimeOffset.UtcNow,
            Message = message,
            MessageType = messageType.ToString(),
            TargetPlayerCount = targetPlayerCount,
            Summary = "公告已发送，可见在线玩家 " + targetPlayerCount + " 人。"
        };
    }

    private static GameServerAdminAnnouncementResultDto Failed(string reason)
    {
        return new GameServerAdminAnnouncementResultDto
        {
            Success = false,
            SentAtUtc = DateTimeOffset.UtcNow,
            Reason = reason,
            Summary = reason
        };
    }

    private static string NormalizeMessage(string value)
    {
        return (value ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n').Trim();
    }

    private static MsgType NormalizeMessageType(string value)
    {
        return (value ?? string.Empty).Trim().ToLowerInvariant() switch
        {
            "system" => MsgType.System,
            "gm" => MsgType.GM,
            "hint" => MsgType.Hint,
            "notice" => MsgType.Notice,
            "announcement" => MsgType.Notice,
            _ => MsgType.Notice
        };
    }
}
