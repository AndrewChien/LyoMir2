using AdminContracts;

namespace AdminCore;

public interface IAdminRobotOperationRetryQueueService
{
    ValueTask<AdminRobotOperationRetryQueueDto> GetQueueAsync(CancellationToken cancellationToken = default);

    ValueTask<AdminRobotOperationRetryControlDto> GetControlAsync(CancellationToken cancellationToken = default);

    ValueTask<AdminRobotOperationRetryJobDto> EnqueueAsync(
        string actor,
        string? clientIp,
        AdminRobotOperationRetryEnqueueRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<IReadOnlyList<AdminRobotOperationRetryJobDto>> GetDueJobsAsync(
        int take,
        CancellationToken cancellationToken = default);

    ValueTask<AdminRobotOperationRetryJobDto> MarkRunningAsync(
        string actor,
        string jobId,
        CancellationToken cancellationToken = default);

    ValueTask<AdminRobotOperationRetryJobDto> CompleteAsync(
        string actor,
        string jobId,
        string resultName,
        string message,
        CancellationToken cancellationToken = default);

    ValueTask<AdminRobotOperationRetryJobDto> ScheduleRetryAsync(
        string actor,
        string jobId,
        string resultName,
        string message,
        DateTimeOffset nextDueAtUtc,
        CancellationToken cancellationToken = default);

    ValueTask<AdminRobotOperationRetryJobDto> FailAsync(
        string actor,
        string jobId,
        string resultName,
        string message,
        CancellationToken cancellationToken = default);

    ValueTask<AdminRobotOperationRetryJobDto> CancelAsync(
        string actor,
        string? clientIp,
        string jobId,
        string reason,
        CancellationToken cancellationToken = default);

    ValueTask<IReadOnlyList<AdminRobotOperationRetryJobDto>> RecoverRunningJobsAsync(
        string actor,
        DateTimeOffset nextDueAtUtc,
        CancellationToken cancellationToken = default);

    ValueTask<AdminRobotOperationRetryControlDto> SetControlAsync(
        string actor,
        string? clientIp,
        AdminRobotOperationRetryControlRequestDto request,
        CancellationToken cancellationToken = default);
}
