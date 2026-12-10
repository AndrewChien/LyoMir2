using AdminContracts;
using AdminCore;
using AdminWeb.Components;
using AdminWeb.Hubs;
using AdminWeb;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Antiforgery;
using System.Security.Claims;
using System.Text.Json;

const string DefaultAdminWebUrl = "http://localhost:5089";

var builder = WebApplication.CreateBuilder(args);
if (!HasExplicitUrlBinding(builder.Configuration))
{
    builder.WebHost.UseUrls(DefaultAdminWebUrl);
}

builder.WebHost.UseStaticWebAssets();

var adminSection = builder.Configuration.GetSection("Admin");
var adminOptions = AdminProjectOptions.Create(
    builder.Environment.ContentRootPath,
    adminSection["ProjectRoot"],
    adminSection["BuildRoot"],
    adminSection["CatalogOutputPath"],
    adminSection["BackupRoot"],
    adminSection["AuditLogRoot"],
    adminSection["UserStorePath"],
    adminSection["BootstrapAdmin:UserName"],
    adminSection["BootstrapAdmin:Password"],
    adminSection["ManagementKey"],
    adminSection["AiApiKey"],
    adminSection.GetSection("AllowedServices").Get<string[]>());

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddSignalR();
builder.Services.AddHttpContextAccessor();
builder.Services.AddHttpClient();
builder.Services.AddTransient<AdminAuthenticatedHttpClientHandler>();
builder.Services.AddScoped(serviceProvider =>
{
    var navigationManager = serviceProvider.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>();
    var handler = serviceProvider.GetRequiredService<AdminAuthenticatedHttpClientHandler>();
    handler.InnerHandler = new HttpClientHandler();
    return new HttpClient(handler) { BaseAddress = new Uri(navigationManager.BaseUri) };
});
builder.Services.Configure<AdminGameServerLogStreamOptions>(builder.Configuration.GetSection("Admin:GameServerLogStream"));
builder.Services.PostConfigure<AdminGameServerLogStreamOptions>(options =>
{
    options.AdminApiTokenFilePath = GameServerAdminApiTokenFile.ResolveBuildRootTokenFilePath(adminOptions.BuildRoot);
});
builder.Services.Configure<AdminGameServerRuntimeProxyOptions>(builder.Configuration.GetSection("Admin:GameServerRuntime"));
builder.Services.PostConfigure<AdminGameServerRuntimeProxyOptions>(options =>
{
    options.AdminApiTokenFilePath = GameServerAdminApiTokenFile.ResolveBuildRootTokenFilePath(adminOptions.BuildRoot);
});
builder.Services.Configure<AdminRuntimeTuningProxyOptions>(builder.Configuration.GetSection("Admin:RuntimeTuning"));
builder.Services.PostConfigure<AdminRuntimeTuningProxyOptions>(options =>
{
    options.GameServerAdminTokenFilePath = GameServerAdminApiTokenFile.ResolveBuildRootTokenFilePath(adminOptions.BuildRoot);
    options.DatabaseServerAdminTokenFilePath = GameServerAdminApiTokenFile.ResolveBuildRootDatabaseTokenFilePath(adminOptions.BuildRoot);
});
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddAntiforgery(options =>
{
    options.FormFieldName = "__RequestVerificationToken";
    options.HeaderName = "X-CSRF-TOKEN";
});
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "LyoMir2.Admin";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.LoginPath = "/login";
        options.AccessDeniedPath = "/forbidden";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.Events.OnRedirectToLogin = context =>
        {
            if (context.Request.Path.StartsWithSegments("/api") || context.Request.Path.StartsWithSegments("/admin-hubs"))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            }

            context.Response.Redirect(context.RedirectUri);
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            if (context.Request.Path.StartsWithSegments("/api") || context.Request.Path.StartsWithSegments("/admin-hubs"))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            }

            context.Response.Redirect(context.RedirectUri);
            return Task.CompletedTask;
        };
    });
builder.Services.AddAuthorization(options =>
{
    foreach (var permission in AdminRoleCatalog.Permissions)
    {
        options.AddPolicy(permission.Name, policy => policy.RequireAuthenticatedUser());
    }
});
builder.Services.AddSingleton(adminOptions);
builder.Services.AddSingleton<IAdminFeatureCatalogService, AdminFeatureCatalogService>();
builder.Services.AddSingleton<IAdminStartupCheckService, AdminStartupCheckService>();
builder.Services.AddSingleton<IAdminServiceControlService, AdminServiceControlService>();
builder.Services.AddSingleton<NoOpAdminAuditService>();
builder.Services.AddSingleton<IAdminAuditSink>(serviceProvider => serviceProvider.GetRequiredService<NoOpAdminAuditService>());
builder.Services.AddSingleton<IAdminAuditLogReader>(serviceProvider => serviceProvider.GetRequiredService<NoOpAdminAuditService>());
builder.Services.AddSingleton<IAdminAuditLogMaintenance>(serviceProvider => serviceProvider.GetRequiredService<NoOpAdminAuditService>());
builder.Services.AddSingleton<AdminLogStreamBuffer>();
builder.Services.AddSingleton<IAdminSensitiveActionService, InMemoryAdminSensitiveActionService>();
builder.Services.AddSingleton<IAdminLocalApiTokenService, InMemoryAdminLocalApiTokenService>();
builder.Services.AddSingleton<IAdminBackupService, FileAdminBackupService>();
builder.Services.AddSingleton<IAdminBackupHistoryReader, FileAdminBackupHistoryReader>();
builder.Services.AddSingleton<IAdminRuntimeSnapshotService, FileAdminRuntimeSnapshotService>();
builder.Services.AddSingleton<IAdminRobotModuleService, AdminRobotModuleService>();
builder.Services.AddSingleton<IAdminRobotOperationRetryQueueService, AdminRobotOperationRetryQueueService>();
builder.Services.AddSingleton<IAdminRobotLogArchiveService, AdminRobotLogArchiveService>();
builder.Services.AddSingleton<IAdminEnvirManagementService, AdminEnvirManagementService>();
builder.Services.AddSingleton<IAdminConfigBackupService, AdminConfigBackupService>();
builder.Services.AddSingleton<IAdminConfigRestoreService, AdminConfigRestoreService>();
builder.Services.AddSingleton<IAdminDatabaseBackupService, AdminDatabaseBackupService>();
builder.Services.AddSingleton<IAdminDatabaseCrudService, AdminDatabaseCrudService>();
builder.Services.AddSingleton<IAdminAccountManagementService, AdminAccountManagementService>();
builder.Services.AddSingleton<IAdminCharacterManagementService, AdminCharacterManagementService>();
builder.Services.AddSingleton<IAdminHeroManagementService, AdminHeroManagementService>();
builder.Services.AddSingleton<IAdminGuildSocialService, AdminGuildSocialService>();
builder.Services.AddSingleton<IAdminRuntimeConfigService, AdminRuntimeConfigService>();
builder.Services.AddSingleton<IAdminLocalUserStore, JsonAdminLocalUserStore>();
builder.Services.AddSingleton<IAdminSecretService, JsonAdminSecretService>();
builder.Services.AddSingleton<AdminLogHubBroadcaster>();
builder.Services.AddSingleton<GameServerRuntimeProxyService>();
builder.Services.AddSingleton<RuntimeTuningProxyService>();
builder.Services.AddHostedService<GameServerLogStreamHostedService>();
builder.Services.AddHostedService<RobotOperationRetryHostedService>();

var app = builder.Build();

