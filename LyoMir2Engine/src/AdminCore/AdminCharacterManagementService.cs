using System.Data.Common;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AdminContracts;
using Microsoft.Data.Sqlite;
using MySqlConnector;
using SystemModule;

namespace AdminCore;

public sealed class AdminCharacterManagementService : IAdminCharacterManagementService
{
    private const int DefaultTake = 50;
    private const int MaxTake = 200;
    private const int DefaultRecoveryPackageTake = 10;
    private const int MaxRecoveryPackageTake = 50;
    private const int DefaultLeaderboardTake = 100;
    private const int MaxLeaderboardTake = 200;
    private const int MaxItemRows = 400;
    private const long MaxCurrencyValue = 2_000_000_000L;
    private const int MaxAbilityPointValue = 2_000_000;
    private const int MaxAbilityStatValue = 200_000;
    private const long MaxAbilityExperienceValue = 9_000_000_000_000L;
    private const string CharacterTableName = "TBL_CHARACTER";
    private const string AbilityTableName = "TBL_CHARACTER_ABLITY";
    private const string BackpackTableName = "TBL_ITEM";
    private const string WarehouseTableName = "TBL_Storages";
    private const string StdItemsTableName = "TBL_StdItems";
    private const string DefaultSqliteConnectionString = "Data Source=..\\Mir2.db;Cache=Shared;Mode=ReadWriteCreate;";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly CharacterBackupTablePlan[] BackupTables =
    [
        new(CharacterTableName, "Id"),
        new(AbilityTableName, "FLD_PlayerId"),
        new(BackpackTableName, "FLD_PLAYERID"),
        new(WarehouseTableName, "FLD_PLAYERID")
    ];
    private static readonly CharacterLeaderboardBoardSpec[] LeaderboardBoards =
    [
        new(
            "Level",
            "等级榜",
            "等级",
            "按转生次数、等级和经验从高到低查看角色库正常角色。",
            ["FLD_Level", "FLD_ReLevel"],
            [],
            "IFNULL(c.FLD_Level,0)",
            "IFNULL(c.FLD_ReLevel,0) DESC, IFNULL(c.FLD_Level,0) DESC",
            true),
        new(
            "ReLevel",
            "转生榜",
            "转生",
            "按转生次数从高到低查看角色库正常角色。",
            ["FLD_ReLevel", "FLD_Level"],
            [],
            "IFNULL(c.FLD_ReLevel,0)",
            "IFNULL(c.FLD_ReLevel,0) DESC, IFNULL(c.FLD_Level,0) DESC",
            true),
        new(
            "Experience",
            "经验榜",
            "经验",
            "按角色属性资料中的当前经验从高到低查看正常角色。",
            ["FLD_Level", "FLD_ReLevel"],
            ["FLD_Exp"],
            "IFNULL(a.FLD_Exp,0)",
            "IFNULL(a.FLD_Exp,0) DESC, IFNULL(c.FLD_ReLevel,0) DESC, IFNULL(c.FLD_Level,0) DESC",
            false),
        new(
            "Gold",
            "金币榜",
            "金币",
            "按角色主档金币从高到低查看正常角色。",
            ["FLD_Gold"],
            [],
            "IFNULL(c.FLD_Gold,0)",
            "IFNULL(c.FLD_Gold,0) DESC",
            false),
        new(
            "GameGold",
            "元宝榜",
            "元宝",
            "按角色主档元宝从高到低查看正常角色。",
            ["FLD_GameGold"],
            [],
            "IFNULL(c.FLD_GameGold,0)",
            "IFNULL(c.FLD_GameGold,0) DESC",
            false),
        new(
            "GamePoint",
            "积分榜",
            "积分",
            "按角色主档积分从高到低查看正常角色。",
            ["FLD_GamePoint"],
            [],
            "IFNULL(c.FLD_GamePoint,0)",
            "IFNULL(c.FLD_GamePoint,0) DESC",
            false),
        new(
            "PkPoint",
            "PK 值榜",
            "PK 值",
            "按角色主档 PK 值从高到低查看正常角色。",
            ["FLD_PkPoint"],
            [],
            "IFNULL(c.FLD_PkPoint,0)",
            "IFNULL(c.FLD_PkPoint,0) DESC",
            false)
    ];

    private readonly AdminProjectOptions options;
    private readonly IAdminAuditSink auditSink;

