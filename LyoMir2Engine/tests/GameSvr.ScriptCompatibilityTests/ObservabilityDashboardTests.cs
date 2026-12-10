using System.Text;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class ObservabilityDashboardTests
{
    [Fact]
    public void BlazorDashboardIsAuthorizedRefreshableResponsiveAndCoversRequiredViews()
    {
        string root = FindRepositoryRoot();
        string page = Read(root, "AdminWeb", "Components", "Pages", "Observability.razor");
        string styles = Read(root, "AdminWeb", "Components", "Pages", "Observability.razor.css");
        string navigation = Read(root, "AdminWeb", "Components", "Layout", "NavMenu.razor");

        Assert.Contains("@page \"/modules/observability\"", page, StringComparison.Ordinal);
        Assert.Contains("[Authorize(Policy = AdminPermissionNames.PageAccess)]", page, StringComparison.Ordinal);
        Assert.Contains("@implements IAsyncDisposable", page, StringComparison.Ordinal);
        Assert.Contains("GetMetricsSnapshotAsync", page, StringComparison.Ordinal);
        Assert.Contains("GetRobotHostOverviewAsync", page, StringComparison.Ordinal);
        Assert.DoesNotContain("GetRobotsAsync", page, StringComparison.Ordinal);
        Assert.Contains("PeriodicTimer", page, StringComparison.Ordinal);
        Assert.Contains("自动刷新", page, StringComparison.Ordinal);
        Assert.Contains("分片负载", page, StringComparison.Ordinal);
        Assert.Contains("假人宿主", page, StringComparison.Ordinal);
        Assert.Contains("AI 决策预算", page, StringComparison.Ordinal);
        Assert.Contains("网络与持久化积压", page, StringComparison.Ordinal);
        Assert.Contains("RobotHostOverviewPanel", page, StringComparison.Ordinal);
        Assert.Contains("动态运行参数", page, StringComparison.Ordinal);
        Assert.Contains("PreviewGameTuningAsync", page, StringComparison.Ordinal);
        Assert.Contains("PreviewDatabaseTuningAsync", page, StringComparison.Ordinal);
        Assert.Contains("AdminPermissionNames.ConfigSave", page, StringComparison.Ordinal);
        Assert.Contains("AdminSensitiveActionCard", page, StringComparison.Ordinal);
        Assert.Contains("四级过载保护", page, StringComparison.Ordinal);
        Assert.Contains("ProtectiveLoginRejection", page, StringComparison.Ordinal);
        Assert.Contains("HumanLoginsProtectiveRejectedTotal", page, StringComparison.Ordinal);
        Assert.Contains("降级审计", page, StringComparison.Ordinal);
        Assert.Contains("GetOverloadAuditAsync", page, StringComparison.Ordinal);
        Assert.Contains("WriteFailuresTotal", page, StringComparison.Ordinal);
        Assert.Contains("sustained_queue_backlog", page, StringComparison.Ordinal);
        Assert.Contains("database_queue", page, StringComparison.Ordinal);

        Assert.Contains("grid-template-columns", styles, StringComparison.Ordinal);
        Assert.Contains("role=\"progressbar\"", page, StringComparison.Ordinal);
        Assert.Contains("@media (max-width: 980px)", styles, StringComparison.Ordinal);
        Assert.Contains("@media (max-width: 620px)", styles, StringComparison.Ordinal);
        Assert.Contains("min-width: 0", styles, StringComparison.Ordinal);
        Assert.Contains("runtime-tuning-layout", styles, StringComparison.Ordinal);
        Assert.Contains("observability-overload-summary", styles, StringComparison.Ordinal);
        Assert.Contains("observability-overload-audit-health", styles, StringComparison.Ordinal);
        Assert.Contains("(\"observability\", \"运行观测\", \"pulse\")", navigation, StringComparison.Ordinal);
    }

    [Fact]
    public void RuntimeTuningRoutesKeepProcessOwnershipAuthorizationAndAuditBoundaries()
    {
        string root = FindRepositoryRoot();
        string gameRoutes = Read(root, "GameSvr", "GameAdminHostedService.cs");
        string databaseRoutes = Read(root, "DBSvr", "DbsAdminHostedService.cs");
        string adminProgram = Read(root, "AdminWeb", "Program.cs");
        string proxy = Read(root, "AdminWeb", "RuntimeTuningProxyService.cs");
        string executor = Read(root, "DBSvr", "DB", "PlayDataSaveExecutor.cs");
        string world = Read(root, "GameSvr", "UsrSystem", "UserEngineRuntimeTuning.cs");

        Assert.Contains("MapPut(\"/runtime/tuning\"", gameRoutes, StringComparison.Ordinal);
        Assert.Contains("MapPut(\"/runtime/tuning\"", databaseRoutes, StringComparison.Ordinal);
        Assert.Contains("IsLoopback", databaseRoutes, StringComparison.Ordinal);
        Assert.Contains("Authorization", databaseRoutes, StringComparison.Ordinal);
        Assert.Contains("ApplyPendingRuntimeTuning", world, StringComparison.Ordinal);
        Assert.Contains("CaptureForTransaction", executor, StringComparison.Ordinal);

        Assert.Contains("UpdateGameServerRuntimeTuning", proxy, StringComparison.Ordinal);
        Assert.Contains("UpdateDatabaseServerRuntimeTuning", proxy, StringComparison.Ordinal);
        Assert.Contains("BeforeSnapshot", proxy, StringComparison.Ordinal);
        Assert.Contains("AfterSnapshot", proxy, StringComparison.Ordinal);

        foreach (string process in new[] { "gamesvr", "dbsvr" })
        {
            int route = adminProgram.IndexOf(
                $"MapPut(\"/api/admin/observability/runtime-tuning/{process}\"",
                StringComparison.Ordinal);
            int authorization = adminProgram.IndexOf(
                ").RequireAuthorization(AdminPermissionNames.ConfigSave);",
                route,
                StringComparison.Ordinal);
            Assert.True(route >= 0 && authorization > route);
        }
    }

    [Fact]
    public void DedicatedRobotHostEndpointAvoidsSerializingFullRobotListsAndRemainsAuthorized()
    {
        string root = FindRepositoryRoot();
        string service = Read(root, "GameSvr", "GameAdminRobotService.cs");
        string hostService = Read(root, "GameSvr", "GameAdminRobotHostOverviewService.cs");
        string hostedRoutes = Read(root, "GameSvr", "GameAdminHostedService.cs");
        string proxy = Read(root, "AdminWeb", "GameServerRuntimeProxyService.cs");
        string adminProgram = Read(root, "AdminWeb", "Program.cs");

        int overviewStart = service.IndexOf("GetHostOverview()", StringComparison.Ordinal);
        int listStart = service.IndexOf("GetRobots(", overviewStart, StringComparison.Ordinal);
        Assert.True(overviewStart >= 0 && listStart > overviewStart);
        string overviewMethod = service[overviewStart..listStart];
        Assert.Contains("SnapshotActiveAIPlayObjects", overviewMethod, StringComparison.Ordinal);
        Assert.Contains("GameAdminRobotHostActiveSummary", overviewMethod, StringComparison.Ordinal);
        Assert.DoesNotContain("GameServerAdminActiveRobotDto", overviewMethod, StringComparison.Ordinal);
        Assert.DoesNotContain("GameServerAdminQueuedRobotDto", overviewMethod, StringComparison.Ordinal);
        Assert.Contains("GameAdminRobotHostActiveSummary", hostService, StringComparison.Ordinal);

        Assert.Contains("MapGet(\"/runtime/robots/host-overview\"", hostedRoutes, StringComparison.Ordinal);
        Assert.Contains("GetAsync<GameServerAdminRobotHostOverviewDto>(\"/runtime/robots/host-overview\"", proxy, StringComparison.Ordinal);
        int routeIndex = adminProgram.IndexOf(
            "MapGet(\"/api/admin/observability/robot-host\"",
            StringComparison.Ordinal);
        int authorizationIndex = adminProgram.IndexOf(
            ").RequireAuthorization(AdminPermissionNames.PageAccess);",
            routeIndex,
            StringComparison.Ordinal);
        Assert.True(routeIndex >= 0 && authorizationIndex > routeIndex);
    }

    private static string Read(string root, params string[] segments)
    {
        var pathSegments = new string[segments.Length + 1];
        pathSegments[0] = root;
        Array.Copy(segments, 0, pathSegments, 1, segments.Length);
        return File.ReadAllText(Path.Combine(pathSegments), Encoding.UTF8);
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("未找到 LyoMir2.sln。");
    }
}
