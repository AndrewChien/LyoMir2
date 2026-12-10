using AdminContracts;

namespace AdminCore;

public interface IAdminGuildSocialService
{
    ValueTask<AdminGuildSocialOverviewDto> GetOverviewAsync(
        string? keyword,
        int? take,
        CancellationToken cancellationToken = default);

    ValueTask<AdminGuildDetailDto> GetGuildAsync(
        string guildName,
        CancellationToken cancellationToken = default);

    ValueTask<AdminGuildOperationResultDto> UpdateAllianceAsync(
        string actor,
        string? clientIp,
        string guildName,
        AdminGuildAllianceUpdateRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminGuildOperationResultDto> UpdateWarAsync(
        string actor,
        string? clientIp,
        string guildName,
        AdminGuildWarUpdateRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminGuildOperationResultDto> UpdateMemberRankAsync(
        string actor,
        string? clientIp,
        string guildName,
        AdminGuildMemberRankUpdateRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminGuildOperationResultDto> UpdateMemberAsync(
        string actor,
        string? clientIp,
        string guildName,
        AdminGuildMemberUpdateRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminGuildOperationResultDto> UpdateRankAsync(
        string actor,
        string? clientIp,
        string guildName,
        AdminGuildRankUpdateRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminGuildOperationResultDto> CreateGuildAsync(
        string actor,
        string? clientIp,
        AdminGuildCreateRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminGuildOperationResultDto> DisbandGuildAsync(
        string actor,
        string? clientIp,
        string guildName,
        AdminGuildDisbandRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminGuildOperationResultDto> UpdateNoticeAsync(
        string actor,
        string? clientIp,
        string guildName,
        AdminGuildNoticeUpdateRequestDto request,
        CancellationToken cancellationToken = default);

    ValueTask<AdminGuildOperationResultDto> UpdateConfigAsync(
        string actor,
        string? clientIp,
        string guildName,
        AdminGuildConfigUpdateRequestDto request,
        CancellationToken cancellationToken = default);
}
