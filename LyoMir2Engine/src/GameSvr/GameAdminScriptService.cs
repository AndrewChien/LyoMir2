using AdminContracts;
using GameSvr.Scripting;
using System.Globalization;

namespace GameSvr;

public sealed class GameAdminScriptService
{
    public GameServerAdminScriptStatusDto GetStatus(int maxDiagnostics = 50)
    {
        var manager = M2Share.CSharpScriptManager;
        if (manager == null)
        {
            return new GameServerAdminScriptStatusDto
            {
                Enabled = false,
                LastError = "CSharpScriptManager 尚未初始化。",
                HotReloadEnabled = false
            };
        }

        var diagnostics = manager.LastDiagnostics
            .Take(Math.Clamp(maxDiagnostics, 1, 200))
            .Select(MapDiagnostic)
            .ToArray();

        return new GameServerAdminScriptStatusDto
        {
            Enabled = manager.Enabled,
            Version = manager.Version,
            LastSuccessUtc = manager.LastSuccessUtc.HasValue ? new DateTimeOffset(DateTime.SpecifyKind(manager.LastSuccessUtc.Value, DateTimeKind.Utc)) : null,
            LastFailureUtc = manager.LastFailureUtc.HasValue ? new DateTimeOffset(DateTime.SpecifyKind(manager.LastFailureUtc.Value, DateTimeKind.Utc)) : null,
            LastError = manager.LastError ?? string.Empty,
            LastScriptFileCount = manager.LastScriptFileCount,
            LastRegisteredHandlerCount = manager.LastRegisteredHandlerCount,
            HotReloadEnabled = M2Share.g_Config?.CSharpScriptsHotReloadEnabled ?? false,
            RuntimeStateFilePath = manager.RuntimeStateFilePath ?? string.Empty,
            DiagnosticCount = manager.LastDiagnostics?.Count ?? 0,
            Diagnostics = diagnostics
        };
    }

    public GameServerAdminScriptReloadResultDto Reload()
    {
        var manager = M2Share.CSharpScriptManager;
        if (manager == null)
        {
            return new GameServerAdminScriptReloadResultDto
            {
                Success = false,
                Message = "CSharpScriptManager 尚未初始化。",
                LastError = "CSharpScriptManager 尚未初始化。",
                RollbackSummary = "脚本管理器尚未初始化，未执行热更。"
            };
        }

        if (!manager.Enabled)
        {
            return new GameServerAdminScriptReloadResultDto
            {
                Success = false,
                PreviousVersion = manager.Version,
                Version = manager.Version,
                Message = "C# 脚本系统当前未启用。",
                LastError = manager.LastError ?? string.Empty,
                DiagnosticCount = manager.LastDiagnostics?.Count ?? 0,
                PreviousVersionPreserved = true,
                RollbackSummary = "脚本系统未启用，未执行热更，当前版本保持 v" + manager.Version.ToString(CultureInfo.InvariantCulture) + "。"
            };
        }

        var versionBefore = manager.Version;
        manager.Reload();
        var success = manager.Version > versionBefore && string.IsNullOrWhiteSpace(manager.LastError);
        var previousVersionPreserved = !success && manager.Version == versionBefore;
        return new GameServerAdminScriptReloadResultDto
        {
            Success = success,
            PreviousVersion = versionBefore,
            Version = manager.Version,
            Message = success ? "脚本已完成手动热更。" : "脚本热更未成功，请检查诊断信息。",
            LastError = manager.LastError ?? string.Empty,
            DiagnosticCount = manager.LastDiagnostics?.Count ?? 0,
            PreviousVersionPreserved = previousVersionPreserved,
            RollbackSummary = BuildRollbackSummary(success, previousVersionPreserved, versionBefore, manager.Version)
        };
    }

    private static string BuildRollbackSummary(bool success, bool previousVersionPreserved, long previousVersion, long currentVersion)
    {
        if (success)
        {
            return "热更成功，新脚本版本 v" + currentVersion.ToString(CultureInfo.InvariantCulture) + " 已生效。";
        }

        if (previousVersionPreserved)
        {
            return "热更失败后已保留原运行版本 v" + previousVersion.ToString(CultureInfo.InvariantCulture) + "，未替换脚本注册表。";
        }

        return "热更未成功，但当前版本已从 v"
            + previousVersion.ToString(CultureInfo.InvariantCulture)
            + " 变为 v"
            + currentVersion.ToString(CultureInfo.InvariantCulture)
            + "，请复核脚本状态。";
    }

    private static GameServerAdminScriptDiagnosticDto MapDiagnostic(ScriptDiagnostic diagnostic)
    {
        return new GameServerAdminScriptDiagnosticDto
        {
            Id = diagnostic.Id,
            Severity = diagnostic.Severity,
            Message = diagnostic.Message,
            FilePath = diagnostic.FilePath,
            Line = diagnostic.Line,
            Column = diagnostic.Column
        };
    }
}
