using AdminContracts;

namespace AdminCore;

public interface IAdminLocalUserStore
{
    ValueTask<bool> HasUsersAsync(CancellationToken cancellationToken = default);

    ValueTask<AdminAuthenticatedUserDto?> AuthenticateAsync(string userName, string password, CancellationToken cancellationToken = default);

    ValueTask<AdminUserDto> CreateInitialAdminAsync(string userName, string password, CancellationToken cancellationToken = default);

    ValueTask<bool> ChangePasswordAsync(string userName, string currentPassword, string newPassword, CancellationToken cancellationToken = default);

    ValueTask<AdminSecurityOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default);

    ValueTask<AdminUserDto> AuthorizeGameAccountAdminAsync(string loginId, IReadOnlyList<string> roles, CancellationToken cancellationToken = default);

    ValueTask<AdminUserDto> SetGameAccountAdminStatusAsync(string loginId, bool isDisabled, CancellationToken cancellationToken = default);
}
