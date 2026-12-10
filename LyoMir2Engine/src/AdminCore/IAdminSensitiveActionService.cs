using AdminContracts;

namespace AdminCore;

public interface IAdminSensitiveActionService
{
    ValueTask<AdminSensitiveActionChallengeDto> CreateChallengeAsync(string actor, AdminSensitiveActionRequestDto request, CancellationToken cancellationToken = default);

    ValueTask<bool> ValidateChallengeAsync(string actor, string challengeId, string actionName, string target, CancellationToken cancellationToken = default);
}