    public AdminCharacterManagementService(AdminProjectOptions options, IAdminAuditSink auditSink)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
        this.auditSink = auditSink ?? throw new ArgumentNullException(nameof(auditSink));
    }

    public async ValueTask<AdminCharacterSearchResultDto> SearchCharactersAsync(
        string? keyword,
        string? status,
        int? take,
        CancellationToken cancellationToken = default)
    {
        var source = ResolveCharacterDatabaseSource();
        var normalizedKeyword = NormalizeKeyword(keyword);
        var normalizedStatus = NormalizeStatus(status);
        var normalizedTake = NormalizeTake(take);

        if (source.Provider == CharacterDatabaseProvider.Sqlite
            && !string.IsNullOrWhiteSpace(source.SqliteFilePath)
            && !File.Exists(source.SqliteFilePath))
        {
            return new AdminCharacterSearchResultDto
            {
                GeneratedAtUtc = DateTimeOffset.UtcNow,
                Provider = source.DisplayProvider,
                SourceName = source.SourceName,
                SourceStatus = "未发现角色库",
                Keyword = normalizedKeyword,
                Status = normalizedStatus,
                Take = normalizedTake
            };
        }

        await using var connection = CreateConnection(source);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        if (!await TableExistsAsync(connection, source, CharacterTableName, cancellationToken).ConfigureAwait(false))
        {
            return new AdminCharacterSearchResultDto
            {
                GeneratedAtUtc = DateTimeOffset.UtcNow,
                Provider = source.DisplayProvider,
                SourceName = source.SourceName,
                SourceStatus = "未发现角色表",
                Keyword = normalizedKeyword,
                Status = normalizedStatus,
                Take = normalizedTake
            };
        }

        var availability = await ReadAvailabilityAsync(connection, source, cancellationToken).ConfigureAwait(false);
        var hasGameGold = await ColumnExistsAsync(connection, source, CharacterTableName, "FLD_GameGold", cancellationToken).ConfigureAwait(false);
        var stats = await ReadCharacterStatsAsync(connection, normalizedKeyword, cancellationToken).ConfigureAwait(false);
        var items = await ReadCharacterItemsAsync(connection, normalizedKeyword, normalizedStatus, normalizedTake, hasGameGold, cancellationToken).ConfigureAwait(false);

        return new AdminCharacterSearchResultDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            Provider = source.DisplayProvider,
            SourceName = source.SourceName,
            SourceStatus = "可用",
            Keyword = normalizedKeyword,
            Status = normalizedStatus,
            Take = normalizedTake,
            TotalMatchedCount = normalizedStatus switch
            {
                "Active" => stats.ActiveCount,
                "Deleted" => stats.DeletedCount,
                _ => stats.TotalCount
            },
            ActiveCount = stats.ActiveCount,
            DeletedCount = stats.DeletedCount,
            ReturnedCount = items.Count,
            AbilityAvailable = availability.AbilityAvailable,
            BackpackAvailable = availability.BackpackAvailable,
            WarehouseAvailable = availability.WarehouseAvailable,
            ItemNameAvailable = availability.ItemNameAvailable,
            GameGoldAvailable = hasGameGold,
            Items = items
        };
    }

    public async ValueTask<AdminCharacterLeaderboardDto> GetLeaderboardsAsync(
        string? board,
        string? keyword,
        int? take,
        CancellationToken cancellationToken = default)
    {
        var source = ResolveCharacterDatabaseSource();
        var normalizedKeyword = NormalizeKeyword(keyword);
        var normalizedTake = NormalizeLeaderboardTake(take);
        var normalizedBoard = NormalizeLeaderboardBoardKey(board);

        if (source.Provider == CharacterDatabaseProvider.Sqlite
            && !string.IsNullOrWhiteSpace(source.SqliteFilePath)
            && !File.Exists(source.SqliteFilePath))
        {
            return new AdminCharacterLeaderboardDto
            {
                GeneratedAtUtc = DateTimeOffset.UtcNow,
                Provider = source.DisplayProvider,
                SourceName = source.SourceName,
                SourceStatus = "未发现角色库",
                BoardKey = normalizedBoard,
                Keyword = normalizedKeyword,
                Take = normalizedTake,
                Warnings = ["SQLite 角色库文件不存在，暂不能生成角色数据库榜单。"]
            };
        }

        await using var connection = CreateConnection(source);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        if (!await TableExistsAsync(connection, source, CharacterTableName, cancellationToken).ConfigureAwait(false))
        {
            return new AdminCharacterLeaderboardDto
            {
                GeneratedAtUtc = DateTimeOffset.UtcNow,
                Provider = source.DisplayProvider,
                SourceName = source.SourceName,
                SourceStatus = "未发现角色表",
                BoardKey = normalizedBoard,
                Keyword = normalizedKeyword,
                Take = normalizedTake,
                Warnings = ["角色表尚未初始化，暂不能生成角色数据库榜单。"]
            };
        }

        var availability = await ReadLeaderboardAvailabilityAsync(connection, source, cancellationToken).ConfigureAwait(false);
        var boards = BuildLeaderboardBoards(availability);
        var selected = ResolveLeaderboardBoard(normalizedBoard, availability);
        var warnings = BuildLeaderboardWarnings(availability, selected, normalizedBoard);
        if (selected is null)
        {
            var activeCount = await ReadActiveCharacterCountAsync(connection, cancellationToken).ConfigureAwait(false);
            return new AdminCharacterLeaderboardDto
            {
                GeneratedAtUtc = DateTimeOffset.UtcNow,
                Provider = source.DisplayProvider,
                SourceName = source.SourceName,
                SourceStatus = "榜单字段不可用",
                BoardKey = normalizedBoard,
                Keyword = normalizedKeyword,
                Take = normalizedTake,
                ActiveCount = activeCount,
                GameGoldAvailable = availability.GameGoldAvailable,
                AbilityExperienceAvailable = availability.AbilityExperienceAvailable,
                Boards = boards,
                Warnings = warnings
            };
        }

        var stats = await ReadLeaderboardStatsAsync(connection, normalizedKeyword, cancellationToken).ConfigureAwait(false);
        var items = await ReadLeaderboardItemsAsync(
            connection,
            selected,
            normalizedKeyword,
            normalizedTake,
            availability,
            cancellationToken).ConfigureAwait(false);

        return new AdminCharacterLeaderboardDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            Provider = source.DisplayProvider,
            SourceName = source.SourceName,
            SourceStatus = "可用",
            BoardKey = selected.Key,
            BoardName = selected.Name,
            Keyword = normalizedKeyword,
            Take = normalizedTake,
            ActiveCount = stats.ActiveCount,
            TotalMatchedCount = stats.TotalMatchedCount,
            ReturnedCount = items.Count,
            GameGoldAvailable = availability.GameGoldAvailable,
            AbilityExperienceAvailable = availability.AbilityExperienceAvailable,
            Boards = boards,
            Warnings = warnings,
            Items = items
        };
    }

    public async ValueTask<AdminCharacterDetailDto> GetCharacterAsync(
        long characterId,
        CancellationToken cancellationToken = default)
    {
        var normalizedId = NormalizeCharacterId(characterId);
        var source = ResolveCharacterDatabaseSource();
        await using var connection = await OpenExistingCharacterDatabaseAsync(source, cancellationToken).ConfigureAwait(false);
        var availability = await ReadAvailabilityAsync(connection, source, cancellationToken).ConfigureAwait(false);
        var detail = await ReadCharacterDetailAsync(connection, source, normalizedId, availability, cancellationToken).ConfigureAwait(false);
        var recoveryPackages = await ReadCharacterRecoveryPackagesAsync(normalizedId, DefaultRecoveryPackageTake, cancellationToken).ConfigureAwait(false);
        return detail with
        {
            RecoveryPackages = recoveryPackages
        };
    }

    public async ValueTask<AdminCharacterRecoveryPackagePageDto> GetRecoveryPackagesAsync(
        long characterId,
        int? take,
        CancellationToken cancellationToken = default)
    {
        var normalizedId = NormalizeCharacterId(characterId);
        var normalizedTake = NormalizeRecoveryPackageTake(take);
        var items = await ReadCharacterRecoveryPackagesAsync(normalizedId, normalizedTake, cancellationToken).ConfigureAwait(false);
        return new AdminCharacterRecoveryPackagePageDto
        {
            BackupRoot = Path.GetFullPath(options.BackupRoot),
            ReturnedCount = items.Count,
            Items = items
        };
    }

    public async ValueTask<AdminCharacterRecoveryPreviewDto> PreviewRecoveryPackageAsync(
        long characterId,
        AdminCharacterRecoveryPreviewRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var normalizedId = NormalizeCharacterId(characterId);
        var packagePath = ResolveCharacterRecoveryPackagePath(normalizedId, request.BackupPath);
        return await BuildCharacterRecoveryPreviewAsync(normalizedId, packagePath, cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask<AdminCharacterOperationResultDto> RestoreRecoveryPackageAsync(
        string actor,
        string? clientIp,
        long characterId,
        AdminCharacterRecoveryApplyRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var normalizedId = NormalizeCharacterId(characterId);
        var reason = NormalizeReason(request.Reason, "角色恢复包回滚原因");
        var expectedSha256 = NormalizeSha256(request.ExpectedSha256);
        var packagePath = ResolveCharacterRecoveryPackagePath(normalizedId, request.BackupPath);
        var preview = await BuildCharacterRecoveryPreviewAsync(normalizedId, packagePath, cancellationToken).ConfigureAwait(false);
        if (!preview.CanRestore)
        {
            throw new InvalidOperationException(preview.BlockReason);
        }

        if (!string.Equals(preview.Sha256, expectedSha256, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("恢复包校验值已变化，请重新预览后再恢复。");
        }

        var source = ResolveCharacterDatabaseSource();
        await using var connection = await OpenExistingCharacterDatabaseAsync(source, cancellationToken).ConfigureAwait(false);
        var availability = await ReadAvailabilityAsync(connection, source, cancellationToken).ConfigureAwait(false);
        var before = await ReadCharacterDetailAsync(connection, source, normalizedId, availability, cancellationToken).ConfigureAwait(false);
        var preRestoreBackup = await BackupCharacterRowsAsync(connection, source, before.Character.Id, before.Character.CharacterName, "character-recovery-restore", cancellationToken).ConfigureAwait(false);
        if (preRestoreBackup is null)
        {
            throw new InvalidOperationException("恢复前角色数据备份生成失败，请重新核对后再执行恢复。");
        }

        var executedStatements = await ExecuteCharacterRecoveryStatementsAsync(connection, preview.SqlStatements, cancellationToken).ConfigureAwait(false);
        var after = await ReadCharacterDetailAsync(connection, source, normalizedId, availability, cancellationToken).ConfigureAwait(false);
        const string operation = "恢复角色恢复包";
        var message = "角色数据已从恢复包回滚：" + after.Character.CharacterName + " / SQL " + executedStatements.ToString(CultureInfo.InvariantCulture) + " 条";
        await WriteRecoveryAuditAsync(
            actor,
            clientIp,
            operation,
            reason,
            before,
            after,
            preview,
            preRestoreBackup,
            executedStatements,
            cancellationToken).ConfigureAwait(false);

        return new AdminCharacterOperationResultDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            CharacterId = after.Character.Id,
            CharacterName = after.Character.CharacterName,
            Operation = operation,
            Result = "Success",
            Message = message,
            BackupFileCount = 1
        };
    }

    public async ValueTask<AdminCharacterOperationResultDto> UpdateBasicAsync(
        string actor,
        string? clientIp,
        long characterId,
        AdminCharacterBasicUpdateRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var normalizedId = NormalizeCharacterId(characterId);
        var level = NormalizeCharacterLevel(request.Level);
        var reLevel = NormalizeCharacterReLevel(request.ReLevel);
        var sex = NormalizeCharacterSex(request.Sex);
        var job = NormalizeCharacterJob(request.Job);
        var pkPoint = NormalizeCharacterPkPoint(request.PkPoint);
        var hair = NormalizeCharacterHair(request.Hair);
        var direction = NormalizeCharacterDirection(request.Direction);
        var reason = NormalizeReason(request.Reason, "基础资料处理原因");

        var source = ResolveCharacterDatabaseSource();
        await using var connection = await OpenExistingCharacterDatabaseAsync(source, cancellationToken).ConfigureAwait(false);
        var availability = await ReadAvailabilityAsync(connection, source, cancellationToken).ConfigureAwait(false);
        var before = await ReadCharacterDetailAsync(connection, source, normalizedId, availability, cancellationToken).ConfigureAwait(false);
        if (before.Character.IsDeleted)
        {
            throw new InvalidOperationException("已删除角色不能执行基础资料处理。");
        }

        if (before.Character.Level == level
            && before.Character.ReLevel == reLevel
            && before.Character.Sex == sex
            && before.Character.Job == job
            && before.Character.PkPoint == pkPoint
            && before.Hair == hair
            && before.Direction == direction)
        {
            throw new InvalidOperationException("角色基础资料没有变化，无需提交。");
        }

        var backup = await BackupCharacterRowsAsync(connection, source, before.Character.Id, before.Character.CharacterName, "character-basic", cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var updatedRows = await ExecuteCharacterUpdateAsync(
                connection,
                transaction,
                BuildBasicUpdateSql(source),
                command =>
                {
                    AddParameter(command, "@level", level);
                    AddParameter(command, "@reLevel", reLevel);
                    AddParameter(command, "@sex", sex);
                    AddParameter(command, "@job", job);
                    AddParameter(command, "@pkPoint", pkPoint);
                    AddParameter(command, "@hair", hair);
                    AddParameter(command, "@direction", direction);
                    AddParameter(command, "@lastUpdate", DateTime.Now);
                    AddParameter(command, "@id", before.Character.Id);
                },
                cancellationToken).ConfigureAwait(false);
            if (updatedRows <= 0)
            {
                throw new InvalidOperationException("角色基础资料更新失败。");
            }

            if (before.Ability is not null)
            {
                var abilityRows = await ExecuteCharacterUpdateAsync(
                    connection,
                    transaction,
                    BuildAbilityLevelUpdateSql(source),
                    command =>
                    {
                        AddParameter(command, "@level", level);
                        AddParameter(command, "@modifyTime", DateTime.Now);
                        AddParameter(command, "@playerId", before.Character.Id);
                    },
                    cancellationToken).ConfigureAwait(false);
                if (abilityRows <= 0)
                {
                    throw new InvalidOperationException("角色属性等级同步失败，请刷新后重试。");
                }
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            try
            {
                await transaction.RollbackAsync(CancellationToken.None).ConfigureAwait(false);
            }
            catch (InvalidOperationException)
            {
            }

            throw;
        }

        var after = await ReadCharacterDetailAsync(connection, source, normalizedId, availability, cancellationToken).ConfigureAwait(false);
        const string operation = "调整角色基础资料";
        var message = operation + "已完成：" + after.Character.CharacterName + " / " + BuildBasicUpdateMessage(before, after);
        await WriteOperationAuditAsync(
            actor,
            clientIp,
            operation,
            reason,
            before,
            after,
            backup,
            cancellationToken).ConfigureAwait(false);

        return new AdminCharacterOperationResultDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            CharacterId = after.Character.Id,
            CharacterName = after.Character.CharacterName,
            Operation = operation,
            Result = "Success",
            Message = message,
            BackupFileCount = backup is null ? 0 : 1
        };
    }

    public async ValueTask<AdminCharacterOperationResultDto> UpdateAbilityAsync(
        string actor,
        string? clientIp,
        long characterId,
        AdminCharacterAbilityUpdateRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var normalizedId = NormalizeCharacterId(characterId);
        var hp = NormalizeAbilityPoint(request.Hp, "当前 HP");
        var mp = NormalizeAbilityPoint(request.Mp, "当前 MP");
        var maxHp = NormalizeAbilityPoint(request.MaxHp, "最大 HP");
        var maxMp = NormalizeAbilityPoint(request.MaxMp, "最大 MP");
        var exp = NormalizeAbilityExperience(request.Exp, "当前经验");
        var maxExp = NormalizeAbilityExperience(request.MaxExp, "最大经验");
        var ac = NormalizeAbilityStat(request.Ac, "防御下限");
        var mac = NormalizeAbilityStat(request.Mac, "防御上限");
        var dc = NormalizeAbilityStat(request.Dc, "攻击下限");
        var mc = NormalizeAbilityStat(request.Mc, "攻击上限");
        var sc = NormalizeAbilityStat(request.Sc, "道术");
        var weight = NormalizeAbilityPoint(request.Weight, "当前背包负重");
        var maxWeight = NormalizeAbilityPoint(request.MaxWeight, "最大背包负重");
        var wearWeight = NormalizeAbilityPoint(request.WearWeight, "当前穿戴负重");
        var maxWearWeight = NormalizeAbilityPoint(request.MaxWearWeight, "最大穿戴负重");
        var handWeight = NormalizeAbilityPoint(request.HandWeight, "当前腕力");
        var maxHandWeight = NormalizeAbilityPoint(request.MaxHandWeight, "最大腕力");
        EnsurePairNotGreater(hp, maxHp, "当前 HP", "最大 HP");
        EnsurePairNotGreater(mp, maxMp, "当前 MP", "最大 MP");
        EnsurePairNotGreater(exp, maxExp, "当前经验", "最大经验");
        EnsurePairNotGreater(weight, maxWeight, "当前背包负重", "最大背包负重");
        EnsurePairNotGreater(wearWeight, maxWearWeight, "当前穿戴负重", "最大穿戴负重");
        EnsurePairNotGreater(handWeight, maxHandWeight, "当前腕力", "最大腕力");
        var reason = NormalizeReason(request.Reason, "属性资料处理原因");

        var source = ResolveCharacterDatabaseSource();
        await using var connection = await OpenExistingCharacterDatabaseAsync(source, cancellationToken).ConfigureAwait(false);
        var availability = await ReadAvailabilityAsync(connection, source, cancellationToken).ConfigureAwait(false);
        if (!availability.AbilityAvailable)
        {
            throw new InvalidOperationException("当前角色库没有属性资料表。");
        }

        var before = await ReadCharacterDetailAsync(connection, source, normalizedId, availability, cancellationToken).ConfigureAwait(false);
        if (before.Character.IsDeleted)
        {
            throw new InvalidOperationException("已删除角色不能执行属性资料处理。");
        }

        var beforeAbility = before.Ability ?? throw new InvalidOperationException("该角色暂无属性资料记录，不能执行属性资料处理。");
        if (beforeAbility.Hp == hp
            && beforeAbility.Mp == mp
            && beforeAbility.MaxHp == maxHp
            && beforeAbility.MaxMp == maxMp
            && beforeAbility.Exp == exp
            && beforeAbility.MaxExp == maxExp
            && beforeAbility.Ac == ac
            && beforeAbility.Mac == mac
            && beforeAbility.Dc == dc
            && beforeAbility.Mc == mc
            && beforeAbility.Sc == sc
            && beforeAbility.Weight == weight
            && beforeAbility.MaxWeight == maxWeight
            && beforeAbility.WearWeight == wearWeight
            && beforeAbility.MaxWearWeight == maxWearWeight
            && beforeAbility.HandWeight == handWeight
            && beforeAbility.MaxHandWeight == maxHandWeight)
        {
            throw new InvalidOperationException("角色属性资料没有变化，无需提交。");
        }

        var backup = await BackupCharacterRowsAsync(connection, source, before.Character.Id, before.Character.CharacterName, "character-ability", cancellationToken).ConfigureAwait(false);
        var updatedRows = await ExecuteCharacterUpdateAsync(
            connection,
            BuildAbilityUpdateSql(source),
            command =>
            {
                AddParameter(command, "@hp", hp);
                AddParameter(command, "@mp", mp);
                AddParameter(command, "@maxHp", maxHp);
                AddParameter(command, "@maxMp", maxMp);
                AddParameter(command, "@exp", exp);
                AddParameter(command, "@maxExp", maxExp);
                AddParameter(command, "@ac", ac);
                AddParameter(command, "@mac", mac);
                AddParameter(command, "@dc", dc);
                AddParameter(command, "@mc", mc);
                AddParameter(command, "@sc", sc);
                AddParameter(command, "@weight", weight);
                AddParameter(command, "@maxWeight", maxWeight);
                AddParameter(command, "@wearWeight", wearWeight);
                AddParameter(command, "@maxWearWeight", maxWearWeight);
                AddParameter(command, "@handWeight", handWeight);
                AddParameter(command, "@maxHandWeight", maxHandWeight);
                AddParameter(command, "@modifyTime", DateTime.Now);
                AddParameter(command, "@playerId", before.Character.Id);
            },
            cancellationToken).ConfigureAwait(false);
        if (updatedRows <= 0)
        {
            throw new InvalidOperationException("角色属性资料更新失败。");
        }

        var after = await ReadCharacterDetailAsync(connection, source, normalizedId, availability, cancellationToken).ConfigureAwait(false);
        var afterAbility = after.Ability ?? throw new InvalidOperationException("角色属性资料更新后未能重新读取。");
        const string operation = "调整角色属性资料";
        var message = operation + "已完成：" + after.Character.CharacterName + " / " + BuildAbilityUpdateMessage(beforeAbility, afterAbility);
        await WriteOperationAuditAsync(
            actor,
            clientIp,
            operation,
            reason,
            before,
            after,
            backup,
            cancellationToken).ConfigureAwait(false);

        return new AdminCharacterOperationResultDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            CharacterId = after.Character.Id,
            CharacterName = after.Character.CharacterName,
            Operation = operation,
            Result = "Success",
            Message = message,
            BackupFileCount = backup is null ? 0 : 1
        };
    }

    public async ValueTask<AdminCharacterOperationResultDto> UpdateExtendedAsync(
        string actor,
        string? clientIp,
        long characterId,
        AdminCharacterExtendedUpdateRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var normalizedId = NormalizeCharacterId(characterId);
        var attackMode = NormalizeCharacterAttackMode(request.AttackMode);
        var fightZoneDieCount = NormalizeCharacterExtendedValue(request.FightZoneDieCount, "战区死亡次数");
        var bodyLuck = NormalizeCharacterExtendedValue(request.BodyLuck, "幸运值");
        var incHealth = NormalizeCharacterExtendedValue(request.IncHealth, "生命加成");
        var incSpell = NormalizeCharacterExtendedValue(request.IncSpell, "魔法加成");
        var incHealing = NormalizeCharacterExtendedValue(request.IncHealing, "治疗加成");
        var creditPoint = NormalizeCharacterExtendedValue(request.CreditPoint, "信用点");
        var bonusPoint = NormalizeCharacterExtendedValue(request.BonusPoint, "奖励点");
        var hungerStatus = NormalizeCharacterExtendedValue(request.HungerStatus, "饥饿状态");
        var paymentPoint = NormalizeCharacterExtendedValue(request.PaymentPoint, "付费点");
        var lockLogon = NormalizeCharacterExtendedValue(request.LockLogon, "登录锁定标记");
        var marryCount = NormalizeCharacterExtendedValue(request.MarryCount, "结婚次数");
        var groupRecallTime = NormalizeCharacterExtendedValue(request.GroupRecallTime, "组队召回时间");
        var masterName = NormalizeCharacterRelationName(request.MasterName, "师傅名");
        var dearName = NormalizeCharacterRelationName(request.DearName, "伴侣名");
        var reason = NormalizeReason(request.Reason, "状态关系处理原因");

        var source = ResolveCharacterDatabaseSource();
        await using var connection = await OpenExistingCharacterDatabaseAsync(source, cancellationToken).ConfigureAwait(false);
        var availability = await ReadAvailabilityAsync(connection, source, cancellationToken).ConfigureAwait(false);
        var before = await ReadCharacterDetailAsync(connection, source, normalizedId, availability, cancellationToken).ConfigureAwait(false);
        if (before.Character.IsDeleted)
        {
            throw new InvalidOperationException("已删除角色不能执行状态关系处理。");
        }

        if (before.AttackMode == attackMode
            && before.FightZoneDieCount == fightZoneDieCount
            && before.BodyLuck == bodyLuck
            && before.IncHealth == incHealth
            && before.IncSpell == incSpell
            && before.IncHealing == incHealing
            && before.CreditPoint == creditPoint
            && before.BonusPoint == bonusPoint
            && before.HungerStatus == hungerStatus
            && before.PaymentPoint == paymentPoint
            && before.LockLogon == lockLogon
            && before.MarryCount == marryCount
            && before.AllowGroup == request.AllowGroup
            && before.AllowGroupRecall == request.AllowGroupRecall
            && before.GroupRecallTime == groupRecallTime
            && before.AllowGuildRecall == request.AllowGuildRecall
            && before.IsMaster == request.IsMaster
            && string.Equals(before.MasterName, masterName, StringComparison.Ordinal)
            && string.Equals(before.DearName, dearName, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("角色状态关系字段没有变化，无需提交。");
        }

        var backup = await BackupCharacterRowsAsync(connection, source, before.Character.Id, before.Character.CharacterName, "character-extended", cancellationToken).ConfigureAwait(false);
        var updatedRows = await ExecuteCharacterUpdateAsync(
            connection,
            BuildExtendedUpdateSql(source),
            command =>
            {
                AddParameter(command, "@attackMode", attackMode);
                AddParameter(command, "@fightZoneDieCount", fightZoneDieCount);
                AddParameter(command, "@bodyLuck", bodyLuck);
                AddParameter(command, "@incHealth", incHealth);
                AddParameter(command, "@incSpell", incSpell);
                AddParameter(command, "@incHealing", incHealing);
                AddParameter(command, "@creditPoint", creditPoint);
                AddParameter(command, "@bonusPoint", bonusPoint);
                AddParameter(command, "@hungerStatus", hungerStatus);
                AddParameter(command, "@paymentPoint", paymentPoint);
                AddParameter(command, "@lockLogon", lockLogon);
                AddParameter(command, "@marryCount", marryCount);
                AddParameter(command, "@allowGroup", request.AllowGroup ? 1 : 0);
                AddParameter(command, "@allowGroupRecall", request.AllowGroupRecall ? 1 : 0);
                AddParameter(command, "@groupRecallTime", groupRecallTime);
                AddParameter(command, "@allowGuildRecall", request.AllowGuildRecall ? 1 : 0);
                AddParameter(command, "@isMaster", request.IsMaster ? 1 : 0);
                AddParameter(command, "@masterName", masterName);
                AddParameter(command, "@dearName", dearName);
                AddParameter(command, "@lastUpdate", DateTime.Now);
                AddParameter(command, "@id", before.Character.Id);
            },
            cancellationToken).ConfigureAwait(false);
        if (updatedRows <= 0)
        {
            throw new InvalidOperationException("角色状态关系字段更新失败。");
        }

        var after = await ReadCharacterDetailAsync(connection, source, normalizedId, availability, cancellationToken).ConfigureAwait(false);
        const string operation = "调整角色状态关系";
        var message = operation + "已完成：" + after.Character.CharacterName + " / " + BuildExtendedUpdateMessage(before, after);
        await WriteOperationAuditAsync(
            actor,
            clientIp,
            operation,
            reason,
            before,
            after,
            backup,
            cancellationToken).ConfigureAwait(false);

        return new AdminCharacterOperationResultDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            CharacterId = after.Character.Id,
            CharacterName = after.Character.CharacterName,
            Operation = operation,
            Result = "Success",
            Message = message,
            BackupFileCount = backup is null ? 0 : 1
        };
    }

    public async ValueTask<AdminCharacterOperationResultDto> ResetStoragePasswordAsync(
        string actor,
        string? clientIp,
        long characterId,
        AdminCharacterStoragePasswordResetRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var normalizedId = NormalizeCharacterId(characterId);
        var reason = NormalizeReason(request.Reason, "仓库密码处理原因");

        var source = ResolveCharacterDatabaseSource();
        await using var connection = await OpenExistingCharacterDatabaseAsync(source, cancellationToken).ConfigureAwait(false);
        var availability = await ReadAvailabilityAsync(connection, source, cancellationToken).ConfigureAwait(false);
        var before = await ReadCharacterDetailAsync(connection, source, normalizedId, availability, cancellationToken).ConfigureAwait(false);
        if (before.Character.IsDeleted)
        {
            throw new InvalidOperationException("已删除角色不能执行仓库密码处理。");
        }

        if (!string.Equals(before.StoragePasswordStatus, "已设置", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("该角色未设置仓库密码，无需清空。");
        }

        var backup = await BackupCharacterRowsAsync(connection, source, before.Character.Id, before.Character.CharacterName, "character-storage-password", cancellationToken).ConfigureAwait(false);
        var updatedRows = await ExecuteCharacterUpdateAsync(
            connection,
            BuildStoragePasswordResetSql(source),
            command =>
            {
                AddParameter(command, "@storagePassword", string.Empty);
                AddParameter(command, "@lastUpdate", DateTime.Now);
                AddParameter(command, "@id", before.Character.Id);
            },
            cancellationToken).ConfigureAwait(false);
        if (updatedRows <= 0)
        {
            throw new InvalidOperationException("角色仓库密码清空失败。");
        }

        var after = await ReadCharacterDetailAsync(connection, source, normalizedId, availability, cancellationToken).ConfigureAwait(false);
        const string operation = "清空角色仓库密码";
        var message = operation + "已完成：" + after.Character.CharacterName + " / " + before.StoragePasswordStatus + " -> " + after.StoragePasswordStatus;
        await WriteOperationAuditAsync(
            actor,
            clientIp,
            operation,
            reason,
            before,
            after,
            backup,
            cancellationToken).ConfigureAwait(false);

        return new AdminCharacterOperationResultDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            CharacterId = after.Character.Id,
            CharacterName = after.Character.CharacterName,
            Operation = operation,
            Result = "Success",
            Message = message,
            BackupFileCount = backup is null ? 0 : 1
        };
    }

    public async ValueTask<AdminCharacterOperationResultDto> UpdatePositionAsync(
        string actor,
        string? clientIp,
        long characterId,
        AdminCharacterPositionUpdateRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var normalizedId = NormalizeCharacterId(characterId);
        var mapName = NormalizeMapName(request.MapName, "当前地图不能为空。");
        var x = NormalizeCoordinate(request.X, "当前 X 坐标");
        var y = NormalizeCoordinate(request.Y, "当前 Y 坐标");
        var reason = NormalizeReason(request.Reason, "位置处理原因");
        var updateHome = request.UpdateHomePosition;
        var homeMapName = updateHome
            ? NormalizeMapName(request.HomeMapName, "回城地图不能为空。")
            : string.Empty;
        var homeX = updateHome ? NormalizeCoordinate(request.HomeX, "回城 X 坐标") : 0;
        var homeY = updateHome ? NormalizeCoordinate(request.HomeY, "回城 Y 坐标") : 0;

        var source = ResolveCharacterDatabaseSource();
        await using var connection = await OpenExistingCharacterDatabaseAsync(source, cancellationToken).ConfigureAwait(false);
        var availability = await ReadAvailabilityAsync(connection, source, cancellationToken).ConfigureAwait(false);
        var before = await ReadCharacterDetailAsync(connection, source, normalizedId, availability, cancellationToken).ConfigureAwait(false);
        if (before.Character.IsDeleted)
        {
            throw new InvalidOperationException("已删除角色不能执行位置处理。");
        }

        var backup = await BackupCharacterRowsAsync(connection, source, before.Character.Id, before.Character.CharacterName, "character-position", cancellationToken).ConfigureAwait(false);
        var updatedRows = await ExecuteCharacterUpdateAsync(
            connection,
            BuildPositionUpdateSql(source, updateHome),
            command =>
            {
                AddParameter(command, "@mapName", mapName);
                AddParameter(command, "@x", x);
                AddParameter(command, "@y", y);
                AddParameter(command, "@lastUpdate", DateTime.Now);
                AddParameter(command, "@id", before.Character.Id);
                if (updateHome)
                {
                    AddParameter(command, "@homeMapName", homeMapName);
                    AddParameter(command, "@homeX", homeX);
                    AddParameter(command, "@homeY", homeY);
                }
            },
            cancellationToken).ConfigureAwait(false);
        if (updatedRows <= 0)
        {
            throw new InvalidOperationException("角色位置更新失败。");
        }

        var after = await ReadCharacterDetailAsync(connection, source, normalizedId, availability, cancellationToken).ConfigureAwait(false);
        const string operation = "调整角色位置";
        var message = "角色位置已更新：" + after.Character.CharacterName + " -> " + after.Character.MapName + " " + after.Character.X + "," + after.Character.Y;
        await WriteOperationAuditAsync(
            actor,
            clientIp,
            operation,
            reason,
            before,
            after,
            backup,
            cancellationToken).ConfigureAwait(false);

        return new AdminCharacterOperationResultDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            CharacterId = after.Character.Id,
            CharacterName = after.Character.CharacterName,
            Operation = operation,
            Result = "Success",
            Message = message,
            BackupFileCount = backup is null ? 0 : 1
        };
    }

    public async ValueTask<AdminCharacterOperationResultDto> UpdateCurrencyAsync(
        string actor,
        string? clientIp,
        long characterId,
        AdminCharacterCurrencyUpdateRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var normalizedId = NormalizeCharacterId(characterId);
        var gold = NormalizeCurrency(request.Gold, "金币");
        var gameGold = request.GameGold.HasValue
            ? NormalizeCurrency(request.GameGold.Value, "元宝")
            : (long?)null;
        var gamePoint = NormalizeCurrency(request.GamePoint, "积分");
        var reason = NormalizeReason(request.Reason, "资产处理原因");

        var source = ResolveCharacterDatabaseSource();
        await using var connection = await OpenExistingCharacterDatabaseAsync(source, cancellationToken).ConfigureAwait(false);
        var availability = await ReadAvailabilityAsync(connection, source, cancellationToken).ConfigureAwait(false);
        var hasGameGold = await ColumnExistsAsync(connection, source, CharacterTableName, "FLD_GameGold", cancellationToken).ConfigureAwait(false);
        if (!hasGameGold && gameGold.HasValue)
        {
            throw new InvalidOperationException("当前角色库缺少元宝字段，不能调整元宝。");
        }

        var before = await ReadCharacterDetailAsync(connection, source, normalizedId, availability, cancellationToken).ConfigureAwait(false);
        if (before.Character.IsDeleted)
        {
            throw new InvalidOperationException("已删除角色不能执行资产处理。");
        }

        var targetGameGold = hasGameGold ? gameGold.GetValueOrDefault(before.Character.GameGold) : before.Character.GameGold;
        if (before.Character.Gold == gold
            && before.Character.GamePoint == gamePoint
            && (!hasGameGold || before.Character.GameGold == targetGameGold))
        {
            throw new InvalidOperationException("角色资产数值没有变化，无需提交。");
        }

        var backup = await BackupCharacterRowsAsync(connection, source, before.Character.Id, before.Character.CharacterName, "character-currency", cancellationToken).ConfigureAwait(false);
        var updatedRows = await ExecuteCharacterUpdateAsync(
            connection,
            BuildCurrencyUpdateSql(source, hasGameGold),
            command =>
            {
                AddParameter(command, "@gold", gold);
                AddParameter(command, "@gamePoint", gamePoint);
                AddParameter(command, "@lastUpdate", DateTime.Now);
                AddParameter(command, "@id", before.Character.Id);
                if (hasGameGold)
                {
                    AddParameter(command, "@gameGold", targetGameGold);
                }
            },
            cancellationToken).ConfigureAwait(false);
        if (updatedRows <= 0)
        {
            throw new InvalidOperationException("角色资产更新失败。");
        }

        var after = await ReadCharacterDetailAsync(connection, source, normalizedId, availability, cancellationToken).ConfigureAwait(false);
        const string operation = "调整角色资产";
        var message = BuildCurrencyUpdateMessage(before, after, hasGameGold);
        await WriteOperationAuditAsync(
            actor,
            clientIp,
            operation,
            reason,
            before,
            after,
            backup,
            cancellationToken).ConfigureAwait(false);

        return new AdminCharacterOperationResultDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            CharacterId = after.Character.Id,
            CharacterName = after.Character.CharacterName,
            Operation = operation,
            Result = "Success",
            Message = message,
            BackupFileCount = backup is null ? 0 : 1
        };
    }

    public async ValueTask<AdminCharacterOperationResultDto> UpdateItemAsync(
        string actor,
        string? clientIp,
        long characterId,
        AdminCharacterItemUpdateRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var normalizedId = NormalizeCharacterId(characterId);
        var area = NormalizeCharacterItemArea(request.Area);
        var position = NormalizeItemPosition(request.Position);
        var expectedMakeIndex = NormalizeItemMakeIndex(request.MakeIndex);
        var expectedStdIndex = NormalizeItemStdIndex(request.StdIndex);
        var dura = NormalizeItemDura(request.Dura, "物品当前持久");
        var duraMax = NormalizeItemDura(request.DuraMax, "物品最大持久");
        var values = NormalizeItemValues(request.Values);
        var reason = NormalizeReason(request.Reason, "物品处理原因");

        var source = ResolveCharacterDatabaseSource();
        await using var connection = await OpenExistingCharacterDatabaseAsync(source, cancellationToken).ConfigureAwait(false);
        if (!await TableExistsAsync(connection, source, area.TableName, cancellationToken).ConfigureAwait(false))
        {
            throw new InvalidOperationException("当前角色库没有" + area.DisplayName + "物品表。");
        }

        var availability = await ReadAvailabilityAsync(connection, source, cancellationToken).ConfigureAwait(false);
        var before = await ReadCharacterDetailAsync(connection, source, normalizedId, availability, cancellationToken).ConfigureAwait(false);
        if (before.Character.IsDeleted)
        {
            throw new InvalidOperationException("已删除角色不能执行物品处理。");
        }

        var beforeItem = FindCharacterItem(before, area.DisplayName, position);
        if (beforeItem is null)
        {
            throw new InvalidOperationException("指定位置没有物品记录。");
        }

        if (beforeItem.MakeIndex != expectedMakeIndex || beforeItem.StdIndex != expectedStdIndex)
        {
            throw new InvalidOperationException("角色物品记录已变化，请刷新后重试。");
        }

        var currentValues = NormalizeExistingItemValues(beforeItem.Values);
        if (beforeItem.Dura == dura && beforeItem.DuraMax == duraMax && currentValues.SequenceEqual(values))
        {
            throw new InvalidOperationException("没有需要保存的物品变更。");
        }

        var backup = await BackupCharacterRowsAsync(connection, source, before.Character.Id, before.Character.CharacterName, "character-item", cancellationToken).ConfigureAwait(false);
        var updatedRows = await ExecuteCharacterUpdateAsync(
            connection,
            BuildItemUpdateSql(source, area.TableName),
            command =>
            {
                AddParameter(command, "@dura", dura);
                AddParameter(command, "@duraMax", duraMax);
                for (var index = 0; index < values.Length; index++)
                {
                    AddParameter(command, "@value" + index.ToString(CultureInfo.InvariantCulture), values[index]);
                }

                AddParameter(command, "@playerId", before.Character.Id);
                AddParameter(command, "@position", position);
                AddParameter(command, "@makeIndex", expectedMakeIndex);
                AddParameter(command, "@stdIndex", expectedStdIndex);
            },
            cancellationToken).ConfigureAwait(false);
        if (updatedRows <= 0)
        {
            throw new InvalidOperationException("角色物品写入失败。");
        }

        var after = await ReadCharacterDetailAsync(connection, source, normalizedId, availability, cancellationToken).ConfigureAwait(false);
        var afterItem = FindCharacterItem(after, area.DisplayName, position)
            ?? throw new InvalidOperationException("角色物品写入后未能重新读取。");
        const string operation = "调整角色物品";
        var message = operation + "已完成：" + after.Character.CharacterName + " / " + FormatCharacterItemName(afterItem);
        await WriteItemAuditAsync(
            actor,
            clientIp,
            operation,
            reason,
            before,
            after,
            beforeItem,
            afterItem,
            backup,
            cancellationToken).ConfigureAwait(false);

        return new AdminCharacterOperationResultDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            CharacterId = after.Character.Id,
            CharacterName = after.Character.CharacterName,
            Operation = operation,
            Result = "Success",
            Message = message,
            BackupFileCount = backup is null ? 0 : 1
        };
    }

    public async ValueTask<AdminCharacterOperationResultDto> DeleteItemAsync(
        string actor,
        string? clientIp,
        long characterId,
        AdminCharacterItemDeleteRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var normalizedId = NormalizeCharacterId(characterId);
        var area = NormalizeCharacterItemArea(request.Area);
        var position = NormalizeItemPosition(request.Position);
        var expectedMakeIndex = NormalizeItemMakeIndex(request.MakeIndex);
        var expectedStdIndex = NormalizeItemStdIndex(request.StdIndex);
        var reason = NormalizeReason(request.Reason, "物品删除原因");

        var source = ResolveCharacterDatabaseSource();
        await using var connection = await OpenExistingCharacterDatabaseAsync(source, cancellationToken).ConfigureAwait(false);
        if (!await TableExistsAsync(connection, source, area.TableName, cancellationToken).ConfigureAwait(false))
        {
            throw new InvalidOperationException("当前角色库没有" + area.DisplayName + "物品表。");
        }

        var availability = await ReadAvailabilityAsync(connection, source, cancellationToken).ConfigureAwait(false);
        var before = await ReadCharacterDetailAsync(connection, source, normalizedId, availability, cancellationToken).ConfigureAwait(false);
        if (before.Character.IsDeleted)
        {
            throw new InvalidOperationException("已删除角色不能执行物品删除。");
        }

        var beforeItem = FindCharacterItem(before, area.DisplayName, position);
        if (beforeItem is null)
        {
            throw new InvalidOperationException("指定位置没有物品记录。");
        }

        if (beforeItem.MakeIndex != expectedMakeIndex || beforeItem.StdIndex != expectedStdIndex)
        {
            throw new InvalidOperationException("角色物品记录已变化，请刷新后重试。");
        }

        var backup = await BackupCharacterRowsAsync(connection, source, before.Character.Id, before.Character.CharacterName, "character-item-delete", cancellationToken).ConfigureAwait(false);
        var updatedRows = await ExecuteCharacterUpdateAsync(
            connection,
            BuildItemDeleteSql(source, area.TableName),
            command =>
            {
                AddParameter(command, "@playerId", before.Character.Id);
                AddParameter(command, "@position", position);
                AddParameter(command, "@makeIndex", expectedMakeIndex);
                AddParameter(command, "@stdIndex", expectedStdIndex);
            },
            cancellationToken).ConfigureAwait(false);
        if (updatedRows <= 0)
        {
            throw new InvalidOperationException("角色物品删除失败。");
        }

        var after = await ReadCharacterDetailAsync(connection, source, normalizedId, availability, cancellationToken).ConfigureAwait(false);
        const string operation = "删除角色物品";
        var message = operation + "已完成：" + after.Character.CharacterName + " / " + FormatCharacterItemName(beforeItem);
        await WriteItemAuditAsync(
            actor,
            clientIp,
            operation,
            reason,
            before,
            after,
            beforeItem,
            null,
            backup,
            cancellationToken).ConfigureAwait(false);

        return new AdminCharacterOperationResultDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            CharacterId = after.Character.Id,
            CharacterName = after.Character.CharacterName,
            Operation = operation,
            Result = "Success",
            Message = message,
            BackupFileCount = backup is null ? 0 : 1
        };
    }

    public async ValueTask<AdminCharacterOperationResultDto> AddItemAsync(
        string actor,
        string? clientIp,
        long characterId,
        AdminCharacterItemAddRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var normalizedId = NormalizeCharacterId(characterId);
        var area = NormalizeCharacterItemArea(request.Area);
        var position = NormalizeItemPosition(request.Position);
        var stdIndex = NormalizeItemStdIndexForAdd(request.StdIndex);
        var reason = NormalizeReason(request.Reason, "物品新增原因");

        var source = ResolveCharacterDatabaseSource();
        await using var connection = await OpenExistingCharacterDatabaseAsync(source, cancellationToken).ConfigureAwait(false);
        if (!await TableExistsAsync(connection, source, area.TableName, cancellationToken).ConfigureAwait(false))
        {
            throw new InvalidOperationException("当前角色库没有" + area.DisplayName + "物品表。");
        }

        var catalogItem = await ReadItemCatalogItemAsync(connection, source, stdIndex, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("未找到指定基础物品。");
        var availability = await ReadAvailabilityAsync(connection, source, cancellationToken).ConfigureAwait(false);
        var before = await ReadCharacterDetailAsync(connection, source, normalizedId, availability, cancellationToken).ConfigureAwait(false);
        if (before.Character.IsDeleted)
        {
            throw new InvalidOperationException("已删除角色不能执行物品新增。");
        }

        if (FindCharacterItem(before, area.DisplayName, position) is not null)
        {
            throw new InvalidOperationException("目标位置已有物品，请选择空位置。");
        }

        var makeIndex = await AllocateCharacterItemMakeIndexAsync(connection, source, cancellationToken).ConfigureAwait(false);
        var values = new int[14];
        var beforeItem = BuildEmptyCharacterItem(before, area.DisplayName, position);
        var backup = await BackupCharacterRowsAsync(connection, source, before.Character.Id, before.Character.CharacterName, "character-item-add", cancellationToken).ConfigureAwait(false);
        var updatedRows = await ExecuteCharacterUpdateAsync(
            connection,
            BuildItemInsertSql(source, area.TableName, area.IncludeCharacterName),
            command =>
            {
                AddParameter(command, "@playerId", before.Character.Id);
                if (area.IncludeCharacterName)
                {
                    AddParameter(command, "@characterName", before.Character.CharacterName);
                }

                AddParameter(command, "@position", position);
                AddParameter(command, "@makeIndex", makeIndex);
                AddParameter(command, "@stdIndex", catalogItem.StdIndex);
                AddParameter(command, "@dura", catalogItem.DuraMax);
                AddParameter(command, "@duraMax", catalogItem.DuraMax);
                for (var index = 0; index < values.Length; index++)
                {
                    AddParameter(command, "@value" + index.ToString(CultureInfo.InvariantCulture), values[index]);
                }
            },
            cancellationToken).ConfigureAwait(false);
        if (updatedRows <= 0)
        {
            throw new InvalidOperationException("角色物品新增失败。");
        }

        var after = await ReadCharacterDetailAsync(connection, source, normalizedId, availability, cancellationToken).ConfigureAwait(false);
        var afterItem = FindCharacterItem(after, area.DisplayName, position)
            ?? throw new InvalidOperationException("角色物品新增后未能重新读取。");
        if (afterItem.MakeIndex != makeIndex || afterItem.StdIndex != catalogItem.StdIndex)
        {
            throw new InvalidOperationException("角色物品新增后读取到的记录与预期不一致。");
        }

        const string operation = "新增角色物品";
        var message = operation + "已完成：" + after.Character.CharacterName + " / " + FormatCharacterItemName(afterItem);
        await WriteItemAuditAsync(
            actor,
            clientIp,
            operation,
            reason,
            before,
            after,
            beforeItem,
            afterItem,
            backup,
            cancellationToken).ConfigureAwait(false);

        return new AdminCharacterOperationResultDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            CharacterId = after.Character.Id,
            CharacterName = after.Character.CharacterName,
            Operation = operation,
            Result = "Success",
            Message = message,
            BackupFileCount = backup is null ? 0 : 1
        };
    }

    public async ValueTask<AdminCharacterOperationResultDto> MoveItemAsync(
        string actor,
        string? clientIp,
        long characterId,
        AdminCharacterItemMoveRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var normalizedId = NormalizeCharacterId(characterId);
        var sourceArea = NormalizeCharacterItemArea(request.Area);
        var targetArea = string.IsNullOrWhiteSpace(request.TargetArea)
            ? sourceArea
            : NormalizeCharacterItemArea(request.TargetArea);
        var sourcePosition = NormalizeItemPosition(request.SourcePosition);
        var targetPosition = NormalizeItemPosition(request.TargetPosition);
        var expectedMakeIndex = NormalizeItemMakeIndex(request.MakeIndex);
        var expectedStdIndex = NormalizeItemStdIndex(request.StdIndex);
        var reason = NormalizeReason(request.Reason, "物品移动原因");
        var isSameArea = string.Equals(sourceArea.TableName, targetArea.TableName, StringComparison.Ordinal);
        if (isSameArea && sourcePosition == targetPosition)
        {
            throw new InvalidOperationException("目标位置与当前位置相同，无需移动。");
        }

        var source = ResolveCharacterDatabaseSource();
        await using var connection = await OpenExistingCharacterDatabaseAsync(source, cancellationToken).ConfigureAwait(false);
        if (!await TableExistsAsync(connection, source, sourceArea.TableName, cancellationToken).ConfigureAwait(false))
        {
            throw new InvalidOperationException("当前角色库没有" + sourceArea.DisplayName + "物品表。");
        }

        if (!isSameArea && !await TableExistsAsync(connection, source, targetArea.TableName, cancellationToken).ConfigureAwait(false))
        {
            throw new InvalidOperationException("当前角色库没有" + targetArea.DisplayName + "物品表。");
        }

        var availability = await ReadAvailabilityAsync(connection, source, cancellationToken).ConfigureAwait(false);
        var before = await ReadCharacterDetailAsync(connection, source, normalizedId, availability, cancellationToken).ConfigureAwait(false);
        if (before.Character.IsDeleted)
        {
            throw new InvalidOperationException("已删除角色不能执行物品移动。");
        }

        var beforeItem = FindCharacterItem(before, sourceArea.DisplayName, sourcePosition);
        if (beforeItem is null)
        {
            throw new InvalidOperationException("指定位置没有物品记录。");
        }

        if (beforeItem.MakeIndex != expectedMakeIndex || beforeItem.StdIndex != expectedStdIndex)
        {
            throw new InvalidOperationException("角色物品记录已变化，请刷新后重试。");
        }

        if (FindCharacterItem(before, targetArea.DisplayName, targetPosition) is not null)
        {
            throw new InvalidOperationException("目标位置已有物品，请选择空位置。");
        }

        var backup = await BackupCharacterRowsAsync(connection, source, before.Character.Id, before.Character.CharacterName, "character-item-move", cancellationToken).ConfigureAwait(false);
        var updatedRows = isSameArea
            ? await ExecuteCharacterUpdateAsync(
                connection,
                BuildItemMoveSql(source, sourceArea.TableName),
                command =>
                {
                    AddParameter(command, "@targetPosition", targetPosition);
                    AddParameter(command, "@playerId", before.Character.Id);
                    AddParameter(command, "@sourcePosition", sourcePosition);
                    AddParameter(command, "@makeIndex", expectedMakeIndex);
                    AddParameter(command, "@stdIndex", expectedStdIndex);
                },
                cancellationToken).ConfigureAwait(false)
            : await ExecuteItemCrossAreaMoveAsync(
                connection,
                source,
                sourceArea,
                targetArea,
                before.Character,
                beforeItem,
                targetPosition,
                cancellationToken).ConfigureAwait(false);
        if (updatedRows <= 0)
        {
            throw new InvalidOperationException("角色物品移动失败。");
        }

        var after = await ReadCharacterDetailAsync(connection, source, normalizedId, availability, cancellationToken).ConfigureAwait(false);
        var afterItem = FindCharacterItem(after, targetArea.DisplayName, targetPosition)
            ?? throw new InvalidOperationException("角色物品移动后未能重新读取。");
        if (afterItem.MakeIndex != beforeItem.MakeIndex || afterItem.StdIndex != beforeItem.StdIndex)
        {
            throw new InvalidOperationException("角色物品移动后读取到的记录与预期不一致。");
        }

        const string operation = "移动角色物品";
        var message = operation + "已完成：" + after.Character.CharacterName + " / " + FormatCharacterItemName(beforeItem) + " -> " + FormatCharacterItemName(afterItem);
        await WriteItemAuditAsync(
            actor,
            clientIp,
            operation,
            reason,
            before,
            after,
            beforeItem,
            afterItem,
            backup,
            cancellationToken).ConfigureAwait(false);

        return new AdminCharacterOperationResultDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            CharacterId = after.Character.Id,
            CharacterName = after.Character.CharacterName,
            Operation = operation,
            Result = "Success",
            Message = message,
            BackupFileCount = backup is null ? 0 : 1
        };
    }

    private CharacterDatabaseSource ResolveCharacterDatabaseSource()
    {
        var configPath = Path.Combine(options.BuildRoot, "DBServer", "dbsvr.conf");
        if (File.Exists(configPath))
        {
            var text = File.ReadAllText(configPath, Encoding.UTF8);
            var provider = ReadIniValue(text, "DataBase", "DbType");
            if (string.Equals(provider, "MySql", StringComparison.OrdinalIgnoreCase)
                || string.Equals(provider, "MySQL", StringComparison.OrdinalIgnoreCase))
            {
                var connectionString = ReadIniValue(text, "DataBase", "ConnectionString", "ConnctionString");
                if (string.IsNullOrWhiteSpace(connectionString))
                {
                    throw new InvalidOperationException("角色数据库服务已声明 MySQL，但连接配置为空。");
                }

                var builder = new MySqlConnectionStringBuilder(connectionString);
                return new CharacterDatabaseSource(
                    CharacterDatabaseProvider.MySql,
                    builder.ConnectionString,
                    string.IsNullOrWhiteSpace(builder.Database) ? "MySQL 角色库" : builder.Database,
                    "角色数据库服务");
            }

            var sqliteConnectionString = ReadIniValue(text, "DataBase", "SqliteConnctionString", "SqliteConnectionString")
                ?? DefaultSqliteConnectionString;
            var resolved = ResolveSqliteConnectionString(
                sqliteConnectionString,
                Path.GetDirectoryName(configPath) ?? options.BuildRoot,
                out var sqlitePath);
            return new CharacterDatabaseSource(
                CharacterDatabaseProvider.Sqlite,
                resolved,
                "SQLite 角色库",
                "角色数据库服务",
                sqlitePath);
        }

        var fallbackBase = Path.Combine(options.BuildRoot, "DBServer");
        var fallback = ResolveSqliteConnectionString(DefaultSqliteConnectionString, fallbackBase, out var fallbackPath);
        return new CharacterDatabaseSource(
            CharacterDatabaseProvider.Sqlite,
            fallback,
            "SQLite 角色库",
            "默认角色库",
            fallbackPath);
    }

    private static DbConnection CreateConnection(CharacterDatabaseSource source)
    {
        return source.Provider == CharacterDatabaseProvider.Sqlite
            ? new SqliteConnection(source.ConnectionString)
            : new MySqlConnection(source.ConnectionString);
    }

    private static async ValueTask<DbConnection> OpenExistingCharacterDatabaseAsync(
        CharacterDatabaseSource source,
        CancellationToken cancellationToken)
    {
        if (source.Provider == CharacterDatabaseProvider.Sqlite
            && !string.IsNullOrWhiteSpace(source.SqliteFilePath)
            && !File.Exists(source.SqliteFilePath))
        {
            throw new FileNotFoundException("SQLite 角色库文件不存在。", source.SqliteFilePath);
        }

        var connection = CreateConnection(source);
        try
        {
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            if (!await TableExistsAsync(connection, source, CharacterTableName, cancellationToken).ConfigureAwait(false))
            {
                throw new InvalidOperationException("角色表尚未初始化，无法执行角色管理。");
            }

            return connection;
        }
        catch
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    private static async ValueTask<CharacterTableAvailability> ReadAvailabilityAsync(
        DbConnection connection,
        CharacterDatabaseSource source,
        CancellationToken cancellationToken)
    {
        return new CharacterTableAvailability(
            await TableExistsAsync(connection, source, AbilityTableName, cancellationToken).ConfigureAwait(false),
            await TableExistsAsync(connection, source, BackpackTableName, cancellationToken).ConfigureAwait(false),
            await TableExistsAsync(connection, source, WarehouseTableName, cancellationToken).ConfigureAwait(false),
            await TableExistsAsync(connection, source, StdItemsTableName, cancellationToken).ConfigureAwait(false));
    }

    private static async ValueTask<CharacterStats> ReadCharacterStatsAsync(
        DbConnection connection,
        string keyword,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        var where = BuildKeywordWhere(command, keyword);
        command.CommandText = "SELECT COUNT(*) AS TotalCount, "
            + "SUM(CASE WHEN IFNULL(FLD_Deleted,0)=0 THEN 1 ELSE 0 END) AS ActiveCount, "
            + "SUM(CASE WHEN IFNULL(FLD_Deleted,0)<>0 THEN 1 ELSE 0 END) AS DeletedCount "
            + "FROM TBL_CHARACTER " + where + ";";
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            return new CharacterStats(0, 0, 0);
        }

        return new CharacterStats(
            ReadInt32(reader, "TotalCount"),
            ReadInt32(reader, "ActiveCount"),
            ReadInt32(reader, "DeletedCount"));
    }

    private static async ValueTask<List<AdminCharacterListItemDto>> ReadCharacterItemsAsync(
        DbConnection connection,
        string keyword,
        string status,
        int take,
        bool hasGameGold,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        var where = BuildKeywordWhere(command, keyword);
        var statusSql = status switch
        {
            "Active" => " AND IFNULL(FLD_Deleted,0)=0",
            "Deleted" => " AND IFNULL(FLD_Deleted,0)<>0",
            _ => string.Empty
        };
        if (where.Length == 0)
        {
            where = "WHERE 1=1";
        }

        AddParameter(command, "@take", take);
        command.CommandText = BuildCharacterListSelect(hasGameGold)
            + where
            + statusSql
            + " ORDER BY IFNULL(FLD_Deleted,0), FLD_LASTUPDATE DESC, Id DESC LIMIT @take;";
        var items = new List<AdminCharacterListItemDto>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            items.Add(ReadCharacterListItem(reader));
        }

        return items;
    }

    private static async ValueTask<CharacterLeaderboardAvailability> ReadLeaderboardAvailabilityAsync(
        DbConnection connection,
        CharacterDatabaseSource source,
        CancellationToken cancellationToken)
    {
        var characterColumns = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        var requiredCharacterColumns = LeaderboardBoards
            .SelectMany(static board => board.RequiredCharacterColumns)
            .Append("FLD_LoginID")
            .Append("FLD_CharName")
            .Append("FLD_Deleted")
            .Append("FLD_Level")
            .Append("FLD_ReLevel")
            .Append("FLD_Job")
            .Append("FLD_MapName")
            .Append("FLD_Gold")
            .Append("FLD_GamePoint")
            .Append("FLD_PkPoint")
            .Append("FLD_LASTUPDATE")
            .Distinct(StringComparer.OrdinalIgnoreCase);
        foreach (var column in requiredCharacterColumns)
        {
            characterColumns[column] = await ColumnExistsAsync(connection, source, CharacterTableName, column, cancellationToken).ConfigureAwait(false);
        }

        var abilityAvailable = await TableExistsAsync(connection, source, AbilityTableName, cancellationToken).ConfigureAwait(false);
        var abilityColumns = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        if (abilityAvailable)
        {
            foreach (var column in LeaderboardBoards.SelectMany(static board => board.RequiredAbilityColumns).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                abilityColumns[column] = await ColumnExistsAsync(connection, source, AbilityTableName, column, cancellationToken).ConfigureAwait(false);
            }
        }

        return new CharacterLeaderboardAvailability(characterColumns, abilityAvailable, abilityColumns);
    }

    private static IReadOnlyList<AdminCharacterLeaderboardBoardDto> BuildLeaderboardBoards(CharacterLeaderboardAvailability availability)
    {
        return LeaderboardBoards
            .Select(board => new AdminCharacterLeaderboardBoardDto
            {
                Key = board.Key,
                Name = board.Name,
                ValueLabel = board.ValueLabel,
                Description = board.Description,
                Available = IsLeaderboardBoardAvailable(board, availability),
                UnavailableReason = BuildLeaderboardBoardUnavailableReason(board, availability)
            })
            .ToArray();
    }

    private static CharacterLeaderboardBoardSpec? ResolveLeaderboardBoard(
        string requestedBoard,
        CharacterLeaderboardAvailability availability)
    {
        var requested = LeaderboardBoards.FirstOrDefault(board => string.Equals(board.Key, requestedBoard, StringComparison.OrdinalIgnoreCase));
        if (requested is not null && IsLeaderboardBoardAvailable(requested, availability))
        {
            return requested;
        }

        return LeaderboardBoards.FirstOrDefault(board => IsLeaderboardBoardAvailable(board, availability));
    }

    private static List<string> BuildLeaderboardWarnings(
        CharacterLeaderboardAvailability availability,
        CharacterLeaderboardBoardSpec? selected,
        string requestedBoard)
    {
        var warnings = new List<string>
        {
            "当前榜单来自角色数据库主档，只展示正常角色；不代表赛季榜、活动榜或运行态实时综合排行。"
        };

        if (!availability.GameGoldAvailable)
        {
            warnings.Add("当前角色库缺少元宝字段，元宝榜暂不可用。");
        }

        if (!availability.AbilityExperienceAvailable)
        {
            warnings.Add("当前角色库未提供可用经验字段，经验榜或等级同级经验排序会降级。");
        }

        if (selected is not null && !string.Equals(selected.Key, requestedBoard, StringComparison.OrdinalIgnoreCase))
        {
            var requested = LeaderboardBoards.FirstOrDefault(board => string.Equals(board.Key, requestedBoard, StringComparison.OrdinalIgnoreCase));
            if (requested is not null)
            {
                warnings.Add(requested.Name + "暂不可用，已切换到 " + selected.Name + "。");
            }
        }

        return warnings;
    }

    private static async ValueTask<CharacterLeaderboardStats> ReadLeaderboardStatsAsync(
        DbConnection connection,
        string keyword,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        var where = BuildLeaderboardWhere(command, keyword);
        command.CommandText = "SELECT "
            + "(SELECT COUNT(*) FROM TBL_CHARACTER WHERE IFNULL(FLD_Deleted,0)=0) AS ActiveCount, "
            + "COUNT(*) AS TotalMatchedCount "
            + "FROM TBL_CHARACTER c "
            + where
            + ";";
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            return new CharacterLeaderboardStats(0, 0);
        }

        return new CharacterLeaderboardStats(
            ReadInt32(reader, "ActiveCount"),
            ReadInt32(reader, "TotalMatchedCount"));
    }

    private static async ValueTask<int> ReadActiveCharacterCountAsync(
        DbConnection connection,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM TBL_CHARACTER WHERE IFNULL(FLD_Deleted,0)=0;";
        var value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return value is null || value is DBNull ? 0 : Convert.ToInt32(value, CultureInfo.InvariantCulture);
    }

    private static async ValueTask<List<AdminCharacterLeaderboardItemDto>> ReadLeaderboardItemsAsync(
        DbConnection connection,
        CharacterLeaderboardBoardSpec board,
        string keyword,
        int take,
        CharacterLeaderboardAvailability availability,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        var where = BuildLeaderboardWhere(command, keyword);
        AddParameter(command, "@take", take);
        var gameGoldColumn = availability.GameGoldAvailable ? "c.FLD_GameGold" : "0 AS FLD_GameGold";
        var join = board.RequiredAbilityColumns.Count > 0
            || (board.UseAbilityExperienceTieBreak && availability.AbilityExperienceAvailable)
                ? " LEFT JOIN TBL_CHARACTER_ABLITY a ON a.FLD_PlayerId=c.Id "
                : " ";
        var order = BuildLeaderboardOrder(board, availability);
        command.CommandText = "SELECT c.Id, c.FLD_LoginID, c.FLD_CharName, c.FLD_Level, c.FLD_ReLevel, "
            + "c.FLD_Job, c.FLD_MapName, c.FLD_Gold, "
            + gameGoldColumn
            + ", c.FLD_GamePoint, c.FLD_PkPoint, c.FLD_LASTUPDATE, "
            + board.ValueExpression
            + " AS BoardValue "
            + "FROM TBL_CHARACTER c"
            + join
            + where
            + " ORDER BY "
            + order
            + ", c.FLD_LASTUPDATE DESC, c.Id DESC LIMIT @take;";

        var items = new List<AdminCharacterLeaderboardItemDto>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        var rank = 0;
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rank++;
            var level = ReadInt32(reader, "FLD_Level");
            var reLevel = ReadInt32(reader, "FLD_ReLevel");
            var boardValue = ReadInt64(reader, "BoardValue");
            var job = ReadInt32(reader, "FLD_Job");
            items.Add(new AdminCharacterLeaderboardItemDto
            {
                Rank = rank,
                CharacterId = ReadInt64(reader, "Id"),
                LoginId = ReadString(reader, "FLD_LoginID"),
                CharacterName = ReadString(reader, "FLD_CharName"),
                Level = level,
                ReLevel = reLevel,
                JobName = FormatJob(job),
                MapName = ReadString(reader, "FLD_MapName"),
                BoardValue = boardValue,
                BoardValueText = FormatLeaderboardValue(board.Key, boardValue, level, reLevel),
                Gold = ReadInt64(reader, "FLD_Gold"),
                GameGold = ReadInt64(reader, "FLD_GameGold"),
                GamePoint = ReadInt64(reader, "FLD_GamePoint"),
                PkPoint = ReadInt32(reader, "FLD_PkPoint"),
                LastUpdatedAtUtc = ReadDateTimeOffset(reader, "FLD_LASTUPDATE")
            });
        }

        return items;
    }

    private static string BuildLeaderboardWhere(DbCommand command, string keyword)
    {
        var where = "WHERE IFNULL(c.FLD_Deleted,0)=0";
        if (string.IsNullOrWhiteSpace(keyword))
        {
            return where;
        }

        AddParameter(command, "@keyword", "%" + keyword.ToLowerInvariant() + "%");
        return where
            + " AND (LOWER(IFNULL(c.FLD_CharName,'')) LIKE @keyword OR LOWER(IFNULL(c.FLD_LoginID,'')) LIKE @keyword)";
    }

    private static string BuildLeaderboardOrder(
        CharacterLeaderboardBoardSpec board,
        CharacterLeaderboardAvailability availability)
    {
        if (board.UseAbilityExperienceTieBreak && availability.AbilityExperienceAvailable)
        {
            return board.OrderExpression + ", IFNULL(a.FLD_Exp,0) DESC";
        }

        return board.OrderExpression;
    }

    private static bool IsLeaderboardBoardAvailable(
        CharacterLeaderboardBoardSpec board,
        CharacterLeaderboardAvailability availability)
    {
        return HasLeaderboardCoreColumns(availability)
            && board.RequiredCharacterColumns.All(availability.HasCharacterColumn)
            && (board.RequiredAbilityColumns.Count == 0
                || (availability.AbilityTableAvailable && board.RequiredAbilityColumns.All(availability.HasAbilityColumn)));
    }

    private static bool HasLeaderboardCoreColumns(CharacterLeaderboardAvailability availability)
    {
        return availability.HasCharacterColumn("FLD_LoginID")
            && availability.HasCharacterColumn("FLD_CharName")
            && availability.HasCharacterColumn("FLD_Deleted")
            && availability.HasCharacterColumn("FLD_Level")
            && availability.HasCharacterColumn("FLD_ReLevel")
            && availability.HasCharacterColumn("FLD_Job")
            && availability.HasCharacterColumn("FLD_MapName")
            && availability.HasCharacterColumn("FLD_Gold")
            && availability.HasCharacterColumn("FLD_GamePoint")
            && availability.HasCharacterColumn("FLD_PkPoint")
            && availability.HasCharacterColumn("FLD_LASTUPDATE");
    }

    private static string BuildLeaderboardBoardUnavailableReason(
        CharacterLeaderboardBoardSpec board,
        CharacterLeaderboardAvailability availability)
    {
        var missing = new List<string>();
        foreach (var column in new[]
                 {
                     "FLD_LoginID",
                     "FLD_CharName",
                     "FLD_Deleted",
                     "FLD_Level",
                     "FLD_ReLevel",
                     "FLD_Job",
                     "FLD_MapName",
                     "FLD_Gold",
                     "FLD_GamePoint",
                     "FLD_PkPoint",
                     "FLD_LASTUPDATE"
                 })
        {
            if (!availability.HasCharacterColumn(column))
            {
                missing.Add(CharacterTableName + "." + column);
            }
        }

        foreach (var column in board.RequiredCharacterColumns)
        {
            if (!availability.HasCharacterColumn(column))
            {
                missing.Add(CharacterTableName + "." + column);
            }
        }

        if (board.RequiredAbilityColumns.Count > 0 && !availability.AbilityTableAvailable)
        {
            missing.Add(AbilityTableName);
        }
        else
        {
            foreach (var column in board.RequiredAbilityColumns)
            {
                if (!availability.HasAbilityColumn(column))
                {
                    missing.Add(AbilityTableName + "." + column);
                }
            }
        }

        return missing.Count == 0
            ? string.Empty
            : "缺少 " + string.Join("、", missing.Distinct(StringComparer.OrdinalIgnoreCase));
    }

    private static string FormatLeaderboardValue(string boardKey, long value, int level, int reLevel)
    {
        if (string.Equals(boardKey, "Level", StringComparison.OrdinalIgnoreCase))
        {
            return reLevel > 0
                ? reLevel.ToString(CultureInfo.InvariantCulture) + " 转 " + level.ToString(CultureInfo.InvariantCulture) + " 级"
                : level.ToString(CultureInfo.InvariantCulture) + " 级";
        }

        if (string.Equals(boardKey, "ReLevel", StringComparison.OrdinalIgnoreCase))
        {
            return reLevel.ToString(CultureInfo.InvariantCulture) + " 转";
        }

        return value.ToString("N0", CultureInfo.InvariantCulture);
    }

    private static async ValueTask<AdminCharacterDetailDto> ReadCharacterDetailAsync(
        DbConnection connection,
        CharacterDatabaseSource source,
        long characterId,
        CharacterTableAvailability availability,
        CancellationToken cancellationToken)
    {
        var hasGameGold = await ColumnExistsAsync(connection, source, CharacterTableName, "FLD_GameGold", cancellationToken).ConfigureAwait(false);
        var detail = await ReadCharacterBaseDetailAsync(connection, characterId, hasGameGold, availability, cancellationToken).ConfigureAwait(false);
        var ability = availability.AbilityAvailable
            ? await ReadAbilityAsync(connection, characterId, cancellationToken).ConfigureAwait(false)
            : null;
        var backpackItems = availability.BackpackAvailable
            ? await ReadItemRowsAsync(connection, BackpackTableName, "背包", true, availability.ItemNameAvailable, characterId, cancellationToken).ConfigureAwait(false)
            : Array.Empty<AdminCharacterItemDto>();
        var warehouseItems = availability.WarehouseAvailable
            ? await ReadItemRowsAsync(connection, WarehouseTableName, "仓库", false, availability.ItemNameAvailable, characterId, cancellationToken).ConfigureAwait(false)
            : Array.Empty<AdminCharacterItemDto>();
        var availableItems = await ReadItemCatalogAsync(connection, source, cancellationToken).ConfigureAwait(false);

        return detail with
        {
            Ability = ability,
            BackpackItems = backpackItems,
            WarehouseItems = warehouseItems,
            AvailableItems = availableItems
        };
    }

    private static async ValueTask<AdminCharacterDetailDto> ReadCharacterBaseDetailAsync(
        DbConnection connection,
        long characterId,
        bool hasGameGold,
        CharacterTableAvailability availability,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = BuildCharacterDetailSelect(hasGameGold)
            + "WHERE Id=@id LIMIT 1;";
        AddParameter(command, "@id", characterId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            throw new InvalidOperationException("未找到指定角色。");
        }

        return new AdminCharacterDetailDto
        {
            Character = ReadCharacterListItem(reader),
            HomeMapName = ReadString(reader, "FLD_HomeMap"),
            HomeX = ReadInt32(reader, "FLD_HomeX"),
            HomeY = ReadInt32(reader, "FLD_HomeY"),
            Direction = ReadInt32(reader, "FLD_Dir"),
            Hair = ReadInt32(reader, "FLD_Hair"),
            AttackMode = ReadInt32(reader, "FLD_AttatckMode"),
            FightZoneDieCount = ReadInt32(reader, "FLD_FightZoneDieCount"),
            BodyLuck = ReadInt32(reader, "FLD_BodyLuck"),
            IncHealth = ReadInt32(reader, "FLD_IncHealth"),
            IncSpell = ReadInt32(reader, "FLD_IncSpell"),
            IncHealing = ReadInt32(reader, "FLD_IncHealing"),
            CreditPoint = ReadInt32(reader, "FLD_CreditPoint"),
            BonusPoint = ReadInt32(reader, "FLD_BonusPoint"),
            HungerStatus = ReadInt32(reader, "FLD_HungerStatus"),
            PaymentPoint = ReadInt32(reader, "FLD_PayMentPoint"),
            LockLogon = ReadInt32(reader, "FLD_LockLogon"),
            MarryCount = ReadInt32(reader, "FLD_MarryCount"),
            AllowGroup = ReadBoolean(reader, "FLD_AllowGroup"),
            AllowGroupRecall = ReadBoolean(reader, "FLD_AllowGroupReCall"),
            GroupRecallTime = ReadInt32(reader, "FLD_GroupRcallTime"),
            AllowGuildRecall = ReadBoolean(reader, "FLD_AllowGuildReCall"),
            IsMaster = ReadBoolean(reader, "FLD_IsMaster"),
            MasterName = ReadString(reader, "FLD_MasterName"),
            DearName = ReadString(reader, "FLD_DearName"),
            StoragePasswordStatus = string.IsNullOrWhiteSpace(ReadString(reader, "FLD_StoragePwd")) ? "未设置" : "已设置",
            AbilityAvailable = availability.AbilityAvailable,
            BackpackAvailable = availability.BackpackAvailable,
            WarehouseAvailable = availability.WarehouseAvailable,
            ItemNameAvailable = availability.ItemNameAvailable,
            GameGoldAvailable = hasGameGold
        };
    }

    private static async ValueTask<AdminCharacterAbilityDto?> ReadAbilityAsync(
        DbConnection connection,
        long characterId,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT FLD_Level, FLD_Ac, FLD_Mac, FLD_Dc, FLD_Mc, FLD_Sc, "
            + "FLD_Hp, FLD_Mp, FLD_MaxHP, FLD_MAxMP AS FLD_MaxMP, FLD_Exp, FLD_MaxExp, "
            + "FLD_Weight, FLD_MaxWeight, FLD_WearWeight, FLD_MaxWearWeight, FLD_HandWeight, FLD_MaxHandWeight, FLD_ModifyTime "
            + "FROM TBL_CHARACTER_ABLITY WHERE FLD_PlayerId=@playerId LIMIT 1;";
        AddParameter(command, "@playerId", characterId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            return null;
        }

        return new AdminCharacterAbilityDto
        {
            Level = ReadInt32(reader, "FLD_Level"),
            Ac = ReadInt32(reader, "FLD_Ac"),
            Mac = ReadInt32(reader, "FLD_Mac"),
            Dc = ReadInt32(reader, "FLD_Dc"),
            Mc = ReadInt32(reader, "FLD_Mc"),
            Sc = ReadInt32(reader, "FLD_Sc"),
            Hp = ReadInt32(reader, "FLD_Hp"),
            Mp = ReadInt32(reader, "FLD_Mp"),
            MaxHp = ReadInt32(reader, "FLD_MaxHP"),
            MaxMp = ReadInt32(reader, "FLD_MaxMP"),
            Exp = ReadInt64(reader, "FLD_Exp"),
            MaxExp = ReadInt64(reader, "FLD_MaxExp"),
            Weight = ReadInt32(reader, "FLD_Weight"),
            MaxWeight = ReadInt32(reader, "FLD_MaxWeight"),
            WearWeight = ReadInt32(reader, "FLD_WearWeight"),
            MaxWearWeight = ReadInt32(reader, "FLD_MaxWearWeight"),
            HandWeight = ReadInt32(reader, "FLD_HandWeight"),
            MaxHandWeight = ReadInt32(reader, "FLD_MaxHandWeight"),
            ModifyTimeUtc = ReadDateTimeOffset(reader, "FLD_ModifyTime")
        };
    }

    private static async ValueTask<IReadOnlyList<AdminCharacterItemDto>> ReadItemRowsAsync(
        DbConnection connection,
        string tableName,
        string area,
        bool includeCharacterName,
        bool itemNameAvailable,
        long characterId,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        var characterNameColumn = includeCharacterName
            ? "IFNULL(i.FLD_CHARNAME,'') AS CharacterName, "
            : "'' AS CharacterName, ";
        var itemNameColumn = itemNameAvailable
            ? "IFNULL(s.Name,'') AS ItemName, "
            : "'' AS ItemName, ";
        var join = itemNameAvailable
            ? " LEFT JOIN TBL_StdItems s ON i.FLD_STDINDEX=s.Idx "
            : " ";
        var valueColumns = string.Join(", ", Enumerable.Range(0, 14).Select(static index => "i.FLD_VALUE" + index.ToString(CultureInfo.InvariantCulture)));
        command.CommandText = "SELECT i.FLD_PLAYERID, "
            + characterNameColumn
            + "i.FLD_POSITION, i.FLD_MAKEINDEX, i.FLD_STDINDEX, "
            + itemNameColumn
            + "i.FLD_DURA, i.FLD_DURAMAX, "
            + valueColumns
            + " FROM "
            + tableName
            + " i"
            + join
            + "WHERE i.FLD_PLAYERID=@playerId ORDER BY i.FLD_POSITION, i.FLD_MAKEINDEX LIMIT @take;";
        AddParameter(command, "@playerId", characterId);
        AddParameter(command, "@take", MaxItemRows);
        var items = new List<AdminCharacterItemDto>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var values = new int[14];
            for (var index = 0; index < values.Length; index++)
            {
                values[index] = ReadInt32(reader, "FLD_VALUE" + index.ToString(CultureInfo.InvariantCulture));
            }

            items.Add(new AdminCharacterItemDto
            {
                Area = area,
                PlayerId = ReadInt64(reader, "FLD_PLAYERID"),
                CharacterName = ReadString(reader, "CharacterName"),
                Position = ReadInt32(reader, "FLD_POSITION"),
                MakeIndex = ReadInt64(reader, "FLD_MAKEINDEX"),
                StdIndex = ReadInt32(reader, "FLD_STDINDEX"),
                ItemName = ReadString(reader, "ItemName"),
                Dura = ReadInt32(reader, "FLD_DURA"),
                DuraMax = ReadInt32(reader, "FLD_DURAMAX"),
                Values = values
            });
        }

        return items;
    }

    private static async ValueTask<IReadOnlyList<AdminCharacterItemCatalogItemDto>> ReadItemCatalogAsync(
        DbConnection connection,
        CharacterDatabaseSource source,
        CancellationToken cancellationToken)
    {
        var result = new List<AdminCharacterItemCatalogItemDto>();
        if (!await HasStdItemCatalogAsync(connection, source, cancellationToken).ConfigureAwait(false))
        {
            return result;
        }

        var hasDuraMax = await ColumnExistsAsync(connection, source, StdItemsTableName, "DuraMax", cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT "
            + QuoteIdentifier(source, "Idx")
            + ", "
            + QuoteIdentifier(source, "Name")
            + ", "
            + (hasDuraMax ? QuoteIdentifier(source, "DuraMax") : "0")
            + " AS "
            + QuoteIdentifier(source, "DuraMax")
            + " FROM "
            + QuoteIdentifier(source, StdItemsTableName)
            + " WHERE "
            + QuoteIdentifier(source, "Idx")
            + " IS NOT NULL ORDER BY "
            + QuoteIdentifier(source, "Idx")
            + ";";
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var item = ReadItemCatalogItem(reader);
            if (item.StdIndex > 0 && item.ItemName.Length > 0)
            {
                result.Add(item);
            }
        }

        return result;
    }

    private static async ValueTask<AdminCharacterItemCatalogItemDto?> ReadItemCatalogItemAsync(
        DbConnection connection,
        CharacterDatabaseSource source,
        int stdIndex,
        CancellationToken cancellationToken)
    {
        if (!await HasStdItemCatalogAsync(connection, source, cancellationToken).ConfigureAwait(false))
        {
            return null;
        }

        var hasDuraMax = await ColumnExistsAsync(connection, source, StdItemsTableName, "DuraMax", cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT "
            + QuoteIdentifier(source, "Idx")
            + ", "
            + QuoteIdentifier(source, "Name")
            + ", "
            + (hasDuraMax ? QuoteIdentifier(source, "DuraMax") : "0")
            + " AS "
            + QuoteIdentifier(source, "DuraMax")
            + " FROM "
            + QuoteIdentifier(source, StdItemsTableName)
            + " WHERE "
            + QuoteIdentifier(source, "Idx")
            + "=@stdIndex LIMIT 1;";
        AddParameter(command, "@stdIndex", stdIndex);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            return null;
        }

        var item = ReadItemCatalogItem(reader);
        return item.StdIndex > 0 && item.ItemName.Length > 0 ? item : null;
    }

    private static async ValueTask<bool> HasStdItemCatalogAsync(
        DbConnection connection,
        CharacterDatabaseSource source,
        CancellationToken cancellationToken)
    {
        return await TableExistsAsync(connection, source, StdItemsTableName, cancellationToken).ConfigureAwait(false)
            && await ColumnExistsAsync(connection, source, StdItemsTableName, "Idx", cancellationToken).ConfigureAwait(false)
            && await ColumnExistsAsync(connection, source, StdItemsTableName, "Name", cancellationToken).ConfigureAwait(false);
    }

    private static AdminCharacterItemCatalogItemDto ReadItemCatalogItem(DbDataReader reader)
    {
        return new AdminCharacterItemCatalogItemDto
        {
            StdIndex = ReadInt32(reader, "Idx"),
            ItemName = ReadString(reader, "Name").Trim(),
            DuraMax = NormalizeItemCatalogDuraMax(ReadInt32(reader, "DuraMax"))
        };
    }

    private async ValueTask<AdminBackupRecordDto?> BackupCharacterRowsAsync(
        DbConnection connection,
        CharacterDatabaseSource source,
        long characterId,
        string characterName,
        string operationKey,
        CancellationToken cancellationToken)
    {
        var timestamp = DateTimeOffset.UtcNow.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
        var backupDirectory = Path.Combine(options.BackupRoot, timestamp + "-" + MakeSafeFileName(operationKey) + "-presave");
        Directory.CreateDirectory(backupDirectory);
        var backupPath = Path.Combine(backupDirectory, "character-" + characterId.ToString(CultureInfo.InvariantCulture) + "-" + MakeSafeFileName(characterName) + ".sql");
        var totalRows = 0;
        await using (var stream = File.Create(backupPath))
        await using (var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)))
        {
            await writer.WriteLineAsync("-- LyoMir2 AdminWeb character recovery package").ConfigureAwait(false);
            await writer.WriteLineAsync("-- Provider: " + source.DisplayProvider).ConfigureAwait(false);
            await writer.WriteLineAsync("-- CharacterId: " + characterId.ToString(CultureInfo.InvariantCulture)).ConfigureAwait(false);
            await writer.WriteLineAsync("-- CharacterName: " + characterName).ConfigureAwait(false);
            await writer.WriteLineAsync("-- CreatedUtc: " + DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture)).ConfigureAwait(false);
            await writer.WriteLineAsync().ConfigureAwait(false);

            foreach (var plan in BackupTables)
            {
                if (!await TableExistsAsync(connection, source, plan.TableName, cancellationToken).ConfigureAwait(false))
                {
                    continue;
                }

                await writer.WriteLineAsync("DELETE FROM "
                    + QuoteIdentifier(source, plan.TableName)
                    + " WHERE "
                    + QuoteIdentifier(source, plan.FilterColumn)
                    + "="
                    + FormatSqlLiteral(source, characterId)
                    + ";").ConfigureAwait(false);
                totalRows += await WriteTableRowsAsync(connection, source, writer, plan, characterId, cancellationToken).ConfigureAwait(false);
                await writer.WriteLineAsync().ConfigureAwait(false);
            }
        }

        if (totalRows == 0)
        {
            TryDeleteFile(backupPath);
            return null;
        }

        var info = new FileInfo(backupPath);
        return new AdminBackupRecordDto
        {
            CreatedAtUtc = DateTimeOffset.UtcNow,
            SourcePath = source.SourceName + ":角色:" + characterName,
            BackupPath = backupPath,
            Sha256 = await ComputeSha256Async(backupPath, cancellationToken).ConfigureAwait(false),
            SizeBytes = info.Length
        };
    }

    private async ValueTask<List<AdminCharacterRecoveryPackageDto>> ReadCharacterRecoveryPackagesAsync(
        long characterId,
        int take,
        CancellationToken cancellationToken)
    {
        var backupRoot = Path.GetFullPath(options.BackupRoot);
        if (!Directory.Exists(backupRoot))
        {
            return new List<AdminCharacterRecoveryPackageDto>();
        }

        var prefix = "character-" + characterId.ToString(CultureInfo.InvariantCulture) + "-";
        var paths = Directory.EnumerateFiles(backupRoot, prefix + "*.sql", SearchOption.AllDirectories)
            .Where(path => IsCharacterRecoveryPackagePath(characterId, path))
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .Take(take)
            .ToArray();
        var result = new List<AdminCharacterRecoveryPackageDto>(paths.Length);
        foreach (var path in paths)
        {
            cancellationToken.ThrowIfCancellationRequested();
            result.Add(await BuildCharacterRecoveryPackageAsync(characterId, path, cancellationToken).ConfigureAwait(false));
        }

        return result;
    }

    private async ValueTask<AdminCharacterRecoveryPackageDto> BuildCharacterRecoveryPackageAsync(
        long characterId,
        string path,
        CancellationToken cancellationToken)
    {
        var fullPath = ResolveCharacterRecoveryPackagePath(characterId, path);
        var lines = await File.ReadAllLinesAsync(fullPath, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
        var metadata = ReadCharacterRecoveryMetadata(lines, characterId);
        var info = new FileInfo(fullPath);
        var statements = ExtractSqlStatements(lines);
        return new AdminCharacterRecoveryPackageDto
        {
            BackupPath = fullPath,
            FileName = info.Name,
            CharacterId = metadata.CharacterId,
            CharacterName = metadata.CharacterName,
            CreatedAtUtc = metadata.CreatedAtUtc,
            SizeBytes = info.Length,
            Sha256 = await ComputeSha256Async(fullPath, cancellationToken).ConfigureAwait(false),
            StatementCount = statements.Count,
            Summary = BuildCharacterRecoverySummary(metadata, statements.Count)
        };
    }

    private async ValueTask<AdminCharacterRecoveryPreviewDto> BuildCharacterRecoveryPreviewAsync(
        long characterId,
        string path,
        CancellationToken cancellationToken)
    {
        var fullPath = ResolveCharacterRecoveryPackagePath(characterId, path);
        var lines = await File.ReadAllLinesAsync(fullPath, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
        var metadata = ReadCharacterRecoveryMetadata(lines, characterId);
        var info = new FileInfo(fullPath);
        var statements = ExtractSqlStatements(lines);
        var blockReason = BuildCharacterRecoveryBlockReason(characterId, metadata, statements);
        var canRestore = blockReason is null;
        return new AdminCharacterRecoveryPreviewDto
        {
            BackupPath = fullPath,
            CharacterId = metadata.CharacterId,
            CharacterName = metadata.CharacterName,
            CreatedAtUtc = metadata.CreatedAtUtc,
            SizeBytes = info.Length,
            Sha256 = await ComputeSha256Async(fullPath, cancellationToken).ConfigureAwait(false),
            StatementCount = statements.Count,
            SqlStatements = statements,
            CanRestore = canRestore,
            BlockReason = blockReason ?? string.Empty,
            Summary = BuildCharacterRecoverySummary(metadata, statements.Count)
        };
    }

    private string ResolveCharacterRecoveryPackagePath(long characterId, string path)
    {
        var fullPath = AdminPathGuard.RequirePathUnderRoot(options.BackupRoot, path);
        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException("角色恢复包不存在。", fullPath);
        }

        if (!IsCharacterRecoveryPackagePath(characterId, fullPath))
        {
            throw new InvalidOperationException("该文件不是当前角色的恢复包。");
        }

        return fullPath;
    }

    private static bool IsCharacterRecoveryPackagePath(long characterId, string path)
    {
        var fileName = Path.GetFileName(path);
        var directoryName = Path.GetFileName(Path.GetDirectoryName(path) ?? string.Empty);
        return fileName.StartsWith("character-" + characterId.ToString(CultureInfo.InvariantCulture) + "-", StringComparison.OrdinalIgnoreCase)
            && fileName.EndsWith(".sql", StringComparison.OrdinalIgnoreCase)
            && directoryName.Contains("-character-", StringComparison.OrdinalIgnoreCase)
            && directoryName.EndsWith("-presave", StringComparison.OrdinalIgnoreCase);
    }

    private static CharacterRecoveryMetadata ReadCharacterRecoveryMetadata(IReadOnlyList<string> lines, long fallbackCharacterId)
    {
        var characterId = fallbackCharacterId;
        var characterName = string.Empty;
        DateTimeOffset? createdAtUtc = null;
        foreach (var line in lines)
        {
            var trimmed = line.Trim();
            if (!trimmed.StartsWith("--", StringComparison.Ordinal))
            {
                continue;
            }

            var content = trimmed[2..].Trim();
            if (content.StartsWith("CharacterId:", StringComparison.OrdinalIgnoreCase)
                && long.TryParse(content["CharacterId:".Length..].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedCharacterId))
            {
                characterId = parsedCharacterId;
            }
            else if (content.StartsWith("CharacterName:", StringComparison.OrdinalIgnoreCase))
            {
                characterName = content["CharacterName:".Length..].Trim();
            }
            else if (content.StartsWith("CreatedUtc:", StringComparison.OrdinalIgnoreCase)
                && DateTimeOffset.TryParse(content["CreatedUtc:".Length..].Trim(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsedCreatedAt))
            {
                createdAtUtc = parsedCreatedAt.ToUniversalTime();
            }
        }

        return new CharacterRecoveryMetadata(characterId, characterName, createdAtUtc);
    }

    private static IReadOnlyList<string> ExtractSqlStatements(IEnumerable<string> lines)
    {
        return lines
            .Select(static line => line.Trim())
            .Where(static line => line.Length > 0 && !line.StartsWith("--", StringComparison.Ordinal))
            .ToArray();
    }

    private static string BuildCharacterRecoverySummary(CharacterRecoveryMetadata metadata, int statementCount)
    {
        var characterName = string.IsNullOrWhiteSpace(metadata.CharacterName)
            ? "角色#" + metadata.CharacterId.ToString(CultureInfo.InvariantCulture)
            : metadata.CharacterName;
        return characterName + " / SQL " + statementCount.ToString(CultureInfo.InvariantCulture) + " 条";
    }

    private static string? BuildCharacterRecoveryBlockReason(
        long characterId,
        CharacterRecoveryMetadata metadata,
        IReadOnlyList<string> statements)
    {
        if (metadata.CharacterId != characterId)
        {
            return "恢复包记录的角色编号与当前角色不一致。";
        }

        if (statements.Count < 2)
        {
            return "角色恢复包必须至少包含删除当前角色主档和写回当前角色主档的 SQL。";
        }

        var hasCharacterDelete = false;
        var hasCharacterInsert = false;
        foreach (var statement in statements)
        {
            if (statement.Any(static ch => char.IsControl(ch) && ch != '\t'))
            {
                return "恢复包 SQL 包含不可见控制字符，不能自动执行。";
            }

            if (!HasSingleTerminatingStatementSemicolon(statement))
            {
                return "恢复包 SQL 必须是单条语句，且只能在末尾使用分号。";
            }

            if (MatchesCharacterRecoveryDeleteStatement(statement, characterId, out var deletePlan))
            {
                hasCharacterDelete |= string.Equals(deletePlan.TableName, CharacterTableName, StringComparison.OrdinalIgnoreCase);
                continue;
            }

            if (MatchesCharacterRecoveryInsertStatement(statement, characterId, out var insertPlan))
            {
                hasCharacterInsert |= string.Equals(insertPlan.TableName, CharacterTableName, StringComparison.OrdinalIgnoreCase);
                continue;
            }

            return "恢复包 SQL 只能删除或写回当前角色主档、属性、背包和仓库数据。";
        }

        if (!hasCharacterDelete || !hasCharacterInsert)
        {
            return "角色恢复包必须包含当前角色主档的删除和写回语句。";
        }

        return null;
    }

    private static bool MatchesCharacterRecoveryDeleteStatement(
        string statement,
        long characterId,
        out CharacterBackupTablePlan plan)
    {
        plan = null!;
        var normalized = NormalizeSqlIdentifierQuotes(statement);
        var match = Regex.Match(
            normalized,
            "^DELETE\\s+FROM\\s+(?<table>[A-Za-z0-9_]+)\\s+WHERE\\s+(?<column>[A-Za-z0-9_]+)\\s*=\\s*(?<value>[^;]+)\\s*;\\s*$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Singleline);
        if (!match.Success)
        {
            return false;
        }

        var matchedPlan = FindCharacterBackupPlan(match.Groups["table"].Value, match.Groups["column"].Value);
        if (matchedPlan is null || !MatchesSqlLiteralLong(match.Groups["value"].Value, characterId))
        {
            return false;
        }

        plan = matchedPlan;
        return true;
    }

    private static bool MatchesCharacterRecoveryInsertStatement(
        string statement,
        long characterId,
        out CharacterBackupTablePlan plan)
    {
        plan = null!;
        var normalized = NormalizeSqlIdentifierQuotes(statement);
        var match = Regex.Match(
            normalized,
            "^INSERT\\s+INTO\\s+(?<table>[A-Za-z0-9_]+)\\s*\\((?<columns>.+)\\)\\s+VALUES\\s*\\((?<values>.+)\\)\\s*;\\s*$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Singleline);
        if (!match.Success)
        {
            return false;
        }

        var matchedPlan = BackupTables.FirstOrDefault(item => string.Equals(item.TableName, match.Groups["table"].Value, StringComparison.OrdinalIgnoreCase));
        if (matchedPlan is null)
        {
            return false;
        }

        var columns = SplitSqlList(match.Groups["columns"].Value);
        var values = SplitSqlList(match.Groups["values"].Value);
        if (columns.Count != values.Count)
        {
            return false;
        }

        var filterIndex = -1;
        for (var index = 0; index < columns.Count; index++)
        {
            if (string.Equals(columns[index].Trim(), matchedPlan.FilterColumn, StringComparison.OrdinalIgnoreCase))
            {
                filterIndex = index;
                break;
            }
        }

        if (filterIndex < 0 || !MatchesSqlLiteralLong(values[filterIndex], characterId))
        {
            return false;
        }

        plan = matchedPlan;
        return true;
    }

    private static CharacterBackupTablePlan? FindCharacterBackupPlan(string tableName, string filterColumn)
    {
        return BackupTables.FirstOrDefault(item =>
            string.Equals(item.TableName, tableName, StringComparison.OrdinalIgnoreCase)
            && string.Equals(item.FilterColumn, filterColumn, StringComparison.OrdinalIgnoreCase));
    }

    private static IReadOnlyList<string> SplitSqlList(string text)
    {
        var result = new List<string>();
        var start = 0;
        var inString = false;
        for (var index = 0; index < text.Length; index++)
        {
            var ch = text[index];
            if (inString)
            {
                if (ch == '\\' && index + 1 < text.Length)
                {
                    index++;
                    continue;
                }

                if (ch == '\'')
                {
                    if (index + 1 < text.Length && text[index + 1] == '\'')
                    {
                        index++;
                        continue;
                    }

                    inString = false;
                }

                continue;
            }

            if (ch == '\'')
            {
                inString = true;
                continue;
            }

            if (ch == ',')
            {
                result.Add(text[start..index].Trim());
                start = index + 1;
            }
        }

        result.Add(text[start..].Trim());
        return result;
    }

    private static bool MatchesSqlLiteralLong(string text, long expected)
    {
        var normalized = text.Trim().Trim('\'');
        return long.TryParse(normalized, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
            && value == expected;
    }

    private static string NormalizeSqlIdentifierQuotes(string statement)
    {
        return statement
            .Replace("`", string.Empty, StringComparison.Ordinal)
            .Replace("\"", string.Empty, StringComparison.Ordinal)
            .Replace("[", string.Empty, StringComparison.Ordinal)
            .Replace("]", string.Empty, StringComparison.Ordinal);
    }

    private static bool HasSingleTerminatingStatementSemicolon(string statement)
    {
        var semicolonIndex = -1;
        var inString = false;
        for (var index = 0; index < statement.Length; index++)
        {
            var ch = statement[index];
            if (inString)
            {
                if (ch == '\\' && index + 1 < statement.Length)
                {
                    index++;
                    continue;
                }

                if (ch == '\'')
                {
                    if (index + 1 < statement.Length && statement[index + 1] == '\'')
                    {
                        index++;
                        continue;
                    }

                    inString = false;
                }

                continue;
            }

            if (ch == '\'')
            {
                inString = true;
                continue;
            }

            if (ch == ';')
            {
                if (semicolonIndex >= 0)
                {
                    return false;
                }

                semicolonIndex = index;
            }
        }

        return semicolonIndex >= 0
            && statement[(semicolonIndex + 1)..].Trim().Length == 0
            && !inString;
    }

    private static async ValueTask<int> WriteTableRowsAsync(
        DbConnection connection,
        CharacterDatabaseSource source,
        StreamWriter writer,
        CharacterBackupTablePlan plan,
        long characterId,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM "
            + QuoteIdentifier(source, plan.TableName)
            + " WHERE "
            + QuoteIdentifier(source, plan.FilterColumn)
            + "=@playerId;";
        AddParameter(command, "@playerId", characterId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        var columns = Enumerable.Range(0, reader.FieldCount)
            .Select(reader.GetName)
            .ToArray();
        var rowCount = 0;
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var values = new string[reader.FieldCount];
            for (var index = 0; index < reader.FieldCount; index++)
            {
                values[index] = FormatSqlLiteral(source, reader.GetValue(index));
            }

            await writer.WriteLineAsync("INSERT INTO "
                + QuoteIdentifier(source, plan.TableName)
                + " ("
                + string.Join(", ", columns.Select(column => QuoteIdentifier(source, column)))
                + ") VALUES ("
                + string.Join(", ", values)
                + ");").ConfigureAwait(false);
            rowCount++;
        }

        return rowCount;
    }

    private static async ValueTask<int> ExecuteCharacterUpdateAsync(
        DbConnection connection,
        string sql,
        Action<DbCommand> configure,
        CancellationToken cancellationToken)
    {
        return await ExecuteCharacterUpdateAsync(connection, null, sql, configure, cancellationToken).ConfigureAwait(false);
    }

    private static async ValueTask<int> ExecuteCharacterUpdateAsync(
        DbConnection connection,
        DbTransaction? transaction,
        string sql,
        Action<DbCommand> configure,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        configure(command);
        return await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async ValueTask<int> ExecuteCharacterRecoveryStatementsAsync(
        DbConnection connection,
        IReadOnlyList<string> statements,
        CancellationToken cancellationToken)
    {
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        var executedStatements = 0;
        try
        {
            foreach (var statement in statements)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await using var command = connection.CreateCommand();
                command.Transaction = transaction;
                command.CommandText = statement;
                await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                executedStatements++;
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return executedStatements;
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None).ConfigureAwait(false);
            throw;
        }
    }

    private static async ValueTask<int> ExecuteItemCrossAreaMoveAsync(
        DbConnection connection,
        CharacterDatabaseSource source,
        CharacterItemArea sourceArea,
        CharacterItemArea targetArea,
        AdminCharacterListItemDto character,
        AdminCharacterItemDto item,
        int targetPosition,
        CancellationToken cancellationToken)
    {
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var values = NormalizeExistingItemValues(item.Values);
            var insertedRows = await ExecuteCharacterUpdateAsync(
                connection,
                transaction,
                BuildItemInsertSql(source, targetArea.TableName, targetArea.IncludeCharacterName),
                command =>
                {
                    AddParameter(command, "@playerId", character.Id);
                    if (targetArea.IncludeCharacterName)
                    {
                        AddParameter(command, "@characterName", character.CharacterName);
                    }

                    AddParameter(command, "@position", targetPosition);
                    AddParameter(command, "@makeIndex", item.MakeIndex);
                    AddParameter(command, "@stdIndex", item.StdIndex);
                    AddParameter(command, "@dura", item.Dura);
                    AddParameter(command, "@duraMax", item.DuraMax);
                    for (var index = 0; index < values.Length; index++)
                    {
                        AddParameter(command, "@value" + index.ToString(CultureInfo.InvariantCulture), values[index]);
                    }
                },
                cancellationToken).ConfigureAwait(false);
            if (insertedRows <= 0)
            {
                throw new InvalidOperationException("角色物品跨区域写入目标失败。");
            }

            var deletedRows = await ExecuteCharacterUpdateAsync(
                connection,
                transaction,
                BuildItemDeleteSql(source, sourceArea.TableName),
                command =>
                {
                    AddParameter(command, "@playerId", character.Id);
                    AddParameter(command, "@position", item.Position);
                    AddParameter(command, "@makeIndex", item.MakeIndex);
                    AddParameter(command, "@stdIndex", item.StdIndex);
                },
                cancellationToken).ConfigureAwait(false);
            if (deletedRows <= 0)
            {
                throw new InvalidOperationException("角色物品跨区域删除来源失败。");
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return insertedRows + deletedRows;
        }
        catch
        {
            try
            {
                await transaction.RollbackAsync(CancellationToken.None).ConfigureAwait(false);
            }
            catch (InvalidOperationException)
            {
            }

            throw;
        }
    }

    private static async ValueTask<long> AllocateCharacterItemMakeIndexAsync(
        DbConnection connection,
        CharacterDatabaseSource source,
        CancellationToken cancellationToken)
    {
        var max = (long)(int.MaxValue / 2);
        max = Math.Max(max, await ReadMaxItemMakeIndexAsync(connection, source, BackpackTableName, "FLD_MAKEINDEX", cancellationToken).ConfigureAwait(false));
        max = Math.Max(max, await ReadMaxItemMakeIndexAsync(connection, source, WarehouseTableName, "FLD_MAKEINDEX", cancellationToken).ConfigureAwait(false));
        max = Math.Max(max, await ReadMaxHeroSnapshotMakeIndexAsync(connection, source, cancellationToken).ConfigureAwait(false));
        if (max >= int.MaxValue - 1L)
        {
            throw new InvalidOperationException("物品 MakeIndex 已接近上限，不能自动分配新编号。");
        }

        return max + 1L;
    }

    private static async ValueTask<long> ReadMaxItemMakeIndexAsync(
        DbConnection connection,
        CharacterDatabaseSource source,
        string tableName,
        string columnName,
        CancellationToken cancellationToken)
    {
        if (!await TableExistsAsync(connection, source, tableName, cancellationToken).ConfigureAwait(false)
            || !await ColumnExistsAsync(connection, source, tableName, columnName, cancellationToken).ConfigureAwait(false))
        {
            return 0;
        }

        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT COALESCE(MAX("
            + QuoteIdentifier(source, columnName)
            + "),0) FROM "
            + QuoteIdentifier(source, tableName)
            + ";";
        var value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return value is null || value is DBNull ? 0 : Math.Max(0, Convert.ToInt64(value, CultureInfo.InvariantCulture));
    }

    private static async ValueTask<long> ReadMaxHeroSnapshotMakeIndexAsync(
        DbConnection connection,
        CharacterDatabaseSource source,
        CancellationToken cancellationToken)
    {
        const string heroTableName = "TBL_LIMITED_HERO";
        const string snapshotColumnName = "FLD_SNAPSHOT";
        if (!await TableExistsAsync(connection, source, heroTableName, cancellationToken).ConfigureAwait(false)
            || !await ColumnExistsAsync(connection, source, heroTableName, snapshotColumnName, cancellationToken).ConfigureAwait(false))
        {
            return 0;
        }

        var max = 0L;
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT "
            + QuoteIdentifier(source, snapshotColumnName)
            + " FROM "
            + QuoteIdentifier(source, heroTableName)
            + " WHERE "
            + QuoteIdentifier(source, snapshotColumnName)
            + " IS NOT NULL AND "
            + QuoteIdentifier(source, snapshotColumnName)
            + "<>'';";
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var snapshotText = ReadString(reader, snapshotColumnName);
            if (string.IsNullOrWhiteSpace(snapshotText))
            {
                continue;
            }

            try
            {
                var snapshot = ProtoBufDecoder.DeSerialize<TLimitedHeroData>(Convert.FromBase64String(snapshotText.Trim()));
                if (snapshot is not null)
                {
                    max = Math.Max(max, ReadMaxSnapshotItemMakeIndex(snapshot.HumItems));
                    max = Math.Max(max, ReadMaxSnapshotItemMakeIndex(snapshot.BagItems));
                    max = Math.Max(max, ReadMaxSnapshotItemMakeIndex(snapshot.StorageItems));
                }
            }
            catch (Exception ex) when (ex is FormatException or InvalidOperationException or IOException)
            {
            }
        }

        return max;
    }

    private static long ReadMaxSnapshotItemMakeIndex(IReadOnlyList<TUserItem>? items)
    {
        if (items is null)
        {
            return 0;
        }

        var max = 0L;
        foreach (var item in items)
        {
            if (item is not null && item.MakeIndex > max)
            {
                max = item.MakeIndex;
            }
        }

        return max;
    }

    private static string BuildPositionUpdateSql(CharacterDatabaseSource source, bool updateHome)
    {
        var sql = "UPDATE "
            + QuoteIdentifier(source, CharacterTableName)
            + " SET "
            + QuoteIdentifier(source, "FLD_MapName")
            + "=@mapName, "
            + QuoteIdentifier(source, "FLD_CX")
            + "=@x, "
            + QuoteIdentifier(source, "FLD_CY")
            + "=@y, ";
        if (updateHome)
        {
            sql += QuoteIdentifier(source, "FLD_HomeMap")
                + "=@homeMapName, "
                + QuoteIdentifier(source, "FLD_HomeX")
                + "=@homeX, "
                + QuoteIdentifier(source, "FLD_HomeY")
                + "=@homeY, ";
        }

        return sql
            + QuoteIdentifier(source, "FLD_LASTUPDATE")
            + "=@lastUpdate WHERE "
            + QuoteIdentifier(source, "Id")
            + "=@id;";
    }

    private static string BuildBasicUpdateSql(CharacterDatabaseSource source)
    {
        return "UPDATE "
            + QuoteIdentifier(source, CharacterTableName)
            + " SET "
            + QuoteIdentifier(source, "FLD_Level")
            + "=@level, "
            + QuoteIdentifier(source, "FLD_ReLevel")
            + "=@reLevel, "
            + QuoteIdentifier(source, "FLD_Sex")
            + "=@sex, "
            + QuoteIdentifier(source, "FLD_Job")
            + "=@job, "
            + QuoteIdentifier(source, "FLD_PkPoint")
            + "=@pkPoint, "
            + QuoteIdentifier(source, "FLD_Hair")
            + "=@hair, "
            + QuoteIdentifier(source, "FLD_Dir")
            + "=@direction, "
            + QuoteIdentifier(source, "FLD_LASTUPDATE")
            + "=@lastUpdate WHERE "
            + QuoteIdentifier(source, "Id")
            + "=@id;";
    }

    private static string BuildAbilityLevelUpdateSql(CharacterDatabaseSource source)
    {
        return "UPDATE "
            + QuoteIdentifier(source, AbilityTableName)
            + " SET "
            + QuoteIdentifier(source, "FLD_Level")
            + "=@level, "
            + QuoteIdentifier(source, "FLD_ModifyTime")
            + "=@modifyTime WHERE "
            + QuoteIdentifier(source, "FLD_PlayerId")
            + "=@playerId;";
    }

    private static string BuildAbilityUpdateSql(CharacterDatabaseSource source)
    {
        return "UPDATE "
            + QuoteIdentifier(source, AbilityTableName)
            + " SET "
            + QuoteIdentifier(source, "FLD_Hp")
            + "=@hp, "
            + QuoteIdentifier(source, "FLD_Mp")
            + "=@mp, "
            + QuoteIdentifier(source, "FLD_MaxHP")
            + "=@maxHp, "
            + QuoteIdentifier(source, "FLD_MAxMP")
            + "=@maxMp, "
            + QuoteIdentifier(source, "FLD_Exp")
            + "=@exp, "
            + QuoteIdentifier(source, "FLD_MaxExp")
            + "=@maxExp, "
            + QuoteIdentifier(source, "FLD_Ac")
            + "=@ac, "
            + QuoteIdentifier(source, "FLD_Mac")
            + "=@mac, "
            + QuoteIdentifier(source, "FLD_Dc")
            + "=@dc, "
            + QuoteIdentifier(source, "FLD_Mc")
            + "=@mc, "
            + QuoteIdentifier(source, "FLD_Sc")
            + "=@sc, "
            + QuoteIdentifier(source, "FLD_Weight")
            + "=@weight, "
            + QuoteIdentifier(source, "FLD_MaxWeight")
            + "=@maxWeight, "
            + QuoteIdentifier(source, "FLD_WearWeight")
            + "=@wearWeight, "
            + QuoteIdentifier(source, "FLD_MaxWearWeight")
            + "=@maxWearWeight, "
            + QuoteIdentifier(source, "FLD_HandWeight")
            + "=@handWeight, "
            + QuoteIdentifier(source, "FLD_MaxHandWeight")
            + "=@maxHandWeight, "
            + QuoteIdentifier(source, "FLD_ModifyTime")
            + "=@modifyTime WHERE "
            + QuoteIdentifier(source, "FLD_PlayerId")
            + "=@playerId;";
    }

    private static string BuildExtendedUpdateSql(CharacterDatabaseSource source)
    {
        return "UPDATE "
            + QuoteIdentifier(source, CharacterTableName)
            + " SET "
            + QuoteIdentifier(source, "FLD_AttatckMode")
            + "=@attackMode, "
            + QuoteIdentifier(source, "FLD_FightZoneDieCount")
            + "=@fightZoneDieCount, "
            + QuoteIdentifier(source, "FLD_BodyLuck")
            + "=@bodyLuck, "
            + QuoteIdentifier(source, "FLD_IncHealth")
            + "=@incHealth, "
            + QuoteIdentifier(source, "FLD_IncSpell")
            + "=@incSpell, "
            + QuoteIdentifier(source, "FLD_IncHealing")
            + "=@incHealing, "
            + QuoteIdentifier(source, "FLD_CreditPoint")
            + "=@creditPoint, "
            + QuoteIdentifier(source, "FLD_BonusPoint")
            + "=@bonusPoint, "
            + QuoteIdentifier(source, "FLD_HungerStatus")
            + "=@hungerStatus, "
            + QuoteIdentifier(source, "FLD_PayMentPoint")
            + "=@paymentPoint, "
            + QuoteIdentifier(source, "FLD_LockLogon")
            + "=@lockLogon, "
            + QuoteIdentifier(source, "FLD_MarryCount")
            + "=@marryCount, "
            + QuoteIdentifier(source, "FLD_AllowGroup")
            + "=@allowGroup, "
            + QuoteIdentifier(source, "FLD_AllowGroupReCall")
            + "=@allowGroupRecall, "
            + QuoteIdentifier(source, "FLD_GroupRcallTime")
            + "=@groupRecallTime, "
            + QuoteIdentifier(source, "FLD_AllowGuildReCall")
            + "=@allowGuildRecall, "
            + QuoteIdentifier(source, "FLD_IsMaster")
            + "=@isMaster, "
            + QuoteIdentifier(source, "FLD_MasterName")
            + "=@masterName, "
            + QuoteIdentifier(source, "FLD_DearName")
            + "=@dearName, "
            + QuoteIdentifier(source, "FLD_LASTUPDATE")
            + "=@lastUpdate WHERE "
            + QuoteIdentifier(source, "Id")
            + "=@id;";
    }

    private static string BuildStoragePasswordResetSql(CharacterDatabaseSource source)
    {
        return "UPDATE "
            + QuoteIdentifier(source, CharacterTableName)
            + " SET "
            + QuoteIdentifier(source, "FLD_StoragePwd")
            + "=@storagePassword, "
            + QuoteIdentifier(source, "FLD_LASTUPDATE")
            + "=@lastUpdate WHERE "
            + QuoteIdentifier(source, "Id")
            + "=@id;";
    }

    private static string BuildCurrencyUpdateSql(CharacterDatabaseSource source, bool includeGameGold)
    {
        var sql = "UPDATE "
            + QuoteIdentifier(source, CharacterTableName)
            + " SET "
            + QuoteIdentifier(source, "FLD_Gold")
            + "=@gold, ";
        if (includeGameGold)
        {
            sql += QuoteIdentifier(source, "FLD_GameGold")
                + "=@gameGold, ";
        }

        return sql
            + QuoteIdentifier(source, "FLD_GamePoint")
            + "=@gamePoint, "
            + QuoteIdentifier(source, "FLD_LASTUPDATE")
            + "=@lastUpdate WHERE "
            + QuoteIdentifier(source, "Id")
            + "=@id;";
    }

    private static string BuildCurrencyUpdateMessage(AdminCharacterDetailDto before, AdminCharacterDetailDto after, bool includeGameGold)
    {
        var parts = new List<string>
        {
            "金币 " + before.Character.Gold.ToString("N0", CultureInfo.InvariantCulture) + " -> " + after.Character.Gold.ToString("N0", CultureInfo.InvariantCulture)
        };
        if (includeGameGold)
        {
            parts.Add("元宝 " + before.Character.GameGold.ToString("N0", CultureInfo.InvariantCulture) + " -> " + after.Character.GameGold.ToString("N0", CultureInfo.InvariantCulture));
        }

        parts.Add("积分 " + before.Character.GamePoint.ToString("N0", CultureInfo.InvariantCulture) + " -> " + after.Character.GamePoint.ToString("N0", CultureInfo.InvariantCulture));
        return "角色资产已更新：" + after.Character.CharacterName + "；" + string.Join("；", parts);
    }

    private static string BuildItemUpdateSql(CharacterDatabaseSource source, string tableName)
    {
        var sql = "UPDATE "
            + QuoteIdentifier(source, tableName)
            + " SET "
            + QuoteIdentifier(source, "FLD_DURA")
            + "=@dura, "
            + QuoteIdentifier(source, "FLD_DURAMAX")
            + "=@duraMax";
        for (var index = 0; index < 14; index++)
        {
            sql += ", "
                + QuoteIdentifier(source, "FLD_VALUE" + index.ToString(CultureInfo.InvariantCulture))
                + "=@value"
                + index.ToString(CultureInfo.InvariantCulture);
        }

        return sql
            + " WHERE "
            + QuoteIdentifier(source, "FLD_PLAYERID")
            + "=@playerId AND "
            + QuoteIdentifier(source, "FLD_POSITION")
            + "=@position AND "
            + QuoteIdentifier(source, "FLD_MAKEINDEX")
            + "=@makeIndex AND "
            + QuoteIdentifier(source, "FLD_STDINDEX")
            + "=@stdIndex;";
    }

    private static string BuildItemDeleteSql(CharacterDatabaseSource source, string tableName)
    {
        return "DELETE FROM "
            + QuoteIdentifier(source, tableName)
            + " WHERE "
            + QuoteIdentifier(source, "FLD_PLAYERID")
            + "=@playerId AND "
            + QuoteIdentifier(source, "FLD_POSITION")
            + "=@position AND "
            + QuoteIdentifier(source, "FLD_MAKEINDEX")
            + "=@makeIndex AND "
            + QuoteIdentifier(source, "FLD_STDINDEX")
            + "=@stdIndex;";
    }

    private static string BuildItemInsertSql(CharacterDatabaseSource source, string tableName, bool includeCharacterName)
    {
        var columns = new List<string>
        {
            "FLD_PLAYERID"
        };
        var values = new List<string>
        {
            "@playerId"
        };
        if (includeCharacterName)
        {
            columns.Add("FLD_CHARNAME");
            values.Add("@characterName");
        }

        columns.AddRange(
        [
            "FLD_POSITION",
            "FLD_MAKEINDEX",
            "FLD_STDINDEX",
            "FLD_DURA",
            "FLD_DURAMAX"
        ]);
        values.AddRange(
        [
            "@position",
            "@makeIndex",
            "@stdIndex",
            "@dura",
            "@duraMax"
        ]);
        for (var index = 0; index < 14; index++)
        {
            columns.Add("FLD_VALUE" + index.ToString(CultureInfo.InvariantCulture));
            values.Add("@value" + index.ToString(CultureInfo.InvariantCulture));
        }

        return "INSERT INTO "
            + QuoteIdentifier(source, tableName)
            + " ("
            + string.Join(", ", columns.Select(column => QuoteIdentifier(source, column)))
            + ") VALUES ("
            + string.Join(", ", values)
            + ");";
    }

    private static string BuildItemMoveSql(CharacterDatabaseSource source, string tableName)
    {
        return "UPDATE "
            + QuoteIdentifier(source, tableName)
            + " SET "
            + QuoteIdentifier(source, "FLD_POSITION")
            + "=@targetPosition WHERE "
            + QuoteIdentifier(source, "FLD_PLAYERID")
            + "=@playerId AND "
            + QuoteIdentifier(source, "FLD_POSITION")
            + "=@sourcePosition AND "
            + QuoteIdentifier(source, "FLD_MAKEINDEX")
            + "=@makeIndex AND "
            + QuoteIdentifier(source, "FLD_STDINDEX")
            + "=@stdIndex;";
    }

    private async ValueTask WriteRecoveryAuditAsync(
        string actor,
        string? clientIp,
        string operation,
        string reason,
        AdminCharacterDetailDto before,
        AdminCharacterDetailDto after,
        AdminCharacterRecoveryPreviewDto preview,
        AdminBackupRecordDto preRestoreBackup,
        int executedStatements,
        CancellationToken cancellationToken)
    {
        var beforeSnapshot = JsonSerializer.Serialize(new
        {
            before.Character.Id,
            before.Character.LoginId,
            before.Character.CharacterName,
            before.Character.IsDeleted,
            before.Character.Level,
            before.Character.ReLevel,
            before.Character.MapName,
            before.Character.X,
            before.Character.Y,
            before.Character.Gold,
            before.Character.GameGold,
            before.Character.GamePoint,
            before.Character.PkPoint,
            before.StoragePasswordStatus,
            before.Ability,
            BackpackItemCount = before.BackpackItems.Count,
            WarehouseItemCount = before.WarehouseItems.Count,
            RecoveryPackage = new
            {
                preview.BackupPath,
                preview.Sha256,
                preview.StatementCount,
                preview.CreatedAtUtc
            }
        }, JsonOptions);
        var afterSnapshot = JsonSerializer.Serialize(new
        {
            Character = new
            {
                after.Character.Id,
                after.Character.LoginId,
                after.Character.CharacterName,
                after.Character.IsDeleted,
                after.Character.Level,
                after.Character.ReLevel,
                after.Character.MapName,
                after.Character.X,
                after.Character.Y,
                after.Character.Gold,
                after.Character.GameGold,
                after.Character.GamePoint,
                after.Character.PkPoint,
                after.StoragePasswordStatus,
                after.Ability,
                BackpackItemCount = after.BackpackItems.Count,
                WarehouseItemCount = after.WarehouseItems.Count
            },
            RecoveryPackage = new
            {
                preview.BackupPath,
                preview.Sha256,
                preview.StatementCount,
                ExecutedStatements = executedStatements
            },
            PreRestoreBackup = new
            {
                preRestoreBackup.CreatedAtUtc,
                preRestoreBackup.SourcePath,
                preRestoreBackup.BackupPath,
                preRestoreBackup.Sha256,
                preRestoreBackup.SizeBytes
            }
        }, JsonOptions);

        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = operation,
            Target = "角色:" + after.Character.CharacterName + ":恢复包",
            Result = "Success",
            Detail = reason,
            BeforeSnapshot = beforeSnapshot,
            AfterSnapshot = afterSnapshot,
            Diff = "从恢复包执行 SQL " + executedStatements.ToString(CultureInfo.InvariantCulture)
                + " 条；恢复前备份=" + preRestoreBackup.BackupPath
        }, cancellationToken).ConfigureAwait(false);
    }

    private async ValueTask WriteOperationAuditAsync(
        string actor,
        string? clientIp,
        string operation,
        string reason,
        AdminCharacterDetailDto before,
        AdminCharacterDetailDto after,
        AdminBackupRecordDto? backup,
        CancellationToken cancellationToken)
    {
        var beforeSnapshot = JsonSerializer.Serialize(new
        {
            before.Character.Id,
            before.Character.LoginId,
            before.Character.CharacterName,
            before.Character.Level,
            before.Character.ReLevel,
            before.Character.Sex,
            before.Character.SexName,
            before.Character.Job,
            before.Character.JobName,
            before.Character.MapName,
            before.Character.X,
            before.Character.Y,
            before.Character.Gold,
            before.Character.GameGold,
            before.Character.GamePoint,
            before.Character.PkPoint,
            before.Hair,
            before.Direction,
            before.AttackMode,
            before.FightZoneDieCount,
            before.BodyLuck,
            before.IncHealth,
            before.IncSpell,
            before.IncHealing,
            before.CreditPoint,
            before.BonusPoint,
            before.HungerStatus,
            before.PaymentPoint,
            before.LockLogon,
            before.MarryCount,
            before.AllowGroup,
            before.AllowGroupRecall,
            before.GroupRecallTime,
            before.AllowGuildRecall,
            before.IsMaster,
            before.MasterName,
            before.DearName,
            before.HomeMapName,
            before.HomeX,
            before.HomeY,
            before.StoragePasswordStatus,
            before.Ability
        }, JsonOptions);
        var afterSnapshot = JsonSerializer.Serialize(new
        {
            Character = new
            {
                after.Character.Id,
                after.Character.LoginId,
                after.Character.CharacterName,
                after.Character.Level,
                after.Character.ReLevel,
                after.Character.Sex,
                after.Character.SexName,
                after.Character.Job,
                after.Character.JobName,
                after.Character.MapName,
                after.Character.X,
                after.Character.Y,
                after.Character.Gold,
                after.Character.GameGold,
                after.Character.GamePoint,
                after.Character.PkPoint,
                after.Hair,
                after.Direction,
                after.AttackMode,
                after.FightZoneDieCount,
                after.BodyLuck,
                after.IncHealth,
                after.IncSpell,
                after.IncHealing,
                after.CreditPoint,
                after.BonusPoint,
                after.HungerStatus,
                after.PaymentPoint,
                after.LockLogon,
                after.MarryCount,
                after.AllowGroup,
                after.AllowGroupRecall,
                after.GroupRecallTime,
                after.AllowGuildRecall,
                after.IsMaster,
                after.MasterName,
                after.DearName,
                after.HomeMapName,
                after.HomeX,
                after.HomeY,
                after.StoragePasswordStatus,
                after.Ability
            },
            Backup = backup is null
                ? null
                : new
                {
                    backup.CreatedAtUtc,
                    backup.SourcePath,
                    backup.BackupPath,
                    backup.Sha256,
                    backup.SizeBytes
                }
        }, JsonOptions);

        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = operation,
            Target = "角色:" + after.Character.CharacterName,
            Result = "Success",
            Detail = reason,
            BeforeSnapshot = beforeSnapshot,
            AfterSnapshot = afterSnapshot
        }, cancellationToken).ConfigureAwait(false);
    }

    private async ValueTask WriteItemAuditAsync(
        string actor,
        string? clientIp,
        string operation,
        string reason,
        AdminCharacterDetailDto before,
        AdminCharacterDetailDto after,
        AdminCharacterItemDto beforeItem,
        AdminCharacterItemDto? afterItem,
        AdminBackupRecordDto? backup,
        CancellationToken cancellationToken)
    {
        var beforeSnapshot = JsonSerializer.Serialize(new
        {
            before.Character.Id,
            before.Character.LoginId,
            before.Character.CharacterName,
            before.Character.MapName,
            before.Character.X,
            before.Character.Y,
            Item = beforeItem
        }, JsonOptions);
        var afterSnapshot = JsonSerializer.Serialize(new
        {
            Character = new
            {
                after.Character.Id,
                after.Character.LoginId,
                after.Character.CharacterName,
                after.Character.MapName,
                after.Character.X,
                after.Character.Y
            },
            Item = afterItem,
            Backup = backup is null
                ? null
                : new
                {
                    backup.CreatedAtUtc,
                    backup.SourcePath,
                    backup.BackupPath,
                    backup.Sha256,
                    backup.SizeBytes
                }
        }, JsonOptions);

        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = operation,
            Target = "角色:" + after.Character.CharacterName + ":物品:" + FormatCharacterItemName(beforeItem),
            Result = "Success",
            Detail = reason,
            BeforeSnapshot = beforeSnapshot,
            AfterSnapshot = afterSnapshot
        }, cancellationToken).ConfigureAwait(false);
    }

    private static AdminCharacterItemDto? FindCharacterItem(AdminCharacterDetailDto detail, string area, int position)
    {
        var items = string.Equals(area, "仓库", StringComparison.Ordinal)
            ? detail.WarehouseItems
            : detail.BackpackItems;
        return items.FirstOrDefault(item => item.Position == position);
    }

    private static AdminCharacterItemDto BuildEmptyCharacterItem(AdminCharacterDetailDto detail, string area, int position)
    {
        return new AdminCharacterItemDto
        {
            Area = area,
            PlayerId = detail.Character.Id,
            CharacterName = detail.Character.CharacterName,
            Position = position,
            Values = new int[14]
        };
    }

    private static string FormatCharacterItemName(AdminCharacterItemDto item)
    {
        var itemName = string.IsNullOrWhiteSpace(item.ItemName)
            ? "物品#" + item.StdIndex.ToString(CultureInfo.InvariantCulture)
            : item.ItemName;
        return item.Area
            + " 位置 " + item.Position.ToString(CultureInfo.InvariantCulture)
            + " / " + itemName
            + " / " + item.StdIndex.ToString(CultureInfo.InvariantCulture)
            + "/" + item.MakeIndex.ToString(CultureInfo.InvariantCulture);
    }

    private static string BuildCharacterListSelect(bool hasGameGold)
    {
        var gameGoldColumn = hasGameGold ? "FLD_GameGold" : "0 AS FLD_GameGold";
        return "SELECT Id, FLD_LoginID, FLD_CharName, FLD_Deleted, FLD_Level, FLD_ReLevel, "
            + "FLD_Sex, FLD_Job, FLD_MapName, FLD_CX, FLD_CY, FLD_Gold, "
            + gameGoldColumn
            + ", FLD_GamePoint, FLD_PkPoint, FLD_CREATEDATE, FLD_LASTUPDATE FROM TBL_CHARACTER ";
    }

    private static string BuildCharacterDetailSelect(bool hasGameGold)
    {
        var gameGoldColumn = hasGameGold ? "FLD_GameGold" : "0 AS FLD_GameGold";
        return "SELECT Id, FLD_LoginID, FLD_CharName, FLD_Deleted, FLD_Level, FLD_ReLevel, "
            + "FLD_Sex, FLD_Job, FLD_MapName, FLD_CX, FLD_CY, FLD_Gold, "
            + gameGoldColumn
            + ", FLD_GamePoint, FLD_PkPoint, FLD_CREATEDATE, FLD_LASTUPDATE, "
            + "FLD_HomeMap, FLD_HomeX, FLD_HomeY, FLD_Dir, FLD_Hair, FLD_AttatckMode, FLD_FightZoneDieCount, "
            + "FLD_BodyLuck, FLD_IncHealth, FLD_IncSpell, FLD_IncHealing, FLD_CreditPoint, FLD_BonusPoint, "
            + "FLD_HungerStatus, FLD_PayMentPoint, FLD_LockLogon, FLD_MarryCount, FLD_AllowGroup, "
            + "FLD_AllowGroupReCall, FLD_GroupRcallTime, FLD_AllowGuildReCall, FLD_IsMaster, "
            + "FLD_MasterName, FLD_DearName, FLD_StoragePwd FROM TBL_CHARACTER ";
    }

    private static string BuildBasicUpdateMessage(AdminCharacterDetailDto before, AdminCharacterDetailDto after)
    {
        var changes = new List<string>();
        AddChange(changes, "等级", FormatLevelText(before.Character.Level, before.Character.ReLevel), FormatLevelText(after.Character.Level, after.Character.ReLevel));
        AddChange(changes, "职业", before.Character.JobName, after.Character.JobName);
        AddChange(changes, "性别", before.Character.SexName, after.Character.SexName);
        AddChange(changes, "PK", before.Character.PkPoint.ToString(CultureInfo.InvariantCulture), after.Character.PkPoint.ToString(CultureInfo.InvariantCulture));
        AddChange(changes, "发型", before.Hair.ToString(CultureInfo.InvariantCulture), after.Hair.ToString(CultureInfo.InvariantCulture));
        AddChange(changes, "朝向", before.Direction.ToString(CultureInfo.InvariantCulture), after.Direction.ToString(CultureInfo.InvariantCulture));
        return changes.Count == 0 ? "无字段变化" : string.Join("；", changes);
    }

    private static string BuildAbilityUpdateMessage(AdminCharacterAbilityDto before, AdminCharacterAbilityDto after)
    {
        var changes = new List<string>();
        AddChange(changes, "HP", FormatPair(before.Hp, before.MaxHp), FormatPair(after.Hp, after.MaxHp));
        AddChange(changes, "MP", FormatPair(before.Mp, before.MaxMp), FormatPair(after.Mp, after.MaxMp));
        AddChange(changes, "经验", FormatPair(before.Exp, before.MaxExp), FormatPair(after.Exp, after.MaxExp));
        AddChange(changes, "防御", FormatPair(before.Ac, before.Mac), FormatPair(after.Ac, after.Mac));
        AddChange(changes, "攻击", FormatPair(before.Dc, before.Mc), FormatPair(after.Dc, after.Mc));
        AddChange(changes, "道术", before.Sc.ToString(CultureInfo.InvariantCulture), after.Sc.ToString(CultureInfo.InvariantCulture));
        AddChange(changes, "背包负重", FormatPair(before.Weight, before.MaxWeight), FormatPair(after.Weight, after.MaxWeight));
        AddChange(changes, "穿戴负重", FormatPair(before.WearWeight, before.MaxWearWeight), FormatPair(after.WearWeight, after.MaxWearWeight));
        AddChange(changes, "腕力", FormatPair(before.HandWeight, before.MaxHandWeight), FormatPair(after.HandWeight, after.MaxHandWeight));
        return changes.Count == 0 ? "无字段变化" : string.Join("；", changes);
    }

    private static string BuildExtendedUpdateMessage(AdminCharacterDetailDto before, AdminCharacterDetailDto after)
    {
        var changes = new List<string>();
        AddChange(changes, "攻击模式", before.AttackMode.ToString(CultureInfo.InvariantCulture), after.AttackMode.ToString(CultureInfo.InvariantCulture));
        AddChange(changes, "战区死亡次数", before.FightZoneDieCount.ToString(CultureInfo.InvariantCulture), after.FightZoneDieCount.ToString(CultureInfo.InvariantCulture));
        AddChange(changes, "幸运值", before.BodyLuck.ToString(CultureInfo.InvariantCulture), after.BodyLuck.ToString(CultureInfo.InvariantCulture));
        AddChange(changes, "生命加成", before.IncHealth.ToString(CultureInfo.InvariantCulture), after.IncHealth.ToString(CultureInfo.InvariantCulture));
        AddChange(changes, "魔法加成", before.IncSpell.ToString(CultureInfo.InvariantCulture), after.IncSpell.ToString(CultureInfo.InvariantCulture));
        AddChange(changes, "治疗加成", before.IncHealing.ToString(CultureInfo.InvariantCulture), after.IncHealing.ToString(CultureInfo.InvariantCulture));
        AddChange(changes, "信用点", before.CreditPoint.ToString(CultureInfo.InvariantCulture), after.CreditPoint.ToString(CultureInfo.InvariantCulture));
        AddChange(changes, "奖励点", before.BonusPoint.ToString(CultureInfo.InvariantCulture), after.BonusPoint.ToString(CultureInfo.InvariantCulture));
        AddChange(changes, "饥饿状态", before.HungerStatus.ToString(CultureInfo.InvariantCulture), after.HungerStatus.ToString(CultureInfo.InvariantCulture));
        AddChange(changes, "付费点", before.PaymentPoint.ToString(CultureInfo.InvariantCulture), after.PaymentPoint.ToString(CultureInfo.InvariantCulture));
        AddChange(changes, "登录锁定", before.LockLogon.ToString(CultureInfo.InvariantCulture), after.LockLogon.ToString(CultureInfo.InvariantCulture));
        AddChange(changes, "结婚次数", before.MarryCount.ToString(CultureInfo.InvariantCulture), after.MarryCount.ToString(CultureInfo.InvariantCulture));
        AddChange(changes, "允许组队", FormatBoolean(before.AllowGroup), FormatBoolean(after.AllowGroup));
        AddChange(changes, "允许组队召回", FormatBoolean(before.AllowGroupRecall), FormatBoolean(after.AllowGroupRecall));
        AddChange(changes, "组队召回时间", before.GroupRecallTime.ToString(CultureInfo.InvariantCulture), after.GroupRecallTime.ToString(CultureInfo.InvariantCulture));
        AddChange(changes, "允许行会召回", FormatBoolean(before.AllowGuildRecall), FormatBoolean(after.AllowGuildRecall));
        AddChange(changes, "是否师傅", FormatBoolean(before.IsMaster), FormatBoolean(after.IsMaster));
        AddChange(changes, "师傅名", FormatEmptyForAudit(before.MasterName), FormatEmptyForAudit(after.MasterName));
        AddChange(changes, "伴侣名", FormatEmptyForAudit(before.DearName), FormatEmptyForAudit(after.DearName));
        return changes.Count == 0 ? "无字段变化" : string.Join("；", changes);
    }

    private static void AddChange(List<string> changes, string name, string before, string after)
    {
        if (!string.Equals(before, after, StringComparison.Ordinal))
        {
            changes.Add(name + " " + before + " -> " + after);
        }
    }

    private static string FormatLevelText(int level, int reLevel)
    {
        return reLevel > 0
            ? reLevel.ToString(CultureInfo.InvariantCulture) + "转 " + level.ToString(CultureInfo.InvariantCulture)
            : level.ToString(CultureInfo.InvariantCulture);
    }

    private static string FormatPair(long current, long max)
    {
        return current.ToString(CultureInfo.InvariantCulture) + "/" + max.ToString(CultureInfo.InvariantCulture);
    }

    private static string FormatBoolean(bool value)
    {
        return value ? "是" : "否";
    }

    private static string FormatEmptyForAudit(string value)
    {
        return string.IsNullOrWhiteSpace(value) ? "-" : value;
    }

    private static AdminCharacterListItemDto ReadCharacterListItem(DbDataReader reader)
    {
        var sex = ReadInt32(reader, "FLD_Sex");
        var job = ReadInt32(reader, "FLD_Job");
        return new AdminCharacterListItemDto
        {
            Id = ReadInt64(reader, "Id"),
            LoginId = ReadString(reader, "FLD_LoginID"),
            CharacterName = ReadString(reader, "FLD_CharName"),
            IsDeleted = ReadBoolean(reader, "FLD_Deleted"),
            Level = ReadInt32(reader, "FLD_Level"),
            ReLevel = ReadInt32(reader, "FLD_ReLevel"),
            Sex = sex,
            SexName = FormatSex(sex),
            Job = job,
            JobName = FormatJob(job),
            MapName = ReadString(reader, "FLD_MapName"),
            X = ReadInt32(reader, "FLD_CX"),
            Y = ReadInt32(reader, "FLD_CY"),
            Gold = ReadInt64(reader, "FLD_Gold"),
            GameGold = ReadInt64(reader, "FLD_GameGold"),
            GamePoint = ReadInt64(reader, "FLD_GamePoint"),
            PkPoint = ReadInt32(reader, "FLD_PkPoint"),
            CreatedAtUtc = ReadDateTimeOffset(reader, "FLD_CREATEDATE"),
            LastUpdatedAtUtc = ReadDateTimeOffset(reader, "FLD_LASTUPDATE")
        };
    }

    private static async ValueTask<bool> TableExistsAsync(
        DbConnection connection,
        CharacterDatabaseSource source,
        string tableName,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        if (source.Provider == CharacterDatabaseProvider.Sqlite)
        {
            command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND lower(name)=lower(@tableName);";
            AddParameter(command, "@tableName", tableName);
        }
        else
        {
            command.CommandText = "SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME=@tableName;";
            AddParameter(command, "@tableName", tableName);
        }

        var value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return value is not null && value is not DBNull && Convert.ToInt32(value, CultureInfo.InvariantCulture) > 0;
    }

    private static async ValueTask<bool> ColumnExistsAsync(
        DbConnection connection,
        CharacterDatabaseSource source,
        string tableName,
        string columnName,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        if (source.Provider == CharacterDatabaseProvider.Sqlite)
        {
            command.CommandText = "SELECT COUNT(*) FROM pragma_table_info(@tableName) WHERE lower(name)=lower(@columnName);";
            AddParameter(command, "@tableName", tableName);
            AddParameter(command, "@columnName", columnName);
        }
        else
        {
            command.CommandText = "SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME=@tableName AND COLUMN_NAME=@columnName;";
            AddParameter(command, "@tableName", tableName);
            AddParameter(command, "@columnName", columnName);
        }

        var value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return value is not null && value is not DBNull && Convert.ToInt32(value, CultureInfo.InvariantCulture) > 0;
    }

    private static string BuildKeywordWhere(DbCommand command, string keyword)
    {
        if (string.IsNullOrWhiteSpace(keyword))
        {
            return string.Empty;
        }

        AddParameter(command, "@keyword", "%" + keyword.ToLowerInvariant() + "%");
        return "WHERE (LOWER(IFNULL(FLD_CharName,'')) LIKE @keyword OR LOWER(IFNULL(FLD_LoginID,'')) LIKE @keyword)";
    }

    private static void AddParameter(DbCommand command, string name, object? value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value ?? DBNull.Value;
        command.Parameters.Add(parameter);
    }

    private static long NormalizeCharacterId(long value)
    {
        if (value <= 0)
        {
            throw new ArgumentException("角色编号不符合要求。");
        }

        return value;
    }

    private static string NormalizeKeyword(string? value)
    {
        var normalized = (value ?? string.Empty).Trim();
        if (normalized.Length > 128 || normalized.Any(char.IsControl))
        {
            throw new ArgumentException("查询关键字长度或字符不符合要求。");
        }

        return normalized;
    }

    private static int NormalizeTake(int? value)
    {
        return Math.Clamp(value.GetValueOrDefault(DefaultTake), 1, MaxTake);
    }

    private static int NormalizeLeaderboardTake(int? value)
    {
        return Math.Clamp(value.GetValueOrDefault(DefaultLeaderboardTake), 1, MaxLeaderboardTake);
    }

    private static string NormalizeLeaderboardBoardKey(string? value)
    {
        var normalized = (value ?? string.Empty).Trim();
        if (normalized.Length > 32 || normalized.Any(char.IsControl))
        {
            throw new ArgumentException("榜单类型不符合要求。");
        }

        if (string.IsNullOrWhiteSpace(normalized))
        {
            return "Level";
        }

        return LeaderboardBoards.FirstOrDefault(board => string.Equals(board.Key, normalized, StringComparison.OrdinalIgnoreCase))?.Key
            ?? "Level";
    }

    private static int NormalizeRecoveryPackageTake(int? value)
    {
        return Math.Clamp(value.GetValueOrDefault(DefaultRecoveryPackageTake), 1, MaxRecoveryPackageTake);
    }

    private static string NormalizeSha256(string? value)
    {
        var normalized = (value ?? string.Empty).Trim();
        if (normalized.Length != 64 || normalized.Any(static ch => !Uri.IsHexDigit(ch)))
        {
            throw new ArgumentException("恢复包校验值不能为空，且必须是 64 位 SHA256。");
        }

        return normalized.ToLowerInvariant();
    }

    private static string NormalizeStatus(string? value)
    {
        var normalized = (value ?? string.Empty).Trim();
        if (string.Equals(normalized, "Active", StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalized, "正常", StringComparison.OrdinalIgnoreCase))
        {
            return "Active";
        }

        if (string.Equals(normalized, "Deleted", StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalized, "已删除", StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalized, "删除", StringComparison.OrdinalIgnoreCase))
        {
            return "Deleted";
        }

        return "All";
    }

    private static string NormalizeMapName(string? value, string emptyMessage)
    {
        var normalized = (value ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new ArgumentException(emptyMessage);
        }

        if (normalized.Length > 64 || normalized.Any(char.IsControl))
        {
            throw new ArgumentException("地图名称长度或字符不符合要求。");
        }

        return normalized;
    }

    private static int NormalizeCoordinate(int value, string displayName)
    {
        if (value < 0 || value > 9999)
        {
            throw new ArgumentException(displayName + "必须在 0 到 9999 之间。");
        }

        return value;
    }

    private static int NormalizeCharacterLevel(int value)
    {
        if (value < 0 || value > 1000)
        {
            throw new ArgumentException("角色等级必须在 0 到 1000 之间。");
        }

        return value;
    }

    private static int NormalizeCharacterReLevel(int value)
    {
        if (value < 0 || value > 100)
        {
            throw new ArgumentException("角色转生次数必须在 0 到 100 之间。");
        }

        return value;
    }

    private static int NormalizeCharacterSex(int value)
    {
        if (value is not (0 or 1))
        {
            throw new ArgumentException("角色性别不符合要求。");
        }

        return value;
    }

    private static int NormalizeCharacterJob(int value)
    {
        if (value < 0 || value > 3)
        {
            throw new ArgumentException("角色职业不符合要求。");
        }

        return value;
    }

    private static int NormalizeCharacterPkPoint(int value)
    {
        if (value < 0 || value > 2_000_000)
        {
            throw new ArgumentException("角色 PK 值必须在 0 到 2000000 之间。");
        }

        return value;
    }

    private static int NormalizeCharacterHair(int value)
    {
        if (value < 0 || value > byte.MaxValue)
        {
            throw new ArgumentException("角色发型必须在 0 到 255 之间。");
        }

        return value;
    }

    private static int NormalizeCharacterDirection(int value)
    {
        if (value < 0 || value > 7)
        {
            throw new ArgumentException("角色朝向必须在 0 到 7 之间。");
        }

        return value;
    }

    private static int NormalizeCharacterAttackMode(int value)
    {
        if (value < 0 || value > 10)
        {
            throw new ArgumentException("角色攻击模式必须在 0 到 10 之间。");
        }

        return value;
    }

    private static int NormalizeCharacterExtendedValue(int value, string displayName)
    {
        if (value < 0 || value > MaxAbilityPointValue)
        {
            throw new ArgumentException(displayName + "必须在 0 到 " + MaxAbilityPointValue.ToString("N0", CultureInfo.InvariantCulture) + " 之间。");
        }

        return value;
    }

    private static string NormalizeCharacterRelationName(string? value, string displayName)
    {
        var normalized = (value ?? string.Empty).Trim();
        if (normalized.Length > 32 || normalized.Any(char.IsControl))
        {
            throw new ArgumentException(displayName + "长度或字符不符合要求。");
        }

        return normalized;
    }

    private static int NormalizeAbilityPoint(int value, string displayName)
    {
        if (value < 0 || value > MaxAbilityPointValue)
        {
            throw new ArgumentException(displayName + "必须在 0 到 " + MaxAbilityPointValue.ToString("N0", CultureInfo.InvariantCulture) + " 之间。");
        }

        return value;
    }

    private static int NormalizeAbilityStat(int value, string displayName)
    {
        if (value < 0 || value > MaxAbilityStatValue)
        {
            throw new ArgumentException(displayName + "必须在 0 到 " + MaxAbilityStatValue.ToString("N0", CultureInfo.InvariantCulture) + " 之间。");
        }

        return value;
    }

    private static long NormalizeAbilityExperience(long value, string displayName)
    {
        if (value < 0 || value > MaxAbilityExperienceValue)
        {
            throw new ArgumentException(displayName + "必须在 0 到 " + MaxAbilityExperienceValue.ToString("N0", CultureInfo.InvariantCulture) + " 之间。");
        }

        return value;
    }

    private static void EnsurePairNotGreater(long current, long max, string currentName, string maxName)
    {
        if (current > max)
        {
            throw new ArgumentException(currentName + "不能大于" + maxName + "。");
        }
    }

    private static CharacterItemArea NormalizeCharacterItemArea(string? value)
    {
        var normalized = (value ?? string.Empty).Trim();
        if (string.Equals(normalized, "Backpack", StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalized, "背包", StringComparison.Ordinal))
        {
            return new CharacterItemArea(BackpackTableName, "背包", true);
        }

        if (string.Equals(normalized, "Warehouse", StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalized, "Storage", StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalized, "仓库", StringComparison.Ordinal))
        {
            return new CharacterItemArea(WarehouseTableName, "仓库", false);
        }

        throw new ArgumentException("物品区域不符合要求。");
    }

    private static int NormalizeItemPosition(int value)
    {
        if (value < 0 || value > 4096)
        {
            throw new ArgumentException("物品位置不符合要求。");
        }

        return value;
    }

    private static long NormalizeItemMakeIndex(long value)
    {
        if (value < 0 || value > int.MaxValue)
        {
            throw new ArgumentException("物品 MakeIndex 不符合要求。");
        }

        return value;
    }

    private static int NormalizeItemStdIndex(int value)
    {
        if (value < 0 || value > ushort.MaxValue)
        {
            throw new ArgumentException("物品编号不符合要求。");
        }

        return value;
    }

    private static int NormalizeItemStdIndexForAdd(int value)
    {
        if (value <= 0 || value > ushort.MaxValue)
        {
            throw new ArgumentException("基础物品编号不符合要求。");
        }

        return value;
    }

    private static int NormalizeItemDura(int value, string fieldName)
    {
        if (value < 0 || value > ushort.MaxValue)
        {
            throw new ArgumentException(fieldName + "必须在 0 到 65535 之间。");
        }

        return value;
    }

    private static int[] NormalizeItemValues(IReadOnlyList<int>? values)
    {
        if (values is not null && values.Count > 14)
        {
            throw new ArgumentException("物品附加值最多只能包含 14 项。");
        }

        var result = new int[14];
        if (values is null)
        {
            return result;
        }

        for (var index = 0; index < values.Count; index++)
        {
            var value = values[index];
            if (value < 0 || value > byte.MaxValue)
            {
                throw new ArgumentException("物品附加值 V" + index.ToString(CultureInfo.InvariantCulture) + " 必须在 0 到 255 之间。");
            }

            result[index] = value;
        }

        return result;
    }

    private static int[] NormalizeExistingItemValues(IReadOnlyList<int>? values)
    {
        var result = new int[14];
        if (values is null)
        {
            return result;
        }

        for (var index = 0; index < values.Count && index < result.Length; index++)
        {
            result[index] = values[index];
        }

        return result;
    }

    private static int NormalizeItemCatalogDuraMax(int value)
    {
        if (value <= 0)
        {
            return 0;
        }

        return Math.Min(value, ushort.MaxValue);
    }

    private static long NormalizeCurrency(long value, string displayName)
    {
        if (value < 0 || value > MaxCurrencyValue)
        {
            throw new ArgumentException(displayName + "必须在 0 到 " + MaxCurrencyValue.ToString("N0", CultureInfo.InvariantCulture) + " 之间。");
        }

        return value;
    }

    private static string NormalizeReason(string? value, string displayName)
    {
        var normalized = (value ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new ArgumentException(displayName + "不能为空。");
        }

        if (normalized.Length > 500 || normalized.Any(char.IsControl))
        {
            throw new ArgumentException(displayName + "长度或字符不符合要求。");
        }

        return normalized;
    }

    private static string ResolveSqliteConnectionString(string connectionString, string baseDirectory, out string sqliteFilePath)
    {
        var builder = new DbConnectionStringBuilder
        {
            ConnectionString = string.IsNullOrWhiteSpace(connectionString) ? DefaultSqliteConnectionString : connectionString
        };
        var dataSourceKey = builder.Keys.Cast<string>().FirstOrDefault(static key =>
            string.Equals(key, "Data Source", StringComparison.OrdinalIgnoreCase)
            || string.Equals(key, "DataSource", StringComparison.OrdinalIgnoreCase));
        if (string.IsNullOrWhiteSpace(dataSourceKey))
        {
            dataSourceKey = "Data Source";
            builder[dataSourceKey] = "..\\Mir2.db";
        }

        var dataSource = Convert.ToString(builder[dataSourceKey], CultureInfo.InvariantCulture) ?? string.Empty;
        if (!string.IsNullOrWhiteSpace(dataSource)
            && !string.Equals(dataSource, ":memory:", StringComparison.OrdinalIgnoreCase)
            && !Path.IsPathRooted(dataSource))
        {
            dataSource = Path.GetFullPath(Path.Combine(baseDirectory, dataSource));
            builder[dataSourceKey] = dataSource;
        }

        sqliteFilePath = dataSource;
        return builder.ConnectionString;
    }

    private static string? ReadIniValue(string text, string section, params string[] keys)
    {
        foreach (var key in keys)
        {
            var value = ReadIniValue(text, section, key);
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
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

    private static int ReadInt32(DbDataReader reader, string columnName)
    {
        var value = ReadValue(reader, columnName);
        return value is null || value is DBNull ? 0 : Convert.ToInt32(value, CultureInfo.InvariantCulture);
    }

    private static long ReadInt64(DbDataReader reader, string columnName)
    {
        var value = ReadValue(reader, columnName);
        return value is null || value is DBNull ? 0 : Convert.ToInt64(value, CultureInfo.InvariantCulture);
    }

    private static bool ReadBoolean(DbDataReader reader, string columnName)
    {
        return ReadInt32(reader, columnName) != 0;
    }

    private static string ReadString(DbDataReader reader, string columnName)
    {
        var value = ReadValue(reader, columnName);
        return value is null || value is DBNull ? string.Empty : Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
    }

    private static DateTimeOffset? ReadDateTimeOffset(DbDataReader reader, string columnName)
    {
        var value = ReadValue(reader, columnName);
        if (value is null || value is DBNull)
        {
            return null;
        }

        if (value is DateTime dateTime)
        {
            return new DateTimeOffset(DateTime.SpecifyKind(dateTime, DateTimeKind.Local)).ToUniversalTime();
        }

        var text = Convert.ToString(value, CultureInfo.InvariantCulture);
        if (DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var offset))
        {
            return offset.ToUniversalTime();
        }

        return DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var parsed)
            ? new DateTimeOffset(DateTime.SpecifyKind(parsed, DateTimeKind.Local)).ToUniversalTime()
            : null;
    }

    private static object? ReadValue(DbDataReader reader, string columnName)
    {
        var ordinal = reader.GetOrdinal(columnName);
        return reader.IsDBNull(ordinal) ? null : reader.GetValue(ordinal);
    }

    private static string FormatSex(int value)
    {
        return value switch
        {
            0 => "男",
            1 => "女",
            _ => "未知"
        };
    }

    private static string FormatJob(int value)
    {
        return value switch
        {
            0 => "战士",
            1 => "法师",
            2 => "道士",
            3 => "刺客",
            _ => "职业 " + value.ToString(CultureInfo.InvariantCulture)
        };
    }

    private static string QuoteIdentifier(CharacterDatabaseSource source, string identifier)
    {
        return source.Provider == CharacterDatabaseProvider.Sqlite
            ? "\"" + identifier.Replace("\"", "\"\"", StringComparison.Ordinal) + "\""
            : "`" + identifier.Replace("`", "``", StringComparison.Ordinal) + "`";
    }

    private static string FormatSqlLiteral(CharacterDatabaseSource source, object? value)
    {
        if (value is null || value is DBNull)
        {
            return "NULL";
        }

        return value switch
        {
            byte[] bytes => "X'" + Convert.ToHexString(bytes) + "'",
            bool boolean => boolean ? "1" : "0",
            sbyte or byte or short or ushort or int or uint or long or ulong or float or double or decimal
                => Convert.ToString(value, CultureInfo.InvariantCulture) ?? "NULL",
            DateTime dateTime => "'" + dateTime.ToString("yyyy-MM-dd HH:mm:ss.ffffff", CultureInfo.InvariantCulture) + "'",
            DateTimeOffset dateTimeOffset => "'" + dateTimeOffset.UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss.ffffff", CultureInfo.InvariantCulture) + "'",
            _ => "'" + EscapeSqlString(source, Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty) + "'"
        };
    }

    private static string EscapeSqlString(CharacterDatabaseSource source, string value)
    {
        return source.Provider == CharacterDatabaseProvider.Sqlite
            ? value.Replace("'", "''", StringComparison.Ordinal)
            : value
                .Replace("\\", "\\\\", StringComparison.Ordinal)
                .Replace("'", "\\'", StringComparison.Ordinal)
                .Replace("\0", "\\0", StringComparison.Ordinal)
                .Replace("\r", "\\r", StringComparison.Ordinal)
                .Replace("\n", "\\n", StringComparison.Ordinal)
                .Replace("\t", "\\t", StringComparison.Ordinal);
    }

    private static async ValueTask<string> ComputeSha256Async(string path, CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(path);
        var hash = await SHA256.HashDataAsync(stream, cancellationToken).ConfigureAwait(false);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static string MakeSafeFileName(string value)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var chars = value.Select(ch => invalid.Contains(ch) ? '-' : ch).ToArray();
        return string.IsNullOrWhiteSpace(value) ? "character" : new string(chars);
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private enum CharacterDatabaseProvider
    {
        Sqlite,
        MySql
    }

    private sealed record CharacterDatabaseSource(
        CharacterDatabaseProvider Provider,
        string ConnectionString,
        string DatabaseName,
        string SourceName,
        string? SqliteFilePath = null)
    {
        public string DisplayProvider => Provider == CharacterDatabaseProvider.Sqlite ? "SQLite" : "MySQL";
    }

    private sealed record CharacterTableAvailability(
        bool AbilityAvailable,
        bool BackpackAvailable,
        bool WarehouseAvailable,
        bool ItemNameAvailable);

    private sealed record CharacterStats(int TotalCount, int ActiveCount, int DeletedCount);

    private sealed record CharacterLeaderboardStats(int ActiveCount, int TotalMatchedCount);

    private sealed record CharacterLeaderboardAvailability(
        IReadOnlyDictionary<string, bool> CharacterColumns,
        bool AbilityTableAvailable,
        IReadOnlyDictionary<string, bool> AbilityColumns)
    {
        public bool GameGoldAvailable => HasCharacterColumn("FLD_GameGold");

        public bool AbilityExperienceAvailable => AbilityTableAvailable && HasAbilityColumn("FLD_Exp");

        public bool HasCharacterColumn(string columnName)
        {
            return CharacterColumns.TryGetValue(columnName, out var exists) && exists;
        }

        public bool HasAbilityColumn(string columnName)
        {
            return AbilityColumns.TryGetValue(columnName, out var exists) && exists;
        }
    }

    private sealed record CharacterLeaderboardBoardSpec(
        string Key,
        string Name,
        string ValueLabel,
        string Description,
        IReadOnlyList<string> RequiredCharacterColumns,
        IReadOnlyList<string> RequiredAbilityColumns,
        string ValueExpression,
        string OrderExpression,
        bool UseAbilityExperienceTieBreak);

    private sealed record CharacterBackupTablePlan(string TableName, string FilterColumn);

    private sealed record CharacterRecoveryMetadata(
        long CharacterId,
        string CharacterName,
        DateTimeOffset? CreatedAtUtc);

    private sealed record CharacterItemArea(string TableName, string DisplayName, bool IncludeCharacterName);
}
