namespace AdminContracts;

public static class AdminSensitiveActionNames
{
    public const string BackupRestore = "backup.restore";
    public const string DatabaseDelete = "database.delete";
    public const string DatabaseBulkWrite = "database.bulk_write";
    public const string ScriptHotReload = "script.hot_reload";
    public const string ServiceForceStop = "service.force_stop";
    public const string DatabaseMigration = "database.migration";
    public const string SecuritySecretReset = "security.secret_reset";
    public const string SecurityUserManage = "security.user_manage";
    public const string RuntimeBulkWrite = "runtime.bulk_write";
    public const string ConfigWrite = "config.write";
    public const string GmAnnouncementSend = "gm.announcement.send";
    public const string GmPlayerKick = "gm.player.kick";
    public const string GmModerationChange = "gm.moderation.change";
    public const string GmMailCompensationSend = "gm.mail_compensation.send";
    public const string GmCommandExecute = "gm.command.execute";
}

public sealed record AdminSensitiveActionRequestDto
{
    public string ActionName { get; init; } = string.Empty;

    public string Target { get; init; } = string.Empty;

    public string Summary { get; init; } = string.Empty;

    public string? Detail { get; init; }
}

public sealed record AdminSensitiveActionChallengeDto
{
    public string ChallengeId { get; init; } = string.Empty;

    public string ActionName { get; init; } = string.Empty;

    public string Target { get; init; } = string.Empty;

    public string Summary { get; init; } = string.Empty;

    public string? Detail { get; init; }

    public DateTimeOffset ExpiresAtUtc { get; init; }
}
