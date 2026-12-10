using AdminContracts;

namespace AdminCore;

public interface IAdminHeroManagementService
{
    ValueTask<AdminHeroSearchResultDto> SearchHeroesAsync(
        string? keyword,
        string? status,
        int? take,
        CancellationToken cancellationToken = default);

    ValueTask<AdminHeroDetailDto> GetHeroAsync(
        long heroId,
        CancellationToken cancellationToken = default);

    ValueTask<AdminHeroRecoveryPackagePageDto> GetRecoveryPackagesAsync(
        long heroId,
        int? take,
        CancellationToken cancellationToken = default);

    ValueTask<AdminHeroRecoveryPreviewDto> PreviewRecoveryPackageAsync(
        long heroId,
        AdminHeroRecoveryPreviewRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminHeroOperationResultDto> RestoreRecoveryPackageAsync(
        string actor,
        string? clientIp,
        long heroId,
        AdminHeroRecoveryApplyRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminHeroOperationResultDto> ChangeStatusAsync(
        string actor,
        string? clientIp,
        long heroId,
        AdminHeroStatusChangeRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminHeroOperationResultDto> RecallAsync(
        string actor,
        string? clientIp,
        long heroId,
        AdminHeroRecallRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminHeroOperationResultDto> DeleteAsync(
        string actor,
        string? clientIp,
        long heroId,
        AdminHeroDeleteRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminHeroOperationResultDto> UpdateSkillAsync(
        string actor,
        string? clientIp,
        long heroId,
        AdminHeroSkillUpdateRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminHeroOperationResultDto> AddSkillAsync(
        string actor,
        string? clientIp,
        long heroId,
        AdminHeroSkillAddRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminHeroOperationResultDto> DeleteSkillAsync(
        string actor,
        string? clientIp,
        long heroId,
        AdminHeroSkillDeleteRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminHeroOperationResultDto> ReplaceSkillAsync(
        string actor,
        string? clientIp,
        long heroId,
        AdminHeroSkillReplaceRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminHeroOperationResultDto> DeleteItemAsync(
        string actor,
        string? clientIp,
        long heroId,
        AdminHeroItemDeleteRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminHeroOperationResultDto> AddItemAsync(
        string actor,
        string? clientIp,
        long heroId,
        AdminHeroItemAddRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminHeroOperationResultDto> UpdateItemAsync(
        string actor,
        string? clientIp,
        long heroId,
        AdminHeroItemUpdateRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminHeroOperationResultDto> MoveItemAsync(
        string actor,
        string? clientIp,
        long heroId,
        AdminHeroItemMoveRequestDto request,
        CancellationToken cancellationToken = default);
}
