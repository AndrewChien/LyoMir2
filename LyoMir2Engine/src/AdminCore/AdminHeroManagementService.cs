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

public sealed class AdminHeroManagementService : IAdminHeroManagementService
{
    private const int DefaultTake = 50;
    private const int MaxTake = 200;
    private const int DefaultRecoveryPackageTake = 10;
    private const int MaxRecoveryPackageTake = 50;
    private const string CharacterTableName = "TBL_CHARACTER";
    private const string HeroTableName = "TBL_LIMITED_HERO";
    private const string StdItemsTableName = "TBL_StdItems";
    private const string MagicTableName = "TBL_MAGICS";
    private const string AlternativeMagicTableName = "TBL_Magics";
    private const string EquippedItemAreaKey = "Equipped";
    private const string BackpackItemAreaKey = "Backpack";
    private const string StorageItemAreaKey = "Storage";
    private const string DefaultSqliteConnectionString = "Data Source=..\\Mir2.db;Cache=Shared;Mode=ReadWriteCreate;";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly AdminProjectOptions options;
    private readonly IAdminAuditSink auditSink;

    public AdminHeroManagementService(AdminProjectOptions options, IAdminAuditSink auditSink)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
        this.auditSink = auditSink ?? throw new ArgumentNullException(nameof(auditSink));
    }

    public async ValueTask<AdminHeroSearchResultDto> SearchHeroesAsync(
        string? keyword,
        string? status,
        int? take,
        CancellationToken cancellationToken = default)
    {
        var source = ResolveHeroDatabaseSource();
        var normalizedKeyword = NormalizeKeyword(keyword);
        var normalizedStatus = NormalizeStatus(status);
        var normalizedTake = NormalizeTake(take);

        if (source.Provider == HeroDatabaseProvider.Sqlite
            && !string.IsNullOrWhiteSpace(source.SqliteFilePath)
            && !File.Exists(source.SqliteFilePath))
        {
            return new AdminHeroSearchResultDto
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
        if (!await TableExistsAsync(connection, source, HeroTableName, cancellationToken).ConfigureAwait(false))
        {
            return new AdminHeroSearchResultDto
            {
                GeneratedAtUtc = DateTimeOffset.UtcNow,
                Provider = source.DisplayProvider,
                SourceName = source.SourceName,
                SourceStatus = "未发现英雄表",
                Keyword = normalizedKeyword,
                Status = normalizedStatus,
                Take = normalizedTake
            };
        }

        if (!await TableExistsAsync(connection, source, CharacterTableName, cancellationToken).ConfigureAwait(false))
        {
            return new AdminHeroSearchResultDto
            {
                GeneratedAtUtc = DateTimeOffset.UtcNow,
                Provider = source.DisplayProvider,
                SourceName = source.SourceName,
                SourceStatus = "未发现主人角色表",
                Keyword = normalizedKeyword,
                Status = normalizedStatus,
                Take = normalizedTake
            };
        }

        var stats = await ReadHeroStatsAsync(connection, normalizedKeyword, cancellationToken).ConfigureAwait(false);
        var items = await ReadHeroItemsAsync(connection, normalizedKeyword, normalizedStatus, normalizedTake, cancellationToken).ConfigureAwait(false);

        return new AdminHeroSearchResultDto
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
                "Sealed" => stats.SealedCount,
                _ => stats.TotalCount
            },
            ActiveCount = stats.ActiveCount,
            SealedCount = stats.SealedCount,
            OwnerCount = stats.OwnerCount,
            ReturnedCount = items.Count,
            Items = items
        };
    }

    public async ValueTask<AdminHeroDetailDto> GetHeroAsync(
        long heroId,
        CancellationToken cancellationToken = default)
    {
        var normalizedId = NormalizeHeroId(heroId);
        var source = ResolveHeroDatabaseSource();
        await using var connection = await OpenExistingHeroDatabaseAsync(source, cancellationToken).ConfigureAwait(false);
        var hero = await ReadHeroAsync(connection, normalizedId, cancellationToken).ConfigureAwait(false);
        var snapshotText = await ReadHeroSnapshotTextAsync(connection, source, normalizedId, cancellationToken).ConfigureAwait(false);
        var itemNames = await ReadItemNameLookupAsync(connection, source, cancellationToken).ConfigureAwait(false);
        var itemCatalog = await ReadItemCatalogAsync(connection, source, cancellationToken).ConfigureAwait(false);
        var magicNames = await ReadMagicNameLookupAsync(connection, source, cancellationToken).ConfigureAwait(false);
        var magicCatalog = BuildMagicCatalog(magicNames);
        var snapshot = BuildSnapshotDetail(snapshotText, itemNames, magicNames);
        var recoveryPackages = await ReadHeroRecoveryPackagesAsync(normalizedId, DefaultRecoveryPackageTake, cancellationToken).ConfigureAwait(false);
        var warnings = new List<string>();
        if (hero.OwnerIsDeleted)
        {
            warnings.Add("主人角色已删除，处理英雄前需要先确认角色恢复或清理策略。");
        }

        if (!hero.SnapshotAvailable)
        {
            warnings.Add("英雄快照为空，运行端可能无法恢复该英雄的背包、装备或技能状态。");
        }
        else if (snapshot is not null && !snapshot.Parsed)
        {
            warnings.Add("英雄快照无法按当前协议解析，只能展示摘要，不能核对背包、装备或技能。");
        }

        return new AdminHeroDetailDto
        {
            Hero = hero,
            Snapshot = snapshot,
            AvailableMagics = magicCatalog,
            AvailableItems = itemCatalog,
            RecoveryPackages = recoveryPackages,
            SourceNote = "英雄数据来自角色库 TBL_LIMITED_HERO；当前已开放封印、解除封印、召回、删除已封印英雄、已封印英雄技能快照新增/调整/删除/编号替换，已封印英雄快照物品新增/删除/移动/持久与附加值编辑，以及英雄状态恢复包预览和执行回滚。",
            Warnings = warnings
        };
    }

    public async ValueTask<AdminHeroRecoveryPackagePageDto> GetRecoveryPackagesAsync(
        long heroId,
        int? take,
        CancellationToken cancellationToken = default)
    {
        var normalizedId = NormalizeHeroId(heroId);
        var normalizedTake = NormalizeRecoveryPackageTake(take);
        var items = await ReadHeroRecoveryPackagesAsync(normalizedId, normalizedTake, cancellationToken).ConfigureAwait(false);
        return new AdminHeroRecoveryPackagePageDto
        {
            BackupRoot = Path.GetFullPath(options.BackupRoot),
            ReturnedCount = items.Count,
            Items = items
        };
    }

    public async ValueTask<AdminHeroRecoveryPreviewDto> PreviewRecoveryPackageAsync(
        long heroId,
        AdminHeroRecoveryPreviewRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var normalizedId = NormalizeHeroId(heroId);
        var packagePath = ResolveHeroRecoveryPackagePath(normalizedId, request.BackupPath);
        return await BuildHeroRecoveryPreviewAsync(normalizedId, packagePath, cancellationToken).ConfigureAwait(false);
    }

    public async ValueTask<AdminHeroOperationResultDto> RestoreRecoveryPackageAsync(
        string actor,
        string? clientIp,
        long heroId,
        AdminHeroRecoveryApplyRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var normalizedId = NormalizeHeroId(heroId);
        var reason = NormalizeReason(request.Reason);
        var expectedSha256 = NormalizeSha256(request.ExpectedSha256);
        var packagePath = ResolveHeroRecoveryPackagePath(normalizedId, request.BackupPath);
        var preview = await BuildHeroRecoveryPreviewAsync(normalizedId, packagePath, cancellationToken).ConfigureAwait(false);
        if (!preview.CanRestore)
        {
            throw new InvalidOperationException(preview.BlockReason);
        }

        if (!string.Equals(expectedSha256, preview.Sha256, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("恢复包校验值已变化，请重新预览后再恢复。");
        }

        var source = ResolveHeroDatabaseSource();
        await using var connection = await OpenExistingHeroDatabaseAsync(source, cancellationToken).ConfigureAwait(false);
        var before = await TryReadHeroAsync(connection, normalizedId, cancellationToken).ConfigureAwait(false);
        AdminBackupRecordDto? preRestoreBackup = null;
        if (before is not null)
        {
            preRestoreBackup = await BackupHeroRowsAsync(connection, source, before, cancellationToken).ConfigureAwait(false);
            if (preRestoreBackup is null)
            {
                throw new InvalidOperationException("恢复前英雄行备份生成失败，请重新核对后再执行恢复。");
            }
        }

        var executedStatements = await ExecuteHeroRecoveryStatementsAsync(
            connection,
            preview.SqlStatements,
            cancellationToken).ConfigureAwait(false);
        var after = await ReadHeroAsync(connection, normalizedId, cancellationToken).ConfigureAwait(false);
        const string operation = "恢复英雄状态恢复包";
        var message = "英雄状态已从恢复包回滚：" + after.HeroName + " / SQL " + executedStatements.ToString(CultureInfo.InvariantCulture) + " 条";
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

        return new AdminHeroOperationResultDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            HeroId = after.Id,
            HeroName = after.HeroName,
            Operation = operation,
            Result = "Success",
            Message = message,
            BackupFileCount = preRestoreBackup is null ? 0 : 1
        };
    }

    public async ValueTask<AdminHeroOperationResultDto> ChangeStatusAsync(
        string actor,
        string? clientIp,
        long heroId,
        AdminHeroStatusChangeRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var normalizedId = NormalizeHeroId(heroId);
        var reason = NormalizeReason(request.Reason);
        var source = ResolveHeroDatabaseSource();
        await using var connection = await OpenExistingHeroDatabaseAsync(source, cancellationToken).ConfigureAwait(false);
        var before = await ReadHeroAsync(connection, normalizedId, cancellationToken).ConfigureAwait(false);
        if (before.IsSealed == request.IsSealed)
        {
            throw new InvalidOperationException(request.IsSealed ? "英雄已经处于封印状态。" : "英雄当前未封印。");
        }

        if (!request.IsSealed && before.OwnerIsDeleted)
        {
            throw new InvalidOperationException("主人角色已删除，不能解除英雄封印。");
        }

        var backup = await BackupHeroRowsAsync(connection, source, before, cancellationToken).ConfigureAwait(false);
        var updatedRows = await ExecuteHeroUpdateAsync(
            connection,
            "UPDATE " + QuoteIdentifier(source, HeroTableName)
                + " SET " + QuoteIdentifier(source, "FLD_SEALED") + "=@sealed, "
                + QuoteIdentifier(source, "FLD_UPDATED_AT") + "=@updatedAt WHERE "
                + QuoteIdentifier(source, "Id") + "=@id;",
            command =>
            {
                AddParameter(command, "@sealed", request.IsSealed ? 1 : 0);
                AddParameter(command, "@updatedAt", DateTime.Now);
                AddParameter(command, "@id", normalizedId);
            },
            cancellationToken).ConfigureAwait(false);
        if (updatedRows <= 0)
        {
            throw new InvalidOperationException("英雄状态写入失败。");
        }

        var after = await ReadHeroAsync(connection, normalizedId, cancellationToken).ConfigureAwait(false);
        var operation = request.IsSealed ? "封印英雄" : "解除英雄封印";
        var message = operation + "已完成：" + after.HeroName;
        await WriteOperationAuditAsync(
            actor,
            clientIp,
            operation,
            reason,
            before,
            after,
            backup,
            cancellationToken).ConfigureAwait(false);

        return new AdminHeroOperationResultDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            HeroId = after.Id,
            HeroName = after.HeroName,
            Operation = operation,
            Result = "Success",
            Message = message,
            BackupFileCount = backup is null ? 0 : 1
        };
    }

    public async ValueTask<AdminHeroOperationResultDto> RecallAsync(
        string actor,
        string? clientIp,
        long heroId,
        AdminHeroRecallRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var normalizedId = NormalizeHeroId(heroId);
        var reason = NormalizeReason(request.Reason);
        var source = ResolveHeroDatabaseSource();
        await using var connection = await OpenExistingHeroDatabaseAsync(source, cancellationToken).ConfigureAwait(false);
        var before = await ReadHeroAsync(connection, normalizedId, cancellationToken).ConfigureAwait(false);
        if (before.IsSealed)
        {
            throw new InvalidOperationException("英雄已封印，不能召回。");
        }

        if (before.OwnerIsDeleted)
        {
            throw new InvalidOperationException("主人角色已删除，不能召回英雄。");
        }

        if (string.IsNullOrWhiteSpace(before.OwnerMapName))
        {
            throw new InvalidOperationException("主人角色当前位置为空，不能召回英雄。");
        }

        if (string.Equals(before.MapName, before.OwnerMapName, StringComparison.OrdinalIgnoreCase)
            && before.X == before.OwnerX
            && before.Y == before.OwnerY)
        {
            throw new InvalidOperationException("英雄已在主人当前位置。");
        }

        var backup = await BackupHeroRowsAsync(connection, source, before, cancellationToken).ConfigureAwait(false);
        var updatedRows = await ExecuteHeroUpdateAsync(
            connection,
            "UPDATE " + QuoteIdentifier(source, HeroTableName)
                + " SET " + QuoteIdentifier(source, "FLD_MAPNAME") + "=@mapName, "
                + QuoteIdentifier(source, "FLD_CX") + "=@x, "
                + QuoteIdentifier(source, "FLD_CY") + "=@y, "
                + QuoteIdentifier(source, "FLD_UPDATED_AT") + "=@updatedAt WHERE "
                + QuoteIdentifier(source, "Id") + "=@id;",
            command =>
            {
                AddParameter(command, "@mapName", before.OwnerMapName);
                AddParameter(command, "@x", before.OwnerX);
                AddParameter(command, "@y", before.OwnerY);
                AddParameter(command, "@updatedAt", DateTime.Now);
                AddParameter(command, "@id", normalizedId);
            },
            cancellationToken).ConfigureAwait(false);
        if (updatedRows <= 0)
        {
            throw new InvalidOperationException("英雄召回写入失败。");
        }

        var after = await ReadHeroAsync(connection, normalizedId, cancellationToken).ConfigureAwait(false);
        const string operation = "召回英雄";
        var message = operation + "已完成：" + after.HeroName + " -> " + after.MapName + " " + after.X.ToString(CultureInfo.InvariantCulture) + "," + after.Y.ToString(CultureInfo.InvariantCulture);
        await WriteOperationAuditAsync(
            actor,
            clientIp,
            operation,
            reason,
            before,
            after,
            backup,
            cancellationToken).ConfigureAwait(false);

        return new AdminHeroOperationResultDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            HeroId = after.Id,
            HeroName = after.HeroName,
            Operation = operation,
            Result = "Success",
            Message = message,
            BackupFileCount = backup is null ? 0 : 1
        };
    }

    public async ValueTask<AdminHeroOperationResultDto> DeleteAsync(
        string actor,
        string? clientIp,
        long heroId,
        AdminHeroDeleteRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var normalizedId = NormalizeHeroId(heroId);
        var reason = NormalizeReason(request.Reason);
        var source = ResolveHeroDatabaseSource();
        await using var connection = await OpenExistingHeroDatabaseAsync(source, cancellationToken).ConfigureAwait(false);
        var before = await ReadHeroAsync(connection, normalizedId, cancellationToken).ConfigureAwait(false);
        if (!before.IsSealed)
        {
            throw new InvalidOperationException("英雄删除前必须先封印。");
        }

        var backup = await BackupHeroRowsAsync(connection, source, before, cancellationToken).ConfigureAwait(false);
        var deletedRows = await ExecuteHeroUpdateAsync(
            connection,
            "DELETE FROM " + QuoteIdentifier(source, HeroTableName)
                + " WHERE " + QuoteIdentifier(source, "Id") + "=@id;",
            command => AddParameter(command, "@id", normalizedId),
            cancellationToken).ConfigureAwait(false);
        if (deletedRows <= 0)
        {
            throw new InvalidOperationException("英雄删除写入失败。");
        }

        const string operation = "删除英雄";
        var message = operation + "已完成：" + before.HeroName;
        await WriteDeleteAuditAsync(
            actor,
            clientIp,
            operation,
            reason,
            before,
            backup,
            cancellationToken).ConfigureAwait(false);

        return new AdminHeroOperationResultDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            HeroId = before.Id,
            HeroName = before.HeroName,
            Operation = operation,
            Result = "Success",
            Message = message,
            BackupFileCount = backup is null ? 0 : 1
        };
    }

    public async ValueTask<AdminHeroOperationResultDto> UpdateSkillAsync(
        string actor,
        string? clientIp,
        long heroId,
        AdminHeroSkillUpdateRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var normalizedId = NormalizeHeroId(heroId);
        var slot = NormalizeSkillSlot(request.Slot);
        var expectedMagicId = NormalizeMagicId(request.MagicId);
        var level = NormalizeSkillLevel(request.Level);
        var key = NormalizeSkillKey(request.Key);
        var trainPoint = NormalizeSkillTrainPoint(request.TrainPoint);
        var reason = NormalizeReason(request.Reason);

        var source = ResolveHeroDatabaseSource();
        await using var connection = await OpenExistingHeroDatabaseAsync(source, cancellationToken).ConfigureAwait(false);
        var before = await ReadHeroAsync(connection, normalizedId, cancellationToken).ConfigureAwait(false);
        if (!before.IsSealed)
        {
            throw new InvalidOperationException("英雄技能快照编辑前必须先封印。");
        }

        var snapshotText = await ReadHeroSnapshotTextAsync(connection, source, normalizedId, cancellationToken).ConfigureAwait(false);
        var snapshot = DecodeHeroSnapshotForWrite(snapshotText);
        if (snapshot.Magic is null || slot >= snapshot.Magic.Length)
        {
            throw new InvalidOperationException("英雄快照中没有指定技能槽。");
        }

        var magic = snapshot.Magic[slot];
        if (magic is null || magic.wMagIdx <= 0)
        {
            throw new InvalidOperationException("指定技能槽没有技能记录。");
        }

        if (magic.wMagIdx != expectedMagicId)
        {
            throw new InvalidOperationException("英雄技能快照已变化，请刷新后重试。");
        }

        if (magic.btLevel == level && magic.btKey == key && magic.nTranPoint == trainPoint)
        {
            throw new InvalidOperationException("没有需要保存的技能变更。");
        }

        var magicNames = await ReadMagicNameLookupAsync(connection, source, cancellationToken).ConfigureAwait(false);
        var beforeSkill = BuildSnapshotMagic(slot, magic, magicNames);
        var backup = await BackupHeroRowsAsync(connection, source, before, cancellationToken).ConfigureAwait(false);
        magic.btLevel = (byte)level;
        magic.btKey = (byte)key;
        magic.nTranPoint = trainPoint;
        snapshot.UpdatedUtcTicks = DateTime.UtcNow.Ticks;
        var afterSkill = BuildSnapshotMagic(slot, magic, magicNames);
        var encodedSnapshot = EncodeHeroSnapshot(snapshot);
        var updatedRows = await ExecuteHeroUpdateAsync(
            connection,
            "UPDATE " + QuoteIdentifier(source, HeroTableName)
                + " SET " + QuoteIdentifier(source, "FLD_SNAPSHOT") + "=@snapshot, "
                + QuoteIdentifier(source, "FLD_UPDATED_AT") + "=@updatedAt WHERE "
                + QuoteIdentifier(source, "Id") + "=@id;",
            command =>
            {
                AddParameter(command, "@snapshot", encodedSnapshot);
                AddParameter(command, "@updatedAt", DateTime.Now);
                AddParameter(command, "@id", normalizedId);
            },
            cancellationToken).ConfigureAwait(false);
        if (updatedRows <= 0)
        {
            throw new InvalidOperationException("英雄技能快照写入失败。");
        }

        var after = await ReadHeroAsync(connection, normalizedId, cancellationToken).ConfigureAwait(false);
        const string operation = "调整英雄技能";
        var message = operation + "已完成：" + after.HeroName + " / " + FormatSkillName(afterSkill);
        await WriteSkillAuditAsync(
            actor,
            clientIp,
            operation,
            reason,
            before,
            after,
            beforeSkill,
            afterSkill,
            backup,
            cancellationToken).ConfigureAwait(false);

        return new AdminHeroOperationResultDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            HeroId = after.Id,
            HeroName = after.HeroName,
            Operation = operation,
            Result = "Success",
            Message = message,
            BackupFileCount = backup is null ? 0 : 1
        };
    }

    public async ValueTask<AdminHeroOperationResultDto> AddSkillAsync(
        string actor,
        string? clientIp,
        long heroId,
        AdminHeroSkillAddRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var normalizedId = NormalizeHeroId(heroId);
        var slot = NormalizeSkillSlot(request.Slot);
        var magicId = NormalizeMagicId(request.MagicId);
        var level = NormalizeSkillLevel(request.Level);
        var key = NormalizeSkillKey(request.Key);
        var trainPoint = NormalizeSkillTrainPoint(request.TrainPoint);
        var reason = NormalizeReason(request.Reason);

        var source = ResolveHeroDatabaseSource();
        await using var connection = await OpenExistingHeroDatabaseAsync(source, cancellationToken).ConfigureAwait(false);
        var before = await ReadHeroAsync(connection, normalizedId, cancellationToken).ConfigureAwait(false);
        if (!before.IsSealed)
        {
            throw new InvalidOperationException("英雄技能快照新增前必须先封印。");
        }

        var snapshotText = await ReadHeroSnapshotTextAsync(connection, source, normalizedId, cancellationToken).ConfigureAwait(false);
        var snapshot = DecodeHeroSnapshotForWrite(snapshotText);
        if (snapshot.Magic is null || slot >= snapshot.Magic.Length)
        {
            throw new InvalidOperationException("英雄快照中没有指定技能槽。");
        }

        var current = snapshot.Magic[slot];
        if (current is not null && current.wMagIdx > 0)
        {
            throw new InvalidOperationException("指定技能槽已经存在技能记录。");
        }

        if (snapshot.Magic.Any(item => item is not null && item.wMagIdx == magicId))
        {
            throw new InvalidOperationException("英雄快照中已经存在该技能，不能重复新增。");
        }

        var magicNames = await ReadMagicNameLookupAsync(connection, source, cancellationToken).ConfigureAwait(false);
        if (magicNames.Count == 0)
        {
            throw new InvalidOperationException("未发现技能基础表，不能新增英雄技能。");
        }

        if (!magicNames.ContainsKey(magicId))
        {
            throw new InvalidOperationException("技能编号未在基础技能表中找到，不能新增英雄技能。");
        }

        var beforeSkill = BuildEmptySnapshotMagic(slot);
        var backup = await BackupHeroRowsAsync(connection, source, before, cancellationToken).ConfigureAwait(false);
        var addedSkillRecord = new TMagicRcd
        {
            wMagIdx = (ushort)magicId,
            btLevel = (byte)level,
            btKey = (byte)key,
            nTranPoint = trainPoint
        };
        snapshot.Magic[slot] = addedSkillRecord;
        snapshot.UpdatedUtcTicks = DateTime.UtcNow.Ticks;
        var afterSkill = BuildSnapshotMagic(slot, addedSkillRecord, magicNames);
        var encodedSnapshot = EncodeHeroSnapshot(snapshot);
        var updatedRows = await ExecuteHeroUpdateAsync(
            connection,
            "UPDATE " + QuoteIdentifier(source, HeroTableName)
                + " SET " + QuoteIdentifier(source, "FLD_SNAPSHOT") + "=@snapshot, "
                + QuoteIdentifier(source, "FLD_UPDATED_AT") + "=@updatedAt WHERE "
                + QuoteIdentifier(source, "Id") + "=@id;",
            command =>
            {
                AddParameter(command, "@snapshot", encodedSnapshot);
                AddParameter(command, "@updatedAt", DateTime.Now);
                AddParameter(command, "@id", normalizedId);
            },
            cancellationToken).ConfigureAwait(false);
        if (updatedRows <= 0)
        {
            throw new InvalidOperationException("英雄技能快照写入失败。");
        }

        var after = await ReadHeroAsync(connection, normalizedId, cancellationToken).ConfigureAwait(false);
        const string operation = "新增英雄技能";
        var message = operation + "已完成：" + after.HeroName + " / " + FormatSkillName(afterSkill);
        await WriteSkillAuditAsync(
            actor,
            clientIp,
            operation,
            reason,
            before,
            after,
            beforeSkill,
            afterSkill,
            backup,
            cancellationToken).ConfigureAwait(false);

        return new AdminHeroOperationResultDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            HeroId = after.Id,
            HeroName = after.HeroName,
            Operation = operation,
            Result = "Success",
            Message = message,
            BackupFileCount = backup is null ? 0 : 1
        };
    }

    public async ValueTask<AdminHeroOperationResultDto> DeleteSkillAsync(
        string actor,
        string? clientIp,
        long heroId,
        AdminHeroSkillDeleteRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var normalizedId = NormalizeHeroId(heroId);
        var slot = NormalizeSkillSlot(request.Slot);
        var expectedMagicId = NormalizeMagicId(request.MagicId);
        var reason = NormalizeReason(request.Reason);

        var source = ResolveHeroDatabaseSource();
        await using var connection = await OpenExistingHeroDatabaseAsync(source, cancellationToken).ConfigureAwait(false);
        var before = await ReadHeroAsync(connection, normalizedId, cancellationToken).ConfigureAwait(false);
        if (!before.IsSealed)
        {
            throw new InvalidOperationException("英雄技能快照删除前必须先封印。");
        }

        var snapshotText = await ReadHeroSnapshotTextAsync(connection, source, normalizedId, cancellationToken).ConfigureAwait(false);
        var snapshot = DecodeHeroSnapshotForWrite(snapshotText);
        if (snapshot.Magic is null || slot >= snapshot.Magic.Length)
        {
            throw new InvalidOperationException("英雄快照中没有指定技能槽。");
        }

        var magic = snapshot.Magic[slot];
        if (magic is null || magic.wMagIdx <= 0)
        {
            throw new InvalidOperationException("指定技能槽没有技能记录。");
        }

        if (magic.wMagIdx != expectedMagicId)
        {
            throw new InvalidOperationException("英雄技能快照已变化，请刷新后重试。");
        }

        var magicNames = await ReadMagicNameLookupAsync(connection, source, cancellationToken).ConfigureAwait(false);
        var beforeSkill = BuildSnapshotMagic(slot, magic, magicNames);
        var backup = await BackupHeroRowsAsync(connection, source, before, cancellationToken).ConfigureAwait(false);
        snapshot.Magic[slot] = new TMagicRcd();
        snapshot.UpdatedUtcTicks = DateTime.UtcNow.Ticks;
        var afterSkill = BuildEmptySnapshotMagic(slot);
        var encodedSnapshot = EncodeHeroSnapshot(snapshot);
        var updatedRows = await ExecuteHeroUpdateAsync(
            connection,
            "UPDATE " + QuoteIdentifier(source, HeroTableName)
                + " SET " + QuoteIdentifier(source, "FLD_SNAPSHOT") + "=@snapshot, "
                + QuoteIdentifier(source, "FLD_UPDATED_AT") + "=@updatedAt WHERE "
                + QuoteIdentifier(source, "Id") + "=@id;",
            command =>
            {
                AddParameter(command, "@snapshot", encodedSnapshot);
                AddParameter(command, "@updatedAt", DateTime.Now);
                AddParameter(command, "@id", normalizedId);
            },
            cancellationToken).ConfigureAwait(false);
        if (updatedRows <= 0)
        {
            throw new InvalidOperationException("英雄技能快照写入失败。");
        }

        var after = await ReadHeroAsync(connection, normalizedId, cancellationToken).ConfigureAwait(false);
        const string operation = "删除英雄技能";
        var message = operation + "已完成：" + after.HeroName + " / " + FormatSkillName(beforeSkill);
        await WriteSkillAuditAsync(
            actor,
            clientIp,
            operation,
            reason,
            before,
            after,
            beforeSkill,
            afterSkill,
            backup,
            cancellationToken).ConfigureAwait(false);

        return new AdminHeroOperationResultDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            HeroId = after.Id,
            HeroName = after.HeroName,
            Operation = operation,
            Result = "Success",
            Message = message,
            BackupFileCount = backup is null ? 0 : 1
        };
    }

    public async ValueTask<AdminHeroOperationResultDto> ReplaceSkillAsync(
        string actor,
        string? clientIp,
        long heroId,
        AdminHeroSkillReplaceRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var normalizedId = NormalizeHeroId(heroId);
        var slot = NormalizeSkillSlot(request.Slot);
        var currentMagicId = NormalizeMagicId(request.CurrentMagicId);
        var newMagicId = NormalizeMagicId(request.NewMagicId);
        var reason = NormalizeReason(request.Reason);
        if (currentMagicId == newMagicId)
        {
            throw new InvalidOperationException("新旧技能编号相同，没有需要替换的技能。");
        }

        var source = ResolveHeroDatabaseSource();
        await using var connection = await OpenExistingHeroDatabaseAsync(source, cancellationToken).ConfigureAwait(false);
        var before = await ReadHeroAsync(connection, normalizedId, cancellationToken).ConfigureAwait(false);
        if (!before.IsSealed)
        {
            throw new InvalidOperationException("英雄技能编号替换前必须先封印。");
        }

        var snapshotText = await ReadHeroSnapshotTextAsync(connection, source, normalizedId, cancellationToken).ConfigureAwait(false);
        var snapshot = DecodeHeroSnapshotForWrite(snapshotText);
        if (snapshot.Magic is null || slot >= snapshot.Magic.Length)
        {
            throw new InvalidOperationException("英雄快照中没有指定技能槽。");
        }

        var magic = snapshot.Magic[slot];
        if (magic is null || magic.wMagIdx <= 0)
        {
            throw new InvalidOperationException("指定技能槽没有技能记录。");
        }

        if (magic.wMagIdx != currentMagicId)
        {
            throw new InvalidOperationException("英雄技能快照已变化，请刷新后重试。");
        }

        for (var index = 0; index < snapshot.Magic.Length; index++)
        {
            if (index != slot && snapshot.Magic[index] is not null && snapshot.Magic[index].wMagIdx == newMagicId)
            {
                throw new InvalidOperationException("英雄快照中已经存在目标技能，不能替换为重复技能。");
            }
        }

        var magicNames = await ReadMagicNameLookupAsync(connection, source, cancellationToken).ConfigureAwait(false);
        if (magicNames.Count == 0)
        {
            throw new InvalidOperationException("未发现技能基础表，不能替换英雄技能编号。");
        }

        if (!magicNames.ContainsKey(newMagicId))
        {
            throw new InvalidOperationException("目标技能编号未在基础技能表中找到，不能替换英雄技能编号。");
        }

        var beforeSkill = BuildSnapshotMagic(slot, magic, magicNames);
        var backup = await BackupHeroRowsAsync(connection, source, before, cancellationToken).ConfigureAwait(false);
        magic.wMagIdx = (ushort)newMagicId;
        snapshot.UpdatedUtcTicks = DateTime.UtcNow.Ticks;
        var afterSkill = BuildSnapshotMagic(slot, magic, magicNames);
        var encodedSnapshot = EncodeHeroSnapshot(snapshot);
        var updatedRows = await ExecuteHeroUpdateAsync(
            connection,
            "UPDATE " + QuoteIdentifier(source, HeroTableName)
                + " SET " + QuoteIdentifier(source, "FLD_SNAPSHOT") + "=@snapshot, "
                + QuoteIdentifier(source, "FLD_UPDATED_AT") + "=@updatedAt WHERE "
                + QuoteIdentifier(source, "Id") + "=@id;",
            command =>
            {
                AddParameter(command, "@snapshot", encodedSnapshot);
                AddParameter(command, "@updatedAt", DateTime.Now);
                AddParameter(command, "@id", normalizedId);
            },
            cancellationToken).ConfigureAwait(false);
        if (updatedRows <= 0)
        {
            throw new InvalidOperationException("英雄技能快照写入失败。");
        }

        var after = await ReadHeroAsync(connection, normalizedId, cancellationToken).ConfigureAwait(false);
        const string operation = "替换英雄技能编号";
        var message = operation + "已完成：" + after.HeroName + " / " + FormatSkillName(beforeSkill) + " -> " + FormatSkillName(afterSkill);
        await WriteSkillAuditAsync(
            actor,
            clientIp,
            operation,
            reason,
            before,
            after,
            beforeSkill,
            afterSkill,
            backup,
            cancellationToken).ConfigureAwait(false);

        return new AdminHeroOperationResultDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            HeroId = after.Id,
            HeroName = after.HeroName,
            Operation = operation,
            Result = "Success",
            Message = message,
            BackupFileCount = backup is null ? 0 : 1
        };
    }

    public async ValueTask<AdminHeroOperationResultDto> DeleteItemAsync(
        string actor,
        string? clientIp,
        long heroId,
        AdminHeroItemDeleteRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var normalizedId = NormalizeHeroId(heroId);
        var areaKey = NormalizeItemAreaKey(request.AreaKey);
        var slot = NormalizeItemSlot(request.Slot);
        var expectedMakeIndex = NormalizeItemMakeIndex(request.MakeIndex);
        var expectedStdIndex = NormalizeItemStdIndex(request.StdIndex);
        var reason = NormalizeReason(request.Reason);

        var source = ResolveHeroDatabaseSource();
        await using var connection = await OpenExistingHeroDatabaseAsync(source, cancellationToken).ConfigureAwait(false);
        var before = await ReadHeroAsync(connection, normalizedId, cancellationToken).ConfigureAwait(false);
        if (!before.IsSealed)
        {
            throw new InvalidOperationException("英雄快照物品删除前必须先封印。");
        }

        var snapshotText = await ReadHeroSnapshotTextAsync(connection, source, normalizedId, cancellationToken).ConfigureAwait(false);
        var snapshot = DecodeHeroSnapshotForWrite(snapshotText);
        var items = ResolveSnapshotItemArray(snapshot, areaKey);
        if (slot >= items.Length)
        {
            throw new InvalidOperationException("英雄快照中没有指定物品槽。");
        }

        var item = items[slot];
        if (IsEmptySnapshotItem(item))
        {
            throw new InvalidOperationException("指定物品槽没有物品记录。");
        }

        if (item.MakeIndex != expectedMakeIndex || item.wIndex != expectedStdIndex)
        {
            throw new InvalidOperationException("英雄物品快照已变化，请刷新后重试。");
        }

        var itemNames = await ReadItemNameLookupAsync(connection, source, cancellationToken).ConfigureAwait(false);
        var beforeItem = BuildSnapshotItem(areaKey, FormatItemArea(areaKey), slot, item, itemNames);
        var backup = await BackupHeroRowsAsync(connection, source, before, cancellationToken).ConfigureAwait(false);
        items[slot] = new TUserItem();
        snapshot.UpdatedUtcTicks = DateTime.UtcNow.Ticks;
        var afterItem = BuildEmptySnapshotItem(areaKey, slot);
        var encodedSnapshot = EncodeHeroSnapshot(snapshot);
        var updatedRows = await ExecuteHeroUpdateAsync(
            connection,
            "UPDATE " + QuoteIdentifier(source, HeroTableName)
                + " SET " + QuoteIdentifier(source, "FLD_SNAPSHOT") + "=@snapshot, "
                + QuoteIdentifier(source, "FLD_UPDATED_AT") + "=@updatedAt WHERE "
                + QuoteIdentifier(source, "Id") + "=@id;",
            command =>
            {
                AddParameter(command, "@snapshot", encodedSnapshot);
                AddParameter(command, "@updatedAt", DateTime.Now);
                AddParameter(command, "@id", normalizedId);
            },
            cancellationToken).ConfigureAwait(false);
        if (updatedRows <= 0)
        {
            throw new InvalidOperationException("英雄物品快照写入失败。");
        }

        var after = await ReadHeroAsync(connection, normalizedId, cancellationToken).ConfigureAwait(false);
        const string operation = "删除英雄快照物品";
        var message = operation + "已完成：" + after.HeroName + " / " + FormatItemName(beforeItem);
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

        return new AdminHeroOperationResultDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            HeroId = after.Id,
            HeroName = after.HeroName,
            Operation = operation,
            Result = "Success",
            Message = message,
            BackupFileCount = backup is null ? 0 : 1
        };
    }

    public async ValueTask<AdminHeroOperationResultDto> AddItemAsync(
        string actor,
        string? clientIp,
        long heroId,
        AdminHeroItemAddRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var normalizedId = NormalizeHeroId(heroId);
        var targetAreaKey = NormalizeItemAreaKey(request.TargetAreaKey);
        var targetSlot = NormalizeItemSlot(request.TargetSlot);
        var stdIndex = NormalizeItemStdIndexForAdd(request.StdIndex);
        var reason = NormalizeReason(request.Reason);

        var source = ResolveHeroDatabaseSource();
        await using var connection = await OpenExistingHeroDatabaseAsync(source, cancellationToken).ConfigureAwait(false);
        var catalogItem = await ReadItemCatalogItemAsync(connection, source, stdIndex, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("未找到指定基础物品。");
        var before = await ReadHeroAsync(connection, normalizedId, cancellationToken).ConfigureAwait(false);
        if (!before.IsSealed)
        {
            throw new InvalidOperationException("英雄快照物品新增前必须先封印。");
        }

        var snapshotText = await ReadHeroSnapshotTextAsync(connection, source, normalizedId, cancellationToken).ConfigureAwait(false);
        var snapshot = DecodeHeroSnapshotForWrite(snapshotText);
        var targetItems = ResolveSnapshotItemArray(snapshot, targetAreaKey);
        if (targetSlot >= targetItems.Length)
        {
            throw new InvalidOperationException("英雄快照中没有指定目标物品槽。");
        }

        if (!IsEmptySnapshotItem(targetItems[targetSlot]))
        {
            throw new InvalidOperationException("目标物品槽已有物品，请选择空槽。");
        }

        var makeIndex = await AllocateHeroSnapshotItemMakeIndexAsync(connection, source, cancellationToken).ConfigureAwait(false);
        var itemNames = await ReadItemNameLookupAsync(connection, source, cancellationToken).ConfigureAwait(false);
        var beforeItem = BuildEmptySnapshotItem(targetAreaKey, targetSlot);
        var backup = await BackupHeroRowsAsync(connection, source, before, cancellationToken).ConfigureAwait(false);
        targetItems[targetSlot] = new TUserItem
        {
            MakeIndex = makeIndex,
            wIndex = (ushort)catalogItem.StdIndex,
            Dura = (ushort)catalogItem.DuraMax,
            DuraMax = (ushort)catalogItem.DuraMax,
            btValue = new byte[14]
        };
        snapshot.UpdatedUtcTicks = DateTime.UtcNow.Ticks;
        var afterItem = BuildSnapshotItem(targetAreaKey, FormatItemArea(targetAreaKey), targetSlot, targetItems[targetSlot], itemNames);
        var encodedSnapshot = EncodeHeroSnapshot(snapshot);
        var updatedRows = await ExecuteHeroUpdateAsync(
            connection,
            "UPDATE " + QuoteIdentifier(source, HeroTableName)
                + " SET " + QuoteIdentifier(source, "FLD_SNAPSHOT") + "=@snapshot, "
                + QuoteIdentifier(source, "FLD_UPDATED_AT") + "=@updatedAt WHERE "
                + QuoteIdentifier(source, "Id") + "=@id;",
            command =>
            {
                AddParameter(command, "@snapshot", encodedSnapshot);
                AddParameter(command, "@updatedAt", DateTime.Now);
                AddParameter(command, "@id", normalizedId);
            },
            cancellationToken).ConfigureAwait(false);
        if (updatedRows <= 0)
        {
            throw new InvalidOperationException("英雄物品快照写入失败。");
        }

        var after = await ReadHeroAsync(connection, normalizedId, cancellationToken).ConfigureAwait(false);
        const string operation = "新增英雄快照物品";
        var message = operation + "已完成：" + after.HeroName + " / " + FormatItemName(afterItem);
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

        return new AdminHeroOperationResultDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            HeroId = after.Id,
            HeroName = after.HeroName,
            Operation = operation,
            Result = "Success",
            Message = message,
            BackupFileCount = backup is null ? 0 : 1
        };
    }

    public async ValueTask<AdminHeroOperationResultDto> UpdateItemAsync(
        string actor,
        string? clientIp,
        long heroId,
        AdminHeroItemUpdateRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var normalizedId = NormalizeHeroId(heroId);
        var areaKey = NormalizeItemAreaKey(request.AreaKey);
        var slot = NormalizeItemSlot(request.Slot);
        var expectedMakeIndex = NormalizeItemMakeIndex(request.MakeIndex);
        var expectedStdIndex = NormalizeItemStdIndex(request.StdIndex);
        var dura = NormalizeItemDura(request.Dura, "物品当前持久");
        var duraMax = NormalizeItemDura(request.DuraMax, "物品最大持久");
        var values = NormalizeItemValues(request.Values);
        var reason = NormalizeReason(request.Reason);

        var source = ResolveHeroDatabaseSource();
        await using var connection = await OpenExistingHeroDatabaseAsync(source, cancellationToken).ConfigureAwait(false);
        var before = await ReadHeroAsync(connection, normalizedId, cancellationToken).ConfigureAwait(false);
        if (!before.IsSealed)
        {
            throw new InvalidOperationException("英雄快照物品编辑前必须先封印。");
        }

        var snapshotText = await ReadHeroSnapshotTextAsync(connection, source, normalizedId, cancellationToken).ConfigureAwait(false);
        var snapshot = DecodeHeroSnapshotForWrite(snapshotText);
        var items = ResolveSnapshotItemArray(snapshot, areaKey);
        if (slot >= items.Length)
        {
            throw new InvalidOperationException("英雄快照中没有指定物品槽。");
        }

        var item = items[slot];
        if (IsEmptySnapshotItem(item))
        {
            throw new InvalidOperationException("指定物品槽没有物品记录。");
        }

        if (item.MakeIndex != expectedMakeIndex || item.wIndex != expectedStdIndex)
        {
            throw new InvalidOperationException("英雄物品快照已变化，请刷新后重试。");
        }

        var currentValues = NormalizeExistingItemValues(item.btValue);
        if (item.Dura == dura && item.DuraMax == duraMax && currentValues.SequenceEqual(values))
        {
            throw new InvalidOperationException("没有需要保存的物品快照变更。");
        }

        var itemNames = await ReadItemNameLookupAsync(connection, source, cancellationToken).ConfigureAwait(false);
        var beforeItem = BuildSnapshotItem(areaKey, FormatItemArea(areaKey), slot, item, itemNames);
        var backup = await BackupHeroRowsAsync(connection, source, before, cancellationToken).ConfigureAwait(false);
        item.Dura = (ushort)dura;
        item.DuraMax = (ushort)duraMax;
        item.btValue = values;
        snapshot.UpdatedUtcTicks = DateTime.UtcNow.Ticks;
        var afterItem = BuildSnapshotItem(areaKey, FormatItemArea(areaKey), slot, item, itemNames);
        var encodedSnapshot = EncodeHeroSnapshot(snapshot);
        var updatedRows = await ExecuteHeroUpdateAsync(
            connection,
            "UPDATE " + QuoteIdentifier(source, HeroTableName)
                + " SET " + QuoteIdentifier(source, "FLD_SNAPSHOT") + "=@snapshot, "
                + QuoteIdentifier(source, "FLD_UPDATED_AT") + "=@updatedAt WHERE "
                + QuoteIdentifier(source, "Id") + "=@id;",
            command =>
            {
                AddParameter(command, "@snapshot", encodedSnapshot);
                AddParameter(command, "@updatedAt", DateTime.Now);
                AddParameter(command, "@id", normalizedId);
            },
            cancellationToken).ConfigureAwait(false);
        if (updatedRows <= 0)
        {
            throw new InvalidOperationException("英雄物品快照写入失败。");
        }

        var after = await ReadHeroAsync(connection, normalizedId, cancellationToken).ConfigureAwait(false);
        const string operation = "调整英雄快照物品";
        var message = operation + "已完成：" + after.HeroName + " / " + FormatItemName(afterItem);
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

        return new AdminHeroOperationResultDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            HeroId = after.Id,
            HeroName = after.HeroName,
            Operation = operation,
            Result = "Success",
            Message = message,
            BackupFileCount = backup is null ? 0 : 1
        };
    }

    public async ValueTask<AdminHeroOperationResultDto> MoveItemAsync(
        string actor,
        string? clientIp,
        long heroId,
        AdminHeroItemMoveRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var normalizedId = NormalizeHeroId(heroId);
        var sourceAreaKey = NormalizeItemAreaKey(request.SourceAreaKey);
        var sourceSlot = NormalizeItemSlot(request.SourceSlot);
        var expectedMakeIndex = NormalizeItemMakeIndex(request.MakeIndex);
        var expectedStdIndex = NormalizeItemStdIndex(request.StdIndex);
        var targetAreaKey = NormalizeItemAreaKey(request.TargetAreaKey);
        var targetSlot = NormalizeItemSlot(request.TargetSlot);
        var reason = NormalizeReason(request.Reason);
        if (string.Equals(sourceAreaKey, targetAreaKey, StringComparison.Ordinal) && sourceSlot == targetSlot)
        {
            throw new ArgumentException("物品源槽和目标槽不能相同。");
        }

        var source = ResolveHeroDatabaseSource();
        await using var connection = await OpenExistingHeroDatabaseAsync(source, cancellationToken).ConfigureAwait(false);
        var before = await ReadHeroAsync(connection, normalizedId, cancellationToken).ConfigureAwait(false);
        if (!before.IsSealed)
        {
            throw new InvalidOperationException("英雄快照物品移动前必须先封印。");
        }

        var snapshotText = await ReadHeroSnapshotTextAsync(connection, source, normalizedId, cancellationToken).ConfigureAwait(false);
        var snapshot = DecodeHeroSnapshotForWrite(snapshotText);
        var sourceItems = ResolveSnapshotItemArray(snapshot, sourceAreaKey);
        var targetItems = ResolveSnapshotItemArray(snapshot, targetAreaKey);
        if (sourceSlot >= sourceItems.Length)
        {
            throw new InvalidOperationException("英雄快照中没有指定源物品槽。");
        }

        if (targetSlot >= targetItems.Length)
        {
            throw new InvalidOperationException("英雄快照中没有指定目标物品槽。");
        }

        var sourceItem = sourceItems[sourceSlot];
        if (IsEmptySnapshotItem(sourceItem))
        {
            throw new InvalidOperationException("指定源物品槽没有物品记录。");
        }

        if (sourceItem.MakeIndex != expectedMakeIndex || sourceItem.wIndex != expectedStdIndex)
        {
            throw new InvalidOperationException("英雄物品快照已变化，请刷新后重试。");
        }

        if (!IsEmptySnapshotItem(targetItems[targetSlot]))
        {
            throw new InvalidOperationException("目标物品槽已有物品，请选择空槽。");
        }

        var itemNames = await ReadItemNameLookupAsync(connection, source, cancellationToken).ConfigureAwait(false);
        var beforeItem = BuildSnapshotItem(sourceAreaKey, FormatItemArea(sourceAreaKey), sourceSlot, sourceItem, itemNames);
        var backup = await BackupHeroRowsAsync(connection, source, before, cancellationToken).ConfigureAwait(false);
        targetItems[targetSlot] = CloneSnapshotItem(sourceItem);
        sourceItems[sourceSlot] = new TUserItem();
        snapshot.UpdatedUtcTicks = DateTime.UtcNow.Ticks;
        var afterItem = BuildSnapshotItem(targetAreaKey, FormatItemArea(targetAreaKey), targetSlot, targetItems[targetSlot], itemNames);
        var encodedSnapshot = EncodeHeroSnapshot(snapshot);
        var updatedRows = await ExecuteHeroUpdateAsync(
            connection,
            "UPDATE " + QuoteIdentifier(source, HeroTableName)
                + " SET " + QuoteIdentifier(source, "FLD_SNAPSHOT") + "=@snapshot, "
                + QuoteIdentifier(source, "FLD_UPDATED_AT") + "=@updatedAt WHERE "
                + QuoteIdentifier(source, "Id") + "=@id;",
            command =>
            {
                AddParameter(command, "@snapshot", encodedSnapshot);
                AddParameter(command, "@updatedAt", DateTime.Now);
                AddParameter(command, "@id", normalizedId);
            },
            cancellationToken).ConfigureAwait(false);
        if (updatedRows <= 0)
        {
            throw new InvalidOperationException("英雄物品快照写入失败。");
        }

        var after = await ReadHeroAsync(connection, normalizedId, cancellationToken).ConfigureAwait(false);
        const string operation = "移动英雄快照物品";
        var message = operation + "已完成：" + after.HeroName + " / " + FormatItemName(beforeItem) + " -> " + FormatItemName(afterItem);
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

        return new AdminHeroOperationResultDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            HeroId = after.Id,
            HeroName = after.HeroName,
            Operation = operation,
            Result = "Success",
            Message = message,
            BackupFileCount = backup is null ? 0 : 1
        };
    }

    private HeroDatabaseSource ResolveHeroDatabaseSource()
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
                return new HeroDatabaseSource(
                    HeroDatabaseProvider.MySql,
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
            return new HeroDatabaseSource(
                HeroDatabaseProvider.Sqlite,
                resolved,
                "SQLite 角色库",
                "角色数据库服务",
                sqlitePath);
        }

        var fallbackBase = Path.Combine(options.BuildRoot, "DBServer");
        var fallback = ResolveSqliteConnectionString(DefaultSqliteConnectionString, fallbackBase, out var fallbackPath);
        return new HeroDatabaseSource(
            HeroDatabaseProvider.Sqlite,
            fallback,
            "SQLite 角色库",
            "默认角色库",
            fallbackPath);
    }

    private static DbConnection CreateConnection(HeroDatabaseSource source)
    {
        return source.Provider == HeroDatabaseProvider.Sqlite
            ? new SqliteConnection(source.ConnectionString)
            : new MySqlConnection(source.ConnectionString);
    }

    private static async ValueTask<DbConnection> OpenExistingHeroDatabaseAsync(
        HeroDatabaseSource source,
        CancellationToken cancellationToken)
    {
        if (source.Provider == HeroDatabaseProvider.Sqlite
            && !string.IsNullOrWhiteSpace(source.SqliteFilePath)
            && !File.Exists(source.SqliteFilePath))
        {
            throw new FileNotFoundException("SQLite 角色库文件不存在。", source.SqliteFilePath);
        }

        var connection = CreateConnection(source);
        try
        {
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            if (!await TableExistsAsync(connection, source, HeroTableName, cancellationToken).ConfigureAwait(false))
            {
                throw new InvalidOperationException("英雄表尚未初始化，无法执行英雄管理。");
            }

            if (!await TableExistsAsync(connection, source, CharacterTableName, cancellationToken).ConfigureAwait(false))
            {
                throw new InvalidOperationException("主人角色表尚未初始化，无法执行英雄管理。");
            }

            return connection;
        }
        catch
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    private static async ValueTask<HeroStats> ReadHeroStatsAsync(
        DbConnection connection,
        string keyword,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        var where = BuildHeroKeywordWhere(command, keyword);
        command.CommandText = "SELECT COUNT(*) AS TotalCount, "
            + "SUM(CASE WHEN IFNULL(h.FLD_SEALED,0)=0 THEN 1 ELSE 0 END) AS ActiveCount, "
            + "SUM(CASE WHEN IFNULL(h.FLD_SEALED,0)<>0 THEN 1 ELSE 0 END) AS SealedCount, "
            + "COUNT(DISTINCT h.FLD_PLAYERID) AS OwnerCount "
            + BuildHeroFromJoin()
            + where
            + ";";
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            return new HeroStats(0, 0, 0, 0);
        }

        return new HeroStats(
            ReadInt32(reader, "TotalCount"),
            ReadInt32(reader, "ActiveCount"),
            ReadInt32(reader, "SealedCount"),
            ReadInt32(reader, "OwnerCount"));
    }

    private static async ValueTask<List<AdminHeroListItemDto>> ReadHeroItemsAsync(
        DbConnection connection,
        string keyword,
        string status,
        int take,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        var where = BuildHeroKeywordWhere(command, keyword);
        var statusSql = status switch
        {
            "Active" => " AND IFNULL(h.FLD_SEALED,0)=0",
            "Sealed" => " AND IFNULL(h.FLD_SEALED,0)<>0",
            _ => string.Empty
        };
        if (where.Length == 0)
        {
            where = "WHERE 1=1";
        }

        AddParameter(command, "@take", take);
        command.CommandText = BuildHeroListSelect()
            + where
            + statusSql
            + " ORDER BY IFNULL(h.FLD_SEALED,0), h.FLD_UPDATED_AT DESC, h.Id DESC LIMIT @take;";
        var items = new List<AdminHeroListItemDto>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            items.Add(ReadHeroListItem(reader));
        }

        return items;
    }

    private static async ValueTask<AdminHeroListItemDto> ReadHeroAsync(
        DbConnection connection,
        long heroId,
        CancellationToken cancellationToken)
    {
        var hero = await TryReadHeroAsync(connection, heroId, cancellationToken).ConfigureAwait(false);
        if (hero is null)
        {
            throw new InvalidOperationException("未找到指定英雄。");
        }

        return hero;
    }

    private static async ValueTask<AdminHeroListItemDto?> TryReadHeroAsync(
        DbConnection connection,
        long heroId,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = BuildHeroListSelect() + "WHERE h.Id=@id LIMIT 1;";
        AddParameter(command, "@id", heroId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            return null;
        }

        return ReadHeroListItem(reader);
    }

    private static async ValueTask<string> ReadHeroSnapshotTextAsync(
        DbConnection connection,
        HeroDatabaseSource source,
        long heroId,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT " + QuoteIdentifier(source, "FLD_SNAPSHOT") + " FROM "
            + QuoteIdentifier(source, HeroTableName)
            + " WHERE " + QuoteIdentifier(source, "Id") + "=@id LIMIT 1;";
        AddParameter(command, "@id", heroId);
        var value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        return value is null || value is DBNull ? string.Empty : Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
    }

    private static async ValueTask<Dictionary<int, string>> ReadItemNameLookupAsync(
        DbConnection connection,
        HeroDatabaseSource source,
        CancellationToken cancellationToken)
    {
        var result = new Dictionary<int, string>();
        if (!await TableExistsAsync(connection, source, StdItemsTableName, cancellationToken).ConfigureAwait(false)
            || !await ColumnExistsAsync(connection, source, StdItemsTableName, "Idx", cancellationToken).ConfigureAwait(false)
            || !await ColumnExistsAsync(connection, source, StdItemsTableName, "Name", cancellationToken).ConfigureAwait(false))
        {
            return result;
        }

        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT " + QuoteIdentifier(source, "Idx") + ", " + QuoteIdentifier(source, "Name")
            + " FROM " + QuoteIdentifier(source, StdItemsTableName)
            + " WHERE " + QuoteIdentifier(source, "Idx") + " IS NOT NULL;";
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var id = ReadInt32(reader, "Idx");
            var name = ReadString(reader, "Name").Trim();
            if (id > 0 && name.Length > 0)
            {
                result[id] = name;
            }
        }

        return result;
    }

    private static async ValueTask<List<AdminHeroItemCatalogItemDto>> ReadItemCatalogAsync(
        DbConnection connection,
        HeroDatabaseSource source,
        CancellationToken cancellationToken)
    {
        var result = new List<AdminHeroItemCatalogItemDto>();
        if (!await HasStdItemCatalogAsync(connection, source, cancellationToken).ConfigureAwait(false))
        {
            return result;
        }

        var hasDuraMax = await ColumnExistsAsync(connection, source, StdItemsTableName, "DuraMax", cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT " + QuoteIdentifier(source, "Idx") + ", " + QuoteIdentifier(source, "Name")
            + ", " + (hasDuraMax ? QuoteIdentifier(source, "DuraMax") : "0") + " AS " + QuoteIdentifier(source, "DuraMax")
            + " FROM " + QuoteIdentifier(source, StdItemsTableName)
            + " WHERE " + QuoteIdentifier(source, "Idx") + " IS NOT NULL"
            + " ORDER BY " + QuoteIdentifier(source, "Idx") + ";";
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

    private static async ValueTask<AdminHeroItemCatalogItemDto?> ReadItemCatalogItemAsync(
        DbConnection connection,
        HeroDatabaseSource source,
        int stdIndex,
        CancellationToken cancellationToken)
    {
        if (!await HasStdItemCatalogAsync(connection, source, cancellationToken).ConfigureAwait(false))
        {
            return null;
        }

        var hasDuraMax = await ColumnExistsAsync(connection, source, StdItemsTableName, "DuraMax", cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT " + QuoteIdentifier(source, "Idx") + ", " + QuoteIdentifier(source, "Name")
            + ", " + (hasDuraMax ? QuoteIdentifier(source, "DuraMax") : "0") + " AS " + QuoteIdentifier(source, "DuraMax")
            + " FROM " + QuoteIdentifier(source, StdItemsTableName)
            + " WHERE " + QuoteIdentifier(source, "Idx") + "=@stdIndex LIMIT 1;";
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
        HeroDatabaseSource source,
        CancellationToken cancellationToken)
    {
        return await TableExistsAsync(connection, source, StdItemsTableName, cancellationToken).ConfigureAwait(false)
            && await ColumnExistsAsync(connection, source, StdItemsTableName, "Idx", cancellationToken).ConfigureAwait(false)
            && await ColumnExistsAsync(connection, source, StdItemsTableName, "Name", cancellationToken).ConfigureAwait(false);
    }

    private static AdminHeroItemCatalogItemDto ReadItemCatalogItem(DbDataReader reader)
    {
        return new AdminHeroItemCatalogItemDto
        {
            StdIndex = ReadInt32(reader, "Idx"),
            ItemName = ReadString(reader, "Name").Trim(),
            DuraMax = NormalizeItemCatalogDuraMax(ReadInt32(reader, "DuraMax"))
        };
    }

    private static async ValueTask<Dictionary<int, string>> ReadMagicNameLookupAsync(
        DbConnection connection,
        HeroDatabaseSource source,
        CancellationToken cancellationToken)
    {
        var result = new Dictionary<int, string>();
        var tableName = await TableExistsAsync(connection, source, MagicTableName, cancellationToken).ConfigureAwait(false)
            ? MagicTableName
            : await TableExistsAsync(connection, source, AlternativeMagicTableName, cancellationToken).ConfigureAwait(false)
                ? AlternativeMagicTableName
                : string.Empty;
        if (tableName.Length == 0
            || !await ColumnExistsAsync(connection, source, tableName, "MagID", cancellationToken).ConfigureAwait(false)
            || !await ColumnExistsAsync(connection, source, tableName, "MagName", cancellationToken).ConfigureAwait(false))
        {
            return result;
        }

        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT " + QuoteIdentifier(source, "MagID") + ", " + QuoteIdentifier(source, "MagName")
            + " FROM " + QuoteIdentifier(source, tableName)
            + " WHERE " + QuoteIdentifier(source, "MagID") + " IS NOT NULL;";
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var id = ReadInt32(reader, "MagID");
            var name = ReadString(reader, "MagName").Trim();
            if (id > 0 && name.Length > 0)
            {
                result[id] = name;
            }
        }

        return result;
    }

    private static IReadOnlyList<AdminHeroMagicCatalogItemDto> BuildMagicCatalog(IReadOnlyDictionary<int, string> magicNames)
    {
        if (magicNames.Count == 0)
        {
            return Array.Empty<AdminHeroMagicCatalogItemDto>();
        }

        return magicNames
            .OrderBy(item => item.Value, StringComparer.Ordinal)
            .ThenBy(item => item.Key)
            .Select(static item => new AdminHeroMagicCatalogItemDto
            {
                MagicId = item.Key,
                MagicName = item.Value
            })
            .ToArray();
    }

    private static AdminHeroSnapshotDetailDto? BuildSnapshotDetail(
        string snapshotText,
        IReadOnlyDictionary<int, string> itemNames,
        IReadOnlyDictionary<int, string> magicNames)
    {
        if (string.IsNullOrWhiteSpace(snapshotText))
        {
            return null;
        }

        TLimitedHeroData? snapshot;
        try
        {
            snapshot = ProtoBufDecoder.DeSerialize<TLimitedHeroData>(Convert.FromBase64String(snapshotText.Trim()));
        }
        catch (FormatException ex)
        {
            return new AdminHeroSnapshotDetailDto
            {
                Parsed = false,
                ParseStatus = "快照不是合法的 Base64 文本：" + ex.Message
            };
        }

        if (snapshot is null)
        {
            return new AdminHeroSnapshotDetailDto
            {
                Parsed = false,
                ParseStatus = "快照无法按当前 TLimitedHeroData 协议解析。"
            };
        }

        var equippedItems = BuildSnapshotItems(EquippedItemAreaKey, "装备", snapshot.HumItems, itemNames);
        var backpackItems = BuildSnapshotItems(BackpackItemAreaKey, "背包", snapshot.BagItems, itemNames);
        var storageItems = BuildSnapshotItems(StorageItemAreaKey, "英雄仓库", snapshot.StorageItems, itemNames);
        var magics = BuildSnapshotMagics(snapshot.Magic, magicNames);
        var runtime = snapshot.RuntimeState;
        return new AdminHeroSnapshotDetailDto
        {
            Parsed = true,
            ParseStatus = "已按当前英雄快照协议解析。",
            Slot = snapshot.Slot,
            HeroName = snapshot.sHeroName ?? string.Empty,
            IsSealed = snapshot.boSealed,
            MapName = snapshot.sMapName ?? string.Empty,
            X = snapshot.wCurrX,
            Y = snapshot.wCurrY,
            Direction = snapshot.btDir,
            Sex = snapshot.btSex,
            Job = snapshot.btJob,
            JobName = FormatJob(snapshot.btJob),
            UpdatedAtUtc = BuildUpdatedAt(snapshot.UpdatedUtcTicks),
            Ability = BuildSnapshotAbility(snapshot.Abil),
            WorkAbility = BuildSnapshotAbility(snapshot.WAbil),
            EquippedItemCount = equippedItems.Count,
            BackpackItemCount = backpackItems.Count,
            StorageItemCount = storageItems.Count,
            MagicCount = magics.Count,
            LegacyBagSize = snapshot.nLegacyHeroBagSize,
            LegacyBagCapacity = snapshot.nLegacyHeroBagCapacity,
            LegacyUseItemSlotCount = snapshot.nLegacyHeroUseItemSlotCount,
            LegacyMagicCapacity = snapshot.nLegacyHeroMagicCapacity,
            LegacyMakeIndexOffset = snapshot.nLegacyHeroMakeIndexOffset,
            LegacySaveMakeIndexOffset = snapshot.nLegacyHeroSaveMakeIndexOffset,
            RuntimeOnlineAtSave = runtime?.boOnlineAtSave ?? false,
            RuntimeGuardPointActive = runtime?.boGuardPointActive ?? false,
            RuntimeGuardX = runtime?.wGuardX ?? 0,
            RuntimeGuardY = runtime?.wGuardY ?? 0,
            RuntimeAiMoveCount = runtime?.nAiMoveCount ?? 0,
            RuntimeAiAttackCount = runtime?.nAiAttackCount ?? 0,
            RuntimeAiSpellCount = runtime?.nAiSpellCount ?? 0,
            RuntimeAiRecallCount = runtime?.nAiRecallCount ?? 0,
            RuntimeAiSupplyCount = runtime?.nAiSupplyCount ?? 0,
            RuntimeAiPickupCount = runtime?.nAiPickupCount ?? 0,
            RuntimeAiPathMoveCount = runtime?.nAiPathMoveCount ?? 0,
            RuntimeJointAttackQueued = runtime?.boJointAttackQueued ?? false,
            RuntimeJointAttackExecuted = runtime?.boJointAttackExecuted ?? false,
            RuntimeJointAttackMagicId = runtime?.nJointAttackMagicId ?? 0,
            RuntimeJointAttackTargetId = runtime?.nJointAttackTargetId ?? 0,
            RuntimeJointAttackDamage = runtime?.nJointAttackDamage ?? 0,
            RuntimeJointAttackLastFailReason = runtime?.sJointAttackLastFailReason ?? string.Empty,
            EquippedItems = equippedItems,
            BackpackItems = backpackItems,
            StorageItems = storageItems,
            Magics = magics
        };
    }

    private static AdminHeroSnapshotAbilityDto? BuildSnapshotAbility(TAbility? ability)
    {
        return ability is null
            ? null
            : new AdminHeroSnapshotAbilityDto
            {
                Level = ability.Level,
                Ac = ability.AC,
                Mac = ability.MAC,
                Dc = ability.DC,
                Mc = ability.MC,
                Sc = ability.SC,
                Hp = ability.HP,
                Mp = ability.MP,
                MaxHp = ability.MaxHP,
                MaxMp = ability.MaxMP,
                Exp = ability.Exp,
                MaxExp = ability.MaxExp,
                Weight = ability.Weight,
                MaxWeight = ability.MaxWeight,
                WearWeight = ability.WearWeight,
                MaxWearWeight = ability.MaxWearWeight,
                HandWeight = ability.HandWeight,
                MaxHandWeight = ability.MaxHandWeight
            };
    }

    private static IReadOnlyList<AdminHeroSnapshotItemDto> BuildSnapshotItems(
        string areaKey,
        string area,
        IReadOnlyList<TUserItem>? items,
        IReadOnlyDictionary<int, string> itemNames)
    {
        if (items is null || items.Count == 0)
        {
            return Array.Empty<AdminHeroSnapshotItemDto>();
        }

        var result = new List<AdminHeroSnapshotItemDto>();
        for (var index = 0; index < items.Count; index++)
        {
            var item = items[index];
            if (item is null || item.MakeIndex <= 0 && item.wIndex <= 0)
            {
                continue;
            }

            result.Add(BuildSnapshotItem(areaKey, area, index, item, itemNames));
        }

        return result;
    }

    private static AdminHeroSnapshotItemDto BuildSnapshotItem(
        string areaKey,
        string area,
        int slot,
        TUserItem item,
        IReadOnlyDictionary<int, string> itemNames)
    {
        var stdIndex = item.wIndex;
        return new AdminHeroSnapshotItemDto
        {
            AreaKey = areaKey,
            Area = area,
            Slot = slot,
            MakeIndex = item.MakeIndex,
            StdIndex = stdIndex,
            ItemName = itemNames.TryGetValue(stdIndex, out var itemName) ? itemName : string.Empty,
            Dura = item.Dura,
            DuraMax = item.DuraMax,
            Values = (item.btValue ?? Array.Empty<byte>()).Select(static value => (int)value).ToArray()
        };
    }

    private static AdminHeroSnapshotItemDto BuildEmptySnapshotItem(string areaKey, int slot)
    {
        return new AdminHeroSnapshotItemDto
        {
            AreaKey = areaKey,
            Area = FormatItemArea(areaKey),
            Slot = slot
        };
    }

    private static TLimitedHeroData DecodeHeroSnapshotForWrite(string snapshotText)
    {
        if (string.IsNullOrWhiteSpace(snapshotText))
        {
            throw new InvalidOperationException("英雄快照为空，不能编辑快照。");
        }

        TLimitedHeroData? snapshot;
        try
        {
            snapshot = ProtoBufDecoder.DeSerialize<TLimitedHeroData>(Convert.FromBase64String(snapshotText.Trim()));
        }
        catch (FormatException ex)
        {
            throw new InvalidOperationException("英雄快照不是合法的 Base64 文本，不能编辑快照。", ex);
        }

        return snapshot ?? throw new InvalidOperationException("英雄快照无法按当前协议解析，不能编辑快照。");
    }

    private static string EncodeHeroSnapshot(TLimitedHeroData snapshot)
    {
        var bytes = ProtoBufDecoder.Serialize(snapshot);
        if (bytes is null || bytes.Length == 0)
        {
            throw new InvalidOperationException("英雄快照序列化失败。");
        }

        return Convert.ToBase64String(bytes);
    }

    private static IReadOnlyList<AdminHeroSnapshotMagicDto> BuildSnapshotMagics(
        IReadOnlyList<TMagicRcd>? magics,
        IReadOnlyDictionary<int, string> magicNames)
    {
        if (magics is null || magics.Count == 0)
        {
            return Array.Empty<AdminHeroSnapshotMagicDto>();
        }

        var result = new List<AdminHeroSnapshotMagicDto>();
        for (var index = 0; index < magics.Count; index++)
        {
            var magic = magics[index];
            if (magic is null || magic.wMagIdx <= 0)
            {
                continue;
            }

            result.Add(BuildSnapshotMagic(index, magic, magicNames));
        }

        return result;
    }

    private static AdminHeroSnapshotMagicDto BuildSnapshotMagic(
        int slot,
        TMagicRcd magic,
        IReadOnlyDictionary<int, string> magicNames)
    {
        var magicId = magic.wMagIdx;
        return new AdminHeroSnapshotMagicDto
        {
            Slot = slot,
            MagicId = magicId,
            MagicName = magicNames.TryGetValue(magicId, out var magicName) ? magicName : string.Empty,
            Level = magic.btLevel,
            Key = magic.btKey,
            TrainPoint = magic.nTranPoint
        };
    }

    private static AdminHeroSnapshotMagicDto BuildEmptySnapshotMagic(int slot)
    {
        return new AdminHeroSnapshotMagicDto
        {
            Slot = slot
        };
    }

    private static DateTimeOffset? BuildUpdatedAt(long ticks)
    {
        if (ticks <= 0)
        {
            return null;
        }

        try
        {
            return new DateTimeOffset(new DateTime(ticks, DateTimeKind.Utc));
        }
        catch (ArgumentOutOfRangeException)
        {
            return null;
        }
    }

    private async ValueTask<AdminBackupRecordDto?> BackupHeroRowsAsync(
        DbConnection connection,
        HeroDatabaseSource source,
        AdminHeroListItemDto hero,
        CancellationToken cancellationToken)
    {
        var timestamp = DateTimeOffset.UtcNow.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
        var backupFileName = "hero-" + hero.Id.ToString(CultureInfo.InvariantCulture) + "-" + MakeSafeFileName(hero.HeroName) + ".sql";
        var backupDirectory = Path.Combine(options.BackupRoot, timestamp + "-hero-status-presave");
        var backupPath = Path.Combine(backupDirectory, backupFileName);
        for (var attempt = 1; File.Exists(backupPath); attempt++)
        {
            backupDirectory = Path.Combine(
                options.BackupRoot,
                timestamp + "-" + attempt.ToString("00", CultureInfo.InvariantCulture) + "-hero-status-presave");
            backupPath = Path.Combine(backupDirectory, backupFileName);
        }

        Directory.CreateDirectory(backupDirectory);
        var rowCount = 0;
        await using (var stream = File.Create(backupPath))
        await using (var writer = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)))
        {
            await writer.WriteLineAsync("-- LyoMir2 AdminWeb hero recovery package").ConfigureAwait(false);
            await writer.WriteLineAsync("-- Provider: " + source.DisplayProvider).ConfigureAwait(false);
            await writer.WriteLineAsync("-- HeroId: " + hero.Id.ToString(CultureInfo.InvariantCulture)).ConfigureAwait(false);
            await writer.WriteLineAsync("-- HeroName: " + hero.HeroName).ConfigureAwait(false);
            await writer.WriteLineAsync("-- CreatedUtc: " + DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture)).ConfigureAwait(false);
            await writer.WriteLineAsync().ConfigureAwait(false);
            await writer.WriteLineAsync("DELETE FROM "
                + QuoteIdentifier(source, HeroTableName)
                + " WHERE "
                + QuoteIdentifier(source, "Id")
                + "="
                + FormatSqlLiteral(source, hero.Id)
                + ";").ConfigureAwait(false);
            rowCount = await WriteHeroRowsAsync(connection, source, writer, hero.Id, cancellationToken).ConfigureAwait(false);
        }

        if (rowCount == 0)
        {
            TryDeleteFile(backupPath);
            return null;
        }

        var info = new FileInfo(backupPath);
        return new AdminBackupRecordDto
        {
            CreatedAtUtc = DateTimeOffset.UtcNow,
            SourcePath = source.SourceName + ":英雄:" + hero.HeroName,
            BackupPath = backupPath,
            Sha256 = await ComputeSha256Async(backupPath, cancellationToken).ConfigureAwait(false),
            SizeBytes = info.Length
        };
    }

    private async ValueTask<List<AdminHeroRecoveryPackageDto>> ReadHeroRecoveryPackagesAsync(
        long heroId,
        int take,
        CancellationToken cancellationToken)
    {
        var backupRoot = Path.GetFullPath(options.BackupRoot);
        if (!Directory.Exists(backupRoot))
        {
            return new List<AdminHeroRecoveryPackageDto>();
        }

        var prefix = "hero-" + heroId.ToString(CultureInfo.InvariantCulture) + "-";
        var paths = Directory.EnumerateFiles(backupRoot, prefix + "*.sql", SearchOption.AllDirectories)
            .Where(path => IsHeroRecoveryPackagePath(heroId, path))
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .Take(take)
            .ToArray();
        var result = new List<AdminHeroRecoveryPackageDto>(paths.Length);
        foreach (var path in paths)
        {
            cancellationToken.ThrowIfCancellationRequested();
            result.Add(await BuildHeroRecoveryPackageAsync(heroId, path, cancellationToken).ConfigureAwait(false));
        }

        return result;
    }

    private async ValueTask<AdminHeroRecoveryPackageDto> BuildHeroRecoveryPackageAsync(
        long heroId,
        string path,
        CancellationToken cancellationToken)
    {
        var fullPath = ResolveHeroRecoveryPackagePath(heroId, path);
        var lines = await File.ReadAllLinesAsync(fullPath, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
        var metadata = ReadHeroRecoveryMetadata(lines, heroId);
        var info = new FileInfo(fullPath);
        var statements = ExtractSqlStatements(lines);
        return new AdminHeroRecoveryPackageDto
        {
            BackupPath = fullPath,
            FileName = info.Name,
            HeroId = metadata.HeroId,
            HeroName = metadata.HeroName,
            CreatedAtUtc = metadata.CreatedAtUtc,
            SizeBytes = info.Length,
            Sha256 = await ComputeSha256Async(fullPath, cancellationToken).ConfigureAwait(false),
            StatementCount = statements.Count,
            Summary = BuildHeroRecoverySummary(metadata, statements.Count)
        };
    }

    private async ValueTask<AdminHeroRecoveryPreviewDto> BuildHeroRecoveryPreviewAsync(
        long heroId,
        string path,
        CancellationToken cancellationToken)
    {
        var fullPath = ResolveHeroRecoveryPackagePath(heroId, path);
        var lines = await File.ReadAllLinesAsync(fullPath, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
        var metadata = ReadHeroRecoveryMetadata(lines, heroId);
        var info = new FileInfo(fullPath);
        var statements = ExtractSqlStatements(lines);
        var blockReason = BuildHeroRecoveryBlockReason(heroId, metadata, statements);
        var canRestore = blockReason is null;
        return new AdminHeroRecoveryPreviewDto
        {
            BackupPath = fullPath,
            HeroId = metadata.HeroId,
            HeroName = metadata.HeroName,
            CreatedAtUtc = metadata.CreatedAtUtc,
            SizeBytes = info.Length,
            Sha256 = await ComputeSha256Async(fullPath, cancellationToken).ConfigureAwait(false),
            StatementCount = statements.Count,
            SqlStatements = statements,
            CanRestore = canRestore,
            BlockReason = blockReason ?? string.Empty,
            Summary = BuildHeroRecoverySummary(metadata, statements.Count)
        };
    }

    private string ResolveHeroRecoveryPackagePath(long heroId, string path)
    {
        var fullPath = AdminPathGuard.RequirePathUnderRoot(options.BackupRoot, path);
        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException("英雄恢复包不存在。", fullPath);
        }

        if (!IsHeroRecoveryPackagePath(heroId, fullPath))
        {
            throw new InvalidOperationException("该文件不是当前英雄的状态恢复包。");
        }

        return fullPath;
    }

    private static bool IsHeroRecoveryPackagePath(long heroId, string path)
    {
        var fileName = Path.GetFileName(path);
        var directoryName = Path.GetFileName(Path.GetDirectoryName(path) ?? string.Empty);
        return fileName.StartsWith("hero-" + heroId.ToString(CultureInfo.InvariantCulture) + "-", StringComparison.OrdinalIgnoreCase)
            && fileName.EndsWith(".sql", StringComparison.OrdinalIgnoreCase)
            && directoryName.EndsWith("-hero-status-presave", StringComparison.OrdinalIgnoreCase);
    }

    private static HeroRecoveryMetadata ReadHeroRecoveryMetadata(IReadOnlyList<string> lines, long fallbackHeroId)
    {
        var heroId = fallbackHeroId;
        var heroName = string.Empty;
        DateTimeOffset? createdAtUtc = null;
        foreach (var line in lines)
        {
            var trimmed = line.Trim();
            if (!trimmed.StartsWith("--", StringComparison.Ordinal))
            {
                continue;
            }

            var content = trimmed[2..].Trim();
            if (content.StartsWith("HeroId:", StringComparison.OrdinalIgnoreCase)
                && long.TryParse(content["HeroId:".Length..].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedHeroId))
            {
                heroId = parsedHeroId;
            }
            else if (content.StartsWith("HeroName:", StringComparison.OrdinalIgnoreCase))
            {
                heroName = content["HeroName:".Length..].Trim();
            }
            else if (content.StartsWith("CreatedUtc:", StringComparison.OrdinalIgnoreCase)
                && DateTimeOffset.TryParse(content["CreatedUtc:".Length..].Trim(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsedCreatedAt))
            {
                createdAtUtc = parsedCreatedAt.ToUniversalTime();
            }
        }

        return new HeroRecoveryMetadata(heroId, heroName, createdAtUtc);
    }

    private static IReadOnlyList<string> ExtractSqlStatements(IEnumerable<string> lines)
    {
        return lines
            .Select(static line => line.Trim())
            .Where(static line => line.Length > 0 && !line.StartsWith("--", StringComparison.Ordinal))
            .ToArray();
    }

    private static string BuildHeroRecoverySummary(HeroRecoveryMetadata metadata, int statementCount)
    {
        var heroName = string.IsNullOrWhiteSpace(metadata.HeroName) ? "英雄#" + metadata.HeroId.ToString(CultureInfo.InvariantCulture) : metadata.HeroName;
        return heroName + " / SQL " + statementCount.ToString(CultureInfo.InvariantCulture) + " 条";
    }

    private static string? BuildHeroRecoveryBlockReason(
        long heroId,
        HeroRecoveryMetadata metadata,
        IReadOnlyList<string> statements)
    {
        if (metadata.HeroId != heroId)
        {
            return "恢复包记录的英雄编号与当前英雄不一致。";
        }

        if (statements.Count != 2)
        {
            return "英雄状态恢复包必须只包含 1 条删除当前英雄行和 1 条写回英雄行的 SQL。";
        }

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
        }

        if (!MatchesHeroRecoveryDeleteStatement(statements[0], heroId))
        {
            return "恢复包第一条 SQL 必须只删除当前英雄行。";
        }

        if (!MatchesHeroRecoveryInsertStatement(statements[1]))
        {
            return "恢复包第二条 SQL 必须只写回 TBL_LIMITED_HERO 英雄行。";
        }

        return null;
    }

    private static bool MatchesHeroRecoveryDeleteStatement(string statement, long heroId)
    {
        var normalized = NormalizeSqlIdentifierQuotes(statement);
        var pattern = "^DELETE\\s+FROM\\s+TBL_LIMITED_HERO\\s+WHERE\\s+Id\\s*=\\s*"
            + Regex.Escape(heroId.ToString(CultureInfo.InvariantCulture))
            + "\\s*;\\s*$";
        return Regex.IsMatch(normalized, pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    private static bool MatchesHeroRecoveryInsertStatement(string statement)
    {
        var normalized = NormalizeSqlIdentifierQuotes(statement);
        return Regex.IsMatch(
            normalized,
            "^INSERT\\s+INTO\\s+TBL_LIMITED_HERO\\s*\\(\\s*Id\\s*,.+\\)\\s+VALUES\\s*\\(.+\\)\\s*;\\s*$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Singleline);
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

        if (inString || semicolonIndex < 0)
        {
            return false;
        }

        return statement[(semicolonIndex + 1)..].All(char.IsWhiteSpace);
    }

    private static async ValueTask<int> WriteHeroRowsAsync(
        DbConnection connection,
        HeroDatabaseSource source,
        StreamWriter writer,
        long heroId,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM "
            + QuoteIdentifier(source, HeroTableName)
            + " WHERE "
            + QuoteIdentifier(source, "Id")
            + "=@heroId;";
        AddParameter(command, "@heroId", heroId);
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
                + QuoteIdentifier(source, HeroTableName)
                + " ("
                + string.Join(", ", columns.Select(column => QuoteIdentifier(source, column)))
                + ") VALUES ("
                + string.Join(", ", values)
                + ");").ConfigureAwait(false);
            rowCount++;
        }

        return rowCount;
    }

    private static async ValueTask<int> ExecuteHeroUpdateAsync(
        DbConnection connection,
        string sql,
        Action<DbCommand> configure,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        configure(command);
        return await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async ValueTask<int> ExecuteHeroRecoveryStatementsAsync(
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

    private async ValueTask WriteRecoveryAuditAsync(
        string actor,
        string? clientIp,
        string operation,
        string reason,
        AdminHeroListItemDto? before,
        AdminHeroListItemDto after,
        AdminHeroRecoveryPreviewDto preview,
        AdminBackupRecordDto? preRestoreBackup,
        int executedStatements,
        CancellationToken cancellationToken)
    {
        var beforeSnapshot = JsonSerializer.Serialize(new
        {
            Exists = before is not null,
            Hero = before is null
                ? null
                : new
                {
                    before.Id,
                    before.HeroName,
                    before.IsSealed,
                    before.MapName,
                    before.X,
                    before.Y,
                    before.OwnerLoginId,
                    before.OwnerCharacterName,
                    before.OwnerIsDeleted,
                    before.SnapshotAvailable,
                    before.SnapshotSha256
                },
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
            Hero = new
            {
                after.Id,
                after.HeroName,
                after.IsSealed,
                after.MapName,
                after.X,
                after.Y,
                after.OwnerLoginId,
                after.OwnerCharacterName,
                after.OwnerIsDeleted,
                after.SnapshotAvailable,
                after.SnapshotSha256
            },
            RecoveryPackage = new
            {
                preview.BackupPath,
                preview.Sha256,
                preview.StatementCount,
                ExecutedStatements = executedStatements
            },
            PreRestoreBackup = preRestoreBackup is null
                ? null
                : new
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
            Target = "英雄:" + after.HeroName + ":恢复包",
            Result = "Success",
            Detail = reason,
            BeforeSnapshot = beforeSnapshot,
            AfterSnapshot = afterSnapshot,
            Diff = "从恢复包执行 SQL " + executedStatements.ToString(CultureInfo.InvariantCulture)
                + " 条；恢复前备份=" + (preRestoreBackup?.BackupPath ?? "当前英雄行不存在，未生成")
        }, cancellationToken).ConfigureAwait(false);
    }

    private async ValueTask WriteOperationAuditAsync(
        string actor,
        string? clientIp,
        string operation,
        string reason,
        AdminHeroListItemDto before,
        AdminHeroListItemDto after,
        AdminBackupRecordDto? backup,
        CancellationToken cancellationToken)
    {
        var beforeSnapshot = JsonSerializer.Serialize(new
        {
            before.Id,
            before.HeroName,
            before.IsSealed,
            before.MapName,
            before.X,
            before.Y,
            before.OwnerLoginId,
            before.OwnerCharacterName,
            before.OwnerIsDeleted,
            before.OwnerMapName,
            before.OwnerX,
            before.OwnerY,
            before.SnapshotAvailable,
            before.SnapshotSha256
        }, JsonOptions);
        var afterSnapshot = JsonSerializer.Serialize(new
        {
            Hero = new
            {
                after.Id,
                after.HeroName,
                after.IsSealed,
                after.MapName,
                after.X,
                after.Y,
                after.OwnerLoginId,
                after.OwnerCharacterName,
                after.OwnerIsDeleted,
                after.OwnerMapName,
                after.OwnerX,
                after.OwnerY,
                after.SnapshotAvailable,
                after.SnapshotSha256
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
            Target = "英雄:" + after.HeroName,
            Result = "Success",
            Detail = reason,
            BeforeSnapshot = beforeSnapshot,
            AfterSnapshot = afterSnapshot
        }, cancellationToken).ConfigureAwait(false);
    }

    private async ValueTask WriteDeleteAuditAsync(
        string actor,
        string? clientIp,
        string operation,
        string reason,
        AdminHeroListItemDto before,
        AdminBackupRecordDto? backup,
        CancellationToken cancellationToken)
    {
        var beforeSnapshot = JsonSerializer.Serialize(new
        {
            before.Id,
            before.HeroName,
            before.IsSealed,
            before.MapName,
            before.X,
            before.Y,
            before.OwnerLoginId,
            before.OwnerCharacterName,
            before.OwnerIsDeleted,
            before.OwnerMapName,
            before.OwnerX,
            before.OwnerY,
            before.SnapshotAvailable,
            before.SnapshotSha256
        }, JsonOptions);
        var afterSnapshot = JsonSerializer.Serialize(new
        {
            Deleted = true,
            Hero = new
            {
                before.Id,
                before.HeroName,
                before.IsSealed,
                before.OwnerLoginId,
                before.OwnerCharacterName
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
            Target = "英雄:" + before.HeroName,
            Result = "Success",
            Detail = reason,
            BeforeSnapshot = beforeSnapshot,
            AfterSnapshot = afterSnapshot
        }, cancellationToken).ConfigureAwait(false);
    }

    private async ValueTask WriteSkillAuditAsync(
        string actor,
        string? clientIp,
        string operation,
        string reason,
        AdminHeroListItemDto before,
        AdminHeroListItemDto after,
        AdminHeroSnapshotMagicDto beforeSkill,
        AdminHeroSnapshotMagicDto afterSkill,
        AdminBackupRecordDto? backup,
        CancellationToken cancellationToken)
    {
        var beforeSnapshot = JsonSerializer.Serialize(new
        {
            before.Id,
            before.HeroName,
            before.IsSealed,
            before.SnapshotSha256,
            Skill = beforeSkill
        }, JsonOptions);
        var afterSnapshot = JsonSerializer.Serialize(new
        {
            Hero = new
            {
                after.Id,
                after.HeroName,
                after.IsSealed,
                after.SnapshotSha256
            },
            Skill = afterSkill,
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
            Target = "英雄:" + after.HeroName + ":技能:" + FormatSkillName(afterSkill.MagicId > 0 ? afterSkill : beforeSkill),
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
        AdminHeroListItemDto before,
        AdminHeroListItemDto after,
        AdminHeroSnapshotItemDto beforeItem,
        AdminHeroSnapshotItemDto afterItem,
        AdminBackupRecordDto? backup,
        CancellationToken cancellationToken)
    {
        var beforeSnapshot = JsonSerializer.Serialize(new
        {
            before.Id,
            before.HeroName,
            before.IsSealed,
            before.SnapshotSha256,
            Item = beforeItem
        }, JsonOptions);
        var afterSnapshot = JsonSerializer.Serialize(new
        {
            Hero = new
            {
                after.Id,
                after.HeroName,
                after.IsSealed,
                after.SnapshotSha256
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
            Target = "英雄:" + after.HeroName + ":物品:" + FormatItemName(beforeItem),
            Result = "Success",
            Detail = reason,
            BeforeSnapshot = beforeSnapshot,
            AfterSnapshot = afterSnapshot
        }, cancellationToken).ConfigureAwait(false);
    }

    private static string FormatSkillName(AdminHeroSnapshotMagicDto skill)
    {
        return string.IsNullOrWhiteSpace(skill.MagicName)
            ? "技能#" + skill.MagicId.ToString(CultureInfo.InvariantCulture)
            : skill.MagicName;
    }

    private static string FormatItemName(AdminHeroSnapshotItemDto item)
    {
        var itemName = string.IsNullOrWhiteSpace(item.ItemName)
            ? item.StdIndex <= 0 ? "空物品槽" : "物品#" + item.StdIndex.ToString(CultureInfo.InvariantCulture)
            : item.ItemName;
        return item.Area
            + " 槽位 " + item.Slot.ToString(CultureInfo.InvariantCulture)
            + " / " + itemName
            + " / " + item.StdIndex.ToString(CultureInfo.InvariantCulture)
            + "/" + item.MakeIndex.ToString(CultureInfo.InvariantCulture);
    }

    private static string FormatItemArea(string areaKey)
    {
        return areaKey switch
        {
            EquippedItemAreaKey => "装备",
            BackpackItemAreaKey => "背包",
            StorageItemAreaKey => "英雄仓库",
            _ => areaKey
        };
    }

    private static bool IsEmptySnapshotItem(TUserItem? item)
    {
        return item is null || item.MakeIndex <= 0 && item.wIndex <= 0;
    }

    private static TUserItem CloneSnapshotItem(TUserItem item)
    {
        return new TUserItem
        {
            MakeIndex = item.MakeIndex,
            wIndex = item.wIndex,
            Dura = item.Dura,
            DuraMax = item.DuraMax,
            btValue = NormalizeExistingItemValues(item.btValue)
        };
    }

    private static async ValueTask<int> AllocateHeroSnapshotItemMakeIndexAsync(
        DbConnection connection,
        HeroDatabaseSource source,
        CancellationToken cancellationToken)
    {
        var max = int.MaxValue / 2;
        max = Math.Max(max, await ReadMaxItemMakeIndexAsync(connection, source, "TBL_ITEM", "FLD_MAKEINDEX", cancellationToken).ConfigureAwait(false));
        max = Math.Max(max, await ReadMaxItemMakeIndexAsync(connection, source, "TBL_Storages", "FLD_MAKEINDEX", cancellationToken).ConfigureAwait(false));
        max = Math.Max(max, await ReadMaxHeroSnapshotMakeIndexAsync(connection, source, cancellationToken).ConfigureAwait(false));
        if (max >= int.MaxValue - 1)
        {
            throw new InvalidOperationException("物品 MakeIndex 已接近上限，不能自动分配新编号。");
        }

        return max + 1;
    }

    private static async ValueTask<int> ReadMaxItemMakeIndexAsync(
        DbConnection connection,
        HeroDatabaseSource source,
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
        command.CommandText = "SELECT COALESCE(MAX(" + QuoteIdentifier(source, columnName) + "),0) FROM " + QuoteIdentifier(source, tableName) + ";";
        var value = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        var max = value is null || value is DBNull ? 0L : Convert.ToInt64(value, CultureInfo.InvariantCulture);
        return max <= 0 ? 0 : (int)Math.Min(max, int.MaxValue);
    }

    private static async ValueTask<int> ReadMaxHeroSnapshotMakeIndexAsync(
        DbConnection connection,
        HeroDatabaseSource source,
        CancellationToken cancellationToken)
    {
        if (!await TableExistsAsync(connection, source, HeroTableName, cancellationToken).ConfigureAwait(false)
            || !await ColumnExistsAsync(connection, source, HeroTableName, "FLD_SNAPSHOT", cancellationToken).ConfigureAwait(false))
        {
            return 0;
        }

        var max = 0;
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT " + QuoteIdentifier(source, "FLD_SNAPSHOT")
            + " FROM " + QuoteIdentifier(source, HeroTableName)
            + " WHERE " + QuoteIdentifier(source, "FLD_SNAPSHOT") + " IS NOT NULL"
            + " AND " + QuoteIdentifier(source, "FLD_SNAPSHOT") + "<>'';";
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var snapshotText = ReadString(reader, "FLD_SNAPSHOT");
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

    private static int ReadMaxSnapshotItemMakeIndex(IReadOnlyList<TUserItem>? items)
    {
        if (items is null || items.Count == 0)
        {
            return 0;
        }

        var max = 0;
        for (var index = 0; index < items.Count; index++)
        {
            var item = items[index];
            if (item is not null && item.MakeIndex > max)
            {
                max = item.MakeIndex;
            }
        }

        return max;
    }

    private static TUserItem[] ResolveSnapshotItemArray(TLimitedHeroData snapshot, string areaKey)
    {
        return areaKey switch
        {
            EquippedItemAreaKey => snapshot.HumItems ??= CreateEmptySnapshotItems(TLimitedHeroData.LegacyHeroUseItemSlotCount),
            BackpackItemAreaKey => snapshot.BagItems ??= CreateEmptySnapshotItems(TLimitedHeroData.LegacyHeroBagCapacity),
            StorageItemAreaKey => snapshot.StorageItems ??= CreateEmptySnapshotItems(50),
            _ => throw new ArgumentException("物品区域不符合要求。")
        };
    }

    private static TUserItem[] CreateEmptySnapshotItems(int length)
    {
        var result = new TUserItem[length];
        for (var index = 0; index < result.Length; index++)
        {
            result[index] = new TUserItem();
        }

        return result;
    }

    private static string BuildHeroListSelect()
    {
        return "SELECT h.Id AS HeroId, h.FLD_PLAYERID AS PlayerId, h.FLD_SLOT AS HeroSlot, "
            + "IFNULL(h.FLD_HERONAME,'') AS HeroName, IFNULL(h.FLD_SEALED,0) AS HeroSealed, "
            + "IFNULL(h.FLD_JOB,0) AS HeroJob, IFNULL(h.FLD_LEVEL,0) AS HeroLevel, "
            + "IFNULL(h.FLD_MAPNAME,'') AS HeroMapName, IFNULL(h.FLD_CX,0) AS HeroX, IFNULL(h.FLD_CY,0) AS HeroY, "
            + "IFNULL(h.FLD_SNAPSHOT,'') AS HeroSnapshot, h.FLD_UPDATED_AT AS HeroUpdatedAt, "
            + "IFNULL(c.FLD_LoginID,'') AS OwnerLoginId, IFNULL(c.FLD_CharName,'') AS OwnerCharacterName, "
            + "IFNULL(c.FLD_Deleted,0) AS OwnerDeleted, IFNULL(c.FLD_Level,0) AS OwnerLevel, "
            + "IFNULL(c.FLD_MapName,'') AS OwnerMapName, IFNULL(c.FLD_CX,0) AS OwnerX, IFNULL(c.FLD_CY,0) AS OwnerY "
            + BuildHeroFromJoin();
    }

    private static string BuildHeroFromJoin()
    {
        return "FROM TBL_LIMITED_HERO h LEFT JOIN TBL_CHARACTER c ON c.Id=h.FLD_PLAYERID ";
    }

    private static string BuildHeroKeywordWhere(DbCommand command, string keyword)
    {
        if (string.IsNullOrWhiteSpace(keyword))
        {
            return string.Empty;
        }

        AddParameter(command, "@keyword", "%" + keyword.ToLowerInvariant() + "%");
        return "WHERE (LOWER(IFNULL(h.FLD_HERONAME,'')) LIKE @keyword "
            + "OR LOWER(IFNULL(c.FLD_CharName,'')) LIKE @keyword "
            + "OR LOWER(IFNULL(c.FLD_LoginID,'')) LIKE @keyword)";
    }

    private static AdminHeroListItemDto ReadHeroListItem(DbDataReader reader)
    {
        var snapshot = ReadString(reader, "HeroSnapshot");
        var job = ReadInt32(reader, "HeroJob");
        return new AdminHeroListItemDto
        {
            Id = ReadInt64(reader, "HeroId"),
            PlayerId = ReadInt64(reader, "PlayerId"),
            Slot = ReadInt32(reader, "HeroSlot"),
            HeroName = ReadString(reader, "HeroName"),
            IsSealed = ReadBoolean(reader, "HeroSealed"),
            Job = job,
            JobName = FormatJob(job),
            Level = ReadInt32(reader, "HeroLevel"),
            MapName = ReadString(reader, "HeroMapName"),
            X = ReadInt32(reader, "HeroX"),
            Y = ReadInt32(reader, "HeroY"),
            OwnerLoginId = ReadString(reader, "OwnerLoginId"),
            OwnerCharacterName = ReadString(reader, "OwnerCharacterName"),
            OwnerIsDeleted = ReadBoolean(reader, "OwnerDeleted"),
            OwnerLevel = ReadInt32(reader, "OwnerLevel"),
            OwnerMapName = ReadString(reader, "OwnerMapName"),
            OwnerX = ReadInt32(reader, "OwnerX"),
            OwnerY = ReadInt32(reader, "OwnerY"),
            SnapshotAvailable = !string.IsNullOrWhiteSpace(snapshot),
            SnapshotSizeBytes = Encoding.UTF8.GetByteCount(snapshot),
            SnapshotSha256 = ComputeTextSha256(snapshot),
            UpdatedAtUtc = ReadDateTimeOffset(reader, "HeroUpdatedAt")
        };
    }

    private static async ValueTask<bool> TableExistsAsync(
        DbConnection connection,
        HeroDatabaseSource source,
        string tableName,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        if (source.Provider == HeroDatabaseProvider.Sqlite)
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
        HeroDatabaseSource source,
        string tableName,
        string columnName,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        if (source.Provider == HeroDatabaseProvider.Sqlite)
        {
            command.CommandText = "SELECT COUNT(*) FROM pragma_table_info(@tableName) WHERE name=@columnName;";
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

    private static void AddParameter(DbCommand command, string name, object? value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value ?? DBNull.Value;
        command.Parameters.Add(parameter);
    }

    private static long NormalizeHeroId(long value)
    {
        if (value <= 0)
        {
            throw new ArgumentException("英雄编号不符合要求。");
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

    private static int NormalizeSkillSlot(int value)
    {
        if (value < 0 || value >= 512)
        {
            throw new ArgumentException("技能槽位不符合要求。");
        }

        return value;
    }

    private static int NormalizeMagicId(int value)
    {
        if (value <= 0 || value > ushort.MaxValue)
        {
            throw new ArgumentException("技能编号不符合要求。");
        }

        return value;
    }

    private static int NormalizeSkillLevel(int value)
    {
        if (value < 0 || value > 3)
        {
            throw new ArgumentException("技能等级必须在 0 到 3 之间。");
        }

        return value;
    }

    private static int NormalizeSkillKey(int value)
    {
        if (value < 0 || value > byte.MaxValue)
        {
            throw new ArgumentException("技能快捷键必须在 0 到 255 之间。");
        }

        return value;
    }

    private static int NormalizeSkillTrainPoint(int value)
    {
        if (value < 0 || value > 2_000_000)
        {
            throw new ArgumentException("技能修炼值必须在 0 到 2000000 之间。");
        }

        return value;
    }

    private static string NormalizeItemAreaKey(string? value)
    {
        var normalized = (value ?? string.Empty).Trim();
        if (string.Equals(normalized, EquippedItemAreaKey, StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalized, "装备", StringComparison.OrdinalIgnoreCase))
        {
            return EquippedItemAreaKey;
        }

        if (string.Equals(normalized, BackpackItemAreaKey, StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalized, "背包", StringComparison.OrdinalIgnoreCase))
        {
            return BackpackItemAreaKey;
        }

        if (string.Equals(normalized, StorageItemAreaKey, StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalized, "StorageItems", StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalized, "英雄仓库", StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalized, "仓库", StringComparison.OrdinalIgnoreCase))
        {
            return StorageItemAreaKey;
        }

        throw new ArgumentException("物品区域不符合要求。");
    }

    private static int NormalizeItemSlot(int value)
    {
        if (value < 0 || value >= 512)
        {
            throw new ArgumentException("物品槽位不符合要求。");
        }

        return value;
    }

    private static int NormalizeItemMakeIndex(int value)
    {
        if (value < 0)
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
            throw new ArgumentException("新增物品编号不符合要求。");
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

    private static byte[] NormalizeItemValues(IReadOnlyList<int>? values)
    {
        if (values is not null && values.Count > 14)
        {
            throw new ArgumentException("物品附加值最多只能包含 14 项。");
        }

        var result = new byte[14];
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

            result[index] = (byte)value;
        }

        return result;
    }

    private static byte[] NormalizeExistingItemValues(byte[]? values)
    {
        var result = new byte[14];
        if (values is null)
        {
            return result;
        }

        Array.Copy(values, result, Math.Min(values.Length, result.Length));
        return result;
    }

    private static int NormalizeItemCatalogDuraMax(int value)
    {
        return Math.Clamp(value, 0, ushort.MaxValue);
    }

    private static string NormalizeStatus(string? value)
    {
        var normalized = (value ?? string.Empty).Trim();
        if (string.Equals(normalized, "Active", StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalized, "正常", StringComparison.OrdinalIgnoreCase))
        {
            return "Active";
        }

        if (string.Equals(normalized, "Sealed", StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalized, "封印", StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalized, "已封印", StringComparison.OrdinalIgnoreCase))
        {
            return "Sealed";
        }

        return "All";
    }

    private static string NormalizeReason(string? value)
    {
        var normalized = (value ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n').Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new ArgumentException("英雄处置原因不能为空。");
        }

        if (normalized.Length > 200 || normalized.Any(char.IsControl))
        {
            throw new ArgumentException("英雄处置原因长度或字符不符合要求。");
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

    private static string ComputeTextSha256(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var bytes = Encoding.UTF8.GetBytes(value);
        return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    }

    private static string QuoteIdentifier(HeroDatabaseSource source, string identifier)
    {
        return source.Provider == HeroDatabaseProvider.Sqlite
            ? "\"" + identifier.Replace("\"", "\"\"", StringComparison.Ordinal) + "\""
            : "`" + identifier.Replace("`", "``", StringComparison.Ordinal) + "`";
    }

    private static string FormatSqlLiteral(HeroDatabaseSource source, object? value)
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

    private static string EscapeSqlString(HeroDatabaseSource source, string value)
    {
        return source.Provider == HeroDatabaseProvider.Sqlite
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
        return string.IsNullOrWhiteSpace(value) ? "hero" : new string(chars);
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

    private enum HeroDatabaseProvider
    {
        Sqlite,
        MySql
    }

    private sealed record HeroDatabaseSource(
        HeroDatabaseProvider Provider,
        string ConnectionString,
        string SourceName,
        string SourceOrigin,
        string? SqliteFilePath = null)
    {
        public string DisplayProvider => Provider == HeroDatabaseProvider.Sqlite ? "SQLite" : "MySQL";
    }

    private sealed record HeroRecoveryMetadata(
        long HeroId,
        string HeroName,
        DateTimeOffset? CreatedAtUtc);

    private sealed record HeroStats(
        int TotalCount,
        int ActiveCount,
        int SealedCount,
        int OwnerCount);
}
