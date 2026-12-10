using System;
using System.Text;

namespace SystemModule
{
    /// <summary>
    /// 屏幕中间系统消息扩展载荷。
    /// 旧协议的 SM_SYSMESSAGE 只有颜色、显示秒数和正文；脚本命令 SendCenterMsg/SendDelayMsg
    /// 还需要传递“替换模式”和 X 坐标，因此在字符串正文前添加一个可解析的轻量前缀。
    /// 未带扩展参数时保持原始文本，避免影响普通系统消息和旧测试断言。
    /// </summary>
    public static class CenterSystemMessagePayload
    {
        public const int NoXCoordinate = -1;
        private const string Prefix = "\u001fSCM|";

        public static string Encode(string message, int replaceMode, int xCoordinate)
        {
            message ??= string.Empty;
            if (replaceMode == 0 && xCoordinate < 0)
            {
                return message;
            }

            var encodedMessage = Convert.ToBase64String(Encoding.UTF8.GetBytes(message));
            return $"{Prefix}{replaceMode}|{xCoordinate}|{encodedMessage}";
        }

        public static bool TryDecode(string payload, out string message, out int replaceMode, out int xCoordinate)
        {
            message = payload ?? string.Empty;
            replaceMode = 0;
            xCoordinate = NoXCoordinate;
            if (string.IsNullOrEmpty(payload) || !payload.StartsWith(Prefix, StringComparison.Ordinal))
            {
                return false;
            }

            var parts = payload.Substring(Prefix.Length).Split(new[] { '|' }, 3);
            if (parts.Length != 3
                || !int.TryParse(parts[0], out replaceMode)
                || !int.TryParse(parts[1], out xCoordinate))
            {
                message = payload;
                replaceMode = 0;
                xCoordinate = NoXCoordinate;
                return false;
            }

            try
            {
                message = Encoding.UTF8.GetString(Convert.FromBase64String(parts[2]));
                return true;
            }
            catch (FormatException)
            {
                message = payload;
                replaceMode = 0;
                xCoordinate = NoXCoordinate;
                return false;
            }
        }

        public static string GetDisplayText(string payload)
        {
            return TryDecode(payload, out var message, out _, out _) ? message : payload ?? string.Empty;
        }
    }
}
