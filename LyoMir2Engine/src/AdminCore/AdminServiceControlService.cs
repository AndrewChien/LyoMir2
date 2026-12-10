using System.Diagnostics;
using System.Globalization;
using System.Net.NetworkInformation;
using System.Text;
using System.Text.Json;
using AdminContracts;

namespace AdminCore;

public sealed class AdminServiceControlService : IAdminServiceControlService
{
    private const int DefaultGracefulStopMilliseconds = 15000;
    private const int EngineGracefulStopMilliseconds = 120000;
    private const string GameServerKey = "GameSvr";
    private const string JsonPortSection = "$json";
    private static readonly TimeSpan StartVerifyTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan StopVerifyTimeout = TimeSpan.FromSeconds(3);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly AdminServiceDefinition[] Definitions =
    [
        new("DBSvr", "角色数据库服务", "DBServer", "DBSvr.exe", "dbsvr.conf", 10, 80, [],
        [
            new("角色库服务端口", "Setup", "ServerPort", 6000),
            new("角色库网关端口", "Setup", "GatePort", 5100)
        ]),
        new("LoginSvr", "登录服务", "LoginSrv", "LoginSvr.exe", "Logsrv.conf", 20, 70, [],
        [
            new("登录网关接入端口", "Server", "GatePort", 5500),
            new("游戏服务接入端口", "Server", "ServerPort", 5600)
        ]),
        new("GameSvr", "游戏主服务", "Mir200", "GameSvr.exe", "Server.conf", 30, 60, ["DBSvr", "LoginSvr"],
        [
            new("游戏网关接入端口", "Server", "GatePort", 5000),
            new("消息服务端口", "Server", "MsgSrvPort", 4900)
        ]),
        new("GameGate", "游戏网关", "RunGate", "GameGate.exe", "config.conf", 40, 50, ["GameSvr"],
        [
            new("玩家接入端口 0", "GameGate", "GatePort0", 7200),
            new("玩家接入端口 1", "GameGate", "GatePort1", 7201),
            new("玩家接入端口 2", "GameGate", "GatePort2", 7202)
        ]),
        new("LoginGate", "登录网关", "LoginGate", "LoginGate.exe", "config.conf", 50, 40, ["LoginSvr"],
        [
            new("登录客户端接入端口", "LoginGate", "GatePort0", 7000)
        ]),
        new("SelGate", "选服网关", "SelGate", "SelGate.exe", "config.conf", 60, 30, ["DBSvr", "LoginSvr"],
        [
            new("选服客户端接入端口", "SelGate", "GatePort0", 7100)
        ]),
        new("CloudGate", "云网关", "CloudGate", "CloudGate.exe", "config.conf", 70, 20, ["GameSvr"],
        [
            new("云网关接入端口 1", "CloudGate", "GatePort1", 7900),
            new("云网关接入端口 2", "CloudGate", "GatePort2", 7901)
        ]),
        new("MiniResSrv", "微端资源服务", "MiniResSrv", "MiniResSrv.exe", "Config.json", 80, 10, [],
        [
            new("微端资源端口", JsonPortSection, "port", 8742)
        ])
    ];

    private readonly AdminProjectOptions options;
    private readonly IAdminAuditSink auditSink;
    private readonly IAdminRuntimeSnapshotService snapshotService;

