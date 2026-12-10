using AdminContracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace GameSvr;

public sealed class GameAdminHostedService : IHostedService
{
    private readonly GameAdminServerOptions options;
    private readonly GameAdminStatusService statusService;
    private readonly GameAdminMetricsService metricsService;
    private readonly GameAdminRuntimeTuningService runtimeTuningService;
    private readonly GameAdminOverloadAuditService overloadAuditService;
    private readonly GameAdminLogBuffer logBuffer;
    private readonly GameAdminCommandService commandService;
    private readonly GameAdminScriptService scriptService;
    private readonly GameAdminRuntimeService runtimeService;
    private readonly GameAdminPlayerService playerService;
    private readonly GameAdminRobotService robotService;
    private readonly GameAdminRobotInventoryService robotInventoryService;
    private readonly GameAdminRobotControlService robotControlService;
    private readonly GameAdminRobotTaskTracker robotTaskTracker;
    private readonly GameAdminRobotEventBuffer robotEventBuffer;
    private readonly GameAdminAnnouncementService announcementService;
    private readonly GameAdminModerationService moderationService;
    private readonly GameAdminMailCompensationService mailCompensationService;
    private readonly GameAdminMailParcelService mailParcelService;
    private readonly GameAdminShopService shopService;
    private readonly GameAdminMapService mapService;
    private readonly GameAdminNpcService npcService;
    private readonly GameAdminMonsterService monsterService;
    private readonly GameAdminDynamicVarService dynamicVarService;
    private readonly GameAdminGlobalValueService globalValueService;
    private WebApplication app;

