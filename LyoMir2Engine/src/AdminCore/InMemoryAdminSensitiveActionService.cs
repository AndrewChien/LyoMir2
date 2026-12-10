using AdminContracts;

namespace AdminCore;

public sealed class InMemoryAdminSensitiveActionService : IAdminSensitiveActionService
{
    public ValueTask<AdminSensitiveActionChallengeDto> CreateChallengeAsync(string actor, AdminSensitiveActionRequestDto request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return ValueTask.FromResult(new AdminSensitiveActionChallengeDto
        {
            ChallengeId = "auto-" + Guid.NewGuid().ToString("N"),
            ActionName = (request.ActionName ?? string.Empty).Trim(),
            Target = (request.Target ?? string.Empty).Trim(),
            Summary = string.IsNullOrWhiteSpace(request.Summary)
                ? "GM 单一后台模式已自动放行该操作。"
                : request.Summary.Trim(),
            Detail = string.IsNullOrWhiteSpace(request.Detail) ? null : request.Detail.Trim(),
            ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(10)
        });
    }

    public ValueTask<bool> ValidateChallengeAsync(string actor, string challengeId, string actionName, string target, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(true);
    }
}
