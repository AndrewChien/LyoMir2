using AdminContracts;

namespace AdminCore;

public interface IAdminLocalApiTokenService
{
    ValueTask<AdminLocalApiTokenDto> IssueAsync(string actor, IReadOnlyList<string> scopes, CancellationToken cancellationToken = default);

    ValueTask<bool> ValidateAsync(string accessToken, string requiredScope, CancellationToken cancellationToken = default);
}
