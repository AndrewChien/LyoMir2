using System.Text;
using System.Text.Json;
using AdminContracts;
using Microsoft.Data.Sqlite;

namespace AdminCore;

public sealed class AdminFeatureCatalogService : IAdminFeatureCatalogService
{
    private static readonly (string Service, string RelativePath)[] RuntimeConfigFiles =
    {
        ("GameSvr", Path.Combine("Mir200", "Server.conf")),
        ("DBSvr", Path.Combine("DBServer", "dbsvr.conf")),
        ("LoginSvr", Path.Combine("LoginSrv", "Logsrv.conf")),
        ("GameGate", Path.Combine("RunGate", "config.conf")),
        ("LoginGate", Path.Combine("LoginGate", "config.conf")),
        ("SelGate", Path.Combine("SelGate", "config.conf"))
    };

    private static readonly string[] DataFileExtensions =
    {
        ".txt", ".ini", ".conf", ".json", ".csv", ".xml"
    };

    private static readonly HashSet<string> KnownStructuredEnvirFiles = new(StringComparer.OrdinalIgnoreCase)
    {
        "MapInfo.txt",
        "MonGen.txt",
        "MerChant.txt",
        "Npcs.txt",
        "MiniMap.txt",
        "GuardList.txt",
        "StartPoint.txt",
        "MakeItem.txt",
        "ShopItemList.txt",
        "SaleItemList.txt"
    };

    private static readonly Dictionary<string, string> KnownDatabaseDomains = new(StringComparer.OrdinalIgnoreCase)
    {
        ["TBL_ACCOUNT"] = "账号",
        ["TBL_ACCOUNT_LOGINID"] = "账号",
        ["TBL_ACCOUNT_DELETED"] = "账号",
        ["TBL_CHARACTER"] = "角色",
        ["TBL_CHARACTER_LOGIN"] = "角色",
        ["TBL_CHARACTER_NAME"] = "角色",
        ["TBL_CHARACTER_STATUS"] = "角色",
        ["TBL_CHARACTER_ABLITY"] = "角色",
        ["TBL_CHARACTER_MAGIC"] = "角色技能",
        ["TBL_HUMRECORD"] = "角色记录",
        ["TBL_ITEM"] = "角色物品",
        ["TBL_ITEM_PLAYER"] = "角色物品",
        ["TBL_StdItems"] = "物品基础库",
        ["TBL_StdItemExtMeta"] = "物品基础库",
        ["TBL_StdItemExtStats"] = "物品基础库",
        ["TBL_Monsters"] = "怪物基础库",
        ["TBL_MAGICS"] = "技能基础库",
        ["TBL_QUEST"] = "任务基础库",
        ["TBL_Storages"] = "仓库",
        ["TBL_STORAGES_PLAYER"] = "仓库",
        ["TBL_NPC_PARCEL"] = "NPC 包裹",
        ["TBL_GOLDSALES"] = "交易",
        ["TBL_LIMITED_HERO"] = "英雄",
        ["TBL_LIMITED_HERO_PLAYER"] = "英雄",
        ["TBL_LIMITED_HERO_SLOT"] = "英雄"
    };

    private static readonly (string Name, string Domain)[] KnownRuntimeObjects =
    {
        ("M2Share", "主服务器共享状态"),
        ("UserEngine", "在线玩家"),
        ("MapManager", "地图"),
        ("CommandSystem", "GM 命令"),
        ("CSharpScriptManager", "C# 脚本"),
        ("RobotManage", "假人"),
        ("FrontEngine", "网关连接"),
        ("CommonDB", "数据库"),
        ("LocalDB", "本地数据库")
    };

