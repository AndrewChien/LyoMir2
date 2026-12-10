namespace AdminContracts;

public static class AdminPermissionNames
{
    public const string PageAccess = "page.access";
    public const string ConfigSave = "config.save";
    public const string DatabaseWrite = "database.write";
    public const string ScriptHotReload = "script.hot_reload";
    public const string GmCommandExecute = "gm.command.execute";
    public const string ServiceControl = "service.control";
    public const string BackupRestore = "backup.restore";
    public const string AuditRead = "audit.read";
    public const string SecurityManage = "security.manage";
}

public static class AdminRoleNames
{
    public const string Gm = "GM";
    public const string SuperAdmin = "SuperAdmin";
    public const string OpsAdmin = "OpsAdmin";
    public const string ConfigAdmin = "ConfigAdmin";
    public const string DataAdmin = "DataAdmin";
    public const string ScriptAdmin = "ScriptAdmin";
    public const string Support = "Support";
    public const string ReadOnlyAuditor = "ReadOnlyAuditor";
}

public static class AdminUserSourceNames
{
    public const string Local = "Local";
    public const string GameAccount = "GameAccount";
    public const string Bootstrap = "Bootstrap";
}

public sealed record AdminPermissionDto
{
    public string Name { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;
}

public sealed record AdminRoleDto
{
    public string Name { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;

    public IReadOnlyList<string> Permissions { get; init; } = Array.Empty<string>();
}

public sealed record AdminUserDto
{
    public string UserName { get; init; } = string.Empty;

    public string Source { get; init; } = AdminUserSourceNames.Local;

    public IReadOnlyList<string> Roles { get; init; } = Array.Empty<string>();

    public bool IsDisabled { get; init; }

    public DateTimeOffset CreatedAtUtc { get; init; }

    public DateTimeOffset LastPasswordChangedAtUtc { get; init; }
}

public sealed record AdminAuthenticatedUserDto
{
    public string UserName { get; init; } = string.Empty;

    public string Source { get; init; } = AdminUserSourceNames.Local;

    public IReadOnlyList<string> Roles { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> Permissions { get; init; } = Array.Empty<string>();
}

public sealed record AdminSecurityOverviewDto
{
    public bool HasUsers { get; init; }

    public bool HasLocalUsers { get; init; }

    public bool BootstrapAdminConfigured { get; init; }

    public string BootstrapAdminUserName { get; init; } = string.Empty;

    public int GameAccountAdminCount { get; init; }

    public string GameAccountProvider { get; init; } = string.Empty;

    public string GameAccountSourceStatus { get; init; } = string.Empty;

    public IReadOnlyList<AdminUserDto> Users { get; init; } = Array.Empty<AdminUserDto>();

    public IReadOnlyList<AdminRoleDto> Roles { get; init; } = Array.Empty<AdminRoleDto>();

    public IReadOnlyList<AdminPermissionDto> Permissions { get; init; } = Array.Empty<AdminPermissionDto>();
}

public sealed record AdminGameAccountAdminAuthorizeRequestDto
{
    public string LoginId { get; init; } = string.Empty;

    public IReadOnlyList<string> Roles { get; init; } = Array.Empty<string>();
}

public sealed record AdminGameAccountAdminStatusRequestDto
{
    public string LoginId { get; init; } = string.Empty;

    public bool IsDisabled { get; init; }
}