    public GameAdminHostedService(GameAdminServerOptions options, GameAdminStatusService statusService, GameAdminMetricsService metricsService, GameAdminRuntimeTuningService runtimeTuningService, GameAdminOverloadAuditService overloadAuditService, GameAdminLogBuffer logBuffer, GameAdminCommandService commandService, GameAdminScriptService scriptService, GameAdminRuntimeService runtimeService, GameAdminPlayerService playerService, GameAdminRobotService robotService, GameAdminRobotInventoryService robotInventoryService, GameAdminRobotControlService robotControlService, GameAdminRobotTaskTracker robotTaskTracker, GameAdminRobotEventBuffer robotEventBuffer, GameAdminAnnouncementService announcementService, GameAdminModerationService moderationService, GameAdminMailCompensationService mailCompensationService, GameAdminMailParcelService mailParcelService, GameAdminShopService shopService, GameAdminMapService mapService, GameAdminNpcService npcService, GameAdminMonsterService monsterService, GameAdminDynamicVarService dynamicVarService, GameAdminGlobalValueService globalValueService)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
        this.statusService = statusService ?? throw new ArgumentNullException(nameof(statusService));
        this.metricsService = metricsService ?? throw new ArgumentNullException(nameof(metricsService));
        this.runtimeTuningService = runtimeTuningService ?? throw new ArgumentNullException(nameof(runtimeTuningService));
        this.overloadAuditService = overloadAuditService ?? throw new ArgumentNullException(nameof(overloadAuditService));
        this.logBuffer = logBuffer ?? throw new ArgumentNullException(nameof(logBuffer));
        this.commandService = commandService ?? throw new ArgumentNullException(nameof(commandService));
        this.scriptService = scriptService ?? throw new ArgumentNullException(nameof(scriptService));
        this.runtimeService = runtimeService ?? throw new ArgumentNullException(nameof(runtimeService));
        this.playerService = playerService ?? throw new ArgumentNullException(nameof(playerService));
        this.robotService = robotService ?? throw new ArgumentNullException(nameof(robotService));
        this.robotInventoryService = robotInventoryService ?? throw new ArgumentNullException(nameof(robotInventoryService));
        this.robotControlService = robotControlService ?? throw new ArgumentNullException(nameof(robotControlService));
        this.robotTaskTracker = robotTaskTracker ?? throw new ArgumentNullException(nameof(robotTaskTracker));
        this.robotEventBuffer = robotEventBuffer ?? throw new ArgumentNullException(nameof(robotEventBuffer));
        this.announcementService = announcementService ?? throw new ArgumentNullException(nameof(announcementService));
        this.moderationService = moderationService ?? throw new ArgumentNullException(nameof(moderationService));
        this.mailCompensationService = mailCompensationService ?? throw new ArgumentNullException(nameof(mailCompensationService));
        this.mailParcelService = mailParcelService ?? throw new ArgumentNullException(nameof(mailParcelService));
        this.shopService = shopService ?? throw new ArgumentNullException(nameof(shopService));
        this.mapService = mapService ?? throw new ArgumentNullException(nameof(mapService));
        this.npcService = npcService ?? throw new ArgumentNullException(nameof(npcService));
        this.monsterService = monsterService ?? throw new ArgumentNullException(nameof(monsterService));
        this.dynamicVarService = dynamicVarService ?? throw new ArgumentNullException(nameof(dynamicVarService));
        this.globalValueService = globalValueService ?? throw new ArgumentNullException(nameof(globalValueService));
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!options.Enabled)
        {
            return;
        }

        var adminToken = GameServerAdminApiTokenFile.ResolveToken(options.Token, options.TokenFilePath);
        if (string.IsNullOrWhiteSpace(adminToken))
        {
            return;
        }

        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls(options.Url);
        builder.Services.AddSingleton(statusService);
        builder.Services.AddSingleton(metricsService);
        builder.Services.AddSingleton(runtimeTuningService);
        builder.Services.AddSingleton(overloadAuditService);
        builder.Services.AddSingleton(logBuffer);
        builder.Services.AddSingleton(commandService);
        builder.Services.AddSingleton(scriptService);
        builder.Services.AddSingleton(runtimeService);
        builder.Services.AddSingleton(playerService);
        builder.Services.AddSingleton(robotService);
        builder.Services.AddSingleton(robotInventoryService);
        builder.Services.AddSingleton(robotControlService);
        builder.Services.AddSingleton(robotTaskTracker);
        builder.Services.AddSingleton(robotEventBuffer);
        builder.Services.AddSingleton(announcementService);
        builder.Services.AddSingleton(moderationService);
        builder.Services.AddSingleton(mailCompensationService);
        builder.Services.AddSingleton(mailParcelService);
        builder.Services.AddSingleton(shopService);
        builder.Services.AddSingleton(mapService);
        builder.Services.AddSingleton(npcService);
        builder.Services.AddSingleton(monsterService);
        builder.Services.AddSingleton(dynamicVarService);
        builder.Services.AddSingleton(globalValueService);
        app = builder.Build();

        app.Use(async (context, next) =>
        {
            if (!IsLoopback(context))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }

            if (!IsAuthorized(context, adminToken))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return;
            }

            await next();
        });

        app.MapGet("/health", (GameAdminStatusService service) =>
        {
            var status = service.GetStatus();
            return Results.Ok(new
            {
                status = status.IsStartReady ? "ready" : "starting",
                generatedAtUtc = status.GeneratedAtUtc,
                onlinePlayerCount = status.OnlinePlayerCount
            });
        });

        app.MapGet("/status", (GameAdminStatusService service) => Results.Ok(service.GetStatus()));
        app.MapGet("/metrics/snapshot", (GameAdminMetricsService service) => Results.Ok(service.GetSnapshot()));
        app.MapGet("/overload/audit", (HttpRequest request, GameAdminOverloadAuditService service) =>
            Results.Ok(service.GetRecent(TryParsePositiveInt(request.Query["take"], 100))));
        app.MapGet("/runtime/tuning", (GameAdminRuntimeTuningService service) => Results.Ok(service.GetSnapshot()));
        app.MapPost("/runtime/tuning/preview", async (HttpRequest request, GameAdminRuntimeTuningService service, CancellationToken cancellationToken) =>
        {
            var payload = await request.ReadFromJsonAsync<GameServerRuntimeTuningUpdateRequestDto>(cancellationToken: cancellationToken);
            return payload is null
                ? Results.BadRequest(new { error = "empty_request", message = "运行参数请求体不能为空。" })
                : Results.Ok(service.Preview(payload));
        });
        app.MapPut("/runtime/tuning", async (HttpRequest request, GameAdminRuntimeTuningService service, CancellationToken cancellationToken) =>
        {
            var payload = await request.ReadFromJsonAsync<GameServerRuntimeTuningUpdateRequestDto>(cancellationToken: cancellationToken);
            if (payload is null)
            {
                return Results.BadRequest(new { error = "empty_request", message = "运行参数请求体不能为空。" });
            }

            GameServerRuntimeTuningUpdateResultDto result = service.Update(payload);
            if (result.VersionConflict)
            {
                return Results.Conflict(result);
            }

            if (!result.Success)
            {
                return Results.BadRequest(result);
            }

            return result.Accepted ? Results.Accepted(value: result) : Results.Ok(result);
        });
        app.MapGet("/logs/recent", (HttpRequest request, GameAdminLogBuffer buffer) =>
        {
            var take = TryParsePositiveInt(request.Query["take"], 200);
            var afterSequence = TryParseNullableLong(request.Query["afterSequence"]);
            return Results.Ok(buffer.GetRecent(take, afterSequence));
        });
        app.MapPost("/commands/execute", async (HttpRequest request, GameAdminCommandService service) =>
        {
            var payload = await request.ReadFromJsonAsync<GameServerAdminCommandRequestDto>();
            if (payload is null)
            {
                return Results.BadRequest(new GameServerAdminCommandResultDto
                {
                    Accepted = false,
                    Success = false,
                    Reason = "请求体不能为空。"
                });
            }

            var result = service.Execute(payload.CommandLine);
            return result.Accepted ? Results.Ok(result) : Results.BadRequest(result);
        });
        app.MapGet("/scripts/status", (HttpRequest request, GameAdminScriptService service) =>
        {
            var maxDiagnostics = TryParsePositiveInt(request.Query["maxDiagnostics"], 50);
            return Results.Ok(service.GetStatus(maxDiagnostics));
        });
        app.MapPost("/scripts/reload", (GameAdminScriptService service) =>
        {
            var result = service.Reload();
            return result.Success ? Results.Ok(result) : Results.BadRequest(result);
        });
        app.MapGet("/runtime/summary", (GameAdminRuntimeService service) => Results.Ok(service.GetSummary()));
        app.MapGet("/runtime/players", (HttpRequest request, GameAdminPlayerService service) =>
        {
            var take = TryParsePositiveInt(request.Query["take"], 100);
            var name = request.Query["name"].ToString();
            var sort = request.Query["sort"].ToString();
            return Results.Ok(service.GetPlayers(
                take,
                string.IsNullOrWhiteSpace(name) ? null : name,
                string.IsNullOrWhiteSpace(sort) ? null : sort));
        });
        app.MapPost("/runtime/players/kick", async (HttpRequest request, GameAdminPlayerService service) =>
        {
            var payload = await request.ReadFromJsonAsync<GameServerAdminPlayerKickRequestDto>();
            if (payload is null)
            {
                return Results.BadRequest(new GameServerAdminPlayerKickResultDto
                {
                    Success = false,
                    RequestedAtUtc = DateTimeOffset.UtcNow,
                    Summary = "请求体不能为空。",
                    Reason = "请求体不能为空。"
                });
            }

            var result = service.Kick(payload);
            return result.Success ? Results.Ok(result) : Results.BadRequest(result);
        });
        app.MapGet("/runtime/robots", (HttpRequest request, GameAdminRobotService service) =>
        {
            var name = request.Query["name"].ToString();
            return Results.Ok(service.GetRobots(string.IsNullOrWhiteSpace(name) ? null : name));
        });
        app.MapGet("/runtime/robots/host-overview", (GameAdminRobotService service) =>
            Results.Ok(service.GetHostOverview()));
        app.MapGet("/runtime/robots/events", (HttpRequest request, GameAdminRobotEventBuffer buffer) =>
        {
            var take = TryParsePositiveInt(request.Query["take"], 200);
            var afterSequence = TryParseNullableLong(request.Query["afterSequence"]);
            var characterName = request.Query["characterName"].ToString();
            var typeName = request.Query["type"].ToString();
            return Results.Ok(buffer.GetRecent(
                take,
                afterSequence,
                string.IsNullOrWhiteSpace(characterName) ? null : characterName,
                string.IsNullOrWhiteSpace(typeName) ? null : typeName));
        });
        app.MapGet("/runtime/robots/tasks", (HttpRequest request, GameAdminRobotTaskTracker taskTracker) =>
        {
            var take = TryParsePositiveInt(request.Query["take"], 100);
            var status = request.Query["status"].ToString();
            var action = request.Query["action"].ToString();
            return Results.Ok(taskTracker.GetRecent(
                take,
                string.IsNullOrWhiteSpace(status) ? null : status,
                string.IsNullOrWhiteSpace(action) ? null : action));
        });
        app.MapPost("/runtime/robots/tasks/{taskId}/cancel", async (string taskId, HttpRequest request, GameAdminRobotTaskTracker taskTracker, CancellationToken cancellationToken) =>
        {
            var payload = await request.ReadFromJsonAsync<GameServerAdminRobotTaskCancelRequestDto>(cancellationToken: cancellationToken)
                ?? new GameServerAdminRobotTaskCancelRequestDto();
            var requestedTaskId = string.IsNullOrWhiteSpace(payload.TaskId) ? taskId : payload.TaskId;
            var result = taskTracker.RequestCancel(requestedTaskId, payload.RequestedBy, payload.Reason);
            GameAdminRobotEventBuffer.Record(
                "服务端任务事件",
                "任务取消",
                result.Success ? "CancelRequested" : "CancelRejected",
                string.IsNullOrWhiteSpace(result.TaskId) ? requestedTaskId : result.TaskId,
                result.Summary,
                "任务ID: " + (string.IsNullOrWhiteSpace(result.TaskId) ? requestedTaskId : result.TaskId) + "；原因: " + result.Reason,
                source: "GameSvr",
                severity: result.Success ? "警告" : "错误",
                target: "RobotControlTask:" + (string.IsNullOrWhiteSpace(result.TaskId) ? requestedTaskId : result.TaskId));
            return result.Success ? Results.Ok(result) : Results.BadRequest(result);
        });
        app.MapPost("/runtime/robots/tasks/{taskId}/rollback", async (string taskId, HttpRequest request, GameAdminRobotControlService service, CancellationToken cancellationToken) =>
        {
            var payload = await request.ReadFromJsonAsync<GameServerAdminRobotTaskRollbackRequestDto>(cancellationToken: cancellationToken)
                ?? new GameServerAdminRobotTaskRollbackRequestDto();
            var requestedTaskId = string.IsNullOrWhiteSpace(payload.TaskId) ? taskId : payload.TaskId;
            var result = service.EnqueueRollbackTask(requestedTaskId, payload.RequestedBy, payload.Reason);
            GameAdminRobotEventBuffer.Record(
                "服务端任务事件",
                "业务回滚",
                result.Success ? "RollbackQueued" : "RollbackRejected",
                string.IsNullOrWhiteSpace(result.SourceTaskId) ? requestedTaskId : result.SourceTaskId,
                result.Summary,
                "来源任务ID: " + (string.IsNullOrWhiteSpace(result.SourceTaskId) ? requestedTaskId : result.SourceTaskId) + "；回滚任务ID: " + result.TaskId + "；原因: " + result.Reason,
                source: "GameSvr",
                severity: result.Success ? "警告" : "错误",
                target: "RobotControlTaskRollback:" + (string.IsNullOrWhiteSpace(result.SourceTaskId) ? requestedTaskId : result.SourceTaskId));
            return result.Success ? Results.Ok(result) : Results.BadRequest(result);
        });
        app.MapGet("/runtime/robots/{characterName}/detail", (string characterName, GameAdminRobotService service) =>
            Results.Ok(service.GetRobotDetail(characterName)));
        app.MapPost("/runtime/robots/inventory/items", async (HttpRequest request, GameAdminRobotInventoryService service, CancellationToken cancellationToken) =>
        {
            var payload = await request.ReadFromJsonAsync<GameServerAdminRobotInventoryAddRequestDto>(cancellationToken: cancellationToken);
            if (payload is null)
            {
                return Results.BadRequest(new GameServerAdminRobotInventoryMutationResultDto
                {
                    Success = false,
                    AppliedAtUtc = DateTimeOffset.UtcNow,
                    Summary = "请求体不能为空。",
                    Reason = "请求体不能为空。"
                });
            }

            var result = service.AddBagItem(payload);
            return result.Success ? Results.Ok(result) : Results.BadRequest(result);
        });
        app.MapPut("/runtime/robots/inventory/items", async (HttpRequest request, GameAdminRobotInventoryService service, CancellationToken cancellationToken) =>
        {
            var payload = await request.ReadFromJsonAsync<GameServerAdminRobotInventoryUpdateRequestDto>(cancellationToken: cancellationToken);
            if (payload is null)
            {
                return Results.BadRequest(new GameServerAdminRobotInventoryMutationResultDto
                {
                    Success = false,
                    AppliedAtUtc = DateTimeOffset.UtcNow,
                    Summary = "请求体不能为空。",
                    Reason = "请求体不能为空。"
                });
            }

            var result = service.UpdateItem(payload);
            return result.Success ? Results.Ok(result) : Results.BadRequest(result);
        });
        app.MapPost("/runtime/robots/inventory/items/delete", async (HttpRequest request, GameAdminRobotInventoryService service, CancellationToken cancellationToken) =>
        {
            var payload = await request.ReadFromJsonAsync<GameServerAdminRobotInventoryDeleteRequestDto>(cancellationToken: cancellationToken);
            if (payload is null)
            {
                return Results.BadRequest(new GameServerAdminRobotInventoryMutationResultDto
                {
                    Success = false,
                    AppliedAtUtc = DateTimeOffset.UtcNow,
                    Summary = "请求体不能为空。",
                    Reason = "请求体不能为空。"
                });
            }

            var result = service.DeleteItem(payload);
            return result.Success ? Results.Ok(result) : Results.BadRequest(result);
        });
        app.MapPost("/runtime/robots/inventory/items/equip", async (HttpRequest request, GameAdminRobotInventoryService service, CancellationToken cancellationToken) =>
        {
            var payload = await request.ReadFromJsonAsync<GameServerAdminRobotInventoryEquipRequestDto>(cancellationToken: cancellationToken);
            if (payload is null)
            {
                return Results.BadRequest(new GameServerAdminRobotInventoryMutationResultDto
                {
                    Success = false,
                    AppliedAtUtc = DateTimeOffset.UtcNow,
                    Summary = "请求体不能为空。",
                    Reason = "请求体不能为空。"
                });
            }

            var result = service.EquipBagItem(payload);
            return result.Success ? Results.Ok(result) : Results.BadRequest(result);
        });
        app.MapPost("/runtime/robots/inventory/items/unequip", async (HttpRequest request, GameAdminRobotInventoryService service, CancellationToken cancellationToken) =>
        {
            var payload = await request.ReadFromJsonAsync<GameServerAdminRobotInventoryUnequipRequestDto>(cancellationToken: cancellationToken);
            if (payload is null)
            {
                return Results.BadRequest(new GameServerAdminRobotInventoryMutationResultDto
                {
                    Success = false,
                    AppliedAtUtc = DateTimeOffset.UtcNow,
                    Summary = "请求体不能为空。",
                    Reason = "请求体不能为空。"
                });
            }

            var result = service.UnequipItem(payload);
            return result.Success ? Results.Ok(result) : Results.BadRequest(result);
        });
        app.MapPost("/runtime/robots/kick", async (HttpRequest request, GameAdminRobotControlService service, CancellationToken cancellationToken) =>
        {
            var payload = await request.ReadFromJsonAsync<GameServerAdminRobotKickRequestDto>(cancellationToken: cancellationToken);
            if (payload is null)
            {
                return Results.BadRequest(new GameServerAdminRobotKickResultDto
                {
                    Success = false,
                    Message = "请求体不能为空。"
                });
            }

            var result = service.EnqueueKick(payload.Target);
            return result.Success ? Results.Ok(result) : Results.BadRequest(result);
        });
        app.MapPost("/runtime/robots/start", async (HttpRequest request, GameAdminRobotControlService service, CancellationToken cancellationToken) =>
        {
            var payload = await request.ReadFromJsonAsync<GameServerAdminRobotStartRequestDto>(cancellationToken: cancellationToken);
            if (payload is null)
            {
                return Results.BadRequest(new GameServerAdminRobotStartResultDto
                {
                    Success = false,
                    Summary = "请求体不能为空。"
                });
            }

            var result = service.EnqueueStartConfiguredRobots(payload);
            return result.Success ? Results.Ok(result) : Results.BadRequest(result);
        });
        app.MapPost("/runtime/robots/reload-configs", async (HttpRequest request, GameAdminRobotControlService service, CancellationToken cancellationToken) =>
        {
            var payload = await request.ReadFromJsonAsync<GameServerAdminRobotConfigReloadRequestDto>(cancellationToken: cancellationToken);
            if (payload is null)
            {
                return Results.BadRequest(new GameServerAdminRobotConfigReloadResultDto
                {
                    Success = false,
                    Summary = "请求体不能为空。"
                });
            }

            var result = service.EnqueueReloadConfigs(payload.Target);
            return result.Success ? Results.Ok(result) : Results.BadRequest(result);
        });
        app.MapPost("/runtime/robots/state-snapshot", (GameAdminRobotControlService service, CancellationToken cancellationToken) =>
        {
            var result = service.EnqueueSaveRuntimeStateSnapshot();
            return result.Success ? Results.Ok(result) : Results.BadRequest(result);
        });
        app.MapPost("/runtime/robots/state-restore", async (HttpRequest request, GameAdminRobotControlService service, CancellationToken cancellationToken) =>
        {
            var payload = await request.ReadFromJsonAsync<GameServerAdminRobotStateRestoreRequestDto>(cancellationToken: cancellationToken);
            var result = service.EnqueueRestoreRuntimeStateSnapshot(payload);
            return result.Success ? Results.Ok(result) : Results.BadRequest(result);
        });
        app.MapPost("/runtime/announcements", async (HttpRequest request, GameAdminAnnouncementService service) =>
        {
            var payload = await request.ReadFromJsonAsync<GameServerAdminAnnouncementRequestDto>();
            if (payload is null)
            {
                return Results.BadRequest(new GameServerAdminAnnouncementResultDto
                {
                    Success = false,
                    SentAtUtc = DateTimeOffset.UtcNow,
                    Reason = "请求体不能为空。",
                    Summary = "请求体不能为空。"
                });
            }

            var result = service.Send(payload);
            return result.Success ? Results.Ok(result) : Results.BadRequest(result);
        });
        app.MapGet("/runtime/moderation", (GameAdminModerationService service) => Results.Ok(service.GetState()));
        app.MapPost("/runtime/moderation/actions", async (HttpRequest request, GameAdminModerationService service) =>
        {
            var payload = await request.ReadFromJsonAsync<GameServerAdminModerationActionRequestDto>();
            if (payload is null)
            {
                return Results.BadRequest(new GameServerAdminModerationActionResultDto
                {
                    Success = false,
                    AppliedAtUtc = DateTimeOffset.UtcNow,
                    Summary = "请求体不能为空。",
                    Reason = "请求体不能为空。"
                });
            }

            var result = service.Apply(payload);
            return result.Success ? Results.Ok(result) : Results.BadRequest(result);
        });
        app.MapPost("/runtime/mail-compensations", async (HttpRequest request, GameAdminMailCompensationService service) =>
        {
            var payload = await request.ReadFromJsonAsync<GameServerAdminMailCompensationRequestDto>();
            if (payload is null)
            {
                return Results.BadRequest(new GameServerAdminMailCompensationResultDto
                {
                    Success = false,
                    SentAtUtc = DateTimeOffset.UtcNow,
                    Summary = "请求体不能为空。",
                    Reason = "请求体不能为空。"
                });
            }

            var result = service.Send(payload);
            return result.Success ? Results.Ok(result) : Results.BadRequest(result);
        });
        app.MapGet("/runtime/mail-parcels", (HttpRequest request, GameAdminMailParcelService service) =>
        {
            var keyword = request.Query["keyword"].ToString();
            var take = TryParsePositiveInt(request.Query["take"], 100);
            return Results.Ok(service.GetPending(string.IsNullOrWhiteSpace(keyword) ? null : keyword, take));
        });
        app.MapGet("/runtime/shop-catalog", (HttpRequest request, GameAdminShopService service) =>
        {
            var keyword = request.Query["keyword"].ToString();
            var take = TryParsePositiveInt(request.Query["take"], 200);
            var classFilter = int.TryParse(request.Query["classId"], out var parsedClass) && parsedClass >= 0
                ? parsedClass
                : (int?)null;
            var giftOnly = bool.TryParse(request.Query["giftOnly"], out var parsedGiftOnly) && parsedGiftOnly;
            return Results.Ok(service.GetCatalog(
                string.IsNullOrWhiteSpace(keyword) ? null : keyword,
                classFilter,
                giftOnly,
                take));
        });
        app.MapGet("/runtime/maps", (HttpRequest request, GameAdminMapService service) =>
        {
            var name = request.Query["name"].ToString();
            return Results.Ok(service.GetMaps(string.IsNullOrWhiteSpace(name) ? null : name));
        });
        app.MapGet("/runtime/npcs", (HttpRequest request, GameAdminNpcService service) =>
        {
            var name = request.Query["name"].ToString();
            return Results.Ok(service.GetNpcs(string.IsNullOrWhiteSpace(name) ? null : name));
        });
        app.MapGet("/runtime/monsters", (HttpRequest request, GameAdminMonsterService service) =>
        {
            var name = request.Query["name"].ToString();
            var map = request.Query["map"].ToString();
            return Results.Ok(service.GetMonsters(
                string.IsNullOrWhiteSpace(name) ? null : name,
                string.IsNullOrWhiteSpace(map) ? null : map));
        });
        app.MapGet("/runtime/dynamic-vars", (HttpRequest request, GameAdminDynamicVarService service) =>
        {
            var name = request.Query["name"].ToString();
            var take = TryParsePositiveInt(request.Query["take"], 200);
            return Results.Ok(service.GetGlobalVariables(string.IsNullOrWhiteSpace(name) ? null : name, take));
        });
        app.MapPut("/runtime/dynamic-vars", async (HttpRequest request, GameAdminDynamicVarService service) =>
        {
            var payload = await request.ReadFromJsonAsync<GameServerAdminDynamicVarUpsertRequestDto>();
            if (payload is null)
            {
                return Results.BadRequest(new GameServerAdminDynamicVarMutationResultDto
                {
                    Success = false,
                    Reason = "请求体不能为空。"
                });
            }

            var result = service.UpsertGlobalVariable(payload.Name, payload.Value);
            return result.Success ? Results.Ok(result) : Results.BadRequest(result);
        });
        app.MapDelete("/runtime/dynamic-vars/{name}", (string name, GameAdminDynamicVarService service) =>
        {
            var result = service.DeleteGlobalVariable(name);
            return result.Success ? Results.Ok(result) : Results.BadRequest(result);
        });
        app.MapGet("/runtime/map-vars/{mapName}", (string mapName, HttpRequest request, GameAdminDynamicVarService service) =>
        {
            var name = request.Query["name"].ToString();
            var take = TryParsePositiveInt(request.Query["take"], 200);
            return Results.Ok(service.GetMapVariables(mapName, string.IsNullOrWhiteSpace(name) ? null : name, take));
        });
        app.MapPut("/runtime/map-vars/{mapName}", async (string mapName, HttpRequest request, GameAdminDynamicVarService service) =>
        {
            var payload = await request.ReadFromJsonAsync<GameServerAdminDynamicVarUpsertRequestDto>();
            if (payload is null)
            {
                return Results.BadRequest(new GameServerAdminDynamicVarMutationResultDto
                {
                    Success = false,
                    Scope = "Map",
                    MapName = mapName,
                    Reason = "请求体不能为空。"
                });
            }

            var result = service.UpsertMapVariable(mapName, payload.Name, payload.Value);
            return result.Success ? Results.Ok(result) : Results.BadRequest(result);
        });
        app.MapDelete("/runtime/map-vars/{mapName}/{name}", (string mapName, string name, GameAdminDynamicVarService service) =>
        {
            var result = service.DeleteMapVariable(mapName, name);
            return result.Success ? Results.Ok(result) : Results.BadRequest(result);
        });
        app.MapGet("/runtime/player-vars/{characterName}", (string characterName, HttpRequest request, GameAdminDynamicVarService service) =>
        {
            var name = request.Query["name"].ToString();
            var take = TryParsePositiveInt(request.Query["take"], 200);
            return Results.Ok(service.GetPlayerVariables(characterName, string.IsNullOrWhiteSpace(name) ? null : name, take));
        });
        app.MapPut("/runtime/player-vars/{characterName}", async (string characterName, HttpRequest request, GameAdminDynamicVarService service) =>
        {
            var payload = await request.ReadFromJsonAsync<GameServerAdminDynamicVarUpsertRequestDto>();
            if (payload is null)
            {
                return Results.BadRequest(new GameServerAdminDynamicVarMutationResultDto
                {
                    Success = false,
                    Scope = "Player",
                    MapName = characterName,
                    Reason = "请求体不能为空。"
                });
            }

            var result = service.UpsertPlayerVariable(characterName, payload.Name, payload.Value);
            return result.Success ? Results.Ok(result) : Results.BadRequest(result);
        });
        app.MapDelete("/runtime/player-vars/{characterName}/{name}", (string characterName, string name, GameAdminDynamicVarService service) =>
        {
            var result = service.DeletePlayerVariable(characterName, name);
            return result.Success ? Results.Ok(result) : Results.BadRequest(result);
        });
        app.MapGet("/runtime/global-values/{group}", (string group, HttpRequest request, GameAdminGlobalValueService service) =>
        {
            var take = TryParsePositiveInt(request.Query["take"], 200);
            var index = int.TryParse(request.Query["index"], out var parsedIndex) ? parsedIndex : (int?)null;
            return Results.Ok(service.GetValues(group, take, index));
        });
        app.MapPut("/runtime/global-values/{group}", async (string group, HttpRequest request, GameAdminGlobalValueService service) =>
        {
            var payload = await request.ReadFromJsonAsync<GameServerAdminGlobalValueUpsertRequestDto>();
            if (payload is null)
            {
                return Results.BadRequest(new GameServerAdminGlobalValueMutationResultDto
                {
                    Success = false,
                    Group = group,
                    Reason = "请求体不能为空。"
                });
            }

            var result = service.UpsertValue(group, payload.Index, payload.Value);
            return result.Success ? Results.Ok(result) : Results.BadRequest(result);
        });
        try
        {
            await app.StartAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException)
        {
            Console.WriteLine("[GameAdmin] WARN 本机管理接口启动失败：" + ex.Message);
            await app.DisposeAsync();
            app = null;
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        if (app is null)
        {
            return;
        }

        await app.StopAsync(cancellationToken);
        await app.DisposeAsync();
        app = null;
    }

    private static bool IsLoopback(HttpContext context)
    {
        var remoteIp = context.Connection.RemoteIpAddress;
        return remoteIp is not null && System.Net.IPAddress.IsLoopback(remoteIp);
    }

    private static bool IsAuthorized(HttpContext context, string token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return false;
        }

        if (!context.Request.Headers.TryGetValue("Authorization", out var header))
        {
            return false;
        }

        var value = header.ToString();
        return value.Equals("Bearer " + token, StringComparison.Ordinal);
    }

    private static int TryParsePositiveInt(string value, int defaultValue)
    {
        return int.TryParse(value, out var parsed) && parsed > 0 ? parsed : defaultValue;
    }

    private static long? TryParseNullableLong(string value)
    {
        return long.TryParse(value, out var parsed) && parsed > 0 ? parsed : null;
    }
}
