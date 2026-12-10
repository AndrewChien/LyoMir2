using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AdminContracts;
using AdminCore;
using Microsoft.Extensions.Options;

namespace AdminWeb;

public sealed class GameServerRuntimeProxyService
{
    private static readonly JsonSerializerOptions SnapshotJsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = false
    };

    private readonly IHttpClientFactory httpClientFactory;
    private readonly IAdminAuditSink auditSink;
    private readonly IAdminRuntimeSnapshotService snapshotService;
    private readonly AdminGameServerRuntimeProxyOptions options;

    public GameServerRuntimeProxyService(
        IHttpClientFactory httpClientFactory,
        IAdminAuditSink auditSink,
        IAdminRuntimeSnapshotService snapshotService,
        IOptions<AdminGameServerRuntimeProxyOptions> options)
    {
        this.httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
        this.auditSink = auditSink ?? throw new ArgumentNullException(nameof(auditSink));
        this.snapshotService = snapshotService ?? throw new ArgumentNullException(nameof(snapshotService));
        this.options = options?.Value ?? throw new ArgumentNullException(nameof(options));
    }

    public Task<GameServerAdminDynamicVarListDto> GetGlobalVariablesAsync(string? name, int take, CancellationToken cancellationToken)
    {
        var url = "/runtime/dynamic-vars?take=" + Math.Clamp(take, 1, 500);
        if (!string.IsNullOrWhiteSpace(name))
        {
            url += "&name=" + Uri.EscapeDataString(name);
        }

        return GetAsync<GameServerAdminDynamicVarListDto>(url, cancellationToken);
    }

    public Task<GameServerAdminDynamicVarListDto> GetMapVariablesAsync(string mapName, string? name, int take, CancellationToken cancellationToken)
    {
        var url = "/runtime/map-vars/" + Uri.EscapeDataString(mapName) + "?take=" + Math.Clamp(take, 1, 500);
        if (!string.IsNullOrWhiteSpace(name))
        {
            url += "&name=" + Uri.EscapeDataString(name);
        }

        return GetAsync<GameServerAdminDynamicVarListDto>(url, cancellationToken);
    }

    public Task<GameServerAdminDynamicVarListDto> GetPlayerVariablesAsync(string characterName, string? name, int take, CancellationToken cancellationToken)
    {
        var url = "/runtime/player-vars/" + Uri.EscapeDataString(characterName) + "?take=" + Math.Clamp(take, 1, 500);
        if (!string.IsNullOrWhiteSpace(name))
        {
            url += "&name=" + Uri.EscapeDataString(name);
        }

        return GetAsync<GameServerAdminDynamicVarListDto>(url, cancellationToken);
    }

    public Task<GameServerAdminGlobalValueListDto> GetGlobalValuesAsync(string group, int take, int? index, CancellationToken cancellationToken)
    {
        var url = "/runtime/global-values/" + Uri.EscapeDataString(group) + "?take=" + Math.Clamp(take, 1, 500);
        if (index.HasValue)
        {
            url += "&index=" + index.Value;
        }

        return GetAsync<GameServerAdminGlobalValueListDto>(url, cancellationToken);
    }

    public Task<GameServerAdminRuntimeSummaryDto> GetRuntimeSummaryAsync(CancellationToken cancellationToken)
    {
        return GetAsync<GameServerAdminRuntimeSummaryDto>("/runtime/summary", cancellationToken);
    }

    public Task<GameServerAdminMetricsSnapshotDto> GetMetricsSnapshotAsync(CancellationToken cancellationToken)
    {
        return GetAsync<GameServerAdminMetricsSnapshotDto>("/metrics/snapshot", cancellationToken);
    }

    public Task<GameServerOverloadAuditSnapshotDto> GetOverloadAuditAsync(int take, CancellationToken cancellationToken)
    {
        return GetAsync<GameServerOverloadAuditSnapshotDto>(
            "/overload/audit?take=" + Math.Clamp(take, 1, 500),
            cancellationToken);
    }

    public Task<GameServerAdminRobotHostOverviewDto> GetRobotHostOverviewAsync(CancellationToken cancellationToken)
    {
        return GetAsync<GameServerAdminRobotHostOverviewDto>("/runtime/robots/host-overview", cancellationToken);
    }

    public Task<GameServerAdminScriptStatusDto> GetScriptStatusAsync(int maxDiagnostics, CancellationToken cancellationToken)
    {
        return GetAsync<GameServerAdminScriptStatusDto>("/scripts/status?maxDiagnostics=" + Math.Clamp(maxDiagnostics, 1, 200), cancellationToken);
    }

    public async Task<GameServerAdminScriptReloadResultDto> ReloadScriptsAsync(
        string actor,
        string? clientIp,
        CancellationToken cancellationToken)
    {
        var before = await GetScriptStatusAsync(120, cancellationToken);
        var snapshot = await CreateRuntimeSnapshotAsync(actor, clientIp, "ScriptHotReload", "CSharpScripts", "Reload", before, cancellationToken);
        var result = await SendAsync<GameServerAdminScriptReloadResultDto>(HttpMethod.Post, "/scripts/reload", new { }, cancellationToken);
        var after = await GetScriptStatusAsync(120, cancellationToken);
        await AppendAuditAsync(actor, clientIp, "ReloadGameServerScripts", "GameSvr:CSharpScripts", null, result, before, after, snapshot, cancellationToken);
        return result;
    }

    public Task<GameServerAdminPlayerListDto> GetPlayersAsync(int take, string? name, CancellationToken cancellationToken, string? sort = null)
    {
        var url = "/runtime/players?take=" + Math.Clamp(take, 1, 500);
        if (!string.IsNullOrWhiteSpace(name))
        {
            url += "&name=" + Uri.EscapeDataString(name);
        }

        if (!string.IsNullOrWhiteSpace(sort))
        {
            url += "&sort=" + Uri.EscapeDataString(sort);
        }

        return GetAsync<GameServerAdminPlayerListDto>(url, cancellationToken);
    }

    public Task<GameServerAdminModerationStateDto> GetModerationStateAsync(CancellationToken cancellationToken)
    {
        return GetAsync<GameServerAdminModerationStateDto>("/runtime/moderation", cancellationToken);
    }

    public Task<GameServerAdminMailParcelListDto> GetMailParcelsAsync(string? keyword, int take, CancellationToken cancellationToken)
    {
        var url = "/runtime/mail-parcels?take=" + Math.Clamp(take, 1, 500);
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            url += "&keyword=" + Uri.EscapeDataString(keyword);
        }

        return GetAsync<GameServerAdminMailParcelListDto>(url, cancellationToken);
    }

    public Task<GameServerAdminShopCatalogDto> GetShopCatalogAsync(string? keyword, int? classId, bool giftOnly, int take, CancellationToken cancellationToken)
    {
        var query = new List<string>
        {
            "take=" + Math.Clamp(take, 1, 500)
        };
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            query.Add("keyword=" + Uri.EscapeDataString(keyword));
        }

        if (classId.HasValue && classId.Value >= 0)
        {
            query.Add("classId=" + classId.Value);
        }

        if (giftOnly)
        {
            query.Add("giftOnly=true");
        }

        return GetAsync<GameServerAdminShopCatalogDto>("/runtime/shop-catalog?" + string.Join("&", query), cancellationToken);
    }

    public Task<GameServerAdminRobotListDto> GetRobotsAsync(string? name, CancellationToken cancellationToken)
    {
        var url = "/runtime/robots";
        if (!string.IsNullOrWhiteSpace(name))
        {
            url += "?name=" + Uri.EscapeDataString(name);
        }

        return GetAsync<GameServerAdminRobotListDto>(url, cancellationToken);
    }

    public Task<GameServerAdminRobotDetailDto> GetRobotDetailAsync(string characterName, CancellationToken cancellationToken)
    {
        return GetAsync<GameServerAdminRobotDetailDto>("/runtime/robots/" + Uri.EscapeDataString(characterName) + "/detail", cancellationToken);
    }

    public Task<GameServerAdminRobotInventoryMutationResultDto> AddRobotInventoryItemAsync(
        string actor,
        string? clientIp,
        GameServerAdminRobotInventoryAddRequestDto request,
        CancellationToken cancellationToken)
    {
        return MutateRobotInventoryAsync(
            actor,
            clientIp,
            request.CharacterName,
            "AddItem",
            "AddGameServerRobotInventoryItem",
            "新增假人背包物品",
            HttpMethod.Post,
            "/runtime/robots/inventory/items",
            request,
            cancellationToken);
    }

    public Task<GameServerAdminRobotInventoryMutationResultDto> UpdateRobotInventoryItemAsync(
        string actor,
        string? clientIp,
        GameServerAdminRobotInventoryUpdateRequestDto request,
        CancellationToken cancellationToken)
    {
        return MutateRobotInventoryAsync(
            actor,
            clientIp,
            request.CharacterName,
            "UpdateItem:" + request.MakeIndex,
            "UpdateGameServerRobotInventoryItem",
            "保存假人物品属性",
            HttpMethod.Put,
            "/runtime/robots/inventory/items",
            request,
            cancellationToken);
    }

    public Task<GameServerAdminRobotInventoryMutationResultDto> DeleteRobotInventoryItemAsync(
        string actor,
        string? clientIp,
        GameServerAdminRobotInventoryDeleteRequestDto request,
        CancellationToken cancellationToken)
    {
        return MutateRobotInventoryAsync(
            actor,
            clientIp,
            request.CharacterName,
            "DeleteItem:" + request.MakeIndex,
            "DeleteGameServerRobotInventoryItem",
            "删除假人背包物品",
            HttpMethod.Post,
            "/runtime/robots/inventory/items/delete",
            request,
            cancellationToken);
    }

    public Task<GameServerAdminRobotInventoryMutationResultDto> EquipRobotInventoryItemAsync(
        string actor,
        string? clientIp,
        GameServerAdminRobotInventoryEquipRequestDto request,
        CancellationToken cancellationToken)
    {
        return MutateRobotInventoryAsync(
            actor,
            clientIp,
            request.CharacterName,
            "EquipItem:" + request.MakeIndex,
            "EquipGameServerRobotInventoryItem",
            "穿戴假人背包物品",
            HttpMethod.Post,
            "/runtime/robots/inventory/items/equip",
            request,
            cancellationToken);
    }

    public Task<GameServerAdminRobotInventoryMutationResultDto> UnequipRobotInventoryItemAsync(
        string actor,
        string? clientIp,
        GameServerAdminRobotInventoryUnequipRequestDto request,
        CancellationToken cancellationToken)
    {
        return MutateRobotInventoryAsync(
            actor,
            clientIp,
            request.CharacterName,
            "UnequipItem:" + request.MakeIndex,
            "UnequipGameServerRobotInventoryItem",
            "卸下假人装备",
            HttpMethod.Post,
            "/runtime/robots/inventory/items/unequip",
            request,
            cancellationToken);
    }

    public Task<GameServerAdminRobotEventListDto> GetRobotEventsAsync(int take, long? afterSequence, string? characterName, string? typeName, CancellationToken cancellationToken)
    {
        var query = new List<string>
        {
            "take=" + Math.Clamp(take, 1, 1000)
        };
        if (afterSequence.HasValue)
        {
            query.Add("afterSequence=" + afterSequence.Value);
        }

        if (!string.IsNullOrWhiteSpace(characterName))
        {
            query.Add("characterName=" + Uri.EscapeDataString(characterName));
        }

        if (!string.IsNullOrWhiteSpace(typeName))
        {
            query.Add("type=" + Uri.EscapeDataString(typeName));
        }

        return GetAsync<GameServerAdminRobotEventListDto>("/runtime/robots/events?" + string.Join("&", query), cancellationToken);
    }

    private async Task<GameServerAdminRobotInventoryMutationResultDto> MutateRobotInventoryAsync(
        string actor,
        string? clientIp,
        string characterName,
        string snapshotTarget,
        string auditAction,
        string snapshotAction,
        HttpMethod method,
        string relativeUrl,
        object request,
        CancellationToken cancellationToken)
    {
        var normalizedCharacterName = (characterName ?? string.Empty).Trim();
        var before = await GetRobotDetailAsync(normalizedCharacterName, cancellationToken);
        var snapshot = await CreateRuntimeSnapshotAsync(actor, clientIp, "RobotInventory", normalizedCharacterName + ":" + snapshotTarget, snapshotAction, before, cancellationToken);
        var result = await SendAsync<GameServerAdminRobotInventoryMutationResultDto>(method, relativeUrl, request, cancellationToken);
        var after = await GetRobotDetailAsync(normalizedCharacterName, cancellationToken);
        await AppendAuditAsync(
            actor,
            clientIp,
            auditAction,
            "GameSvr:Robots:Inventory:" + normalizedCharacterName,
            request,
            result,
            before,
            after,
            snapshot,
            cancellationToken);
        return result;
    }

    public Task<GameServerAdminRobotTaskListDto> GetRobotTasksAsync(int take, string? status, string? action, CancellationToken cancellationToken)
    {
        var query = new List<string>
        {
            "take=" + Math.Clamp(take, 1, 500)
        };
        if (!string.IsNullOrWhiteSpace(status))
        {
            query.Add("status=" + Uri.EscapeDataString(status));
        }

        if (!string.IsNullOrWhiteSpace(action))
        {
            query.Add("action=" + Uri.EscapeDataString(action));
        }

        return GetAsync<GameServerAdminRobotTaskListDto>("/runtime/robots/tasks?" + string.Join("&", query), cancellationToken);
    }

    public async Task<GameServerAdminRobotTaskCancelResultDto> CancelRobotTaskAsync(
        string actor,
        string? clientIp,
        GameServerAdminRobotTaskCancelRequestDto request,
        CancellationToken cancellationToken)
    {
        var normalizedRequest = request with
        {
            TaskId = (request.TaskId ?? string.Empty).Trim(),
            RequestedBy = string.IsNullOrWhiteSpace(request.RequestedBy) ? actor : request.RequestedBy.Trim(),
            Reason = string.IsNullOrWhiteSpace(request.Reason) ? "运营请求取消运行中的假人控制任务。" : request.Reason.Trim()
        };
        var before = await GetRobotTasksAsync(120, null, null, cancellationToken);
        var snapshot = await CreateRuntimeSnapshotAsync(actor, clientIp, "RobotControlTask", "TaskCancel:" + normalizedRequest.TaskId, "Cancel", before, cancellationToken);
        var result = await SendAsync<GameServerAdminRobotTaskCancelResultDto>(
            HttpMethod.Post,
            "/runtime/robots/tasks/" + Uri.EscapeDataString(normalizedRequest.TaskId) + "/cancel",
            normalizedRequest,
            cancellationToken);
        var after = await GetRobotTasksAsync(120, null, null, cancellationToken);
        await AppendAuditAsync(
            actor,
            clientIp,
            "CancelGameServerRobotTask",
            "GameSvr:Robots:TaskCancel:" + normalizedRequest.TaskId,
            normalizedRequest,
            result,
            before,
            after,
            snapshot,
            cancellationToken);
        return result;
    }

    public async Task<GameServerAdminRobotTaskRollbackResultDto> RollbackRobotTaskAsync(
        string actor,
        string? clientIp,
        GameServerAdminRobotTaskRollbackRequestDto request,
        CancellationToken cancellationToken)
    {
        var normalizedRequest = request with
        {
            TaskId = (request.TaskId ?? string.Empty).Trim(),
            RequestedBy = string.IsNullOrWhiteSpace(request.RequestedBy) ? actor : request.RequestedBy.Trim(),
            Reason = string.IsNullOrWhiteSpace(request.Reason) ? "运营请求执行业务回滚。" : request.Reason.Trim()
        };
        var before = await GetRobotTasksAsync(120, null, null, cancellationToken);
        var snapshot = await CreateRuntimeSnapshotAsync(actor, clientIp, "RobotControlTask", "TaskRollback:" + normalizedRequest.TaskId, "Rollback", before, cancellationToken);
        var result = await SendAsync<GameServerAdminRobotTaskRollbackResultDto>(
            HttpMethod.Post,
            "/runtime/robots/tasks/" + Uri.EscapeDataString(normalizedRequest.TaskId) + "/rollback",
            normalizedRequest,
            cancellationToken);
        var after = await GetRobotTasksAsync(120, null, null, cancellationToken);
        await AppendAuditAsync(
            actor,
            clientIp,
            "RollbackGameServerRobotTask",
            "GameSvr:Robots:TaskRollback:" + normalizedRequest.TaskId,
            normalizedRequest,
            result,
            before,
            after,
            snapshot,
            cancellationToken);
        return result;
    }

    public Task<GameServerAdminMapListDto> GetMapsAsync(string? name, CancellationToken cancellationToken)
    {
        var url = "/runtime/maps";
        if (!string.IsNullOrWhiteSpace(name))
        {
            url += "?name=" + Uri.EscapeDataString(name);
        }

        return GetAsync<GameServerAdminMapListDto>(url, cancellationToken);
    }

    public Task<GameServerAdminNpcListDto> GetNpcsAsync(string? name, CancellationToken cancellationToken)
    {
        var url = "/runtime/npcs";
        if (!string.IsNullOrWhiteSpace(name))
        {
            url += "?name=" + Uri.EscapeDataString(name);
        }

        return GetAsync<GameServerAdminNpcListDto>(url, cancellationToken);
    }

    public Task<GameServerAdminMonsterListDto> GetMonstersAsync(string? name, string? map, CancellationToken cancellationToken)
    {
        var query = new List<string>();
        if (!string.IsNullOrWhiteSpace(name))
        {
            query.Add("name=" + Uri.EscapeDataString(name));
        }

        if (!string.IsNullOrWhiteSpace(map))
        {
            query.Add("map=" + Uri.EscapeDataString(map));
        }

        var url = "/runtime/monsters";
        if (query.Count > 0)
        {
            url += "?" + string.Join("&", query);
        }

        return GetAsync<GameServerAdminMonsterListDto>(url, cancellationToken);
    }

    public async Task<GameServerAdminCommandResultDto> ExecuteCommandAsync(
        string actor,
        string? clientIp,
        GameServerAdminCommandRequestDto request,
        CancellationToken cancellationToken)
    {
        GameServerAdminRuntimeSummaryDto? before = null;
        AdminRuntimeSnapshotRecordDto? snapshot = null;
        var normalizedRequest = request with
        {
            CommandLine = NormalizeCommandLine(request.CommandLine)
        };

        try
        {
            before = await GetRuntimeSummaryAsync(cancellationToken);
            snapshot = await CreateRuntimeSnapshotAsync(
                actor,
                clientIp,
                "GmCommand",
                normalizedRequest.CommandLine,
                "Execute",
                before,
                cancellationToken);
            var result = await SendAsync<GameServerAdminCommandResultDto>(
                HttpMethod.Post,
                "/commands/execute",
                normalizedRequest,
                cancellationToken);
            GameServerAdminRuntimeSummaryDto? after = null;
            try
            {
                after = await GetRuntimeSummaryAsync(cancellationToken);
            }
            catch
            {
            }

            await AppendCommandAuditAsync(actor, clientIp, normalizedRequest, result, before, after, snapshot, null, cancellationToken);
            return result;
        }
        catch (Exception ex) when (ex is GameServerRuntimeProxyException or HttpRequestException or InvalidOperationException)
        {
            await AppendCommandAuditAsync(actor, clientIp, normalizedRequest, null, before, null, snapshot, ex, cancellationToken);
            throw;
        }
    }

    public async Task<GameServerAdminRobotKickResultDto> KickRobotsAsync(
        string actor,
        string? clientIp,
        GameServerAdminRobotKickRequestDto request,
        CancellationToken cancellationToken)
    {
        var before = await GetRobotsAsync(null, cancellationToken);
        var snapshot = await CreateRuntimeSnapshotAsync(actor, clientIp, "RobotControl", "Kick:" + request.Target, "Kick", before, cancellationToken);
        var result = await SendAsync<GameServerAdminRobotKickResultDto>(HttpMethod.Post, "/runtime/robots/kick", request, cancellationToken);
        var after = await GetRobotsAsync(null, cancellationToken);
        await AppendAuditAsync(actor, clientIp, "ControlGameServerRobotsKick", "GameSvr:Robots:" + request.Target, request, result, before, after, snapshot, cancellationToken);
        return result;
    }

    public async Task<GameServerAdminRobotStartResultDto> StartRobotsAsync(
        string actor,
        string? clientIp,
        GameServerAdminRobotStartRequestDto request,
        CancellationToken cancellationToken)
    {
        var before = await GetRobotsAsync(null, cancellationToken);
        var snapshot = await CreateRuntimeSnapshotAsync(actor, clientIp, "RobotControl", "Start:" + request.Count, "Start", before, cancellationToken);
        var result = await SendAsync<GameServerAdminRobotStartResultDto>(HttpMethod.Post, "/runtime/robots/start", request, cancellationToken);
        var after = await GetRobotsAsync(null, cancellationToken);
        await AppendAuditAsync(actor, clientIp, "ControlGameServerRobotsStart", "GameSvr:Robots:Start:" + request.Count, request, result, before, after, snapshot, cancellationToken);
        return result;
    }

    public async Task<GameServerAdminRobotConfigReloadResultDto> ReloadRobotConfigsAsync(
        string actor,
        string? clientIp,
        GameServerAdminRobotConfigReloadRequestDto request,
        CancellationToken cancellationToken)
    {
        var before = await GetRobotsAsync(null, cancellationToken);
        var snapshot = await CreateRuntimeSnapshotAsync(actor, clientIp, "RobotControl", "ReloadConfig:" + request.Target, "ReloadConfig", before, cancellationToken);
        var result = await SendAsync<GameServerAdminRobotConfigReloadResultDto>(HttpMethod.Post, "/runtime/robots/reload-configs", request, cancellationToken);
        var after = await GetRobotsAsync(null, cancellationToken);
        await AppendAuditAsync(actor, clientIp, "ControlGameServerRobotsReloadConfig", "GameSvr:Robots:ReloadConfig:" + request.Target, request, result, before, after, snapshot, cancellationToken);
        return result;
    }

    public async Task<GameServerAdminRobotStateSnapshotResultDto> SaveRobotStateSnapshotAsync(
        string actor,
        string? clientIp,
        CancellationToken cancellationToken)
    {
        var before = await GetRobotsAsync(null, cancellationToken);
        var snapshot = await CreateRuntimeSnapshotAsync(actor, clientIp, "RobotControl", "StateSnapshot", "SaveStateSnapshot", before, cancellationToken);
        var result = await SendAsync<GameServerAdminRobotStateSnapshotResultDto>(HttpMethod.Post, "/runtime/robots/state-snapshot", new { }, cancellationToken);
        var after = await GetRobotsAsync(null, cancellationToken);
        await AppendAuditAsync(actor, clientIp, "ControlGameServerRobotsSaveStateSnapshot", "GameSvr:Robots:StateSnapshot", null, result, before, after, snapshot, cancellationToken);
        return result;
    }

    public async Task<GameServerAdminRobotStateRestoreResultDto> RestoreRobotStateSnapshotAsync(
        string actor,
        string? clientIp,
        GameServerAdminRobotStateRestoreRequestDto request,
        CancellationToken cancellationToken)
    {
        var before = await GetRobotsAsync(null, cancellationToken);
        var snapshot = await CreateRuntimeSnapshotAsync(actor, clientIp, "RobotControl", "StateRestore", "RestoreStateSnapshot", before, cancellationToken);
        var result = await SendAsync<GameServerAdminRobotStateRestoreResultDto>(HttpMethod.Post, "/runtime/robots/state-restore", request, cancellationToken);
        var after = await GetRobotsAsync(null, cancellationToken);
        await AppendAuditAsync(actor, clientIp, "ControlGameServerRobotsRestoreStateSnapshot", "GameSvr:Robots:StateRestore", request, result, before, after, snapshot, cancellationToken);
        return result;
    }

    public async Task<GameServerAdminAnnouncementResultDto> SendAnnouncementAsync(
        string actor,
        string? clientIp,
        GameServerAdminAnnouncementRequestDto request,
        CancellationToken cancellationToken)
    {
        GameServerAdminRuntimeSummaryDto? before = null;
        AdminRuntimeSnapshotRecordDto? snapshot = null;
        try
        {
            before = await GetRuntimeSummaryAsync(cancellationToken);
            snapshot = await CreateRuntimeSnapshotAsync(actor, clientIp, "GmAnnouncement", NormalizeAnnouncementType(request.MessageType), "Send", before, cancellationToken);
            var result = await SendAsync<GameServerAdminAnnouncementResultDto>(HttpMethod.Post, "/runtime/announcements", request, cancellationToken);
            var after = await GetRuntimeSummaryAsync(cancellationToken);
            var verifiedResult = BuildAnnouncementVerifiedResult(result, before, after);
            await AppendAnnouncementAuditAsync(actor, clientIp, request, verifiedResult, before, after, snapshot, null, cancellationToken);
            return verifiedResult;
        }
        catch (Exception ex) when (ex is GameServerRuntimeProxyException or HttpRequestException or InvalidOperationException)
        {
            await AppendAnnouncementAuditAsync(actor, clientIp, request, null, before, null, snapshot, ex, cancellationToken);
            throw;
        }
    }

    public async Task<GameServerAdminPlayerKickResultDto> KickPlayerAsync(
        string actor,
        string? clientIp,
        GameServerAdminPlayerKickRequestDto request,
        CancellationToken cancellationToken)
    {
        GameServerAdminPlayerListDto? before = null;
        AdminRuntimeSnapshotRecordDto? snapshot = null;
        try
        {
            before = await GetPlayersAsync(500, request.CharacterName, cancellationToken);
            snapshot = await CreateRuntimeSnapshotAsync(actor, clientIp, "PlayerKick", NormalizeKickCharacterName(request.CharacterName), "Kick", before, cancellationToken);
            var result = await SendAsync<GameServerAdminPlayerKickResultDto>(HttpMethod.Post, "/runtime/players/kick", request, cancellationToken);
            var after = await GetPlayersAsync(500, request.CharacterName, cancellationToken);
            var verifiedResult = BuildPlayerKickVerifiedResult(request, result, before, after);
            await AppendPlayerKickAuditAsync(actor, clientIp, request, verifiedResult, before, after, snapshot, null, cancellationToken);
            return verifiedResult;
        }
        catch (Exception ex) when (ex is GameServerRuntimeProxyException or HttpRequestException or InvalidOperationException)
        {
            await AppendPlayerKickAuditAsync(actor, clientIp, request, null, before, null, snapshot, ex, cancellationToken);
            throw;
        }
    }

    public async Task<GameServerAdminModerationActionResultDto> ApplyModerationActionAsync(
        string actor,
        string? clientIp,
        GameServerAdminModerationActionRequestDto request,
        CancellationToken cancellationToken)
    {
        GameServerAdminModerationStateDto? before = null;
        AdminRuntimeSnapshotRecordDto? snapshot = null;
        try
        {
            before = await GetModerationStateAsync(cancellationToken);
            snapshot = await CreateRuntimeSnapshotAsync(actor, clientIp, "GmModeration", BuildModerationTarget(request.Operation, request.Target), "Apply", before, cancellationToken);
            var result = await SendAsync<GameServerAdminModerationActionResultDto>(HttpMethod.Post, "/runtime/moderation/actions", request, cancellationToken);
            var after = await GetModerationStateAsync(cancellationToken);
            var verifiedResult = BuildModerationVerifiedResult(request, result, before, after);
            await AppendModerationAuditAsync(actor, clientIp, request, verifiedResult, before, after, snapshot, null, cancellationToken);
            return verifiedResult;
        }
        catch (Exception ex) when (ex is GameServerRuntimeProxyException or HttpRequestException or InvalidOperationException)
        {
            await AppendModerationAuditAsync(actor, clientIp, request, null, before, null, snapshot, ex, cancellationToken);
            throw;
        }
    }

    public async Task<GameServerAdminMailCompensationResultDto> SendMailCompensationAsync(
        string actor,
        string? clientIp,
        GameServerAdminMailCompensationRequestDto request,
        CancellationToken cancellationToken)
    {
        GameServerAdminPlayerListDto? receiverBefore = null;
        GameServerAdminMailParcelListDto? queueBefore = null;
        AdminRuntimeSnapshotRecordDto? snapshot = null;
        try
        {
            receiverBefore = await GetPlayersAsync(1, request.ReceiverName, cancellationToken);
            queueBefore = await GetMailParcelsAsync(request.ReceiverName, 500, cancellationToken);
            snapshot = await CreateRuntimeSnapshotAsync(actor, clientIp, "MailCompensation", NormalizeKickCharacterName(request.ReceiverName), "Send", new { Receiver = receiverBefore, Queue = queueBefore }, cancellationToken);
            var result = await SendAsync<GameServerAdminMailCompensationResultDto>(HttpMethod.Post, "/runtime/mail-compensations", request, cancellationToken);
            var queueAfter = await GetMailParcelsAsync(result.Success ? result.ReceiverName : request.ReceiverName, 500, cancellationToken);
            var verifiedResult = BuildMailCompensationVerifiedResult(request, result, queueBefore, queueAfter);
            await AppendMailCompensationAuditAsync(actor, clientIp, request, verifiedResult, receiverBefore, queueBefore, queueAfter, snapshot, null, cancellationToken);
            return verifiedResult;
        }
        catch (Exception ex) when (ex is GameServerRuntimeProxyException or HttpRequestException or InvalidOperationException)
        {
            await AppendMailCompensationAuditAsync(actor, clientIp, request, null, receiverBefore, queueBefore, null, snapshot, ex, cancellationToken);
            throw;
        }
    }

    private async Task AppendMailCompensationAuditAsync(
        string actor,
        string? clientIp,
        GameServerAdminMailCompensationRequestDto request,
        GameServerAdminMailCompensationResultDto? result,
        GameServerAdminPlayerListDto? receiverBefore,
        GameServerAdminMailParcelListDto? queueBefore,
        GameServerAdminMailParcelListDto? queueAfter,
        AdminRuntimeSnapshotRecordDto? snapshot,
        Exception? exception,
        CancellationToken cancellationToken)
    {
        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = "SendGameServerMailCompensation",
            Target = "GameSvr:MailCompensation:" + NormalizeKickCharacterName(result?.ReceiverName ?? request.ReceiverName),
            Result = exception is null && result?.Success == true ? "Success" : "Failed",
            Detail = JsonSerializer.Serialize(new
            {
                Request = new
                {
                    ReceiverName = request.ReceiverName,
                    SenderName = request.SenderName,
                    Gold = request.Gold,
                    Items = BuildMailItemsPreview(request.Items),
                    ReasonLength = request.Reason?.Length ?? 0,
                    ReasonPreview = BuildKickReasonPreview(request.Reason)
                },
                Result = result,
                Snapshot = snapshot,
                Error = exception?.Message
            }, SnapshotJsonOptions),
            BeforeSnapshot = receiverBefore is null && queueBefore is null ? null : JsonSerializer.Serialize(new
            {
                Receiver = receiverBefore,
                Queue = queueBefore
            }, SnapshotJsonOptions),
            AfterSnapshot = result is null && queueAfter is null ? null : JsonSerializer.Serialize(new
            {
                Result = result,
                Queue = queueAfter
            }, SnapshotJsonOptions),
            Diff = JsonSerializer.Serialize(new
            {
                ParcelId = result?.ParcelId,
                ReceiverName = result?.ReceiverName ?? request.ReceiverName,
                Gold = result?.Gold ?? request.Gold,
                ItemCount = result?.ItemCount,
                SentAtUtc = result?.SentAtUtc,
                ReceiverPendingCountBefore = result?.ReceiverPendingCountBefore ?? queueBefore?.TotalCount,
                ReceiverPendingCountAfter = result?.ReceiverPendingCountAfter ?? queueAfter?.TotalCount,
                IsQueuedAfter = result?.IsQueuedAfter ?? IsMailParcelQueued(queueAfter, result?.ParcelId ?? 0),
                VerificationPassed = result?.VerificationPassed,
                VerifiedAtUtc = result?.VerifiedAtUtc,
                VerificationSummary = result?.VerificationSummary
            }, SnapshotJsonOptions),
            Exception = exception?.Message ?? (result is null ? null : ExtractReason(result))
        }, cancellationToken);
    }

    private async Task AppendCommandAuditAsync(
        string actor,
        string? clientIp,
        GameServerAdminCommandRequestDto request,
        GameServerAdminCommandResultDto? result,
        GameServerAdminRuntimeSummaryDto? before,
        GameServerAdminRuntimeSummaryDto? after,
        AdminRuntimeSnapshotRecordDto? snapshot,
        Exception? exception,
        CancellationToken cancellationToken)
    {
        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = "ExecuteGameServerCommand",
            Target = BuildCommandTarget(request.CommandLine),
            Result = exception is null && result?.Accepted == true && result.Success ? "Success" : "Failed",
            Detail = JsonSerializer.Serialize(new
            {
                Request = new
                {
                    CommandLine = request.CommandLine
                },
                Result = result,
                Snapshot = snapshot,
                Error = exception?.Message
            }, SnapshotJsonOptions),
            BeforeSnapshot = before is null ? null : JsonSerializer.Serialize(before, SnapshotJsonOptions),
            AfterSnapshot = after is null ? null : JsonSerializer.Serialize(after, SnapshotJsonOptions),
            Diff = JsonSerializer.Serialize(new
            {
                CommandLine = request.CommandLine,
                CommandName = result?.CommandName ?? ExtractCommandName(request.CommandLine),
                Accepted = result?.Accepted,
                Success = result?.Success,
                OutputPreview = result is null ? null : BuildMessagePreview(result.Output),
                Reason = result?.Reason,
                Before = before,
                After = after
            }, SnapshotJsonOptions),
            Exception = exception?.Message ?? (result is null || string.IsNullOrWhiteSpace(result.Reason) ? null : result.Reason)
        }, cancellationToken);
    }

    private static GameServerAdminMailCompensationResultDto BuildMailCompensationVerifiedResult(
        GameServerAdminMailCompensationRequestDto request,
        GameServerAdminMailCompensationResultDto result,
        GameServerAdminMailParcelListDto? queueBefore,
        GameServerAdminMailParcelListDto? queueAfter)
    {
        var isQueuedAfter = IsMailParcelQueued(queueAfter, result.ParcelId);
        var verificationPassed = result.Success && result.ParcelId > 0 && isQueuedAfter;
        return result with
        {
            ReceiverPendingCountBefore = queueBefore?.TotalCount ?? 0,
            ReceiverPendingCountAfter = queueAfter?.TotalCount ?? 0,
            IsQueuedAfter = isQueuedAfter,
            VerificationPassed = verificationPassed,
            VerifiedAtUtc = DateTimeOffset.UtcNow,
            VerificationSummary = BuildMailCompensationVerificationSummary(request, result, queueAfter, verificationPassed)
        };
    }

    private static string BuildMailCompensationVerificationSummary(
        GameServerAdminMailCompensationRequestDto request,
        GameServerAdminMailCompensationResultDto result,
        GameServerAdminMailParcelListDto? queueAfter,
        bool verificationPassed)
    {
        if (!result.Success)
        {
            return string.IsNullOrWhiteSpace(result.Summary)
                ? "邮件补偿未被运行端接受。"
                : result.Summary;
        }

        var receiverName = NormalizeKickCharacterName(result.ReceiverName ?? request.ReceiverName);
        if (verificationPassed)
        {
            return "投递核验通过：待领取邮件队列已命中包裹 "
                + result.ParcelId.ToString(CultureInfo.InvariantCulture)
                + "，收件角色 " + receiverName + "。";
        }

        var queueSummary = queueAfter is null
            ? "待领取队列未返回"
            : "待领取队列返回 " + queueAfter.ReturnedCount.ToString(CultureInfo.InvariantCulture)
                + " / 总数 " + queueAfter.TotalCount.ToString(CultureInfo.InvariantCulture);
        if (queueAfter is not null && queueAfter.Warnings.Count > 0)
        {
            queueSummary += "，提示：" + string.Join("；", queueAfter.Warnings);
        }

        return "投递核验未通过：未在收件角色 " + receiverName
            + " 的待领取邮件队列中命中包裹 "
            + result.ParcelId.ToString(CultureInfo.InvariantCulture)
            + "；" + queueSummary + "，请刷新待领取邮件或稍后核对。";
    }

    private static bool IsMailParcelQueued(GameServerAdminMailParcelListDto? queue, int parcelId)
    {
        return parcelId > 0 && queue is not null && queue.Items.Any(item => item.ParcelId == parcelId);
    }

    private async Task AppendModerationAuditAsync(
        string actor,
        string? clientIp,
        GameServerAdminModerationActionRequestDto request,
        GameServerAdminModerationActionResultDto? result,
        GameServerAdminModerationStateDto? before,
        GameServerAdminModerationStateDto? after,
        AdminRuntimeSnapshotRecordDto? snapshot,
        Exception? exception,
        CancellationToken cancellationToken)
    {
        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = "ChangeGameServerModeration",
            Target = BuildModerationTarget(request.Operation, request.Target),
            Result = exception is null && result?.Success == true ? "Success" : "Failed",
            Detail = JsonSerializer.Serialize(new
            {
                Request = new
                {
                    Operation = request.Operation,
                    Target = request.Target,
                    KickOnline = request.KickOnline,
                    ReasonLength = request.Reason?.Length ?? 0,
                    ReasonPreview = BuildKickReasonPreview(request.Reason)
                },
                Result = result,
                Snapshot = snapshot,
                Error = exception?.Message
            }, SnapshotJsonOptions),
            BeforeSnapshot = before is null ? null : JsonSerializer.Serialize(before, SnapshotJsonOptions),
            AfterSnapshot = after is null ? null : JsonSerializer.Serialize(after, SnapshotJsonOptions),
            Diff = JsonSerializer.Serialize(new
            {
                Operation = result?.Operation ?? request.Operation,
                Target = result?.Target ?? request.Target,
                Changed = result?.Changed,
                KickedOnlineCount = result?.KickedOnlineCount,
                AppliedAtUtc = result?.AppliedAtUtc,
                WasListedBefore = result?.WasListedBefore ?? IsModerationTargetListed(before, request.Operation, request.Target),
                ExpectedListedAfter = result?.ExpectedListedAfter ?? ShouldModerationTargetBeListedAfter(request.Operation),
                IsListedAfter = result?.IsListedAfter ?? IsModerationTargetListed(after, request.Operation, request.Target),
                VerificationPassed = result?.VerificationPassed,
                VerifiedAtUtc = result?.VerifiedAtUtc,
                VerificationSummary = result?.VerificationSummary
            }, SnapshotJsonOptions),
            Exception = exception?.Message ?? (result is null ? null : ExtractReason(result))
        }, cancellationToken);
    }

    private static GameServerAdminModerationActionResultDto BuildModerationVerifiedResult(
        GameServerAdminModerationActionRequestDto request,
        GameServerAdminModerationActionResultDto result,
        GameServerAdminModerationStateDto? before,
        GameServerAdminModerationStateDto? after)
    {
        var operation = string.IsNullOrWhiteSpace(result.Operation) ? request.Operation : result.Operation;
        var target = string.IsNullOrWhiteSpace(result.Target) ? request.Target : result.Target;
        var wasListedBefore = IsModerationTargetListed(before, operation, target);
        var expectedListedAfter = ShouldModerationTargetBeListedAfter(operation);
        var isListedAfter = IsModerationTargetListed(after, operation, target);
        var verificationPassed = result.Success && isListedAfter == expectedListedAfter;
        return result with
        {
            WasListedBefore = wasListedBefore,
            ExpectedListedAfter = expectedListedAfter,
            IsListedAfter = isListedAfter,
            VerificationPassed = verificationPassed,
            VerifiedAtUtc = DateTimeOffset.UtcNow,
            VerificationSummary = BuildModerationVerificationSummary(result, operation, target, expectedListedAfter, isListedAfter)
        };
    }

    private static string BuildModerationVerificationSummary(
        GameServerAdminModerationActionResultDto result,
        string operation,
        string target,
        bool expectedListedAfter,
        bool isListedAfter)
    {
        if (!result.Success)
        {
            return string.IsNullOrWhiteSpace(result.Summary)
                ? "禁言与封号处置未被运行端接受。"
                : result.Summary;
        }

        var listName = FormatModerationListName(operation);
        var expected = expectedListedAfter ? "包含" : "不包含";
        var actual = isListedAfter ? "包含" : "不包含";
        if (expectedListedAfter == isListedAfter)
        {
            return "名单核验通过：" + listName + "当前" + actual + "目标 " + NormalizeKickCharacterName(target) + "。";
        }

        return "名单核验未通过：" + listName + "期望" + expected + "目标 "
            + NormalizeKickCharacterName(target)
            + "，实际" + actual + "，请刷新处置名单或稍后核对。";
    }

    private static bool IsModerationTargetListed(GameServerAdminModerationStateDto? state, string? operation, string? target)
    {
        var normalizedTarget = NormalizeKickCharacterName(target);
        if (string.IsNullOrWhiteSpace(normalizedTarget) || state is null)
        {
            return false;
        }

        var values = NormalizeModerationOperation(operation) switch
        {
            GameServerAdminModerationOperations.MuteCharacter or GameServerAdminModerationOperations.UnmuteCharacter => state.MutedCharacters,
            GameServerAdminModerationOperations.BanAccount or GameServerAdminModerationOperations.UnbanAccount => state.DeniedAccounts,
            GameServerAdminModerationOperations.BanCharacter or GameServerAdminModerationOperations.UnbanCharacter => state.DeniedCharacters,
            _ => Array.Empty<string>()
        };
        return values.Any(item => string.Equals(NormalizeKickCharacterName(item), normalizedTarget, StringComparison.OrdinalIgnoreCase));
    }

    private static bool ShouldModerationTargetBeListedAfter(string? operation)
    {
        return NormalizeModerationOperation(operation) switch
        {
            GameServerAdminModerationOperations.MuteCharacter => true,
            GameServerAdminModerationOperations.BanAccount => true,
            GameServerAdminModerationOperations.BanCharacter => true,
            _ => false
        };
    }

    private static string FormatModerationListName(string? operation)
    {
        return NormalizeModerationOperation(operation) switch
        {
            GameServerAdminModerationOperations.MuteCharacter or GameServerAdminModerationOperations.UnmuteCharacter => "禁言名单",
            GameServerAdminModerationOperations.BanAccount or GameServerAdminModerationOperations.UnbanAccount => "封禁账号名单",
            GameServerAdminModerationOperations.BanCharacter or GameServerAdminModerationOperations.UnbanCharacter => "封禁角色名单",
            _ => "处置名单"
        };
    }

    private static string NormalizeModerationOperation(string? operation)
    {
        return (operation ?? string.Empty).Trim();
    }

    private async Task AppendPlayerKickAuditAsync(
        string actor,
        string? clientIp,
        GameServerAdminPlayerKickRequestDto request,
        GameServerAdminPlayerKickResultDto? result,
        GameServerAdminPlayerListDto? before,
        GameServerAdminPlayerListDto? after,
        AdminRuntimeSnapshotRecordDto? snapshot,
        Exception? exception,
        CancellationToken cancellationToken)
    {
        var characterName = NormalizeKickCharacterName(result?.CharacterName ?? request.CharacterName);
        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = "KickGameServerPlayer",
            Target = "GameSvr:Player:Kick:" + characterName,
            Result = exception is null && result?.Success == true ? "Success" : "Failed",
            Detail = JsonSerializer.Serialize(new
            {
                Request = new
                {
                    CharacterName = request.CharacterName,
                    ReasonLength = request.Reason?.Length ?? 0,
                    ReasonPreview = BuildKickReasonPreview(request.Reason)
                },
                Result = result,
                Snapshot = snapshot,
                Error = exception?.Message
            }, SnapshotJsonOptions),
            BeforeSnapshot = before is null ? null : JsonSerializer.Serialize(before, SnapshotJsonOptions),
            AfterSnapshot = after is null ? null : JsonSerializer.Serialize(after, SnapshotJsonOptions),
            Diff = JsonSerializer.Serialize(new
            {
                CharacterName = characterName,
                RequestedAtUtc = result?.RequestedAtUtc,
                WasOnlineBefore = result?.WasOnlineBefore ?? HasExactPlayer(before, characterName),
                StillVisibleAfter = result?.StillOnlineAfter ?? HasExactPlayer(after, characterName),
                VerificationPassed = result?.VerificationPassed,
                VerifiedAtUtc = result?.VerifiedAtUtc,
                VerificationSummary = result?.VerificationSummary
            }, SnapshotJsonOptions),
            Exception = exception?.Message ?? (result is null ? null : ExtractReason(result))
        }, cancellationToken);
    }

    private static GameServerAdminPlayerKickResultDto BuildPlayerKickVerifiedResult(
        GameServerAdminPlayerKickRequestDto request,
        GameServerAdminPlayerKickResultDto result,
        GameServerAdminPlayerListDto? before,
        GameServerAdminPlayerListDto? after)
    {
        var characterName = NormalizeKickCharacterName(result.CharacterName ?? request.CharacterName);
        var wasOnlineBefore = HasExactPlayer(before, characterName);
        var stillOnlineAfter = HasExactPlayer(after, characterName);
        var verificationPassed = result.Success && wasOnlineBefore && !stillOnlineAfter;
        var verifiedAtUtc = DateTimeOffset.UtcNow;
        return result with
        {
            WasOnlineBefore = wasOnlineBefore,
            StillOnlineAfter = stillOnlineAfter,
            VerificationPassed = verificationPassed,
            VerifiedAtUtc = verifiedAtUtc,
            VerificationSummary = BuildPlayerKickVerificationSummary(result, characterName, wasOnlineBefore, stillOnlineAfter)
        };
    }

    private static string BuildPlayerKickVerificationSummary(
        GameServerAdminPlayerKickResultDto result,
        string characterName,
        bool wasOnlineBefore,
        bool stillOnlineAfter)
    {
        if (!result.Success)
        {
            return string.IsNullOrWhiteSpace(result.Summary)
                ? "踢下线请求未被运行端接受。"
                : result.Summary;
        }

        if (!wasOnlineBefore)
        {
            return "执行前在线快照未精确命中角色 " + characterName + "，请确认目标是否已经离线或角色名是否正确。";
        }

        if (stillOnlineAfter)
        {
            return "运行端已接受踢下线请求，但执行后在线快照仍可见角色 " + characterName + "，请稍后在在线玩家列表核对连接是否已断开。";
        }

        return "执行后在线快照已不再显示角色 " + characterName + "，踢下线结果核验通过。";
    }

    private static bool HasExactPlayer(GameServerAdminPlayerListDto? snapshot, string characterName)
    {
        var normalized = NormalizeKickCharacterName(characterName);
        return !string.IsNullOrWhiteSpace(normalized)
            && snapshot?.Items.Any(item => string.Equals(
                NormalizeKickCharacterName(item.CharacterName),
                normalized,
                StringComparison.OrdinalIgnoreCase)) == true;
    }

    private async Task AppendAnnouncementAuditAsync(
        string actor,
        string? clientIp,
        GameServerAdminAnnouncementRequestDto request,
        GameServerAdminAnnouncementResultDto? result,
        GameServerAdminRuntimeSummaryDto? before,
        GameServerAdminRuntimeSummaryDto? after,
        AdminRuntimeSnapshotRecordDto? snapshot,
        Exception? exception,
        CancellationToken cancellationToken)
    {
        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = "SendGameServerAnnouncement",
            Target = "GameSvr:Announcement:" + NormalizeAnnouncementType(request.MessageType),
            Result = exception is null && result?.Success == true ? "Success" : "Failed",
            Detail = JsonSerializer.Serialize(new
            {
                Request = new
                {
                    MessageType = request.MessageType,
                    MessageLength = request.Message?.Length ?? 0,
                    MessagePreview = BuildMessagePreview(request.Message)
                },
                Result = result,
                Snapshot = snapshot,
                Error = exception?.Message
            }, SnapshotJsonOptions),
            BeforeSnapshot = before is null ? null : JsonSerializer.Serialize(before, SnapshotJsonOptions),
            AfterSnapshot = after is null ? null : JsonSerializer.Serialize(after, SnapshotJsonOptions),
            Diff = JsonSerializer.Serialize(new
            {
                TargetPlayerCount = result?.TargetPlayerCount,
                MessageType = result?.MessageType ?? request.MessageType,
                SentAtUtc = result?.SentAtUtc,
                OnlinePlayerCountBefore = result?.OnlinePlayerCountBefore ?? before?.OnlinePlayerCount,
                OnlinePlayerCountAfter = result?.OnlinePlayerCountAfter ?? after?.OnlinePlayerCount,
                TargetCountMatchesOnlineBefore = result?.TargetCountMatchesOnlineBefore,
                VerificationPassed = result?.VerificationPassed,
                VerifiedAtUtc = result?.VerifiedAtUtc,
                VerificationSummary = result?.VerificationSummary
            }, SnapshotJsonOptions),
            Exception = exception?.Message ?? (result is null ? null : ExtractReason(result))
        }, cancellationToken);
    }

    private static GameServerAdminAnnouncementResultDto BuildAnnouncementVerifiedResult(
        GameServerAdminAnnouncementResultDto result,
        GameServerAdminRuntimeSummaryDto? before,
        GameServerAdminRuntimeSummaryDto? after)
    {
        var onlineBefore = before?.OnlinePlayerCount ?? 0;
        var onlineAfter = after?.OnlinePlayerCount ?? 0;
        var targetCountMatches = result.TargetPlayerCount == onlineBefore;
        var verificationPassed = result.Success && targetCountMatches;
        return result with
        {
            OnlinePlayerCountBefore = onlineBefore,
            OnlinePlayerCountAfter = onlineAfter,
            TargetCountMatchesOnlineBefore = targetCountMatches,
            VerificationPassed = verificationPassed,
            VerifiedAtUtc = DateTimeOffset.UtcNow,
            VerificationSummary = BuildAnnouncementVerificationSummary(result, onlineBefore, onlineAfter, targetCountMatches)
        };
    }

    private static string BuildAnnouncementVerificationSummary(
        GameServerAdminAnnouncementResultDto result,
        int onlineBefore,
        int onlineAfter,
        bool targetCountMatches)
    {
        if (!result.Success)
        {
            return string.IsNullOrWhiteSpace(result.Summary)
                ? "公告发送未被运行端接受。"
                : result.Summary;
        }

        if (targetCountMatches)
        {
            return "公告发送核验通过：发送前在线 "
                + onlineBefore.ToString(CultureInfo.InvariantCulture)
                + " 人，运行端目标 "
                + result.TargetPlayerCount.ToString(CultureInfo.InvariantCulture)
                + " 人；发送后在线 "
                + onlineAfter.ToString(CultureInfo.InvariantCulture)
                + " 人。";
        }

        return "公告发送需要核对：发送前在线 "
            + onlineBefore.ToString(CultureInfo.InvariantCulture)
            + " 人，但运行端返回目标 "
            + result.TargetPlayerCount.ToString(CultureInfo.InvariantCulture)
            + " 人；发送后在线 "
            + onlineAfter.ToString(CultureInfo.InvariantCulture)
            + " 人，请刷新在线玩家或稍后核对。";
    }

    public Task<IReadOnlyList<AdminRuntimeSnapshotRecordDto>> GetRecentSnapshotsAsync(int take, CancellationToken cancellationToken)
    {
        return snapshotService.GetRecentSnapshotsAsync("GameSvr", take, cancellationToken).AsTask();
    }

    public async Task<GameServerAdminDynamicVarMutationResultDto> UpsertGlobalVariableAsync(
        string actor,
        string? clientIp,
        GameServerAdminDynamicVarUpsertRequestDto request,
        CancellationToken cancellationToken)
    {
        var before = await GetGlobalVariablesAsync(request.Name, 1, cancellationToken);
        var snapshot = await CreateRuntimeSnapshotAsync(actor, clientIp, "GlobalDynamicVar", request.Name, "Upsert", before, cancellationToken);
        var result = await SendAsync<GameServerAdminDynamicVarMutationResultDto>(HttpMethod.Put, "/runtime/dynamic-vars", request, cancellationToken);
        var after = await GetGlobalVariablesAsync(request.Name, 1, cancellationToken);
        await AppendAuditAsync(actor, clientIp, "UpdateGameServerGlobalDynamicVar", "GameSvr:DynamicVar:" + request.Name, request, result, before, after, snapshot, cancellationToken);
        return result;
    }

    public async Task<GameServerAdminDynamicVarMutationResultDto> DeleteGlobalVariableAsync(
        string actor,
        string? clientIp,
        string name,
        CancellationToken cancellationToken)
    {
        var before = await GetGlobalVariablesAsync(name, 1, cancellationToken);
        var snapshot = await CreateRuntimeSnapshotAsync(actor, clientIp, "GlobalDynamicVar", name, "Delete", before, cancellationToken);
        var result = await DeleteAsync<GameServerAdminDynamicVarMutationResultDto>("/runtime/dynamic-vars/" + Uri.EscapeDataString(name), cancellationToken);
        var after = await GetGlobalVariablesAsync(name, 1, cancellationToken);
        await AppendAuditAsync(actor, clientIp, "DeleteGameServerGlobalDynamicVar", "GameSvr:DynamicVar:" + name, null, result, before, after, snapshot, cancellationToken);
        return result;
    }

    public async Task<GameServerAdminDynamicVarMutationResultDto> UpsertMapVariableAsync(
        string actor,
        string? clientIp,
        string mapName,
        GameServerAdminDynamicVarUpsertRequestDto request,
        CancellationToken cancellationToken)
    {
        var before = await GetMapVariablesAsync(mapName, request.Name, 1, cancellationToken);
        var snapshot = await CreateRuntimeSnapshotAsync(actor, clientIp, "MapDynamicVar", mapName + ":" + request.Name, "Upsert", before, cancellationToken);
        var result = await SendAsync<GameServerAdminDynamicVarMutationResultDto>(HttpMethod.Put, "/runtime/map-vars/" + Uri.EscapeDataString(mapName), request, cancellationToken);
        var after = await GetMapVariablesAsync(mapName, request.Name, 1, cancellationToken);
        await AppendAuditAsync(actor, clientIp, "UpdateGameServerMapDynamicVar", "GameSvr:MapVar:" + mapName + ":" + request.Name, request, result, before, after, snapshot, cancellationToken);
        return result;
    }

    public async Task<GameServerAdminDynamicVarMutationResultDto> DeleteMapVariableAsync(
        string actor,
        string? clientIp,
        string mapName,
        string name,
        CancellationToken cancellationToken)
    {
        var before = await GetMapVariablesAsync(mapName, name, 1, cancellationToken);
        var snapshot = await CreateRuntimeSnapshotAsync(actor, clientIp, "MapDynamicVar", mapName + ":" + name, "Delete", before, cancellationToken);
        var result = await DeleteAsync<GameServerAdminDynamicVarMutationResultDto>("/runtime/map-vars/" + Uri.EscapeDataString(mapName) + "/" + Uri.EscapeDataString(name), cancellationToken);
        var after = await GetMapVariablesAsync(mapName, name, 1, cancellationToken);
        await AppendAuditAsync(actor, clientIp, "DeleteGameServerMapDynamicVar", "GameSvr:MapVar:" + mapName + ":" + name, null, result, before, after, snapshot, cancellationToken);
        return result;
    }

    public async Task<GameServerAdminDynamicVarMutationResultDto> UpsertPlayerVariableAsync(
        string actor,
        string? clientIp,
        string characterName,
        GameServerAdminDynamicVarUpsertRequestDto request,
        CancellationToken cancellationToken)
    {
        var before = await GetPlayerVariablesAsync(characterName, request.Name, 1, cancellationToken);
        var snapshot = await CreateRuntimeSnapshotAsync(actor, clientIp, "PlayerDynamicVar", characterName + ":" + request.Name, "Upsert", before, cancellationToken);
        var result = await SendAsync<GameServerAdminDynamicVarMutationResultDto>(HttpMethod.Put, "/runtime/player-vars/" + Uri.EscapeDataString(characterName), request, cancellationToken);
        var after = await GetPlayerVariablesAsync(characterName, request.Name, 1, cancellationToken);
        await AppendAuditAsync(actor, clientIp, "UpdateGameServerPlayerDynamicVar", "GameSvr:PlayerVar:" + characterName + ":" + request.Name, request, result, before, after, snapshot, cancellationToken);
        return result;
    }

    public async Task<GameServerAdminDynamicVarMutationResultDto> DeletePlayerVariableAsync(
        string actor,
        string? clientIp,
        string characterName,
        string name,
        CancellationToken cancellationToken)
    {
        var before = await GetPlayerVariablesAsync(characterName, name, 1, cancellationToken);
        var snapshot = await CreateRuntimeSnapshotAsync(actor, clientIp, "PlayerDynamicVar", characterName + ":" + name, "Delete", before, cancellationToken);
        var result = await DeleteAsync<GameServerAdminDynamicVarMutationResultDto>("/runtime/player-vars/" + Uri.EscapeDataString(characterName) + "/" + Uri.EscapeDataString(name), cancellationToken);
        var after = await GetPlayerVariablesAsync(characterName, name, 1, cancellationToken);
        await AppendAuditAsync(actor, clientIp, "DeleteGameServerPlayerDynamicVar", "GameSvr:PlayerVar:" + characterName + ":" + name, null, result, before, after, snapshot, cancellationToken);
        return result;
    }

    public async Task<GameServerAdminGlobalValueMutationResultDto> UpsertGlobalValueAsync(
        string actor,
        string? clientIp,
        string group,
        GameServerAdminGlobalValueUpsertRequestDto request,
        CancellationToken cancellationToken)
    {
        var before = await GetGlobalValuesAsync(group, 1, request.Index, cancellationToken);
        var snapshot = await CreateRuntimeSnapshotAsync(actor, clientIp, "GlobalValue", group + ":" + request.Index, "Upsert", before, cancellationToken);
        var result = await SendAsync<GameServerAdminGlobalValueMutationResultDto>(HttpMethod.Put, "/runtime/global-values/" + Uri.EscapeDataString(group), request, cancellationToken);
        var after = await GetGlobalValuesAsync(group, 1, request.Index, cancellationToken);
        await AppendAuditAsync(actor, clientIp, "UpdateGameServerGlobalValue", "GameSvr:GlobalValue:" + group + ":" + request.Index, request, result, before, after, snapshot, cancellationToken);
        return result;
    }

    public Task RejectBulkWriteAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        throw new InvalidOperationException("当前版本尚未开放运行态批量写入。请使用单项修改，并依赖记录与恢复点逐项执行。");
    }

    public async Task<object> RollbackSnapshotAsync(
        string actor,
        string? clientIp,
        string snapshotId,
        CancellationToken cancellationToken)
    {
        var snapshot = await snapshotService.ReadSnapshotAsync(snapshotId, cancellationToken);
        return snapshot.Category switch
        {
            "GlobalDynamicVar" => await RollbackGlobalDynamicVarAsync(actor, clientIp, snapshot, cancellationToken),
            "MapDynamicVar" => await RollbackMapDynamicVarAsync(actor, clientIp, snapshot, cancellationToken),
            "PlayerDynamicVar" => await RollbackPlayerDynamicVarAsync(actor, clientIp, snapshot, cancellationToken),
            "GlobalValue" => await RollbackGlobalValueAsync(actor, clientIp, snapshot, cancellationToken),
            _ => throw new InvalidOperationException("当前恢复点类型暂不支持自动回滚。")
        };
    }

    private async Task<TResponse> GetAsync<TResponse>(string relativeUrl, CancellationToken cancellationToken)
    {
        using var client = await CreateAuthorizedClientAsync(writeAccess: false, cancellationToken);
        using var response = await client.GetAsync(relativeUrl, cancellationToken);
        return await ReadResponseAsync<TResponse>(response, cancellationToken);
    }

    private async Task<TResponse> SendAsync<TResponse>(HttpMethod method, string relativeUrl, object body, CancellationToken cancellationToken)
    {
        using var client = await CreateAuthorizedClientAsync(writeAccess: true, cancellationToken);
        using var request = new HttpRequestMessage(method, relativeUrl)
        {
            Content = JsonContent.Create(body)
        };
        using var response = await client.SendAsync(request, cancellationToken);
        return await ReadResponseAsync<TResponse>(response, cancellationToken);
    }

    private async Task<TResponse> DeleteAsync<TResponse>(string relativeUrl, CancellationToken cancellationToken)
    {
        using var client = await CreateAuthorizedClientAsync(writeAccess: true, cancellationToken);
        using var response = await client.DeleteAsync(relativeUrl, cancellationToken);
        return await ReadResponseAsync<TResponse>(response, cancellationToken);
    }

    private async Task<HttpClient> CreateAuthorizedClientAsync(bool writeAccess, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var client = httpClientFactory.CreateClient();
        client.BaseAddress = new Uri(options.GameServerAdminUrl.TrimEnd('/') + "/", UriKind.Absolute);
        var token = GameServerAdminApiTokenFile.ResolveToken(options.AdminApiToken, options.AdminApiTokenFilePath);
        if (string.IsNullOrWhiteSpace(token))
        {
            throw new InvalidOperationException("未能自动读取共享的 GameSvr 管理令牌文件。");
        }

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private async Task<TResponse> ReadResponseAsync<TResponse>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            var payload = await response.Content.ReadFromJsonAsync<TResponse>(cancellationToken: cancellationToken);
            if (payload is null)
            {
                throw new InvalidOperationException("管理接口返回空响应。");
            }

            return payload;
        }

        var detail = await response.Content.ReadAsStringAsync(cancellationToken);
        throw new GameServerRuntimeProxyException(response.StatusCode, detail);
    }

    private async Task AppendAuditAsync(
        string actor,
        string? clientIp,
        string action,
        string target,
        object? request,
        object result,
        object? before,
        object? after,
        AdminRuntimeSnapshotRecordDto snapshot,
        CancellationToken cancellationToken)
    {
        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = action,
            Target = target,
            Result = ResolveAuditResult(result),
            Detail = BuildDetail(request, result, snapshot),
            BeforeSnapshot = before is null ? null : JsonSerializer.Serialize(before, SnapshotJsonOptions),
            AfterSnapshot = after is null ? null : JsonSerializer.Serialize(after, SnapshotJsonOptions),
            Diff = BuildDiff(before, after),
            Exception = ExtractReason(result)
        }, cancellationToken);
    }

    private async Task<AdminRuntimeSnapshotRecordDto> CreateRuntimeSnapshotAsync(
        string actor,
        string? clientIp,
        string category,
        string target,
        string action,
        object payload,
        CancellationToken cancellationToken)
    {
        return await snapshotService.CreateSnapshotAsync(
            actor,
            clientIp,
            "GameSvr",
            category,
            target,
            action,
            payload,
            cancellationToken);
    }

    private async Task<GameServerAdminDynamicVarMutationResultDto> RollbackGlobalDynamicVarAsync(
        string actor,
        string? clientIp,
        AdminRuntimeSnapshotPayloadDto snapshot,
        CancellationToken cancellationToken)
    {
        var before = snapshot.Payload.Deserialize<GameServerAdminDynamicVarListDto>(SnapshotJsonOptions)
            ?? throw new InvalidOperationException("全局动态变量恢复点无效。");
        var item = before.Items.FirstOrDefault();
        if (item is null)
        {
            var name = GetLastSegment(snapshot.Target);
            var result = await DeleteAsync<GameServerAdminDynamicVarMutationResultDto>("/runtime/dynamic-vars/" + Uri.EscapeDataString(name), cancellationToken);
            await AppendRollbackAuditAsync(actor, clientIp, "RollbackGameServerGlobalDynamicVar", "GameSvr:DynamicVar:" + name, snapshot, before, result, cancellationToken);
            return result;
        }

        var request = new GameServerAdminDynamicVarUpsertRequestDto
        {
            Scope = "Global",
            Name = item.Name,
            Value = item.StringValue
        };
        var resultUpsert = await SendAsync<GameServerAdminDynamicVarMutationResultDto>(HttpMethod.Put, "/runtime/dynamic-vars", request, cancellationToken);
        await AppendRollbackAuditAsync(actor, clientIp, "RollbackGameServerGlobalDynamicVar", "GameSvr:DynamicVar:" + item.Name, snapshot, before, resultUpsert, cancellationToken);
        return resultUpsert;
    }

    private async Task<GameServerAdminDynamicVarMutationResultDto> RollbackMapDynamicVarAsync(
        string actor,
        string? clientIp,
        AdminRuntimeSnapshotPayloadDto snapshot,
        CancellationToken cancellationToken)
    {
        var before = snapshot.Payload.Deserialize<GameServerAdminDynamicVarListDto>(SnapshotJsonOptions)
            ?? throw new InvalidOperationException("地图动态变量恢复点无效。");
        var targetParts = snapshot.Target.Split(':', 2, StringSplitOptions.TrimEntries);
        var mapName = targetParts[0];
        var item = before.Items.FirstOrDefault();
        if (item is null)
        {
            var name = targetParts.Length > 1 ? targetParts[1] : string.Empty;
            var result = await DeleteAsync<GameServerAdminDynamicVarMutationResultDto>("/runtime/map-vars/" + Uri.EscapeDataString(mapName) + "/" + Uri.EscapeDataString(name), cancellationToken);
            await AppendRollbackAuditAsync(actor, clientIp, "RollbackGameServerMapDynamicVar", "GameSvr:MapVar:" + snapshot.Target, snapshot, before, result, cancellationToken);
            return result;
        }

        var request = new GameServerAdminDynamicVarUpsertRequestDto
        {
            Scope = "Map",
            MapName = mapName,
            Name = item.Name,
            Value = item.StringValue
        };
        var resultUpsert = await SendAsync<GameServerAdminDynamicVarMutationResultDto>(HttpMethod.Put, "/runtime/map-vars/" + Uri.EscapeDataString(mapName), request, cancellationToken);
        await AppendRollbackAuditAsync(actor, clientIp, "RollbackGameServerMapDynamicVar", "GameSvr:MapVar:" + snapshot.Target, snapshot, before, resultUpsert, cancellationToken);
        return resultUpsert;
    }

    private async Task<GameServerAdminDynamicVarMutationResultDto> RollbackPlayerDynamicVarAsync(
        string actor,
        string? clientIp,
        AdminRuntimeSnapshotPayloadDto snapshot,
        CancellationToken cancellationToken)
    {
        var before = snapshot.Payload.Deserialize<GameServerAdminDynamicVarListDto>(SnapshotJsonOptions)
            ?? throw new InvalidOperationException("玩家动态变量恢复点无效。");
        var targetParts = snapshot.Target.Split(':', 2, StringSplitOptions.TrimEntries);
        var characterName = targetParts[0];
        var item = before.Items.FirstOrDefault();
        if (item is null)
        {
            var name = targetParts.Length > 1 ? targetParts[1] : string.Empty;
            var result = await DeleteAsync<GameServerAdminDynamicVarMutationResultDto>("/runtime/player-vars/" + Uri.EscapeDataString(characterName) + "/" + Uri.EscapeDataString(name), cancellationToken);
            await AppendRollbackAuditAsync(actor, clientIp, "RollbackGameServerPlayerDynamicVar", "GameSvr:PlayerVar:" + snapshot.Target, snapshot, before, result, cancellationToken);
            return result;
        }

        var request = new GameServerAdminDynamicVarUpsertRequestDto
        {
            Scope = "Player",
            Name = item.Name,
            Value = item.StringValue
        };
        var resultUpsert = await SendAsync<GameServerAdminDynamicVarMutationResultDto>(HttpMethod.Put, "/runtime/player-vars/" + Uri.EscapeDataString(characterName), request, cancellationToken);
        await AppendRollbackAuditAsync(actor, clientIp, "RollbackGameServerPlayerDynamicVar", "GameSvr:PlayerVar:" + snapshot.Target, snapshot, before, resultUpsert, cancellationToken);
        return resultUpsert;
    }

    private async Task<GameServerAdminGlobalValueMutationResultDto> RollbackGlobalValueAsync(
        string actor,
        string? clientIp,
        AdminRuntimeSnapshotPayloadDto snapshot,
        CancellationToken cancellationToken)
    {
        var before = snapshot.Payload.Deserialize<GameServerAdminGlobalValueListDto>(SnapshotJsonOptions)
            ?? throw new InvalidOperationException("全局值恢复点无效。");
        var item = before.Items.FirstOrDefault()
            ?? throw new InvalidOperationException("全局值恢复点缺少目标索引。");
        var request = new GameServerAdminGlobalValueUpsertRequestDto
        {
            Group = item.Group,
            Index = item.Index,
            Value = item.StringValue
        };
        var result = await SendAsync<GameServerAdminGlobalValueMutationResultDto>(HttpMethod.Put, "/runtime/global-values/" + Uri.EscapeDataString(item.Group), request, cancellationToken);
        await AppendRollbackAuditAsync(actor, clientIp, "RollbackGameServerGlobalValue", "GameSvr:GlobalValue:" + snapshot.Target, snapshot, before, result, cancellationToken);
        return result;
    }

    private async Task AppendRollbackAuditAsync(
        string actor,
        string? clientIp,
        string action,
        string target,
        AdminRuntimeSnapshotPayloadDto snapshot,
        object before,
        object result,
        CancellationToken cancellationToken)
    {
        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = action,
            Target = target,
            Result = "Success",
            Detail = JsonSerializer.Serialize(new
            {
                SnapshotId = snapshot.SnapshotId,
                SnapshotTarget = snapshot.Target,
                SnapshotAction = snapshot.Action
            }, SnapshotJsonOptions),
            BeforeSnapshot = JsonSerializer.Serialize(before, SnapshotJsonOptions),
            AfterSnapshot = JsonSerializer.Serialize(result, SnapshotJsonOptions),
            Diff = JsonSerializer.Serialize(new
            {
                RollbackFrom = snapshot.SnapshotId,
                Result = result
            }, SnapshotJsonOptions),
            Exception = ExtractReason(result)
        }, cancellationToken);
    }

    private static string GetLastSegment(string value)
    {
        var index = value.LastIndexOf(':');
        return index >= 0 && index + 1 < value.Length ? value[(index + 1)..] : value;
    }

    private static string? BuildDiff(object? before, object? after)
    {
        return JsonSerializer.Serialize(new
        {
            Before = before,
            After = after
        }, SnapshotJsonOptions);
    }

    private static string? BuildDetail(object? request, object result, AdminRuntimeSnapshotRecordDto snapshot)
    {
        return JsonSerializer.Serialize(new
        {
            Request = request,
            Result = result,
            Snapshot = snapshot
        }, SnapshotJsonOptions);
    }

    private static string ResolveAuditResult(object result)
    {
        var successProperty = result.GetType().GetProperty("Success");
        return successProperty?.PropertyType == typeof(bool)
            && successProperty.GetValue(result) is bool success
            && !success
            ? "Failed"
            : "Success";
    }

    private static string? ExtractReason(object result)
    {
        return result switch
        {
            GameServerAdminDynamicVarMutationResultDto dynamicVar => string.IsNullOrWhiteSpace(dynamicVar.Reason) ? null : dynamicVar.Reason,
            GameServerAdminGlobalValueMutationResultDto globalValue => string.IsNullOrWhiteSpace(globalValue.Reason) ? null : globalValue.Reason,
            GameServerAdminRobotKickResultDto robotKick => string.IsNullOrWhiteSpace(robotKick.Message) ? null : robotKick.Message,
            GameServerAdminRobotStartResultDto robotStart => string.IsNullOrWhiteSpace(robotStart.Summary) ? null : robotStart.Summary,
            GameServerAdminRobotConfigReloadResultDto robotReload => string.IsNullOrWhiteSpace(robotReload.Summary) ? null : robotReload.Summary,
            GameServerAdminRobotStateSnapshotResultDto robotSnapshot => string.IsNullOrWhiteSpace(robotSnapshot.Summary) ? null : robotSnapshot.Summary,
            GameServerAdminRobotStateRestoreResultDto robotRestore => string.IsNullOrWhiteSpace(robotRestore.Summary) ? null : robotRestore.Summary,
            GameServerAdminRobotTaskCancelResultDto robotTaskCancel => string.IsNullOrWhiteSpace(robotTaskCancel.Reason) ? robotTaskCancel.Summary : robotTaskCancel.Reason,
            GameServerAdminRobotTaskRollbackResultDto robotTaskRollback => string.IsNullOrWhiteSpace(robotTaskRollback.Reason) ? robotTaskRollback.Summary : robotTaskRollback.Reason,
            GameServerAdminRobotInventoryMutationResultDto robotInventory => string.IsNullOrWhiteSpace(robotInventory.Reason) ? robotInventory.Summary : robotInventory.Reason,
            GameServerAdminScriptReloadResultDto scriptReload => string.IsNullOrWhiteSpace(scriptReload.LastError) ? scriptReload.Message : scriptReload.LastError,
            GameServerAdminAnnouncementResultDto announcement => string.IsNullOrWhiteSpace(announcement.Reason) ? null : announcement.Reason,
            GameServerAdminPlayerKickResultDto playerKick => string.IsNullOrWhiteSpace(playerKick.Reason) ? null : playerKick.Reason,
            GameServerAdminModerationActionResultDto moderation => string.IsNullOrWhiteSpace(moderation.Reason) ? null : moderation.Reason,
            GameServerAdminMailCompensationResultDto mailCompensation => string.IsNullOrWhiteSpace(mailCompensation.Reason) ? null : mailCompensation.Reason,
            _ => null
        };
    }

    private static string NormalizeAnnouncementType(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? "Notice" : value.Trim();
    }

    private static string BuildMessagePreview(string? value)
    {
        var normalized = (value ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n').Trim();
        return normalized.Length <= 80 ? normalized : normalized[..80] + "...";
    }

    private static string NormalizeCommandLine(string? value)
    {
        var normalized = (value ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return string.Empty;
        }

        return normalized.StartsWith('@') ? normalized : "@" + normalized;
    }

    private static string ExtractCommandName(string? commandLine)
    {
        var normalized = NormalizeCommandLine(commandLine);
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return string.Empty;
        }

        var line = normalized[1..];
        var index = line.IndexOf(' ');
        return index >= 0 ? line[..index].Trim() : line.Trim();
    }

    private static string NormalizeKickCharacterName(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? "unknown" : value.Trim();
    }

    private static string BuildKickReasonPreview(string? value)
    {
        var normalized = (value ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n').Trim();
        return normalized.Length <= 80 ? normalized : normalized[..80] + "...";
    }

    private static string BuildModerationTarget(string? operation, string? target)
    {
        return "GameSvr:Moderation:" + (operation ?? string.Empty).Trim() + ":" + (target ?? string.Empty).Trim();
    }

    private static string BuildCommandTarget(string? commandLine)
    {
        var normalized = NormalizeCommandLine(commandLine);
        return "GameSvr:Command:" + normalized;
    }

    private static IReadOnlyList<object> BuildMailItemsPreview(IReadOnlyList<GameServerAdminMailCompensationItemDto>? items)
    {
        return (items ?? Array.Empty<GameServerAdminMailCompensationItemDto>())
            .Where(static item => item != null && !string.IsNullOrWhiteSpace(item.ItemName))
            .Select(static item => new
            {
                ItemName = item.ItemName.Trim(),
                Count = item.Count
            })
            .Cast<object>()
            .ToArray();
    }
}

public sealed class GameServerRuntimeProxyException : Exception
{
    public GameServerRuntimeProxyException(HttpStatusCode statusCode, string detail)
        : base(detail)
    {
        StatusCode = statusCode;
        Detail = detail;
    }

    public HttpStatusCode StatusCode { get; }

    public string Detail { get; }
}
