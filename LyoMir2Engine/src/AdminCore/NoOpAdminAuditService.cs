using AdminContracts;

namespace AdminCore;

public sealed class NoOpAdminAuditService : IAdminAuditSink, IAdminAuditLogReader, IAdminAuditLogMaintenance
{
    public ValueTask AppendAsync(AdminAuditRecordDto record, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.CompletedTask;
    }

    public ValueTask<AdminAuditLogPageDto> GetRecentAsync(int take, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(new AdminAuditLogPageDto
        {
            Take = Math.Max(0, take),
            TotalCount = 0
        });
    }

    public ValueTask<AdminAuditLogPageDto> SearchAsync(AdminAuditLogQueryDto query, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        query ??= new AdminAuditLogQueryDto();
        return ValueTask.FromResult(new AdminAuditLogPageDto
        {
            Take = Math.Max(0, query.Take),
            FromUtc = query.FromUtc,
            ToUtc = query.ToUtc,
            TotalCount = 0
        });
    }

    public ValueTask<AdminAuditBackupDto> BackupAsync(string actor, string? clientIp = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(new AdminAuditBackupDto
        {
            CreatedAtUtc = DateTimeOffset.UtcNow,
            BackupDirectory = string.Empty
        });
    }

    public ValueTask<AdminAuditRestorePreviewDto> PreviewRestoreAsync(
        AdminAuditRestorePreviewRequestDto request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(new AdminAuditRestorePreviewDto
        {
            PreviewedAtUtc = DateTimeOffset.UtcNow,
            BackupDirectory = request?.BackupDirectory ?? string.Empty,
            Impact = "GM 单一后台模式已停用结果区，不再提供旧备份恢复。",
            CanRestore = false,
            BlockReason = "结果区已停用。"
        });
    }

    public ValueTask<AdminAuditRestoreResultDto> RestoreAsync(
        string actor,
        string? clientIp,
        AdminAuditRestoreApplyRequestDto request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(new AdminAuditRestoreResultDto
        {
            RestoredAtUtc = DateTimeOffset.UtcNow,
            BackupDirectory = request?.BackupDirectory ?? string.Empty,
            Summary = "GM 单一后台模式已停用结果区，没有执行记录恢复。"
        });
    }
}