    public AdminServiceControlService(
        AdminProjectOptions options,
        IAdminAuditSink auditSink,
        IAdminRuntimeSnapshotService snapshotService)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
        this.auditSink = auditSink ?? throw new ArgumentNullException(nameof(auditSink));
        this.snapshotService = snapshotService ?? throw new ArgumentNullException(nameof(snapshotService));
    }

    public ValueTask<AdminServiceControlOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var definitions = GetAllowedDefinitions();
        var portListeners = GetTcpPortListeners();
        var services = definitions
            .Select(definition => BuildItem(definition, definitions, portListeners))
            .OrderBy(static item => item.StartOrder)
            .ToArray();
        return ValueTask.FromResult(new AdminServiceControlOverviewDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            BuildRoot = options.BuildRoot,
            ServiceCount = services.Length,
            RunningCount = services.Count(static item => item.IsRunning),
            DependencyReadyCount = services.Count(static item => item.ExecutableExists && item.ConfigExists && item.DependenciesSatisfied),
            DependencyBlockedCount = services.Count(static item => item.ExecutableExists && !item.DependenciesSatisfied),
            PortCheckCount = services.Sum(static item => item.PortCount),
            PortHealthyCount = services.Sum(static item => item.HealthyPortCount),
            PortWarningCount = services.Sum(static item => item.WarningPortCount),
            Services = services
        });
    }

    public async ValueTask<AdminServiceControlResultDto> StartAsync(
        string actor,
        string? clientIp,
        AdminServiceControlRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var definitions = GetAllowedDefinitions();
        var target = ResolveDefinition(request.ServiceKey, definitions);
        var reason = NormalizeReason(request.Reason, allowEmpty: true);
        var targetBefore = BuildItem(target, definitions);
        if (!request.IncludeDependencies && !targetBefore.IsRunning && targetBefore.MissingDependencyKeys.Count > 0)
        {
            throw new InvalidOperationException("前置服务未运行：" + string.Join("、", targetBefore.MissingDependencyKeys) + "。请先启动前置服务，或勾选“连同依赖启动”。");
        }

        var plan = request.IncludeDependencies
            ? BuildStartPlan(target, definitions)
            : new[] { target };
        var relatedResults = new List<AdminServiceControlResultDto>();
        AdminServiceControlResultDto? targetResult = null;

        foreach (var definition in plan)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var result = await StartSingleAsync(actor, clientIp, definition, reason, definitions, cancellationToken).ConfigureAwait(false);
            if (definition.Key.Equals(target.Key, StringComparison.OrdinalIgnoreCase))
            {
                targetResult = result;
            }
            else
            {
                relatedResults.Add(result);
                if (!BuildBasicItem(definition).IsRunning)
                {
                    throw new InvalidOperationException("前置服务 " + definition.DisplayName + " 启动后未检测到运行进程，已停止继续启动后续服务。");
                }
            }
        }

        return AttachRelatedResults(targetResult ?? throw new InvalidOperationException("未获得服务启动结果。"), relatedResults);
    }

    public async ValueTask<AdminServiceBulkControlResultDto> StartAllAsync(
        string actor,
        string? clientIp,
        AdminServiceBulkControlRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var definitions = GetAllowedDefinitions();
        var reason = NormalizeReason(request.Reason, allowEmpty: true);
        var results = new List<AdminServiceControlResultDto>();
        foreach (var definition in definitions.OrderBy(static item => item.StartOrder))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var current = BuildItem(definition, definitions);
            if (!current.IsRunning && current.MissingDependencyKeys.Count > 0)
            {
                results.Add(await BuildSkippedControlResultAsync(
                    actor,
                    clientIp,
                    definition,
                    "启动",
                    "StartService",
                    reason,
                    definitions,
                    "前置服务未运行，已跳过：" + string.Join("、", current.MissingDependencyKeys) + "。",
                    cancellationToken).ConfigureAwait(false));
                continue;
            }

            try
            {
                results.Add(await StartSingleAsync(actor, clientIp, definition, reason, definitions, cancellationToken).ConfigureAwait(false));
            }
            catch (Exception ex) when (IsServiceControlException(ex))
            {
                results.Add(await BuildFailedControlResultAsync(actor, clientIp, definition, "启动", "StartService", reason, definitions, ex, cancellationToken).ConfigureAwait(false));
            }
        }

        return BuildBulkResult("一键启动", results);
    }

    public async ValueTask<AdminServiceControlResultDto> StopAsync(
        string actor,
        string? clientIp,
        AdminServiceControlRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var definitions = GetAllowedDefinitions();
        var target = ResolveDefinition(request.ServiceKey, definitions);
        var reason = NormalizeReason(request.Reason, allowEmpty: false);
        var targetBefore = BuildItem(target, definitions);
        if (!request.IncludeDependents && targetBefore.RunningDependentKeys.Count > 0)
        {
            throw new InvalidOperationException("下游服务仍在运行：" + string.Join("、", targetBefore.RunningDependentKeys) + "。请先停止下游服务，或勾选“同时停止下游”。");
        }

        var plan = request.IncludeDependents
            ? BuildStopPlan(target, definitions)
            : new[] { target };
        var relatedResults = new List<AdminServiceControlResultDto>();
        AdminServiceControlResultDto? targetResult = null;

        foreach (var definition in plan)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var result = await StopSingleAsync(actor, clientIp, definition, reason, definitions, request.Force, cancellationToken).ConfigureAwait(false);
            if (definition.Key.Equals(target.Key, StringComparison.OrdinalIgnoreCase))
            {
                targetResult = result;
            }
            else
            {
                relatedResults.Add(result);
            }
        }

        return AttachRelatedResults(targetResult ?? throw new InvalidOperationException("未获得服务停止结果。"), relatedResults);
    }

    public async ValueTask<AdminServiceBulkControlResultDto> StopAllAsync(
        string actor,
        string? clientIp,
        AdminServiceBulkControlRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var definitions = GetAllowedDefinitions();
        var reason = NormalizeReason(request.Reason, allowEmpty: false);
        var results = new List<AdminServiceControlResultDto>();
        var protectedUpstreamKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var definition in definitions.OrderBy(static item => item.StopOrder))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (protectedUpstreamKeys.Contains(definition.Key))
            {
                results.Add(await BuildSkippedControlResultAsync(
                    actor,
                    clientIp,
                    definition,
                    "停止",
                    "StopService",
                    reason,
                    definitions,
                    "仍有依赖它的下游服务未能优雅停止，已跳过，避免影响仍在运行的服务。",
                    cancellationToken).ConfigureAwait(false));
                continue;
            }

            try
            {
                var result = await StopSingleAsync(actor, clientIp, definition, reason, definitions, request.Force, cancellationToken).ConfigureAwait(false);
                results.Add(result);
                if (IsFailedAndStillRunning(result))
                {
                    AddUpstreamDependencyKeys(definition, definitions, protectedUpstreamKeys);
                }
            }
            catch (Exception ex) when (IsServiceControlException(ex))
            {
                var failed = await BuildFailedControlResultAsync(actor, clientIp, definition, "停止", "StopService", reason, definitions, ex, cancellationToken).ConfigureAwait(false);
                results.Add(failed);
                if (BuildItem(definition, definitions).IsRunning)
                {
                    AddUpstreamDependencyKeys(definition, definitions, protectedUpstreamKeys);
                }
            }
        }

        return BuildBulkResult("一键停止", results);
    }

    private async ValueTask<AdminServiceControlResultDto> StartSingleAsync(
        string actor,
        string? clientIp,
        AdminServiceDefinition definition,
        string reason,
        IReadOnlyList<AdminServiceDefinition> definitions,
        CancellationToken cancellationToken)
    {
        var before = BuildItem(definition, definitions);
        if (!before.ExecutableExists)
        {
            throw new FileNotFoundException("服务程序不存在，无法启动。", before.ExecutablePath);
        }

        if (before.IsRunning)
        {
            var skipped = BuildResult(definition, "启动", "Skipped", "服务已在运行中。", before.Processes.Select(static item => item.ProcessId), before, before);
            await WriteAuditAsync(actor, clientIp, definition, "StartService", reason, before, before, skipped, cancellationToken).ConfigureAwait(false);
            return skipped;
        }

        PrepareStopMarker(definition);
        var startInfo = new ProcessStartInfo
        {
            FileName = before.ExecutablePath,
            WorkingDirectory = before.WorkingDirectory,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        AddStopMarkerArguments(definition, startInfo);
        AddGameServerAdminApiArguments(definition, startInfo);
        using var process = Process.Start(startInfo) ?? throw new InvalidOperationException("服务启动失败，未获得进程信息。");
        await WaitForServiceStateAsync(definition, expectedRunning: true, StartVerifyTimeout, cancellationToken).ConfigureAwait(false);
        var after = BuildItem(definition, definitions);
        var message = after.IsRunning
            ? "服务已启动，进程 " + string.Join(",", after.Processes.Select(static item => item.ProcessId.ToString(CultureInfo.InvariantCulture)))
            : "已发起启动，但暂未检测到运行进程，请稍后刷新。";

        var result = BuildResult(definition, "启动", after.IsRunning ? "Success" : "Pending", message, after.Processes.Select(static item => item.ProcessId), before, after);
        await WriteAuditAsync(actor, clientIp, definition, "StartService", reason, before, after, result, cancellationToken).ConfigureAwait(false);
        return result;
    }

    private async ValueTask<AdminServiceControlResultDto> StopSingleAsync(
        string actor,
        string? clientIp,
        AdminServiceDefinition definition,
        string reason,
        IReadOnlyList<AdminServiceDefinition> definitions,
        bool force,
        CancellationToken cancellationToken)
    {
        var before = BuildItem(definition, definitions);
        if (!before.IsRunning)
        {
            var skipped = BuildResult(definition, "停止", "Skipped", "服务当前未运行。", Array.Empty<int>(), before, before);
            await WriteAuditAsync(actor, clientIp, definition, "StopService", reason, before, before, skipped, cancellationToken).ConfigureAwait(false);
            return skipped;
        }

        var stopped = new List<int>();
        var forceKilled = new List<int>();
        var failed = new List<int>();
        var gracefulDetails = new List<string>();
        var markerRequested = TryRequestStopMarker(definition, gracefulDetails);
        var forceKillAllowed = force && !IsForceKillProtected(definition);
        foreach (var processInfo in before.Processes)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                using var process = Process.GetProcessById(processInfo.ProcessId);
                var exited = process.HasExited;
                if (!exited && markerRequested)
                {
                    exited = process.WaitForExit(GetGracefulStopMilliseconds(definition));
                }

                if (!exited && TryCloseMainWindow(process))
                {
                    gracefulDetails.Add("已向 PID " + processInfo.ProcessId.ToString(CultureInfo.InvariantCulture) + " 发送窗口关闭请求。");
                    exited = process.WaitForExit(GetGracefulStopMilliseconds(definition));
                }
                else if (!exited && !markerRequested)
                {
                    gracefulDetails.Add("PID " + processInfo.ProcessId.ToString(CultureInfo.InvariantCulture) + " 未提供可用窗口关闭入口。");
                }

                if (exited)
                {
                    stopped.Add(processInfo.ProcessId);
                    continue;
                }

                if (forceKillAllowed)
                {
                    process.Kill(entireProcessTree: true);
                    if (process.WaitForExit(DefaultGracefulStopMilliseconds))
                    {
                        stopped.Add(processInfo.ProcessId);
                        forceKilled.Add(processInfo.ProcessId);
                    }
                    else
                    {
                        failed.Add(processInfo.ProcessId);
                    }
                }
                else
                {
                    failed.Add(processInfo.ProcessId);
                }
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                failed.Add(processInfo.ProcessId);
            }
        }

        await WaitForServiceStateAsync(definition, expectedRunning: false, StopVerifyTimeout, cancellationToken).ConfigureAwait(false);
        var after = BuildItem(definition, definitions);
        var resultStatus = failed.Count == 0 && !after.IsRunning ? "Success" : "Failed";
        var message = BuildStopResultMessage(definition, resultStatus, stopped, forceKilled, failed, after, force, gracefulDetails);
        var result = BuildResult(definition, "停止", resultStatus, message, stopped, before, after);
        await WriteAuditAsync(actor, clientIp, definition, "StopService", reason, before, after, result, cancellationToken).ConfigureAwait(false);
        return result;
    }

    private async ValueTask<AdminServiceControlResultDto> BuildFailedControlResultAsync(
        string actor,
        string? clientIp,
        AdminServiceDefinition definition,
        string operation,
        string auditAction,
        string reason,
        IReadOnlyList<AdminServiceDefinition> definitions,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var before = BuildItem(definition, definitions);
        var failed = BuildResult(definition, operation, "Failed", exception.Message, Array.Empty<int>(), before, before);
        await WriteAuditAsync(actor, clientIp, definition, auditAction, reason, before, before, failed, cancellationToken).ConfigureAwait(false);
        return failed;
    }

    private async ValueTask<AdminServiceControlResultDto> BuildSkippedControlResultAsync(
        string actor,
        string? clientIp,
        AdminServiceDefinition definition,
        string operation,
        string auditAction,
        string reason,
        IReadOnlyList<AdminServiceDefinition> definitions,
        string message,
        CancellationToken cancellationToken)
    {
        var before = BuildItem(definition, definitions);
        var skipped = BuildResult(definition, operation, "Skipped", message, before.Processes.Select(static item => item.ProcessId), before, before);
        await WriteAuditAsync(actor, clientIp, definition, auditAction, reason, before, before, skipped, cancellationToken).ConfigureAwait(false);
        return skipped;
    }

    private static AdminServiceBulkControlResultDto BuildBulkResult(string operation, IReadOnlyList<AdminServiceControlResultDto> results)
    {
        var successCount = results.Count(static item => string.Equals(item.Result, "Success", StringComparison.OrdinalIgnoreCase)
            || string.Equals(item.Result, "Pending", StringComparison.OrdinalIgnoreCase));
        var skippedCount = results.Count(static item => string.Equals(item.Result, "Skipped", StringComparison.OrdinalIgnoreCase));
        var failedCount = results.Count - successCount - skippedCount;
        var result = failedCount == 0 ? "Success" : "PartialFailed";
        var message = operation + "完成：成功 " + successCount.ToString(CultureInfo.InvariantCulture)
            + "，跳过 " + skippedCount.ToString(CultureInfo.InvariantCulture)
            + "，失败 " + failedCount.ToString(CultureInfo.InvariantCulture) + "。";
        return new AdminServiceBulkControlResultDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            Operation = operation,
            Result = result,
            Message = message,
            RequestedCount = results.Count,
            SuccessCount = successCount,
            SkippedCount = skippedCount,
            FailedCount = failedCount,
            Results = results
        };
    }

    private static bool IsServiceControlException(Exception exception)
    {
        return exception is ArgumentException
            or InvalidOperationException
            or FileNotFoundException
            or IOException
            or UnauthorizedAccessException
            or System.ComponentModel.Win32Exception;
    }

    private static bool IsFailedAndStillRunning(AdminServiceControlResultDto result)
    {
        return string.Equals(result.Result, "Failed", StringComparison.OrdinalIgnoreCase)
            && result.Service?.IsRunning == true;
    }

    private static void AddUpstreamDependencyKeys(
        AdminServiceDefinition definition,
        IReadOnlyList<AdminServiceDefinition> definitions,
        ISet<string> blockedKeys)
    {
        foreach (var dependencyKey in definition.DependsOn)
        {
            if (!blockedKeys.Add(dependencyKey))
            {
                continue;
            }

            var dependency = definitions.FirstOrDefault(item => item.Key.Equals(dependencyKey, StringComparison.OrdinalIgnoreCase));
            if (dependency is not null)
            {
                AddUpstreamDependencyKeys(dependency, definitions, blockedKeys);
            }
        }
    }

    private static bool SupportsStopMarker(AdminServiceDefinition definition)
    {
        return definition.Key.Equals(GameServerKey, StringComparison.OrdinalIgnoreCase)
            || definition.Key.Equals("DBSvr", StringComparison.OrdinalIgnoreCase)
            || definition.Key.Equals("LoginSvr", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsForceKillProtected(AdminServiceDefinition definition)
    {
        return definition.Key.Equals(GameServerKey, StringComparison.OrdinalIgnoreCase);
    }

    private static int GetGracefulStopMilliseconds(AdminServiceDefinition definition)
    {
        return definition.Key.Equals(GameServerKey, StringComparison.OrdinalIgnoreCase)
            ? EngineGracefulStopMilliseconds
            : DefaultGracefulStopMilliseconds;
    }

    private void PrepareStopMarker(AdminServiceDefinition definition)
    {
        if (!SupportsStopMarker(definition))
        {
            return;
        }

        var markerPath = GetStopMarkerPath(definition);
        if (File.Exists(markerPath))
        {
            File.Delete(markerPath);
        }
    }

    private void AddStopMarkerArguments(AdminServiceDefinition definition, ProcessStartInfo startInfo)
    {
        if (!SupportsStopMarker(definition))
        {
            return;
        }

        startInfo.ArgumentList.Add("--stop-when-file-exists");
        startInfo.ArgumentList.Add(GetStopMarkerPath(definition));
    }

    private void AddGameServerAdminApiArguments(AdminServiceDefinition definition, ProcessStartInfo startInfo)
    {
        if (!definition.Key.Equals(GameServerKey, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var tokenFilePath = GameServerAdminApiTokenFile.ResolveBuildRootTokenFilePath(options.BuildRoot);
        GameServerAdminApiTokenFile.ReadOrCreateToken(tokenFilePath);
        startInfo.ArgumentList.Add("--enable-admin-api");
        startInfo.ArgumentList.Add("--admin-api-token-file");
        startInfo.ArgumentList.Add(tokenFilePath);
    }

    private bool TryRequestStopMarker(AdminServiceDefinition definition, ICollection<string> details)
    {
        if (!SupportsStopMarker(definition))
        {
            return false;
        }

        var markerPath = GetStopMarkerPath(definition);
        Directory.CreateDirectory(Path.GetDirectoryName(markerPath) ?? options.BuildRoot);
        File.WriteAllText(
            markerPath,
            "stop requested at " + DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture),
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        details.Add("已写入优雅停机哨兵文件：" + markerPath);
        return true;
    }

    private string GetStopMarkerPath(AdminServiceDefinition definition)
    {
        var workingDirectory = AdminPathGuard.RequirePathUnderRoot(options.BuildRoot, Path.Combine(options.BuildRoot, definition.RelativeDirectory));
        return AdminPathGuard.RequirePathUnderRoot(options.BuildRoot, Path.Combine(workingDirectory, ".admin-stop-" + definition.Key + ".signal"));
    }

    private static bool TryCloseMainWindow(Process process)
    {
        try
        {
            return process.CloseMainWindow();
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return false;
        }
    }

    private static string BuildStopResultMessage(
        AdminServiceDefinition definition,
        string resultStatus,
        IReadOnlyList<int> stopped,
        IReadOnlyList<int> forceKilled,
        IReadOnlyList<int> failed,
        AdminServiceControlItemDto after,
        bool requestedForce,
        IReadOnlyList<string> gracefulDetails)
    {
        var message = resultStatus == "Success"
            ? "服务已停止，进程 " + FormatProcessIds(stopped) + "。"
            : failed.Count > 0
                ? "服务未能在优雅停服等待时间内退出，未强制结束进程：" + FormatProcessIds(failed) + "。"
                : "停止后仍检测到运行进程：" + FormatProcessIds(after.Processes.Select(static item => item.ProcessId)) + "。";

        if (forceKilled.Count > 0)
        {
            message += " 已按强制选项结束非主引擎进程：" + FormatProcessIds(forceKilled) + "。";
        }

        if (requestedForce && IsForceKillProtected(definition))
        {
            message += " 主引擎启用优雅停服保护，已忽略强制结束选项。";
        }

        if (gracefulDetails.Count > 0)
        {
            message += " " + string.Join(" ", gracefulDetails);
        }

        return message;
    }

    private static string FormatProcessIds(IEnumerable<int> processIds)
    {
        var values = processIds
            .Select(static item => item.ToString(CultureInfo.InvariantCulture))
            .ToArray();
        return values.Length == 0 ? "-" : string.Join(",", values);
    }

    private IReadOnlyList<AdminServiceDefinition> GetAllowedDefinitions()
    {
        var allowed = options.AllowedServices.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return Definitions
            .Where(definition => allowed.Count == 0 || allowed.Contains(definition.Key))
            .OrderBy(static definition => definition.StartOrder)
            .ToArray();
    }

    private static AdminServiceDefinition ResolveDefinition(string? serviceKey, IReadOnlyList<AdminServiceDefinition> definitions)
    {
        var normalized = NormalizeServiceKey(serviceKey);
        return definitions.FirstOrDefault(definition => definition.Key.Equals(normalized, StringComparison.OrdinalIgnoreCase))
            ?? throw new ArgumentException("服务不在后台允许控制范围内。");
    }

    private AdminServiceControlItemDto BuildItem(AdminServiceDefinition definition, IReadOnlyList<AdminServiceDefinition> definitions)
    {
        return BuildItem(definition, definitions, GetTcpPortListeners());
    }

    private AdminServiceControlItemDto BuildItem(
        AdminServiceDefinition definition,
        IReadOnlyList<AdminServiceDefinition> definitions,
        IReadOnlyList<AdminServicePortListenerDto> portListeners)
    {
        var item = BuildBasicItem(definition, portListeners);
        var dependencyKeys = definition.DependsOn
            .Where(key => definitions.Any(definitionItem => definitionItem.Key.Equals(key, StringComparison.OrdinalIgnoreCase)))
            .ToArray();
        var dependentKeys = definitions
            .Where(definitionItem => definitionItem.DependsOn.Any(key => key.Equals(definition.Key, StringComparison.OrdinalIgnoreCase)))
            .Select(static definitionItem => definitionItem.Key)
            .ToArray();
        var missingDependencyKeys = dependencyKeys
            .Where(key => !BuildBasicItem(ResolveDefinition(key, definitions), portListeners).IsRunning)
            .ToArray();
        var runningDependentKeys = dependentKeys
            .Where(key => BuildBasicItem(ResolveDefinition(key, definitions), portListeners).IsRunning)
            .ToArray();

        return item with
        {
            DependsOnServiceKeys = dependencyKeys,
            DependentServiceKeys = dependentKeys,
            MissingDependencyKeys = missingDependencyKeys,
            RunningDependentKeys = runningDependentKeys,
            DependenciesSatisfied = missingDependencyKeys.Length == 0,
            HasRunningDependents = runningDependentKeys.Length > 0,
            DependencyStatusText = BuildDependencyStatusText(dependencyKeys, missingDependencyKeys),
            ControlHint = BuildControlHint(item, missingDependencyKeys, runningDependentKeys)
        };
    }

    private AdminServiceControlItemDto BuildBasicItem(AdminServiceDefinition definition)
    {
        return BuildBasicItem(definition, GetTcpPortListeners());
    }

    private AdminServiceControlItemDto BuildBasicItem(
        AdminServiceDefinition definition,
        IReadOnlyList<AdminServicePortListenerDto> portListeners)
    {
        var workingDirectory = AdminPathGuard.RequirePathUnderRoot(options.BuildRoot, Path.Combine(options.BuildRoot, definition.RelativeDirectory));
        var executablePath = AdminPathGuard.RequirePathUnderRoot(options.BuildRoot, Path.Combine(workingDirectory, definition.ExecutableName));
        var configPath = string.IsNullOrWhiteSpace(definition.ConfigFileName)
            ? string.Empty
            : AdminPathGuard.RequirePathUnderRoot(options.BuildRoot, Path.Combine(workingDirectory, definition.ConfigFileName));
        var executableExists = File.Exists(executablePath);
        var configExists = string.IsNullOrWhiteSpace(configPath) || File.Exists(configPath);
        var processes = executableExists ? FindProcesses(executablePath) : Array.Empty<AdminServiceProcessDto>();
        var ports = BuildPortHealth(definition, configPath, executableExists, processes, portListeners);
        var statusText = !executableExists
            ? "未发布"
            : processes.Length > 0
                ? "运行中"
                : "未运行";

        return new AdminServiceControlItemDto
        {
            ServiceKey = definition.Key,
            DisplayName = definition.DisplayName,
            RelativeDirectory = definition.RelativeDirectory.Replace('\\', '/'),
            ExecutableName = definition.ExecutableName,
            ExecutablePath = executablePath,
            WorkingDirectory = workingDirectory,
            ConfigPath = configPath,
            StartOrder = definition.StartOrder,
            StopOrder = definition.StopOrder,
            ExecutableExists = executableExists,
            ConfigExists = configExists,
            DependenciesSatisfied = true,
            IsRunning = processes.Length > 0,
            ProcessCount = processes.Length,
            Processes = processes,
            PortCount = ports.Count,
            HealthyPortCount = ports.Count(static item => item.IsHealthy),
            WarningPortCount = ports.Count(static item => !item.IsHealthy),
            PortsHealthy = ports.Count == 0 || ports.All(static item => item.IsHealthy),
            PortStatusText = BuildPortStatusText(ports),
            Ports = ports,
            StatusText = statusText,
            DependencyStatusText = "无前置依赖",
            ControlHint = executableExists ? "可操作" : "请先发布该服务。",
            StartHint = executableExists ? definition.ExecutableName : "请先发布该服务。"
        };
    }

    private static IReadOnlyList<AdminServiceDefinition> BuildStartPlan(AdminServiceDefinition target, IReadOnlyList<AdminServiceDefinition> definitions)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<AdminServiceDefinition>();

        void AddWithDependencies(AdminServiceDefinition definition)
        {
            if (!seen.Add(definition.Key))
            {
                return;
            }

            foreach (var dependencyKey in definition.DependsOn)
            {
                var dependency = definitions.FirstOrDefault(item => item.Key.Equals(dependencyKey, StringComparison.OrdinalIgnoreCase));
                if (dependency is not null)
                {
                    AddWithDependencies(dependency);
                }
            }

            result.Add(definition);
        }

        AddWithDependencies(target);
        return result.OrderBy(static definition => definition.StartOrder).ToArray();
    }

    private static IReadOnlyList<AdminServiceDefinition> BuildStopPlan(AdminServiceDefinition target, IReadOnlyList<AdminServiceDefinition> definitions)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<AdminServiceDefinition>();

        void AddWithDependents(AdminServiceDefinition definition)
        {
            if (!seen.Add(definition.Key))
            {
                return;
            }

            foreach (var dependent in definitions.Where(item => item.DependsOn.Any(key => key.Equals(definition.Key, StringComparison.OrdinalIgnoreCase))))
            {
                AddWithDependents(dependent);
            }

            result.Add(definition);
        }

        AddWithDependents(target);
        return result.OrderBy(static definition => definition.StopOrder).ToArray();
    }

    private async Task WaitForServiceStateAsync(
        AdminServiceDefinition definition,
        bool expectedRunning,
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        var deadline = DateTimeOffset.UtcNow.Add(timeout);
        while (DateTimeOffset.UtcNow < deadline)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (BuildBasicItem(definition).IsRunning == expectedRunning)
            {
                return;
            }

            await Task.Delay(500, cancellationToken).ConfigureAwait(false);
        }
    }

    private static AdminServiceProcessDto[] FindProcesses(string executablePath)
    {
        var processName = Path.GetFileNameWithoutExtension(executablePath);
        return Process.GetProcessesByName(processName)
            .Select(process => TryBuildProcessInfo(process, executablePath))
            .Where(static item => item is not null)
            .Select(static item => item!)
            .OrderBy(static item => item.ProcessId)
            .ToArray();
    }

    private static AdminServiceProcessDto? TryBuildProcessInfo(Process process, string executablePath)
    {
        try
        {
            var modulePath = process.MainModule?.FileName ?? string.Empty;
            if (!string.Equals(Path.GetFullPath(modulePath), Path.GetFullPath(executablePath), StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            return new AdminServiceProcessDto
            {
                ProcessId = process.Id,
                ProcessName = process.ProcessName,
                MainModulePath = modulePath,
                StartedAtUtc = process.StartTime.ToUniversalTime()
            };
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return null;
        }
        finally
        {
            process.Dispose();
        }
    }

    private static IReadOnlyList<AdminServicePortHealthDto> BuildPortHealth(
        AdminServiceDefinition definition,
        string configPath,
        bool executableExists,
        IReadOnlyList<AdminServiceProcessDto> processes,
        IReadOnlyList<AdminServicePortListenerDto> portListeners)
    {
        if (definition.Ports.Count == 0)
        {
            return Array.Empty<AdminServicePortHealthDto>();
        }

        var serviceProcessIds = processes
            .Select(static process => process.ProcessId)
            .ToHashSet();
        var isRunning = processes.Count > 0;

        return definition.Ports
            .Select(portDefinition => BuildPortHealthItem(portDefinition, configPath, executableExists, isRunning, serviceProcessIds, portListeners))
            .ToArray();
    }

    private static AdminServicePortHealthDto BuildPortHealthItem(
        AdminServicePortDefinition portDefinition,
        string configPath,
        bool executableExists,
        bool isRunning,
        HashSet<int> serviceProcessIds,
        IReadOnlyList<AdminServicePortListenerDto> portListeners)
    {
        var port = ResolveConfiguredPort(configPath, portDefinition, out var source);
        var listeners = portListeners
            .Where(listener => listener.ProcessId is null || listener.ProcessId.Value >= 0)
            .Where(listener => listener.Port == port)
            .OrderBy(listener => listener.Address, StringComparer.OrdinalIgnoreCase)
            .ThenBy(listener => listener.ProcessId ?? -1)
            .ToArray();
        var isListening = listeners.Length > 0;
        var knownOwnerCount = listeners.Count(static listener => listener.ProcessId.HasValue);
        var ownedByService = listeners.Any(listener => listener.ProcessId.HasValue && serviceProcessIds.Contains(listener.ProcessId.Value));
        var isConflict = isListening && knownOwnerCount > 0 && !ownedByService;
        var isHealthy = ResolvePortHealthy(executableExists, isRunning, isListening, ownedByService, isConflict);

        return new AdminServicePortHealthDto
        {
            DisplayName = portDefinition.DisplayName,
            ConfigKey = portDefinition.Section == JsonPortSection ? portDefinition.Key : portDefinition.Section + "." + portDefinition.Key,
            Port = port,
            Source = source,
            IsListening = isListening,
            IsOwnedByService = ownedByService,
            IsConflict = isConflict,
            IsHealthy = isHealthy,
            StatusText = ResolvePortStatusText(executableExists, isRunning, isListening, ownedByService, isConflict),
            Detail = BuildPortDetail(executableExists, isRunning, isListening, ownedByService, isConflict, listeners),
            Listeners = listeners
        };
    }

    private static bool ResolvePortHealthy(
        bool executableExists,
        bool isRunning,
        bool isListening,
        bool ownedByService,
        bool isConflict)
    {
        if (!executableExists)
        {
            return !isListening;
        }

        if (isRunning)
        {
            return isListening && !isConflict && ownedByService;
        }

        return !isListening;
    }

    private static string ResolvePortStatusText(
        bool executableExists,
        bool isRunning,
        bool isListening,
        bool ownedByService,
        bool isConflict)
    {
        if (!executableExists)
        {
            return isListening ? "被占用" : "未发布";
        }

        if (isRunning)
        {
            if (!isListening)
            {
                return "未监听";
            }

            return isConflict || !ownedByService ? "进程不符" : "监听正常";
        }

        return isListening ? "被占用" : "空闲";
    }

    private static string BuildPortDetail(
        bool executableExists,
        bool isRunning,
        bool isListening,
        bool ownedByService,
        bool isConflict,
        IReadOnlyList<AdminServicePortListenerDto> listeners)
    {
        if (!isListening)
        {
            return isRunning ? "服务进程已运行，但未发现该端口监听。" : "当前未被监听。";
        }

        var listenerSummary = FormatPortListeners(listeners);
        if (!executableExists)
        {
            return "服务未发布，但端口已被监听：" + listenerSummary;
        }

        if (isRunning && ownedByService && !isConflict)
        {
            return "端口由当前服务进程监听：" + listenerSummary;
        }

        return isRunning
            ? "服务已运行，但端口监听进程不匹配：" + listenerSummary
            : "服务未运行，端口已被其他进程监听：" + listenerSummary;
    }

    private static string FormatPortListeners(IReadOnlyList<AdminServicePortListenerDto> listeners)
    {
        if (listeners.Count == 0)
        {
            return "-";
        }

        return string.Join("；", listeners.Select(static listener =>
        {
            var process = listener.ProcessId.HasValue
                ? "PID " + listener.ProcessId.Value.ToString(CultureInfo.InvariantCulture)
                : "PID 未知";
            if (!string.IsNullOrWhiteSpace(listener.ProcessName))
            {
                process += " " + listener.ProcessName;
            }

            return listener.Address + " " + process;
        }));
    }

    private static string BuildPortStatusText(IReadOnlyList<AdminServicePortHealthDto> ports)
    {
        if (ports.Count == 0)
        {
            return "未配置监听端口";
        }

        var warningCount = ports.Count(static port => !port.IsHealthy);
        return warningCount == 0
            ? "端口正常 " + ports.Count.ToString(CultureInfo.InvariantCulture) + " 项"
            : "端口异常 " + warningCount.ToString(CultureInfo.InvariantCulture) + " / " + ports.Count.ToString(CultureInfo.InvariantCulture);
    }

    private static int ResolveConfiguredPort(string configPath, AdminServicePortDefinition portDefinition, out string source)
    {
        var configuredValue = TryReadConfiguredPortValue(configPath, portDefinition);
        if (int.TryParse(configuredValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out var port)
            && port > 0
            && port <= 65535)
        {
            source = "配置值";
            return port;
        }

        source = "默认值";
        return portDefinition.DefaultPort;
    }

    private static string? TryReadConfiguredPortValue(string configPath, AdminServicePortDefinition portDefinition)
    {
        if (string.IsNullOrWhiteSpace(configPath) || !File.Exists(configPath))
        {
            return null;
        }

        try
        {
            if (portDefinition.Section == JsonPortSection)
            {
                using var document = JsonDocument.Parse(File.ReadAllText(configPath));
                foreach (var property in document.RootElement.EnumerateObject())
                {
                    if (!property.Name.Equals(portDefinition.Key, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    return property.Value.ValueKind switch
                    {
                        JsonValueKind.Number => property.Value.GetInt32().ToString(CultureInfo.InvariantCulture),
                        JsonValueKind.String => property.Value.GetString(),
                        _ => null
                    };
                }

                return null;
            }

            return ReadIniValue(File.ReadAllText(configPath), portDefinition.Section, portDefinition.Key);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or FormatException or InvalidOperationException)
        {
            return null;
        }
    }

    private static string? ReadIniValue(string text, string section, string key)
    {
        var inSection = false;
        using var reader = new StringReader(text);
        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            var trimmed = line.Trim();
            if (trimmed.Length == 0 || trimmed.StartsWith(";", StringComparison.Ordinal))
            {
                continue;
            }

            if (trimmed.StartsWith("[", StringComparison.Ordinal) && trimmed.EndsWith("]", StringComparison.Ordinal))
            {
                inSection = trimmed[1..^1].Equals(section, StringComparison.OrdinalIgnoreCase);
                continue;
            }

            if (!inSection)
            {
                continue;
            }

            var equals = trimmed.IndexOf('=');
            if (equals <= 0)
            {
                continue;
            }

            if (trimmed[..equals].Trim().Equals(key, StringComparison.OrdinalIgnoreCase))
            {
                return trimmed[(equals + 1)..].Trim();
            }
        }

        return null;
    }

    private static IReadOnlyList<AdminServicePortListenerDto> GetTcpPortListeners()
    {
        if (OperatingSystem.IsWindows())
        {
            var netstatListeners = TryReadWindowsNetstatListeners();
            if (netstatListeners.Count > 0)
            {
                return netstatListeners;
            }
        }

        try
        {
            return IPGlobalProperties.GetIPGlobalProperties()
                .GetActiveTcpListeners()
                .Select(endpoint => new AdminServicePortListenerDto
                {
                    Address = endpoint.Address.ToString(),
                    Port = endpoint.Port
                })
                .ToArray();
        }
        catch (NetworkInformationException)
        {
            return Array.Empty<AdminServicePortListenerDto>();
        }
    }

    private static IReadOnlyList<AdminServicePortListenerDto> TryReadWindowsNetstatListeners()
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo
            {
                FileName = "netstat",
                ArgumentList = { "-ano", "-p", "tcp" },
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            });
            if (process is null)
            {
                return Array.Empty<AdminServicePortListenerDto>();
            }

            var output = process.StandardOutput.ReadToEnd();
            if (!process.WaitForExit(3000))
            {
                try
                {
                    process.Kill(entireProcessTree: true);
                }
                catch (InvalidOperationException)
                {
                }
            }

            return ParseNetstatListeners(output);
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception or IOException)
        {
            return Array.Empty<AdminServicePortListenerDto>();
        }
    }

    private static IReadOnlyList<AdminServicePortListenerDto> ParseNetstatListeners(string output)
    {
        var listeners = new List<AdminServicePortListenerDto>();
        using var reader = new StringReader(output ?? string.Empty);
        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length < 5
                || !parts[0].Equals("TCP", StringComparison.OrdinalIgnoreCase)
                || !parts[3].Equals("LISTENING", StringComparison.OrdinalIgnoreCase)
                || !TryParseEndpointPort(parts[1], out var address, out var port))
            {
                continue;
            }

            int? processId = int.TryParse(parts[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedProcessId)
                ? parsedProcessId
                : null;
            listeners.Add(new AdminServicePortListenerDto
            {
                Address = address,
                Port = port,
                ProcessId = processId,
                ProcessName = processId.HasValue ? TryGetProcessName(processId.Value) : string.Empty
            });
        }

        return listeners;
    }

    private static bool TryParseEndpointPort(string endpoint, out string address, out int port)
    {
        address = string.Empty;
        port = 0;
        var separator = endpoint.LastIndexOf(':');
        if (separator <= 0 || separator + 1 >= endpoint.Length)
        {
            return false;
        }

        address = endpoint[..separator].Trim('[', ']');
        return int.TryParse(endpoint[(separator + 1)..], NumberStyles.Integer, CultureInfo.InvariantCulture, out port)
            && port > 0
            && port <= 65535;
    }

    private static string TryGetProcessName(int processId)
    {
        try
        {
            using var process = Process.GetProcessById(processId);
            return process.ProcessName;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return string.Empty;
        }
    }

    private static AdminServiceControlResultDto BuildResult(
        AdminServiceDefinition definition,
        string operation,
        string result,
        string message,
        IEnumerable<int> processIds,
        AdminServiceControlItemDto before,
        AdminServiceControlItemDto after)
    {
        return new AdminServiceControlResultDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            ServiceKey = definition.Key,
            DisplayName = definition.DisplayName,
            Operation = operation,
            Result = result,
            Message = message,
            ProcessIds = processIds.ToArray(),
            VerificationMessages = BuildVerificationMessages(before, after),
            Service = after
        };
    }

    private static AdminServiceControlResultDto AttachRelatedResults(
        AdminServiceControlResultDto result,
        IReadOnlyList<AdminServiceControlResultDto> relatedResults)
    {
        if (relatedResults.Count == 0)
        {
            return result;
        }

        return result with
        {
            Message = result.Message + "；已同时处理相关服务 " + relatedResults.Count.ToString(CultureInfo.InvariantCulture) + " 个。",
            RelatedResults = relatedResults
        };
    }

    private static IReadOnlyList<string> BuildVerificationMessages(AdminServiceControlItemDto before, AdminServiceControlItemDto after)
    {
        var messages = new List<string>
        {
            after.ExecutableExists ? "程序文件核验：已发布。" : "程序文件核验：未发布。",
            after.ConfigExists ? "配置文件核验：已发现。" : "配置文件核验：未找到。",
            after.IsRunning
                ? "进程核验：运行中，PID " + string.Join(",", after.Processes.Select(static item => item.ProcessId.ToString(CultureInfo.InvariantCulture))) + "。"
                : "进程核验：未检测到运行进程。"
        };

        if (after.MissingDependencyKeys.Count > 0)
        {
            messages.Add("依赖核验：未运行 " + string.Join("、", after.MissingDependencyKeys) + "。");
        }
        else if (after.DependsOnServiceKeys.Count > 0)
        {
            messages.Add("依赖核验：前置服务已满足。");
        }

        if (!before.IsRunning && after.IsRunning)
        {
            messages.Add("状态核验：已从未运行变为运行中。");
        }
        else if (before.IsRunning && !after.IsRunning)
        {
            messages.Add("状态核验：已从运行中变为未运行。");
        }

        foreach (var port in after.Ports)
        {
            messages.Add("端口核验：" + port.DisplayName + " " + port.Port.ToString(CultureInfo.InvariantCulture) + "，" + port.StatusText + "；" + port.Detail);
        }

        return messages;
    }

    private async ValueTask WriteAuditAsync(
        string actor,
        string? clientIp,
        AdminServiceDefinition definition,
        string action,
        string reason,
        AdminServiceControlItemDto before,
        AdminServiceControlItemDto after,
        AdminServiceControlResultDto result,
        CancellationToken cancellationToken)
    {
        var snapshot = await snapshotService.CreateSnapshotAsync(
            actor,
            clientIp,
            "ServiceControl",
            "ServiceProcess",
            definition.Key,
            action,
            before,
            cancellationToken).ConfigureAwait(false);

        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = action,
            Target = "Service:" + definition.Key,
            Result = result.Result,
            Detail = JsonSerializer.Serialize(new
            {
                Reason = reason,
                ServiceKey = definition.Key,
                ServiceName = definition.DisplayName,
                Result = result,
                Snapshot = snapshot
            }, JsonOptions),
            BeforeSnapshot = JsonSerializer.Serialize(before, JsonOptions),
            AfterSnapshot = JsonSerializer.Serialize(after, JsonOptions),
            Diff = JsonSerializer.Serialize(result, JsonOptions)
        }, cancellationToken).ConfigureAwait(false);
    }

    private static string BuildDependencyStatusText(IReadOnlyList<string> dependencyKeys, IReadOnlyList<string> missingDependencyKeys)
    {
        if (dependencyKeys.Count == 0)
        {
            return "无前置依赖";
        }

        return missingDependencyKeys.Count == 0
            ? "前置服务已满足"
            : "缺少前置：" + string.Join("、", missingDependencyKeys);
    }

    private static string BuildControlHint(
        AdminServiceControlItemDto item,
        IReadOnlyList<string> missingDependencyKeys,
        IReadOnlyList<string> runningDependentKeys)
    {
        if (!item.ExecutableExists)
        {
            return "请先发布该服务。";
        }

        if (!item.ConfigExists)
        {
            return "配置文件未找到，启动前请先补齐配置。";
        }

        if (!item.IsRunning && missingDependencyKeys.Count > 0)
        {
            return "启动前需要先启动：" + string.Join("、", missingDependencyKeys);
        }

        if (item.IsRunning && runningDependentKeys.Count > 0)
        {
            return "停止前建议先处理下游：" + string.Join("、", runningDependentKeys);
        }

        return item.IsRunning ? "可停止或刷新状态。" : "可启动。";
    }

    private static string NormalizeServiceKey(string? value)
    {
        var normalized = (value ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(normalized) || normalized.Length > 32 || normalized.Any(char.IsControl))
        {
            throw new ArgumentException("服务名称不符合要求。");
        }

        return normalized;
    }

    private static string NormalizeReason(string? value, bool allowEmpty)
    {
        var normalized = (value ?? string.Empty).Trim();
        if (!allowEmpty && string.IsNullOrWhiteSpace(normalized))
        {
            throw new ArgumentException("操作原因不能为空。");
        }

        if (normalized.Length > 300 || normalized.Any(char.IsControl))
        {
            throw new ArgumentException("操作原因长度或字符不符合要求。");
        }

        return normalized;
    }

    private sealed record AdminServiceDefinition(
        string Key,
        string DisplayName,
        string RelativeDirectory,
        string ExecutableName,
        string ConfigFileName,
        int StartOrder,
        int StopOrder,
        IReadOnlyList<string> DependsOn,
        IReadOnlyList<AdminServicePortDefinition> Ports);

    private sealed record AdminServicePortDefinition(
        string DisplayName,
        string Section,
        string Key,
        int DefaultPort);
}