    private static readonly Dictionary<string, string> MirFormsTargets = new(StringComparer.OrdinalIgnoreCase)
    {
        ["SMain"] = "总览/服务/日志/GM 命令",
        ["ConfigForm"] = "配置中心",
        ["BalanceConfigForm"] = "平衡参数",
        ["DropBuilderForm"] = "掉落编辑器",
        ["AccountInfoForm"] = "账号管理",
        ["ChangePasswordDialog"] = "账号改密",
        ["CharacterInfoForm"] = "角色详情",
        ["PlayerInfoForm"] = "在线玩家",
        ["Namelists"] = "名单管理",
        ["Market"] = "商城/交易",
        ["ItemInfoForm"] = "物品库",
        ["ItemInfoFormNew"] = "物品库",
        ["MagicInfoForm"] = "技能库",
        ["MonsterInfoForm"] = "怪物库",
        ["MonsterInfoFormNew"] = "怪物库",
        ["MonsterTunerForm"] = "怪物调参",
        ["MapInfoForm"] = "地图配置",
        ["MapForm"] = "地图可视化",
        ["VForm"] = "地图可视化",
        ["NPCInfoForm"] = "NPC 管理",
        ["RecipeInfoForm"] = "配方管理",
        ["QuestInfoForm"] = "任务管理",
        ["GuildInfoForm"] = "行会管理",
        ["GuildItemForm"] = "行会仓库",
        ["ConquestInfoForm"] = "攻城战/城堡",
        ["DragonInfoForm"] = "龙相关系统",
        ["MiningInfoForm"] = "挖矿配置",
        ["SystemInfoForm"] = "系统诊断",
        ["ScriptDebugForm"] = "脚本调试",
        ["RoslynPadScriptHost"] = "脚本调试",
        ["ScriptDebugExpressionEvaluator"] = "表达式求值"
    };

    private readonly AdminProjectOptions options;

    public AdminFeatureCatalogService(AdminProjectOptions options)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public ValueTask<AdminFeatureCatalogDto> GenerateAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var configurationOptions = ScanConfigurationOptions(cancellationToken)
            .OrderBy(item => item.Service, StringComparer.OrdinalIgnoreCase)
            .ThenBy(item => item.SourcePath, StringComparer.OrdinalIgnoreCase)
            .ThenBy(item => item.LineNumber)
            .ToArray();
        var dataFiles = ScanDataFiles(cancellationToken).ToArray();
        var scriptFiles = ScanScriptFiles(cancellationToken).ToArray();
        var databaseTables = ScanDatabaseTables(cancellationToken).ToArray();
        var commands = ResolveCommands(cancellationToken).ToArray();
        var runtimeObjects = ScanRuntimeObjects(cancellationToken).ToArray();
        var mirFormsMappings = ScanMirFormsMappings(cancellationToken).ToArray();