if (args.Any(arg => arg.Equals("--generate-admin-feature-catalog", StringComparison.OrdinalIgnoreCase)))
{
    var catalogService = app.Services.GetRequiredService<IAdminFeatureCatalogService>();
    var auditSink = app.Services.GetRequiredService<IAdminAuditSink>();
    var catalog = await catalogService.GenerateAsync();
    await AdminFeatureCatalogService.SaveSnapshotAsync(catalog, adminOptions.CatalogOutputPath);
    await auditSink.AppendAsync(new AdminAuditRecordDto
    {
        OccurredAtUtc = DateTimeOffset.UtcNow,
        Actor = "AdminWeb",
        Action = "GenerateAdminFeatureCatalog",
        Target = adminOptions.CatalogOutputPath,
        Result = "Success",
        Detail = "配置 " + catalog.Summary.ConfigurationOptionCount + " 项，命令 " + catalog.Summary.CommandCount + " 项"
    });
    Console.WriteLine("AdminFeatureCatalog 已生成: " + adminOptions.CatalogOutputPath);
    return;
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();
app.MapHub<AdminLogHub>("/admin-hubs/logs")
    .RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapGet("/api/admin/catalog", async (IAdminFeatureCatalogService catalogService, CancellationToken cancellationToken) =>
    await catalogService.GenerateAsync(cancellationToken))
    .RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapGet("/api/admin/self-check", async (IAdminStartupCheckService checkService, CancellationToken cancellationToken) =>
    await checkService.CheckAsync(cancellationToken))
    .RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapGet("/api/admin/services", async (IAdminServiceControlService serviceControl, CancellationToken cancellationToken) =>
    await serviceControl.GetOverviewAsync(cancellationToken))
    .RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapPost("/api/admin/services/start", async (HttpContext httpContext, IAdminServiceControlService serviceControl, AdminServiceControlRequestDto request, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await serviceControl.StartAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "service_start_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.ServiceControl);
app.MapPost("/api/admin/services/start-all", async (HttpContext httpContext, IAdminServiceControlService serviceControl, AdminServiceBulkControlRequestDto request, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await serviceControl.StartAllAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "service_start_all_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.ServiceControl);
app.MapPost("/api/admin/services/stop", async (HttpContext httpContext, IAdminServiceControlService serviceControl, AdminServiceControlRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.ServiceForceStop,
            BuildServiceControlTarget(request.ServiceKey),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "服务停止确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await serviceControl.StopAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "service_stop_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.ServiceControl);
app.MapPost("/api/admin/services/stop-all", async (HttpContext httpContext, IAdminServiceControlService serviceControl, AdminServiceBulkControlRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.ServiceForceStop,
            BuildServiceBulkControlTarget(),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "一键停止确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await serviceControl.StopAllAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "service_stop_all_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.ServiceControl);
app.MapGet("/api/admin/runtime-configs", async (IAdminRuntimeConfigService runtimeConfigService, CancellationToken cancellationToken) =>
    await runtimeConfigService.GetOverviewAsync(cancellationToken))
    .RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapPost("/api/admin/runtime-configs/preview", async (IAdminRuntimeConfigService runtimeConfigService, AdminRuntimeConfigPreviewRequestDto request, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await runtimeConfigService.PreviewAsync(request, cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "runtime_config_preview_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapPost("/api/admin/runtime-configs/save", async (HttpContext httpContext, IAdminRuntimeConfigService runtimeConfigService, AdminRuntimeConfigPreviewRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.ConfigWrite,
            BuildRuntimeConfigTarget(request.ModuleKey),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "配置保存确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await runtimeConfigService.SaveAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "runtime_config_save_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapPost("/api/admin/runtime-configs/database-connection/preview", async (IAdminRuntimeConfigService runtimeConfigService, AdminRuntimeDatabaseConnectionPreviewRequestDto request, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await runtimeConfigService.PreviewDatabaseConnectionAsync(request, cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "runtime_database_connection_preview_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapPost("/api/admin/runtime-configs/database-connection/save", async (HttpContext httpContext, IAdminRuntimeConfigService runtimeConfigService, AdminRuntimeDatabaseConnectionPreviewRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.ConfigWrite,
            BuildRuntimeDatabaseConnectionTarget(request.ModuleKey),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "数据库连接保存确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await runtimeConfigService.SaveDatabaseConnectionAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "runtime_database_connection_save_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapGet("/api/admin/envir/files/document", async (IAdminEnvirManagementService envirService, string path, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await envirService.ReadDocumentAsync(path, cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or DirectoryNotFoundException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "envir_document_read_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapPost("/api/admin/envir/files/save-preview", async (IAdminEnvirManagementService envirService, AdminEnvirSavePreviewRequestDto request, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await envirService.PreviewSaveAsync(request, cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or DirectoryNotFoundException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "envir_save_preview_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapPost("/api/admin/envir/files/save", async (HttpContext httpContext, IAdminEnvirManagementService envirService, AdminEnvirSaveRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.ConfigWrite,
            BuildEnvirTextSaveTarget(request.RelativePath),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "Envir 配置保存确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await envirService.SaveAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or DirectoryNotFoundException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "envir_save_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapPost("/api/admin/envir/files/debug-script", async (HttpContext httpContext, IAdminEnvirManagementService envirService, AdminEnvirScriptDebugRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.ConfigWrite,
            BuildEnvirScriptDebugTarget(request.RelativePath),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "Envir 脚本调试确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await envirService.DebugScriptAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or DirectoryNotFoundException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "envir_script_debug_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapGet("/api/admin/envir/files/debug-script/history", async (IAdminAuditLogReader auditLogReader, string? relativePath, int? take, CancellationToken cancellationToken) =>
    await BuildEnvirScriptDebugHistoryAsync(auditLogReader, relativePath, take, cancellationToken))
    .RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapPost("/api/admin/envir/files/rename", async (HttpContext httpContext, IAdminEnvirManagementService envirService, AdminEnvirRenameRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.ConfigWrite,
            BuildEnvirResourceRenameTarget(request.RelativePath, request.NewFileName),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "Envir 资源重命名确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await envirService.RenameResourceAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or DirectoryNotFoundException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "envir_resource_rename_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapPost("/api/admin/envir/files/delete", async (HttpContext httpContext, IAdminEnvirManagementService envirService, AdminEnvirDeleteRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.ConfigWrite,
            BuildEnvirResourceDeleteTarget(request.RelativePath),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "Envir 资源删除确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await envirService.DeleteResourceAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or DirectoryNotFoundException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "envir_resource_delete_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapPost("/api/admin/envir/files/import-preview", async (IAdminEnvirManagementService envirService, AdminEnvirImportPreviewRequestDto request, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await envirService.PreviewImportAsync(request, cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or DirectoryNotFoundException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "envir_import_preview_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapPost("/api/admin/envir/files/import", async (HttpContext httpContext, IAdminEnvirManagementService envirService, AdminEnvirImportApplyRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var fileNames = request.Files?.Select(file => file.FileName).ToArray() ?? Array.Empty<string>();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.ConfigWrite,
            BuildEnvirImportTarget(request.TargetDirectory, fileNames),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "Envir 批量导入确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await envirService.ImportAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or DirectoryNotFoundException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "envir_import_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapGet("/api/admin/security/me", (ClaimsPrincipal user) =>
{
    return new AdminAuthenticatedUserDto
    {
        UserName = user.Identity?.Name ?? string.Empty,
        Source = GetAuthenticationSource(user),
        Roles = [AdminRoleNames.Gm],
        Permissions = AdminRoleCatalog.ResolvePermissions([AdminRoleNames.Gm])
    };
}).RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapGet("/api/admin/security/overview", async (IAdminLocalUserStore userStore, CancellationToken cancellationToken) =>
    await userStore.GetOverviewAsync(cancellationToken))
    .RequireAuthorization(AdminPermissionNames.SecurityManage);
app.MapPost("/api/admin/security/game-account-admins", async (HttpContext httpContext, IAdminLocalUserStore userStore, IAdminAuditSink auditSink, AdminGameAccountAdminAuthorizeRequestDto request, CancellationToken cancellationToken) =>
{
    await ValueTask.CompletedTask;
    return Results.Json(new
    {
        error = "game_account_admin_disabled",
        message = "GM 单一后台模式不再支持游戏账号进入后台，请使用本地 GM 登录账号。"
    }, statusCode: StatusCodes.Status410Gone);
})
    .RequireAuthorization(AdminPermissionNames.SecurityManage);
app.MapPost("/api/admin/security/game-account-admins/status", async (HttpContext httpContext, IAdminLocalUserStore userStore, IAdminAuditSink auditSink, AdminGameAccountAdminStatusRequestDto request, CancellationToken cancellationToken) =>
{
    await ValueTask.CompletedTask;
    return Results.Json(new
    {
        error = "game_account_admin_disabled",
        message = "GM 单一后台模式不再维护游戏账号后台入口状态。"
    }, statusCode: StatusCodes.Status410Gone);
})
    .RequireAuthorization(AdminPermissionNames.SecurityManage);
app.MapGet("/api/admin/audit/recent", async (IAdminAuditLogReader auditLogReader, int? take, CancellationToken cancellationToken) =>
    await auditLogReader.GetRecentAsync(take ?? 100, cancellationToken))
    .RequireAuthorization(AdminPermissionNames.AuditRead);
app.MapGet("/api/admin/operation-approvals", async (
    string? source,
    string? status,
    string? result,
    string? keyword,
    DateTimeOffset? fromUtc,
    DateTimeOffset? toUtc,
    int? take,
    CancellationToken cancellationToken) =>
{
    await ValueTask.CompletedTask;
    return Results.Json(new
    {
        error = "operation_approvals_removed",
        message = "GM 单一后台模式不再使用旧流程页。"
    }, statusCode: StatusCodes.Status410Gone);
})
    .RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapPost("/api/admin/operation-approvals", async (
    HttpContext httpContext,
    AdminOperationApprovalUpdateRequestDto request,
    CancellationToken cancellationToken) =>
{
    await ValueTask.CompletedTask;
    return Results.Json(new
    {
        error = "operation_approvals_removed",
        message = "GM 单一后台模式不再保存旧流程状态。"
    }, statusCode: StatusCodes.Status410Gone);
})
    .RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapPost("/api/admin/audit/backup", async (CancellationToken cancellationToken) =>
{
    await ValueTask.CompletedTask;
    cancellationToken.ThrowIfCancellationRequested();
    return Results.Json(new
    {
        error = "audit_disabled",
        message = "GM 单一后台模式已停用结果区，不再提供旧备份。"
    }, statusCode: StatusCodes.Status410Gone);
})
    .RequireAuthorization(AdminPermissionNames.BackupRestore);
app.MapPost("/api/admin/audit/restore/preview", async (CancellationToken cancellationToken) =>
{
    await ValueTask.CompletedTask;
    cancellationToken.ThrowIfCancellationRequested();
    return Results.Json(new
    {
        error = "audit_disabled",
        message = "GM 单一后台模式已停用结果区，不再提供记录恢复。"
    }, statusCode: StatusCodes.Status410Gone);
})
    .RequireAuthorization(AdminPermissionNames.BackupRestore);
app.MapPost("/api/admin/audit/restore", async (CancellationToken cancellationToken) =>
{
    await ValueTask.CompletedTask;
    cancellationToken.ThrowIfCancellationRequested();
    return Results.Json(new
    {
        error = "audit_disabled",
        message = "GM 单一后台模式已停用结果区，没有执行记录恢复。"
    }, statusCode: StatusCodes.Status410Gone);
})
    .RequireAuthorization(AdminPermissionNames.BackupRestore);
app.MapPost("/api/admin/backups/robot-configs", async (HttpContext httpContext, IAdminConfigBackupService backupService, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.BackupRestore,
            "RobotConfigs",
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "敏感操作确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await backupService.BackupRobotConfigsAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            cancellationToken));
    }
    catch (Exception ex) when (ex is InvalidOperationException or FileNotFoundException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "robot_config_backup_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.BackupRestore);
app.MapPost("/api/admin/backups/runtime-configs", async (HttpContext httpContext, IAdminConfigBackupService backupService, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.BackupRestore,
            "RuntimeConfigs",
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "敏感操作确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await backupService.BackupRuntimeConfigsAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            cancellationToken));
    }
    catch (Exception ex) when (ex is InvalidOperationException or FileNotFoundException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "runtime_config_backup_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.BackupRestore);
app.MapPost("/api/admin/backups/admin-security-config", async (HttpContext httpContext, IAdminConfigBackupService backupService, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.BackupRestore,
            "AdminSecurityConfig",
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "敏感操作确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await backupService.BackupAdminSecurityConfigAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            cancellationToken));
    }
    catch (Exception ex) when (ex is InvalidOperationException or FileNotFoundException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "admin_security_config_backup_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.BackupRestore);
app.MapPost("/api/admin/backups/envir-configs", async (HttpContext httpContext, IAdminConfigBackupService backupService, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.BackupRestore,
            "EnvirConfigs",
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "敏感操作确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await backupService.BackupEnvirConfigsAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            cancellationToken));
    }
    catch (Exception ex) when (ex is InvalidOperationException or FileNotFoundException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "envir_config_backup_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.BackupRestore);
app.MapPost("/api/admin/backups/config-restore/preview", async (IAdminConfigRestoreService restoreService, AdminConfigRestorePreviewRequestDto request, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await restoreService.PreviewAsync(request, cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "config_restore_preview_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.BackupRestore);
app.MapPost("/api/admin/backups/config-restore/batch-preview", async (IAdminConfigRestoreService restoreService, AdminConfigRestoreBatchPreviewRequestDto request, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await restoreService.PreviewBatchAsync(request, cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "config_batch_restore_preview_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.BackupRestore);
app.MapPost("/api/admin/backups/config-restore", async (HttpContext httpContext, IAdminConfigRestoreService restoreService, AdminConfigRestoreApplyRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.BackupRestore,
            "ConfigRestore:" + request.SourcePath,
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "配置恢复确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await restoreService.RestoreAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "config_restore_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.BackupRestore);
app.MapPost("/api/admin/backups/config-restore/batch", async (HttpContext httpContext, IAdminConfigRestoreService restoreService, AdminConfigRestoreBatchApplyRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.BackupRestore,
            "ConfigRestoreBatch:" + request.ModuleName + ":" + request.BatchName,
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "配置批次恢复确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await restoreService.RestoreBatchAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "config_batch_restore_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.BackupRestore);
app.MapPost("/api/admin/backups/sqlite-database", async (HttpContext httpContext, IAdminDatabaseBackupService backupService, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.BackupRestore,
            "SqliteDatabase",
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "敏感操作确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await backupService.BackupSqliteDatabaseAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            cancellationToken));
    }
    catch (Exception ex) when (ex is InvalidOperationException or FileNotFoundException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "sqlite_database_backup_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.BackupRestore);
app.MapPost("/api/admin/backups/mysql-database", async (HttpContext httpContext, IAdminDatabaseBackupService backupService, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.BackupRestore,
            "MySqlDatabase",
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "敏感操作确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await backupService.BackupMySqlDatabaseAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            cancellationToken));
    }
    catch (Exception ex) when (ex is InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "mysql_database_backup_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.BackupRestore);
app.MapPost("/api/admin/backups/database-tables", async (HttpContext httpContext, IAdminDatabaseBackupService backupService, AdminDatabaseTableBackupRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.BackupRestore,
            BuildDatabaseTableBackupTarget(request.Provider, request.TableNames),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "敏感操作确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await backupService.BackupDatabaseTablesAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "database_table_backup_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.BackupRestore);
app.MapPost("/api/admin/backups/database-condition", async (HttpContext httpContext, IAdminDatabaseBackupService backupService, AdminDatabaseConditionalBackupRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.BackupRestore,
            BuildDatabaseConditionalBackupTarget(request.Provider, request.ConditionKind, request.Value),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "敏感操作确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await backupService.BackupDatabaseByConditionAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "database_condition_backup_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.BackupRestore);
app.MapPost("/api/admin/backups/database-restore/drill", async (HttpContext httpContext, IAdminDatabaseBackupService backupService, AdminDatabaseRestoreDrillRequestDto request, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await backupService.DrillDatabaseRestoreAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "database_restore_drill_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.BackupRestore);
app.MapPost("/api/admin/backups/database-restore", async (HttpContext httpContext, IAdminDatabaseBackupService backupService, AdminDatabaseRestoreApplyRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.BackupRestore,
            BuildDatabaseRestoreTarget(request.BackupPath),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "数据库恢复确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await backupService.RestoreDatabaseAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "database_restore_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.BackupRestore);
app.MapGet("/api/admin/database/overview", async (IAdminDatabaseCrudService databaseService, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await databaseService.GetOverviewAsync(cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "database_overview_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapPost("/api/admin/database/rows/query", async (IAdminDatabaseCrudService databaseService, AdminDatabaseTableRowsRequestDto request, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await databaseService.GetRowsAsync(request, cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "database_rows_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapPost("/api/admin/database/rows", async (HttpContext httpContext, IAdminDatabaseCrudService databaseService, AdminDatabaseRowMutationRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.DatabaseBulkWrite,
            BuildDatabaseCrudTarget("Insert", request.Provider, request.TableName, request.Key),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "数据库新增确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await databaseService.InsertRowAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "database_insert_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.DatabaseWrite);
app.MapPut("/api/admin/database/rows", async (HttpContext httpContext, IAdminDatabaseCrudService databaseService, AdminDatabaseRowMutationRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.DatabaseBulkWrite,
            BuildDatabaseCrudTarget("Update", request.Provider, request.TableName, request.Key),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "数据库更新确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await databaseService.UpdateRowAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "database_update_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.DatabaseWrite);
app.MapPost("/api/admin/database/rows/delete", async (HttpContext httpContext, IAdminDatabaseCrudService databaseService, AdminDatabaseRowDeleteRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.DatabaseBulkWrite,
            BuildDatabaseCrudTarget("Delete", request.Provider, request.TableName, request.Key),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "数据库删除确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await databaseService.DeleteRowAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "database_delete_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.DatabaseWrite);
app.MapGet("/api/admin/accounts", async (IAdminAccountManagementService accountService, string? keyword, string? status, int? take, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await accountService.SearchAccountsAsync(keyword, status, take, cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "account_search_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapGet("/api/admin/accounts/{account}", async (IAdminAccountManagementService accountService, string account, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await accountService.GetAccountAsync(account, cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "account_detail_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapPost("/api/admin/accounts/{account}/status", async (HttpContext httpContext, IAdminAccountManagementService accountService, string account, AdminAccountStatusChangeRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.DatabaseBulkWrite,
            BuildAccountOperationTarget("Status", account),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "账号状态变更确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await accountService.ChangeStatusAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            account,
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "account_status_change_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.DatabaseWrite);
app.MapPost("/api/admin/accounts/{account}/password", async (HttpContext httpContext, IAdminAccountManagementService accountService, string account, AdminAccountPasswordChangeRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.DatabaseBulkWrite,
            BuildAccountOperationTarget("Password", account),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "账号改密确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await accountService.ChangePasswordAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            account,
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "account_password_change_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.DatabaseWrite);
app.MapPost("/api/admin/accounts/{account}/remark", async (HttpContext httpContext, IAdminAccountManagementService accountService, string account, AdminAccountRemarkRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.DatabaseBulkWrite,
            BuildAccountOperationTarget("Remark", account),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "账号备注确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await accountService.AddRemarkAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            account,
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "account_remark_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.DatabaseWrite);
app.MapGet("/api/admin/characters", async (IAdminCharacterManagementService characterService, string? keyword, string? status, int? take, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await characterService.SearchCharactersAsync(keyword, status, take, cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "character_search_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapGet("/api/admin/characters/{characterId:long}", async (IAdminCharacterManagementService characterService, long characterId, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await characterService.GetCharacterAsync(characterId, cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "character_detail_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapGet("/api/admin/characters/{characterId:long}/recovery-packages", async (IAdminCharacterManagementService characterService, long characterId, int? take, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await characterService.GetRecoveryPackagesAsync(characterId, take, cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "character_recovery_packages_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapPost("/api/admin/characters/{characterId:long}/recovery-packages/preview", async (IAdminCharacterManagementService characterService, long characterId, AdminCharacterRecoveryPreviewRequestDto request, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await characterService.PreviewRecoveryPackageAsync(characterId, request, cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "character_recovery_preview_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapPost("/api/admin/characters/{characterId:long}/recovery-packages/restore", async (HttpContext httpContext, IAdminCharacterManagementService characterService, long characterId, AdminCharacterRecoveryApplyRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.BackupRestore,
            BuildCharacterOperationTarget("RecoveryRestore", characterId),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "角色恢复包回滚确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await characterService.RestoreRecoveryPackageAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            characterId,
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "character_recovery_restore_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.BackupRestore);
app.MapGet("/api/admin/heroes", async (IAdminHeroManagementService heroService, string? keyword, string? status, int? take, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await heroService.SearchHeroesAsync(keyword, status, take, cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "hero_search_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapGet("/api/admin/heroes/{heroId:long}", async (IAdminHeroManagementService heroService, long heroId, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await heroService.GetHeroAsync(heroId, cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "hero_detail_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapGet("/api/admin/heroes/{heroId:long}/recovery-packages", async (IAdminHeroManagementService heroService, long heroId, int? take, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await heroService.GetRecoveryPackagesAsync(heroId, take, cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "hero_recovery_packages_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapPost("/api/admin/heroes/{heroId:long}/recovery-packages/preview", async (IAdminHeroManagementService heroService, long heroId, AdminHeroRecoveryPreviewRequestDto request, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await heroService.PreviewRecoveryPackageAsync(heroId, request, cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "hero_recovery_preview_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapPost("/api/admin/heroes/{heroId:long}/recovery-packages/restore", async (HttpContext httpContext, IAdminHeroManagementService heroService, long heroId, AdminHeroRecoveryApplyRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.BackupRestore,
            BuildHeroOperationTarget("RecoveryRestore", heroId),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "英雄状态恢复确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await heroService.RestoreRecoveryPackageAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            heroId,
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "hero_recovery_restore_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.BackupRestore);
app.MapPost("/api/admin/heroes/{heroId:long}/status", async (HttpContext httpContext, IAdminHeroManagementService heroService, long heroId, AdminHeroStatusChangeRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.DatabaseBulkWrite,
            BuildHeroOperationTarget("Status", heroId),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "英雄状态变更确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await heroService.ChangeStatusAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            heroId,
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "hero_status_change_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.DatabaseWrite);
app.MapPost("/api/admin/heroes/{heroId:long}/recall", async (HttpContext httpContext, IAdminHeroManagementService heroService, long heroId, AdminHeroRecallRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.DatabaseBulkWrite,
            BuildHeroOperationTarget("Recall", heroId),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "英雄召回确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await heroService.RecallAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            heroId,
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "hero_recall_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.DatabaseWrite);
app.MapPost("/api/admin/heroes/{heroId:long}/delete", async (HttpContext httpContext, IAdminHeroManagementService heroService, long heroId, AdminHeroDeleteRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.DatabaseBulkWrite,
            BuildHeroOperationTarget("Delete", heroId),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "英雄删除确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await heroService.DeleteAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            heroId,
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "hero_delete_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.DatabaseWrite);
app.MapPost("/api/admin/heroes/{heroId:long}/skills", async (HttpContext httpContext, IAdminHeroManagementService heroService, long heroId, AdminHeroSkillUpdateRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.DatabaseBulkWrite,
            BuildHeroOperationTarget("Skill", heroId),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "英雄技能调整确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await heroService.UpdateSkillAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            heroId,
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "hero_skill_update_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.DatabaseWrite);
app.MapPost("/api/admin/heroes/{heroId:long}/skills/add", async (HttpContext httpContext, IAdminHeroManagementService heroService, long heroId, AdminHeroSkillAddRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.DatabaseBulkWrite,
            BuildHeroOperationTarget("SkillAdd", heroId),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "英雄技能新增确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await heroService.AddSkillAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            heroId,
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "hero_skill_add_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.DatabaseWrite);
app.MapPost("/api/admin/heroes/{heroId:long}/skills/delete", async (HttpContext httpContext, IAdminHeroManagementService heroService, long heroId, AdminHeroSkillDeleteRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.DatabaseBulkWrite,
            BuildHeroOperationTarget("SkillDelete", heroId),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "英雄技能删除确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await heroService.DeleteSkillAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            heroId,
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "hero_skill_delete_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.DatabaseWrite);
app.MapPost("/api/admin/heroes/{heroId:long}/skills/replace", async (HttpContext httpContext, IAdminHeroManagementService heroService, long heroId, AdminHeroSkillReplaceRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.DatabaseBulkWrite,
            BuildHeroOperationTarget("SkillReplace", heroId),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "英雄技能编号替换确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await heroService.ReplaceSkillAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            heroId,
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "hero_skill_replace_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.DatabaseWrite);
app.MapPost("/api/admin/heroes/{heroId:long}/items/delete", async (HttpContext httpContext, IAdminHeroManagementService heroService, long heroId, AdminHeroItemDeleteRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.DatabaseBulkWrite,
            BuildHeroOperationTarget("ItemDelete", heroId),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "英雄物品删除确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await heroService.DeleteItemAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            heroId,
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "hero_item_delete_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.DatabaseWrite);
app.MapPost("/api/admin/heroes/{heroId:long}/items/add", async (HttpContext httpContext, IAdminHeroManagementService heroService, long heroId, AdminHeroItemAddRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.DatabaseBulkWrite,
            BuildHeroOperationTarget("ItemAdd", heroId),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "英雄物品新增确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await heroService.AddItemAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            heroId,
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "hero_item_add_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.DatabaseWrite);
app.MapPost("/api/admin/heroes/{heroId:long}/items", async (HttpContext httpContext, IAdminHeroManagementService heroService, long heroId, AdminHeroItemUpdateRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.DatabaseBulkWrite,
            BuildHeroOperationTarget("ItemUpdate", heroId),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "英雄物品编辑确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await heroService.UpdateItemAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            heroId,
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "hero_item_update_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.DatabaseWrite);
app.MapPost("/api/admin/heroes/{heroId:long}/items/move", async (HttpContext httpContext, IAdminHeroManagementService heroService, long heroId, AdminHeroItemMoveRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.DatabaseBulkWrite,
            BuildHeroOperationTarget("ItemMove", heroId),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "英雄物品移动确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await heroService.MoveItemAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            heroId,
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "hero_item_move_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.DatabaseWrite);
app.MapGet("/api/admin/guilds", async (IAdminGuildSocialService guildService, string? keyword, int? take, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await guildService.GetOverviewAsync(keyword, take, cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or DirectoryNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "guild_search_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapPost("/api/admin/guilds", async (HttpContext httpContext, IAdminGuildSocialService guildService, AdminGuildCreateRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.DatabaseBulkWrite,
            BuildGuildOperationTarget("Create", request.GuildName),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "行会新建确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await guildService.CreateGuildAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or DirectoryNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "guild_create_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.DatabaseWrite);
app.MapGet("/api/admin/guilds/{guildName}", async (IAdminGuildSocialService guildService, string guildName, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await guildService.GetGuildAsync(guildName, cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or DirectoryNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "guild_detail_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapPost("/api/admin/guilds/{guildName}/disband", async (HttpContext httpContext, IAdminGuildSocialService guildService, string guildName, AdminGuildDisbandRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.DatabaseBulkWrite,
            BuildGuildOperationTarget("Disband", guildName),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "行会解散确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await guildService.DisbandGuildAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            guildName,
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or DirectoryNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "guild_disband_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.DatabaseWrite);
app.MapPost("/api/admin/guilds/{guildName}/notice", async (HttpContext httpContext, IAdminGuildSocialService guildService, string guildName, AdminGuildNoticeUpdateRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.DatabaseBulkWrite,
            BuildGuildOperationTarget("Notice", guildName),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "行会公告维护确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await guildService.UpdateNoticeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            guildName,
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or DirectoryNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "guild_notice_update_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.DatabaseWrite);
app.MapPost("/api/admin/guilds/{guildName}/config", async (HttpContext httpContext, IAdminGuildSocialService guildService, string guildName, AdminGuildConfigUpdateRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.DatabaseBulkWrite,
            BuildGuildOperationTarget("Config", guildName),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "行会成长配置维护确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await guildService.UpdateConfigAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            guildName,
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or DirectoryNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "guild_config_update_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.DatabaseWrite);
app.MapPost("/api/admin/guilds/{guildName}/alliances", async (HttpContext httpContext, IAdminGuildSocialService guildService, string guildName, AdminGuildAllianceUpdateRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.DatabaseBulkWrite,
            BuildGuildOperationTarget("Alliance", guildName),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "行会联盟调整确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await guildService.UpdateAllianceAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            guildName,
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or DirectoryNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "guild_alliance_update_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.DatabaseWrite);
app.MapPost("/api/admin/guilds/{guildName}/wars", async (HttpContext httpContext, IAdminGuildSocialService guildService, string guildName, AdminGuildWarUpdateRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.DatabaseBulkWrite,
            BuildGuildOperationTarget("War", guildName),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "行会战调整确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await guildService.UpdateWarAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            guildName,
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or DirectoryNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "guild_war_update_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.DatabaseWrite);
app.MapPost("/api/admin/guilds/{guildName}/members/rank", async (HttpContext httpContext, IAdminGuildSocialService guildService, string guildName, AdminGuildMemberRankUpdateRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.DatabaseBulkWrite,
            BuildGuildOperationTarget("MemberRank", guildName),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "行会成员职位调整确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await guildService.UpdateMemberRankAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            guildName,
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or DirectoryNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "guild_member_rank_update_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.DatabaseWrite);
app.MapPost("/api/admin/guilds/{guildName}/members", async (HttpContext httpContext, IAdminGuildSocialService guildService, string guildName, AdminGuildMemberUpdateRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.DatabaseBulkWrite,
            BuildGuildOperationTarget("Member", guildName),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "行会成员新增/移除确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await guildService.UpdateMemberAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            guildName,
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or DirectoryNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "guild_member_update_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.DatabaseWrite);
app.MapPost("/api/admin/guilds/{guildName}/ranks", async (HttpContext httpContext, IAdminGuildSocialService guildService, string guildName, AdminGuildRankUpdateRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.DatabaseBulkWrite,
            BuildGuildOperationTarget("Rank", guildName),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "行会职位新增/删除/改名确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await guildService.UpdateRankAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            guildName,
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or DirectoryNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "guild_rank_update_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.DatabaseWrite);
app.MapPost("/api/admin/characters/{characterId:long}/position", async (HttpContext httpContext, IAdminCharacterManagementService characterService, long characterId, AdminCharacterPositionUpdateRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.DatabaseBulkWrite,
            BuildCharacterOperationTarget("Position", characterId),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "角色位置处理确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await characterService.UpdatePositionAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            characterId,
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "character_position_update_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.DatabaseWrite);
app.MapPost("/api/admin/characters/{characterId:long}/basic", async (HttpContext httpContext, IAdminCharacterManagementService characterService, long characterId, AdminCharacterBasicUpdateRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.DatabaseBulkWrite,
            BuildCharacterOperationTarget("Basic", characterId),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "角色基础资料处理确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await characterService.UpdateBasicAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            characterId,
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "character_basic_update_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.DatabaseWrite);
app.MapPost("/api/admin/characters/{characterId:long}/ability", async (HttpContext httpContext, IAdminCharacterManagementService characterService, long characterId, AdminCharacterAbilityUpdateRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.DatabaseBulkWrite,
            BuildCharacterOperationTarget("Ability", characterId),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "角色属性资料处理确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await characterService.UpdateAbilityAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            characterId,
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "character_ability_update_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.DatabaseWrite);
app.MapPost("/api/admin/characters/{characterId:long}/extended", async (HttpContext httpContext, IAdminCharacterManagementService characterService, long characterId, AdminCharacterExtendedUpdateRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.DatabaseBulkWrite,
            BuildCharacterOperationTarget("Extended", characterId),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "角色状态关系处理确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await characterService.UpdateExtendedAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            characterId,
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "character_extended_update_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.DatabaseWrite);
app.MapPost("/api/admin/characters/{characterId:long}/storage-password/reset", async (HttpContext httpContext, IAdminCharacterManagementService characterService, long characterId, AdminCharacterStoragePasswordResetRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.DatabaseBulkWrite,
            BuildCharacterOperationTarget("StoragePassword", characterId),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "角色仓库密码处理确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await characterService.ResetStoragePasswordAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            characterId,
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "character_storage_password_reset_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.DatabaseWrite);
app.MapPost("/api/admin/characters/{characterId:long}/currency", async (HttpContext httpContext, IAdminCharacterManagementService characterService, long characterId, AdminCharacterCurrencyUpdateRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.DatabaseBulkWrite,
            BuildCharacterOperationTarget("Currency", characterId),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "角色资产处理确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await characterService.UpdateCurrencyAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            characterId,
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "character_currency_update_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.DatabaseWrite);
app.MapPost("/api/admin/characters/{characterId:long}/items", async (HttpContext httpContext, IAdminCharacterManagementService characterService, long characterId, AdminCharacterItemUpdateRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.DatabaseBulkWrite,
            BuildCharacterOperationTarget("ItemUpdate", characterId),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "角色物品处理确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await characterService.UpdateItemAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            characterId,
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "character_item_update_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.DatabaseWrite);
app.MapPost("/api/admin/characters/{characterId:long}/items/add", async (HttpContext httpContext, IAdminCharacterManagementService characterService, long characterId, AdminCharacterItemAddRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.DatabaseBulkWrite,
            BuildCharacterOperationTarget("ItemAdd", characterId),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "角色物品新增确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await characterService.AddItemAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            characterId,
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "character_item_add_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.DatabaseWrite);
app.MapPost("/api/admin/characters/{characterId:long}/items/delete", async (HttpContext httpContext, IAdminCharacterManagementService characterService, long characterId, AdminCharacterItemDeleteRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.DatabaseBulkWrite,
            BuildCharacterOperationTarget("ItemDelete", characterId),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "角色物品删除确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await characterService.DeleteItemAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            characterId,
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "character_item_delete_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.DatabaseWrite);
app.MapPost("/api/admin/characters/{characterId:long}/items/move", async (HttpContext httpContext, IAdminCharacterManagementService characterService, long characterId, AdminCharacterItemMoveRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.DatabaseBulkWrite,
            BuildCharacterOperationTarget("ItemMove", characterId),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "角色物品移动确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await characterService.MoveItemAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            characterId,
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "character_item_move_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.DatabaseWrite);
app.MapPost("/api/admin/sensitive-actions/challenge", async (ClaimsPrincipal user, AdminSensitiveActionRequestDto request, IAdminSensitiveActionService service, CancellationToken cancellationToken) =>
    await service.CreateChallengeAsync(user.Identity?.Name ?? "unknown", request, cancellationToken))
    .RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapPost("/api/admin/local/token", async (HttpContext httpContext, AdminLocalApiIssueRequestDto request, IAdminLocalApiTokenService tokenService, IAdminAuditSink auditSink, CancellationToken cancellationToken) =>
{
    if (!IsLoopbackRequest(httpContext))
    {
        return Results.StatusCode(StatusCodes.Status403Forbidden);
    }

    var token = await tokenService.IssueAsync(httpContext.User.Identity?.Name ?? "unknown", request.Scopes, cancellationToken);
    await auditSink.AppendAsync(new AdminAuditRecordDto
    {
        OccurredAtUtc = DateTimeOffset.UtcNow,
        Actor = httpContext.User.Identity?.Name ?? "unknown",
        ClientIp = GetClientIp(httpContext),
        Action = "IssueLocalApiToken",
        Target = string.Join(",", token.Scopes),
        Result = "Success",
        Detail = "ExpiresAt=" + token.ExpiresAtUtc.ToString("O")
    }, cancellationToken);
    return Results.Ok(token);
}).RequireAuthorization(AdminPermissionNames.SecurityManage);
app.MapGet("/api/admin/local/self-check", async (HttpContext httpContext, IAdminStartupCheckService checkService, CancellationToken cancellationToken) =>
{
    if (!await IsAuthorizedLocalApiRequestAsync(httpContext, AdminLocalApiScopes.SelfCheckRead, cancellationToken))
    {
        return Results.StatusCode(StatusCodes.Status401Unauthorized);
    }

    return Results.Ok(await checkService.CheckAsync(cancellationToken));
});
app.MapGet("/api/admin/local/catalog/summary", async (HttpContext httpContext, IAdminFeatureCatalogService catalogService, CancellationToken cancellationToken) =>
{
    if (!await IsAuthorizedLocalApiRequestAsync(httpContext, AdminLocalApiScopes.CatalogRead, cancellationToken))
    {
        return Results.StatusCode(StatusCodes.Status401Unauthorized);
    }

    var catalog = await catalogService.GenerateAsync(cancellationToken);
    return Results.Ok(new AdminLocalApiCatalogSummaryDto
    {
        GeneratedAtUtc = catalog.GeneratedAtUtc,
        ConfigurationOptionCount = catalog.Summary.ConfigurationOptionCount,
        DataFileCount = catalog.Summary.DataFileCount,
        ScriptFileCount = catalog.Summary.ScriptFileCount,
        DatabaseTableCount = catalog.Summary.DatabaseTableCount,
        CommandCount = catalog.Summary.CommandCount
    });
});
app.MapGet("/api/admin/security/secrets", async (IAdminSecretService secretService, CancellationToken cancellationToken) =>
    await secretService.GetOverviewAsync(cancellationToken))
    .RequireAuthorization(AdminPermissionNames.SecurityManage);
app.MapPost("/api/admin/security/secrets/preview", async (IAdminSecretService secretService, AdminSecretUpdatePreviewRequestDto request, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await secretService.PreviewSecretUpdateAsync(request, cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or JsonException)
    {
        return Results.BadRequest(new { error = "admin_secret_preview_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.SecurityManage);
app.MapPost("/api/admin/robots/files/save", async (HttpContext httpContext, IAdminRobotModuleService service, AdminRobotModuleSaveRequestDto request, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await service.SaveAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = "robot_file_save_failed", message = ex.Message });
    }
    catch (FileNotFoundException ex)
    {
        return Results.NotFound(new { error = "robot_file_not_found", message = ex.Message });
    }
}).RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapPost("/api/admin/robots/files/save-structured", async (HttpContext httpContext, IAdminRobotModuleService service, AdminRobotStructuredSaveRequestDto request, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await service.SaveStructuredAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = "robot_file_save_failed", message = ex.Message });
    }
    catch (FileNotFoundException ex)
    {
        return Results.NotFound(new { error = "robot_file_not_found", message = ex.Message });
    }
}).RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapPost("/api/admin/robots/recovery-dispositions", async (HttpContext httpContext, IAdminRobotModuleService service, AdminRobotDispositionUpdateRequestDto request, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await service.UpsertDispositionAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = "robot_disposition_invalid", message = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = "robot_disposition_failed", message = ex.Message });
    }
}).RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapPost("/api/admin/robots/operation-batches", async (HttpContext httpContext, IAdminRobotModuleService service, AdminRobotOperationBatchUpdateRequestDto request, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await service.UpsertOperationBatchAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = "robot_operation_batch_invalid", message = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = "robot_operation_batch_failed", message = ex.Message });
    }
}).RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapGet("/api/admin/robots/operation-retries", async (IAdminRobotOperationRetryQueueService service, CancellationToken cancellationToken) =>
    await service.GetQueueAsync(cancellationToken))
    .RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapPost("/api/admin/robots/operation-retries/control", async (HttpContext httpContext, IAdminRobotOperationRetryQueueService service, AdminRobotOperationRetryControlRequestDto request, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await service.SetControlAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = "robot_operation_retry_control_invalid", message = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = "robot_operation_retry_control_failed", message = ex.Message });
    }
}).RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapPost("/api/admin/robots/operation-retries", async (HttpContext httpContext, IAdminRobotOperationRetryQueueService service, AdminRobotOperationRetryEnqueueRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var validated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.RuntimeBulkWrite,
            "GameSvr:Robots:Retry:" + request.OriginalAuditId,
            cancellationToken);
    if (!validated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "假人批次自动重试确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await service.EnqueueAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = "robot_operation_retry_invalid", message = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = "robot_operation_retry_failed", message = ex.Message });
    }
}).RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapPost("/api/admin/robots/operation-retries/cancel", async (HttpContext httpContext, IAdminRobotOperationRetryQueueService service, AdminRobotOperationRetryCancelRequestDto request, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await service.CancelAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request.JobId,
            request.Reason,
            cancellationToken));
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = "robot_operation_retry_cancel_invalid", message = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = "robot_operation_retry_cancel_failed", message = ex.Message });
    }
}).RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapGet("/api/admin/runtime/global-vars", async (GameServerRuntimeProxyService proxyService, string? name, int? take, CancellationToken cancellationToken) =>
    await proxyService.GetGlobalVariablesAsync(name, take ?? 200, cancellationToken))
    .RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapGet("/api/admin/runtime/scripts/status", async (GameServerRuntimeProxyService proxyService, int? maxDiagnostics, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await proxyService.GetScriptStatusAsync(maxDiagnostics ?? 80, cancellationToken));
    }
    catch (GameServerRuntimeProxyException ex)
    {
        return Results.Json(new { error = "gamesvr_request_failed", message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
    catch (HttpRequestException ex)
    {
        return BuildGameServerUnavailableResult(ex);
    }
    catch (InvalidOperationException ex)
    {
        return BuildGameServerUnavailableResult(ex);
    }
}).RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapPost("/api/admin/runtime/scripts/reload", async (HttpContext httpContext, GameServerRuntimeProxyService proxyService, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.ScriptHotReload,
            BuildScriptHotReloadTarget(),
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "脚本热更确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await proxyService.ReloadScriptsAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            cancellationToken));
    }
    catch (GameServerRuntimeProxyException ex)
    {
        return Results.Json(new { error = "gamesvr_request_failed", message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
    catch (HttpRequestException ex)
    {
        return BuildGameServerUnavailableResult(ex);
    }
    catch (InvalidOperationException ex)
    {
        return BuildGameServerUnavailableResult(ex);
    }
}).RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapGet("/api/admin/gm/summary", async (GameServerRuntimeProxyService proxyService, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await proxyService.GetRuntimeSummaryAsync(cancellationToken));
    }
    catch (GameServerRuntimeProxyException ex)
    {
        return Results.Json(new { error = "gamesvr_request_failed", message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
    catch (HttpRequestException ex)
    {
        return BuildGameServerUnavailableResult(ex);
    }
    catch (InvalidOperationException ex)
    {
        return BuildGameServerUnavailableResult(ex);
    }
}).RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapGet("/api/admin/observability/metrics", async (GameServerRuntimeProxyService proxyService, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await proxyService.GetMetricsSnapshotAsync(cancellationToken));
    }
    catch (GameServerRuntimeProxyException ex)
    {
        return Results.Json(new { error = "gamesvr_request_failed", message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
    catch (HttpRequestException ex)
    {
        return BuildGameServerUnavailableResult(ex);
    }
    catch (InvalidOperationException ex)
    {
        return BuildGameServerUnavailableResult(ex);
    }
}).RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapGet("/api/admin/observability/overload/audit", async (GameServerRuntimeProxyService proxyService, int? take, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await proxyService.GetOverloadAuditAsync(take ?? 100, cancellationToken));
    }
    catch (GameServerRuntimeProxyException ex)
    {
        return Results.Json(new { error = "gamesvr_request_failed", message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
    catch (HttpRequestException ex)
    {
        return BuildGameServerUnavailableResult(ex);
    }
    catch (InvalidOperationException ex)
    {
        return BuildGameServerUnavailableResult(ex);
    }
}).RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapGet("/api/admin/observability/robot-host", async (GameServerRuntimeProxyService proxyService, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await proxyService.GetRobotHostOverviewAsync(cancellationToken));
    }
    catch (GameServerRuntimeProxyException ex)
    {
        return Results.Json(new { error = "gamesvr_request_failed", message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
    catch (HttpRequestException ex)
    {
        return BuildGameServerUnavailableResult(ex);
    }
    catch (InvalidOperationException ex)
    {
        return BuildGameServerUnavailableResult(ex);
    }
}).RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapGet("/api/admin/observability/runtime-tuning/gamesvr", async (RuntimeTuningProxyService proxyService, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await proxyService.GetGameServerAsync(cancellationToken));
    }
    catch (RuntimeTuningProxyException ex)
    {
        return Results.Json(new { error = "runtime_tuning_request_failed", service = ex.ServiceName, message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
    catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException)
    {
        return BuildRuntimeTuningUnavailableResult("GameSvr", ex);
    }
}).RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapPost("/api/admin/observability/runtime-tuning/gamesvr/preview", async (RuntimeTuningProxyService proxyService, GameServerRuntimeTuningUpdateRequestDto request, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await proxyService.PreviewGameServerAsync(request, cancellationToken));
    }
    catch (RuntimeTuningProxyException ex)
    {
        return Results.Json(new { error = "runtime_tuning_request_failed", service = ex.ServiceName, message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
    catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException)
    {
        return BuildRuntimeTuningUnavailableResult("GameSvr", ex);
    }
}).RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapPut("/api/admin/observability/runtime-tuning/gamesvr", async (HttpContext httpContext, RuntimeTuningProxyService proxyService, GameServerRuntimeTuningUpdateRequestDto request, CancellationToken cancellationToken) =>
{
    string actor = httpContext.User.Identity?.Name ?? "unknown";
    string challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    bool challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            actor,
            challengeId,
            AdminSensitiveActionNames.ConfigWrite,
            RuntimeTuningProxyService.GameServerTarget,
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "GameSvr 运行参数确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await proxyService.UpdateGameServerAsync(actor, GetClientIp(httpContext), request, cancellationToken));
    }
    catch (RuntimeTuningProxyException ex)
    {
        return Results.Json(new { error = "runtime_tuning_request_failed", service = ex.ServiceName, message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
    catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException)
    {
        return BuildRuntimeTuningUnavailableResult("GameSvr", ex);
    }
}).RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapGet("/api/admin/observability/runtime-tuning/dbsvr", async (RuntimeTuningProxyService proxyService, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await proxyService.GetDatabaseServerAsync(cancellationToken));
    }
    catch (RuntimeTuningProxyException ex)
    {
        return Results.Json(new { error = "runtime_tuning_request_failed", service = ex.ServiceName, message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
    catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException)
    {
        return BuildRuntimeTuningUnavailableResult("DBSvr", ex);
    }
}).RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapPost("/api/admin/observability/runtime-tuning/dbsvr/preview", async (RuntimeTuningProxyService proxyService, DatabaseServerRuntimeTuningUpdateRequestDto request, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await proxyService.PreviewDatabaseServerAsync(request, cancellationToken));
    }
    catch (RuntimeTuningProxyException ex)
    {
        return Results.Json(new { error = "runtime_tuning_request_failed", service = ex.ServiceName, message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
    catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException)
    {
        return BuildRuntimeTuningUnavailableResult("DBSvr", ex);
    }
}).RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapPut("/api/admin/observability/runtime-tuning/dbsvr", async (HttpContext httpContext, RuntimeTuningProxyService proxyService, DatabaseServerRuntimeTuningUpdateRequestDto request, CancellationToken cancellationToken) =>
{
    string actor = httpContext.User.Identity?.Name ?? "unknown";
    string challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    bool challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            actor,
            challengeId,
            AdminSensitiveActionNames.ConfigWrite,
            RuntimeTuningProxyService.DatabaseServerTarget,
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "DBSvr 运行参数确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await proxyService.UpdateDatabaseServerAsync(actor, GetClientIp(httpContext), request, cancellationToken));
    }
    catch (RuntimeTuningProxyException ex)
    {
        return Results.Json(new { error = "runtime_tuning_request_failed", service = ex.ServiceName, message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
    catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException)
    {
        return BuildRuntimeTuningUnavailableResult("DBSvr", ex);
    }
}).RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapGet("/api/admin/gm/players", async (GameServerRuntimeProxyService proxyService, string? keyword, int? take, string? sort, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await proxyService.GetPlayersAsync(take ?? 100, keyword, cancellationToken, sort));
    }
    catch (GameServerRuntimeProxyException ex)
    {
        return Results.Json(new { error = "gamesvr_request_failed", message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
    catch (HttpRequestException ex)
    {
        return BuildGameServerUnavailableResult(ex);
    }
    catch (InvalidOperationException ex)
    {
        return BuildGameServerUnavailableResult(ex);
    }
}).RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapGet("/api/admin/gm/moderation", async (GameServerRuntimeProxyService proxyService, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await proxyService.GetModerationStateAsync(cancellationToken));
    }
    catch (GameServerRuntimeProxyException ex)
    {
        return Results.Json(new { error = "gamesvr_request_failed", message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
    catch (HttpRequestException ex)
    {
        return BuildGameServerUnavailableResult(ex);
    }
    catch (InvalidOperationException ex)
    {
        return BuildGameServerUnavailableResult(ex);
    }
}).RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapGet("/api/admin/gm/mail-compensations/recent", async (IAdminAuditLogReader auditLogReader, string? keyword, int? take, CancellationToken cancellationToken) =>
    await BuildGmMailCompensationHistoryAsync(auditLogReader, keyword, take, cancellationToken))
    .RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapGet("/api/admin/data/mail-parcels", async (GameServerRuntimeProxyService proxyService, string? keyword, int? take, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await proxyService.GetMailParcelsAsync(keyword, take ?? 100, cancellationToken));
    }
    catch (GameServerRuntimeProxyException ex)
    {
        return Results.Json(new { error = "gamesvr_request_failed", message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
    catch (HttpRequestException ex)
    {
        return BuildGameServerUnavailableResult(ex);
    }
    catch (InvalidOperationException ex)
    {
        return BuildGameServerUnavailableResult(ex);
    }
}).RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapGet("/api/admin/data/shop-catalog", async (GameServerRuntimeProxyService proxyService, string? keyword, int? classId, bool? giftOnly, int? take, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await proxyService.GetShopCatalogAsync(keyword, classId, giftOnly ?? false, take ?? 200, cancellationToken));
    }
    catch (GameServerRuntimeProxyException ex)
    {
        return Results.Json(new { error = "gamesvr_request_failed", message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
    catch (HttpRequestException ex)
    {
        return BuildGameServerUnavailableResult(ex);
    }
    catch (InvalidOperationException ex)
    {
        return BuildGameServerUnavailableResult(ex);
    }
}).RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapGet("/api/admin/data/leaderboards", async (IAdminCharacterManagementService characterService, string? board, string? keyword, int? take, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await characterService.GetLeaderboardsAsync(board, keyword, take, cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException)
    {
        return Results.BadRequest(new { error = "data_leaderboard_failed", message = ex.Message });
    }
}).RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapGet("/api/admin/gm/maps", async (GameServerRuntimeProxyService proxyService, string? keyword, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await proxyService.GetMapsAsync(keyword, cancellationToken));
    }
    catch (GameServerRuntimeProxyException ex)
    {
        return Results.Json(new { error = "gamesvr_request_failed", message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
    catch (HttpRequestException ex)
    {
        return BuildGameServerUnavailableResult(ex);
    }
    catch (InvalidOperationException ex)
    {
        return BuildGameServerUnavailableResult(ex);
    }
}).RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapGet("/api/admin/gm/npcs", async (GameServerRuntimeProxyService proxyService, string? keyword, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await proxyService.GetNpcsAsync(keyword, cancellationToken));
    }
    catch (GameServerRuntimeProxyException ex)
    {
        return Results.Json(new { error = "gamesvr_request_failed", message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
    catch (HttpRequestException ex)
    {
        return BuildGameServerUnavailableResult(ex);
    }
    catch (InvalidOperationException ex)
    {
        return BuildGameServerUnavailableResult(ex);
    }
}).RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapGet("/api/admin/gm/monsters", async (GameServerRuntimeProxyService proxyService, string? keyword, string? map, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await proxyService.GetMonstersAsync(keyword, map, cancellationToken));
    }
    catch (GameServerRuntimeProxyException ex)
    {
        return Results.Json(new { error = "gamesvr_request_failed", message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
    catch (HttpRequestException ex)
    {
        return BuildGameServerUnavailableResult(ex);
    }
    catch (InvalidOperationException ex)
    {
        return BuildGameServerUnavailableResult(ex);
    }
}).RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapPost("/api/admin/gm/commands/execute", async (HttpContext httpContext, GameServerRuntimeProxyService proxyService, GameServerAdminCommandRequestDto request, CancellationToken cancellationToken) =>
{
    var normalizedCommandLine = BuildGmCommandTarget(request.CommandLine);
    if (string.IsNullOrWhiteSpace(normalizedCommandLine))
    {
        return Results.BadRequest(new { error = "invalid_command", message = "命令内容不能为空。" });
    }

    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.GmCommandExecute,
            normalizedCommandLine,
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "GM 命令确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await proxyService.ExecuteCommandAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request with { CommandLine = normalizedCommandLine },
            cancellationToken));
    }
    catch (GameServerRuntimeProxyException ex)
    {
        return Results.Json(new { error = "gamesvr_request_failed", message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
    catch (HttpRequestException ex)
    {
        return BuildGameServerUnavailableResult(ex);
    }
    catch (InvalidOperationException ex)
    {
        return BuildGameServerUnavailableResult(ex);
    }
}).RequireAuthorization(AdminPermissionNames.GmCommandExecute);
app.MapPost("/api/admin/gm/announcements", async (HttpContext httpContext, GameServerRuntimeProxyService proxyService, GameServerAdminAnnouncementRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.GmAnnouncementSend,
            "GameSvr:Announcement",
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "公告发送确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await proxyService.SendAnnouncementAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (GameServerRuntimeProxyException ex)
    {
        return Results.Json(new { error = "gamesvr_request_failed", message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
    catch (HttpRequestException ex)
    {
        return BuildGameServerUnavailableResult(ex);
    }
    catch (InvalidOperationException ex)
    {
        return BuildGameServerUnavailableResult(ex);
    }
}).RequireAuthorization(AdminPermissionNames.GmCommandExecute);
app.MapPost("/api/admin/gm/players/kick", async (HttpContext httpContext, GameServerRuntimeProxyService proxyService, GameServerAdminPlayerKickRequestDto request, CancellationToken cancellationToken) =>
{
    var target = BuildGmPlayerKickTarget(request.CharacterName);
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.GmPlayerKick,
            target,
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "玩家踢下线确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await proxyService.KickPlayerAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (GameServerRuntimeProxyException ex)
    {
        return Results.Json(new { error = "gamesvr_request_failed", message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
    catch (HttpRequestException ex)
    {
        return BuildGameServerUnavailableResult(ex);
    }
    catch (InvalidOperationException ex)
    {
        return BuildGameServerUnavailableResult(ex);
    }
}).RequireAuthorization(AdminPermissionNames.GmCommandExecute);
app.MapPost("/api/admin/gm/moderation/actions", async (HttpContext httpContext, GameServerRuntimeProxyService proxyService, GameServerAdminModerationActionRequestDto request, CancellationToken cancellationToken) =>
{
    var target = BuildGmModerationTarget(request.Operation, request.Target);
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.GmModerationChange,
            target,
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "禁言与封号处置确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await proxyService.ApplyModerationActionAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (GameServerRuntimeProxyException ex)
    {
        return Results.Json(new { error = "gamesvr_request_failed", message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
    catch (HttpRequestException ex)
    {
        return BuildGameServerUnavailableResult(ex);
    }
    catch (InvalidOperationException ex)
    {
        return BuildGameServerUnavailableResult(ex);
    }
}).RequireAuthorization(AdminPermissionNames.GmCommandExecute);
app.MapPost("/api/admin/gm/mail-compensations", async (HttpContext httpContext, GameServerRuntimeProxyService proxyService, GameServerAdminMailCompensationRequestDto request, CancellationToken cancellationToken) =>
{
    var target = BuildGmMailCompensationTarget(request.ReceiverName);
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.GmMailCompensationSend,
            target,
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "邮件补偿发送确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await proxyService.SendMailCompensationAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (GameServerRuntimeProxyException ex)
    {
        return Results.Json(new { error = "gamesvr_request_failed", message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
    catch (HttpRequestException ex)
    {
        return BuildGameServerUnavailableResult(ex);
    }
    catch (InvalidOperationException ex)
    {
        return BuildGameServerUnavailableResult(ex);
    }
}).RequireAuthorization(AdminPermissionNames.GmCommandExecute);
app.MapPut("/api/admin/runtime/global-vars", async (HttpContext httpContext, GameServerRuntimeProxyService proxyService, GameServerAdminDynamicVarUpsertRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeError = await ValidateRuntimeWriteChallengeAsync(httpContext, BuildRuntimeGlobalVarTarget(request.Name), cancellationToken);
    if (challengeError is not null)
    {
        return challengeError;
    }

    try
    {
        return Results.Ok(await proxyService.UpsertGlobalVariableAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (GameServerRuntimeProxyException ex)
    {
        return Results.Json(new { error = "gamesvr_request_failed", message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
}).RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapDelete("/api/admin/runtime/global-vars/{name}", async (HttpContext httpContext, GameServerRuntimeProxyService proxyService, string name, CancellationToken cancellationToken) =>
{
    var challengeError = await ValidateRuntimeWriteChallengeAsync(httpContext, BuildRuntimeGlobalVarTarget(name), cancellationToken);
    if (challengeError is not null)
    {
        return challengeError;
    }

    try
    {
        return Results.Ok(await proxyService.DeleteGlobalVariableAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            name,
            cancellationToken));
    }
    catch (GameServerRuntimeProxyException ex)
    {
        return Results.Json(new { error = "gamesvr_request_failed", message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
}).RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapGet("/api/admin/runtime/map-vars/{mapName}", async (GameServerRuntimeProxyService proxyService, string mapName, string? name, int? take, CancellationToken cancellationToken) =>
    await proxyService.GetMapVariablesAsync(mapName, name, take ?? 200, cancellationToken))
    .RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapPut("/api/admin/runtime/map-vars/{mapName}", async (HttpContext httpContext, GameServerRuntimeProxyService proxyService, string mapName, GameServerAdminDynamicVarUpsertRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeError = await ValidateRuntimeWriteChallengeAsync(httpContext, BuildRuntimeMapVarTarget(mapName, request.Name), cancellationToken);
    if (challengeError is not null)
    {
        return challengeError;
    }

    try
    {
        return Results.Ok(await proxyService.UpsertMapVariableAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            mapName,
            request,
            cancellationToken));
    }
    catch (GameServerRuntimeProxyException ex)
    {
        return Results.Json(new { error = "gamesvr_request_failed", message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
}).RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapDelete("/api/admin/runtime/map-vars/{mapName}/{name}", async (HttpContext httpContext, GameServerRuntimeProxyService proxyService, string mapName, string name, CancellationToken cancellationToken) =>
{
    var challengeError = await ValidateRuntimeWriteChallengeAsync(httpContext, BuildRuntimeMapVarTarget(mapName, name), cancellationToken);
    if (challengeError is not null)
    {
        return challengeError;
    }

    try
    {
        return Results.Ok(await proxyService.DeleteMapVariableAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            mapName,
            name,
            cancellationToken));
    }
    catch (GameServerRuntimeProxyException ex)
    {
        return Results.Json(new { error = "gamesvr_request_failed", message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
}).RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapGet("/api/admin/runtime/player-vars/{characterName}", async (GameServerRuntimeProxyService proxyService, string characterName, string? name, int? take, CancellationToken cancellationToken) =>
    await proxyService.GetPlayerVariablesAsync(characterName, name, take ?? 200, cancellationToken))
    .RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapPut("/api/admin/runtime/player-vars/{characterName}", async (HttpContext httpContext, GameServerRuntimeProxyService proxyService, string characterName, GameServerAdminDynamicVarUpsertRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeError = await ValidateRuntimeWriteChallengeAsync(httpContext, BuildRuntimePlayerVarTarget(characterName, request.Name), cancellationToken);
    if (challengeError is not null)
    {
        return challengeError;
    }

    try
    {
        return Results.Ok(await proxyService.UpsertPlayerVariableAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            characterName,
            request,
            cancellationToken));
    }
    catch (GameServerRuntimeProxyException ex)
    {
        return Results.Json(new { error = "gamesvr_request_failed", message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
}).RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapDelete("/api/admin/runtime/player-vars/{characterName}/{name}", async (HttpContext httpContext, GameServerRuntimeProxyService proxyService, string characterName, string name, CancellationToken cancellationToken) =>
{
    var challengeError = await ValidateRuntimeWriteChallengeAsync(httpContext, BuildRuntimePlayerVarTarget(characterName, name), cancellationToken);
    if (challengeError is not null)
    {
        return challengeError;
    }

    try
    {
        return Results.Ok(await proxyService.DeletePlayerVariableAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            characterName,
            name,
            cancellationToken));
    }
    catch (GameServerRuntimeProxyException ex)
    {
        return Results.Json(new { error = "gamesvr_request_failed", message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
}).RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapGet("/api/admin/runtime/global-values/{group}", async (GameServerRuntimeProxyService proxyService, string group, int? take, int? index, CancellationToken cancellationToken) =>
    await proxyService.GetGlobalValuesAsync(group, take ?? 200, index, cancellationToken))
    .RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapGet("/api/admin/runtime/snapshots", async (GameServerRuntimeProxyService proxyService, int? take, CancellationToken cancellationToken) =>
    await proxyService.GetRecentSnapshotsAsync(take ?? 50, cancellationToken))
    .RequireAuthorization(AdminPermissionNames.AuditRead);
app.MapPost("/api/admin/runtime/robots/kick", async (HttpContext httpContext, GameServerRuntimeProxyService proxyService, GameServerAdminRobotKickRequestDto request, CancellationToken cancellationToken) =>
{
    if (RequiresRobotBulkChallenge(request.Target))
    {
        var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
        var validated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
            .ValidateChallengeAsync(
                httpContext.User.Identity?.Name ?? "unknown",
                challengeId,
                AdminSensitiveActionNames.RuntimeBulkWrite,
                "GameSvr:Robots:Kick:" + NormalizeRobotBulkTarget(request.Target),
                cancellationToken);
        if (!validated)
        {
            return Results.BadRequest(new { error = "invalid_challenge", message = "假人批量操作确认已失效，请重新确认。" });
        }
    }

    try
    {
        return Results.Ok(await proxyService.KickRobotsAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (GameServerRuntimeProxyException ex)
    {
        return Results.Json(new { error = "gamesvr_request_failed", message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
}).RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapPost("/api/admin/runtime/robots/start", async (HttpContext httpContext, GameServerRuntimeProxyService proxyService, GameServerAdminRobotStartRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var validated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.RuntimeBulkWrite,
            "GameSvr:Robots:Start:" + request.Count,
            cancellationToken);
    if (!validated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "假人批量启动确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await proxyService.StartRobotsAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (GameServerRuntimeProxyException ex)
    {
        return Results.Json(new { error = "gamesvr_request_failed", message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
}).RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapPost("/api/admin/runtime/robots/reload-configs", async (HttpContext httpContext, GameServerRuntimeProxyService proxyService, GameServerAdminRobotConfigReloadRequestDto request, CancellationToken cancellationToken) =>
{
    if (RequiresRobotBulkChallenge(request.Target) && IsAllRobotTarget(request.Target))
    {
        var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
        var validated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
            .ValidateChallengeAsync(
                httpContext.User.Identity?.Name ?? "unknown",
                challengeId,
                AdminSensitiveActionNames.RuntimeBulkWrite,
                "GameSvr:Robots:ReloadConfig:" + NormalizeRobotBulkTarget(request.Target),
                cancellationToken);
        if (!validated)
        {
            return Results.BadRequest(new { error = "invalid_challenge", message = "假人批量操作确认已失效，请重新确认。" });
        }
    }

    try
    {
        return Results.Ok(await proxyService.ReloadRobotConfigsAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (GameServerRuntimeProxyException ex)
    {
        return Results.Json(new { error = "gamesvr_request_failed", message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
}).RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapPost("/api/admin/runtime/robots/state-snapshot", async (HttpContext httpContext, GameServerRuntimeProxyService proxyService, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await proxyService.SaveRobotStateSnapshotAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            cancellationToken));
    }
    catch (GameServerRuntimeProxyException ex)
    {
        return Results.Json(new { error = "gamesvr_request_failed", message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
}).RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapPost("/api/admin/runtime/robots/state-restore", async (HttpContext httpContext, GameServerRuntimeProxyService proxyService, GameServerAdminRobotStateRestoreRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var validated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.RuntimeBulkWrite,
            "GameSvr:Robots:StateRestore",
            cancellationToken);
    if (!validated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "假人运行态恢复确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await proxyService.RestoreRobotStateSnapshotAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (GameServerRuntimeProxyException ex)
    {
        return Results.Json(new { error = "gamesvr_request_failed", message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
}).RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapPost("/api/admin/runtime/robots/tasks/cancel", async (HttpContext httpContext, GameServerRuntimeProxyService proxyService, GameServerAdminRobotTaskCancelRequestDto request, CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(request.TaskId))
    {
        return Results.BadRequest(new { error = "robot_task_id_required", message = "任务 ID 不能为空。" });
    }

    try
    {
        return Results.Ok(await proxyService.CancelRobotTaskAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (GameServerRuntimeProxyException ex)
    {
        return Results.Json(new { error = "gamesvr_request_failed", message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
}).RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapPost("/api/admin/runtime/robots/tasks/rollback", async (HttpContext httpContext, GameServerRuntimeProxyService proxyService, GameServerAdminRobotTaskRollbackRequestDto request, CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(request.TaskId))
    {
        return Results.BadRequest(new { error = "robot_task_id_required", message = "任务 ID 不能为空。" });
    }

    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var validated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.RuntimeBulkWrite,
            "GameSvr:Robots:TaskRollback:" + request.TaskId.Trim(),
            cancellationToken);
    if (!validated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "假人任务业务回滚确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await proxyService.RollbackRobotTaskAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (GameServerRuntimeProxyException ex)
    {
        return Results.Json(new { error = "gamesvr_request_failed", message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
}).RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapPost("/api/admin/runtime/robots/inventory/items", async (HttpContext httpContext, GameServerRuntimeProxyService proxyService, GameServerAdminRobotInventoryAddRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeError = await ValidateRuntimeWriteChallengeAsync(httpContext, BuildRuntimeRobotInventoryTarget("AddItem", request.CharacterName, request.ItemIndex, -1), cancellationToken);
    if (challengeError is not null)
    {
        return challengeError;
    }

    try
    {
        return Results.Ok(await proxyService.AddRobotInventoryItemAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (GameServerRuntimeProxyException ex)
    {
        return Results.Json(new { error = "gamesvr_request_failed", message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
}).RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapPut("/api/admin/runtime/robots/inventory/items", async (HttpContext httpContext, GameServerRuntimeProxyService proxyService, GameServerAdminRobotInventoryUpdateRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeError = await ValidateRuntimeWriteChallengeAsync(httpContext, BuildRuntimeRobotInventoryTarget("UpdateItem", request.CharacterName, request.MakeIndex, request.SlotIndex), cancellationToken);
    if (challengeError is not null)
    {
        return challengeError;
    }

    try
    {
        return Results.Ok(await proxyService.UpdateRobotInventoryItemAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (GameServerRuntimeProxyException ex)
    {
        return Results.Json(new { error = "gamesvr_request_failed", message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
}).RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapPost("/api/admin/runtime/robots/inventory/items/delete", async (HttpContext httpContext, GameServerRuntimeProxyService proxyService, GameServerAdminRobotInventoryDeleteRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeError = await ValidateRuntimeWriteChallengeAsync(httpContext, BuildRuntimeRobotInventoryTarget("DeleteItem", request.CharacterName, request.MakeIndex, request.SlotIndex), cancellationToken);
    if (challengeError is not null)
    {
        return challengeError;
    }

    try
    {
        return Results.Ok(await proxyService.DeleteRobotInventoryItemAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (GameServerRuntimeProxyException ex)
    {
        return Results.Json(new { error = "gamesvr_request_failed", message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
}).RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapPost("/api/admin/runtime/robots/inventory/items/equip", async (HttpContext httpContext, GameServerRuntimeProxyService proxyService, GameServerAdminRobotInventoryEquipRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeError = await ValidateRuntimeWriteChallengeAsync(httpContext, BuildRuntimeRobotInventoryTarget("EquipItem", request.CharacterName, request.MakeIndex, request.SlotIndex), cancellationToken);
    if (challengeError is not null)
    {
        return challengeError;
    }

    try
    {
        return Results.Ok(await proxyService.EquipRobotInventoryItemAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (GameServerRuntimeProxyException ex)
    {
        return Results.Json(new { error = "gamesvr_request_failed", message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
}).RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapPost("/api/admin/runtime/robots/inventory/items/unequip", async (HttpContext httpContext, GameServerRuntimeProxyService proxyService, GameServerAdminRobotInventoryUnequipRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeError = await ValidateRuntimeWriteChallengeAsync(httpContext, BuildRuntimeRobotInventoryTarget("UnequipItem", request.CharacterName, request.MakeIndex, request.SlotIndex), cancellationToken);
    if (challengeError is not null)
    {
        return challengeError;
    }

    try
    {
        return Results.Ok(await proxyService.UnequipRobotInventoryItemAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (GameServerRuntimeProxyException ex)
    {
        return Results.Json(new { error = "gamesvr_request_failed", message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
}).RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapPut("/api/admin/runtime/global-values/{group}", async (HttpContext httpContext, GameServerRuntimeProxyService proxyService, string group, GameServerAdminGlobalValueUpsertRequestDto request, CancellationToken cancellationToken) =>
{
    var challengeError = await ValidateRuntimeWriteChallengeAsync(httpContext, BuildRuntimeGlobalValueTarget(group, request.Index), cancellationToken);
    if (challengeError is not null)
    {
        return challengeError;
    }

    try
    {
        return Results.Ok(await proxyService.UpsertGlobalValueAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            group,
            request,
            cancellationToken));
    }
    catch (GameServerRuntimeProxyException ex)
    {
        return Results.Json(new { error = "gamesvr_request_failed", message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
}).RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapPost("/api/admin/runtime/snapshots/{snapshotId}/rollback", async (HttpContext httpContext, GameServerRuntimeProxyService proxyService, string snapshotId, CancellationToken cancellationToken) =>
{
    var challengeId = httpContext.Request.Headers["X-Admin-Challenge-Id"].ToString();
    var challengeValidated = await httpContext.RequestServices.GetRequiredService<IAdminSensitiveActionService>()
        .ValidateChallengeAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            challengeId,
            AdminSensitiveActionNames.BackupRestore,
            "RuntimeSnapshot:" + snapshotId,
            cancellationToken);
    if (!challengeValidated)
    {
        return Results.BadRequest(new { error = "invalid_challenge", message = "运行态回滚确认已失效，请重新确认。" });
    }

    try
    {
        return Results.Ok(await proxyService.RollbackSnapshotAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            snapshotId,
            cancellationToken));
    }
    catch (FileNotFoundException ex)
    {
        return Results.NotFound(new { error = "snapshot_not_found", message = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = "snapshot_rollback_failed", message = ex.Message });
    }
    catch (GameServerRuntimeProxyException ex)
    {
        return Results.Json(new { error = "gamesvr_request_failed", message = ex.Detail }, statusCode: (int)ex.StatusCode);
    }
}).RequireAuthorization(AdminPermissionNames.BackupRestore);
app.MapPost("/api/admin/runtime/bulk/preview-blocked", async (GameServerRuntimeProxyService proxyService, CancellationToken cancellationToken) =>
{
    try
    {
        await proxyService.RejectBulkWriteAsync(cancellationToken);
        return Results.Ok();
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new
        {
            error = "runtime_bulk_write_blocked",
            message = ex.Message,
            requiredChallenge = AdminSensitiveActionNames.RuntimeBulkWrite
        });
    }
}).RequireAuthorization(AdminPermissionNames.ConfigSave);
app.MapPost("/api/admin/security/secrets/reset-management-key", async (HttpContext httpContext, AdminSecretResetRequestDto request, IAdminSecretService secretService, CancellationToken cancellationToken) =>
    await secretService.ResetManagementKeyAsync(
        httpContext.User.Identity?.Name ?? "unknown",
        GetClientIp(httpContext),
        request.ChallengeId,
        cancellationToken))
    .RequireAuthorization(AdminPermissionNames.SecurityManage);
app.MapPost("/api/admin/security/secrets/save", async (HttpContext httpContext, AdminSecretUpdateRequestDto request, IAdminSecretService secretService, CancellationToken cancellationToken) =>
{
    try
    {
        return Results.Ok(await secretService.UpdateSecretAsync(
            httpContext.User.Identity?.Name ?? "unknown",
            GetClientIp(httpContext),
            request,
            cancellationToken));
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or FileNotFoundException or IOException or UnauthorizedAccessException or JsonException)
    {
        return Results.BadRequest(new { error = "admin_secret_save_failed", message = ex.Message });
    }
})
    .RequireAuthorization(AdminPermissionNames.SecurityManage);
app.MapPost("/auth/setup", async (HttpContext httpContext, IAdminLocalUserStore userStore, IAdminAuditSink auditSink) =>
{
    if (await userStore.HasUsersAsync(httpContext.RequestAborted))
    {
        httpContext.Response.Redirect("/login");
        return;
    }

    var form = await httpContext.Request.ReadFormAsync(httpContext.RequestAborted);
    var userName = form["userName"].ToString();
    var password = form["password"].ToString();
    var confirmPassword = form["confirmPassword"].ToString();
    if (password != confirmPassword)
    {
        httpContext.Response.Redirect("/setup?error=password");
        return;
    }

    try
    {
        var user = await userStore.CreateInitialAdminAsync(userName, password, httpContext.RequestAborted);
        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            Actor = user.UserName,
            ClientIp = GetClientIp(httpContext),
            Action = "CreateInitialAdmin",
            Target = user.UserName,
            Result = "Success"
        }, httpContext.RequestAborted);

        var principal = BuildPrincipal(new AdminAuthenticatedUserDto
        {
            UserName = user.UserName,
            Source = AdminUserSourceNames.Local,
            Roles = user.Roles,
            Permissions = AdminRoleCatalog.ResolvePermissions(user.Roles)
        });
        await httpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);
        httpContext.Response.Redirect("/");
    }
    catch (ArgumentException)
    {
        httpContext.Response.Redirect("/setup?error=invalid");
    }
    catch (InvalidOperationException)
    {
        httpContext.Response.Redirect("/login?notice=initialized");
    }
});
app.MapPost("/auth/login", async (HttpContext httpContext, IAdminLocalUserStore userStore, IAdminAuditSink auditSink) =>
{
    var form = await httpContext.Request.ReadFormAsync(httpContext.RequestAborted);
    var userName = form["userName"].ToString();
    var password = form["password"].ToString();
    var returnUrl = NormalizeReturnUrl(form["returnUrl"].ToString());
    var authenticated = await userStore.AuthenticateAsync(userName, password, httpContext.RequestAborted);
    if (authenticated is null)
    {
        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            Actor = userName,
            ClientIp = GetClientIp(httpContext),
            Action = "Login",
            Target = "AdminWeb",
            Result = "Failed"
        }, httpContext.RequestAborted);
        httpContext.Response.Redirect("/login?error=1&returnUrl=" + Uri.EscapeDataString(returnUrl));
        return;
    }

    await httpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, BuildPrincipal(authenticated));
    await auditSink.AppendAsync(new AdminAuditRecordDto
    {
        OccurredAtUtc = DateTimeOffset.UtcNow,
        Actor = authenticated.UserName,
        ClientIp = GetClientIp(httpContext),
        Action = "Login",
        Target = "AdminWeb",
        Result = "Success"
    }, httpContext.RequestAborted);
    httpContext.Response.Redirect(returnUrl);
});
app.MapPost("/auth/logout", async (HttpContext httpContext, IAdminAuditSink auditSink) =>
{
    var actor = httpContext.User.Identity?.Name ?? string.Empty;
    await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    await auditSink.AppendAsync(new AdminAuditRecordDto
    {
        OccurredAtUtc = DateTimeOffset.UtcNow,
        Actor = actor,
        ClientIp = GetClientIp(httpContext),
        Action = "Logout",
        Target = "AdminWeb",
        Result = "Success"
    }, httpContext.RequestAborted);
    httpContext.Response.Redirect("/login");
}).RequireAuthorization(AdminPermissionNames.PageAccess);
app.MapPost("/auth/change-password", async (HttpContext httpContext, IAdminLocalUserStore userStore, IAdminAuditSink auditSink) =>
{
    var userName = httpContext.User.Identity?.Name ?? string.Empty;
    var authSource = GetAuthenticationSource(httpContext.User);
    if (!string.Equals(authSource, AdminUserSourceNames.Local, StringComparison.Ordinal))
    {
        httpContext.Response.Redirect("/security/change-password?error=source");
        return;
    }

    var form = await httpContext.Request.ReadFormAsync(httpContext.RequestAborted);
    var currentPassword = form["currentPassword"].ToString();
    var newPassword = form["newPassword"].ToString();
    var confirmPassword = form["confirmPassword"].ToString();
    if (newPassword != confirmPassword)
    {
        httpContext.Response.Redirect("/security/change-password?error=password");
        return;
    }

    var changed = false;
    try
    {
        changed = await userStore.ChangePasswordAsync(userName, currentPassword, newPassword, httpContext.RequestAborted);
    }
    catch (ArgumentException)
    {
        httpContext.Response.Redirect("/security/change-password?error=invalid");
        return;
    }

    await auditSink.AppendAsync(new AdminAuditRecordDto
    {
        OccurredAtUtc = DateTimeOffset.UtcNow,
        Actor = userName,
        ClientIp = GetClientIp(httpContext),
        Action = "ChangePassword",
        Target = userName,
        Result = changed ? "Success" : "Failed"
    }, httpContext.RequestAborted);
    httpContext.Response.Redirect(changed ? "/security/change-password?changed=1" : "/security/change-password?error=1");
}).RequireAuthorization(AdminPermissionNames.PageAccess);

app.Run();

static ClaimsPrincipal BuildPrincipal(AdminAuthenticatedUserDto user)
{
    var roles = new[] { AdminRoleNames.Gm };
    var permissions = AdminRoleCatalog.ResolvePermissions(roles);
    var claims = new List<Claim>
    {
        new(ClaimTypes.Name, user.UserName),
        new("admin_auth_source", string.IsNullOrWhiteSpace(user.Source) ? AdminUserSourceNames.Local : user.Source)
    };
    claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));
    claims.AddRange(permissions.Select(permission => new Claim("permission", permission)));
    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
    return new ClaimsPrincipal(identity);
}

static string GetAuthenticationSource(ClaimsPrincipal user)
{
    return user.FindFirst("admin_auth_source")?.Value ?? AdminUserSourceNames.Local;
}

static string NormalizeReturnUrl(string? returnUrl)
{
    if (string.IsNullOrWhiteSpace(returnUrl)
        || !returnUrl.StartsWith("/", StringComparison.Ordinal)
        || returnUrl.StartsWith("//", StringComparison.Ordinal))
    {
        return "/";
    }

    return returnUrl;
}

static string? GetClientIp(HttpContext httpContext)
{
    return httpContext.Connection.RemoteIpAddress?.ToString();
}

static bool IsLoopbackRequest(HttpContext httpContext)
{
    var remoteIp = httpContext.Connection.RemoteIpAddress;
    return remoteIp is not null && System.Net.IPAddress.IsLoopback(remoteIp);
}

static bool RequiresRobotBulkChallenge(string? target)
{
    return IsAllRobotTarget(target) || string.Equals((target ?? string.Empty).Trim(), "queue", StringComparison.OrdinalIgnoreCase) || string.Equals((target ?? string.Empty).Trim(), "queued", StringComparison.OrdinalIgnoreCase) || string.Equals((target ?? string.Empty).Trim(), "队列", StringComparison.OrdinalIgnoreCase);
}

static bool IsAllRobotTarget(string? target)
{
    return string.Equals((target ?? string.Empty).Trim(), "all", StringComparison.OrdinalIgnoreCase)
        || string.Equals((target ?? string.Empty).Trim(), "*", StringComparison.OrdinalIgnoreCase)
        || string.Equals((target ?? string.Empty).Trim(), "全部", StringComparison.OrdinalIgnoreCase);
}

static string NormalizeRobotBulkTarget(string? target)
{
    var normalized = (target ?? string.Empty).Trim();
    if (IsAllRobotTarget(normalized))
    {
        return "all";
    }

    return string.Equals(normalized, "队列", StringComparison.OrdinalIgnoreCase) ? "queue" : normalized.ToLowerInvariant();
}

static string BuildGmPlayerKickTarget(string? characterName)
{
    return "GameSvr:Player:Kick:" + (characterName ?? string.Empty).Trim();
}

static string BuildGmCommandTarget(string? commandLine)
{
    var normalized = (commandLine ?? string.Empty).Trim();
    if (string.IsNullOrWhiteSpace(normalized))
    {
        return string.Empty;
    }

    if (!normalized.StartsWith('@'))
    {
        normalized = "@" + normalized;
    }

    return "GameSvr:Command:" + normalized;
}

static string BuildGmModerationTarget(string? operation, string? target)
{
    return "GameSvr:Moderation:" + (operation ?? string.Empty).Trim() + ":" + (target ?? string.Empty).Trim();
}

static string BuildGmMailCompensationTarget(string? receiverName)
{
    return "GameSvr:MailCompensation:" + (receiverName ?? string.Empty).Trim();
}

static string BuildServiceControlTarget(string? serviceKey)
{
    return "Service:" + (serviceKey ?? string.Empty).Trim();
}

static string BuildServiceBulkControlTarget()
{
    return "Service:All";
}

static async ValueTask<AdminEnvirScriptDebugHistoryDto> BuildEnvirScriptDebugHistoryAsync(
    IAdminAuditLogReader auditLogReader,
    string? relativePath,
    int? take,
    CancellationToken cancellationToken)
{
    var normalizedRelativePath = NormalizeEnvirScriptDebugPath(relativePath);
    var normalizedTake = Math.Clamp(take ?? 20, 1, 100);
    var recent = await auditLogReader.GetRecentAsync(500, cancellationToken);
    var matched = recent.Items
        .Where(static item => string.Equals(item.Action, "DebugEnvirCSharpScript", StringComparison.OrdinalIgnoreCase))
        .Select(BuildEnvirScriptDebugHistoryItem)
        .Where(item => MatchesEnvirScriptDebugHistoryPath(item, normalizedRelativePath))
        .ToArray();

    var returned = matched.Take(normalizedTake).ToArray();
    return new AdminEnvirScriptDebugHistoryDto
    {
        GeneratedAtUtc = DateTimeOffset.UtcNow,
        RelativePath = normalizedRelativePath,
        Take = normalizedTake,
        TotalMatchedCount = matched.Length,
        ReturnedCount = returned.Length,
        Items = returned
    };
}

static AdminEnvirScriptDebugHistoryItemDto BuildEnvirScriptDebugHistoryItem(AdminAuditLogEntryDto entry)
{
    AdminEnvirScriptDebugResultDto? result = null;
    if (!string.IsNullOrWhiteSpace(entry.AfterSnapshot))
    {
        try
        {
            result = JsonSerializer.Deserialize<AdminEnvirScriptDebugResultDto>(
                entry.AfterSnapshot,
                new JsonSerializerOptions(JsonSerializerDefaults.Web));
        }
        catch (JsonException)
        {
            result = null;
        }
    }

    var relativePath = NormalizeEnvirScriptDebugPath(FirstNonEmpty(result?.RelativePath, ExtractEnvirScriptDebugTarget(entry.Target)));
    var status = FirstNonEmpty(result?.Status, ExtractKeyValueString(entry.Diff, "DebugStatus"), entry.Result);
    var canPassRuntimeValidation = result?.CanPassRuntimeValidation
        ?? string.Equals(entry.Result, "Success", StringComparison.OrdinalIgnoreCase);

    return new AdminEnvirScriptDebugHistoryItemDto
    {
        AuditId = entry.Id,
        OccurredAtUtc = entry.OccurredAtUtc,
        Actor = entry.Actor,
        ClientIp = entry.ClientIp ?? string.Empty,
        Result = entry.Result,
        RelativePath = relativePath,
        DisplayName = FirstNonEmpty(result?.DisplayName, Path.GetFileName(relativePath), relativePath),
        Status = status,
        Summary = FirstNonEmpty(result?.Summary, entry.Detail, status),
        CanPassRuntimeValidation = canPassRuntimeValidation,
        AnalyzedUnsavedContent = result?.AnalyzedUnsavedContent ?? false,
        SyntaxErrorCount = result?.SyntaxErrorCount ?? ExtractKeyValueInt(entry.Diff, "SyntaxErrors"),
        SyntaxWarningCount = result?.SyntaxWarningCount ?? ExtractKeyValueInt(entry.Diff, "SyntaxWarnings"),
        RegisterMethodCount = result?.RegisterMethodCount ?? ExtractKeyValueInt(entry.Diff, "RegisterMethods"),
        Reason = FirstNonEmpty(result?.Reason, ExtractDelimitedDetailValue(entry.Detail, "原因=")),
        SnapshotBackupPath = FirstNonEmpty(result?.SnapshotBackup?.BackupPath, ExtractDelimitedDetailValue(entry.Detail, "备份=")),
        Error = FirstNonEmpty(entry.Exception, result is { CanPassRuntimeValidation: false } ? result.Summary : string.Empty)
    };
}

static bool MatchesEnvirScriptDebugHistoryPath(AdminEnvirScriptDebugHistoryItemDto item, string relativePath)
{
    return string.IsNullOrWhiteSpace(relativePath)
        || string.Equals(NormalizeEnvirScriptDebugPath(item.RelativePath), relativePath, StringComparison.OrdinalIgnoreCase);
}

static string ExtractEnvirScriptDebugTarget(string? target)
{
    const string prefix = "EnvirScriptDebug:";
    var normalized = NormalizeEnvirScriptDebugPath(target);
    return normalized.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
        ? NormalizeEnvirScriptDebugPath(normalized[prefix.Length..])
        : normalized;
}

static string NormalizeEnvirScriptDebugPath(string? path)
{
    return (path ?? string.Empty).Trim().Replace('\\', '/').TrimStart('/');
}

static string ExtractKeyValueString(string? value, string key)
{
    if (string.IsNullOrWhiteSpace(value))
    {
        return string.Empty;
    }

    var segments = value.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    foreach (var segment in segments)
    {
        var separatorIndex = segment.IndexOf('=', StringComparison.Ordinal);
        if (separatorIndex <= 0)
        {
            continue;
        }

        if (string.Equals(segment[..separatorIndex].Trim(), key, StringComparison.OrdinalIgnoreCase))
        {
            return segment[(separatorIndex + 1)..].Trim();
        }
    }

    return string.Empty;
}

static int ExtractKeyValueInt(string? value, string key)
{
    return int.TryParse(ExtractKeyValueString(value, key), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var parsed)
        ? parsed
        : 0;
}

static string ExtractDelimitedDetailValue(string? detail, string marker)
{
    if (string.IsNullOrWhiteSpace(detail) || string.IsNullOrEmpty(marker))
    {
        return string.Empty;
    }

    var markerIndex = detail.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
    if (markerIndex < 0)
    {
        return string.Empty;
    }

    var startIndex = markerIndex + marker.Length;
    var value = detail[startIndex..];
    var endIndex = value.Length;
    var chineseCommaIndex = value.IndexOf('，', StringComparison.Ordinal);
    if (chineseCommaIndex >= 0)
    {
        endIndex = Math.Min(endIndex, chineseCommaIndex);
    }

    var commaIndex = value.IndexOf(',', StringComparison.Ordinal);
    if (commaIndex >= 0)
    {
        endIndex = Math.Min(endIndex, commaIndex);
    }

    return value[..endIndex].Trim();
}

static async ValueTask<AdminGmMailCompensationHistoryDto> BuildGmMailCompensationHistoryAsync(
    IAdminAuditLogReader auditLogReader,
    string? keyword,
    int? take,
    CancellationToken cancellationToken)
{
    var normalizedKeyword = (keyword ?? string.Empty).Trim();
    var normalizedTake = Math.Clamp(take ?? 100, 1, 200);
    var recent = await auditLogReader.GetRecentAsync(500, cancellationToken);
    var matched = recent.Items
        .Where(static item => string.Equals(item.Action, "SendGameServerMailCompensation", StringComparison.OrdinalIgnoreCase))
        .Select(BuildGmMailCompensationHistoryItem)
        .Where(item => MatchesGmMailCompensationKeyword(item, normalizedKeyword))
        .ToArray();

    var returned = matched.Take(normalizedTake).ToArray();
    return new AdminGmMailCompensationHistoryDto
    {
        GeneratedAtUtc = DateTimeOffset.UtcNow,
        Keyword = normalizedKeyword,
        Take = normalizedTake,
        TotalMatchedCount = matched.Length,
        ReturnedCount = returned.Length,
        Items = returned
    };
}

static AdminGmMailCompensationHistoryItemDto BuildGmMailCompensationHistoryItem(AdminAuditLogEntryDto entry)
{
    GameServerAdminMailCompensationResultDto? result = null;
    if (!string.IsNullOrWhiteSpace(entry.AfterSnapshot))
    {
        try
        {
            result = JsonSerializer.Deserialize<GameServerAdminMailCompensationResultDto>(
                entry.AfterSnapshot,
                new JsonSerializerOptions(JsonSerializerDefaults.Web));
        }
        catch (JsonException)
        {
            result = null;
        }
    }

    JsonDocument? detailDocument = null;
    try
    {
        if (!string.IsNullOrWhiteSpace(entry.Detail))
        {
            detailDocument = JsonDocument.Parse(entry.Detail);
        }

        var root = detailDocument?.RootElement;
        var request = default(JsonElement);
        var hasRequest = root.HasValue && TryGetJsonProperty(root.Value, "request", out request);
        var diff = TryParseJsonDocument(entry.Diff);
        try
        {
            var diffRoot = diff?.RootElement;
            var receiverName = FirstNonEmpty(
                result?.ReceiverName,
                hasRequest ? GetJsonString(request, "receiverName") : string.Empty,
                diffRoot.HasValue ? GetJsonString(diffRoot.Value, "receiverName") : string.Empty,
                ExtractGmMailCompensationTarget(entry.Target));
            var senderName = FirstNonEmpty(result?.SenderName, hasRequest ? GetJsonString(request, "senderName") : string.Empty);
            var receiverAccount = result?.ReceiverAccount ?? string.Empty;
            var reasonPreview = FirstNonEmpty(result?.Reason, hasRequest ? GetJsonString(request, "reasonPreview") : string.Empty);
            var error = FirstNonEmpty(
                root.HasValue ? GetJsonString(root.Value, "error") : string.Empty,
                entry.Exception,
                result is { Success: false } ? result.Reason : string.Empty);
            var itemCount = result?.ItemCount ?? (hasRequest ? GetMailCompensationRequestItemCount(request) : 0);
            var gold = result?.Gold ?? (hasRequest ? GetJsonLong(request, "gold") : 0);
            var parcelId = result?.ParcelId ?? (diffRoot.HasValue ? GetJsonInt(diffRoot.Value, "parcelId") : 0);

            return new AdminGmMailCompensationHistoryItemDto
            {
                AuditId = entry.Id,
                OccurredAtUtc = entry.OccurredAtUtc,
                Actor = entry.Actor,
                ClientIp = entry.ClientIp ?? string.Empty,
                Result = entry.Result,
                ParcelId = parcelId,
                ReceiverName = receiverName,
                ReceiverAccount = receiverAccount,
                SenderName = senderName,
                Gold = gold,
                ItemCount = itemCount,
                ReasonPreview = reasonPreview,
                Summary = FirstNonEmpty(result?.Summary, error, "邮件补偿记录"),
                Error = error
            };
        }
        finally
        {
            diff?.Dispose();
        }
    }
    finally
    {
        detailDocument?.Dispose();
    }
}

static bool MatchesGmMailCompensationKeyword(AdminGmMailCompensationHistoryItemDto item, string keyword)
{
    if (string.IsNullOrWhiteSpace(keyword))
    {
        return true;
    }

    return ContainsIgnoreCase(item.ReceiverName, keyword)
        || ContainsIgnoreCase(item.ReceiverAccount, keyword)
        || ContainsIgnoreCase(item.SenderName, keyword)
        || ContainsIgnoreCase(item.Actor, keyword)
        || ContainsIgnoreCase(item.ReasonPreview, keyword)
        || ContainsIgnoreCase(item.Summary, keyword)
        || ContainsIgnoreCase(item.Error, keyword);
}

static bool ContainsIgnoreCase(string? value, string keyword)
{
    return (value ?? string.Empty).IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0;
}

static JsonDocument? TryParseJsonDocument(string? json)
{
    if (string.IsNullOrWhiteSpace(json))
    {
        return null;
    }

    try
    {
        return JsonDocument.Parse(json);
    }
    catch (JsonException)
    {
        return null;
    }
}

static bool TryGetJsonProperty(JsonElement element, string name, out JsonElement property)
{
    if (element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out property))
    {
        return true;
    }

    property = default;
    return false;
}

static string GetJsonString(JsonElement element, string name)
{
    if (!TryGetJsonProperty(element, name, out var property) || property.ValueKind == JsonValueKind.Null)
    {
        return string.Empty;
    }

    return property.ValueKind == JsonValueKind.String
        ? property.GetString() ?? string.Empty
        : property.ToString();
}

static long GetJsonLong(JsonElement element, string name)
{
    if (!TryGetJsonProperty(element, name, out var property))
    {
        return 0;
    }

    if (property.ValueKind == JsonValueKind.Number && property.TryGetInt64(out var value))
    {
        return value;
    }

    return long.TryParse(property.ToString(), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var parsed)
        ? parsed
        : 0;
}

static int GetJsonInt(JsonElement element, string name)
{
    var value = GetJsonLong(element, name);
    return value > int.MaxValue ? int.MaxValue : value < int.MinValue ? int.MinValue : (int)value;
}

static int GetMailCompensationRequestItemCount(JsonElement request)
{
    if (!TryGetJsonProperty(request, "items", out var items) || items.ValueKind != JsonValueKind.Array)
    {
        return 0;
    }

    var total = 0;
    foreach (var item in items.EnumerateArray())
    {
        total += Math.Max(0, GetJsonInt(item, "count"));
    }

    return total;
}

static string ExtractGmMailCompensationTarget(string? target)
{
    const string prefix = "GameSvr:MailCompensation:";
    var normalized = (target ?? string.Empty).Trim();
    return normalized.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? normalized[prefix.Length..] : normalized;
}

static string FirstNonEmpty(params string?[] values)
{
    foreach (var value in values)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            return value.Trim();
        }
    }

    return string.Empty;
}

static string BuildDatabaseTableBackupTarget(string? provider, IReadOnlyList<string>? tableNames)
{
    var normalizedProvider = string.Equals((provider ?? string.Empty).Trim(), "MySQL", StringComparison.OrdinalIgnoreCase)
        || string.Equals((provider ?? string.Empty).Trim(), "MySql", StringComparison.OrdinalIgnoreCase)
            ? "MySQL"
            : "SQLite";
    var tables = (tableNames ?? Array.Empty<string>())
        .Select(static item => (item ?? string.Empty).Trim())
        .Where(static item => !string.IsNullOrWhiteSpace(item))
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .OrderBy(static item => item, StringComparer.OrdinalIgnoreCase);
    return "DatabaseTables:" + normalizedProvider + ":" + string.Join(",", tables);
}

static string BuildDatabaseConditionalBackupTarget(string? provider, string? conditionKind, string? value)
{
    var normalizedProvider = string.Equals((provider ?? string.Empty).Trim(), "MySQL", StringComparison.OrdinalIgnoreCase)
        || string.Equals((provider ?? string.Empty).Trim(), "MySql", StringComparison.OrdinalIgnoreCase)
            ? "MySQL"
            : "SQLite";
    var normalizedKind = string.Equals((conditionKind ?? string.Empty).Trim(), "Account", StringComparison.OrdinalIgnoreCase)
        ? "Account"
            : "CharacterName";
    return "DatabaseCondition:" + normalizedProvider + ":" + normalizedKind + ":" + (value ?? string.Empty).Trim();
}

static string BuildDatabaseRestoreTarget(string? backupPath)
{
    return "DatabaseRestore:" + (backupPath ?? string.Empty).Trim();
}

static string BuildDatabaseCrudTarget(string operation, string? provider, string? tableName, IReadOnlyDictionary<string, string?>? key)
{
    var normalizedProvider = string.Equals((provider ?? string.Empty).Trim(), "MySQL", StringComparison.OrdinalIgnoreCase)
        || string.Equals((provider ?? string.Empty).Trim(), "MySql", StringComparison.OrdinalIgnoreCase)
            ? "MySQL"
            : "SQLite";
    var keyText = key is null || key.Count == 0
        ? "new"
        : string.Join(
            "|",
            key
                .OrderBy(static item => item.Key, StringComparer.OrdinalIgnoreCase)
                .Select(static item => item.Key + "=" + (item.Value ?? "<null>")));
    return "DatabaseCrud:" + (operation ?? string.Empty).Trim() + ":" + normalizedProvider + ":" + (tableName ?? string.Empty).Trim() + ":" + keyText;
}

static string BuildAccountOperationTarget(string operation, string account)
{
    return "Account:" + (operation ?? string.Empty).Trim() + ":" + (account ?? string.Empty).Trim();
}

static string BuildCharacterOperationTarget(string operation, long characterId)
{
    return "Character:" + (operation ?? string.Empty).Trim() + ":" + characterId.ToString(System.Globalization.CultureInfo.InvariantCulture);
}

static string BuildHeroOperationTarget(string operation, long heroId)
{
    return "Hero:" + (operation ?? string.Empty).Trim() + ":" + heroId.ToString(System.Globalization.CultureInfo.InvariantCulture);
}

static string BuildGuildOperationTarget(string operation, string guildName)
{
    return "Guild:" + (operation ?? string.Empty).Trim() + ":" + (guildName ?? string.Empty).Trim();
}

static string BuildRuntimeConfigTarget(string? moduleKey)
{
    return "RuntimeConfig:" + (moduleKey ?? string.Empty).Trim().ToLowerInvariant();
}

static string BuildRuntimeDatabaseConnectionTarget(string? moduleKey)
{
    return BuildRuntimeConfigTarget(moduleKey) + ":DatabaseConnection";
}

static string BuildScriptHotReloadTarget()
{
    return "GameSvr:CSharpScripts:Reload";
}

static string BuildRuntimeGlobalVarTarget(string? name)
{
    return "GameSvr:Runtime:GlobalVar:" + (name ?? string.Empty).Trim();
}

static string BuildRuntimeMapVarTarget(string? mapName, string? name)
{
    return "GameSvr:Runtime:MapVar:" + (mapName ?? string.Empty).Trim() + ":" + (name ?? string.Empty).Trim();
}

static string BuildRuntimePlayerVarTarget(string? characterName, string? name)
{
    return "GameSvr:Runtime:PlayerVar:" + (characterName ?? string.Empty).Trim() + ":" + (name ?? string.Empty).Trim();
}

static string BuildRuntimeGlobalValueTarget(string? group, int index)
{
    return "GameSvr:Runtime:GlobalValue:" + (group ?? string.Empty).Trim() + ":" + index.ToString(System.Globalization.CultureInfo.InvariantCulture);
}

static string BuildRuntimeRobotInventoryTarget(string? action, string? characterName, int makeIndex, int slotIndex)
{
    return "GameSvr:Runtime:RobotInventory:" + (action ?? string.Empty).Trim()
        + ":" + (characterName ?? string.Empty).Trim()
        + ":" + makeIndex.ToString(System.Globalization.CultureInfo.InvariantCulture)
        + ":" + slotIndex.ToString(System.Globalization.CultureInfo.InvariantCulture);
}

static async ValueTask<IResult?> ValidateRuntimeWriteChallengeAsync(HttpContext httpContext, string target, CancellationToken cancellationToken)
{
    await ValueTask.CompletedTask;
    return null;
}

static string BuildEnvirTextSaveTarget(string? relativePath)
{
    return "EnvirText:" + (relativePath ?? string.Empty).Trim().Replace('\\', '/');
}

static string BuildEnvirScriptDebugTarget(string? relativePath)
{
    return "EnvirScriptDebug:" + (relativePath ?? string.Empty).Trim().Replace('\\', '/');
}

static string BuildEnvirResourceRenameTarget(string? relativePath, string? newFileName)
{
    return "EnvirResourceRename:"
        + (relativePath ?? string.Empty).Trim().Replace('\\', '/')
        + "=>"
        + (newFileName ?? string.Empty).Trim();
}

static string BuildEnvirResourceDeleteTarget(string? relativePath)
{
    return "EnvirResourceDelete:" + (relativePath ?? string.Empty).Trim().Replace('\\', '/');
}

static string BuildEnvirImportTarget(string? targetDirectory, IReadOnlyList<string>? fileNames)
{
    var directory = (targetDirectory ?? string.Empty).Trim().Replace('\\', '/');
    var files = fileNames is null
        ? string.Empty
        : string.Join(",", fileNames.Select(name => (name ?? string.Empty).Trim()).OrderBy(name => name, StringComparer.OrdinalIgnoreCase));
    return "EnvirImport:" + directory + ":" + files;
}

static IResult BuildGameServerUnavailableResult(Exception ex)
{
    return Results.Json(new
    {
        error = "gamesvr_unavailable",
        message = "运行端本地管理服务不可用：" + ex.Message
    }, statusCode: StatusCodes.Status503ServiceUnavailable);
}

static IResult BuildRuntimeTuningUnavailableResult(string serviceName, Exception ex)
{
    return Results.Json(new
    {
        error = "runtime_tuning_unavailable",
        service = serviceName,
        message = serviceName + " 本地运行参数服务不可用：" + ex.Message
    }, statusCode: StatusCodes.Status503ServiceUnavailable);
}

static async ValueTask<bool> IsAuthorizedLocalApiRequestAsync(HttpContext httpContext, string requiredScope, CancellationToken cancellationToken)
{
    if (!IsLoopbackRequest(httpContext))
    {
        return false;
    }

    if (!httpContext.Request.Headers.TryGetValue("Authorization", out var authorizationHeader))
    {
        return false;
    }

    var value = authorizationHeader.ToString();
    if (!value.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
    {
        return false;
    }

    var token = value["Bearer ".Length..].Trim();
    if (string.IsNullOrWhiteSpace(token))
    {
        return false;
    }

    var tokenService = httpContext.RequestServices.GetRequiredService<IAdminLocalApiTokenService>();
    return await tokenService.ValidateAsync(token, requiredScope, cancellationToken);
}

static bool HasExplicitUrlBinding(IConfiguration configuration)
{
    return HasText(configuration["urls"])
        || HasText(configuration["ASPNETCORE_URLS"])
        || HasText(configuration["DOTNET_URLS"])
        || configuration.GetSection("Kestrel:Endpoints").GetChildren().Any();
}

static bool HasText(string? value)
{
    return !string.IsNullOrWhiteSpace(value);
}
