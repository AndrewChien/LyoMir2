using AdminContracts;

namespace AdminCore;

public interface IAdminCharacterManagementService
{
    ValueTask<AdminCharacterSearchResultDto> SearchCharactersAsync(
        string? keyword,
        string? status,
        int? take,
        CancellationToken cancellationToken = default);

    ValueTask<AdminCharacterLeaderboardDto> GetLeaderboardsAsync(
        string? board,
        string? keyword,
        int? take,
        CancellationToken cancellationToken = default);

    ValueTask<AdminCharacterDetailDto> GetCharacterAsync(
        long characterId,
        CancellationToken cancellationToken = default);

    ValueTask<AdminCharacterRecoveryPackagePageDto> GetRecoveryPackagesAsync(
        long characterId,
        int? take,
        CancellationToken cancellationToken = default);

    ValueTask<AdminCharacterRecoveryPreviewDto> PreviewRecoveryPackageAsync(
        long characterId,
        AdminCharacterRecoveryPreviewRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminCharacterOperationResultDto> RestoreRecoveryPackageAsync(
        string actor,
        string? clientIp,
        long characterId,
        AdminCharacterRecoveryApplyRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminCharacterOperationResultDto> UpdateBasicAsync(
        string actor,
        string? clientIp,
        long characterId,
        AdminCharacterBasicUpdateRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminCharacterOperationResultDto> UpdateAbilityAsync(
        string actor,
        string? clientIp,
        long characterId,
        AdminCharacterAbilityUpdateRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminCharacterOperationResultDto> UpdateExtendedAsync(
        string actor,
        string? clientIp,
        long characterId,
        AdminCharacterExtendedUpdateRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminCharacterOperationResultDto> ResetStoragePasswordAsync(
        string actor,
        string? clientIp,
        long characterId,
        AdminCharacterStoragePasswordResetRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminCharacterOperationResultDto> UpdatePositionAsync(
        string actor,
        string? clientIp,
        long characterId,
        AdminCharacterPositionUpdateRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminCharacterOperationResultDto> UpdateCurrencyAsync(
        string actor,
        string? clientIp,
        long characterId,
        AdminCharacterCurrencyUpdateRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminCharacterOperationResultDto> UpdateItemAsync(
        string actor,
        string? clientIp,
        long characterId,
        AdminCharacterItemUpdateRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminCharacterOperationResultDto> DeleteItemAsync(
        string actor,
        string? clientIp,
        long characterId,
        AdminCharacterItemDeleteRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminCharacterOperationResultDto> AddItemAsync(
        string actor,
        string? clientIp,
        long characterId,
        AdminCharacterItemAddRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminCharacterOperationResultDto> MoveItemAsync(
        string actor,
        string? clientIp,
        long characterId,
        AdminCharacterItemMoveRequestDto request,
        CancellationToken cancellationToken = default);
}
