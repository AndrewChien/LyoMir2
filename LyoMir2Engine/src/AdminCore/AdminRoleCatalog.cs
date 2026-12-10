using AdminContracts;

namespace AdminCore;

public static class AdminRoleCatalog
{
    public static IReadOnlyList<AdminPermissionDto> Permissions { get; } =
    [
        new() { Name = AdminPermissionNames.PageAccess, DisplayName = "页面访问", Description = "访问后台页面和只读 API。" },
        new() { Name = AdminPermissionNames.ConfigSave, DisplayName = "配置保存", Description = "保存服务配置和运行配置。" },
        new() { Name = AdminPermissionNames.DatabaseWrite, DisplayName = "数据库写入", Description = "执行数据库新增、修改、删除和导入。" },
        new() { Name = AdminPermissionNames.ScriptHotReload, DisplayName = "脚本热更", Description = "保存、编译和热更 C# 脚本。" },
        new() { Name = AdminPermissionNames.GmCommandExecute, DisplayName = "GM 命令", Description = "向服务端发送 GM 命令。" },
        new() { Name = AdminPermissionNames.ServiceControl, DisplayName = "服务启停", Description = "启动、停止、重启或强制结束服务进程。" },
        new() { Name = AdminPermissionNames.BackupRestore, DisplayName = "备份恢复", Description = "创建备份、执行恢复和回滚。" },
        new() { Name = AdminPermissionNames.AuditRead, DisplayName = "记录查看", Description = "查看结果区和安全事件。" },
        new() { Name = AdminPermissionNames.SecurityManage, DisplayName = "后台维护", Description = "维护 GM 后台登录账号、密钥和本机令牌。" }
    ];

    public static IReadOnlyList<AdminRoleDto> Roles { get; } =
    [
        new()
        {
            Name = AdminRoleNames.Gm,
            DisplayName = "GM",
            Permissions = Permissions.Select(permission => permission.Name).ToArray()
        }
    ];

    public static IReadOnlyList<string> ResolvePermissions(IEnumerable<string> roles)
    {
        return Permissions
            .Select(permission => permission.Name)
            .OrderBy(permission => permission, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}
