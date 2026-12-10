using AdminContracts;

namespace AdminCore;

public interface IAdminEnvirManagementService
{
    ValueTask<AdminEnvirOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default);

    ValueTask<AdminEnvirMapConfigurationDto> GetMapConfigurationAsync(CancellationToken cancellationToken = default);

    ValueTask<AdminEnvirStartPointConfigurationDto> GetStartPointConfigurationAsync(CancellationToken cancellationToken = default);

    ValueTask<AdminEnvirMiniMapConfigurationDto> GetMiniMapConfigurationAsync(CancellationToken cancellationToken = default);

    ValueTask<AdminEnvirGuardConfigurationDto> GetGuardConfigurationAsync(CancellationToken cancellationToken = default);

    ValueTask<AdminEnvirNoClearMonsterConfigurationDto> GetNoClearMonsterConfigurationAsync(CancellationToken cancellationToken = default);

    ValueTask<AdminEnvirHintItemListConfigurationDto> GetHintItemListConfigurationAsync(CancellationToken cancellationToken = default);

    ValueTask<AdminEnvirMapEventConfigurationDto> GetMapEventConfigurationAsync(CancellationToken cancellationToken = default);

    ValueTask<AdminEnvirGuildRankNameFilterConfigurationDto> GetGuildRankNameFilterConfigurationAsync(CancellationToken cancellationToken = default);

    ValueTask<AdminEnvirMonsterAbilityConfigurationDto> GetMonsterAbilityConfigurationAsync(CancellationToken cancellationToken = default);

    ValueTask<AdminEnvirNpcConfigurationDto> GetNpcConfigurationAsync(CancellationToken cancellationToken = default);

    ValueTask<AdminEnvirMonsterConfigurationDto> GetMonsterConfigurationAsync(CancellationToken cancellationToken = default);

    ValueTask<AdminEnvirDropConfigurationDto> GetDropConfigurationAsync(CancellationToken cancellationToken = default);

    ValueTask<AdminEnvirActivityConfigurationDto> GetActivityConfigurationAsync(CancellationToken cancellationToken = default);

    ValueTask<AdminEnvirFilePreviewDto> ReadPreviewAsync(string relativePath, CancellationToken cancellationToken = default);

    ValueTask<AdminEnvirTextDocumentDto> ReadDocumentAsync(string relativePath, CancellationToken cancellationToken = default);

    ValueTask<AdminEnvirSavePreviewDto> PreviewSaveAsync(AdminEnvirSavePreviewRequestDto request, CancellationToken cancellationToken = default);

    ValueTask<AdminEnvirSaveResultDto> SaveAsync(
        string actor,
        string? clientIp,
        AdminEnvirSaveRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminEnvirScriptDebugResultDto> DebugScriptAsync(
        string actor,
        string? clientIp,
        AdminEnvirScriptDebugRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminEnvirResourceOperationResultDto> RenameResourceAsync(
        string actor,
        string? clientIp,
        AdminEnvirRenameRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminEnvirResourceOperationResultDto> DeleteResourceAsync(
        string actor,
        string? clientIp,
        AdminEnvirDeleteRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminEnvirImportPreviewDto> PreviewImportAsync(
        AdminEnvirImportPreviewRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminEnvirImportResultDto> ImportAsync(
        string actor,
        string? clientIp,
        AdminEnvirImportApplyRequestDto request,
        CancellationToken cancellationToken = default);
}
