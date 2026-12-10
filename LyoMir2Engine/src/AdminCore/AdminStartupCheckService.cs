using System.Diagnostics;
using System.Net.NetworkInformation;
using AdminContracts;

namespace AdminCore;

public sealed class AdminStartupCheckService : IAdminStartupCheckService
{
    private static readonly (string Name, string RelativePath)[] RuntimeConfigFiles =
    {
        ("GameSvr Server.conf", Path.Combine("Mir200", "Server.conf")),
        ("DBSvr dbsvr.conf", Path.Combine("DBServer", "dbsvr.conf")),
        ("LoginSvr Logsrv.conf", Path.Combine("LoginSrv", "Logsrv.conf")),
        ("GameGate config.conf", Path.Combine("RunGate", "config.conf")),
        ("LoginGate config.conf", Path.Combine("LoginGate", "config.conf")),
        ("SelGate config.conf", Path.Combine("SelGate", "config.conf"))
    };

    private static readonly int[] DefaultPorts =
    {
        5000, 5100, 5500, 5600, 7000, 7100, 7200
    };

    private readonly AdminProjectOptions options;

    public AdminStartupCheckService(AdminProjectOptions options)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public ValueTask<AdminStartupCheckDto> CheckAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var items = new List<AdminStartupCheckItemDto>();
        AddPathCheck(items, "路径", "运行 Build 目录", options.BuildRoot, Directory.Exists(options.BuildRoot));
        AddPathCheck(items, "路径", "备份目录", options.BackupRoot, EnsureWritableDirectory(options.BackupRoot, out var backupDetail), backupDetail);
        AddPathCheck(items, "路径", "结果区目录", options.AuditLogRoot, EnsureWritableDirectory(options.AuditLogRoot, out var auditDetail), auditDetail);

        foreach (var config in RuntimeConfigFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var path = Path.Combine(options.BuildRoot, config.RelativePath);
            AddRuntimeConfigCheck(items, config.Name, path);
        }

        AddPathCheck(items, "数据库", "SQLite 主库", Path.Combine(options.BuildRoot, "Mir2.db"), File.Exists(Path.Combine(options.BuildRoot, "Mir2.db")));
        AddDatabaseConnectionHints(items);
        AddServiceProcessChecks(items);
        AddPortChecks(items);

        var summary = new AdminStartupCheckSummaryDto
        {
            PassedCount = items.Count(item => item.Status == "通过"),
            WarningCount = items.Count(item => item.Status == "警告"),
            FailedCount = items.Count(item => item.Status == "失败")
        };