        var catalog = new AdminFeatureCatalogDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            ProjectRoot = options.BuildRoot,
            BuildRoot = options.BuildRoot,
            ConfigurationOptions = configurationOptions,
            DataFiles = dataFiles,
            ScriptFiles = scriptFiles,
            DatabaseTables = databaseTables,
            Commands = commands,
            RuntimeObjects = runtimeObjects,
            MirFormsMappings = mirFormsMappings,
            Summary = new AdminFeatureCatalogSummaryDto
            {
                ConfigurationOptionCount = configurationOptions.Length,
                DataFileCount = dataFiles.Length,
                ScriptFileCount = scriptFiles.Count(item => !item.IsLegacyArchive),
                LegacyScriptArchiveCount = scriptFiles.Count(item => item.IsLegacyArchive),
                DatabaseTableCount = databaseTables.Length,
                CommandCount = commands.Length,
                RuntimeObjectCount = runtimeObjects.Length,
                MirFormsMappingCount = mirFormsMappings.Length
            }
        };

        return ValueTask.FromResult(catalog);
    }

    private IEnumerable<AdminConfigurationOptionDto> ScanConfigurationOptions(CancellationToken cancellationToken)
    {
        var runtimeItems = ScanRuntimeConfigurationOptions(cancellationToken).ToArray();
        if (runtimeItems.Length > 0)
        {
            foreach (var item in runtimeItems)
            {
                yield return item;
            }
        }
    }

    private IEnumerable<AdminConfigurationOptionDto> ScanRuntimeConfigurationOptions(CancellationToken cancellationToken)
    {
        foreach (var source in RuntimeConfigFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var path = Path.Combine(options.BuildRoot, source.RelativePath);
            if (!File.Exists(path))
            {
                continue;
            }

            var text = ReadText(path);
            var relativePath = source.RelativePath.Replace('\\', '/');
            var section = "默认";
            var lineNumber = 0;
            using var reader = new StringReader(text);
            string? line;
            while ((line = reader.ReadLine()) is not null)
            {
                cancellationToken.ThrowIfCancellationRequested();
                lineNumber++;
                var trimmed = line.Trim();
                if (trimmed.Length == 0 || trimmed.StartsWith(";", StringComparison.Ordinal) || trimmed.StartsWith("#", StringComparison.Ordinal))
                {
                    continue;
                }

                if (trimmed.StartsWith("[", StringComparison.Ordinal) && trimmed.EndsWith("]", StringComparison.Ordinal) && trimmed.Length > 2)
                {
                    section = trimmed[1..^1].Trim();
                    continue;
                }

                var equals = line.IndexOf('=');
                if (equals <= 0)
                {
                    continue;
                }

                var key = line[..equals].Trim();
                if (key.Length == 0)
                {
                    continue;
                }

                var value = line[(equals + 1)..].Trim();
                yield return new AdminConfigurationOptionDto
                {
                    Id = StableId("cfg", source.Service + "|" + relativePath + "|" + section + "|" + key + "|" + lineNumber.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                    Service = source.Service,
                    SourcePath = relativePath,
                    LineNumber = lineNumber,
                    AccessKind = "ReadWrite",
                    Method = "运行配置",
                    ValueType = InferRuntimeValueType(value),
                    SectionExpression = section,
                    Section = section,
                    KeyExpression = key,
                    Key = key,
                    IsDynamicKey = false,
                    DefaultValueExpression = null,
                    WriteValueExpression = null
                };
            }
        }
    }

    private IEnumerable<AdminDataFileDto> ScanDataFiles(CancellationToken cancellationToken)
    {
        var roots = new[]
        {
            ("运行 Envir", Path.Combine(options.BuildRoot, "Mir200", "Envir")),
            ("服务配置", options.BuildRoot)
        };

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var root in roots)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!Directory.Exists(root.Item2))
            {
                continue;
            }

            foreach (var file in SafeEnumerateFiles(root.Item2, "*", SearchOption.AllDirectories))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var extension = Path.GetExtension(file);
                if (!DataFileExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
                {
                    continue;
                }

                var key = Path.GetFullPath(file);
                if (!seen.Add(key))
                {
                    continue;
                }

                var info = new FileInfo(file);
                var relative = Path.GetRelativePath(root.Item2, file).Replace('\\', '/');
                yield return new AdminDataFileDto
                {
                    Id = StableId("file", root.Item1 + "|" + relative),
                    RootKind = root.Item1,
                    RootPath = root.Item2,
                    RelativePath = relative,
                    Extension = extension,
                    SizeBytes = info.Exists ? info.Length : 0,
                    LastModifiedUtc = info.Exists ? info.LastWriteTimeUtc : null,
                    IsKnownStructuredFile = KnownStructuredEnvirFiles.Contains(Path.GetFileName(file)),
                    EncodingRisk = extension.Equals(".txt", StringComparison.OrdinalIgnoreCase) ? "需保持原编码" : "常规文本"
                };
            }
        }
    }

    private IEnumerable<AdminScriptFileDto> ScanScriptFiles(CancellationToken cancellationToken)
    {
        var scriptRoot = Path.Combine(options.BuildRoot, "Mir200", "Envir", "CSharpScripts");
        if (!Directory.Exists(scriptRoot))
        {
            yield break;
        }

        foreach (var file in SafeEnumerateFiles(scriptRoot, "*", SearchOption.AllDirectories))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var extension = Path.GetExtension(file);
            if (!extension.Equals(".cs", StringComparison.OrdinalIgnoreCase)
                && !extension.Equals(".txt", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var relative = Path.GetRelativePath(scriptRoot, file).Replace('\\', '/');
            var category = relative.Split('/')[0];
            var isLegacy = relative.StartsWith("OldTxtScriptBak/", StringComparison.OrdinalIgnoreCase);
            var info = new FileInfo(file);
            yield return new AdminScriptFileDto
            {
                Id = StableId("script", relative),
                Category = category,
                RelativePath = relative,
                SourcePath = Path.GetRelativePath(options.BuildRoot, file).Replace('\\', '/'),
                Extension = extension,
                IsLegacyArchive = isLegacy,
                SizeBytes = info.Exists ? info.Length : 0,
                LastModifiedUtc = info.Exists ? info.LastWriteTimeUtc : null
            };
        }
    }

    private IEnumerable<AdminDatabaseTableDto> ScanDatabaseTables(CancellationToken cancellationToken)
    {
        var tableReferences = new Dictionary<string, List<AdminSourceReferenceDto>>(StringComparer.OrdinalIgnoreCase);
        foreach (var tableName in ReadSqliteTableNames(cancellationToken))
        {
            tableReferences[tableName] =
            [
                new AdminSourceReferenceDto
                {
                    SourcePath = "Mir2.db",
                    LineNumber = 0
                }
            ];
        }

        foreach (var known in KnownDatabaseDomains.Keys)
        {
            tableReferences.TryAdd(known, new List<AdminSourceReferenceDto>());
        }

        foreach (var pair in tableReferences.OrderBy(item => item.Key, StringComparer.OrdinalIgnoreCase))
        {
            yield return new AdminDatabaseTableDto
            {
                Id = StableId("table", pair.Key),
                TableName = pair.Key,
                Domain = KnownDatabaseDomains.TryGetValue(pair.Key, out var domain) ? domain : "未分类",
                ProviderScope = "SQLite/MySQL",
                EvidenceCount = pair.Value.Count,
                SourceReferences = pair.Value
            };
        }
    }

    private IEnumerable<AdminCommandDto> ResolveCommands(CancellationToken cancellationToken)
    {
        foreach (var command in LoadPublishedCommands(cancellationToken))
        {
            yield return command;
        }
    }

    private IReadOnlySet<string> ReadSqliteTableNames(CancellationToken cancellationToken)
    {
        var tableNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var databasePath = Path.Combine(options.BuildRoot, "Mir2.db");
        if (!File.Exists(databasePath))
        {
            return tableNames;
        }

        try
        {
            var builder = new SqliteConnectionStringBuilder
            {
                DataSource = databasePath,
                Mode = SqliteOpenMode.ReadOnly
            };
            using var connection = new SqliteConnection(builder.ToString());
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%' ORDER BY name;";
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                cancellationToken.ThrowIfCancellationRequested();
                var tableName = reader.GetString(0);
                if (!string.IsNullOrWhiteSpace(tableName))
                {
                    tableNames.Add(tableName);
                }
            }
        }
        catch (SqliteException)
        {
            return tableNames;
        }
        catch (IOException)
        {
            return tableNames;
        }
        catch (UnauthorizedAccessException)
        {
            return tableNames;
        }

        return tableNames;
    }

    private IEnumerable<AdminCommandDto> LoadPublishedCommands(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (string.IsNullOrWhiteSpace(options.CatalogOutputPath) || !File.Exists(options.CatalogOutputPath))
        {
            yield break;
        }

        AdminFeatureCatalogDto? catalog;
        try
        {
            using var stream = File.OpenRead(options.CatalogOutputPath);
            catalog = JsonSerializer.Deserialize<AdminFeatureCatalogDto>(stream);
        }
        catch (JsonException)
        {
            yield break;
        }
        catch (IOException)
        {
            yield break;
        }
        catch (UnauthorizedAccessException)
        {
            yield break;
        }

        if (catalog?.Commands is null || catalog.Commands.Count == 0)
        {
            yield break;
        }

        foreach (var command in catalog.Commands)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!string.IsNullOrWhiteSpace(command.Name))
            {
                yield return command;
            }
        }
    }

    private IEnumerable<AdminRuntimeObjectDto> ScanRuntimeObjects(CancellationToken cancellationToken)
    {
        foreach (var runtimeObject in KnownRuntimeObjects)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var artifact = GetRuntimeObjectArtifact(runtimeObject.Name);
            var references = string.IsNullOrWhiteSpace(artifact)
                ? Array.Empty<AdminSourceReferenceDto>()
                :
                [
                    new AdminSourceReferenceDto
                    {
                        SourcePath = artifact,
                        LineNumber = 0
                    }
                ];

            yield return new AdminRuntimeObjectDto
            {
                Id = StableId("runtime", runtimeObject.Name),
                Name = runtimeObject.Name,
                Domain = runtimeObject.Domain,
                EvidenceCount = references.Length,
                SourceReferences = references
            };
        }
    }

    private string? GetRuntimeObjectArtifact(string objectName)
    {
        var relativePath = objectName.Equals("CommonDB", StringComparison.OrdinalIgnoreCase)
            || objectName.Equals("LocalDB", StringComparison.OrdinalIgnoreCase)
            ? "Mir2.db"
            : Path.Combine("Mir200", "GameSvr.dll");
        return File.Exists(Path.Combine(options.BuildRoot, relativePath))
            ? relativePath.Replace('\\', '/')
            : null;
    }

    private IEnumerable<AdminMirFormsMappingDto> ScanMirFormsMappings(CancellationToken cancellationToken)
    {
        foreach (var target in MirFormsTargets)
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return new AdminMirFormsMappingDto
            {
                Id = StableId("mirforms", target.Key),
                FormName = target.Key,
                SuggestedWebArea = target.Value,
                ReferenceSourcePath = null,
                MigrationStatus = "待迁移"
            };
        }
    }

    private static IEnumerable<string> SafeEnumerateFiles(string root, string searchPattern, SearchOption searchOption)
    {
        try
        {
            return Directory.EnumerateFiles(root, searchPattern, searchOption);
        }
        catch (DirectoryNotFoundException)
        {
            return Array.Empty<string>();
        }
        catch (UnauthorizedAccessException)
        {
            return Array.Empty<string>();
        }
        catch (IOException)
        {
            return Array.Empty<string>();
        }
    }

    private static string ReadText(string path)
    {
        using var stream = File.OpenRead(path);
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return reader.ReadToEnd();
    }

    private static string InferRuntimeValueType(string value)
    {
        if (string.Equals(value, "true", StringComparison.OrdinalIgnoreCase)
            || string.Equals(value, "false", StringComparison.OrdinalIgnoreCase)
            || string.Equals(value, "0", StringComparison.OrdinalIgnoreCase)
            || string.Equals(value, "1", StringComparison.OrdinalIgnoreCase))
        {
            return "Boolean";
        }

        if (long.TryParse(value, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out _))
        {
            return "Integer";
        }

        if (decimal.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out _))
        {
            return "Decimal";
        }

        return "String";
    }

    private static string StableId(string prefix, string value)
    {
        var hash = System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(value));
        return prefix + "-" + Convert.ToHexString(hash, 0, 6).ToLowerInvariant();
    }

    public static async ValueTask SaveSnapshotAsync(AdminFeatureCatalogDto catalog, string outputPath, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath) ?? ".");
        var options = new JsonSerializerOptions
        {
            WriteIndented = true
        };
        await using var stream = File.Create(outputPath);
        await JsonSerializer.SerializeAsync(stream, catalog, options, cancellationToken).ConfigureAwait(false);
    }

}
