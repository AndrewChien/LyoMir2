using AdminContracts;

namespace GameSvr;

public sealed class GameAdminCommandService
{
    public GameServerAdminCommandResultDto Execute(string commandLine)
    {
        if (string.IsNullOrWhiteSpace(commandLine))
        {
            return Reject("命令内容不能为空。");
        }

        var normalized = commandLine.Trim();
        if (!normalized.StartsWith('@'))
        {
            normalized = "@" + normalized;
        }

        var commandName = ExtractCommandName(normalized);
        if (string.IsNullOrWhiteSpace(commandName))
        {
            return Reject("无法解析命令名称。");
        }

        if (M2Share.CommandSystem == null)
        {
            return new GameServerAdminCommandResultDto
            {
                Accepted = false,
                Success = false,
                CommandName = commandName,
                Output = string.Empty,
                Reason = "命令系统尚未初始化。"
            };
        }

        var output = M2Share.CommandSystem.ExecAdminCmd(normalized, out var executedCommandName);
        return new GameServerAdminCommandResultDto
        {
            Accepted = true,
            Success = !string.IsNullOrWhiteSpace(output) && !output.StartsWith("未知命令:", StringComparison.Ordinal),
            CommandName = string.IsNullOrWhiteSpace(executedCommandName) ? commandName : executedCommandName,
            Output = output ?? string.Empty,
            Reason = string.Empty
        };
    }

    private static string ExtractCommandName(string commandLine)
    {
        var line = commandLine.TrimStart();
        if (line.StartsWith('@'))
        {
            line = line[1..];
        }

        var index = line.IndexOf(' ');
        return index >= 0 ? line[..index].Trim() : line.Trim();
    }

    private static GameServerAdminCommandResultDto Reject(string reason)
    {
        return new GameServerAdminCommandResultDto
        {
            Accepted = false,
            Success = false,
            Reason = reason
        };
    }
}