        return ValueTask.FromResult(new AdminStartupCheckDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            ProjectRoot = options.BuildRoot,
            BuildRoot = options.BuildRoot,
            Items = items,
            Summary = summary
        });
    }

    private static void AddPathCheck(List<AdminStartupCheckItemDto> items, string category, string name, string path, bool existsOrWritable, string? overrideDetail = null)
    {
        items.Add(new AdminStartupCheckItemDto
        {
            Category = category,
            Name = name,
            Status = existsOrWritable ? "通过" : "失败",
            Detail = overrideDetail ?? (existsOrWritable ? "可访问" : "不存在或不可访问"),
            TargetPath = path
        });
    }

    private static bool EnsureWritableDirectory(string path, out string detail)
    {
        try
        {
            Directory.CreateDirectory(path);
            var probe = Path.Combine(path, ".admin-write-probe-" + Guid.NewGuid().ToString("N"));
            File.WriteAllText(probe, "ok");
            File.Delete(probe);
            detail = "可写";
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            detail = ex.Message;
            return false;
        }
    }

    private void AddRuntimeConfigCheck(List<AdminStartupCheckItemDto> items, string name, string path)
    {
        if (!File.Exists(path))
        {
            items.Add(new AdminStartupCheckItemDto
            {
                Category = "运行配置",
                Name = name,
                Status = "警告",
                Detail = "未找到，服务首次启动或尚未发布时可能正常",
                TargetPath = path
            });
            return;
        }

        items.Add(new AdminStartupCheckItemDto
        {
            Category = "运行配置",
            Name = name,
            Status = "通过",
            Detail = "已发现",
            TargetPath = path
        });
    }

    private void AddDatabaseConnectionHints(List<AdminStartupCheckItemDto> items)
    {
        foreach (var config in RuntimeConfigFiles.Where(item => item.Name.Contains("GameSvr", StringComparison.OrdinalIgnoreCase)
                                                               || item.Name.Contains("DBSvr", StringComparison.OrdinalIgnoreCase)
                                                               || item.Name.Contains("LoginSvr", StringComparison.OrdinalIgnoreCase)))
        {
            var path = Path.Combine(options.BuildRoot, config.RelativePath);
            if (!File.Exists(path))
            {
                continue;
            }

            var text = File.ReadAllText(path);
            var provider = ReadIniValue(text, "DataBase", "DbType");
            var sqlite = ReadMaskedIniValue(text, "DataBase", "SqliteConnectionString", "SqliteConnctionString");
            var mysql = ReadMaskedIniValue(text, "DataBase", "ConnectionString", "ConnctionString");

            items.Add(new AdminStartupCheckItemDto
            {
                Category = "数据库连接",
                Name = config.Name,
                Status = "通过",
                Detail = "Provider=" + (provider ?? "未声明") + "; SQLite=" + (sqlite ?? "未声明") + "; MySQL=" + (mysql ?? "未声明"),
                TargetPath = path
            });
        }
    }

    private void AddServiceProcessChecks(List<AdminStartupCheckItemDto> items)
    {
        foreach (var service in options.AllowedServices)
        {
            var processes = Process.GetProcessesByName(service);
            items.Add(new AdminStartupCheckItemDto
            {
                Category = "服务进程",
                Name = service,
                Status = processes.Length > 0 ? "通过" : "警告",
                Detail = processes.Length > 0 ? "运行中，进程数 " + processes.Length : "未运行",
                TargetPath = null
            });
        }
    }

    private static void AddPortChecks(List<AdminStartupCheckItemDto> items)
    {
        var listeners = IPGlobalProperties.GetIPGlobalProperties()
            .GetActiveTcpListeners()
            .Select(endpoint => endpoint.Port)
            .ToHashSet();

        foreach (var port in DefaultPorts)
        {
            items.Add(new AdminStartupCheckItemDto
            {
                Category = "端口",
                Name = port.ToString(System.Globalization.CultureInfo.InvariantCulture),
                Status = listeners.Contains(port) ? "警告" : "通过",
                Detail = listeners.Contains(port) ? "已占用" : "未占用",
                TargetPath = null
            });
        }
    }

    public static string? ReadMaskedIniValue(string text, string section, params string[] keys)
    {
        foreach (var key in keys)
        {
            var value = ReadIniValue(text, section, key);
            if (!string.IsNullOrWhiteSpace(value))
            {
                return MaskConnectionString(value);
            }
        }

        return null;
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

    private static string? MaskConnectionString(string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return null;
        }

        var segments = connectionString.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        for (var i = 0; i < segments.Length; i++)
        {
            var equals = segments[i].IndexOf('=');
            if (equals <= 0)
            {
                continue;
            }

            var key = segments[i][..equals].Trim();
            if (key.Equals("pwd", StringComparison.OrdinalIgnoreCase)
                || key.Equals("password", StringComparison.OrdinalIgnoreCase)
                || key.Equals("uid", StringComparison.OrdinalIgnoreCase)
                || key.Equals("user id", StringComparison.OrdinalIgnoreCase)
                || key.Equals("userid", StringComparison.OrdinalIgnoreCase))
            {
                segments[i] = key + "=***";
            }
        }

        return string.Join(';', segments);
    }
}
