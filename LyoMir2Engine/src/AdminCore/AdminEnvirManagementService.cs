using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AdminContracts;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AdminCore;

public sealed class AdminEnvirManagementService : IAdminEnvirManagementService
{
    private const int PreviewLineLimit = 160;
    private const int ImportFileCountLimit = 30;
    private const int ImportFileSizeLimitBytes = 1024 * 1024;
    private const int ImportTotalSizeLimitBytes = 5 * 1024 * 1024;
    private const string MonsterMapBoundaryStatusOk = "通过";
    private const string MonsterMapBoundaryStatusMissingMap = "地图缺失";
    private const string MonsterMapBoundaryStatusOutOfBounds = "坐标越界";
    private const string MonsterMapBoundaryStatusUnknownSize = "尺寸未知";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly HashSet<string> TextExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".cs",
        ".txt",
        ".json",
        ".md",
        ".ini",
        ".conf",
        ".csv",
        ".xml",
        ".log"
    };
    private static readonly HashSet<string> BinaryExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".db",
        ".mdb",
        ".dat",
        ".idx",
        ".bak"
    };
    private static readonly HashSet<string> ReadOnlyTopDirectories = new(StringComparer.OrdinalIgnoreCase)
    {
        "_LegacyTxtBackup",
        "CSharpRuntimeState",
        "PendingSaveJournal",
        "PendingSellOffSnapshotJournal",
        "UserData"
    };
    private static readonly HashSet<string> KnownStructuredFiles = new(StringComparer.OrdinalIgnoreCase)
    {
        "MapInfo.txt",
        "MiniMap.txt",
        "MonGen.txt",
        "Npcs.txt",
        "MerChant.txt",
        "Merchant.txt",
        "StartPoint.txt",
        "GuardList.txt",
        "NoClearMonList.txt",
        "GuildRankNameFilter.txt",
        "MonAttackTrigger.txt",
        "MonSpAbilList.txt",
        "ShopItemList.txt",
        "SaleItemList.txt",
        "MakeItem.txt",
        "CheckItemList.txt",
        "DigItemList.txt",
        "PickItemRule.txt",
        "MonDropLimitList.txt",
        "ItemNameList.txt",
        "GameLogItemNameList.txt",
        "HintItemList.txt",
        "AllowInheritItemList.txt",
        "AllowInheritTIItemList.txt",
        "BoxItem.txt",
        "RefineItem.txt",
        "PetPickItem.txt",
        "Robot.txt",
        "AutoLogin.txt",
        "BotNoAttackList.txt",
        "BotAutoWearEquipments.txt"
    };
    private static readonly string[] DropItemConfigSourcePaths =
    [
        "ShopItemList.txt",
        "SaleItemList.txt",
        "MakeItem.txt",
        "CheckItemList.txt",
        "DigItemList.txt",
        "PickItemRule.txt",
        "MonDropLimitList.txt",
        "ItemNameList.txt",
        "GameLogItemNameList.txt",
        "HintItemList.txt",
        "AllowInheritItemList.txt",
        "AllowInheritTIItemList.txt",
        "BoxItem.txt",
        "RefineItem.txt",
        "PetPickItem.txt"
    ];
    private static readonly string[] ActivityGameplaySourcePaths =
    [
        "MapEvent.txt",
        "GuardList.txt",
        "StartPoint.txt",
        "MiniMap.txt",
        "MonAttackTrigger.txt",
        "MonSpAbilList.txt",
        "NoClearMonList.txt",
        "QuestDiary"
    ];
    private static readonly CSharpParseOptions ScriptParseOptions = new(
        languageVersion: LanguageVersion.Latest,
        preprocessorSymbols: ["SCRIPTING"]);

    private readonly AdminProjectOptions options;
    private readonly IAdminBackupService backupService;
    private readonly IAdminAuditSink auditSink;
    private readonly IAdminRuntimeSnapshotService snapshotService;
    private readonly object npcConfigurationCacheLock = new();
    private readonly object monsterConfigurationCacheLock = new();
    private readonly object dropConfigurationCacheLock = new();
    private AdminEnvirConfigurationCache<AdminEnvirNpcConfigurationDto>? npcConfigurationCache;
    private AdminEnvirConfigurationCache<AdminEnvirMonsterConfigurationDto>? monsterConfigurationCache;
    private AdminEnvirConfigurationCache<AdminEnvirDropConfigurationDto>? dropConfigurationCache;

    public AdminEnvirManagementService(
        AdminProjectOptions options,
        IAdminBackupService backupService,
        IAdminAuditSink auditSink,
        IAdminRuntimeSnapshotService snapshotService)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
        this.backupService = backupService ?? throw new ArgumentNullException(nameof(backupService));
        this.auditSink = auditSink ?? throw new ArgumentNullException(nameof(auditSink));
        this.snapshotService = snapshotService ?? throw new ArgumentNullException(nameof(snapshotService));
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public ValueTask<AdminEnvirOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var envirRoot = GetEnvirRoot();
        if (!Directory.Exists(envirRoot))
        {
            return ValueTask.FromResult(new AdminEnvirOverviewDto
            {
                GeneratedAtUtc = DateTimeOffset.UtcNow,
                RootLabel = "Build/Mir200/Envir",
                RootExists = false,
                Warnings = ["未发现 Build/Mir200/Envir 运行配置目录。"]
            });
        }

        var files = SafeEnumerateFiles(envirRoot)
            .Select(path => BuildFileDto(envirRoot, path))
            .OrderBy(file => file.DirectoryPath, StringComparer.OrdinalIgnoreCase)
            .ThenBy(file => file.TypeLabel, StringComparer.OrdinalIgnoreCase)
            .ThenBy(file => file.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var directories = BuildDirectories(envirRoot, files);
        var latestModifiedUtc = files
            .Where(file => file.LastModifiedUtc.HasValue)
            .Select(file => file.LastModifiedUtc!.Value)
            .DefaultIfEmpty()
            .Max();
        var hasModified = files.Any(file => file.LastModifiedUtc.HasValue);

        return ValueTask.FromResult(new AdminEnvirOverviewDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            RootLabel = "Build/Mir200/Envir",
            RootExists = true,
            Summary = new AdminEnvirSummaryDto
            {
                TotalFileCount = files.Length,
                DirectoryCount = Math.Max(0, directories.Count - 1),
                TextFileCount = files.Count(file => IsTextExtension(file.Extension)),
                CSharpScriptCount = files.Count(file => string.Equals(file.Extension, ".cs", StringComparison.OrdinalIgnoreCase)),
                JsonFileCount = files.Count(file => string.Equals(file.Extension, ".json", StringComparison.OrdinalIgnoreCase)),
                BinaryFileCount = files.Count(file => IsBinaryExtension(file.Extension)),
                EditableCandidateCount = files.Count(file => file.IsEditableCandidate),
                ReadOnlyFileCount = files.Count(file => !file.IsEditableCandidate),
                LatestModifiedUtc = hasModified ? latestModifiedUtc : null
            },
            Directories = directories,
            Files = files,
            TypeFilters = files
                .Select(file => file.TypeLabel)
                .Where(item => !string.IsNullOrWhiteSpace(item))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(item => item, StringComparer.OrdinalIgnoreCase)
                .ToArray(),
            Warnings = BuildOverviewWarnings(files)
        });
    }

    public async ValueTask<AdminEnvirMapConfigurationDto> GetMapConfigurationAsync(CancellationToken cancellationToken = default)
    {
        var envirRoot = GetExistingEnvirRoot();
        var relativePath = "MapInfo.txt";
        var fullPath = ResolveRelativePath(envirRoot, relativePath);
        if (!File.Exists(fullPath))
        {
            return new AdminEnvirMapConfigurationDto
            {
                GeneratedAtUtc = DateTimeOffset.UtcNow,
                Exists = false,
                RelativePath = relativePath,
                Warnings = ["未发现 MapInfo.txt，无法生成地图配置列表。"]
            };
        }

        var bytes = await File.ReadAllBytesAsync(fullPath, cancellationToken).ConfigureAwait(false);
        var document = DecodeText(bytes);
        var sha256 = await ComputeSha256Async(fullPath, cancellationToken).ConfigureAwait(false);
        var lines = SplitNormalizedLines(document.Text);
        var maps = new List<AdminEnvirMapEntryDto>();
        var teleports = new List<AdminEnvirMapTeleportDto>();
        var unparsedLineCount = 0;

        for (var i = 0; i < lines.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var line = lines[i];
            var trimmed = line.Trim();
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                continue;
            }

            if (TryParseMapEntry(trimmed, i + 1, out var map))
            {
                maps.Add(map);
                continue;
            }

            if (TryParseMapTeleport(trimmed, i + 1, out var teleport))
            {
                teleports.Add(teleport);
                continue;
            }

            unparsedLineCount++;
        }

        return new AdminEnvirMapConfigurationDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            Exists = true,
            RelativePath = relativePath,
            EncodingName = document.EncodingName,
            Sha256 = sha256,
            TotalLineCount = lines.Length,
            MapCount = maps.Count,
            TeleportCount = teleports.Count,
            UnparsedLineCount = unparsedLineCount,
            SafeMapCount = maps.Count(map => map.IsSafe),
            FightMapCount = maps.Count(map => map.IsFight),
            NoReconnectMapCount = maps.Count(map => map.NoReconnect),
            DayMapCount = maps.Count(map => map.IsDay),
            NoRecallMapCount = maps.Count(map => map.NoRecall),
            NoRandomMoveMapCount = maps.Count(map => map.NoRandomMove),
            NoPositionMoveMapCount = maps.Count(map => map.NoPositionMove),
            StallMapCount = maps.Count(map => map.Stall),
            StructuredRuleMapCount = maps.Count(map => map.StructuredRuleCount > 0),
            ExtraRuleMapCount = maps.Count(map => map.ExtraRuleCount > 0),
            Maps = maps
                .OrderBy(map => map.MapCode, StringComparer.OrdinalIgnoreCase)
                .ThenBy(map => map.LineNumber)
                .ToArray(),
            Teleports = teleports
                .OrderBy(teleport => teleport.FromMapCode, StringComparer.OrdinalIgnoreCase)
                .ThenBy(teleport => teleport.LineNumber)
                .ToArray(),
            Warnings = BuildMapConfigurationWarnings(document.EncodingName, unparsedLineCount, maps.Count, teleports.Count, maps.Count(map => map.ExtraRuleCount > 0))
        };
    }

    public async ValueTask<AdminEnvirStartPointConfigurationDto> GetStartPointConfigurationAsync(CancellationToken cancellationToken = default)
    {
        var envirRoot = GetExistingEnvirRoot();
        var relativePath = "StartPoint.txt";
        var fullPath = ResolveRelativePath(envirRoot, relativePath);
        if (!File.Exists(fullPath))
        {
            return new AdminEnvirStartPointConfigurationDto
            {
                GeneratedAtUtc = DateTimeOffset.UtcNow,
                Exists = false,
                RelativePath = relativePath,
                Warnings = ["未发现 StartPoint.txt，无法生成出生点配置列表。"]
            };
        }

        var bytes = await File.ReadAllBytesAsync(fullPath, cancellationToken).ConfigureAwait(false);
        var document = DecodeText(bytes);
        var sha256 = await ComputeSha256Async(fullPath, cancellationToken).ConfigureAwait(false);
        var lines = SplitNormalizedLines(document.Text);
        var startPoints = new List<AdminEnvirStartPointEntryDto>();
        var commentLineCount = 0;
        var unparsedLineCount = 0;

        for (var i = 0; i < lines.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var trimmed = lines[i].Trim();
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                continue;
            }

            if (IsConfigurationCommentLine(trimmed) || trimmed.StartsWith("#", StringComparison.Ordinal))
            {
                commentLineCount++;
                continue;
            }

            if (TryParseStartPointLine(trimmed, i + 1, out var startPoint))
            {
                startPoints.Add(startPoint);
                continue;
            }

            unparsedLineCount++;
        }

        return new AdminEnvirStartPointConfigurationDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            Exists = true,
            RelativePath = relativePath,
            EncodingName = document.EncodingName,
            Sha256 = sha256,
            TotalLineCount = lines.Length,
            StartPointCount = startPoints.Count,
            MapCount = startPoints
                .Select(point => point.MapCode)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count(),
            CommentLineCount = commentLineCount,
            UnparsedLineCount = unparsedLineCount,
            StartPoints = startPoints
                .OrderBy(point => point.MapCode, StringComparer.OrdinalIgnoreCase)
                .ThenBy(point => point.LineNumber)
                .ToArray(),
            Warnings = BuildStartPointConfigurationWarnings(document.EncodingName, unparsedLineCount, startPoints.Count)
        };
    }

    public async ValueTask<AdminEnvirMiniMapConfigurationDto> GetMiniMapConfigurationAsync(CancellationToken cancellationToken = default)
    {
        var envirRoot = GetExistingEnvirRoot();
        var relativePath = "MiniMap.txt";
        var fullPath = ResolveRelativePath(envirRoot, relativePath);
        if (!File.Exists(fullPath))
        {
            return new AdminEnvirMiniMapConfigurationDto
            {
                GeneratedAtUtc = DateTimeOffset.UtcNow,
                Exists = false,
                RelativePath = relativePath,
                Warnings = ["未发现 MiniMap.txt，无法生成小地图配置列表。"]
            };
        }

        var bytes = await File.ReadAllBytesAsync(fullPath, cancellationToken).ConfigureAwait(false);
        var document = DecodeText(bytes);
        var sha256 = await ComputeSha256Async(fullPath, cancellationToken).ConfigureAwait(false);
        var lines = SplitNormalizedLines(document.Text);
        var entries = new List<AdminEnvirMiniMapEntryDto>();
        var commentLineCount = 0;
        var unparsedLineCount = 0;

        for (var i = 0; i < lines.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var trimmed = lines[i].Trim();
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                continue;
            }

            if (IsConfigurationCommentLine(trimmed) || trimmed.StartsWith("#", StringComparison.Ordinal))
            {
                commentLineCount++;
                continue;
            }

            if (TryParseMiniMapLine(trimmed, i + 1, out var entry))
            {
                entries.Add(entry);
                continue;
            }

            unparsedLineCount++;
        }

        return new AdminEnvirMiniMapConfigurationDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            Exists = true,
            RelativePath = relativePath,
            EncodingName = document.EncodingName,
            Sha256 = sha256,
            TotalLineCount = lines.Length,
            EntryCount = entries.Count,
            MapCount = entries
                .Select(entry => entry.MapCode)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count(),
            MiniMapIdCount = entries
                .Select(entry => entry.MiniMapId)
                .Distinct()
                .Count(),
            CommentLineCount = commentLineCount,
            UnparsedLineCount = unparsedLineCount,
            Entries = entries
                .OrderBy(entry => entry.MapCode, StringComparer.OrdinalIgnoreCase)
                .ThenBy(entry => entry.LineNumber)
                .ToArray(),
            Warnings = BuildMiniMapConfigurationWarnings(document.EncodingName, unparsedLineCount, entries.Count)
        };
    }

    public async ValueTask<AdminEnvirGuardConfigurationDto> GetGuardConfigurationAsync(CancellationToken cancellationToken = default)
    {
        var envirRoot = GetExistingEnvirRoot();
        var relativePath = "GuardList.txt";
        var fullPath = ResolveRelativePath(envirRoot, relativePath);
        if (!File.Exists(fullPath))
        {
            return new AdminEnvirGuardConfigurationDto
            {
                GeneratedAtUtc = DateTimeOffset.UtcNow,
                Exists = false,
                RelativePath = relativePath,
                Warnings = ["未发现 GuardList.txt，无法生成守卫配置列表。"]
            };
        }

        var bytes = await File.ReadAllBytesAsync(fullPath, cancellationToken).ConfigureAwait(false);
        var document = DecodeText(bytes);
        var sha256 = await ComputeSha256Async(fullPath, cancellationToken).ConfigureAwait(false);
        var lines = SplitNormalizedLines(document.Text);
        var guards = new List<AdminEnvirGuardEntryDto>();
        var commentLineCount = 0;
        var unparsedLineCount = 0;

        for (var i = 0; i < lines.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var trimmed = lines[i].Trim();
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                continue;
            }

            if (IsConfigurationCommentLine(trimmed) || trimmed.StartsWith("#", StringComparison.Ordinal))
            {
                commentLineCount++;
                continue;
            }

            if (TryParseGuardLine(trimmed, i + 1, out var guard))
            {
                guards.Add(guard);
                continue;
            }

            unparsedLineCount++;
        }

        return new AdminEnvirGuardConfigurationDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            Exists = true,
            RelativePath = relativePath,
            EncodingName = document.EncodingName,
            Sha256 = sha256,
            TotalLineCount = lines.Length,
            GuardCount = guards.Count,
            MapCount = guards
                .Select(guard => guard.MapCode)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count(),
            MonsterNameCount = guards
                .Select(guard => guard.MonsterName)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count(),
            DirectionCount = guards
                .Select(guard => guard.Direction)
                .Distinct()
                .Count(),
            CommentLineCount = commentLineCount,
            UnparsedLineCount = unparsedLineCount,
            Guards = guards
                .OrderBy(guard => guard.MapCode, StringComparer.OrdinalIgnoreCase)
                .ThenBy(guard => guard.MonsterName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(guard => guard.LineNumber)
                .ToArray(),
            Warnings = BuildGuardConfigurationWarnings(document.EncodingName, unparsedLineCount, guards.Count)
        };
    }

    public async ValueTask<AdminEnvirNoClearMonsterConfigurationDto> GetNoClearMonsterConfigurationAsync(CancellationToken cancellationToken = default)
    {
        var envirRoot = GetExistingEnvirRoot();
        var relativePath = "NoClearMonList.txt";
        var fullPath = ResolveRelativePath(envirRoot, relativePath);
        if (!File.Exists(fullPath))
        {
            return new AdminEnvirNoClearMonsterConfigurationDto
            {
                GeneratedAtUtc = DateTimeOffset.UtcNow,
                Exists = false,
                RelativePath = relativePath,
                Warnings = ["未发现 NoClearMonList.txt，无法生成免清怪名单列表。"]
            };
        }

        var bytes = await File.ReadAllBytesAsync(fullPath, cancellationToken).ConfigureAwait(false);
        var document = DecodeText(bytes);
        var sha256 = await ComputeSha256Async(fullPath, cancellationToken).ConfigureAwait(false);
        var lines = SplitNormalizedLines(document.Text);
        var entries = new List<AdminEnvirNoClearMonsterEntryDto>();
        var commentLineCount = 0;

        for (var i = 0; i < lines.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var trimmed = lines[i].Trim();
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                continue;
            }

            if (IsConfigurationCommentLine(trimmed) || trimmed.StartsWith("#", StringComparison.Ordinal))
            {
                commentLineCount++;
                continue;
            }

            entries.Add(new AdminEnvirNoClearMonsterEntryDto
            {
                LineNumber = i + 1,
                MonsterName = trimmed,
                RawLine = trimmed
            });
        }

        var duplicateNames = entries
            .GroupBy(entry => entry.MonsterName, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var markedEntries = entries
            .Select(entry => entry with { IsDuplicate = duplicateNames.Contains(entry.MonsterName) })
            .ToArray();

        return new AdminEnvirNoClearMonsterConfigurationDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            Exists = true,
            RelativePath = relativePath,
            EncodingName = document.EncodingName,
            Sha256 = sha256,
            TotalLineCount = lines.Length,
            EntryCount = markedEntries.Length,
            UniqueMonsterNameCount = markedEntries
                .Select(entry => entry.MonsterName)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count(),
            DuplicateNameCount = duplicateNames.Count,
            CommentLineCount = commentLineCount,
            Entries = markedEntries,
            Warnings = BuildNoClearMonsterConfigurationWarnings(document.EncodingName, duplicateNames.Count, markedEntries.Length)
        };
    }

    public async ValueTask<AdminEnvirHintItemListConfigurationDto> GetHintItemListConfigurationAsync(CancellationToken cancellationToken = default)
    {
        var envirRoot = GetExistingEnvirRoot();
        var relativePath = "HintItemList.txt";
        var fullPath = ResolveRelativePath(envirRoot, relativePath);
        if (!File.Exists(fullPath))
        {
            return new AdminEnvirHintItemListConfigurationDto
            {
                GeneratedAtUtc = DateTimeOffset.UtcNow,
                Exists = false,
                RelativePath = relativePath,
                Warnings = ["未发现 HintItemList.txt，无法生成物品提示名单列表。"]
            };
        }

        var bytes = await File.ReadAllBytesAsync(fullPath, cancellationToken).ConfigureAwait(false);
        var document = DecodeText(bytes);
        var sha256 = await ComputeSha256Async(fullPath, cancellationToken).ConfigureAwait(false);
        var lines = SplitNormalizedLines(document.Text);
        var entries = new List<AdminEnvirHintItemListEntryDto>();
        var commentLineCount = 0;

        for (var i = 0; i < lines.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var trimmed = lines[i].Trim();
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                continue;
            }

            if (IsConfigurationCommentLine(trimmed) || trimmed.StartsWith("#", StringComparison.Ordinal))
            {
                commentLineCount++;
                continue;
            }

            entries.Add(new AdminEnvirHintItemListEntryDto
            {
                LineNumber = i + 1,
                ItemName = trimmed,
                RawLine = trimmed
            });
        }

        var duplicateNames = entries
            .GroupBy(entry => entry.ItemName, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var markedEntries = entries
            .Select(entry => entry with { IsDuplicate = duplicateNames.Contains(entry.ItemName) })
            .ToArray();

        return new AdminEnvirHintItemListConfigurationDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            Exists = true,
            RelativePath = relativePath,
            EncodingName = document.EncodingName,
            Sha256 = sha256,
            TotalLineCount = lines.Length,
            EntryCount = markedEntries.Length,
            UniqueItemNameCount = markedEntries
                .Select(entry => entry.ItemName)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count(),
            DuplicateNameCount = duplicateNames.Count,
            CommentLineCount = commentLineCount,
            Entries = markedEntries,
            Warnings = BuildHintItemListConfigurationWarnings(document.EncodingName, duplicateNames.Count, markedEntries.Length)
        };
    }

    public async ValueTask<AdminEnvirMapEventConfigurationDto> GetMapEventConfigurationAsync(CancellationToken cancellationToken = default)
    {
        var envirRoot = GetExistingEnvirRoot();
        var relativePath = "MapEvent.txt";
        var fullPath = ResolveRelativePath(envirRoot, relativePath);
        if (!File.Exists(fullPath))
        {
            return new AdminEnvirMapEventConfigurationDto
            {
                GeneratedAtUtc = DateTimeOffset.UtcNow,
                Exists = false,
                RelativePath = relativePath,
                Warnings = ["未发现 MapEvent.txt，无法生成地图事件文本列表。"]
            };
        }

        var bytes = await File.ReadAllBytesAsync(fullPath, cancellationToken).ConfigureAwait(false);
        var document = DecodeText(bytes);
        var sha256 = await ComputeSha256Async(fullPath, cancellationToken).ConfigureAwait(false);
        var lines = SplitNormalizedLines(document.Text);
        var entries = new List<AdminEnvirMapEventEntryDto>();
        var commentLineCount = 0;

        for (var i = 0; i < lines.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var trimmed = lines[i].Trim();
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                continue;
            }

            if (IsConfigurationCommentLine(trimmed) || trimmed.StartsWith("#", StringComparison.Ordinal))
            {
                commentLineCount++;
                continue;
            }

            entries.Add(new AdminEnvirMapEventEntryDto
            {
                LineNumber = i + 1,
                EventText = trimmed,
                RawLine = trimmed
            });
        }

        var duplicateTexts = entries
            .GroupBy(entry => entry.EventText, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var markedEntries = entries
            .Select(entry => entry with { IsDuplicate = duplicateTexts.Contains(entry.EventText) })
            .ToArray();

        return new AdminEnvirMapEventConfigurationDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            Exists = true,
            RelativePath = relativePath,
            EncodingName = document.EncodingName,
            Sha256 = sha256,
            TotalLineCount = lines.Length,
            EntryCount = markedEntries.Length,
            UniqueEventTextCount = markedEntries
                .Select(entry => entry.EventText)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count(),
            DuplicateTextCount = duplicateTexts.Count,
            CommentLineCount = commentLineCount,
            Entries = markedEntries,
            Warnings = BuildMapEventConfigurationWarnings(document.EncodingName, duplicateTexts.Count, markedEntries.Length)
        };
    }

    public async ValueTask<AdminEnvirGuildRankNameFilterConfigurationDto> GetGuildRankNameFilterConfigurationAsync(CancellationToken cancellationToken = default)
    {
        var envirRoot = GetExistingEnvirRoot();
        var relativePath = "GuildRankNameFilter.txt";
        var fullPath = ResolveRelativePath(envirRoot, relativePath);
        if (!File.Exists(fullPath))
        {
            return new AdminEnvirGuildRankNameFilterConfigurationDto
            {
                GeneratedAtUtc = DateTimeOffset.UtcNow,
                Exists = false,
                RelativePath = relativePath,
                Warnings = ["未发现 GuildRankNameFilter.txt，无法生成行会职位名过滤列表。"]
            };
        }

        var bytes = await File.ReadAllBytesAsync(fullPath, cancellationToken).ConfigureAwait(false);
        var document = DecodeText(bytes);
        var sha256 = await ComputeSha256Async(fullPath, cancellationToken).ConfigureAwait(false);
        var lines = SplitNormalizedLines(document.Text);
        var entries = new List<AdminEnvirGuildRankNameFilterEntryDto>();
        var commentLineCount = 0;

        for (var i = 0; i < lines.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var trimmed = lines[i].Trim();
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                continue;
            }

            if (IsConfigurationCommentLine(trimmed) || trimmed.StartsWith("#", StringComparison.Ordinal))
            {
                commentLineCount++;
                continue;
            }

            entries.Add(new AdminEnvirGuildRankNameFilterEntryDto
            {
                LineNumber = i + 1,
                Name = trimmed,
                RawLine = trimmed
            });
        }

        var duplicateNames = entries
            .GroupBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var markedEntries = entries
            .Select(entry => entry with { IsDuplicate = duplicateNames.Contains(entry.Name) })
            .ToArray();

        return new AdminEnvirGuildRankNameFilterConfigurationDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            Exists = true,
            RelativePath = relativePath,
            EncodingName = document.EncodingName,
            Sha256 = sha256,
            TotalLineCount = lines.Length,
            EntryCount = markedEntries.Length,
            UniqueNameCount = markedEntries
                .Select(entry => entry.Name)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count(),
            DuplicateNameCount = duplicateNames.Count,
            CommentLineCount = commentLineCount,
            Entries = markedEntries,
            Warnings = BuildGuildRankNameFilterConfigurationWarnings(document.EncodingName, duplicateNames.Count, markedEntries.Length)
        };
    }

    public async ValueTask<AdminEnvirMonsterAbilityConfigurationDto> GetMonsterAbilityConfigurationAsync(CancellationToken cancellationToken = default)
    {
        var envirRoot = GetExistingEnvirRoot();
        var attackTriggerResult = await ParseMonsterAttackTriggerSourceFileAsync(envirRoot, cancellationToken).ConfigureAwait(false);
        var specialAbilityResult = await ParseMonsterSpecialAbilitySourceFileAsync(envirRoot, cancellationToken).ConfigureAwait(false);
        var sourceFiles = new[] { attackTriggerResult.SourceFile, specialAbilityResult.SourceFile };
        var duplicateAttackTriggerNames = attackTriggerResult.Entries
            .GroupBy(entry => entry.MonsterName, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var attackTriggers = attackTriggerResult.Entries
            .Select(entry => entry with { IsDuplicate = duplicateAttackTriggerNames.Contains(entry.MonsterName) })
            .OrderBy(entry => entry.MonsterName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(entry => entry.LineNumber)
            .ToArray();
        var specialAbilities = specialAbilityResult.Entries
            .OrderBy(entry => entry.MonsterName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(entry => entry.LineNumber)
            .ToArray();
        var monsterNames = attackTriggers
            .Select(entry => entry.MonsterName)
            .Concat(specialAbilities.Select(entry => entry.MonsterName))
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count();

        return new AdminEnvirMonsterAbilityConfigurationDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            HasAnyFile = sourceFiles.Any(source => source.Exists),
            AttackTriggerCount = attackTriggers.Length,
            SpecialAbilityCount = specialAbilities.Length,
            UniqueMonsterNameCount = monsterNames,
            CommentLineCount = sourceFiles.Sum(source => source.CommentLineCount),
            UnparsedLineCount = sourceFiles.Sum(source => source.UnparsedLineCount),
            SourceFiles = sourceFiles,
            AttackTriggers = attackTriggers,
            SpecialAbilities = specialAbilities,
            Warnings = BuildMonsterAbilityConfigurationWarnings(sourceFiles, attackTriggers.Length, specialAbilities.Length, duplicateAttackTriggerNames.Count)
        };
    }

    public async ValueTask<AdminEnvirNpcConfigurationDto> GetNpcConfigurationAsync(CancellationToken cancellationToken = default)
    {
        var envirRoot = GetExistingEnvirRoot();
        var fingerprint = BuildNpcConfigurationFingerprint(envirRoot, cancellationToken);
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(npcConfigurationCacheLock, 3, "AdminCore/AdminEnvirManagementService.cs :: npcConfigurationCacheLock"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (npcConfigurationCache is not null
                    && string.Equals(npcConfigurationCache.Fingerprint, fingerprint, StringComparison.Ordinal))
                {
                    return npcConfigurationCache.Value;
                }
            }
        }

        var sourceResults = new List<NpcSourceParseResult>
        {
            await ParseNpcSourceFileAsync(envirRoot, "Npcs.txt", "固定 NPC", ParseFixedNpcLine, cancellationToken).ConfigureAwait(false),
            await ParseNpcSourceFileAsync(envirRoot, "Merchant.txt", "商人 NPC", ParseMerchantNpcLine, cancellationToken).ConfigureAwait(false)
        };
        var sourceFiles = sourceResults.Select(result => result.SourceFile).ToArray();
        var npcs = sourceResults.SelectMany(result => result.Npcs)
            .OrderBy(npc => npc.MapCode, StringComparer.OrdinalIgnoreCase)
            .ThenBy(npc => npc.NpcName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(npc => npc.LineNumber)
            .ToArray();
        var scriptIndex = await BuildNpcScriptIndexAsync(envirRoot, cancellationToken).ConfigureAwait(false);
        var linkedNpcs = npcs.Select(npc => BuildNpcScriptLink(npc, scriptIndex)).ToArray();
        var warnings = BuildNpcConfigurationWarnings(sourceFiles, linkedNpcs);

        var configuration = new AdminEnvirNpcConfigurationDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            HasAnyFile = sourceFiles.Any(file => file.Exists),
            TotalNpcCount = linkedNpcs.Length,
            FixedNpcCount = linkedNpcs.Count(npc => string.Equals(npc.SourceKind, "固定 NPC", StringComparison.OrdinalIgnoreCase)),
            MerchantNpcCount = linkedNpcs.Count(npc => string.Equals(npc.SourceKind, "商人 NPC", StringComparison.OrdinalIgnoreCase)),
            MapCount = npcs
                .Select(npc => npc.MapCode)
                .Where(map => !string.IsNullOrWhiteSpace(map))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count(),
            ScriptBindingCount = linkedNpcs.Count(npc => !string.IsNullOrWhiteSpace(npc.ScriptName)),
            ScriptLinkMatchedCount = linkedNpcs.Count(npc => string.Equals(npc.ScriptLinkStatus, "已命中", StringComparison.OrdinalIgnoreCase)),
            ScriptLinkReviewCount = linkedNpcs.Count(npc => string.Equals(npc.ScriptLinkStatus, "需核对", StringComparison.OrdinalIgnoreCase)),
            ScriptLinkMissingCount = linkedNpcs.Count(npc => string.Equals(npc.ScriptLinkStatus, "缺失", StringComparison.OrdinalIgnoreCase)),
            ScriptLinkUnresolvedCount = linkedNpcs.Count(npc => string.Equals(npc.ScriptLinkStatus, "无核验目标", StringComparison.OrdinalIgnoreCase)),
            FieldModelCoveredCount = linkedNpcs.Count(npc => npc.StructuredFieldCount > 0),
            ExtraFieldNpcCount = linkedNpcs.Count(npc => npc.ExtraFieldCount > 0),
            CommentLineCount = sourceFiles.Sum(file => file.CommentLineCount),
            UnparsedLineCount = sourceFiles.Sum(file => file.UnparsedLineCount),
            SourceFiles = sourceFiles,
            Npcs = linkedNpcs,
            Warnings = warnings
        };
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(npcConfigurationCacheLock, 3, "AdminCore/AdminEnvirManagementService.cs :: npcConfigurationCacheLock"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                npcConfigurationCache = new AdminEnvirConfigurationCache<AdminEnvirNpcConfigurationDto>(fingerprint, configuration);
            }
        }

        return configuration;
    }

    public async ValueTask<AdminEnvirMonsterConfigurationDto> GetMonsterConfigurationAsync(CancellationToken cancellationToken = default)
    {
        var envirRoot = GetExistingEnvirRoot();
        var fingerprint = BuildMonsterConfigurationFingerprint(envirRoot, cancellationToken);
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(monsterConfigurationCacheLock, 2, "AdminCore/AdminEnvirManagementService.cs :: monsterConfigurationCacheLock"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (monsterConfigurationCache is not null
                    && string.Equals(monsterConfigurationCache.Fingerprint, fingerprint, StringComparison.Ordinal))
                {
                    return monsterConfigurationCache.Value;
                }
            }
        }

        var sourceResults = new List<MonsterSourceParseResult>();
        var pendingFiles = new Queue<string>();
        var visitedFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        pendingFiles.Enqueue("MonGen.txt");

        while (pendingFiles.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var relativePath = pendingFiles.Dequeue();
            if (!visitedFiles.Add(relativePath))
            {
                continue;
            }

            var sourceResult = await ParseMonsterSourceFileAsync(envirRoot, relativePath, cancellationToken).ConfigureAwait(false);
            sourceResults.Add(sourceResult);
            foreach (var loadGenReference in sourceResult.LoadGenReferences)
            {
                if (!visitedFiles.Contains(loadGenReference))
                {
                    pendingFiles.Enqueue(loadGenReference);
                }
            }
        }

        var mapBoundaries = await BuildMonsterMapBoundaryIndexAsync(envirRoot, cancellationToken).ConfigureAwait(false);
        var mapBoundaryEntries = mapBoundaries
            .Select(boundary => BuildMonsterMapBoundaryDto(boundary.Key, boundary.Value))
            .OrderBy(boundary => boundary.MapCode, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var sourceFiles = sourceResults.Select(result => result.SourceFile).ToArray();
        var spawns = sourceResults
            .SelectMany(result => result.Spawns)
            .Select(spawn => AttachMonsterMapBoundary(spawn, mapBoundaries))
            .OrderBy(spawn => spawn.MapCode, StringComparer.OrdinalIgnoreCase)
            .ThenBy(spawn => spawn.MonsterName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(spawn => spawn.LineNumber)
            .ToArray();

        var configuration = new AdminEnvirMonsterConfigurationDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            HasAnyFile = sourceFiles.Any(file => file.Exists),
            TotalSpawnCount = spawns.Length,
            MapCount = spawns
                .Select(spawn => spawn.MapCode)
                .Where(map => !string.IsNullOrWhiteSpace(map))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count(),
            MonsterNameCount = spawns
                .Select(spawn => spawn.MonsterName)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count(),
            TotalConfiguredCount = spawns.Sum(spawn => Math.Max(0, spawn.Count)),
            MissionSpawnCount = spawns.Count(spawn => spawn.MissionGenRate > 0),
            ZeroRangeCount = spawns.Count(spawn => spawn.Range == 0),
            FastRespawnCount = spawns.Count(spawn => spawn.RespawnMinutes > 0 && spawn.RespawnMinutes <= 10),
            MapBoundaryOkCount = spawns.Count(spawn => string.Equals(spawn.MapBoundaryStatus, MonsterMapBoundaryStatusOk, StringComparison.OrdinalIgnoreCase)),
            MapBoundaryMissingMapCount = spawns.Count(spawn => string.Equals(spawn.MapBoundaryStatus, MonsterMapBoundaryStatusMissingMap, StringComparison.OrdinalIgnoreCase)),
            MapBoundaryOutOfBoundsCount = spawns.Count(spawn => string.Equals(spawn.MapBoundaryStatus, MonsterMapBoundaryStatusOutOfBounds, StringComparison.OrdinalIgnoreCase)),
            MapBoundaryUnknownSizeCount = spawns.Count(spawn => string.Equals(spawn.MapBoundaryStatus, MonsterMapBoundaryStatusUnknownSize, StringComparison.OrdinalIgnoreCase)),
            CommentLineCount = sourceFiles.Sum(file => file.CommentLineCount),
            LoadGenReferenceCount = sourceFiles.Sum(file => file.LoadGenReferenceCount),
            UnparsedLineCount = sourceFiles.Sum(file => file.UnparsedLineCount),
            SourceFiles = sourceFiles,
            MapBoundaries = mapBoundaryEntries,
            Spawns = spawns,
            Warnings = BuildMonsterConfigurationWarnings(sourceFiles, spawns)
        };
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(monsterConfigurationCacheLock, 2, "AdminCore/AdminEnvirManagementService.cs :: monsterConfigurationCacheLock"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                monsterConfigurationCache = new AdminEnvirConfigurationCache<AdminEnvirMonsterConfigurationDto>(fingerprint, configuration);
            }
        }

        return configuration;
    }

    public async ValueTask<AdminEnvirDropConfigurationDto> GetDropConfigurationAsync(CancellationToken cancellationToken = default)
    {
        var envirRoot = GetExistingEnvirRoot();
        var fingerprint = BuildDropConfigurationFingerprint(envirRoot, cancellationToken);
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(dropConfigurationCacheLock, 1, "AdminCore/AdminEnvirManagementService.cs :: dropConfigurationCacheLock"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (dropConfigurationCache is not null
                    && string.Equals(dropConfigurationCache.Fingerprint, fingerprint, StringComparison.Ordinal))
                {
                    return dropConfigurationCache.Value;
                }
            }
        }

        var dropsDirectoryRelativePath = "CSharpScripts/Drops";
        var dropsDirectory = ResolveRelativePath(envirRoot, dropsDirectoryRelativePath);
        var sourceResults = Array.Empty<DropSourceParseResult>();

        if (Directory.Exists(dropsDirectory))
        {
            var dropFiles = SafeEnumerateFiles(dropsDirectory)
                .Where(path => string.Equals(Path.GetExtension(path), ".cs", StringComparison.OrdinalIgnoreCase))
                .OrderBy(path => ToRelativePath(envirRoot, path), StringComparer.OrdinalIgnoreCase)
                .ToArray();
            var parsedResults = new DropSourceParseResult?[dropFiles.Length];
            await Parallel.ForEachAsync(
                Enumerable.Range(0, dropFiles.Length),
                new ParallelOptions
                {
                    CancellationToken = cancellationToken,
                    MaxDegreeOfParallelism = GetConfigurationParseParallelism()
                },
                async (index, token) =>
                {
                    parsedResults[index] = await ParseDropSourceFileAsync(envirRoot, dropFiles[index], token).ConfigureAwait(false);
                }).ConfigureAwait(false);
            sourceResults = parsedResults
                .Where(static result => result is not null)
                .Select(static result => result!)
                .ToArray();
        }
        else
        {
            cancellationToken.ThrowIfCancellationRequested();
        }

        var sourceFiles = sourceResults.Select(result => result.SourceFile).ToArray();
        var entries = sourceResults
            .SelectMany(result => result.Entries)
            .OrderBy(entry => entry.TableKey, StringComparer.OrdinalIgnoreCase)
            .ThenBy(entry => entry.LineNumber)
            .ToArray();
        var tables = BuildDropTables(sourceResults, entries);
        var itemConfigSources = new List<AdminEnvirItemConfigSourceDto>();
        foreach (var relativePath in DropItemConfigSourcePaths)
        {
            cancellationToken.ThrowIfCancellationRequested();
            itemConfigSources.Add(await BuildItemConfigSourceAsync(envirRoot, relativePath, cancellationToken).ConfigureAwait(false));
        }

        var configuration = new AdminEnvirDropConfigurationDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            HasDropsDirectory = Directory.Exists(dropsDirectory),
            DropsDirectory = dropsDirectoryRelativePath,
            SourceFileCount = sourceFiles.Length,
            TableCount = tables.Count,
            DistinctTableKeyCount = tables
                .Select(table => table.TableKey)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count(),
            EntryCount = entries.Length,
            ItemEntryCount = entries.Count(entry => string.Equals(entry.EntryKind, "物品", StringComparison.OrdinalIgnoreCase)),
            GoldEntryCount = entries.Count(entry => string.Equals(entry.EntryKind, "金币", StringComparison.OrdinalIgnoreCase)),
            GroupEntryCount = entries.Count(entry => string.Equals(entry.EntryKind, "分组", StringComparison.OrdinalIgnoreCase)),
            QuestRequiredEntryCount = entries.Count(entry => entry.QuestRequired),
            UniqueItemCount = entries
                .Select(entry => entry.ItemName)
                .Where(item => !string.IsNullOrWhiteSpace(item))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count(),
            ItemConfigSourceCount = itemConfigSources.Count,
            ExistingItemConfigSourceCount = itemConfigSources.Count(source => source.Exists),
            SyntaxErrorCount = sourceFiles.Sum(file => file.SyntaxErrorCount),
            UnparsedEntryCount = sourceFiles.Sum(file => file.UnparsedEntryCount),
            SourceFiles = sourceFiles,
            Tables = tables,
            Entries = entries,
            ItemConfigSources = itemConfigSources,
            Warnings = BuildDropConfigurationWarnings(dropsDirectoryRelativePath, Directory.Exists(dropsDirectory), sourceFiles, entries, itemConfigSources)
        };
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(dropConfigurationCacheLock, 1, "AdminCore/AdminEnvirManagementService.cs :: dropConfigurationCacheLock"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                dropConfigurationCache = new AdminEnvirConfigurationCache<AdminEnvirDropConfigurationDto>(fingerprint, configuration);
            }
        }

        return configuration;
    }

    public async ValueTask<AdminEnvirActivityConfigurationDto> GetActivityConfigurationAsync(CancellationToken cancellationToken = default)
    {
        var envirRoot = GetExistingEnvirRoot();
        var sourceResults = new List<ActivitySourceParseResult>();
        foreach (var fullPath in SafeEnumerateFiles(Path.Combine(envirRoot, "CSharpScripts"))
            .Where(path => string.Equals(Path.GetExtension(path), ".cs", StringComparison.OrdinalIgnoreCase))
            .Select(path => new { FullPath = path, RelativePath = ToRelativePath(envirRoot, path) })
            .Where(item => IsActivityScriptPath(item.RelativePath))
            .OrderBy(item => item.RelativePath, StringComparer.OrdinalIgnoreCase))
        {
            cancellationToken.ThrowIfCancellationRequested();
            sourceResults.Add(await ParseActivitySourceFileAsync(envirRoot, fullPath.FullPath, cancellationToken).ConfigureAwait(false));
        }

        var sourceFiles = sourceResults.Select(result => result.SourceFile).ToArray();
        var entries = sourceResults
            .SelectMany(result => result.Entries)
            .OrderBy(entry => entry.EntryKind, StringComparer.OrdinalIgnoreCase)
            .ThenBy(entry => entry.Key, StringComparer.OrdinalIgnoreCase)
            .ThenBy(entry => entry.LineNumber)
            .ToArray();
        var gameplaySources = new List<AdminEnvirActivityGameplaySourceDto>();
        foreach (var relativePath in ActivityGameplaySourcePaths)
        {
            cancellationToken.ThrowIfCancellationRequested();
            gameplaySources.Add(await BuildActivityGameplaySourceAsync(envirRoot, relativePath, cancellationToken).ConfigureAwait(false));
        }

        return new AdminEnvirActivityConfigurationDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            HasAnySource = sourceFiles.Length > 0 || gameplaySources.Any(source => source.Exists),
            SourceFileCount = sourceFiles.Length,
            EntryCount = entries.Length,
            EventDefinitionCount = entries.Count(entry => string.Equals(entry.EntryKind, "事件定义", StringComparison.OrdinalIgnoreCase)),
            EventHandlerCount = entries.Count(entry => string.Equals(entry.EntryKind, "事件标签", StringComparison.OrdinalIgnoreCase)),
            MapQuestEntryCount = entries.Count(entry => string.Equals(entry.EntryKind, "地图任务", StringComparison.OrdinalIgnoreCase)),
            QuestDefinitionCount = entries.Count(entry => string.Equals(entry.EntryKind, "任务定义", StringComparison.OrdinalIgnoreCase)),
            QuestTaskCount = entries.Count(entry => entry.EntryKind.StartsWith("任务", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(entry.EntryKind, "任务定义", StringComparison.OrdinalIgnoreCase)),
            TimerHookCount = entries.Count(entry => string.Equals(entry.EntryKind, "定时器", StringComparison.OrdinalIgnoreCase)),
            QuestHookCount = entries.Count(entry => entry.EntryKind.Contains("任务 Hook", StringComparison.OrdinalIgnoreCase)),
            NpcPageCount = entries.Count(entry => string.Equals(entry.EntryKind, "NPC 页面", StringComparison.OrdinalIgnoreCase)),
            StandardFuncHookCount = entries.Count(entry => string.Equals(entry.EntryKind, "标准函数 Hook", StringComparison.OrdinalIgnoreCase)),
            NoticeEntryCount = entries.Count(entry => string.Equals(entry.EntryKind, "公告", StringComparison.OrdinalIgnoreCase)),
            GameplaySourceCount = gameplaySources.Count,
            ExistingGameplaySourceCount = gameplaySources.Count(source => source.Exists),
            SyntaxErrorCount = sourceFiles.Sum(file => file.SyntaxErrorCount),
            UnparsedEntryCount = sourceFiles.Sum(file => file.UnparsedEntryCount),
            SourceFiles = sourceFiles,
            Entries = entries,
            GameplaySources = gameplaySources,
            Warnings = BuildActivityConfigurationWarnings(sourceFiles, entries, gameplaySources)
        };
    }

    public async ValueTask<AdminEnvirFilePreviewDto> ReadPreviewAsync(string relativePath, CancellationToken cancellationToken = default)
    {
        var envirRoot = GetExistingEnvirRoot();
        var fullPath = ResolveRelativePath(envirRoot, relativePath);
        var file = BuildFileDto(envirRoot, fullPath);
        if (!File.Exists(fullPath))
        {
            return new AdminEnvirFilePreviewDto
            {
                RelativePath = file.RelativePath,
                DisplayName = file.DisplayName,
                Exists = false,
                AssetKind = file.AssetKind,
                ManagedScope = file.ManagedScope,
                AccessMode = file.AccessMode,
                Notes = "文件不存在，请刷新 Envir 资源列表。"
            };
        }

        var info = new FileInfo(fullPath);
        var sha256 = await ComputeSha256Async(fullPath, cancellationToken).ConfigureAwait(false);
        if (!IsTextExtension(file.Extension) || IsBinaryExtension(file.Extension))
        {
            return new AdminEnvirFilePreviewDto
            {
                RelativePath = file.RelativePath,
                DisplayName = file.DisplayName,
                Exists = true,
                IsText = false,
                SizeBytes = info.Length,
                LastModifiedUtc = info.LastWriteTimeUtc,
                Sha256 = sha256,
                AssetKind = file.AssetKind,
                ManagedScope = file.ManagedScope,
                AccessMode = file.AccessMode,
                Notes = file.Notes
            };
        }

        var bytes = await File.ReadAllBytesAsync(fullPath, cancellationToken).ConfigureAwait(false);
        var document = DecodeText(bytes);
        var lines = SplitLines(document.Text);
        var previewLines = lines.Take(PreviewLineLimit).ToArray();
        return new AdminEnvirFilePreviewDto
        {
            RelativePath = file.RelativePath,
            DisplayName = file.DisplayName,
            Exists = true,
            IsText = true,
            EncodingName = document.EncodingName,
            TotalLines = string.IsNullOrEmpty(document.Text) ? 0 : lines.Length,
            PreviewLineCount = previewLines.Length,
            Truncated = lines.Length > previewLines.Length,
            ContentPreview = string.Join(Environment.NewLine, previewLines),
            SizeBytes = info.Length,
            LastModifiedUtc = info.LastWriteTimeUtc,
            Sha256 = sha256,
            AssetKind = file.AssetKind,
            ManagedScope = file.ManagedScope,
            AccessMode = file.AccessMode,
            Notes = file.Notes
        };
    }

    public async ValueTask<AdminEnvirTextDocumentDto> ReadDocumentAsync(string relativePath, CancellationToken cancellationToken = default)
    {
        var envirRoot = GetExistingEnvirRoot();
        var fullPath = ResolveRelativePath(envirRoot, relativePath);
        var file = BuildFileDto(envirRoot, fullPath);
        if (!File.Exists(fullPath))
        {
            return new AdminEnvirTextDocumentDto
            {
                RelativePath = file.RelativePath,
                DisplayName = file.DisplayName,
                Exists = false,
                Editable = false,
                BlockReason = "文件不存在，请刷新 Envir 资源列表。",
                AssetKind = file.AssetKind,
                ManagedScope = file.ManagedScope,
                AccessMode = file.AccessMode,
                Notes = file.Notes
            };
        }

        var info = new FileInfo(fullPath);
        var sha256 = await ComputeSha256Async(fullPath, cancellationToken).ConfigureAwait(false);
        if (!IsTextExtension(file.Extension) || IsBinaryExtension(file.Extension))
        {
            return new AdminEnvirTextDocumentDto
            {
                RelativePath = file.RelativePath,
                DisplayName = file.DisplayName,
                Exists = true,
                Editable = false,
                BlockReason = "当前资源不是可编辑文本配置。",
                Sha256 = sha256,
                SizeBytes = info.Length,
                LastModifiedUtc = info.LastWriteTimeUtc,
                AssetKind = file.AssetKind,
                ManagedScope = file.ManagedScope,
                AccessMode = file.AccessMode,
                Notes = file.Notes
            };
        }

        var bytes = await File.ReadAllBytesAsync(fullPath, cancellationToken).ConfigureAwait(false);
        var document = DecodeText(bytes);
        var editable = IsEditableTextConfiguration(file);
        return new AdminEnvirTextDocumentDto
        {
            RelativePath = file.RelativePath,
            DisplayName = file.DisplayName,
            Exists = true,
            Editable = editable,
            BlockReason = editable ? null : BuildEditBlockReason(file),
            EncodingName = document.EncodingName,
            NewLineKind = DetectNewLineKind(document.Text),
            TotalLines = CountLines(document.Text),
            Content = document.Text,
            Sha256 = sha256,
            SizeBytes = info.Length,
            LastModifiedUtc = info.LastWriteTimeUtc,
            AssetKind = file.AssetKind,
            ManagedScope = file.ManagedScope,
            AccessMode = file.AccessMode,
            Notes = file.Notes,
            RequiresSyntaxValidation = IsManagedCSharpScript(file)
        };
    }

    public async ValueTask<AdminEnvirSavePreviewDto> PreviewSaveAsync(AdminEnvirSavePreviewRequestDto request, CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        var expectedSha256 = (request.ExpectedSha256 ?? string.Empty).Trim();
        var document = await ReadDocumentAsync(request.RelativePath, cancellationToken).ConfigureAwait(false);
        var content = request.Content ?? string.Empty;
        var diff = BuildDiffStats(document.Content, content);
        var blockReason = GetSaveBlockReason(document, expectedSha256, diff);
        var validation = ValidateContent(document, content);
        if (string.IsNullOrWhiteSpace(blockReason) && validation.HasErrors)
        {
            blockReason = "C# 运行脚本语法校验未通过，请修正后再保存。";
        }

        return new AdminEnvirSavePreviewDto
        {
            PreviewedAtUtc = DateTimeOffset.UtcNow,
            RelativePath = document.RelativePath,
            DisplayName = document.DisplayName,
            CanSave = string.IsNullOrWhiteSpace(blockReason),
            BlockReason = blockReason,
            ExpectedSha256 = expectedSha256,
            CurrentSha256 = document.Sha256,
            EncodingName = document.EncodingName,
            NewLineKind = document.NewLineKind,
            OldLineCount = diff.OldLineCount,
            NewLineCount = diff.NewLineCount,
            ChangedLineCount = diff.ChangedLineCount,
            FirstDiffLines = diff.FirstDiffLines,
            DiffSummary = diff.Summary,
            Impact = BuildSaveImpact(document),
            ValidationStatus = validation.Status,
            ValidationErrorCount = validation.ErrorCount,
            ValidationMessages = validation.Messages
        };
    }

    public async ValueTask<AdminEnvirSaveResultDto> SaveAsync(
        string actor,
        string? clientIp,
        AdminEnvirSaveRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        var preview = await PreviewSaveAsync(new AdminEnvirSavePreviewRequestDto
        {
            RelativePath = request.RelativePath,
            ExpectedSha256 = request.ExpectedSha256,
            Content = request.Content
        }, cancellationToken).ConfigureAwait(false);
        if (!preview.CanSave)
        {
            throw new InvalidOperationException(preview.BlockReason ?? "当前 Envir 文本配置不能保存。");
        }

        var envirRoot = GetExistingEnvirRoot();
        var fullPath = ResolveRelativePath(envirRoot, request.RelativePath);
        var before = await ReadDocumentAsync(request.RelativePath, cancellationToken).ConfigureAwait(false);
        var backup = await backupService.BackupFileAsync(fullPath, "envir-text-save", cancellationToken).ConfigureAwait(false);
        var newText = NormalizeNewLinesForWrite(request.Content ?? string.Empty, before.NewLineKind);
        await File.WriteAllTextAsync(fullPath, newText, GetEncodingForWrite(before.EncodingName), cancellationToken).ConfigureAwait(false);
        var afterSha256 = await ComputeSha256Async(fullPath, cancellationToken).ConfigureAwait(false);
        var diff = BuildDiffStats(before.Content, request.Content ?? string.Empty);
        var validation = ValidateContent(before, request.Content ?? string.Empty);

        var result = new AdminEnvirSaveResultDto
        {
            SavedAtUtc = DateTimeOffset.UtcNow,
            RelativePath = before.RelativePath,
            DisplayName = before.DisplayName,
            Backup = backup,
            BeforeSha256 = before.Sha256,
            AfterSha256 = afterSha256,
            EncodingName = before.EncodingName,
            NewLineKind = before.NewLineKind,
            OldLineCount = diff.OldLineCount,
            NewLineCount = diff.NewLineCount,
            ChangedLineCount = diff.ChangedLineCount,
            DiffSummary = diff.Summary,
            ValidationStatus = validation.Status,
            ValidationErrorCount = validation.ErrorCount,
            ValidationMessages = validation.Messages
        };

        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = result.SavedAtUtc,
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = "SaveEnvirTextConfiguration",
            Target = before.RelativePath,
            Result = "Success",
            Detail = $"已保存 Envir 文本配置，备份={backup.BackupPath}，校验={result.ValidationStatus}",
            BeforeSnapshot = BuildTextSnapshot(before.RelativePath, before.EncodingName, before.NewLineKind, before.TotalLines, before.Sha256),
            AfterSnapshot = BuildTextSnapshot(result.RelativePath, result.EncodingName, result.NewLineKind, result.NewLineCount, result.AfterSha256),
            Diff = result.DiffSummary
        }, cancellationToken).ConfigureAwait(false);

        return result;
    }

    public async ValueTask<AdminEnvirScriptDebugResultDto> DebugScriptAsync(
        string actor,
        string? clientIp,
        AdminEnvirScriptDebugRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        var reason = NormalizeOperationReason(request.Reason);
        var expectedSha256 = RequireExpectedSha256(request.ExpectedSha256);
        var document = await ReadDocumentAsync(request.RelativePath, cancellationToken).ConfigureAwait(false);
        if (!document.Exists)
        {
            throw new FileNotFoundException("Envir C# 运行脚本不存在，请刷新资源列表。", request.RelativePath);
        }

        if (!document.RequiresSyntaxValidation || !IsManagedCSharpScript(document))
        {
            throw new InvalidOperationException("在线调试只允许受管 CSharpScripts 运行脚本。");
        }

        if (!string.Equals(expectedSha256, document.Sha256, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("脚本已被其他操作修改，请重新读取后再调试。");
        }

        var envirRoot = GetExistingEnvirRoot();
        var fullPath = ResolveRelativePath(envirRoot, document.RelativePath);
        var backup = await backupService.BackupFileAsync(fullPath, "envir-script-debug-snapshot", cancellationToken).ConfigureAwait(false);
        var content = request.Content ?? string.Empty;
        var result = await BuildScriptDebugResultAsync(document, content, expectedSha256, backup, reason, cancellationToken).ConfigureAwait(false);

        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = result.DebuggedAtUtc,
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = "DebugEnvirCSharpScript",
            Target = document.RelativePath,
            Result = result.CanPassRuntimeValidation ? "Success" : "Warning",
            Detail = $"已完成 Envir C# 运行脚本在线调试验证，状态={result.Status}，备份={backup.BackupPath}，原因={reason}",
            BeforeSnapshot = BuildTextSnapshot(document.RelativePath, document.EncodingName, document.NewLineKind, document.TotalLines, document.Sha256),
            AfterSnapshot = JsonSerializer.Serialize(result, JsonOptions),
            Diff = "DebugStatus=" + result.Status
                + "; SyntaxErrors=" + result.SyntaxErrorCount
                + "; RegisterMethods=" + result.RegisterMethodCount
        }, cancellationToken).ConfigureAwait(false);

        return result;
    }

    public async ValueTask<AdminEnvirResourceOperationResultDto> RenameResourceAsync(
        string actor,
        string? clientIp,
        AdminEnvirRenameRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        var envirRoot = GetExistingEnvirRoot();
        var fullPath = ResolveRelativePath(envirRoot, request.RelativePath);
        var file = RequireEditableExistingResource(envirRoot, fullPath);
        var expectedSha256 = RequireExpectedSha256(request.ExpectedSha256);
        var currentSha256 = await ComputeSha256Async(fullPath, cancellationToken).ConfigureAwait(false);
        if (!string.Equals(expectedSha256, currentSha256, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("文件已被其他操作修改，请刷新资源后再重命名。");
        }

        var reason = NormalizeOperationReason(request.Reason);
        var newFileName = NormalizeNewFileName(request.NewFileName);
        if (string.Equals(file.DisplayName, newFileName, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("新文件名与当前文件名相同。");
        }

        var currentExtension = Path.GetExtension(file.DisplayName);
        var newExtension = Path.GetExtension(newFileName);
        if (!string.Equals(currentExtension, newExtension, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("重命名必须保持原扩展名，避免改变配置类型。");
        }

        var directoryPath = Path.GetDirectoryName(fullPath) ?? envirRoot;
        var targetFullPath = AdminPathGuard.RequirePathUnderRoot(envirRoot, Path.Combine(directoryPath, newFileName));
        if (File.Exists(targetFullPath) || Directory.Exists(targetFullPath))
        {
            throw new InvalidOperationException("目标文件名已存在，请换一个名称。");
        }

        var targetRelativePath = ToRelativePath(envirRoot, targetFullPath);
        var backup = await backupService.BackupFileAsync(fullPath, "envir-resource-rename", cancellationToken).ConfigureAwait(false);
        File.Move(fullPath, targetFullPath);
        var afterSha256 = await ComputeSha256Async(targetFullPath, cancellationToken).ConfigureAwait(false);
        var result = new AdminEnvirResourceOperationResultDto
        {
            OperatedAtUtc = DateTimeOffset.UtcNow,
            Operation = "重命名",
            RelativePath = file.RelativePath,
            NewRelativePath = targetRelativePath,
            DisplayName = newFileName,
            Backup = backup,
            BeforeSha256 = currentSha256,
            AfterSha256 = afterSha256,
            AssetKind = file.AssetKind,
            Reason = reason
        };

        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = result.OperatedAtUtc,
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = "RenameEnvirResource",
            Target = file.RelativePath,
            Result = "Success",
            Detail = $"已重命名 Envir 资源为 {targetRelativePath}，备份={backup.BackupPath}，原因={reason}",
            BeforeSnapshot = BuildResourceSnapshot(file, currentSha256, exists: true),
            AfterSnapshot = BuildResourceSnapshot(BuildFileDto(envirRoot, targetFullPath), afterSha256, exists: true),
            Diff = "RenameFrom=" + file.RelativePath + "; RenameTo=" + targetRelativePath
        }, cancellationToken).ConfigureAwait(false);

        return result;
    }

    public async ValueTask<AdminEnvirResourceOperationResultDto> DeleteResourceAsync(
        string actor,
        string? clientIp,
        AdminEnvirDeleteRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        var envirRoot = GetExistingEnvirRoot();
        var fullPath = ResolveRelativePath(envirRoot, request.RelativePath);
        var file = RequireEditableExistingResource(envirRoot, fullPath);
        var expectedSha256 = RequireExpectedSha256(request.ExpectedSha256);
        var currentSha256 = await ComputeSha256Async(fullPath, cancellationToken).ConfigureAwait(false);
        if (!string.Equals(expectedSha256, currentSha256, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("文件已被其他操作修改，请刷新资源后再删除。");
        }

        var reason = NormalizeOperationReason(request.Reason);
        var backup = await backupService.BackupFileAsync(fullPath, "envir-resource-delete", cancellationToken).ConfigureAwait(false);
        var snapshot = await snapshotService.CreateSnapshotAsync(
            actor,
            clientIp,
            "Envir",
            "ResourceDelete",
            file.RelativePath,
            "DeleteEnvirResource",
            new
            {
                Request = new
                {
                    file.RelativePath,
                    request.ExpectedSha256,
                    Reason = reason
                },
                Resource = file,
                CurrentSha256 = currentSha256,
                Backup = backup
            },
            cancellationToken).ConfigureAwait(false);
        File.Delete(fullPath);
        var result = new AdminEnvirResourceOperationResultDto
        {
            OperatedAtUtc = DateTimeOffset.UtcNow,
            Operation = "删除",
            RelativePath = file.RelativePath,
            DisplayName = file.DisplayName,
            Backup = backup,
            BeforeSha256 = currentSha256,
            AssetKind = file.AssetKind,
            Reason = reason
        };

        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = result.OperatedAtUtc,
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = "DeleteEnvirResource",
            Target = file.RelativePath,
            Result = "Success",
            Detail = JsonSerializer.Serialize(new
            {
                Summary = "已删除 Envir 资源：" + file.RelativePath,
                Request = new
                {
                    file.RelativePath,
                    request.ExpectedSha256,
                    Reason = reason
                },
                Snapshot = snapshot,
                Result = new
                {
                    Summary = "已删除 Envir 资源：" + file.RelativePath + "，备份=" + backup.BackupPath,
                    Resource = result
                }
            }, JsonOptions),
            BeforeSnapshot = BuildResourceSnapshot(file, currentSha256, exists: true),
            AfterSnapshot = BuildDeletedResourceSnapshot(file, backup.BackupPath),
            Diff = "Deleted=" + file.RelativePath
        }, cancellationToken).ConfigureAwait(false);

        return result;
    }

    public async ValueTask<AdminEnvirImportPreviewDto> PreviewImportAsync(
        AdminEnvirImportPreviewRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        var envirRoot = GetExistingEnvirRoot();
        var targetDirectory = ResolveImportTargetDirectory(envirRoot, request.TargetDirectory);
        var targetDirectoryRelative = ToRelativePath(envirRoot, targetDirectory);
        var files = request.Files ?? Array.Empty<AdminEnvirImportFileDto>();
        var topBlockReason = BuildImportRequestBlockReason(files);
        var duplicateFileNames = files
            .Select(file => (file.FileName ?? string.Empty).Trim())
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .GroupBy(name => name, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var previewFiles = new List<AdminEnvirImportFilePreviewDto>();

        foreach (var file in files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            previewFiles.Add(await BuildImportFilePreviewAsync(
                envirRoot,
                targetDirectory,
                file,
                request.OverwriteExisting,
                duplicateFileNames.Contains((file.FileName ?? string.Empty).Trim()),
                cancellationToken).ConfigureAwait(false));
        }

        var blockedCount = previewFiles.Count(file => !file.CanImport);
        var importableCount = previewFiles.Count(file => file.CanImport);
        var canImport = string.IsNullOrWhiteSpace(topBlockReason)
            && previewFiles.Count > 0
            && blockedCount == 0;
        var blockReason = topBlockReason;
        if (string.IsNullOrWhiteSpace(blockReason) && blockedCount > 0)
        {
            blockReason = "有 " + blockedCount + " 个文件不能导入，请处理后重新预览。";
        }

        return new AdminEnvirImportPreviewDto
        {
            PreviewedAtUtc = DateTimeOffset.UtcNow,
            TargetDirectory = targetDirectoryRelative,
            OverwriteExisting = request.OverwriteExisting,
            RequestedFileCount = files.Count,
            ImportableFileCount = importableCount,
            BlockedFileCount = blockedCount,
            NewFileCount = previewFiles.Count(file => file.CanImport && !file.Exists),
            OverwriteFileCount = previewFiles.Count(file => file.CanImport && file.Exists),
            TotalSizeBytes = previewFiles.Sum(file => file.SizeBytes),
            CanImport = canImport,
            BlockReason = blockReason,
            Impact = BuildImportImpact(targetDirectoryRelative, request.OverwriteExisting, previewFiles),
            Files = previewFiles
        };
    }

    public async ValueTask<AdminEnvirImportResultDto> ImportAsync(
        string actor,
        string? clientIp,
        AdminEnvirImportApplyRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            throw new ArgumentNullException(nameof(request));
        }

        var reason = NormalizeOperationReason(request.Reason);
        var preview = await PreviewImportAsync(new AdminEnvirImportPreviewRequestDto
        {
            TargetDirectory = request.TargetDirectory,
            OverwriteExisting = request.OverwriteExisting,
            Files = request.Files
        }, cancellationToken).ConfigureAwait(false);
        if (!preview.CanImport)
        {
            throw new InvalidOperationException(preview.BlockReason ?? "当前批量导入预览不能执行。");
        }

        var envirRoot = GetExistingEnvirRoot();
        _ = ResolveImportTargetDirectory(envirRoot, request.TargetDirectory);
        await VerifyImportPreviewStillCurrentAsync(envirRoot, preview, cancellationToken).ConfigureAwait(false);
        var manifestBackup = await CreateImportManifestBackupAsync(envirRoot, preview, reason, actor, cancellationToken).ConfigureAwait(false);
        var sanitizedRequest = new
        {
            preview.TargetDirectory,
            preview.OverwriteExisting,
            Reason = reason,
            FileCount = preview.Files.Count,
            FileNames = preview.Files.Select(static file => file.FileName).ToArray()
        };
        var snapshot = await snapshotService.CreateSnapshotAsync(
            actor,
            clientIp,
            "Envir",
            "ResourceImport",
            string.IsNullOrWhiteSpace(preview.TargetDirectory) ? "EnvirRoot" : preview.TargetDirectory,
            "ImportEnvirResources",
            new
            {
                Request = sanitizedRequest,
                Preview = preview,
                ManifestBackup = manifestBackup
            },
            cancellationToken).ConfigureAwait(false);
        var fileByName = request.Files.ToDictionary(file => (file.FileName ?? string.Empty).Trim(), StringComparer.OrdinalIgnoreCase);
        var results = new List<AdminEnvirImportFileResultDto>();

        foreach (var previewFile in preview.Files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var importFile = fileByName[previewFile.FileName];
            var fullPath = ResolveRelativePath(envirRoot, previewFile.TargetRelativePath);
            AdminBackupRecordDto? preImportBackup = null;
            if (File.Exists(fullPath))
            {
                preImportBackup = await backupService.BackupFileAsync(fullPath, "envir-resource-import-overwrite", cancellationToken).ConfigureAwait(false);
            }

            await File.WriteAllBytesAsync(fullPath, importFile.Content ?? Array.Empty<byte>(), cancellationToken).ConfigureAwait(false);
            var afterSha256 = await ComputeSha256Async(fullPath, cancellationToken).ConfigureAwait(false);
            results.Add(new AdminEnvirImportFileResultDto
            {
                FileName = previewFile.FileName,
                TargetRelativePath = previewFile.TargetRelativePath,
                Operation = previewFile.Exists ? "覆盖" : "新增",
                PreImportBackup = preImportBackup,
                BeforeSha256 = previewFile.CurrentSha256,
                AfterSha256 = afterSha256,
                SizeBytes = previewFile.SizeBytes,
                EncodingName = previewFile.EncodingName,
                ValidationStatus = previewFile.ValidationStatus
            });
        }

        var result = new AdminEnvirImportResultDto
        {
            ImportedAtUtc = DateTimeOffset.UtcNow,
            TargetDirectory = preview.TargetDirectory,
            OverwriteExisting = preview.OverwriteExisting,
            RequestedFileCount = preview.RequestedFileCount,
            ImportedFileCount = results.Count,
            NewFileCount = results.Count(file => string.Equals(file.Operation, "新增", StringComparison.OrdinalIgnoreCase)),
            OverwriteFileCount = results.Count(file => string.Equals(file.Operation, "覆盖", StringComparison.OrdinalIgnoreCase)),
            TotalSizeBytes = results.Sum(file => file.SizeBytes),
            BatchManifestBackup = manifestBackup,
            Reason = reason,
            Files = results
        };

        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = result.ImportedAtUtc,
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = "ImportEnvirResources",
            Target = string.IsNullOrWhiteSpace(result.TargetDirectory) ? "EnvirRoot" : result.TargetDirectory,
            Result = "Success",
            Detail = JsonSerializer.Serialize(new
            {
                Summary = "已批量导入 Envir 资源 " + result.ImportedFileCount + " 个。",
                Request = sanitizedRequest,
                Snapshot = snapshot,
                Result = new
                {
                    Summary = "已批量导入 Envir 资源 "
                        + result.ImportedFileCount
                        + " 个，新增="
                        + result.NewFileCount
                        + "，覆盖="
                        + result.OverwriteFileCount
                        + "，清单="
                        + manifestBackup.BackupPath,
                    Import = result
                }
            }, JsonOptions),
            BeforeSnapshot = JsonSerializer.Serialize(preview, JsonOptions),
            AfterSnapshot = JsonSerializer.Serialize(result, JsonOptions),
            Diff = "Imported=" + result.ImportedFileCount
                + "; New=" + result.NewFileCount
                + "; Overwrite=" + result.OverwriteFileCount
        }, cancellationToken).ConfigureAwait(false);

        return result;
    }

    private IReadOnlyList<AdminEnvirDirectoryDto> BuildDirectories(string envirRoot, IReadOnlyList<AdminEnvirFileDto> files)
    {
        var directoryPaths = new[] { envirRoot }
            .Concat(SafeEnumerateDirectories(envirRoot))
            .ToArray();
        return directoryPaths
            .Select(path =>
            {
                var relative = ToRelativePath(envirRoot, path);
                var subtreeFiles = files
                    .Where(file => IsFileInDirectorySubtree(relative, file.DirectoryPath))
                    .ToArray();
                var latestModifiedUtc = subtreeFiles
                    .Where(file => file.LastModifiedUtc.HasValue)
                    .Select(file => file.LastModifiedUtc!.Value)
                    .DefaultIfEmpty()
                    .Max();
                var hasModified = subtreeFiles.Any(file => file.LastModifiedUtc.HasValue);
                return new AdminEnvirDirectoryDto
                {
                    RelativePath = relative,
                    DisplayName = string.IsNullOrWhiteSpace(relative) ? "Envir 全目录" : Path.GetFileName(path),
                    Depth = string.IsNullOrWhiteSpace(relative) ? 0 : relative.Count(ch => ch == '/') + 1,
                    FileCount = subtreeFiles.Length,
                    TextFileCount = subtreeFiles.Count(file => IsTextExtension(file.Extension)),
                    CSharpScriptCount = subtreeFiles.Count(file => string.Equals(file.Extension, ".cs", StringComparison.OrdinalIgnoreCase)),
                    EditableCandidateCount = subtreeFiles.Count(file => file.IsEditableCandidate),
                    ReadOnlyFileCount = subtreeFiles.Count(file => !file.IsEditableCandidate),
                    LatestModifiedUtc = hasModified ? latestModifiedUtc : null,
                    ManagedScope = GetDirectoryScope(relative),
                    AccessMode = GetDirectoryAccessMode(relative)
                };
            })
            .OrderBy(directory => directory.RelativePath.Length == 0 ? 0 : 1)
            .ThenBy(directory => directory.RelativePath, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private AdminEnvirFileDto BuildFileDto(string envirRoot, string fullPath)
    {
        var relative = ToRelativePath(envirRoot, fullPath);
        var directory = Path.GetDirectoryName(relative)?.Replace('\\', '/') ?? string.Empty;
        if (string.Equals(directory, ".", StringComparison.Ordinal))
        {
            directory = string.Empty;
        }

        var info = new FileInfo(fullPath);
        var extension = Path.GetExtension(fullPath);
        var topDirectory = GetTopDirectory(relative);
        var isReadOnlyDirectory = IsReadOnlyDirectory(topDirectory);
        var isBinary = IsBinaryExtension(extension);
        var isText = IsTextExtension(extension) && !isBinary;
        var isManagedCSharpScript = string.Equals(extension, ".cs", StringComparison.OrdinalIgnoreCase)
            && string.Equals(topDirectory, "CSharpScripts", StringComparison.OrdinalIgnoreCase);
        var isEditableCandidate = isText
            && !isReadOnlyDirectory
            && ((string.Equals(extension, ".cs", StringComparison.OrdinalIgnoreCase) && isManagedCSharpScript)
                || string.Equals(extension, ".txt", StringComparison.OrdinalIgnoreCase)
                || string.Equals(extension, ".ini", StringComparison.OrdinalIgnoreCase)
                || string.Equals(extension, ".conf", StringComparison.OrdinalIgnoreCase)
                || string.Equals(extension, ".csv", StringComparison.OrdinalIgnoreCase)
                || string.Equals(extension, ".xml", StringComparison.OrdinalIgnoreCase));

        return new AdminEnvirFileDto
        {
            RelativePath = relative,
            DisplayName = Path.GetFileName(fullPath),
            DirectoryPath = directory,
            Extension = string.IsNullOrWhiteSpace(extension) ? "(none)" : extension,
            TypeLabel = GetTypeLabel(relative, extension),
            AssetKind = GetAssetKind(relative, extension),
            ManagedScope = GetFileScope(relative),
            AccessMode = GetFileAccessMode(relative, extension, isEditableCandidate),
            IsEditableCandidate = isEditableCandidate,
            RequiresBackupBeforeWrite = isEditableCandidate,
            SizeBytes = info.Exists ? info.Length : 0,
            LastModifiedUtc = info.Exists ? info.LastWriteTimeUtc : null,
            EncodingRisk = GetEncodingRisk(relative, extension, isEditableCandidate),
            Notes = GetFileNotes(relative, extension, isEditableCandidate)
        };
    }

    private AdminEnvirFileDto RequireEditableExistingResource(string envirRoot, string fullPath)
    {
        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException("Envir 资源文件不存在，请刷新资源列表。", fullPath);
        }

        var file = BuildFileDto(envirRoot, fullPath);
        if (!IsEditableTextConfiguration(file))
        {
            throw new InvalidOperationException(BuildEditBlockReason(file));
        }

        return file;
    }

    private static string RequireExpectedSha256(string expectedSha256)
    {
        var value = (expectedSha256 ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException("缺少当前版本摘要，请刷新资源后再操作。");
        }

        return value;
    }

    private static string NormalizeOperationReason(string reason)
    {
        var value = (reason ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException("请填写操作原因。");
        }

        return value.Length <= 200 ? value : value[..200];
    }

    private static string NormalizeNewFileName(string newFileName)
    {
        var value = (newFileName ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException("新文件名不能为空。");
        }

        if (Path.IsPathRooted(value)
            || value.Contains('/')
            || value.Contains('\\')
            || !string.Equals(Path.GetFileName(value), value, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("新文件名不能包含目录或路径符号。");
        }

        if (value is "." or "..")
        {
            throw new InvalidOperationException("新文件名不合法。");
        }

        if (value.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            throw new InvalidOperationException("新文件名包含系统不允许的字符。");
        }

        return value;
    }

    private static string ResolveImportTargetDirectory(string envirRoot, string targetDirectory)
    {
        var normalized = (targetDirectory ?? string.Empty)
            .Replace('/', Path.DirectorySeparatorChar)
            .Replace('\\', Path.DirectorySeparatorChar)
            .Trim();
        while (normalized.StartsWith(Path.DirectorySeparatorChar))
        {
            normalized = normalized[1..];
        }

        var fullPath = AdminPathGuard.RequirePathUnderRoot(envirRoot, Path.Combine(envirRoot, normalized));
        if (!Directory.Exists(fullPath))
        {
            throw new DirectoryNotFoundException("导入目标目录不存在，请刷新 Envir 目录树。");
        }

        var relative = ToRelativePath(envirRoot, fullPath);
        if (IsReadOnlyDirectory(GetDirectoryTopSegment(relative)))
        {
            throw new InvalidOperationException("当前目录属于只读运行数据或历史备份，不能批量导入。");
        }

        return fullPath;
    }

    private static string? BuildImportRequestBlockReason(IReadOnlyList<AdminEnvirImportFileDto> files)
    {
        if (files.Count == 0)
        {
            return "请选择要导入的文件。";
        }

        if (files.Count > ImportFileCountLimit)
        {
            return "单次最多导入 " + ImportFileCountLimit + " 个文件。";
        }

        var totalSizeBytes = files.Sum(file => (long)(file.Content?.Length ?? 0));
        if (totalSizeBytes > ImportTotalSizeLimitBytes)
        {
            return "单次导入总大小不能超过 " + FormatByteLimit(ImportTotalSizeLimitBytes) + "。";
        }

        return null;
    }

    private async ValueTask<AdminEnvirImportFilePreviewDto> BuildImportFilePreviewAsync(
        string envirRoot,
        string targetDirectory,
        AdminEnvirImportFileDto file,
        bool overwriteExisting,
        bool duplicateFileName,
        CancellationToken cancellationToken)
    {
        var originalFileName = (file.FileName ?? string.Empty).Trim();
        var content = file.Content ?? Array.Empty<byte>();
        string normalizedFileName;
        try
        {
            normalizedFileName = NormalizeNewFileName(originalFileName);
        }
        catch (InvalidOperationException ex)
        {
            return BuildBlockedImportFilePreview(originalFileName, string.Empty, content.Length, ex.Message);
        }

        var targetFullPath = AdminPathGuard.RequirePathUnderRoot(envirRoot, Path.Combine(targetDirectory, normalizedFileName));
        var targetFile = BuildFileDto(envirRoot, targetFullPath);
        var currentSha256 = File.Exists(targetFullPath)
            ? await ComputeSha256Async(targetFullPath, cancellationToken).ConfigureAwait(false)
            : null;
        var blockReason = BuildImportFileBlockReason(targetFile, content.Length, overwriteExisting, duplicateFileName, currentSha256 is not null);
        var decoded = IsTextExtension(targetFile.Extension) && !IsBinaryExtension(targetFile.Extension)
            ? DecodeText(content)
            : (Text: string.Empty, EncodingName: string.Empty);
        var importDocument = new AdminEnvirTextDocumentDto
        {
            RelativePath = targetFile.RelativePath,
            DisplayName = targetFile.DisplayName,
            Exists = currentSha256 is not null,
            Editable = true,
            EncodingName = decoded.EncodingName,
            Content = decoded.Text,
            Sha256 = ComputeSha256(content),
            AssetKind = targetFile.AssetKind,
            ManagedScope = targetFile.ManagedScope,
            AccessMode = targetFile.AccessMode,
            RequiresSyntaxValidation = IsManagedCSharpScript(targetFile)
        };
        var validation = string.IsNullOrWhiteSpace(blockReason)
            ? ValidateContent(importDocument, decoded.Text)
            : new ScriptValidationStats("尚未进入内容校验。", 0, Array.Empty<string>());
        if (string.IsNullOrWhiteSpace(blockReason) && validation.HasErrors)
        {
            blockReason = "C# 运行脚本语法校验未通过。";
        }

        return new AdminEnvirImportFilePreviewDto
        {
            FileName = normalizedFileName,
            TargetRelativePath = targetFile.RelativePath,
            Exists = currentSha256 is not null,
            CanImport = string.IsNullOrWhiteSpace(blockReason),
            BlockReason = blockReason,
            Extension = targetFile.Extension,
            TypeLabel = targetFile.TypeLabel,
            AssetKind = targetFile.AssetKind,
            SizeBytes = content.Length,
            EncodingName = decoded.EncodingName,
            LineCount = CountLines(decoded.Text),
            ContentSha256 = importDocument.Sha256,
            CurrentSha256 = currentSha256,
            RequiresSyntaxValidation = importDocument.RequiresSyntaxValidation,
            ValidationStatus = validation.Status,
            ValidationErrorCount = validation.ErrorCount,
            ValidationMessages = validation.Messages
        };
    }

    private static AdminEnvirImportFilePreviewDto BuildBlockedImportFilePreview(
        string fileName,
        string targetRelativePath,
        long sizeBytes,
        string blockReason)
    {
        return new AdminEnvirImportFilePreviewDto
        {
            FileName = string.IsNullOrWhiteSpace(fileName) ? "(未命名文件)" : fileName,
            TargetRelativePath = targetRelativePath,
            CanImport = false,
            BlockReason = blockReason,
            SizeBytes = sizeBytes
        };
    }

    private static string? BuildImportFileBlockReason(
        AdminEnvirFileDto targetFile,
        int sizeBytes,
        bool overwriteExisting,
        bool duplicateFileName,
        bool exists)
    {
        if (duplicateFileName)
        {
            return "同一批次内存在重复文件名。";
        }

        if (sizeBytes > ImportFileSizeLimitBytes)
        {
            return "单个文件不能超过 " + FormatByteLimit(ImportFileSizeLimitBytes) + "。";
        }

        if (!IsEditableTextConfiguration(targetFile))
        {
            return BuildEditBlockReason(targetFile);
        }

        if (exists && !overwriteExisting)
        {
            return "目标文件已存在，未勾选允许覆盖。";
        }

        return null;
    }

    private static string BuildImportImpact(
        string targetDirectory,
        bool overwriteExisting,
        IReadOnlyList<AdminEnvirImportFilePreviewDto> files)
    {
        var importableFiles = files.Where(file => file.CanImport).ToArray();
        return "将向 "
            + (string.IsNullOrWhiteSpace(targetDirectory) ? "Envir 根目录" : targetDirectory)
            + " 导入 "
            + importableFiles.Length
            + " 个可维护候选资源；新增 "
            + importableFiles.Count(file => !file.Exists)
            + " 个，覆盖 "
            + importableFiles.Count(file => file.Exists)
            + " 个；覆盖文件会逐个写前备份，批次导入前会生成导入清单备份。"
            + (overwriteExisting ? string.Empty : " 当前未允许覆盖已有文件。");
    }

    private static async ValueTask VerifyImportPreviewStillCurrentAsync(
        string envirRoot,
        AdminEnvirImportPreviewDto preview,
        CancellationToken cancellationToken)
    {
        foreach (var file in preview.Files)
        {
            var fullPath = ResolveRelativePath(envirRoot, file.TargetRelativePath);
            var exists = File.Exists(fullPath);
            if (!file.Exists && exists)
            {
                throw new InvalidOperationException(file.TargetRelativePath + " 已被其他操作创建，请重新生成导入预览。");
            }

            if (file.Exists)
            {
                if (!exists)
                {
                    throw new InvalidOperationException(file.TargetRelativePath + " 已被其他操作删除，请重新生成导入预览。");
                }

                var currentSha256 = await ComputeSha256Async(fullPath, cancellationToken).ConfigureAwait(false);
                if (!string.Equals(currentSha256, file.CurrentSha256, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException(file.TargetRelativePath + " 已被其他操作修改，请重新生成导入预览。");
                }
            }
        }
    }

    private async ValueTask<AdminBackupRecordDto> CreateImportManifestBackupAsync(
        string envirRoot,
        AdminEnvirImportPreviewDto preview,
        string reason,
        string actor,
        CancellationToken cancellationToken)
    {
        var timestamp = DateTimeOffset.UtcNow.ToString("yyyyMMddHHmmssfff", System.Globalization.CultureInfo.InvariantCulture);
        var batchDirectory = Path.Combine(options.BackupRoot, timestamp + "-" + Guid.NewGuid().ToString("N")[..8] + "-envir-resource-import-" + MakeSafeBackupSegment(reason));
        Directory.CreateDirectory(batchDirectory);
        var manifestPath = Path.Combine(batchDirectory, "import-manifest.json");
        var manifestBytes = JsonSerializer.SerializeToUtf8Bytes(new
        {
            CreatedAtUtc = DateTimeOffset.UtcNow,
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
            Reason = reason,
            EnvirRoot = envirRoot,
            Preview = preview
        }, JsonOptions);
        await File.WriteAllBytesAsync(manifestPath, manifestBytes, cancellationToken).ConfigureAwait(false);
        var info = new FileInfo(manifestPath);
        return new AdminBackupRecordDto
        {
            CreatedAtUtc = DateTimeOffset.UtcNow,
            SourcePath = envirRoot,
            BackupPath = manifestPath,
            Sha256 = await ComputeSha256Async(manifestPath, cancellationToken).ConfigureAwait(false),
            SizeBytes = info.Length
        };
    }

    private static string ComputeSha256(byte[] bytes)
    {
        return Convert.ToHexString(SHA256.HashData(bytes ?? Array.Empty<byte>())).ToLowerInvariant();
    }

    private static string FormatByteLimit(int bytes)
    {
        return bytes < 1024 * 1024
            ? (bytes / 1024d).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " KB"
            : (bytes / 1024d / 1024d).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " MB";
    }

    private static string MakeSafeBackupSegment(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var segment = new string((value ?? string.Empty)
            .Take(40)
            .Select(ch => invalid.Contains(ch) ? '-' : ch)
            .ToArray());
        return string.IsNullOrWhiteSpace(segment) ? "manual" : segment;
    }

    private static bool IsEditableTextConfiguration(AdminEnvirFileDto file)
    {
        return file.IsEditableCandidate
            && IsTextExtension(file.Extension)
            && !IsBinaryExtension(file.Extension)
            && (!string.Equals(file.Extension, ".cs", StringComparison.OrdinalIgnoreCase)
                || IsManagedCSharpScript(file));
    }

    private static string BuildEditBlockReason(AdminEnvirFileDto file)
    {
        if (string.Equals(file.Extension, ".cs", StringComparison.OrdinalIgnoreCase))
        {
            return "当前 C# 文件不在受管 CSharpScripts 运行脚本范围内，不能通过后台保存。";
        }

        if (!IsTextExtension(file.Extension) || IsBinaryExtension(file.Extension))
        {
            return "当前资源不是可编辑文本配置。";
        }

        if (!file.IsEditableCandidate)
        {
            return "当前资源属于只读运行数据、历史备份或未开放维护的资源范围。";
        }

        return "当前资源暂未开放保存。";
    }

    private static bool IsManagedCSharpScript(AdminEnvirFileDto file)
    {
        return file.IsEditableCandidate
            && string.Equals(file.Extension, ".cs", StringComparison.OrdinalIgnoreCase)
            && string.Equals(GetTopDirectory(file.RelativePath), "CSharpScripts", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsManagedCSharpScript(AdminEnvirTextDocumentDto document)
    {
        return document.RequiresSyntaxValidation
            || (string.Equals(Path.GetExtension(document.RelativePath), ".cs", StringComparison.OrdinalIgnoreCase)
                && string.Equals(GetTopDirectory(document.RelativePath), "CSharpScripts", StringComparison.OrdinalIgnoreCase));
    }

    private static string? GetSaveBlockReason(AdminEnvirTextDocumentDto document, string expectedSha256, DiffStats diff)
    {
        if (!document.Exists)
        {
            return "文件不存在，请刷新 Envir 资源列表。";
        }

        if (!document.Editable)
        {
            return document.BlockReason ?? "当前资源不能保存。";
        }

        if (string.IsNullOrWhiteSpace(expectedSha256))
        {
            return "缺少当前版本摘要，请重新读取文件后再预览。";
        }

        if (!string.Equals(expectedSha256, document.Sha256, StringComparison.OrdinalIgnoreCase))
        {
            return "文件已被其他操作修改，请重新读取后再保存。";
        }

        if (diff.ChangedLineCount == 0)
        {
            return "内容没有变化。";
        }

        return null;
    }

    private static ScriptValidationStats ValidateContent(AdminEnvirTextDocumentDto document, string content)
    {
        if (!IsManagedCSharpScript(document))
        {
            return new ScriptValidationStats("普通文本配置无需 C# 语法校验。", 0, Array.Empty<string>());
        }

        var syntaxTree = CSharpSyntaxTree.ParseText(content ?? string.Empty, ScriptParseOptions, path: document.RelativePath);
        var diagnostics = syntaxTree
            .GetDiagnostics()
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ToArray();
        var messages = diagnostics
            .Take(8)
            .Select(FormatDiagnostic)
            .ToArray();
        if (messages.Length == 0)
        {
            return new ScriptValidationStats("C# 语法校验通过。", 0, Array.Empty<string>());
        }

        return new ScriptValidationStats("C# 语法校验未通过。", diagnostics.Length, messages);
    }

    private static async ValueTask<AdminEnvirScriptDebugResultDto> BuildScriptDebugResultAsync(
        AdminEnvirTextDocumentDto document,
        string content,
        string expectedSha256,
        AdminBackupRecordDto backup,
        string reason,
        CancellationToken cancellationToken)
    {
        var source = content ?? string.Empty;
        var syntaxTree = CSharpSyntaxTree.ParseText(source, ScriptParseOptions, path: document.RelativePath, cancellationToken: cancellationToken);
        var diagnostics = syntaxTree
            .GetDiagnostics()
            .Where(diagnostic => diagnostic.Severity is DiagnosticSeverity.Error or DiagnosticSeverity.Warning)
            .ToArray();
        var syntaxErrorCount = diagnostics.Count(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
        var syntaxWarningCount = diagnostics.Count(diagnostic => diagnostic.Severity == DiagnosticSeverity.Warning);
        var root = await syntaxTree.GetRootAsync(cancellationToken).ConfigureAwait(false);
        var classes = root.DescendantNodes().OfType<ClassDeclarationSyntax>().ToArray();
        var methods = root.DescendantNodes().OfType<MethodDeclarationSyntax>().ToArray();
        var registerMethods = methods.Where(IsScriptRegisterMethod).ToArray();
        var scriptModuleAttributeCount = root
            .DescendantNodes()
            .OfType<AttributeSyntax>()
            .Count(IsScriptModuleAttribute);
        var moduleHints = BuildScriptModuleHints(classes);
        var entryPointHints = BuildScriptEntryPointHints(registerMethods);
        var registryOperationHints = BuildRegistryOperationHints(root);
        var analyzedUnsavedContent = !string.Equals(source, document.Content, StringComparison.Ordinal);
        var canPassRuntimeValidation = syntaxErrorCount == 0
            && registerMethods.Length > 0
            && moduleHints.Count > 0;
        var riskMessages = BuildScriptDebugRiskMessages(
            syntaxErrorCount,
            syntaxWarningCount,
            analyzedUnsavedContent,
            classes.Length,
            registerMethods.Length,
            moduleHints.Count,
            registryOperationHints.Count,
            root,
            source);
        var status = BuildScriptDebugStatus(syntaxErrorCount, canPassRuntimeValidation);

        return new AdminEnvirScriptDebugResultDto
        {
            DebuggedAtUtc = DateTimeOffset.UtcNow,
            RelativePath = document.RelativePath,
            DisplayName = document.DisplayName,
            ExpectedSha256 = expectedSha256,
            CurrentSha256 = document.Sha256,
            EncodingName = document.EncodingName,
            LineCount = CountLines(source),
            AnalyzedUnsavedContent = analyzedUnsavedContent,
            CanPassRuntimeValidation = canPassRuntimeValidation,
            Status = status,
            Summary = BuildScriptDebugSummary(status, classes.Length, registerMethods.Length, registryOperationHints.Count, canPassRuntimeValidation),
            SyntaxErrorCount = syntaxErrorCount,
            SyntaxWarningCount = syntaxWarningCount,
            ClassCount = classes.Length,
            MethodCount = methods.Length,
            RegisterMethodCount = registerMethods.Length,
            ScriptModuleAttributeCount = scriptModuleAttributeCount,
            SnapshotBackup = backup,
            Reason = reason,
            Diagnostics = diagnostics.Take(12).Select(FormatDiagnostic).ToArray(),
            ModuleHints = moduleHints,
            EntryPointHints = entryPointHints,
            RegistryOperationHints = registryOperationHints,
            RiskMessages = riskMessages
        };
    }

    private static bool IsScriptRegisterMethod(MethodDeclarationSyntax method)
    {
        return string.Equals(method.Identifier.ValueText, "Register", StringComparison.Ordinal)
            && method.ParameterList.Parameters.Any(parameter => parameter.Type?.ToString().Contains("ScriptRegistry", StringComparison.Ordinal) == true);
    }

    private static bool IsScriptModuleAttribute(AttributeSyntax attribute)
    {
        var name = attribute.Name.ToString();
        return name.EndsWith("ScriptModule", StringComparison.Ordinal)
            || name.EndsWith("ScriptModuleAttribute", StringComparison.Ordinal);
    }

    private static IReadOnlyList<string> BuildScriptModuleHints(IReadOnlyList<ClassDeclarationSyntax> classes)
    {
        return classes
            .Select(BuildScriptModuleHint)
            .Where(hint => !string.IsNullOrWhiteSpace(hint))
            .Cast<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(16)
            .ToArray();
    }

    private static string? BuildScriptModuleHint(ClassDeclarationSyntax declaration)
    {
        var implementsModule = declaration.BaseList?.Types.Any(type => type.Type.ToString().Contains("IScriptModule", StringComparison.Ordinal)) == true;
        var moduleAttribute = declaration.AttributeLists
            .SelectMany(list => list.Attributes)
            .FirstOrDefault(IsScriptModuleAttribute);
        if (!implementsModule && moduleAttribute is null)
        {
            return null;
        }

        var labels = new List<string> { declaration.Identifier.ValueText };
        if (implementsModule)
        {
            labels.Add("IScriptModule");
        }

        if (moduleAttribute?.ArgumentList?.Arguments.FirstOrDefault() is { } argument)
        {
            labels.Add("模块键=" + TrimForDisplay(argument.ToString(), 80));
        }
        else if (moduleAttribute is not null)
        {
            labels.Add("ScriptModule");
        }

        return string.Join(" / ", labels) + "，第 " + GetNodeLineNumber(declaration) + " 行";
    }

    private static IReadOnlyList<string> BuildScriptEntryPointHints(IReadOnlyList<MethodDeclarationSyntax> registerMethods)
    {
        return registerMethods
            .Select(method => method.Identifier.ValueText
                + "("
                + string.Join(", ", method.ParameterList.Parameters.Select(parameter => parameter.Type?.ToString() ?? "参数"))
                + ")，第 "
                + GetNodeLineNumber(method)
                + " 行")
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(16)
            .ToArray();
    }

    private static IReadOnlyList<string> BuildRegistryOperationHints(SyntaxNode root)
    {
        return root
            .DescendantNodes()
            .OfType<InvocationExpressionSyntax>()
            .Select(invocation => new
            {
                Expression = invocation.Expression.ToString(),
                Line = GetNodeLineNumber(invocation)
            })
            .Where(item => IsRegistryOperationExpression(item.Expression))
            .Select(item => TrimForDisplay(item.Expression, 120) + "，第 " + item.Line + " 行")
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(24)
            .ToArray();
    }

    private static bool IsRegistryOperationExpression(string expression)
    {
        return expression.Contains("registry", StringComparison.Ordinal)
            || expression.Contains(".Register", StringComparison.Ordinal)
            || expression.Contains("RegisterNpc", StringComparison.Ordinal)
            || expression.Contains("RegisterShop", StringComparison.Ordinal);
    }

    private static IReadOnlyList<string> BuildScriptDebugRiskMessages(
        int syntaxErrorCount,
        int syntaxWarningCount,
        bool analyzedUnsavedContent,
        int classCount,
        int registerMethodCount,
        int moduleHintCount,
        int registryOperationHintCount,
        SyntaxNode root,
        string content)
    {
        var risks = new List<string>
        {
            "本次在线调试是静态运行前验证，不执行脚本代码，也不会发布热更。"
        };
        if (syntaxErrorCount > 0)
        {
            risks.Add("存在 C# 语法错误，必须修复后才能进入保存或热更发布流程。");
        }

        if (syntaxWarningCount > 0)
        {
            risks.Add("存在语法警告或解析提示，建议人工核对后再保存。");
        }

        if (analyzedUnsavedContent)
        {
            risks.Add("本次分析的是编辑区未保存内容，当前运行文件仍保持原版本。");
        }

        if (classCount == 0)
        {
            risks.Add("未识别到脚本类，可能不是有效的 Envir C# 运行脚本。");
        }

        if (moduleHintCount == 0)
        {
            risks.Add("未识别到 IScriptModule 或 ScriptModule 标记，运行时可能无法装载该脚本。");
        }

        if (registerMethodCount == 0)
        {
            risks.Add("未识别到 Register(ScriptRegistry) 入口，运行时可能没有注册任何业务配置。");
        }

        if (registryOperationHintCount == 0)
        {
            risks.Add("未识别到注册调用线索，请确认该脚本是否确实需要注册运行时配置。");
        }

        if (root.DescendantNodes().OfType<GlobalStatementSyntax>().Any())
        {
            risks.Add("检测到顶级语句，受管运行脚本通常应通过 IScriptModule.Register 注册，需人工确认。");
        }

        if (ContainsAny(content, "System.IO", "File.", "Directory.", "Process", "Reflection", "Activator.CreateInstance", "Thread.Sleep", "Task.Run", "Environment.Exit"))
        {
            risks.Add("检测到文件、进程、反射、线程或环境退出等敏感调用线索；在线调试不会执行这些代码，热更前必须人工核对。");
        }

        return risks.ToArray();
    }

    private static string BuildScriptDebugStatus(int syntaxErrorCount, bool canPassRuntimeValidation)
    {
        if (syntaxErrorCount > 0)
        {
            return "未通过：存在语法错误";
        }

        return canPassRuntimeValidation
            ? "通过：可进入后续热更前验证"
            : "需核对：入口或模块线索不足";
    }

    private static string BuildScriptDebugSummary(
        string status,
        int classCount,
        int registerMethodCount,
        int registryOperationHintCount,
        bool canPassRuntimeValidation)
    {
        return status
            + "；识别到 "
            + classCount
            + " 个脚本类、"
            + registerMethodCount
            + " 个 Register 入口、"
            + registryOperationHintCount
            + " 个注册调用线索。"
            + (canPassRuntimeValidation ? "当前可作为后续热更发布前的候选结果。" : "请先处理提示后再进入保存或热更流程。");
    }

    private static bool ContainsAny(string value, params string[] fragments)
    {
        return fragments.Any(fragment => value.Contains(fragment, StringComparison.Ordinal));
    }

    private static int GetNodeLineNumber(SyntaxNode node)
    {
        return node.GetLocation().GetLineSpan().StartLinePosition.Line + 1;
    }

    private static string TrimForDisplay(string value, int maxLength)
    {
        var singleLine = (value ?? string.Empty)
            .Replace("\r", " ", StringComparison.Ordinal)
            .Replace("\n", " ", StringComparison.Ordinal)
            .Trim();
        return singleLine.Length <= maxLength ? singleLine : singleLine[..maxLength] + "...";
    }

    private static string FormatDiagnostic(Diagnostic diagnostic)
    {
        var lineSpan = diagnostic.Location.GetLineSpan();
        var position = lineSpan.StartLinePosition;
        return diagnostic.Id
            + " 第 " + (position.Line + 1)
            + " 行第 " + (position.Character + 1)
            + " 列：" + diagnostic.GetMessage();
    }

    private static string BuildSaveImpact(AdminEnvirTextDocumentDto document)
    {
        if (IsManagedCSharpScript(document))
        {
            return "会覆盖受管 C# 运行脚本，保存前会校验语法、自动备份当前文件并写入记录；保存后仍需走后续热更发布流程。";
        }

        if (string.IsNullOrWhiteSpace(document.AssetKind))
        {
            return "会覆盖当前 Envir 文本配置文件，保存前会自动备份并写入记录。";
        }

        return "会覆盖 " + document.AssetKind + "，保存前会自动备份当前文件并写入记录。";
    }

    private static bool TryParseMapEntry(string trimmedLine, int lineNumber, out AdminEnvirMapEntryDto map)
    {
        map = new AdminEnvirMapEntryDto();
        if (!trimmedLine.StartsWith("[", StringComparison.Ordinal) || !trimmedLine.Contains("]", StringComparison.Ordinal))
        {
            return false;
        }

        var closeIndex = trimmedLine.IndexOf(']');
        if (closeIndex <= 1)
        {
            return false;
        }

        var header = trimmedLine[1..closeIndex].Trim();
        var rawOptions = closeIndex + 1 < trimmedLine.Length ? trimmedLine[(closeIndex + 1)..].Trim() : string.Empty;
        if (string.IsNullOrWhiteSpace(header))
        {
            return false;
        }

        var splitIndex = IndexOfWhiteSpace(header);
        var mapCodeSegment = splitIndex < 0 ? header : header[..splitIndex].Trim();
        var displayName = splitIndex < 0 ? string.Empty : header[(splitIndex + 1)..].Trim();
        if (string.IsNullOrWhiteSpace(mapCodeSegment))
        {
            return false;
        }

        var mapCode = mapCodeSegment;
        var templateCode = string.Empty;
        var templateIndex = mapCodeSegment.IndexOf('|', StringComparison.Ordinal);
        if (templateIndex >= 0)
        {
            mapCode = mapCodeSegment[..templateIndex].Trim();
            templateCode = mapCodeSegment[(templateIndex + 1)..].Trim();
        }

        if (string.IsNullOrWhiteSpace(mapCode))
        {
            return false;
        }

        var optionTags = SplitMapOptions(rawOptions);
        var noReconnectTarget = ExtractOptionArgument(optionTags, "NORECONNECT");
        var extraOptionTags = optionTags
            .Where(option => !IsStructuredMapRuleOption(option))
            .ToArray();
        map = new AdminEnvirMapEntryDto
        {
            LineNumber = lineNumber,
            MapCode = mapCode,
            TemplateCode = templateCode,
            DisplayName = displayName,
            RawOptions = rawOptions,
            OptionTags = optionTags,
            ExtraOptionTags = extraOptionTags,
            StructuredRuleCount = optionTags.Count(IsStructuredMapRuleOption),
            ExtraRuleCount = extraOptionTags.Length,
            IsSafe = HasMapOption(optionTags, "SAFE"),
            IsFight = optionTags.Any(option => option.StartsWith("FIGHT", StringComparison.OrdinalIgnoreCase)),
            IsDay = HasMapOption(optionTags, "DAY"),
            NoReconnect = optionTags.Any(option => option.StartsWith("NORECONNECT", StringComparison.OrdinalIgnoreCase)),
            NoReconnectTarget = noReconnectTarget,
            NoRecall = HasMapOption(optionTags, "NORECALL"),
            NoRandomMove = HasMapOption(optionTags, "NORANDOMMOVE"),
            NoPositionMove = HasMapOption(optionTags, "NOPOSITIONMOVE"),
            Stall = HasMapOption(optionTags, "STALL"),
            RawLine = trimmedLine
        };
        return true;
    }

    private static bool TryParseMapTeleport(string trimmedLine, int lineNumber, out AdminEnvirMapTeleportDto teleport)
    {
        teleport = new AdminEnvirMapTeleportDto();
        var arrowIndex = trimmedLine.IndexOf("->", StringComparison.Ordinal);
        if (arrowIndex < 0)
        {
            return false;
        }

        var fromPart = trimmedLine[..arrowIndex].Trim();
        var toPart = trimmedLine[(arrowIndex + 2)..].Trim();
        if (!TryParseMapEndpoint(fromPart, out var fromMap, out var fromX, out var fromY)
            || !TryParseMapEndpoint(toPart, out var toMap, out var toX, out var toY))
        {
            return false;
        }

        teleport = new AdminEnvirMapTeleportDto
        {
            LineNumber = lineNumber,
            FromMapCode = fromMap,
            FromX = fromX,
            FromY = fromY,
            ToMapCode = toMap,
            ToX = toX,
            ToY = toY,
            RawLine = trimmedLine
        };
        return true;
    }

    private static bool TryParseMapEndpoint(string value, out string mapCode, out int x, out int y)
    {
        mapCode = string.Empty;
        x = 0;
        y = 0;
        var parts = value
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length < 2)
        {
            return false;
        }

        var coordinates = parts[^1].Split(',', StringSplitOptions.TrimEntries);
        if (coordinates.Length != 2
            || !int.TryParse(coordinates[0], out x)
            || !int.TryParse(coordinates[1], out y))
        {
            return false;
        }

        mapCode = string.Join(' ', parts.Take(parts.Length - 1)).Trim();
        return !string.IsNullOrWhiteSpace(mapCode);
    }

    private static bool TryParseStartPointLine(string trimmedLine, int lineNumber, out AdminEnvirStartPointEntryDto startPoint)
    {
        startPoint = new AdminEnvirStartPointEntryDto();
        var parts = trimmedLine
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length != 3
            || string.IsNullOrWhiteSpace(parts[0])
            || !int.TryParse(parts[1], out var x)
            || !int.TryParse(parts[2], out var y)
            || x < 0
            || y < 0)
        {
            return false;
        }

        startPoint = new AdminEnvirStartPointEntryDto
        {
            LineNumber = lineNumber,
            MapCode = parts[0],
            X = x,
            Y = y,
            RawLine = trimmedLine
        };
        return true;
    }

    private static bool TryParseMiniMapLine(string trimmedLine, int lineNumber, out AdminEnvirMiniMapEntryDto entry)
    {
        entry = new AdminEnvirMiniMapEntryDto();
        var parts = trimmedLine
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length != 2
            || string.IsNullOrWhiteSpace(parts[0])
            || !int.TryParse(parts[1], out var miniMapId)
            || miniMapId < 0)
        {
            return false;
        }

        entry = new AdminEnvirMiniMapEntryDto
        {
            LineNumber = lineNumber,
            MapCode = parts[0],
            MiniMapId = miniMapId,
            RawLine = trimmedLine
        };
        return true;
    }

    private static bool TryParseGuardLine(string trimmedLine, int lineNumber, out AdminEnvirGuardEntryDto guard)
    {
        guard = new AdminEnvirGuardEntryDto();
        if (!TryReadGuardMonsterName(trimmedLine, out var monsterName, out var rest))
        {
            return false;
        }

        var directionSeparatorIndex = rest.LastIndexOf(':');
        if (directionSeparatorIndex < 0)
        {
            return false;
        }

        var positionPart = rest[..directionSeparatorIndex].Trim();
        var directionPart = rest[(directionSeparatorIndex + 1)..].Trim();
        if (!int.TryParse(directionPart, out var direction) || direction < 0)
        {
            return false;
        }

        var parts = positionPart
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length < 2)
        {
            return false;
        }

        var mapCode = parts[0];
        var coordinateText = string.Join(" ", parts.Skip(1));
        var commaIndex = coordinateText.IndexOf(',', StringComparison.Ordinal);
        if (string.IsNullOrWhiteSpace(mapCode) || commaIndex < 0)
        {
            return false;
        }

        var xText = coordinateText[..commaIndex].Trim();
        var yText = coordinateText[(commaIndex + 1)..].Trim();
        if (!int.TryParse(xText, out var x)
            || !int.TryParse(yText, out var y)
            || x < 0
            || y < 0)
        {
            return false;
        }

        guard = new AdminEnvirGuardEntryDto
        {
            LineNumber = lineNumber,
            MonsterName = monsterName,
            MapCode = mapCode,
            X = x,
            Y = y,
            Direction = direction,
            RawLine = trimmedLine
        };
        return true;
    }

    private static bool TryReadGuardMonsterName(string trimmedLine, out string monsterName, out string rest)
    {
        monsterName = string.Empty;
        rest = string.Empty;
        if (string.IsNullOrWhiteSpace(trimmedLine))
        {
            return false;
        }

        if (trimmedLine[0] == '"')
        {
            var closingIndex = trimmedLine.IndexOf('"', 1);
            if (closingIndex <= 1)
            {
                return false;
            }

            monsterName = trimmedLine[1..closingIndex].Trim();
            rest = trimmedLine[(closingIndex + 1)..].Trim();
        }
        else
        {
            var nameEndIndex = IndexOfWhiteSpace(trimmedLine);
            if (nameEndIndex <= 0)
            {
                return false;
            }

            monsterName = trimmedLine[..nameEndIndex].Trim();
            rest = trimmedLine[nameEndIndex..].Trim();
        }

        return !string.IsNullOrWhiteSpace(monsterName) && !string.IsNullOrWhiteSpace(rest);
    }

    private static int IndexOfWhiteSpace(string value)
    {
        for (var i = 0; i < value.Length; i++)
        {
            if (char.IsWhiteSpace(value[i]))
            {
                return i;
            }
        }

        return -1;
    }

    private static IReadOnlyList<string> SplitMapOptions(string rawOptions)
    {
        if (string.IsNullOrWhiteSpace(rawOptions))
        {
            return Array.Empty<string>();
        }

        return rawOptions
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToArray();
    }

    private static bool HasMapOption(IReadOnlyList<string> options, string optionName)
    {
        return options.Any(option => string.Equals(option, optionName, StringComparison.OrdinalIgnoreCase));
    }

    private static string ExtractOptionArgument(IReadOnlyList<string> options, string optionName)
    {
        var prefix = optionName + "(";
        var item = options.FirstOrDefault(option => option.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            && option.EndsWith(')'));
        return item is null ? string.Empty : item[prefix.Length..^1];
    }

    private static bool IsStructuredMapRuleOption(string option)
    {
        if (string.IsNullOrWhiteSpace(option))
        {
            return false;
        }

        return string.Equals(option, "SAFE", StringComparison.OrdinalIgnoreCase)
            || string.Equals(option, "DAY", StringComparison.OrdinalIgnoreCase)
            || option.StartsWith("FIGHT", StringComparison.OrdinalIgnoreCase)
            || string.Equals(option, "NORECALL", StringComparison.OrdinalIgnoreCase)
            || string.Equals(option, "NORANDOMMOVE", StringComparison.OrdinalIgnoreCase)
            || string.Equals(option, "NOPOSITIONMOVE", StringComparison.OrdinalIgnoreCase)
            || string.Equals(option, "STALL", StringComparison.OrdinalIgnoreCase)
            || string.Equals(option, "NORECONNECT", StringComparison.OrdinalIgnoreCase)
            || (option.StartsWith("NORECONNECT(", StringComparison.OrdinalIgnoreCase)
                && option.EndsWith(')'));
    }

    private static IReadOnlyList<string> BuildMapConfigurationWarnings(
        string encodingName,
        int unparsedLineCount,
        int mapCount,
        int teleportCount,
        int extraRuleMapCount)
    {
        var warnings = new List<string>();
        if (!string.Equals(encodingName, "UTF-8", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(encodingName, "UTF-8 BOM", StringComparison.OrdinalIgnoreCase))
        {
            warnings.Add("MapInfo.txt 使用 " + encodingName + " 编码，结构化编辑接入前必须继续保持原编码，避免中文地图名乱码。");
        }

        if (unparsedLineCount > 0)
        {
            warnings.Add("检测到 " + unparsedLineCount + " 行暂未归类的非空内容，当前只读保留，后续编辑器接入前需逐类确认。");
        }

        if (mapCount == 0)
        {
            warnings.Add("未解析到地图定义，请检查 MapInfo.txt 格式。");
        }

        if (teleportCount == 0)
        {
            warnings.Add("未解析到地图跳转点，可能当前配置未声明跳转行。");
        }

        if (extraRuleMapCount > 0)
        {
            warnings.Add("检测到 " + extraRuleMapCount + " 张地图包含专用字段未覆盖的特殊规则，编辑时会继续保留在额外规则选项中。");
        }

        return warnings;
    }

    private static IReadOnlyList<string> BuildStartPointConfigurationWarnings(
        string encodingName,
        int unparsedLineCount,
        int startPointCount)
    {
        var warnings = new List<string>();
        if (!string.Equals(encodingName, "UTF-8", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(encodingName, "UTF-8 BOM", StringComparison.OrdinalIgnoreCase))
        {
            warnings.Add("StartPoint.txt 使用 " + encodingName + " 编码，结构化编辑保存时必须继续保持原编码，避免中文注释乱码。");
        }

        if (unparsedLineCount > 0)
        {
            warnings.Add("检测到 " + unparsedLineCount + " 行暂未归类的非空内容，当前只读保留，后续编辑器接入前需逐行确认。");
        }

        if (startPointCount == 0)
        {
            warnings.Add("未解析到出生点，请检查 StartPoint.txt 是否仍使用“地图编号 X Y”格式。");
        }

        return warnings;
    }

    private static IReadOnlyList<string> BuildMiniMapConfigurationWarnings(
        string encodingName,
        int unparsedLineCount,
        int entryCount)
    {
        var warnings = new List<string>();
        if (!string.Equals(encodingName, "UTF-8", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(encodingName, "UTF-8 BOM", StringComparison.OrdinalIgnoreCase))
        {
            warnings.Add("MiniMap.txt 使用 " + encodingName + " 编码，结构化编辑保存时必须继续保持原编码。");
        }

        if (unparsedLineCount > 0)
        {
            warnings.Add("检测到 " + unparsedLineCount + " 行暂未归类的非空内容，当前只读保留，后续编辑器接入前需逐行确认。");
        }

        if (entryCount == 0)
        {
            warnings.Add("未解析到小地图绑定，请检查 MiniMap.txt 是否仍使用“地图编号 小地图编号”格式。");
        }

        return warnings;
    }

    private static IReadOnlyList<string> BuildGuardConfigurationWarnings(
        string encodingName,
        int unparsedLineCount,
        int guardCount)
    {
        var warnings = new List<string>();
        if (!string.Equals(encodingName, "UTF-8", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(encodingName, "UTF-8 BOM", StringComparison.OrdinalIgnoreCase))
        {
            warnings.Add("GuardList.txt 使用 " + encodingName + " 编码，结构化编辑保存时必须继续保持原编码，避免中文守卫名称或注释乱码。");
        }

        if (unparsedLineCount > 0)
        {
            warnings.Add("检测到 " + unparsedLineCount + " 行暂未归类的非空内容，当前只读保留，后续编辑器接入前需逐行确认。");
        }

        if (guardCount == 0)
        {
            warnings.Add("未解析到守卫配置，请检查 GuardList.txt 是否仍使用“守卫名 地图 X,Y : 方向”格式。");
        }

        return warnings;
    }

    private static IReadOnlyList<string> BuildNoClearMonsterConfigurationWarnings(
        string encodingName,
        int duplicateNameCount,
        int entryCount)
    {
        var warnings = new List<string>();
        if (!string.Equals(encodingName, "UTF-8", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(encodingName, "UTF-8 BOM", StringComparison.OrdinalIgnoreCase))
        {
            warnings.Add("NoClearMonList.txt 使用 " + encodingName + " 编码，结构化编辑保存时必须继续保持原编码，避免中文怪物名称乱码。");
        }

        if (duplicateNameCount > 0)
        {
            warnings.Add("检测到 " + duplicateNameCount + " 个重复怪物名，运行端按名单匹配时重复项不会增加额外效果。");
        }

        if (entryCount == 0)
        {
            warnings.Add("未解析到免清怪名单项，请检查 NoClearMonList.txt 是否仍使用每行一个怪物名称的格式。");
        }

        return warnings;
    }

    private static IReadOnlyList<string> BuildHintItemListConfigurationWarnings(
        string encodingName,
        int duplicateNameCount,
        int entryCount)
    {
        var warnings = new List<string>();
        if (!string.Equals(encodingName, "UTF-8", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(encodingName, "UTF-8 BOM", StringComparison.OrdinalIgnoreCase))
        {
            warnings.Add("HintItemList.txt 使用 " + encodingName + " 编码，结构化编辑保存时必须继续保持原编码，避免物品提示名单乱码。");
        }

        if (duplicateNameCount > 0)
        {
            warnings.Add("HintItemList.txt 检测到 " + duplicateNameCount + " 个重复提示项，重复项不会增加额外提示效果。");
        }

        if (entryCount == 0)
        {
            warnings.Add("未解析到物品提示项，请检查 HintItemList.txt 是否仍使用每行一个物品名的格式。");
        }

        return warnings;
    }

    private static IReadOnlyList<string> BuildMapEventConfigurationWarnings(
        string encodingName,
        int duplicateTextCount,
        int entryCount)
    {
        var warnings = new List<string>();
        if (!string.Equals(encodingName, "UTF-8", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(encodingName, "UTF-8 BOM", StringComparison.OrdinalIgnoreCase))
        {
            warnings.Add("MapEvent.txt 使用 " + encodingName + " 编码，结构化编辑保存时必须继续保持原编码，避免地图事件文本乱码。");
        }

        if (duplicateTextCount > 0)
        {
            warnings.Add("MapEvent.txt 检测到 " + duplicateTextCount + " 处重复事件文本，重复项不会增加额外效果。");
        }

        if (entryCount == 0)
        {
            warnings.Add("未解析到地图事件文本，请检查 MapEvent.txt 是否仍使用每行一个事件文本的格式。");
        }

        return warnings;
    }

    private static IReadOnlyList<string> BuildGuildRankNameFilterConfigurationWarnings(
        string encodingName,
        int duplicateNameCount,
        int entryCount)
    {
        var warnings = new List<string>();
        if (!string.Equals(encodingName, "UTF-8", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(encodingName, "UTF-8 BOM", StringComparison.OrdinalIgnoreCase))
        {
            warnings.Add("GuildRankNameFilter.txt 使用 " + encodingName + " 编码，结构化编辑保存时必须继续保持原编码，避免中文或符号过滤项乱码。");
        }

        if (duplicateNameCount > 0)
        {
            warnings.Add("GuildRankNameFilter.txt 检测到 " + duplicateNameCount + " 个重复过滤项，重复项不会增加额外过滤效果。");
        }

        if (entryCount == 0)
        {
            warnings.Add("未解析到行会职位名过滤项，请检查 GuildRankNameFilter.txt 是否仍使用每行一个过滤词的格式。");
        }

        return warnings;
    }

    private async ValueTask<MonsterAttackTriggerSourceParseResult> ParseMonsterAttackTriggerSourceFileAsync(
        string envirRoot,
        CancellationToken cancellationToken)
    {
        const string relativePath = "MonAttackTrigger.txt";
        var fullPath = ResolveRelativePath(envirRoot, relativePath);
        if (!File.Exists(fullPath))
        {
            return new MonsterAttackTriggerSourceParseResult(
                new AdminEnvirMonsterAbilitySourceFileDto
                {
                    RelativePath = relativePath,
                    Exists = false
                },
                Array.Empty<AdminEnvirMonsterAttackTriggerEntryDto>());
        }

        var bytes = await File.ReadAllBytesAsync(fullPath, cancellationToken).ConfigureAwait(false);
        var document = DecodeText(bytes);
        var sha256 = await ComputeSha256Async(fullPath, cancellationToken).ConfigureAwait(false);
        var lines = SplitNormalizedLines(document.Text);
        var entries = new List<AdminEnvirMonsterAttackTriggerEntryDto>();
        var commentLineCount = 0;

        for (var i = 0; i < lines.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var trimmed = lines[i].Trim();
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                continue;
            }

            if (IsConfigurationCommentLine(trimmed) || trimmed.StartsWith("#", StringComparison.Ordinal))
            {
                commentLineCount++;
                continue;
            }

            entries.Add(new AdminEnvirMonsterAttackTriggerEntryDto
            {
                LineNumber = i + 1,
                MonsterName = trimmed,
                RawLine = trimmed
            });
        }

        return new MonsterAttackTriggerSourceParseResult(
            new AdminEnvirMonsterAbilitySourceFileDto
            {
                RelativePath = relativePath,
                Exists = true,
                EncodingName = document.EncodingName,
                Sha256 = sha256,
                TotalLineCount = lines.Length,
                ParsedCount = entries.Count,
                CommentLineCount = commentLineCount
            },
            entries);
    }

    private async ValueTask<MonsterSpecialAbilitySourceParseResult> ParseMonsterSpecialAbilitySourceFileAsync(
        string envirRoot,
        CancellationToken cancellationToken)
    {
        const string relativePath = "MonSpAbilList.txt";
        var fullPath = ResolveRelativePath(envirRoot, relativePath);
        if (!File.Exists(fullPath))
        {
            return new MonsterSpecialAbilitySourceParseResult(
                new AdminEnvirMonsterAbilitySourceFileDto
                {
                    RelativePath = relativePath,
                    Exists = false
                },
                Array.Empty<AdminEnvirMonsterSpecialAbilityEntryDto>());
        }

        var bytes = await File.ReadAllBytesAsync(fullPath, cancellationToken).ConfigureAwait(false);
        var document = DecodeText(bytes);
        var sha256 = await ComputeSha256Async(fullPath, cancellationToken).ConfigureAwait(false);
        var lines = SplitNormalizedLines(document.Text);
        var entries = new List<AdminEnvirMonsterSpecialAbilityEntryDto>();
        var commentLineCount = 0;
        var unparsedLineCount = 0;

        for (var i = 0; i < lines.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var trimmed = lines[i].Trim();
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                continue;
            }

            if (IsConfigurationCommentLine(trimmed) || trimmed.StartsWith("#", StringComparison.Ordinal))
            {
                commentLineCount++;
                continue;
            }

            if (TryParseMonsterSpecialAbilityLine(trimmed, i + 1, out var entry))
            {
                entries.Add(entry);
                continue;
            }

            unparsedLineCount++;
        }

        return new MonsterSpecialAbilitySourceParseResult(
            new AdminEnvirMonsterAbilitySourceFileDto
            {
                RelativePath = relativePath,
                Exists = true,
                EncodingName = document.EncodingName,
                Sha256 = sha256,
                TotalLineCount = lines.Length,
                ParsedCount = entries.Count,
                CommentLineCount = commentLineCount,
                UnparsedLineCount = unparsedLineCount
            },
            entries);
    }

    private static bool TryParseMonsterSpecialAbilityLine(
        string trimmedLine,
        int lineNumber,
        out AdminEnvirMonsterSpecialAbilityEntryDto entry)
    {
        entry = new AdminEnvirMonsterSpecialAbilityEntryDto();
        var parts = trimmedLine
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length < 11
            || string.IsNullOrWhiteSpace(parts[0])
            || !TryParseRangedInt(parts[1], 0, 100, out var ignoreDefenseRate)
            || !TryParseRangedInt(parts[2], 0, 255, out var extraDamage)
            || !TryParseRangedInt(parts[3], 0, 100, out var damageReflectRate)
            || !TryParseRangedInt(parts[4], 0, 100, out var physicalDamageReduceRate)
            || !TryParseRangedInt(parts[5], 0, 100, out var magicDamageReduceRate)
            || !TryParseRangedInt(parts[6], 0, 1, out var paralysis)
            || !TryParseRangedInt(parts[7], 0, 1, out var antiParalysis)
            || !TryParseRangedInt(parts[8], 0, 1, out var antiAllPoison)
            || !TryParseRangedInt(parts[9], 0, 1, out var breakRevival)
            || !TryParseRangedInt(parts[10], 0, 1, out var breakMagicShield))
        {
            return false;
        }

        entry = new AdminEnvirMonsterSpecialAbilityEntryDto
        {
            LineNumber = lineNumber,
            MonsterName = parts[0],
            IgnoreDefenseRate = ignoreDefenseRate,
            ExtraDamage = extraDamage,
            DamageReflectRate = damageReflectRate,
            PhysicalDamageReduceRate = physicalDamageReduceRate,
            MagicDamageReduceRate = magicDamageReduceRate,
            Paralysis = paralysis,
            AntiParalysis = antiParalysis,
            AntiAllPoison = antiAllPoison,
            BreakRevival = breakRevival,
            BreakMagicShield = breakMagicShield,
            ExtraValues = parts.Skip(11).ToArray(),
            RawLine = trimmedLine
        };
        return true;
    }

    private static bool TryParseRangedInt(string value, int minValue, int maxValue, out int result)
    {
        return int.TryParse(value, out result) && result >= minValue && result <= maxValue;
    }

    private static IReadOnlyList<string> BuildMonsterAbilityConfigurationWarnings(
        IReadOnlyList<AdminEnvirMonsterAbilitySourceFileDto> sourceFiles,
        int attackTriggerCount,
        int specialAbilityCount,
        int duplicateAttackTriggerNameCount)
    {
        var warnings = new List<string>();
        foreach (var source in sourceFiles.Where(source => source.Exists))
        {
            if (!string.Equals(source.EncodingName, "UTF-8", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(source.EncodingName, "UTF-8 BOM", StringComparison.OrdinalIgnoreCase))
            {
                warnings.Add(source.RelativePath + " 使用 " + source.EncodingName + " 编码，结构化编辑保存时必须继续保持原编码，避免中文怪物名称或注释乱码。");
            }

            if (source.UnparsedLineCount > 0)
            {
                warnings.Add(source.RelativePath + " 检测到 " + source.UnparsedLineCount + " 行暂未归类的非空内容，当前只读保留，后续编辑器接入前需逐行确认。");
            }
        }

        if (!sourceFiles.Any(source => source.Exists))
        {
            warnings.Add("未发现 MonAttackTrigger.txt 或 MonSpAbilList.txt，无法生成怪物玩法文本列表。");
        }

        if (duplicateAttackTriggerNameCount > 0)
        {
            warnings.Add("MonAttackTrigger.txt 检测到 " + duplicateAttackTriggerNameCount + " 个重复怪物名，重复项不会增加额外触发效果。");
        }

        if (sourceFiles.Any(source => string.Equals(source.RelativePath, "MonAttackTrigger.txt", StringComparison.OrdinalIgnoreCase) && source.Exists)
            && attackTriggerCount == 0)
        {
            warnings.Add("MonAttackTrigger.txt 当前未发现可被攻击触发怪物名单项，只有说明行或空内容时不会产生运行效果。");
        }

        if (sourceFiles.Any(source => string.Equals(source.RelativePath, "MonSpAbilList.txt", StringComparison.OrdinalIgnoreCase) && source.Exists)
            && specialAbilityCount == 0)
        {
            warnings.Add("MonSpAbilList.txt 当前未发现怪物特殊能力数据行，只有说明行或空内容时不会产生运行效果。");
        }

        return warnings;
    }

    private async ValueTask<NpcSourceParseResult> ParseNpcSourceFileAsync(
        string envirRoot,
        string relativePath,
        string sourceKind,
        NpcLineParser parser,
        CancellationToken cancellationToken)
    {
        var fullPath = ResolveRelativePath(envirRoot, relativePath);
        if (!File.Exists(fullPath))
        {
            return new NpcSourceParseResult(
                new AdminEnvirNpcSourceFileDto
                {
                    RelativePath = relativePath,
                    Exists = false
                },
                Array.Empty<AdminEnvirNpcEntryDto>());
        }

        var bytes = await File.ReadAllBytesAsync(fullPath, cancellationToken).ConfigureAwait(false);
        var document = DecodeText(bytes);
        var sha256 = await ComputeSha256Async(fullPath, cancellationToken).ConfigureAwait(false);
        var lines = SplitNormalizedLines(document.Text);
        var npcs = new List<AdminEnvirNpcEntryDto>();
        var unparsedLineCount = 0;
        var commentLineCount = 0;

        for (var i = 0; i < lines.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var trimmed = lines[i].Trim();
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                continue;
            }

            if (trimmed.StartsWith(";", StringComparison.Ordinal))
            {
                commentLineCount++;
                continue;
            }

            if (parser(trimmed, relativePath, sourceKind, i + 1, out var npc))
            {
                npcs.Add(npc);
                continue;
            }

            unparsedLineCount++;
        }

        return new NpcSourceParseResult(
            new AdminEnvirNpcSourceFileDto
            {
                RelativePath = relativePath,
                Exists = true,
                EncodingName = document.EncodingName,
                Sha256 = sha256,
                ParsedCount = npcs.Count,
                UnparsedLineCount = unparsedLineCount,
                CommentLineCount = commentLineCount
            },
            npcs);
    }

    private static bool ParseFixedNpcLine(
        string trimmedLine,
        string sourceFile,
        string sourceKind,
        int lineNumber,
        out AdminEnvirNpcEntryDto npc)
    {
        npc = new AdminEnvirNpcEntryDto();
        var parts = SplitNpcLine(trimmedLine);
        if (parts.Length < 7
            || !int.TryParse(parts[3], out var x)
            || !int.TryParse(parts[4], out var y))
        {
            return false;
        }

        npc = new AdminEnvirNpcEntryDto
        {
            SourceKind = sourceKind,
            SourceFile = sourceFile,
            LineNumber = lineNumber,
            NpcName = parts[0],
            Direction = parts[1],
            MapCode = parts[2],
            X = x,
            Y = y,
            Range = parts[5],
            Image = parts[6],
            FieldModelKind = "固定 NPC 7 列模型",
            StructuredFieldCount = 7,
            ExtraFieldCount = Math.Max(0, parts.Length - 7),
            ExtraValues = parts.Skip(7).ToArray(),
            RawLine = trimmedLine
        };
        return true;
    }

    private static bool ParseMerchantNpcLine(
        string trimmedLine,
        string sourceFile,
        string sourceKind,
        int lineNumber,
        out AdminEnvirNpcEntryDto npc)
    {
        npc = new AdminEnvirNpcEntryDto();
        var parts = SplitNpcLine(trimmedLine);
        if (parts.Length < 7
            || !int.TryParse(parts[2], out var x)
            || !int.TryParse(parts[3], out var y))
        {
            return false;
        }

        var (groupName, npcName) = SplitNpcName(parts[0]);
        npc = new AdminEnvirNpcEntryDto
        {
            SourceKind = sourceKind,
            SourceFile = sourceFile,
            LineNumber = lineNumber,
            GroupName = groupName,
            NpcName = npcName,
            MapCode = parts[1],
            X = x,
            Y = y,
            ScriptName = parts[4],
            Direction = parts.Length > 5 ? parts[5] : string.Empty,
            Image = parts.Length > 6 ? parts[6] : string.Empty,
            Range = parts.Length > 7 ? parts[7] : string.Empty,
            FieldModelKind = "商人 NPC 7/8+ 列模型",
            StructuredFieldCount = parts.Length > 7 ? 8 : 7,
            ExtraFieldCount = Math.Max(0, parts.Length - 8),
            ExtraValues = parts.Skip(8).ToArray(),
            RawLine = trimmedLine
        };
        return true;
    }

    private static string[] SplitNpcLine(string value)
    {
        return value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    private static (string GroupName, string NpcName) SplitNpcName(string value)
    {
        var normalized = (value ?? string.Empty).Trim();
        var index = normalized.LastIndexOf("/", StringComparison.Ordinal);
        if (index <= 0 || index >= normalized.Length - 1)
        {
            return (string.Empty, normalized);
        }

        return (normalized[..index], normalized[(index + 1)..]);
    }

    private async ValueTask<NpcScriptIndex> BuildNpcScriptIndexAsync(string envirRoot, CancellationToken cancellationToken)
    {
        var scriptRoot = Path.Combine(envirRoot, "CSharpScripts");
        if (!Directory.Exists(scriptRoot))
        {
            return new NpcScriptIndex(
                new Dictionary<string, NpcScriptLinkMatch>(StringComparer.OrdinalIgnoreCase),
                new Dictionary<string, NpcScriptLinkMatch>(StringComparer.OrdinalIgnoreCase));
        }

        var registrations = new Dictionary<string, NpcScriptLinkMatch>(StringComparer.OrdinalIgnoreCase);
        var references = new Dictionary<string, NpcScriptLinkMatch>(StringComparer.OrdinalIgnoreCase);

        foreach (var fullPath in SafeEnumerateFiles(scriptRoot)
            .Where(path => string.Equals(Path.GetExtension(path), ".cs", StringComparison.OrdinalIgnoreCase)))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var relativePath = ToRelativePath(envirRoot, fullPath);
            string source;
            try
            {
                var bytes = await File.ReadAllBytesAsync(fullPath, cancellationToken).ConfigureAwait(false);
                source = DecodeText(bytes).Text;
            }
            catch (IOException)
            {
                continue;
            }
            catch (UnauthorizedAccessException)
            {
                continue;
            }

            var syntaxTree = CSharpSyntaxTree.ParseText(source, ScriptParseOptions, path: relativePath, cancellationToken: cancellationToken);
            var root = await syntaxTree.GetRootAsync(cancellationToken).ConfigureAwait(false);
            var fileScope = BuildFileStringScope(root);

            foreach (var literal in root.DescendantNodes().OfType<LiteralExpressionSyntax>())
            {
                if (literal.IsKind(SyntaxKind.StringLiteralExpression)
                    && literal.Token.ValueText is { Length: > 0 } literalValue)
                {
                    AddNpcScriptLinkMatch(references, literalValue, relativePath, GetLineNumber(syntaxTree, literal), "字符串线索");
                }
            }

            foreach (var invocation in root.DescendantNodes().OfType<InvocationExpressionSyntax>())
            {
                cancellationToken.ThrowIfCancellationRequested();
                var scope = BuildStringScope(root, invocation, fileScope);
                AddNpcScriptInvocationMatches(registrations, invocation, syntaxTree, relativePath, scope, "注册调用");
            }

            foreach (var creation in root.DescendantNodes().OfType<ObjectCreationExpressionSyntax>())
            {
                var scope = BuildStringScope(root, creation, fileScope);
                AddNpcShopDefinitionMatches(registrations, creation, syntaxTree, relativePath, scope, "商店定义");
            }

            AddNpcScriptMethodArgumentMatches(registrations, root, syntaxTree, relativePath, fileScope, cancellationToken);
        }

        return new NpcScriptIndex(registrations, references);
    }

    private static AdminEnvirNpcEntryDto BuildNpcScriptLink(AdminEnvirNpcEntryDto npc, NpcScriptIndex scriptIndex)
    {
        var lookupKey = BuildNpcScriptLookupKey(npc);
        if (string.IsNullOrWhiteSpace(lookupKey))
        {
            return npc with
            {
                ScriptLinkStatus = "无核验目标"
            };
        }

        if (scriptIndex.Registrations.TryGetValue(NormalizeNpcScriptKey(lookupKey), out var registered))
        {
            return npc with
            {
                ScriptLookupKey = lookupKey,
                ScriptLinkStatus = "已命中",
                ScriptLinkSourceFile = registered.SourceFile,
                ScriptLinkLineNumber = registered.LineNumber,
                ScriptLinkEvidence = registered.Evidence
            };
        }

        if (scriptIndex.References.TryGetValue(NormalizeNpcScriptKey(lookupKey), out var referenced))
        {
            return npc with
            {
                ScriptLookupKey = lookupKey,
                ScriptLinkStatus = "需核对",
                ScriptLinkSourceFile = referenced.SourceFile,
                ScriptLinkLineNumber = referenced.LineNumber,
                ScriptLinkEvidence = referenced.Evidence
            };
        }

        return npc with
        {
            ScriptLookupKey = lookupKey,
            ScriptLinkStatus = "缺失"
        };
    }

    private static string BuildNpcScriptLookupKey(AdminEnvirNpcEntryDto npc)
    {
        if (string.IsNullOrWhiteSpace(npc.MapCode))
        {
            return string.Empty;
        }

        if (string.Equals(npc.SourceKind, "固定 NPC", StringComparison.OrdinalIgnoreCase))
        {
            return string.IsNullOrWhiteSpace(npc.NpcName)
                ? string.Empty
                : "Npc_def/" + npc.NpcName.Trim() + "-" + npc.MapCode.Trim();
        }

        if (string.Equals(npc.SourceKind, "商人 NPC", StringComparison.OrdinalIgnoreCase))
        {
            var scriptPath = BuildMerchantNpcScriptPath(npc);
            return string.IsNullOrWhiteSpace(scriptPath)
                ? string.Empty
                : "Market_Def/" + scriptPath + "-" + npc.MapCode.Trim();
        }

        return string.Empty;
    }

    private static string BuildMerchantNpcScriptPath(AdminEnvirNpcEntryDto npc)
    {
        var groupName = (npc.GroupName ?? string.Empty).Trim().Trim('/', '\\');
        var npcName = (npc.NpcName ?? string.Empty).Trim().Trim('/', '\\');
        if (string.IsNullOrWhiteSpace(groupName))
        {
            return npcName;
        }

        return string.IsNullOrWhiteSpace(npcName) ? groupName : groupName + "/" + npcName;
    }

    private static Dictionary<string, string> BuildFileStringScope(SyntaxNode root)
    {
        var scope = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var field in root.DescendantNodes().OfType<FieldDeclarationSyntax>())
        {
            if (!field.Modifiers.Any(SyntaxKind.ConstKeyword)
                && !field.Modifiers.Any(SyntaxKind.StaticKeyword))
            {
                continue;
            }

            foreach (var variable in field.Declaration.Variables)
            {
                if (variable.Initializer is not null
                    && TryEvaluateStringExpression(variable.Initializer.Value, scope, out var value))
                {
                    scope[variable.Identifier.ValueText] = value;
                }
            }
        }

        return scope;
    }

    private static Dictionary<string, string> BuildStringScope(
        SyntaxNode root,
        SyntaxNode current,
        IReadOnlyDictionary<string, string> seed)
    {
        var scope = new Dictionary<string, string>(seed, StringComparer.Ordinal);
        var container = current.AncestorsAndSelf()
            .FirstOrDefault(node => node is BaseMethodDeclarationSyntax
                or LocalFunctionStatementSyntax
                or AccessorDeclarationSyntax)
            ?? root;

        foreach (var declaration in container.DescendantNodes().OfType<LocalDeclarationStatementSyntax>()
            .Where(declaration => declaration.SpanStart < current.SpanStart)
            .OrderBy(declaration => declaration.SpanStart))
        {
            foreach (var variable in declaration.Declaration.Variables)
            {
                if (variable.Initializer is not null
                    && TryEvaluateStringExpression(variable.Initializer.Value, scope, out var value))
                {
                    scope[variable.Identifier.ValueText] = value;
                }
            }
        }

        return scope;
    }

    private static void AddNpcScriptMethodArgumentMatches(
        IDictionary<string, NpcScriptLinkMatch> registrations,
        SyntaxNode root,
        SyntaxTree syntaxTree,
        string relativePath,
        IReadOnlyDictionary<string, string> fileScope,
        CancellationToken cancellationToken)
    {
        var methods = root.DescendantNodes()
            .OfType<MethodDeclarationSyntax>()
            .GroupBy(method => method.Identifier.ValueText, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.ToArray(), StringComparer.Ordinal);

        foreach (var invocation in root.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            cancellationToken.ThrowIfCancellationRequested();
            var name = GetInvocationName(invocation);
            if (string.IsNullOrWhiteSpace(name)
                || !methods.TryGetValue(name, out var candidates)
                || candidates.Length == 0)
            {
                continue;
            }

            var callerScope = BuildStringScope(root, invocation, fileScope);
            foreach (var method in candidates)
            {
                if (method.Span.Contains(invocation.Span))
                {
                    continue;
                }

                var methodScope = new Dictionary<string, string>(fileScope, StringComparer.Ordinal);
                var parameters = method.ParameterList.Parameters;
                var arguments = invocation.ArgumentList.Arguments;
                for (var i = 0; i < parameters.Count && i < arguments.Count; i++)
                {
                    if (TryEvaluateStringExpression(arguments[i].Expression, callerScope, out var value))
                    {
                        methodScope[parameters[i].Identifier.ValueText] = value;
                    }
                }

                foreach (var nestedInvocation in method.DescendantNodes().OfType<InvocationExpressionSyntax>())
                {
                    var nestedScope = BuildStringScope(root, nestedInvocation, methodScope);
                    AddNpcScriptInvocationMatches(registrations, nestedInvocation, syntaxTree, relativePath, nestedScope, "注册方法");
                }

                foreach (var creation in method.DescendantNodes().OfType<ObjectCreationExpressionSyntax>())
                {
                    var nestedScope = BuildStringScope(root, creation, methodScope);
                    AddNpcShopDefinitionMatches(registrations, creation, syntaxTree, relativePath, nestedScope, "商店定义");
                }
            }
        }
    }

    private static void AddNpcScriptInvocationMatches(
        IDictionary<string, NpcScriptLinkMatch> registrations,
        InvocationExpressionSyntax invocation,
        SyntaxTree syntaxTree,
        string relativePath,
        IReadOnlyDictionary<string, string> scope,
        string evidence)
    {
        var invocationName = GetInvocationName(invocation);
        if ((string.Equals(invocationName, "For", StringComparison.Ordinal)
                || string.Equals(invocationName, "RegisterPage", StringComparison.Ordinal))
            && invocation.ArgumentList.Arguments.Count > 0
            && TryEvaluateStringExpression(invocation.ArgumentList.Arguments[0].Expression, scope, out var npcFileName))
        {
            AddNpcScriptLinkMatch(registrations, npcFileName, relativePath, GetLineNumber(syntaxTree, invocation), evidence);
        }

        if (!string.IsNullOrWhiteSpace(invocationName)
            && invocationName.StartsWith("Register", StringComparison.Ordinal)
            && invocation.ArgumentList.Arguments.Count > 0)
        {
            foreach (var argument in invocation.ArgumentList.Arguments)
            {
                if (TryEvaluateStringExpression(argument.Expression, scope, out var value))
                {
                    AddNpcScriptLinkMatch(registrations, value, relativePath, GetLineNumber(syntaxTree, invocation), "注册参数");
                }
            }
        }
    }

    private static void AddNpcShopDefinitionMatches(
        IDictionary<string, NpcScriptLinkMatch> registrations,
        ObjectCreationExpressionSyntax creation,
        SyntaxTree syntaxTree,
        string relativePath,
        IReadOnlyDictionary<string, string> scope,
        string evidence)
    {
        if (!IsTypeName(creation.Type, "NpcShopDefinition")
            || creation.ArgumentList is null)
        {
            return;
        }

        var expression = FindArgumentExpression(creation.ArgumentList.Arguments, "npcFileName", 0);
        if (expression is not null
            && TryEvaluateStringExpression(expression, scope, out var npcFileName))
        {
            AddNpcScriptLinkMatch(registrations, npcFileName, relativePath, GetLineNumber(syntaxTree, creation), evidence);
        }
    }

    private static void AddNpcScriptLinkMatch(
        IDictionary<string, NpcScriptLinkMatch> index,
        string value,
        string sourceFile,
        int lineNumber,
        string evidence)
    {
        var normalizedKey = NormalizeNpcScriptKey(value);
        if (string.IsNullOrWhiteSpace(normalizedKey) || index.ContainsKey(normalizedKey))
        {
            return;
        }

        index[normalizedKey] = new NpcScriptLinkMatch(sourceFile, lineNumber, evidence);
    }

    private static bool TryEvaluateStringExpression(
        ExpressionSyntax expression,
        IReadOnlyDictionary<string, string> scope,
        out string value)
    {
        value = string.Empty;
        expression = UnwrapExpression(expression);

        if (expression is LiteralExpressionSyntax literal
            && literal.IsKind(SyntaxKind.StringLiteralExpression))
        {
            value = literal.Token.ValueText;
            return true;
        }

        if (expression is IdentifierNameSyntax identifier
            && scope.TryGetValue(identifier.Identifier.ValueText, out var scopedValue))
        {
            value = scopedValue;
            return true;
        }

        if (expression is BinaryExpressionSyntax binary
            && binary.IsKind(SyntaxKind.AddExpression)
            && TryEvaluateStringExpression(binary.Left, scope, out var left)
            && TryEvaluateStringExpression(binary.Right, scope, out var right))
        {
            value = left + right;
            return true;
        }

        return false;
    }

    private static string GetInvocationName(InvocationExpressionSyntax invocation)
    {
        return invocation.Expression switch
        {
            IdentifierNameSyntax identifier => identifier.Identifier.ValueText,
            MemberAccessExpressionSyntax memberAccess => memberAccess.Name.Identifier.ValueText,
            _ => string.Empty
        };
    }

    private static string NormalizeNpcScriptKey(string value)
    {
        var normalized = (value ?? string.Empty).Trim().Replace('\\', '/');
        while (normalized.Contains("//", StringComparison.Ordinal))
        {
            normalized = normalized.Replace("//", "/", StringComparison.Ordinal);
        }

        if (normalized.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))
        {
            normalized = normalized[..^4];
        }

        if (normalized.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
        {
            normalized = normalized[..^3];
        }

        return IsKnownNpcScriptKey(normalized) ? normalized : string.Empty;
    }

    private static bool IsKnownNpcScriptKey(string value)
    {
        return value.StartsWith("Market_Def/", StringComparison.OrdinalIgnoreCase)
            || value.StartsWith("Npc_def/", StringComparison.OrdinalIgnoreCase)
            || value.StartsWith("MapQuest_def/", StringComparison.OrdinalIgnoreCase)
            || value.StartsWith("Robot_def/", StringComparison.OrdinalIgnoreCase);
    }

    private static IReadOnlyList<string> BuildNpcConfigurationWarnings(
        IReadOnlyList<AdminEnvirNpcSourceFileDto> sourceFiles,
        IReadOnlyList<AdminEnvirNpcEntryDto> npcs)
    {
        var warnings = new List<string>();
        foreach (var sourceFile in sourceFiles.Where(file => !file.Exists))
        {
            warnings.Add("未发现 " + sourceFile.RelativePath + "，该来源暂未纳入 NPC 列表。");
        }

        foreach (var sourceFile in sourceFiles.Where(file => file.Exists
            && !string.Equals(file.EncodingName, "UTF-8", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(file.EncodingName, "UTF-8 BOM", StringComparison.OrdinalIgnoreCase)))
        {
            warnings.Add(sourceFile.RelativePath + " 使用 " + sourceFile.EncodingName + " 编码，结构化编辑接入前必须继续保持原编码。");
        }

        var unparsedLineCount = sourceFiles.Sum(file => file.UnparsedLineCount);
        if (unparsedLineCount > 0)
        {
            warnings.Add("检测到 " + unparsedLineCount + " 行 NPC 配置暂未归类，当前只读保留，后续编辑器接入前需逐类确认。");
        }

        if (npcs.Count == 0)
        {
            warnings.Add("未解析到 NPC 配置，请检查 Npcs.txt 与 Merchant.txt。");
        }

        return warnings;
    }

    private async ValueTask<MonsterSourceParseResult> ParseMonsterSourceFileAsync(
        string envirRoot,
        string relativePath,
        CancellationToken cancellationToken)
    {
        var fullPath = ResolveRelativePath(envirRoot, relativePath);
        if (!File.Exists(fullPath))
        {
            return new MonsterSourceParseResult(
                new AdminEnvirMonsterSourceFileDto
                {
                    RelativePath = relativePath,
                    Exists = false
                },
                Array.Empty<AdminEnvirMonsterSpawnDto>(),
                Array.Empty<string>());
        }

        var bytes = await File.ReadAllBytesAsync(fullPath, cancellationToken).ConfigureAwait(false);
        var document = DecodeText(bytes);
        var sha256 = await ComputeSha256Async(fullPath, cancellationToken).ConfigureAwait(false);
        var lines = SplitNormalizedLines(document.Text);
        var spawns = new List<AdminEnvirMonsterSpawnDto>();
        var loadGenReferences = new List<string>();
        var unparsedLineCount = 0;
        var commentLineCount = 0;

        for (var i = 0; i < lines.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var trimmed = lines[i].Trim();
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                continue;
            }

            if (IsConfigurationCommentLine(trimmed))
            {
                commentLineCount++;
                continue;
            }

            if (TryParseMonsterLoadGenReference(trimmed, out var loadGenReference))
            {
                loadGenReferences.Add(loadGenReference);
                continue;
            }

            if (TryParseMonsterSpawnLine(trimmed, relativePath, i + 1, out var spawn))
            {
                spawns.Add(spawn);
                continue;
            }

            unparsedLineCount++;
        }

        return new MonsterSourceParseResult(
            new AdminEnvirMonsterSourceFileDto
            {
                RelativePath = relativePath,
                Exists = true,
                EncodingName = document.EncodingName,
                Sha256 = sha256,
                ParsedCount = spawns.Count,
                LoadGenReferenceCount = loadGenReferences.Count,
                UnparsedLineCount = unparsedLineCount,
                CommentLineCount = commentLineCount
            },
            spawns,
            loadGenReferences);
    }

    private static bool IsConfigurationCommentLine(string trimmedLine)
    {
        return trimmedLine.StartsWith(";", StringComparison.Ordinal)
            || trimmedLine.StartsWith("；", StringComparison.Ordinal);
    }

    private static bool TryParseMonsterLoadGenReference(string trimmedLine, out string relativePath)
    {
        relativePath = string.Empty;
        const string commandName = "loadgen";
        if (!trimmedLine.StartsWith(commandName, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var rest = trimmedLine.Length == commandName.Length
            ? string.Empty
            : trimmedLine[commandName.Length..].Trim();
        if (string.IsNullOrWhiteSpace(rest))
        {
            return false;
        }

        var parts = SplitMonsterLine(rest);
        if (parts.Count == 0)
        {
            return false;
        }

        var fileName = parts[0]
            .Replace('\\', '/')
            .Trim()
            .TrimStart('/');
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return false;
        }

        relativePath = fileName.StartsWith("MonGen/", StringComparison.OrdinalIgnoreCase)
            ? fileName
            : "MonGen/" + fileName;
        return true;
    }

    private static bool TryParseMonsterSpawnLine(
        string trimmedLine,
        string sourceFile,
        int lineNumber,
        out AdminEnvirMonsterSpawnDto spawn)
    {
        spawn = new AdminEnvirMonsterSpawnDto();
        var parts = SplitMonsterLine(trimmedLine);
        if (parts.Count < 7
            || !int.TryParse(parts[1], out var x)
            || !int.TryParse(parts[2], out var y)
            || !int.TryParse(parts[4], out var range)
            || !int.TryParse(parts[5], out var count)
            || !int.TryParse(parts[6], out var respawnMinutes))
        {
            return false;
        }

        var missionGenRate = 0;
        if (parts.Count > 7)
        {
            _ = int.TryParse(parts[7], out missionGenRate);
        }

        spawn = new AdminEnvirMonsterSpawnDto
        {
            SourceFile = sourceFile,
            LineNumber = lineNumber,
            MapCode = parts[0],
            X = x,
            Y = y,
            MonsterName = parts[3],
            Range = range,
            Count = count,
            RespawnMinutes = respawnMinutes,
            MissionGenRate = missionGenRate,
            ExtraValues = parts.Skip(8).ToArray(),
            RawLine = trimmedLine
        };
        return true;
    }

    private async ValueTask<IReadOnlyDictionary<string, MonsterMapBoundaryInfo>> BuildMonsterMapBoundaryIndexAsync(
        string envirRoot,
        CancellationToken cancellationToken)
    {
        var relativePath = "MapInfo.txt";
        var fullPath = ResolveRelativePath(envirRoot, relativePath);
        var maps = new Dictionary<string, MonsterMapBoundaryInfo>(StringComparer.OrdinalIgnoreCase);
        if (!File.Exists(fullPath))
        {
            return maps;
        }

        var bytes = await File.ReadAllBytesAsync(fullPath, cancellationToken).ConfigureAwait(false);
        var document = DecodeText(bytes);
        var lines = SplitNormalizedLines(document.Text);
        for (var i = 0; i < lines.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var trimmed = lines[i].Trim();
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                continue;
            }

            if (!TryParseMapEntry(trimmed, i + 1, out var map) || maps.ContainsKey(map.MapCode))
            {
                continue;
            }

            maps[map.MapCode] = BuildMonsterMapBoundaryInfo(map);
        }

        return maps;
    }

    private MonsterMapBoundaryInfo BuildMonsterMapBoundaryInfo(AdminEnvirMapEntryDto map)
    {
        var candidates = new[]
            {
                map.TemplateCode,
                map.MapCode
            }
            .Where(candidate => !string.IsNullOrWhiteSpace(candidate))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        foreach (var candidate in candidates)
        {
            var size = TryReadMonsterMapSize(candidate);
            if (size.HasValue)
            {
                return new MonsterMapBoundaryInfo(true, size.Value.Width, size.Value.Height, candidate, map.TemplateCode);
            }
        }

        return new MonsterMapBoundaryInfo(true, 0, 0, candidates.FirstOrDefault() ?? map.MapCode, map.TemplateCode);
    }

    private static AdminEnvirMonsterMapBoundaryDto BuildMonsterMapBoundaryDto(string mapCode, MonsterMapBoundaryInfo boundary)
    {
        var hasSize = boundary.Width > 0 && boundary.Height > 0;
        return new AdminEnvirMonsterMapBoundaryDto
        {
            MapCode = mapCode,
            TemplateCode = boundary.TemplateCode,
            MapWidth = boundary.Width,
            MapHeight = boundary.Height,
            MapSizeSource = boundary.SizeSource,
            MapBoundaryStatus = hasSize ? MonsterMapBoundaryStatusOk : MonsterMapBoundaryStatusUnknownSize,
            MapBoundaryDetail = hasSize
                ? "已读取 " + boundary.SizeSource + ".map 尺寸 " + boundary.Width + "x" + boundary.Height + "。"
                : "MapInfo.txt 已定义地图，但未能读取 " + boundary.SizeSource + ".map 的有效尺寸。"
        };
    }

    private (int Width, int Height)? TryReadMonsterMapSize(string mapName)
    {
        if (string.IsNullOrWhiteSpace(mapName))
        {
            return null;
        }

        var normalized = mapName.Trim();
        if (!string.Equals(Path.GetFileName(normalized), normalized, StringComparison.Ordinal)
            || normalized.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            return null;
        }

        var mapRoot = Path.Combine(options.BuildRoot, "Mir200", "Map");
        var fullPath = AdminPathGuard.RequirePathUnderRoot(mapRoot, Path.Combine(mapRoot, normalized + ".map"));
        if (!File.Exists(fullPath))
        {
            return null;
        }

        try
        {
            Span<byte> header = stackalloc byte[4];
            using var stream = File.OpenRead(fullPath);
            if (stream.Read(header) < header.Length)
            {
                return null;
            }

            var width = BitConverter.ToUInt16(header[..2]);
            var height = BitConverter.ToUInt16(header[2..]);
            if (width == 0 || height == 0)
            {
                return null;
            }

            return (width, height);
        }
        catch
        {
            return null;
        }
    }

    private static AdminEnvirMonsterSpawnDto AttachMonsterMapBoundary(
        AdminEnvirMonsterSpawnDto spawn,
        IReadOnlyDictionary<string, MonsterMapBoundaryInfo> mapBoundaries)
    {
        if (string.IsNullOrWhiteSpace(spawn.MapCode)
            || !mapBoundaries.TryGetValue(spawn.MapCode, out var boundary)
            || !boundary.Exists)
        {
            return spawn with
            {
                MapExists = false,
                MapBoundaryStatus = MonsterMapBoundaryStatusMissingMap,
                MapBoundaryDetail = "MapInfo.txt 未定义地图编号 " + spawn.MapCode + "。"
            };
        }

        if (boundary.Width <= 0 || boundary.Height <= 0)
        {
            return spawn with
            {
                MapExists = true,
                MapWidth = 0,
                MapHeight = 0,
                MapSizeSource = boundary.SizeSource,
                MapBoundaryStatus = MonsterMapBoundaryStatusUnknownSize,
                MapBoundaryDetail = "MapInfo.txt 已定义地图，但未能读取 " + boundary.SizeSource + ".map 的有效尺寸。"
            };
        }

        var isOutOfBounds = spawn.X < 0
            || spawn.Y < 0
            || spawn.X >= boundary.Width
            || spawn.Y >= boundary.Height;
        if (isOutOfBounds)
        {
            return spawn with
            {
                MapExists = true,
                MapWidth = boundary.Width,
                MapHeight = boundary.Height,
                MapSizeSource = boundary.SizeSource,
                MapBoundaryStatus = MonsterMapBoundaryStatusOutOfBounds,
                MapBoundaryDetail = "坐标 (" + spawn.X + ", " + spawn.Y + ") 超出地图尺寸 "
                    + boundary.Width + "x" + boundary.Height + "，最大有效坐标为 ("
                    + (boundary.Width - 1) + ", " + (boundary.Height - 1) + ")。"
            };
        }

        return spawn with
        {
            MapExists = true,
            MapWidth = boundary.Width,
            MapHeight = boundary.Height,
            MapSizeSource = boundary.SizeSource,
            MapBoundaryStatus = MonsterMapBoundaryStatusOk,
            MapBoundaryDetail = "坐标位于地图尺寸 " + boundary.Width + "x" + boundary.Height + " 范围内。"
        };
    }

    private static IReadOnlyList<string> SplitMonsterLine(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Array.Empty<string>();
        }

        var parts = new List<string>();
        var builder = new StringBuilder();
        var inQuote = false;
        foreach (var item in value.Trim())
        {
            if (item == '"')
            {
                inQuote = !inQuote;
                continue;
            }

            if (char.IsWhiteSpace(item) && !inQuote)
            {
                if (builder.Length > 0)
                {
                    parts.Add(builder.ToString());
                    builder.Clear();
                }

                continue;
            }

            builder.Append(item);
        }

        if (builder.Length > 0)
        {
            parts.Add(builder.ToString());
        }

        return parts;
    }

    private static IReadOnlyList<string> BuildMonsterConfigurationWarnings(
        IReadOnlyList<AdminEnvirMonsterSourceFileDto> sourceFiles,
        IReadOnlyList<AdminEnvirMonsterSpawnDto> spawns)
    {
        var warnings = new List<string>();
        foreach (var sourceFile in sourceFiles.Where(file => !file.Exists))
        {
            warnings.Add("未发现 " + sourceFile.RelativePath + "，该来源暂未纳入怪物刷新列表。");
        }

        foreach (var sourceFile in sourceFiles.Where(file => file.Exists
            && !string.Equals(file.EncodingName, "UTF-8", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(file.EncodingName, "UTF-8 BOM", StringComparison.OrdinalIgnoreCase)))
        {
            warnings.Add(sourceFile.RelativePath + " 使用 " + sourceFile.EncodingName + " 编码，结构化编辑接入前必须继续保持原编码。");
        }

        var unparsedLineCount = sourceFiles.Sum(file => file.UnparsedLineCount);
        if (unparsedLineCount > 0)
        {
            warnings.Add("检测到 " + unparsedLineCount + " 行怪物刷新配置暂未归类，当前只读保留，后续编辑器接入前需逐类确认。");
        }

        if (spawns.Count == 0)
        {
            warnings.Add("未解析到怪物刷新配置，请检查 MonGen.txt。");
        }

        var missingMapCount = spawns.Count(spawn => string.Equals(spawn.MapBoundaryStatus, MonsterMapBoundaryStatusMissingMap, StringComparison.OrdinalIgnoreCase));
        if (missingMapCount > 0)
        {
            warnings.Add("检测到 " + missingMapCount + " 个刷怪点引用了 MapInfo.txt 未定义的地图，保存新增或编辑前需要先修正地图编号。");
        }

        var outOfBoundsCount = spawns.Count(spawn => string.Equals(spawn.MapBoundaryStatus, MonsterMapBoundaryStatusOutOfBounds, StringComparison.OrdinalIgnoreCase));
        if (outOfBoundsCount > 0)
        {
            warnings.Add("检测到 " + outOfBoundsCount + " 个刷怪点坐标超出地图尺寸，保存新增或编辑前需要先修正坐标。");
        }

        var unknownSizeCount = spawns.Count(spawn => string.Equals(spawn.MapBoundaryStatus, MonsterMapBoundaryStatusUnknownSize, StringComparison.OrdinalIgnoreCase));
        if (unknownSizeCount > 0)
        {
            warnings.Add("检测到 " + unknownSizeCount + " 个刷怪点所在地图暂未读取到 .map 尺寸，已标记为需核对。");
        }

        return warnings;
    }

    private async ValueTask<DropSourceParseResult> ParseDropSourceFileAsync(
        string envirRoot,
        string fullPath,
        CancellationToken cancellationToken)
    {
        var relativePath = ToRelativePath(envirRoot, fullPath);
        var fileInfo = new FileInfo(fullPath);
        var bytes = await File.ReadAllBytesAsync(fullPath, cancellationToken).ConfigureAwait(false);
        var document = DecodeText(bytes);
        var sha256 = await ComputeSha256Async(fullPath, cancellationToken).ConfigureAwait(false);
        var syntaxTree = CSharpSyntaxTree.ParseText(document.Text, ScriptParseOptions, path: relativePath, cancellationToken: cancellationToken);
        var root = await syntaxTree.GetRootAsync(cancellationToken).ConfigureAwait(false);
        var syntaxErrorCount = syntaxTree.GetDiagnostics().Count(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error);
        var tableVariables = new Dictionary<string, DropTableReference>(StringComparer.Ordinal);
        var tableReferences = new List<DropTableReference>();
        var entries = new List<AdminEnvirDropEntryDto>();
        var unparsedEntryCount = 0;

        foreach (var variable in root.DescendantNodes().OfType<VariableDeclaratorSyntax>())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (variable.Initializer?.Value is not ObjectCreationExpressionSyntax creation
                || !IsTypeName(creation.Type, "DropTableDefinition"))
            {
                continue;
            }

            var creationArguments = creation.ArgumentList?.Arguments;
            if (creationArguments is null
                || creationArguments.Value.Count < 1
                || !TryGetStringLiteral(creationArguments.Value[0].Expression, out var tableKey))
            {
                continue;
            }

            var reference = new DropTableReference(tableKey, relativePath, GetLineNumber(syntaxTree, creation));
            tableVariables[variable.Identifier.ValueText] = reference;
            tableReferences.Add(reference);
        }

        foreach (var invocation in root.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (TryExtractDropEntryFromAdd(invocation, tableVariables, relativePath, syntaxTree, out var addEntry, out var attemptedAdd))
            {
                entries.Add(addEntry);
                continue;
            }

            if (attemptedAdd)
            {
                unparsedEntryCount++;
                continue;
            }

            if (TryExtractDropEntriesFromRegister(invocation, relativePath, syntaxTree, out var registerTable, out var registerEntries, out var registerUnparsedCount))
            {
                tableReferences.Add(registerTable);
                entries.AddRange(registerEntries);
                unparsedEntryCount += registerUnparsedCount;
            }
        }

        return new DropSourceParseResult(
            new AdminEnvirDropSourceFileDto
            {
                RelativePath = relativePath,
                Exists = true,
                EncodingName = document.EncodingName,
                Sha256 = sha256,
                SizeBytes = fileInfo.Length,
                TableCount = tableReferences.Count,
                EntryCount = entries.Count,
                ItemEntryCount = entries.Count(entry => string.Equals(entry.EntryKind, "物品", StringComparison.OrdinalIgnoreCase)),
                GoldEntryCount = entries.Count(entry => string.Equals(entry.EntryKind, "金币", StringComparison.OrdinalIgnoreCase)),
                GroupEntryCount = entries.Count(entry => string.Equals(entry.EntryKind, "分组", StringComparison.OrdinalIgnoreCase)),
                SyntaxErrorCount = syntaxErrorCount,
                UnparsedEntryCount = unparsedEntryCount
            },
            tableReferences,
            entries);
    }

    private static IReadOnlyList<AdminEnvirDropTableDto> BuildDropTables(
        IReadOnlyList<DropSourceParseResult> sourceResults,
        IReadOnlyList<AdminEnvirDropEntryDto> entries)
    {
        return sourceResults
            .SelectMany(result => result.Tables)
            .GroupBy(table => table.SourceFile + "\u001f" + table.TableKey, StringComparer.OrdinalIgnoreCase)
            .Select(group =>
            {
                var table = group.First();
                var tableEntries = entries
                    .Where(entry => string.Equals(entry.SourceFile, table.SourceFile, StringComparison.OrdinalIgnoreCase)
                        && string.Equals(entry.TableKey, table.TableKey, StringComparison.OrdinalIgnoreCase))
                    .ToArray();
                return new AdminEnvirDropTableDto
                {
                    TableKey = table.TableKey,
                    DisplayName = BuildDropTableDisplayName(table.TableKey),
                    SourceFile = table.SourceFile,
                    LineNumber = table.LineNumber,
                    EntryCount = tableEntries.Length,
                    ItemEntryCount = tableEntries.Count(entry => string.Equals(entry.EntryKind, "物品", StringComparison.OrdinalIgnoreCase)),
                    GoldEntryCount = tableEntries.Count(entry => string.Equals(entry.EntryKind, "金币", StringComparison.OrdinalIgnoreCase)),
                    GroupEntryCount = tableEntries.Count(entry => string.Equals(entry.EntryKind, "分组", StringComparison.OrdinalIgnoreCase))
                };
            })
            .OrderBy(table => table.TableKey, StringComparer.OrdinalIgnoreCase)
            .ThenBy(table => table.SourceFile, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private async ValueTask<AdminEnvirItemConfigSourceDto> BuildItemConfigSourceAsync(
        string envirRoot,
        string relativePath,
        CancellationToken cancellationToken)
    {
        var fullPath = ResolveRelativePath(envirRoot, relativePath);
        if (!File.Exists(fullPath))
        {
            return new AdminEnvirItemConfigSourceDto
            {
                RelativePath = relativePath,
                Exists = false
            };
        }

        var fileInfo = new FileInfo(fullPath);
        var bytes = await File.ReadAllBytesAsync(fullPath, cancellationToken).ConfigureAwait(false);
        var document = DecodeText(bytes);
        var sha256 = await ComputeSha256Async(fullPath, cancellationToken).ConfigureAwait(false);
        var lines = SplitNormalizedLines(document.Text);
        var commentLineCount = 0;
        var dataLineCount = 0;
        foreach (var line in lines)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var trimmed = line.Trim();
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                continue;
            }

            if (IsConfigurationCommentLine(trimmed) || trimmed.StartsWith("#", StringComparison.Ordinal))
            {
                commentLineCount++;
                continue;
            }

            dataLineCount++;
        }

        return new AdminEnvirItemConfigSourceDto
        {
            RelativePath = relativePath,
            Exists = true,
            EncodingName = document.EncodingName,
            Sha256 = sha256,
            SizeBytes = fileInfo.Length,
            TotalLineCount = lines.Length,
            DataLineCount = dataLineCount,
            CommentLineCount = commentLineCount
        };
    }

    private static bool TryExtractDropEntryFromAdd(
        InvocationExpressionSyntax invocation,
        IReadOnlyDictionary<string, DropTableReference> tableVariables,
        string sourceFile,
        SyntaxTree syntaxTree,
        out AdminEnvirDropEntryDto entry,
        out bool attempted)
    {
        entry = new AdminEnvirDropEntryDto();
        attempted = false;
        if (invocation.Expression is not MemberAccessExpressionSyntax addAccess
            || !string.Equals(addAccess.Name.Identifier.ValueText, "Add", StringComparison.Ordinal)
            || addAccess.Expression is not MemberAccessExpressionSyntax dropsAccess
            || !string.Equals(dropsAccess.Name.Identifier.ValueText, "Drops", StringComparison.Ordinal)
            || dropsAccess.Expression is not IdentifierNameSyntax tableIdentifier
            || !tableVariables.TryGetValue(tableIdentifier.Identifier.ValueText, out var table)
            || invocation.ArgumentList.Arguments.Count < 1)
        {
            return false;
        }

        attempted = true;
        return TryExtractDropEntry(
            invocation.ArgumentList.Arguments[0].Expression,
            table.TableKey,
            sourceFile,
            syntaxTree,
            out entry);
    }

    private static bool TryExtractDropEntriesFromRegister(
        InvocationExpressionSyntax invocation,
        string sourceFile,
        SyntaxTree syntaxTree,
        out DropTableReference table,
        out IReadOnlyList<AdminEnvirDropEntryDto> entries,
        out int unparsedEntryCount)
    {
        table = new DropTableReference(string.Empty, sourceFile, 0);
        entries = Array.Empty<AdminEnvirDropEntryDto>();
        unparsedEntryCount = 0;
        if (invocation.Expression is not IdentifierNameSyntax identifier
            || !string.Equals(identifier.Identifier.ValueText, "Register", StringComparison.Ordinal)
            || invocation.ArgumentList.Arguments.Count < 3
            || !TryGetStringLiteral(invocation.ArgumentList.Arguments[1].Expression, out var tableKey))
        {
            return false;
        }

        var initializer = invocation.ArgumentList.Arguments[2].Expression switch
        {
            ArrayCreationExpressionSyntax arrayCreation => arrayCreation.Initializer,
            ImplicitArrayCreationExpressionSyntax implicitArrayCreation => implicitArrayCreation.Initializer,
            _ => null
        };
        if (initializer is null)
        {
            return false;
        }

        table = new DropTableReference(tableKey, sourceFile, GetLineNumber(syntaxTree, invocation));
        var parsedEntries = new List<AdminEnvirDropEntryDto>();
        foreach (var expression in initializer.Expressions)
        {
            if (TryExtractDropEntry(expression, tableKey, sourceFile, syntaxTree, out var entry))
            {
                parsedEntries.Add(entry);
            }
            else
            {
                unparsedEntryCount++;
            }
        }

        entries = parsedEntries;
        return true;
    }

    private static bool TryExtractDropEntry(
        ExpressionSyntax expression,
        string tableKey,
        string sourceFile,
        SyntaxTree syntaxTree,
        out AdminEnvirDropEntryDto entry)
    {
        entry = new AdminEnvirDropEntryDto();
        if (expression is not InvocationExpressionSyntax invocation
            || invocation.Expression is not MemberAccessExpressionSyntax memberAccess
            || memberAccess.Expression.ToString() != "DropEntryDefinition")
        {
            return false;
        }

        var methodName = memberAccess.Name.Identifier.ValueText;
        return methodName switch
        {
            "Item" => TryExtractDropItemEntry(invocation, tableKey, sourceFile, syntaxTree, out entry),
            "GoldDrop" => TryExtractGoldDropEntry(invocation, tableKey, sourceFile, syntaxTree, out entry),
            "GroupDrop" => TryExtractGroupDropEntry(invocation, tableKey, sourceFile, syntaxTree, out entry),
            _ => false
        };
    }

    private static bool TryExtractDropItemEntry(
        InvocationExpressionSyntax invocation,
        string tableKey,
        string sourceFile,
        SyntaxTree syntaxTree,
        out AdminEnvirDropEntryDto entry)
    {
        entry = new AdminEnvirDropEntryDto();
        var arguments = invocation.ArgumentList.Arguments;
        if (arguments.Count < 2)
        {
            return false;
        }

        var selPoint = 0;
        int chance;
        string itemName;
        var restStartIndex = 2;
        if (TryGetStringLiteral(arguments[1].Expression, out itemName))
        {
            if (!TryGetIntLiteral(arguments[0].Expression, out chance))
            {
                return false;
            }
        }
        else
        {
            if (arguments.Count < 3
                || !TryGetIntLiteral(arguments[0].Expression, out selPoint)
                || !TryGetIntLiteral(arguments[1].Expression, out chance)
                || !TryGetStringLiteral(arguments[2].Expression, out itemName))
            {
                return false;
            }

            restStartIndex = 3;
        }

        var count = 1;
        var questRequired = false;
        for (var i = restStartIndex; i < arguments.Count; i++)
        {
            var argument = arguments[i];
            var name = argument.NameColon?.Name.Identifier.ValueText ?? string.Empty;
            if ((string.IsNullOrWhiteSpace(name) || string.Equals(name, "count", StringComparison.Ordinal))
                && TryGetIntLiteral(argument.Expression, out var parsedCount))
            {
                count = parsedCount;
                continue;
            }

            if ((string.IsNullOrWhiteSpace(name) || string.Equals(name, "questRequired", StringComparison.Ordinal))
                && TryGetBoolLiteral(argument.Expression, out var parsedQuestRequired))
            {
                questRequired = parsedQuestRequired;
            }
        }

        entry = new AdminEnvirDropEntryDto
        {
            TableKey = tableKey,
            TableName = BuildDropTableDisplayName(tableKey),
            SourceFile = sourceFile,
            LineNumber = GetLineNumber(syntaxTree, invocation),
            EntryKind = "物品",
            SelPoint = selPoint,
            Chance = chance,
            ItemName = itemName,
            Count = count,
            QuestRequired = questRequired,
            RawExpression = invocation.ToString()
        };
        return true;
    }

    private static bool TryExtractGoldDropEntry(
        InvocationExpressionSyntax invocation,
        string tableKey,
        string sourceFile,
        SyntaxTree syntaxTree,
        out AdminEnvirDropEntryDto entry)
    {
        entry = new AdminEnvirDropEntryDto();
        var arguments = invocation.ArgumentList.Arguments;
        if (arguments.Count < 2)
        {
            return false;
        }

        var selPoint = 0;
        int chance;
        long gold;
        if (arguments.Count == 2)
        {
            if (!TryGetIntLiteral(arguments[0].Expression, out chance)
                || !TryGetLongLiteral(arguments[1].Expression, out gold))
            {
                return false;
            }
        }
        else
        {
            if (!TryGetIntLiteral(arguments[0].Expression, out selPoint)
                || !TryGetIntLiteral(arguments[1].Expression, out chance)
                || !TryGetLongLiteral(arguments[2].Expression, out gold))
            {
                return false;
            }
        }

        entry = new AdminEnvirDropEntryDto
        {
            TableKey = tableKey,
            TableName = BuildDropTableDisplayName(tableKey),
            SourceFile = sourceFile,
            LineNumber = GetLineNumber(syntaxTree, invocation),
            EntryKind = "金币",
            SelPoint = selPoint,
            Chance = chance,
            Gold = gold,
            RawExpression = invocation.ToString()
        };
        return true;
    }

    private static bool TryExtractGroupDropEntry(
        InvocationExpressionSyntax invocation,
        string tableKey,
        string sourceFile,
        SyntaxTree syntaxTree,
        out AdminEnvirDropEntryDto entry)
    {
        entry = new AdminEnvirDropEntryDto();
        if (invocation.ArgumentList.Arguments.Count < 1
            || !TryGetIntLiteral(invocation.ArgumentList.Arguments[0].Expression, out var chance))
        {
            return false;
        }

        entry = new AdminEnvirDropEntryDto
        {
            TableKey = tableKey,
            TableName = BuildDropTableDisplayName(tableKey),
            SourceFile = sourceFile,
            LineNumber = GetLineNumber(syntaxTree, invocation),
            EntryKind = "分组",
            Chance = chance,
            RawExpression = invocation.ToString()
        };
        return true;
    }

    private static bool IsTypeName(TypeSyntax type, string expectedName)
    {
        return string.Equals(type.ToString(), expectedName, StringComparison.Ordinal);
    }

    private static bool TryGetStringLiteral(ExpressionSyntax expression, out string value)
    {
        value = string.Empty;
        expression = UnwrapExpression(expression);
        if (expression is LiteralExpressionSyntax literal
            && literal.IsKind(SyntaxKind.StringLiteralExpression))
        {
            value = literal.Token.ValueText;
            return true;
        }

        return false;
    }

    private static bool TryGetStringArrayLiterals(ExpressionSyntax expression, out IReadOnlyList<string> values)
    {
        values = Array.Empty<string>();
        expression = UnwrapExpression(expression);
        var initializer = expression switch
        {
            ArrayCreationExpressionSyntax arrayCreation => arrayCreation.Initializer,
            ImplicitArrayCreationExpressionSyntax implicitArray => implicitArray.Initializer,
            _ => null
        };
        if (initializer is null)
        {
            return false;
        }

        var list = new List<string>();
        foreach (var item in initializer.Expressions)
        {
            if (!TryGetStringLiteral(item, out var value)
                && !TryGetStringEmptyMemberAccess(item, out value))
            {
                return false;
            }

            list.Add(value);
        }

        values = list;
        return true;
    }

    private static bool TryGetStringEmptyMemberAccess(ExpressionSyntax expression, out string value)
    {
        value = string.Empty;
        expression = UnwrapExpression(expression);
        if (expression is MemberAccessExpressionSyntax memberAccess
            && string.Equals(memberAccess.Name.Identifier.ValueText, "Empty", StringComparison.Ordinal)
            && (string.Equals(memberAccess.Expression.ToString(), "string", StringComparison.Ordinal)
                || string.Equals(memberAccess.Expression.ToString(), "String", StringComparison.Ordinal)
                || string.Equals(memberAccess.Expression.ToString(), "System.String", StringComparison.Ordinal)))
        {
            return true;
        }

        return false;
    }

    private static bool TryGetBoolLiteral(ExpressionSyntax expression, out bool value)
    {
        expression = UnwrapExpression(expression);
        if (expression.IsKind(SyntaxKind.TrueLiteralExpression))
        {
            value = true;
            return true;
        }

        if (expression.IsKind(SyntaxKind.FalseLiteralExpression))
        {
            value = false;
            return true;
        }

        value = false;
        return false;
    }

    private static bool TryGetIntLiteral(ExpressionSyntax expression, out int value)
    {
        if (TryGetLongLiteral(expression, out var parsed) && parsed >= int.MinValue && parsed <= int.MaxValue)
        {
            value = (int)parsed;
            return true;
        }

        value = 0;
        return false;
    }

    private static bool TryGetLongLiteral(ExpressionSyntax expression, out long value)
    {
        expression = UnwrapExpression(expression);
        if (expression is PrefixUnaryExpressionSyntax prefix
            && prefix.IsKind(SyntaxKind.UnaryMinusExpression)
            && TryGetLongLiteral(prefix.Operand, out var positive))
        {
            value = -positive;
            return true;
        }

        if (expression is LiteralExpressionSyntax literal
            && literal.IsKind(SyntaxKind.NumericLiteralExpression)
            && literal.Token.Value is IConvertible convertible)
        {
            try
            {
                value = Convert.ToInt64(convertible);
                return true;
            }
            catch (OverflowException)
            {
                value = 0;
                return false;
            }
        }

        value = 0;
        return false;
    }

    private static ExpressionSyntax UnwrapExpression(ExpressionSyntax expression)
    {
        while (true)
        {
            switch (expression)
            {
                case ParenthesizedExpressionSyntax parenthesized:
                    expression = parenthesized.Expression;
                    continue;
                case CastExpressionSyntax cast:
                    expression = cast.Expression;
                    continue;
                default:
                    return expression;
            }
        }
    }

    private static int GetLineNumber(SyntaxTree syntaxTree, SyntaxNode node)
    {
        return syntaxTree.GetLineSpan(node.Span).StartLinePosition.Line + 1;
    }

    private static string BuildDropTableDisplayName(string tableKey)
    {
        if (string.IsNullOrWhiteSpace(tableKey))
        {
            return string.Empty;
        }

        const string prefix = "Drops/";
        return tableKey.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            ? tableKey[prefix.Length..]
            : tableKey;
    }

    private static IReadOnlyList<string> BuildDropConfigurationWarnings(
        string dropsDirectory,
        bool hasDropsDirectory,
        IReadOnlyList<AdminEnvirDropSourceFileDto> sourceFiles,
        IReadOnlyList<AdminEnvirDropEntryDto> entries,
        IReadOnlyList<AdminEnvirItemConfigSourceDto> itemConfigSources)
    {
        var warnings = new List<string>();
        if (!hasDropsDirectory)
        {
            warnings.Add("未发现 " + dropsDirectory + "，暂时无法生成 C# 掉落表列表。");
        }

        foreach (var sourceFile in sourceFiles.Where(file => file.Exists
            && !string.Equals(file.EncodingName, "UTF-8", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(file.EncodingName, "UTF-8 BOM", StringComparison.OrdinalIgnoreCase)))
        {
            warnings.Add(sourceFile.RelativePath + " 使用 " + sourceFile.EncodingName + " 编码，掉落脚本保存前必须继续保持编码兼容。");
        }

        var syntaxErrorCount = sourceFiles.Sum(file => file.SyntaxErrorCount);
        if (syntaxErrorCount > 0)
        {
            warnings.Add("检测到 " + syntaxErrorCount + " 个掉落脚本语法错误，当前列表仅展示可解析部分。");
        }

        var unparsedEntryCount = sourceFiles.Sum(file => file.UnparsedEntryCount);
        if (unparsedEntryCount > 0)
        {
            warnings.Add("检测到 " + unparsedEntryCount + " 个掉落项表达式暂未归类，当前只读保留，后续编辑器接入前需逐类确认。");
        }

        if (hasDropsDirectory && entries.Count == 0)
        {
            warnings.Add("未解析到掉落项，请检查 CSharpScripts/Drops 中的 DropEntryDefinition 生成格式。");
        }

        var missingItemSourceCount = itemConfigSources.Count(source => !source.Exists);
        if (missingItemSourceCount > 0)
        {
            warnings.Add("物品类 txt 配置源有 " + missingItemSourceCount + " 个当前不存在，列表已按缺失展示。");
        }

        return warnings;
    }

    private async ValueTask<ActivitySourceParseResult> ParseActivitySourceFileAsync(
        string envirRoot,
        string fullPath,
        CancellationToken cancellationToken)
    {
        var relativePath = ToRelativePath(envirRoot, fullPath);
        var fileInfo = new FileInfo(fullPath);
        var bytes = await File.ReadAllBytesAsync(fullPath, cancellationToken).ConfigureAwait(false);
        var document = DecodeText(bytes);
        var sha256 = await ComputeSha256Async(fullPath, cancellationToken).ConfigureAwait(false);
        var syntaxTree = CSharpSyntaxTree.ParseText(document.Text, ScriptParseOptions, path: relativePath, cancellationToken: cancellationToken);
        var root = await syntaxTree.GetRootAsync(cancellationToken).ConfigureAwait(false);
        var category = GetActivityScriptCategory(relativePath);
        var entries = new List<AdminEnvirActivityEntryDto>();
        var mapQuestVariables = new Dictionary<string, string>(StringComparer.Ordinal);
        var questVariables = new Dictionary<string, string>(StringComparer.Ordinal);
        var unparsedEntryCount = 0;

        foreach (var variable in root.DescendantNodes().OfType<VariableDeclaratorSyntax>())
        {
            cancellationToken.ThrowIfCancellationRequested();
            var creationArguments = variable.Initializer?.Value is ObjectCreationExpressionSyntax objectCreation
                ? objectCreation.ArgumentList?.Arguments
                : null;
            if (variable.Initializer?.Value is not ObjectCreationExpressionSyntax creation
                || creationArguments is null
                || creationArguments.Value.Count < 1
                || !TryGetStringLiteral(creationArguments.Value[0].Expression, out var key))
            {
                continue;
            }

            if (IsTypeName(creation.Type, "MapQuestDefinition"))
            {
                mapQuestVariables[variable.Identifier.ValueText] = key;
                continue;
            }

            if (IsTypeName(creation.Type, "QuestDefinition"))
            {
                questVariables[variable.Identifier.ValueText] = key;
                entries.Add(new AdminEnvirActivityEntryDto
                {
                    EntryKind = "任务定义",
                    Category = category,
                    SourceFile = relativePath,
                    LineNumber = GetLineNumber(syntaxTree, creation),
                    Key = key,
                    Name = BuildActivityDisplayName(key),
                    Summary = "任务定义：" + BuildActivityDisplayName(key),
                    RawExpression = creation.ToString()
                });
                continue;
            }

            if (IsTypeName(creation.Type, "ScriptEventDefinition"))
            {
                entries.Add(new AdminEnvirActivityEntryDto
                {
                    EntryKind = "事件定义",
                    Category = category,
                    SourceFile = relativePath,
                    LineNumber = GetLineNumber(syntaxTree, creation),
                    Key = key,
                    Name = BuildActivityDisplayName(key),
                    Summary = "事件定义：" + BuildActivityDisplayName(key),
                    RawExpression = creation.ToString()
                });
            }
        }

        foreach (var creation in root.DescendantNodes().OfType<ObjectCreationExpressionSyntax>())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (IsTypeName(creation.Type, "NoticeDefinition")
                && TryExtractNoticeDefinition(creation, relativePath, category, syntaxTree, out var noticeEntry))
            {
                entries.Add(noticeEntry);
            }
        }

        foreach (var invocation in root.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (TryExtractEventNoop(invocation, relativePath, category, syntaxTree, out var eventNoop))
            {
                entries.Add(eventNoop);
                continue;
            }

            if (TryExtractEventHandler(invocation, relativePath, category, syntaxTree, out var eventHandler))
            {
                entries.Add(eventHandler);
                continue;
            }

            if (TryExtractMapQuestEntry(invocation, mapQuestVariables, relativePath, category, syntaxTree, out var mapQuestEntry, out var attemptedMapQuest))
            {
                entries.Add(mapQuestEntry);
                continue;
            }

            if (attemptedMapQuest)
            {
                unparsedEntryCount++;
                continue;
            }

            if (TryExtractQuestListEntry(invocation, questVariables, relativePath, category, syntaxTree, out var questEntry, out var attemptedQuestEntry))
            {
                entries.Add(questEntry);
                continue;
            }

            if (attemptedQuestEntry)
            {
                unparsedEntryCount++;
                continue;
            }

            if (TryExtractNpcPageEntry(invocation, relativePath, category, syntaxTree, out var npcPageEntry, out var attemptedNpcPage))
            {
                entries.Add(npcPageEntry);
                continue;
            }

            if (attemptedNpcPage)
            {
                unparsedEntryCount++;
                continue;
            }

            if (TryExtractStandardModeFuncEntry(invocation, relativePath, category, syntaxTree, out var standardModeEntry, out var attemptedStandardMode))
            {
                entries.Add(standardModeEntry);
                continue;
            }

            if (attemptedStandardMode)
            {
                unparsedEntryCount++;
                continue;
            }

            if (TryExtractActivityHook(invocation, relativePath, category, syntaxTree, out var hookEntry, out var attemptedActivityHook))
            {
                entries.Add(hookEntry);
                continue;
            }

            if (attemptedActivityHook)
            {
                unparsedEntryCount++;
            }
        }

        return new ActivitySourceParseResult(
            new AdminEnvirActivitySourceFileDto
            {
                RelativePath = relativePath,
                Category = category,
                EncodingName = document.EncodingName,
                Sha256 = sha256,
                SizeBytes = fileInfo.Length,
                EntryCount = entries.Count,
                SyntaxErrorCount = syntaxTree.GetDiagnostics().Count(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error),
                UnparsedEntryCount = unparsedEntryCount
            },
            entries);
    }

    private async ValueTask<AdminEnvirActivityGameplaySourceDto> BuildActivityGameplaySourceAsync(
        string envirRoot,
        string relativePath,
        CancellationToken cancellationToken)
    {
        var fullPath = ResolveRelativePath(envirRoot, relativePath);
        if (Directory.Exists(fullPath))
        {
            var files = SafeEnumerateFiles(fullPath).ToArray();
            return new AdminEnvirActivityGameplaySourceDto
            {
                RelativePath = relativePath,
                SourceKind = "玩法数据目录",
                Exists = true,
                SizeBytes = files.Sum(path => new FileInfo(path).Length),
                FileCount = files.Length,
                DataLineCount = files.Length
            };
        }

        if (!File.Exists(fullPath))
        {
            return new AdminEnvirActivityGameplaySourceDto
            {
                RelativePath = relativePath,
                SourceKind = "玩法文本",
                Exists = false
            };
        }

        var fileInfo = new FileInfo(fullPath);
        var bytes = await File.ReadAllBytesAsync(fullPath, cancellationToken).ConfigureAwait(false);
        var document = DecodeText(bytes);
        var sha256 = await ComputeSha256Async(fullPath, cancellationToken).ConfigureAwait(false);
        var lines = SplitNormalizedLines(document.Text);
        var dataLineCount = 0;
        var commentLineCount = 0;
        foreach (var line in lines)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var trimmed = line.Trim();
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                continue;
            }

            if (IsConfigurationCommentLine(trimmed) || trimmed.StartsWith("#", StringComparison.Ordinal))
            {
                commentLineCount++;
                continue;
            }

            dataLineCount++;
        }

        return new AdminEnvirActivityGameplaySourceDto
        {
            RelativePath = relativePath,
            SourceKind = "玩法文本",
            Exists = true,
            EncodingName = document.EncodingName,
            Sha256 = sha256,
            SizeBytes = fileInfo.Length,
            FileCount = 1,
            TotalLineCount = lines.Length,
            DataLineCount = dataLineCount,
            CommentLineCount = commentLineCount
        };
    }

    private static bool IsActivityScriptPath(string relativePath)
    {
        var normalized = relativePath.Replace('\\', '/');
        return normalized.StartsWith("CSharpScripts/Events/", StringComparison.OrdinalIgnoreCase)
            || normalized.StartsWith("CSharpScripts/MapQuests/", StringComparison.OrdinalIgnoreCase)
            || normalized.StartsWith("CSharpScripts/Quests/", StringComparison.OrdinalIgnoreCase)
            || normalized.StartsWith("CSharpScripts/NPCs/MapQuestDef/", StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalized, "CSharpScripts/NPCs/MarketDef/QuestNpcShops.cs", StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalized, "CSharpScripts/Root/Notice.cs", StringComparison.OrdinalIgnoreCase)
            || normalized.StartsWith("CSharpScripts/SystemScripts/00Default/", StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalized, "CSharpScripts/Values/XMasEvent.cs", StringComparison.OrdinalIgnoreCase);
    }

    private static string GetActivityScriptCategory(string relativePath)
    {
        var normalized = relativePath.Replace('\\', '/');
        if (normalized.StartsWith("CSharpScripts/Events/", StringComparison.OrdinalIgnoreCase))
        {
            return "事件脚本";
        }

        if (normalized.StartsWith("CSharpScripts/MapQuests/", StringComparison.OrdinalIgnoreCase))
        {
            return "地图任务";
        }

        if (normalized.StartsWith("CSharpScripts/Quests/", StringComparison.OrdinalIgnoreCase))
        {
            return "任务脚本";
        }

        if (normalized.StartsWith("CSharpScripts/NPCs/MapQuestDef/", StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalized, "CSharpScripts/NPCs/MarketDef/QuestNpcShops.cs", StringComparison.OrdinalIgnoreCase))
        {
            return "任务 NPC 页面";
        }

        if (string.Equals(normalized, "CSharpScripts/Root/Notice.cs", StringComparison.OrdinalIgnoreCase))
        {
            return "公告配置";
        }

        if (normalized.StartsWith("CSharpScripts/SystemScripts/00Default/", StringComparison.OrdinalIgnoreCase))
        {
            return "系统玩法 Hook";
        }

        if (normalized.StartsWith("CSharpScripts/Values/", StringComparison.OrdinalIgnoreCase))
        {
            return "玩法数据脚本";
        }

        return "玩法脚本";
    }

    private static bool TryExtractNoticeDefinition(
        ObjectCreationExpressionSyntax creation,
        string sourceFile,
        string category,
        SyntaxTree syntaxTree,
        out AdminEnvirActivityEntryDto entry)
    {
        entry = new AdminEnvirActivityEntryDto();
        var arguments = creation.ArgumentList?.Arguments;
        if (arguments is null
            || arguments.Value.Count < 2
            || !TryGetStringLiteral(arguments.Value[0].Expression, out var key)
            || !TryGetStringArrayLiterals(arguments.Value[1].Expression, out var lines))
        {
            return false;
        }

        entry = new AdminEnvirActivityEntryDto
        {
            EntryKind = "公告",
            Category = category,
            SourceFile = sourceFile,
            LineNumber = GetLineNumber(syntaxTree, creation),
            Key = key,
            Name = BuildActivityDisplayName(key),
            Value = lines.Count,
            Lines = lines,
            Summary = "公告行数 " + lines.Count,
            RawExpression = creation.ToString()
        };
        return true;
    }

    private static bool TryExtractEventNoop(
        InvocationExpressionSyntax invocation,
        string sourceFile,
        string category,
        SyntaxTree syntaxTree,
        out AdminEnvirActivityEntryDto entry)
    {
        entry = new AdminEnvirActivityEntryDto();
        if (invocation.Expression is not IdentifierNameSyntax identifier
            || !string.Equals(identifier.Identifier.ValueText, "RegisterNoop", StringComparison.Ordinal)
            || invocation.ArgumentList.Arguments.Count < 2
            || !TryGetStringLiteral(invocation.ArgumentList.Arguments[1].Expression, out var key))
        {
            return false;
        }

        entry = new AdminEnvirActivityEntryDto
        {
            EntryKind = "事件定义",
            Category = category,
            SourceFile = sourceFile,
            LineNumber = GetLineNumber(syntaxTree, invocation),
            Key = key,
            Name = BuildActivityDisplayName(key),
            Summary = "事件占位",
            RawExpression = invocation.ToString()
        };
        return true;
    }

    private static bool TryExtractEventHandler(
        InvocationExpressionSyntax invocation,
        string sourceFile,
        string category,
        SyntaxTree syntaxTree,
        out AdminEnvirActivityEntryDto entry)
    {
        entry = new AdminEnvirActivityEntryDto();
        if (invocation.Expression is not MemberAccessExpressionSyntax memberAccess
            || !string.Equals(memberAccess.Name.Identifier.ValueText, "On", StringComparison.Ordinal)
            || invocation.ArgumentList.Arguments.Count < 1
            || !TryGetStringLiteral(invocation.ArgumentList.Arguments[0].Expression, out var label)
            || !TryFindScriptEventKey(memberAccess.Expression, out var key))
        {
            return false;
        }

        entry = new AdminEnvirActivityEntryDto
        {
            EntryKind = "事件标签",
            Category = category,
            SourceFile = sourceFile,
            LineNumber = GetLineNumber(syntaxTree, invocation),
            Key = key,
            Name = BuildActivityDisplayName(key),
            Label = label,
            Summary = "事件标签 " + label,
            RawExpression = invocation.ToString()
        };
        return true;
    }

    private static bool TryFindScriptEventKey(ExpressionSyntax expression, out string key)
    {
        key = string.Empty;
        expression = UnwrapExpression(expression);
        if (expression is ObjectCreationExpressionSyntax creation
            && IsTypeName(creation.Type, "ScriptEventDefinition")
            && creation.ArgumentList?.Arguments.Count > 0
            && TryGetStringLiteral(creation.ArgumentList.Arguments[0].Expression, out key))
        {
            return true;
        }

        if (expression is InvocationExpressionSyntax invocation
            && invocation.Expression is MemberAccessExpressionSyntax memberAccess
            && string.Equals(memberAccess.Name.Identifier.ValueText, "On", StringComparison.Ordinal))
        {
            return TryFindScriptEventKey(memberAccess.Expression, out key);
        }

        return false;
    }

    private static bool TryExtractMapQuestEntry(
        InvocationExpressionSyntax invocation,
        IReadOnlyDictionary<string, string> mapQuestVariables,
        string sourceFile,
        string category,
        SyntaxTree syntaxTree,
        out AdminEnvirActivityEntryDto entry,
        out bool attempted)
    {
        entry = new AdminEnvirActivityEntryDto();
        attempted = false;
        if (invocation.Expression is not MemberAccessExpressionSyntax memberAccess
            || !string.Equals(memberAccess.Name.Identifier.ValueText, "Add", StringComparison.Ordinal)
            || memberAccess.Expression is not IdentifierNameSyntax identifier
            || !mapQuestVariables.TryGetValue(identifier.Identifier.ValueText, out var key))
        {
            return false;
        }

        attempted = true;
        var arguments = invocation.ArgumentList.Arguments;
        if (!TryGetArgumentString(arguments, "mapName", 0, out var mapName)
            || !TryGetArgumentInt(arguments, "flag", 1, out var flag)
            || !TryGetArgumentInt(arguments, "value", 2, out var value)
            || !TryGetArgumentString(arguments, "monsterName", 3, out var monsterName)
            || !TryGetArgumentString(arguments, "itemName", 4, out var itemName)
            || !TryGetArgumentString(arguments, "questScriptName", 5, out var questScriptName))
        {
            return false;
        }

        entry = new AdminEnvirActivityEntryDto
        {
            EntryKind = "地图任务",
            Category = category,
            SourceFile = sourceFile,
            LineNumber = GetLineNumber(syntaxTree, invocation),
            Key = key,
            Name = BuildActivityDisplayName(key),
            MapName = mapName,
            Flag = flag,
            Value = value,
            MonsterName = monsterName,
            ItemName = itemName,
            QuestScriptName = questScriptName,
            Summary = mapName + " / " + monsterName + " / " + questScriptName,
            RawExpression = invocation.ToString()
        };
        return true;
    }

    private static bool TryExtractQuestListEntry(
        InvocationExpressionSyntax invocation,
        IReadOnlyDictionary<string, string> questVariables,
        string sourceFile,
        string category,
        SyntaxTree syntaxTree,
        out AdminEnvirActivityEntryDto entry,
        out bool attempted)
    {
        entry = new AdminEnvirActivityEntryDto();
        attempted = false;
        if (invocation.Expression is not MemberAccessExpressionSyntax addAccess
            || !string.Equals(addAccess.Name.Identifier.ValueText, "Add", StringComparison.Ordinal)
            || addAccess.Expression is not MemberAccessExpressionSyntax listAccess
            || listAccess.Expression is not IdentifierNameSyntax questIdentifier
            || !questVariables.TryGetValue(questIdentifier.Identifier.ValueText, out var key))
        {
            return false;
        }

        var listName = listAccess.Name.Identifier.ValueText;
        var entryKind = listName switch
        {
            "CarryItems" => "任务携带物品",
            "ItemTasks" => "任务提交物品",
            "KillTasks" => "任务击杀目标",
            "FlagTasks" => "任务标记条件",
            "FixedRewards" => "任务固定奖励",
            "SelectRewards" => "任务可选奖励",
            _ => string.Empty
        };
        if (string.IsNullOrWhiteSpace(entryKind))
        {
            return false;
        }

        attempted = true;
        if (invocation.ArgumentList.Arguments.Count < 1
            || invocation.ArgumentList.Arguments[0].Expression is not ObjectCreationExpressionSyntax creation)
        {
            return false;
        }

        var arguments = creation.ArgumentList?.Arguments;
        if (arguments is null || arguments.Value.Count < 1)
        {
            return false;
        }

        var itemName = string.Empty;
        var monsterName = string.Empty;
        var message = string.Empty;
        var value = 0;
        var summary = entryKind;
        if (string.Equals(entryKind, "任务击杀目标", StringComparison.OrdinalIgnoreCase))
        {
            if (!TryGetStringLiteral(arguments.Value[0].Expression, out monsterName))
            {
                return false;
            }

            _ = TryGetArgumentInt(arguments.Value, "count", 1, out value);
            _ = TryGetArgumentString(arguments.Value, "message", 2, out message);
            summary = monsterName + " x" + Math.Max(1, value) + FormatActivityMessageSummary(message);
        }
        else if (string.Equals(entryKind, "任务标记条件", StringComparison.OrdinalIgnoreCase))
        {
            if (!TryGetIntLiteral(arguments.Value[0].Expression, out value))
            {
                return false;
            }

            _ = TryGetArgumentString(arguments.Value, "message", 1, out message);
            summary = "标记 " + value + FormatActivityMessageSummary(message);
        }
        else
        {
            if (!TryGetStringLiteral(arguments.Value[0].Expression, out itemName))
            {
                return false;
            }

            _ = TryGetArgumentInt(arguments.Value, "count", 1, out value);
            _ = TryGetArgumentString(arguments.Value, "message", 2, out message);
            summary = itemName + " x" + Math.Max(1, value) + FormatActivityMessageSummary(message);
        }

        entry = new AdminEnvirActivityEntryDto
        {
            EntryKind = entryKind,
            Category = category,
            SourceFile = sourceFile,
            LineNumber = GetLineNumber(syntaxTree, invocation),
            Key = key,
            Name = BuildActivityDisplayName(key),
            Flag = string.Equals(entryKind, "任务标记条件", StringComparison.OrdinalIgnoreCase) ? value : 0,
            MonsterName = monsterName,
            ItemName = itemName,
            Value = string.Equals(entryKind, "任务标记条件", StringComparison.OrdinalIgnoreCase) ? 0 : value,
            Message = message,
            Summary = summary,
            RawExpression = invocation.ToString()
        };
        return true;
    }

    private static bool TryExtractActivityHook(
        InvocationExpressionSyntax invocation,
        string sourceFile,
        string category,
        SyntaxTree syntaxTree,
        out AdminEnvirActivityEntryDto entry,
        out bool attempted)
    {
        entry = new AdminEnvirActivityEntryDto();
        attempted = false;
        if (invocation.Expression is not MemberAccessExpressionSyntax memberAccess
            || memberAccess.Expression is not IdentifierNameSyntax registryIdentifier
            || !string.Equals(registryIdentifier.Identifier.ValueText, "registry", StringComparison.Ordinal))
        {
            return false;
        }

        var methodName = memberAccess.Name.Identifier.ValueText;
        if (!methodName.StartsWith("RegisterOn", StringComparison.Ordinal))
        {
            return false;
        }

        attempted = true;
        var arguments = invocation.ArgumentList.Arguments;
        if (arguments.Count == 0)
        {
            return false;
        }

        int? hookIndex = null;
        ExpressionSyntax hookExpression;
        if (arguments.Count > 1)
        {
            if (!TryGetIntLiteral(arguments[0].Expression, out var parsedHookIndex))
            {
                return false;
            }

            hookIndex = parsedHookIndex;
            hookExpression = arguments[1].Expression;
        }
        else
        {
            hookExpression = arguments[0].Expression;
        }

        if (!IsActivityHookMethodGroupExpression(hookExpression))
        {
            return false;
        }

        var entryKind = GetActivityHookEntryKind(methodName);
        var hookRegistrationKey = hookIndex.HasValue ? hookIndex.Value.ToString(CultureInfo.InvariantCulture) : string.Empty;
        var hookName = BuildActivityExpressionPreview(hookExpression, 120);
        entry = new AdminEnvirActivityEntryDto
        {
            EntryKind = entryKind,
            Category = category,
            SourceFile = sourceFile,
            LineNumber = GetLineNumber(syntaxTree, invocation),
            Key = methodName,
            Name = string.IsNullOrWhiteSpace(hookRegistrationKey) ? hookName : hookRegistrationKey,
            TimerIndex = hookIndex,
            HookRegistrationKey = hookRegistrationKey,
            HookName = hookName,
            Summary = hookIndex.HasValue ? "编号 " + hookIndex.Value + " -> " + hookName : hookName,
            RawExpression = invocation.ToString()
        };
        return true;
    }

    private static bool TryExtractStandardModeFuncEntry(
        InvocationExpressionSyntax invocation,
        string sourceFile,
        string category,
        SyntaxTree syntaxTree,
        out AdminEnvirActivityEntryDto entry,
        out bool attempted)
    {
        entry = new AdminEnvirActivityEntryDto();
        attempted = false;
        if (invocation.Expression is not MemberAccessExpressionSyntax memberAccess
            || memberAccess.Expression is not IdentifierNameSyntax registryIdentifier
            || !string.Equals(registryIdentifier.Identifier.ValueText, "registry", StringComparison.Ordinal)
            || !string.Equals(memberAccess.Name.Identifier.ValueText, "RegisterOnPlayerStdModeFunc", StringComparison.Ordinal))
        {
            return false;
        }

        attempted = true;
        var arguments = invocation.ArgumentList.Arguments;
        if (arguments.Count < 2)
        {
            return false;
        }

        var hookRegistrationKey = BuildActivityExpressionPreview(arguments[0].Expression, 80);
        if (string.IsNullOrWhiteSpace(hookRegistrationKey))
        {
            return false;
        }

        var hookName = BuildActivityExpressionPreview(arguments[1].Expression, 120);
        entry = new AdminEnvirActivityEntryDto
        {
            EntryKind = "标准函数 Hook",
            Category = category,
            SourceFile = sourceFile,
            LineNumber = GetLineNumber(syntaxTree, invocation),
            Key = memberAccess.Name.Identifier.ValueText,
            Name = BuildActivityDisplayName(hookRegistrationKey),
            HookRegistrationKey = hookRegistrationKey,
            HookName = hookName,
            Summary = hookRegistrationKey + " -> " + hookName,
            RawExpression = invocation.ToString()
        };
        return true;
    }

    private static bool TryExtractNpcPageEntry(
        InvocationExpressionSyntax invocation,
        string sourceFile,
        string category,
        SyntaxTree syntaxTree,
        out AdminEnvirActivityEntryDto entry,
        out bool attempted)
    {
        entry = new AdminEnvirActivityEntryDto();
        attempted = false;
        if (invocation.Expression is not MemberAccessExpressionSyntax memberAccess
            || !string.Equals(memberAccess.Name.Identifier.ValueText, "Page", StringComparison.Ordinal)
            || invocation.ArgumentList.Arguments.Count < 2)
        {
            return false;
        }

        attempted = true;
        var pageKey = BuildActivityExpressionPreview(invocation.ArgumentList.Arguments[0].Expression, 80);
        var pageHandler = BuildActivityExpressionPreview(invocation.ArgumentList.Arguments[1].Expression, 120);
        if (string.IsNullOrWhiteSpace(pageKey) || string.IsNullOrWhiteSpace(pageHandler))
        {
            return false;
        }

        entry = new AdminEnvirActivityEntryDto
        {
            EntryKind = "NPC 页面",
            Category = category,
            SourceFile = sourceFile,
            LineNumber = GetLineNumber(syntaxTree, invocation),
            Key = BuildActivityExpressionPreview(memberAccess.Expression, 120),
            Name = BuildActivityDisplayName(pageKey),
            HookRegistrationKey = pageKey,
            HookName = pageHandler,
            Summary = pageKey + " -> " + pageHandler,
            RawExpression = invocation.ToString()
        };
        return true;
    }

    private static string GetActivityHookEntryKind(string methodName)
    {
        return methodName switch
        {
            "RegisterOnPlayerTimer" => "定时器",
            "RegisterOnPlayerAcceptQuest" => "接取任务 Hook",
            "RegisterOnPlayerFinishQuest" => "完成任务 Hook",
            "RegisterOnPlayerUseItem" => "使用物品 Hook",
            "RegisterOnPlayerStdModeFunc" => "标准函数 Hook",
            _ => "系统 Hook"
        };
    }

    private static bool IsActivityHookMethodGroupExpression(ExpressionSyntax expression)
    {
        expression = UnwrapExpression(expression);
        return expression is IdentifierNameSyntax or MemberAccessExpressionSyntax;
    }

    private static string BuildActivityExpressionPreview(ExpressionSyntax expression, int maxLength)
    {
        expression = UnwrapExpression(expression);
        if (TryGetStringLiteral(expression, out var stringValue))
        {
            return stringValue;
        }

        if (TryGetIntLiteral(expression, out var intValue))
        {
            return intValue.ToString(CultureInfo.InvariantCulture);
        }

        var preview = expression.NormalizeWhitespace().ToString().Trim();
        preview = preview.Replace("\r\n", " ", StringComparison.Ordinal)
            .Replace("\r", " ", StringComparison.Ordinal)
            .Replace("\n", " ", StringComparison.Ordinal);
        while (preview.Contains("  ", StringComparison.Ordinal))
        {
            preview = preview.Replace("  ", " ", StringComparison.Ordinal);
        }

        if (preview.Length > maxLength)
        {
            preview = preview[..Math.Max(0, maxLength - 3)].TrimEnd() + "...";
        }

        return preview;
    }

    private static bool TryGetArgumentString(
        SeparatedSyntaxList<ArgumentSyntax> arguments,
        string name,
        int index,
        out string value)
    {
        value = string.Empty;
        var expression = FindArgumentExpression(arguments, name, index);
        return expression is not null && TryGetStringLiteral(expression, out value);
    }

    private static bool TryGetArgumentInt(
        SeparatedSyntaxList<ArgumentSyntax> arguments,
        string name,
        int index,
        out int value)
    {
        value = 0;
        var expression = FindArgumentExpression(arguments, name, index);
        return expression is not null && TryGetIntLiteral(expression, out value);
    }

    private static ExpressionSyntax? FindArgumentExpression(
        SeparatedSyntaxList<ArgumentSyntax> arguments,
        string name,
        int index)
    {
        var named = arguments.FirstOrDefault(argument => string.Equals(argument.NameColon?.Name.Identifier.ValueText, name, StringComparison.Ordinal));
        if (named is not null)
        {
            return named.Expression;
        }

        return index >= 0 && index < arguments.Count ? arguments[index].Expression : null;
    }

    private static string BuildActivityDisplayName(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return string.Empty;
        }

        foreach (var prefix in new[] { "Events/", "MapQuests/", "Quests/" })
        {
            if (key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return key[prefix.Length..];
            }
        }

        return key;
    }

    private static string FormatActivityMessageSummary(string message)
    {
        return string.IsNullOrWhiteSpace(message) ? string.Empty : " / " + message.Trim();
    }

    private static IReadOnlyList<string> BuildActivityConfigurationWarnings(
        IReadOnlyList<AdminEnvirActivitySourceFileDto> sourceFiles,
        IReadOnlyList<AdminEnvirActivityEntryDto> entries,
        IReadOnlyList<AdminEnvirActivityGameplaySourceDto> gameplaySources)
    {
        var warnings = new List<string>();
        if (sourceFiles.Count == 0)
        {
            warnings.Add("未发现活动与玩法 C# 运行脚本来源，暂时只能展示玩法文本源。");
        }

        var syntaxErrorCount = sourceFiles.Sum(file => file.SyntaxErrorCount);
        if (syntaxErrorCount > 0)
        {
            warnings.Add("检测到 " + syntaxErrorCount + " 个活动/玩法脚本语法错误，当前列表仅展示可解析部分。");
        }

        var unparsedEntryCount = sourceFiles.Sum(file => file.UnparsedEntryCount);
        if (unparsedEntryCount > 0)
        {
            warnings.Add("检测到 " + unparsedEntryCount + " 个活动/玩法表达式暂未归类，当前只读保留，后续编辑器接入前需逐类确认。");
        }

        if (sourceFiles.Count > 0 && entries.Count == 0)
        {
            warnings.Add("已发现活动/玩法脚本，但未解析到事件、任务、Hook 或 NPC 页面定义，请检查生成格式。");
        }

        var missingGameplaySources = gameplaySources.Count(source => !source.Exists);
        if (missingGameplaySources > 0)
        {
            warnings.Add("玩法文本源有 " + missingGameplaySources + " 个当前不存在，列表已按缺失展示。");
        }

        return warnings;
    }

    private static DiffStats BuildDiffStats(string oldText, string newText)
    {
        var oldLines = SplitNormalizedLines(oldText);
        var newLines = SplitNormalizedLines(newText);
        var changed = 0;
        var max = Math.Max(oldLines.Length, newLines.Length);
        var firstDifferences = new List<int>();
        for (var i = 0; i < max; i++)
        {
            var oldLine = i < oldLines.Length ? oldLines[i] : string.Empty;
            var newLine = i < newLines.Length ? newLines[i] : string.Empty;
            if (!string.Equals(oldLine, newLine, StringComparison.Ordinal))
            {
                changed++;
                if (firstDifferences.Count < 10)
                {
                    firstDifferences.Add(i + 1);
                }
            }
        }

        var summary = "ChangedLines=" + changed
            + "; OldLines=" + oldLines.Length
            + "; NewLines=" + newLines.Length
            + "; FirstDiffLines=" + string.Join(",", firstDifferences);
        return new DiffStats(oldLines.Length, newLines.Length, changed, firstDifferences, summary);
    }

    private static string[] SplitNormalizedLines(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return Array.Empty<string>();
        }

        return text
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace("\r", "\n", StringComparison.Ordinal)
            .Split('\n');
    }

    private static int CountLines(string text)
    {
        return SplitNormalizedLines(text).Length;
    }

    private static string DetectNewLineKind(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return "None";
        }

        if (text.Contains("\r\n", StringComparison.Ordinal))
        {
            return "CRLF";
        }

        if (text.Contains('\n'))
        {
            return "LF";
        }

        return text.Contains('\r') ? "CR" : "None";
    }

    private static string NormalizeNewLinesForWrite(string text, string newLineKind)
    {
        var normalized = (text ?? string.Empty)
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace("\r", "\n", StringComparison.Ordinal);
        return newLineKind switch
        {
            "CRLF" => normalized.Replace("\n", "\r\n", StringComparison.Ordinal),
            "CR" => normalized.Replace("\n", "\r", StringComparison.Ordinal),
            _ => normalized
        };
    }

    private static Encoding GetEncodingForWrite(string encodingName)
    {
        return encodingName switch
        {
            "UTF-8 BOM" => new UTF8Encoding(encoderShouldEmitUTF8Identifier: true),
            "GB18030" => SystemModule.LegacyProtocolEncoding.Gb18030,
            _ => new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)
        };
    }

    private static string BuildTextSnapshot(string relativePath, string encodingName, string newLineKind, int lineCount, string sha256)
    {
        return JsonSerializer.Serialize(new
        {
            RelativePath = relativePath,
            EncodingName = encodingName,
            NewLineKind = newLineKind,
            LineCount = lineCount,
            Sha256 = sha256
        }, JsonOptions);
    }

    private static string BuildResourceSnapshot(AdminEnvirFileDto file, string sha256, bool exists)
    {
        return JsonSerializer.Serialize(new
        {
            file.RelativePath,
            file.DisplayName,
            file.AssetKind,
            file.ManagedScope,
            file.AccessMode,
            file.SizeBytes,
            file.LastModifiedUtc,
            Sha256 = sha256,
            Exists = exists
        }, JsonOptions);
    }

    private static string BuildDeletedResourceSnapshot(AdminEnvirFileDto file, string backupPath)
    {
        return JsonSerializer.Serialize(new
        {
            file.RelativePath,
            file.DisplayName,
            file.AssetKind,
            Exists = false,
            BackupPath = backupPath
        }, JsonOptions);
    }

    private string GetExistingEnvirRoot()
    {
        var envirRoot = GetEnvirRoot();
        if (!Directory.Exists(envirRoot))
        {
            throw new DirectoryNotFoundException("未发现 Build/Mir200/Envir 运行配置目录。");
        }

        return envirRoot;
    }

    private string GetEnvirRoot()
    {
        return Path.Combine(options.BuildRoot, "Mir200", "Envir");
    }

    private static string ResolveRelativePath(string envirRoot, string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            throw new ArgumentException("Envir 文件路径不能为空。", nameof(relativePath));
        }

        var normalized = relativePath
            .Replace('/', Path.DirectorySeparatorChar)
            .Replace('\\', Path.DirectorySeparatorChar)
            .Trim();
        while (normalized.StartsWith(Path.DirectorySeparatorChar))
        {
            normalized = normalized[1..];
        }

        return AdminPathGuard.RequirePathUnderRoot(envirRoot, Path.Combine(envirRoot, normalized));
    }

    private static IReadOnlyList<string> BuildOverviewWarnings(IReadOnlyList<AdminEnvirFileDto> files)
    {
        var warnings = new List<string>();
        if (files.Any(file => string.Equals(file.ManagedScope, "历史备份", StringComparison.OrdinalIgnoreCase)))
        {
            warnings.Add("检测到旧文本备份目录，已纳入只读列表，不作为运营配置编辑对象。");
        }

        if (files.Any(file => IsBinaryExtension(file.Extension)))
        {
            warnings.Add("检测到数据库或二进制文件，当前仅展示元数据，不开放在线编辑。");
        }

        if (files.Any(file => string.Equals(file.Extension, ".cs", StringComparison.OrdinalIgnoreCase)))
        {
            warnings.Add("C# 运行脚本已纳入受管范围，受管脚本保存前会执行语法校验、备份、弹框提示和记录；热更发布仍需后续接入。");
        }

        return warnings;
    }

    private static string GetTypeLabel(string relativePath, string extension)
    {
        if (string.Equals(extension, ".cs", StringComparison.OrdinalIgnoreCase))
        {
            return "C# 运行脚本";
        }

        if (string.Equals(extension, ".txt", StringComparison.OrdinalIgnoreCase))
        {
            return KnownStructuredFiles.Contains(Path.GetFileName(relativePath)) ? "结构化文本配置" : "文本配置";
        }

        if (string.Equals(extension, ".json", StringComparison.OrdinalIgnoreCase))
        {
            return "JSON 列表";
        }

        if (string.Equals(extension, ".md", StringComparison.OrdinalIgnoreCase))
        {
            return "说明文档";
        }

        if (IsBinaryExtension(extension))
        {
            return "数据文件";
        }

        return string.IsNullOrWhiteSpace(extension) ? "其他资源" : extension.TrimStart('.').ToUpperInvariant() + " 资源";
    }

    private static string GetAssetKind(string relativePath, string extension)
    {
        var fileName = Path.GetFileName(relativePath);
        var topDirectory = GetTopDirectory(relativePath);
        if (IsReadOnlyDirectory(topDirectory))
        {
            return topDirectory switch
            {
                "_LegacyTxtBackup" => "旧文本备份",
                "UserData" => "运行数据",
                _ => "运行列表"
            };
        }

        if (string.Equals(topDirectory, "CSharpScripts", StringComparison.OrdinalIgnoreCase)
            || string.Equals(extension, ".cs", StringComparison.OrdinalIgnoreCase))
        {
            return "C# 运行脚本";
        }

        if (string.Equals(topDirectory, "RobotIni", StringComparison.OrdinalIgnoreCase))
        {
            return "假人模板配置";
        }

        if (string.Equals(topDirectory, "QuestDiary", StringComparison.OrdinalIgnoreCase))
        {
            return "任务与活动配置";
        }

        return fileName switch
        {
            "MapInfo.txt" or "MiniMap.txt" or "DisableMoveMap.txt" => "地图配置",
            "MapEvent.txt" => "地图事件配置",
            "MonGen.txt" or "MonSpAbilList.txt" or "MonAttackTrigger.txt" or "NoClearMonList.txt" => "怪物配置",
            "Npcs.txt" or "MerChant.txt" or "Merchant.txt" or "GuardList.txt" => "NPC 与商人配置",
            "HintItemList.txt" => "物品提示配置",
            "GuildRankNameFilter.txt" => "行会配置",
            "StartPoint.txt" => "出生点配置",
            "Robot.txt" or "AutoLogin.txt" or "BotNoAttackList.txt" or "BotAutoWearEquipments.txt" => "假人配置",
            "ShopItemList.txt" or "SaleItemList.txt" or "MakeItem.txt" or "CheckItemList.txt" or "DigItemList.txt" or "PickItemRule.txt" => "物品与掉落配置",
            _ when IsBinaryExtension(extension) => "运行数据文件",
            _ when string.Equals(extension, ".txt", StringComparison.OrdinalIgnoreCase) => "运营文本配置",
            _ when string.Equals(extension, ".json", StringComparison.OrdinalIgnoreCase) => "运行列表",
            _ => "Envir 资源"
        };
    }

    private static string GetFileScope(string relativePath)
    {
        var topDirectory = GetTopDirectory(relativePath);
        if (string.IsNullOrWhiteSpace(topDirectory))
        {
            return "Envir 根目录";
        }

        return topDirectory switch
        {
            "CSharpScripts" => "C# 运行脚本",
            "RobotIni" => "假人模板",
            "QuestDiary" => "任务与活动配置",
            "_LegacyTxtBackup" => "历史备份",
            "CSharpRuntimeState" or "PendingSaveJournal" or "PendingSellOffSnapshotJournal" or "UserData" => "运行列表",
            _ => "Envir 子目录"
        };
    }

    private static string GetDirectoryScope(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return "Envir 全目录";
        }

        return GetDirectoryTopSegment(relativePath) switch
        {
            "CSharpScripts" => "C# 运行脚本",
            "RobotIni" => "假人模板",
            "QuestDiary" => "任务与活动配置",
            "_LegacyTxtBackup" => "历史备份",
            "CSharpRuntimeState" or "PendingSaveJournal" or "PendingSellOffSnapshotJournal" or "UserData" => "运行列表",
            _ => "Envir 子目录"
        };
    }

    private static string GetFileAccessMode(string relativePath, string extension, bool isEditableCandidate)
    {
        var topDirectory = GetTopDirectory(relativePath);
        if (IsReadOnlyDirectory(topDirectory))
        {
            return "只读";
        }

        if (IsBinaryExtension(extension))
        {
            return "只读";
        }

        return isEditableCandidate ? "可维护候选" : "只读";
    }

    private static string GetDirectoryAccessMode(string relativePath)
    {
        var topDirectory = GetDirectoryTopSegment(relativePath);
        return IsReadOnlyDirectory(topDirectory) ? "只读" : "受管范围";
    }

    private static string GetEncodingRisk(string relativePath, string extension, bool isEditableCandidate)
    {
        if (IsBinaryExtension(extension))
        {
            return "二进制";
        }

        if (string.Equals(extension, ".cs", StringComparison.OrdinalIgnoreCase))
        {
            return "保存前语法校验";
        }

        if (string.Equals(extension, ".txt", StringComparison.OrdinalIgnoreCase))
        {
            return "需保持原编码";
        }

        if (string.Equals(extension, ".json", StringComparison.OrdinalIgnoreCase))
        {
            return IsReadOnlyDirectory(GetTopDirectory(relativePath)) ? "只读列表" : "需 JSON 校验";
        }

        return isEditableCandidate ? "需格式校验" : "常规只读";
    }

    private static string GetFileNotes(string relativePath, string extension, bool isEditableCandidate)
    {
        var topDirectory = GetTopDirectory(relativePath);
        if (string.Equals(topDirectory, "_LegacyTxtBackup", StringComparison.OrdinalIgnoreCase))
        {
            return "旧脚本文本备份，仅用于回看。";
        }

        if (IsReadOnlyDirectory(topDirectory))
        {
            return "运行状态或历史数据，只读展示。";
        }

        if (IsBinaryExtension(extension))
        {
            return "数据文件只展示大小、时间和版本摘要。";
        }

        if (isEditableCandidate)
        {
            return string.Equals(extension, ".cs", StringComparison.OrdinalIgnoreCase)
                && string.Equals(GetTopDirectory(relativePath), "CSharpScripts", StringComparison.OrdinalIgnoreCase)
                ? "受管 C# 运行脚本，保存前必须通过语法校验、备份、弹框提示并记录记录；热更发布尚未开放。"
                : "写入必须先备份、校验并记录记录。";
        }

        return "当前仅纳入资源列表。";
    }

    private static bool IsReadOnlyDirectory(string topDirectory)
    {
        return ReadOnlyTopDirectories.Contains(topDirectory);
    }

    private static bool IsTextExtension(string extension)
    {
        return TextExtensions.Contains(extension);
    }

    private static bool IsBinaryExtension(string extension)
    {
        return BinaryExtensions.Contains(extension);
    }

    private static string GetTopDirectory(string relativePath)
    {
        var normalized = (relativePath ?? string.Empty).Replace('\\', '/').Trim('/');
        var index = normalized.IndexOf('/', StringComparison.Ordinal);
        return index < 0 ? string.Empty : normalized[..index];
    }

    private static string GetDirectoryTopSegment(string relativePath)
    {
        var normalized = (relativePath ?? string.Empty).Replace('\\', '/').Trim('/');
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return string.Empty;
        }

        var index = normalized.IndexOf('/', StringComparison.Ordinal);
        return index < 0 ? normalized : normalized[..index];
    }

    private static bool IsFileInDirectorySubtree(string directoryRelativePath, string fileDirectoryPath)
    {
        if (string.IsNullOrWhiteSpace(directoryRelativePath))
        {
            return true;
        }

        return string.Equals(directoryRelativePath, fileDirectoryPath, StringComparison.OrdinalIgnoreCase)
            || fileDirectoryPath.StartsWith(directoryRelativePath + "/", StringComparison.OrdinalIgnoreCase);
    }

    private static string ToRelativePath(string root, string fullPath)
    {
        var relative = Path.GetRelativePath(root, fullPath).Replace('\\', '/');
        return string.Equals(relative, ".", StringComparison.Ordinal) ? string.Empty : relative;
    }

    private static string[] SplitLines(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return Array.Empty<string>();
        }

        return text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
    }

    private static (string Text, string EncodingName) DecodeText(byte[] bytes)
    {
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
        {
            return (Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3), "UTF-8 BOM");
        }

        try
        {
            var utf8Strict = new UTF8Encoding(false, true);
            return (utf8Strict.GetString(bytes), "UTF-8");
        }
        catch (DecoderFallbackException)
        {
            return (SystemModule.LegacyProtocolEncoding.Gb18030.GetString(bytes), "GB18030");
        }
    }

    private static async ValueTask<string> ComputeSha256Async(string path, CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(path);
        var hash = await SHA256.HashDataAsync(stream, cancellationToken).ConfigureAwait(false);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static string BuildNpcConfigurationFingerprint(string envirRoot, CancellationToken cancellationToken)
    {
        var files = new List<(string Label, string FullPath)>
        {
            ("Npcs.txt", ResolveRelativePath(envirRoot, "Npcs.txt")),
            ("Merchant.txt", ResolveRelativePath(envirRoot, "Merchant.txt"))
        };
        var scriptRoot = Path.Combine(envirRoot, "CSharpScripts");
        files.AddRange(SafeEnumerateFiles(scriptRoot)
            .Where(path => string.Equals(Path.GetExtension(path), ".cs", StringComparison.OrdinalIgnoreCase))
            .Select(path => (ToRelativePath(envirRoot, path), path)));
        return BuildConfigurationFingerprint(files, cancellationToken);
    }

    private string BuildMonsterConfigurationFingerprint(string envirRoot, CancellationToken cancellationToken)
    {
        var files = new List<(string Label, string FullPath)>
        {
            ("MapInfo.txt", ResolveRelativePath(envirRoot, "MapInfo.txt")),
            ("MonGen.txt", ResolveRelativePath(envirRoot, "MonGen.txt"))
        };
        var monGenRoot = ResolveRelativePath(envirRoot, "MonGen");
        files.AddRange(SafeEnumerateFiles(monGenRoot)
            .Select(path => (ToRelativePath(envirRoot, path), path)));
        var mapRoot = Path.Combine(options.BuildRoot, "Mir200", "Map");
        files.AddRange(SafeEnumerateFiles(mapRoot)
            .Where(path => string.Equals(Path.GetExtension(path), ".map", StringComparison.OrdinalIgnoreCase))
            .Select(path => ("Map/" + Path.GetFileName(path), path)));
        return BuildConfigurationFingerprint(files, cancellationToken);
    }

    private static string BuildDropConfigurationFingerprint(string envirRoot, CancellationToken cancellationToken)
    {
        var files = new List<(string Label, string FullPath)>();
        var dropsRoot = ResolveRelativePath(envirRoot, "CSharpScripts/Drops");
        files.AddRange(SafeEnumerateFiles(dropsRoot)
            .Where(path => string.Equals(Path.GetExtension(path), ".cs", StringComparison.OrdinalIgnoreCase))
            .Select(path => (ToRelativePath(envirRoot, path), path)));
        files.AddRange(DropItemConfigSourcePaths.Select(relativePath => (relativePath, ResolveRelativePath(envirRoot, relativePath))));
        return BuildConfigurationFingerprint(files, cancellationToken);
    }

    private static int GetConfigurationParseParallelism()
    {
        return Math.Clamp(Environment.ProcessorCount - 1, 1, 6);
    }

    private static string BuildConfigurationFingerprint(
        IEnumerable<(string Label, string FullPath)> files,
        CancellationToken cancellationToken)
    {
        var builder = new StringBuilder();
        foreach (var file in files
            .GroupBy(file => file.Label, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .OrderBy(file => file.Label, StringComparer.OrdinalIgnoreCase))
        {
            cancellationToken.ThrowIfCancellationRequested();
            AppendFileFingerprint(builder, file.Label, file.FullPath);
        }

        return ComputeSha256(Encoding.UTF8.GetBytes(builder.ToString()));
    }

    private static void AppendFileFingerprint(StringBuilder builder, string label, string fullPath)
    {
        builder.Append(label.Replace('\\', '/')).Append('|');
        try
        {
            var fileInfo = new FileInfo(fullPath);
            if (!fileInfo.Exists)
            {
                builder.Append("missing");
            }
            else
            {
                builder
                    .Append(fileInfo.Length.ToString(CultureInfo.InvariantCulture))
                    .Append('|')
                    .Append(fileInfo.LastWriteTimeUtc.Ticks.ToString(CultureInfo.InvariantCulture));
            }
        }
        catch (IOException)
        {
            builder.Append("io-error");
        }
        catch (UnauthorizedAccessException)
        {
            builder.Append("access-denied");
        }

        builder.AppendLine();
    }

    private static IEnumerable<string> SafeEnumerateFiles(string directory)
    {
        string[] files;
        try
        {
            files = Directory.GetFiles(directory);
        }
        catch (IOException)
        {
            yield break;
        }
        catch (UnauthorizedAccessException)
        {
            yield break;
        }

        foreach (var file in files)
        {
            yield return file;
        }

        foreach (var child in SafeEnumerateDirectories(directory))
        {
            foreach (var file in SafeEnumerateFiles(child))
            {
                yield return file;
            }
        }
    }

    private static IEnumerable<string> SafeEnumerateDirectories(string directory)
    {
        string[] directories;
        try
        {
            directories = Directory.GetDirectories(directory);
        }
        catch (IOException)
        {
            yield break;
        }
        catch (UnauthorizedAccessException)
        {
            yield break;
        }

        foreach (var child in directories)
        {
            yield return child;
            foreach (var nested in SafeEnumerateDirectories(child))
            {
                yield return nested;
            }
        }
    }

    private sealed record DiffStats(
        int OldLineCount,
        int NewLineCount,
        int ChangedLineCount,
        IReadOnlyList<int> FirstDiffLines,
        string Summary);

    private sealed record ScriptValidationStats(
        string Status,
        int ErrorCount,
        IReadOnlyList<string> Messages)
    {
        public bool HasErrors => ErrorCount > 0;
    }

    private delegate bool NpcLineParser(
        string trimmedLine,
        string sourceFile,
        string sourceKind,
        int lineNumber,
        out AdminEnvirNpcEntryDto npc);

    private sealed record NpcSourceParseResult(
        AdminEnvirNpcSourceFileDto SourceFile,
        IReadOnlyList<AdminEnvirNpcEntryDto> Npcs);

    private sealed record NpcScriptIndex(
        IReadOnlyDictionary<string, NpcScriptLinkMatch> Registrations,
        IReadOnlyDictionary<string, NpcScriptLinkMatch> References);

    private sealed record AdminEnvirConfigurationCache<T>(string Fingerprint, T Value);

    private sealed record NpcScriptLinkMatch(
        string SourceFile,
        int LineNumber,
        string Evidence);

    private sealed record MonsterSourceParseResult(
        AdminEnvirMonsterSourceFileDto SourceFile,
        IReadOnlyList<AdminEnvirMonsterSpawnDto> Spawns,
        IReadOnlyList<string> LoadGenReferences);

    private sealed record MonsterMapBoundaryInfo(
        bool Exists,
        int Width,
        int Height,
        string SizeSource,
        string TemplateCode);

    private sealed record MonsterAttackTriggerSourceParseResult(
        AdminEnvirMonsterAbilitySourceFileDto SourceFile,
        IReadOnlyList<AdminEnvirMonsterAttackTriggerEntryDto> Entries);

    private sealed record MonsterSpecialAbilitySourceParseResult(
        AdminEnvirMonsterAbilitySourceFileDto SourceFile,
        IReadOnlyList<AdminEnvirMonsterSpecialAbilityEntryDto> Entries);

    private sealed record DropSourceParseResult(
        AdminEnvirDropSourceFileDto SourceFile,
        IReadOnlyList<DropTableReference> Tables,
        IReadOnlyList<AdminEnvirDropEntryDto> Entries);

    private sealed record ActivitySourceParseResult(
        AdminEnvirActivitySourceFileDto SourceFile,
        IReadOnlyList<AdminEnvirActivityEntryDto> Entries);

    private sealed record DropTableReference(
        string TableKey,
        string SourceFile,
        int LineNumber);
}
