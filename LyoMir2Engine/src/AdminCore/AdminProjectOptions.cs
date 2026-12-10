namespace AdminCore;

public sealed class AdminProjectOptions
{
    public string ProjectRoot { get; init; } = string.Empty;

    public string BuildRoot { get; init; } = string.Empty;

    public string CatalogOutputPath { get; init; } = string.Empty;

    public string BackupRoot { get; init; } = string.Empty;

    public string AuditLogRoot { get; init; } = string.Empty;

    public string UserStorePath { get; init; } = string.Empty;

    public string? BootstrapAdminUserName { get; init; }

    public string? BootstrapAdminPassword { get; init; }

    public string? ManagementKey { get; init; }

    public string? AiApiKey { get; init; }

    public IReadOnlyList<string> AllowedServices { get; init; } = Array.Empty<string>();

    public static AdminProjectOptions Create(
        string contentRoot,
        string? projectRoot,
        string? buildRoot,
        string? catalogOutputPath,
        string? backupRoot,
        string? auditLogRoot,
        string? userStorePath,
        string? bootstrapAdminUserName,
        string? bootstrapAdminPassword,
        string? managementKey,
        string? aiApiKey,
        IReadOnlyList<string>? allowedServices)
    {
        var resolvedProjectRoot = ResolvePath(contentRoot, string.IsNullOrWhiteSpace(projectRoot) ? ".." : projectRoot);
        var resolvedBuildRoot = ResolvePath(contentRoot, string.IsNullOrWhiteSpace(buildRoot) ? Path.Combine("..", "..", "Build") : buildRoot);
        resolvedBuildRoot = ResolveBuildRoot(contentRoot, resolvedBuildRoot);
        var resolvedCatalogOutputPath = ResolvePath(contentRoot, string.IsNullOrWhiteSpace(catalogOutputPath) ? Path.Combine("App_Data", "AdminFeatureCatalog.json") : catalogOutputPath);
        var resolvedBackupRoot = ResolvePath(contentRoot, string.IsNullOrWhiteSpace(backupRoot) ? Path.Combine("..", "..", "Build", "AdminBackups") : backupRoot);
        var resolvedAuditLogRoot = ResolvePath(contentRoot, string.IsNullOrWhiteSpace(auditLogRoot) ? Path.Combine("App_Data", "AuditLogs") : auditLogRoot);
        var resolvedUserStorePath = ResolvePath(contentRoot, string.IsNullOrWhiteSpace(userStorePath) ? Path.Combine("App_Data", "admin-users.json") : userStorePath);

        return new AdminProjectOptions
        {
            ProjectRoot = resolvedProjectRoot,
            BuildRoot = resolvedBuildRoot,
            CatalogOutputPath = resolvedCatalogOutputPath,
            BackupRoot = resolvedBackupRoot,
            AuditLogRoot = resolvedAuditLogRoot,
            UserStorePath = resolvedUserStorePath,
            BootstrapAdminUserName = NormalizeSecretValue(bootstrapAdminUserName),
            BootstrapAdminPassword = NormalizeSecretValue(bootstrapAdminPassword),
            ManagementKey = NormalizeSecretValue(managementKey),
            AiApiKey = NormalizeSecretValue(aiApiKey),
            AllowedServices = allowedServices is { Count: > 0 }
                ? allowedServices
                : new[] { "DBSvr", "LoginSvr", "SelGate", "LoginGate", "GameGate", "GameSvr", "CloudGate", "MiniResSrv", "RobotSvr" }
        };
    }

    private static string? NormalizeSecretValue(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static string ResolvePath(string contentRoot, string value)
    {
        var expanded = Environment.ExpandEnvironmentVariables(value);
        var rooted = Path.IsPathRooted(expanded) ? expanded : Path.Combine(contentRoot, expanded);
        return Path.GetFullPath(rooted);
    }

    private static string ResolveBuildRoot(string contentRoot, string configuredBuildRoot)
    {
        if (LooksLikeBuildRoot(configuredBuildRoot))
        {
            return configuredBuildRoot;
        }

        foreach (var candidate in EnumerateBuildRootCandidates(contentRoot))
        {
            if (LooksLikeBuildRoot(candidate))
            {
                return Path.GetFullPath(candidate);
            }
        }

        return configuredBuildRoot;
    }

    private static bool LooksLikeBuildRoot(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
        {
            return false;
        }

        return Directory.Exists(Path.Combine(path, "Mir200"))
            || Directory.Exists(Path.Combine(path, "DBServer"))
            || Directory.Exists(Path.Combine(path, "LoginSrv"))
            || Directory.Exists(Path.Combine(path, "RunGate"));
    }

    private static IEnumerable<string> EnumerateBuildRootCandidates(string contentRoot)
    {
        var current = new DirectoryInfo(Path.GetFullPath(contentRoot));
        while (current is not null)
        {
            yield return current.FullName;
            yield return Path.Combine(current.FullName, "Build");
            yield return Path.Combine(current.FullName, "00LyoCrystalServer本目录禁止修改", "Build");
            current = current.Parent;
        }
    }

}
