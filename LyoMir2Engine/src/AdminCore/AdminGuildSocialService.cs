using System.Globalization;
using System.Text;
using System.Text.Json;
using AdminContracts;

namespace AdminCore;

public sealed class AdminGuildSocialService : IAdminGuildSocialService
{
    private const int DefaultTake = 50;
    private const int MaxTake = 200;
    private const string DefaultGuildDirectory = "GuildBase\\Guilds";
    private const string DefaultGuildListFile = "GuildBase\\GuildList.txt";
    private const string GuildRankOperationAdd = "Add";
    private const string GuildRankOperationRename = "Rename";
    private const string GuildRankOperationDelete = "Delete";

    private static readonly Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly AdminProjectOptions options;
    private readonly IAdminBackupService backupService;
    private readonly IAdminAuditSink auditSink;

    public AdminGuildSocialService(
        AdminProjectOptions options,
        IAdminBackupService backupService,
        IAdminAuditSink auditSink)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
        this.backupService = backupService ?? throw new ArgumentNullException(nameof(backupService));
        this.auditSink = auditSink ?? throw new ArgumentNullException(nameof(auditSink));
    }

    public ValueTask<AdminGuildSocialOverviewDto> GetOverviewAsync(
        string? keyword,
        int? take,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var normalizedKeyword = NormalizeKeyword(keyword);
        var normalizedTake = NormalizeTake(take);
        var warnings = new List<string>();
        var source = ResolveSource(warnings);

        var guildNames = ReadGuildNames(source.GuildListPath, warnings);
        var parsedGuilds = guildNames
            .Select(name => ParseGuild(source, name, cancellationToken))
            .ToArray();
        var filteredGuilds = parsedGuilds
            .Where(guild => MatchesKeyword(guild, normalizedKeyword))
            .ToArray();
        var items = filteredGuilds
            .Take(normalizedTake)
            .Select(ToListItem)
            .ToArray();

        var sourceStatus = BuildSourceStatus(source, guildNames.Count);
        var result = new AdminGuildSocialOverviewDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            SourceStatus = sourceStatus,
            GuildListPath = source.GuildListPath,
            GuildDirectoryPath = source.GuildDirectoryPath,
            GuildListExists = File.Exists(source.GuildListPath),
            GuildDirectoryExists = Directory.Exists(source.GuildDirectoryPath),
            Keyword = normalizedKeyword,
            Take = normalizedTake,
            GuildCount = parsedGuilds.Length,
            TotalMatchedCount = filteredGuilds.Length,
            ReturnedCount = items.Length,
            TotalMemberCount = parsedGuilds.Sum(static guild => guild.MemberCount),
            TotalRankCount = parsedGuilds.Sum(static guild => guild.Ranks.Count),
            TotalNoticeLineCount = parsedGuilds.Sum(static guild => guild.Notices.Count),
            TotalAllyRelationCount = parsedGuilds.Sum(static guild => guild.Allies.Count),
            TotalWarRelationCount = parsedGuilds.Sum(static guild => guild.Wars.Count),
            MissingGuildFileCount = parsedGuilds.Count(static guild => !guild.GuildFileExists),
            MissingConfigFileCount = parsedGuilds.Count(static guild => !guild.GuildConfigExists),
            Warnings = warnings,
            Items = items
        };
        return ValueTask.FromResult(result);
    }

    public ValueTask<AdminGuildDetailDto> GetGuildAsync(
        string guildName,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var normalizedName = NormalizeGuildName(guildName);
        var sourceWarnings = new List<string>();
        var source = ResolveSource(sourceWarnings);
        var guildNames = ReadGuildNames(source.GuildListPath, sourceWarnings);
        if (guildNames.Count > 0 && !guildNames.Contains(normalizedName, StringComparer.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("未在行会列表中找到指定行会。");
        }

        var guild = ParseGuild(source, normalizedName, cancellationToken);
        if (!guild.GuildFileExists)
        {
            throw new FileNotFoundException("行会详情文件不存在。", guild.GuildFilePath);
        }

        var warnings = sourceWarnings
            .Concat(guild.Warnings)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        var result = new AdminGuildDetailDto
        {
            Guild = ToListItem(guild),
            SourceNote = "行会数据来自运行目录 GuildBase；当前已开放建会、解散、联盟关系新增/解除、行会战发起/结束、成员新增/移除、已有成员职位调整、职位新增/删除/改名、公告整段维护和成长配置维护；行会仓库已显示来源核查状态，但当前 GameSvr 行会文件模型未提供可迁移仓库数据。",
            Notices = guild.Notices,
            Ranks = guild.Ranks
                .Select(static rank => new AdminGuildRankDto
                {
                    RankNo = rank.RankNo,
                    RankName = rank.RankName,
                    MemberCount = rank.Members.Count,
                    Members = rank.Members
                })
                .ToArray(),
            AllyGuilds = guild.Allies
                .Select(static name => new AdminGuildRelationDto { GuildName = name })
                .ToArray(),
            WarGuilds = guild.Wars
                .Select(static war => new AdminGuildWarDto
                {
                    GuildName = war.GuildName,
                    RemainingMilliseconds = war.RemainingMilliseconds
                })
                .ToArray(),
            Storage = ToStorageDto(guild.Storage),
            Warnings = warnings
        };
        return ValueTask.FromResult(result);
    }

    public async ValueTask<AdminGuildOperationResultDto> UpdateAllianceAsync(
        string actor,
        string? clientIp,
        string guildName,
        AdminGuildAllianceUpdateRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var normalizedName = NormalizeGuildName(guildName);
        var allyName = NormalizeGuildName(request.AllyGuildName);
        if (string.Equals(normalizedName, allyName, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("不能与本行会建立联盟关系。");
        }

        var reason = NormalizeReason(request.Reason);
        var sourceWarnings = new List<string>();
        var source = ResolveSource(sourceWarnings);
        var guildNames = ReadGuildNames(source.GuildListPath, sourceWarnings);
        EnsureGuildListed(guildNames, normalizedName, "未在行会列表中找到当前行会。");
        EnsureGuildListed(guildNames, allyName, "未在行会列表中找到目标行会。");

        var before = ParseGuild(source, normalizedName, cancellationToken);
        var allyBefore = ParseGuild(source, allyName, cancellationToken);
        EnsureGuildFileExists(before);
        EnsureGuildFileExists(allyBefore);

        var shouldAdd = request.IsAllied;
        var primaryHasAlliance = before.Allies.Contains(allyName, StringComparer.OrdinalIgnoreCase);
        var targetHasAlliance = allyBefore.Allies.Contains(normalizedName, StringComparer.OrdinalIgnoreCase);
        if (shouldAdd && primaryHasAlliance && targetHasAlliance)
        {
            throw new InvalidOperationException("两个行会已经处于联盟关系。");
        }

        if (!shouldAdd && !primaryHasAlliance && !targetHasAlliance)
        {
            throw new InvalidOperationException("两个行会当前没有联盟关系。");
        }

        var originalPrimaryLines = File.ReadAllLines(before.GuildFilePath, Encoding.UTF8);
        var originalAllyLines = File.ReadAllLines(allyBefore.GuildFilePath, Encoding.UTF8);
        var updatedPrimaryLines = RewriteAllianceLines(originalPrimaryLines, source.SectionNames, allyName, shouldAdd, out var primaryChanged);
        var updatedAllyLines = RewriteAllianceLines(originalAllyLines, source.SectionNames, normalizedName, shouldAdd, out var allyChanged);
        if (!primaryChanged && !allyChanged)
        {
            throw new InvalidOperationException(shouldAdd ? "两个行会已经处于联盟关系。" : "两个行会当前没有联盟关系。");
        }

        var backups = new List<AdminBackupRecordDto>(2)
        {
            await backupService.BackupFileAsync(before.GuildFilePath, "guild-alliance-presave", cancellationToken).ConfigureAwait(false),
            await backupService.BackupFileAsync(allyBefore.GuildFilePath, "guild-alliance-presave", cancellationToken).ConfigureAwait(false)
        };

        try
        {
            await File.WriteAllLinesAsync(before.GuildFilePath, updatedPrimaryLines, Utf8NoBom, cancellationToken).ConfigureAwait(false);
            await File.WriteAllLinesAsync(allyBefore.GuildFilePath, updatedAllyLines, Utf8NoBom, cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            TryRestoreGuildFile(before.GuildFilePath, originalPrimaryLines);
            TryRestoreGuildFile(allyBefore.GuildFilePath, originalAllyLines);
            throw;
        }

        var after = ParseGuild(source, normalizedName, cancellationToken);
        var allyAfter = ParseGuild(source, allyName, cancellationToken);
        var operation = shouldAdd ? "建立行会联盟" : "解除行会联盟";
        var message = operation + "已完成：" + normalizedName + " / " + allyName;
        await WriteGuildRelationAuditAsync(
            actor,
            clientIp,
            operation,
            reason,
            before,
            allyBefore,
            after,
            allyAfter,
            backups,
            cancellationToken).ConfigureAwait(false);

        return new AdminGuildOperationResultDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            GuildName = normalizedName,
            Operation = operation,
            Result = "Success",
            Message = message,
            BackupFileCount = backups.Count
        };
    }

    public async ValueTask<AdminGuildOperationResultDto> UpdateWarAsync(
        string actor,
        string? clientIp,
        string guildName,
        AdminGuildWarUpdateRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var normalizedName = NormalizeGuildName(guildName);
        var targetName = NormalizeGuildName(request.TargetGuildName);
        if (string.Equals(normalizedName, targetName, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("不能对本行会发起行会战。");
        }

        var durationMilliseconds = request.IsWarActive
            ? NormalizeWarDurationMinutes(request.DurationMinutes) * 60_000L
            : 0L;
        var reason = NormalizeReason(request.Reason);
        var sourceWarnings = new List<string>();
        var source = ResolveSource(sourceWarnings);
        var guildNames = ReadGuildNames(source.GuildListPath, sourceWarnings);
        EnsureGuildListed(guildNames, normalizedName, "未在行会列表中找到当前行会。");
        EnsureGuildListed(guildNames, targetName, "未在行会列表中找到目标行会。");

        var before = ParseGuild(source, normalizedName, cancellationToken);
        var targetBefore = ParseGuild(source, targetName, cancellationToken);
        EnsureGuildFileExists(before);
        EnsureGuildFileExists(targetBefore);

        var primaryHasWar = before.Wars.Any(war => string.Equals(war.GuildName, targetName, StringComparison.OrdinalIgnoreCase));
        var targetHasWar = targetBefore.Wars.Any(war => string.Equals(war.GuildName, normalizedName, StringComparison.OrdinalIgnoreCase));
        if (request.IsWarActive && primaryHasWar && targetHasWar)
        {
            throw new InvalidOperationException("两个行会已经存在行会战记录。");
        }

        if (!request.IsWarActive && !primaryHasWar && !targetHasWar)
        {
            throw new InvalidOperationException("两个行会当前没有行会战记录。");
        }

        var originalPrimaryLines = File.ReadAllLines(before.GuildFilePath, Encoding.UTF8);
        var originalTargetLines = File.ReadAllLines(targetBefore.GuildFilePath, Encoding.UTF8);
        var updatedPrimaryLines = RewriteWarLines(originalPrimaryLines, source.SectionNames, targetName, request.IsWarActive, durationMilliseconds, out var primaryChanged);
        var updatedTargetLines = RewriteWarLines(originalTargetLines, source.SectionNames, normalizedName, request.IsWarActive, durationMilliseconds, out var targetChanged);
        if (!primaryChanged && !targetChanged)
        {
            throw new InvalidOperationException(request.IsWarActive ? "两个行会已经存在行会战记录。" : "两个行会当前没有行会战记录。");
        }

        var backups = new List<AdminBackupRecordDto>(2)
        {
            await backupService.BackupFileAsync(before.GuildFilePath, "guild-war-presave", cancellationToken).ConfigureAwait(false),
            await backupService.BackupFileAsync(targetBefore.GuildFilePath, "guild-war-presave", cancellationToken).ConfigureAwait(false)
        };

        try
        {
            await File.WriteAllLinesAsync(before.GuildFilePath, updatedPrimaryLines, Utf8NoBom, cancellationToken).ConfigureAwait(false);
            await File.WriteAllLinesAsync(targetBefore.GuildFilePath, updatedTargetLines, Utf8NoBom, cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            TryRestoreGuildFile(before.GuildFilePath, originalPrimaryLines);
            TryRestoreGuildFile(targetBefore.GuildFilePath, originalTargetLines);
            throw;
        }

        var after = ParseGuild(source, normalizedName, cancellationToken);
        var targetAfter = ParseGuild(source, targetName, cancellationToken);
        var operation = request.IsWarActive ? "发起行会战" : "结束行会战";
        var message = operation + "已完成：" + normalizedName + " / " + targetName;
        await WriteGuildRelationAuditAsync(
            actor,
            clientIp,
            operation,
            reason,
            before,
            targetBefore,
            after,
            targetAfter,
            backups,
            cancellationToken).ConfigureAwait(false);

        return new AdminGuildOperationResultDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            GuildName = normalizedName,
            Operation = operation,
            Result = "Success",
            Message = message,
            BackupFileCount = backups.Count
        };
    }

    public async ValueTask<AdminGuildOperationResultDto> UpdateMemberRankAsync(
        string actor,
        string? clientIp,
        string guildName,
        AdminGuildMemberRankUpdateRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var normalizedName = NormalizeGuildName(guildName);
        var requestedMemberName = NormalizeMemberName(request.MemberName);
        var targetRankNo = NormalizeRankNo(request.TargetRankNo);
        var reason = NormalizeReason(request.Reason);
        var sourceWarnings = new List<string>();
        var source = ResolveSource(sourceWarnings);
        var guildNames = ReadGuildNames(source.GuildListPath, sourceWarnings);
        EnsureGuildListed(guildNames, normalizedName, "未在行会列表中找到当前行会。");

        var before = ParseGuild(source, normalizedName, cancellationToken);
        EnsureGuildFileExists(before);
        var currentRank = before.Ranks.FirstOrDefault(rank => rank.Members.Contains(requestedMemberName, StringComparer.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException("未在当前行会成员中找到该成员。");
        var memberName = currentRank.Members.First(member => string.Equals(member, requestedMemberName, StringComparison.OrdinalIgnoreCase));
        var targetRank = before.Ranks.FirstOrDefault(rank => rank.RankNo == targetRankNo)
            ?? throw new InvalidOperationException("目标职位不存在。");
        if (currentRank.RankNo == targetRank.RankNo
            && before.Ranks.Count(rank => rank.Members.Contains(memberName, StringComparer.OrdinalIgnoreCase)) == 1)
        {
            throw new InvalidOperationException("成员已经在目标职位中。");
        }

        var originalLines = File.ReadAllLines(before.GuildFilePath, Encoding.UTF8);
        var updatedLines = RewriteMemberRankLines(originalLines, source.SectionNames, memberName, targetRankNo, out var changed);
        if (!changed)
        {
            throw new InvalidOperationException("成员已经在目标职位中。");
        }

        var backup = await backupService.BackupFileAsync(before.GuildFilePath, "guild-member-rank-presave", cancellationToken).ConfigureAwait(false);
        try
        {
            await File.WriteAllLinesAsync(before.GuildFilePath, updatedLines, Utf8NoBom, cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            TryRestoreGuildFile(before.GuildFilePath, originalLines);
            throw;
        }

        var after = ParseGuild(source, normalizedName, cancellationToken);
        const string operation = "调整行会成员职位";
        var message = operation + "已完成：" + normalizedName + " / " + memberName + " -> " + FormatRankName(targetRank);
        await WriteMemberRankAuditAsync(
            actor,
            clientIp,
            operation,
            reason,
            memberName,
            currentRank,
            targetRank,
            before,
            after,
            backup,
            cancellationToken).ConfigureAwait(false);

        return new AdminGuildOperationResultDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            GuildName = normalizedName,
            Operation = operation,
            Result = "Success",
            Message = message,
            BackupFileCount = 1
        };
    }

    public async ValueTask<AdminGuildOperationResultDto> UpdateMemberAsync(
        string actor,
        string? clientIp,
        string guildName,
        AdminGuildMemberUpdateRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var normalizedName = NormalizeGuildName(guildName);
        var requestedMemberName = NormalizeMemberName(request.MemberName);
        var reason = NormalizeReason(request.Reason);
        var sourceWarnings = new List<string>();
        var source = ResolveSource(sourceWarnings);
        var guildNames = ReadGuildNames(source.GuildListPath, sourceWarnings);
        EnsureGuildListed(guildNames, normalizedName, "未在行会列表中找到当前行会。");

        var before = ParseGuild(source, normalizedName, cancellationToken);
        EnsureGuildFileExists(before);

        ParsedGuildRank operationRank;
        string memberName;
        int? targetRankNo = null;
        if (request.IsMemberActive)
        {
            targetRankNo = NormalizeRequiredRankNo(request.RankNo);
            if (before.Ranks.Any(rank => rank.Members.Contains(requestedMemberName, StringComparer.OrdinalIgnoreCase)))
            {
                throw new InvalidOperationException("成员已经在当前行会中。");
            }

            var otherGuild = FindMemberGuild(source, guildNames, normalizedName, requestedMemberName, cancellationToken);
            if (otherGuild is not null)
            {
                throw new InvalidOperationException("成员已经属于其他行会：" + otherGuild.GuildName);
            }

            operationRank = before.Ranks.FirstOrDefault(rank => rank.RankNo == targetRankNo.Value)
                ?? throw new InvalidOperationException("目标职位不存在。");
            memberName = requestedMemberName;
        }
        else
        {
            operationRank = before.Ranks.FirstOrDefault(rank => rank.Members.Contains(requestedMemberName, StringComparer.OrdinalIgnoreCase))
                ?? throw new InvalidOperationException("未在当前行会成员中找到该成员。");
            memberName = operationRank.Members.First(member => string.Equals(member, requestedMemberName, StringComparison.OrdinalIgnoreCase));
        }

        var originalLines = File.ReadAllLines(before.GuildFilePath, Encoding.UTF8);
        var updatedLines = RewriteMemberPresenceLines(
            originalLines,
            source.SectionNames,
            memberName,
            request.IsMemberActive,
            targetRankNo,
            out var changed);
        if (!changed)
        {
            throw new InvalidOperationException(request.IsMemberActive ? "成员已经在当前行会中。" : "未在当前行会成员中找到该成员。");
        }

        var backup = await backupService.BackupFileAsync(before.GuildFilePath, "guild-member-presave", cancellationToken).ConfigureAwait(false);
        try
        {
            await File.WriteAllLinesAsync(before.GuildFilePath, updatedLines, Utf8NoBom, cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            TryRestoreGuildFile(before.GuildFilePath, originalLines);
            throw;
        }

        var after = ParseGuild(source, normalizedName, cancellationToken);
        var operation = request.IsMemberActive ? "新增行会成员" : "移除行会成员";
        var message = operation + "已完成：" + normalizedName + " / " + memberName
            + (request.IsMemberActive ? " -> " + FormatRankName(operationRank) : string.Empty);
        await WriteGuildMemberAuditAsync(
            actor,
            clientIp,
            operation,
            reason,
            memberName,
            request.IsMemberActive,
            operationRank,
            before,
            after,
            backup,
            cancellationToken).ConfigureAwait(false);

        return new AdminGuildOperationResultDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            GuildName = normalizedName,
            Operation = operation,
            Result = "Success",
            Message = message,
            BackupFileCount = 1
        };
    }

    public async ValueTask<AdminGuildOperationResultDto> UpdateRankAsync(
        string actor,
        string? clientIp,
        string guildName,
        AdminGuildRankUpdateRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var normalizedName = NormalizeGuildName(guildName);
        var rankOperation = NormalizeRankOperation(request.Operation);
        var rankNo = NormalizeRankNo(request.RankNo);
        var rankName = rankOperation == GuildRankOperationAdd || rankOperation == GuildRankOperationRename
            ? NormalizeRankName(request.RankName)
            : string.Empty;
        var moveMembersToRankNo = request.MoveMembersToRankNo.HasValue
            ? NormalizeRankNo(request.MoveMembersToRankNo.Value)
            : (int?)null;
        var reason = NormalizeReason(request.Reason);
        var sourceWarnings = new List<string>();
        var source = ResolveSource(sourceWarnings);
        var guildNames = ReadGuildNames(source.GuildListPath, sourceWarnings);
        EnsureGuildListed(guildNames, normalizedName, "未在行会列表中找到当前行会。");

        var before = ParseGuild(source, normalizedName, cancellationToken);
        EnsureGuildFileExists(before);
        var beforeRank = before.Ranks.FirstOrDefault(rank => rank.RankNo == rankNo);
        var beforeMoveTargetRank = moveMembersToRankNo.HasValue
            ? before.Ranks.FirstOrDefault(rank => rank.RankNo == moveMembersToRankNo.Value)
            : null;
        ValidateRankOperation(rankOperation, rankNo, beforeRank, moveMembersToRankNo, beforeMoveTargetRank);

        var originalLines = File.ReadAllLines(before.GuildFilePath, Encoding.UTF8);
        var updatedLines = RewriteRankLines(
            originalLines,
            source.SectionNames,
            rankOperation,
            rankNo,
            rankName,
            moveMembersToRankNo,
            out var changed,
            out var movedMemberCount);
        if (!changed)
        {
            throw new InvalidOperationException("职位数据没有变化。");
        }

        var backup = await backupService.BackupFileAsync(before.GuildFilePath, "guild-rank-presave", cancellationToken).ConfigureAwait(false);
        try
        {
            await File.WriteAllLinesAsync(before.GuildFilePath, updatedLines, Utf8NoBom, cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            TryRestoreGuildFile(before.GuildFilePath, originalLines);
            throw;
        }

        var after = ParseGuild(source, normalizedName, cancellationToken);
        var afterRank = after.Ranks.FirstOrDefault(rank => rank.RankNo == rankNo);
        var operation = rankOperation switch
        {
            GuildRankOperationAdd => "新增行会职位",
            GuildRankOperationRename => "改名行会职位",
            _ => "删除行会职位"
        };
        var message = operation + "已完成：" + normalizedName + " / " + rankNo.ToString(CultureInfo.InvariantCulture)
            + (rankOperation == GuildRankOperationAdd || rankOperation == GuildRankOperationRename ? " " + rankName : string.Empty);
        await WriteGuildRankAuditAsync(
            actor,
            clientIp,
            operation,
            reason,
            beforeRank,
            afterRank,
            beforeMoveTargetRank,
            before,
            after,
            movedMemberCount,
            backup,
            cancellationToken).ConfigureAwait(false);

        return new AdminGuildOperationResultDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            GuildName = normalizedName,
            Operation = operation,
            Result = "Success",
            Message = message,
            BackupFileCount = 1
        };
    }

    public async ValueTask<AdminGuildOperationResultDto> CreateGuildAsync(
        string actor,
        string? clientIp,
        AdminGuildCreateRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var normalizedName = NormalizeGuildName(request.GuildName);
        var chiefName = NormalizeMemberName(request.ChiefName);
        var reason = NormalizeReason(request.Reason);
        var sourceWarnings = new List<string>();
        var source = ResolveSource(sourceWarnings);
        var guildNames = ReadGuildNames(source.GuildListPath, sourceWarnings);
        if (guildNames.Contains(normalizedName, StringComparer.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("行会已经存在。");
        }

        var chiefGuild = FindMemberGuild(source, guildNames, string.Empty, chiefName, cancellationToken);
        if (chiefGuild is not null)
        {
            throw new InvalidOperationException("掌门人已经属于其他行会：" + chiefGuild.GuildName);
        }

        var guildFilePath = BuildGuildDataPath(source.GuildDirectoryPath, normalizedName, ".txt");
        var guildConfigPath = BuildGuildDataPath(source.GuildDirectoryPath, normalizedName, ".ini");
        if (File.Exists(guildFilePath) || File.Exists(guildConfigPath))
        {
            throw new InvalidOperationException("目标行会文件或配置已经存在。");
        }

        var originalGuildListExisted = File.Exists(source.GuildListPath);
        var originalGuildListLines = originalGuildListExisted
            ? File.ReadAllLines(source.GuildListPath, Encoding.UTF8)
            : Array.Empty<string>();
        Directory.CreateDirectory(Path.GetDirectoryName(source.GuildListPath) ?? options.BuildRoot);
        Directory.CreateDirectory(source.GuildDirectoryPath);
        if (!originalGuildListExisted)
        {
            await File.WriteAllLinesAsync(source.GuildListPath, Array.Empty<string>(), Utf8NoBom, cancellationToken).ConfigureAwait(false);
        }

        AdminBackupRecordDto backup;
        try
        {
            backup = await backupService.BackupFileAsync(source.GuildListPath, "guild-create-list-presave", cancellationToken).ConfigureAwait(false);
            var updatedGuildList = originalGuildListLines
                .Where(static line => !string.IsNullOrWhiteSpace(line))
                .Concat(new[] { normalizedName })
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
            await File.WriteAllLinesAsync(source.GuildListPath, updatedGuildList, Utf8NoBom, cancellationToken).ConfigureAwait(false);
            await File.WriteAllLinesAsync(guildFilePath, BuildInitialGuildLines(source, chiefName), Utf8NoBom, cancellationToken).ConfigureAwait(false);
            await File.WriteAllLinesAsync(guildConfigPath, BuildInitialGuildConfigLines(normalizedName), Utf8NoBom, cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            RestoreGuildListFile(source.GuildListPath, originalGuildListExisted, originalGuildListLines);
            TryDeleteFile(guildFilePath);
            TryDeleteFile(guildConfigPath);
            throw;
        }

        var after = ParseGuild(source, normalizedName, cancellationToken);
        const string operation = "新建行会";
        await WriteGuildLifecycleAuditAsync(
            actor,
            clientIp,
            operation,
            reason,
            normalizedName,
            before: null,
            after,
            new[] { backup },
            relatedChanges: Array.Empty<object>(),
            cancellationToken).ConfigureAwait(false);

        return new AdminGuildOperationResultDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            GuildName = normalizedName,
            Operation = operation,
            Result = "Success",
            Message = operation + "已完成：" + normalizedName + " / 掌门人 " + chiefName,
            BackupFileCount = 1
        };
    }

    public async ValueTask<AdminGuildOperationResultDto> DisbandGuildAsync(
        string actor,
        string? clientIp,
        string guildName,
        AdminGuildDisbandRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var normalizedName = NormalizeGuildName(guildName);
        var reason = NormalizeReason(request.Reason);
        var sourceWarnings = new List<string>();
        var source = ResolveSource(sourceWarnings);
        var guildNames = ReadGuildNames(source.GuildListPath, sourceWarnings);
        EnsureGuildListed(guildNames, normalizedName, "未在行会列表中找到当前行会。");

        var before = ParseGuild(source, normalizedName, cancellationToken);
        EnsureGuildFileExists(before);
        var originalGuildListLines = File.ReadAllLines(source.GuildListPath, Encoding.UTF8);
        var originalGuildLines = File.ReadAllLines(before.GuildFilePath, Encoding.UTF8);
        var originalConfigExisted = File.Exists(before.GuildConfigPath);
        var originalConfigLines = originalConfigExisted
            ? File.ReadAllLines(before.GuildConfigPath, Encoding.UTF8)
            : Array.Empty<string>();
        var relationRestores = new List<GuildFileRestore>();
        var relatedChanges = new List<object>();
        foreach (var otherGuildName in guildNames.Where(name => !string.Equals(name, normalizedName, StringComparison.OrdinalIgnoreCase)))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var other = ParseGuild(source, otherGuildName, cancellationToken);
            if (!other.GuildFileExists)
            {
                continue;
            }

            var originalLines = File.ReadAllLines(other.GuildFilePath, Encoding.UTF8);
            var updatedLines = RewriteAllianceLines(originalLines, source.SectionNames, normalizedName, shouldAdd: false, out var allyChanged);
            updatedLines = RewriteWarLines(updatedLines, source.SectionNames, normalizedName, shouldAdd: false, durationMilliseconds: 0, out var warChanged);
            if (!allyChanged && !warChanged)
            {
                continue;
            }

            relationRestores.Add(new GuildFileRestore(other.GuildFilePath, originalLines, updatedLines));
            relatedChanges.Add(new
            {
                GuildName = other.GuildName,
                RemovedAlliance = allyChanged,
                RemovedWar = warChanged
            });
        }

        var backups = new List<AdminBackupRecordDto>
        {
            await backupService.BackupFileAsync(source.GuildListPath, "guild-disband-list-presave", cancellationToken).ConfigureAwait(false),
            await backupService.BackupFileAsync(before.GuildFilePath, "guild-disband-presave", cancellationToken).ConfigureAwait(false)
        };
        if (originalConfigExisted)
        {
            backups.Add(await backupService.BackupFileAsync(before.GuildConfigPath, "guild-disband-config-presave", cancellationToken).ConfigureAwait(false));
        }

        foreach (var relationRestore in relationRestores)
        {
            backups.Add(await backupService.BackupFileAsync(relationRestore.Path, "guild-disband-relation-presave", cancellationToken).ConfigureAwait(false));
        }

        try
        {
            var updatedGuildList = originalGuildListLines
                .Where(line => !string.Equals(line.Trim(), normalizedName, StringComparison.OrdinalIgnoreCase))
                .ToArray();
            await File.WriteAllLinesAsync(source.GuildListPath, updatedGuildList, Utf8NoBom, cancellationToken).ConfigureAwait(false);
            foreach (var relationRestore in relationRestores)
            {
                await File.WriteAllLinesAsync(relationRestore.Path, relationRestore.UpdatedLines, Utf8NoBom, cancellationToken).ConfigureAwait(false);
            }

            File.Delete(before.GuildFilePath);
            if (originalConfigExisted)
            {
                File.Delete(before.GuildConfigPath);
            }
        }
        catch
        {
            TryRestoreGuildFile(source.GuildListPath, originalGuildListLines);
            TryRestoreGuildFile(before.GuildFilePath, originalGuildLines);
            if (originalConfigExisted)
            {
                TryRestoreGuildFile(before.GuildConfigPath, originalConfigLines);
            }

            foreach (var relationRestore in relationRestores)
            {
                TryRestoreGuildFile(relationRestore.Path, relationRestore.OriginalLines);
            }

            throw;
        }

        const string operation = "解散行会";
        await WriteGuildLifecycleAuditAsync(
            actor,
            clientIp,
            operation,
            reason,
            normalizedName,
            before,
            after: null,
            backups,
            relatedChanges,
            cancellationToken).ConfigureAwait(false);

        return new AdminGuildOperationResultDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            GuildName = normalizedName,
            Operation = operation,
            Result = "Success",
            Message = operation + "已完成：" + normalizedName,
            BackupFileCount = backups.Count
        };
    }

    public async ValueTask<AdminGuildOperationResultDto> UpdateNoticeAsync(
        string actor,
        string? clientIp,
        string guildName,
        AdminGuildNoticeUpdateRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var normalizedName = NormalizeGuildName(guildName);
        var notices = NormalizeGuildNotices(request.Notices);
        var reason = NormalizeReason(request.Reason);
        var sourceWarnings = new List<string>();
        var source = ResolveSource(sourceWarnings);
        var guildNames = ReadGuildNames(source.GuildListPath, sourceWarnings);
        EnsureGuildListed(guildNames, normalizedName, "未在行会列表中找到当前行会。");

        var before = ParseGuild(source, normalizedName, cancellationToken);
        EnsureGuildFileExists(before);

        var originalLines = File.ReadAllLines(before.GuildFilePath, Encoding.UTF8);
        var updatedLines = RewriteNoticeLines(originalLines, source.SectionNames, notices, out var changed);
        if (!changed)
        {
            throw new InvalidOperationException("行会公告没有变化。");
        }

        var backup = await backupService.BackupFileAsync(before.GuildFilePath, "guild-notice-presave", cancellationToken).ConfigureAwait(false);
        try
        {
            await File.WriteAllLinesAsync(before.GuildFilePath, updatedLines, Utf8NoBom, cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            TryRestoreGuildFile(before.GuildFilePath, originalLines);
            throw;
        }

        var after = ParseGuild(source, normalizedName, cancellationToken);
        const string operation = "更新行会公告";
        var message = operation + "已完成：" + normalizedName + " / " + notices.Count.ToString(CultureInfo.InvariantCulture) + " 条";
        await WriteGuildNoticeAuditAsync(
            actor,
            clientIp,
            operation,
            reason,
            before,
            after,
            backup,
            cancellationToken).ConfigureAwait(false);

        return new AdminGuildOperationResultDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            GuildName = normalizedName,
            Operation = operation,
            Result = "Success",
            Message = message,
            BackupFileCount = 1
        };
    }

    public async ValueTask<AdminGuildOperationResultDto> UpdateConfigAsync(
        string actor,
        string? clientIp,
        string guildName,
        AdminGuildConfigUpdateRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var normalizedName = NormalizeGuildName(guildName);
        var buildPoint = NormalizeNonNegativeInt32(request.BuildPoint, "建设度");
        var aurae = NormalizeNonNegativeInt32(request.Aurae, "人气度");
        var stability = NormalizeNonNegativeInt32(request.Stability, "安定度");
        var flourishing = NormalizeNonNegativeInt32(request.Flourishing, "繁荣度");
        var chiefItemCount = NormalizeNonNegativeInt32(request.ChiefItemCount, "掌门道具数");
        var experience = NormalizeNonNegativeInt64(request.Experience, "行会经验");
        var reason = NormalizeReason(request.Reason);
        var sourceWarnings = new List<string>();
        var source = ResolveSource(sourceWarnings);
        var guildNames = ReadGuildNames(source.GuildListPath, sourceWarnings);
        EnsureGuildListed(guildNames, normalizedName, "未在行会列表中找到当前行会。");

        var before = ParseGuild(source, normalizedName, cancellationToken);
        EnsureGuildFileExists(before);
        if (!before.GuildConfigExists)
        {
            throw new FileNotFoundException("行会成长配置文件不存在。", before.GuildConfigPath);
        }

        var originalLines = File.ReadAllLines(before.GuildConfigPath, Encoding.UTF8);
        var updatedLines = RewriteGuildConfigLines(
            originalLines,
            normalizedName,
            buildPoint,
            aurae,
            stability,
            flourishing,
            chiefItemCount,
            experience,
            out var changed);
        if (!changed)
        {
            throw new InvalidOperationException("行会成长配置没有变化。");
        }

        var backup = await backupService.BackupFileAsync(before.GuildConfigPath, "guild-config-presave", cancellationToken).ConfigureAwait(false);
        try
        {
            await File.WriteAllLinesAsync(before.GuildConfigPath, updatedLines, Utf8NoBom, cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            TryRestoreGuildFile(before.GuildConfigPath, originalLines);
            throw;
        }

        var after = ParseGuild(source, normalizedName, cancellationToken);
        const string operation = "更新行会成长配置";
        var message = operation + "已完成：" + normalizedName;
        await WriteGuildConfigAuditAsync(
            actor,
            clientIp,
            operation,
            reason,
            before,
            after,
            backup,
            cancellationToken).ConfigureAwait(false);

        return new AdminGuildOperationResultDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            GuildName = normalizedName,
            Operation = operation,
            Result = "Success",
            Message = message,
            BackupFileCount = 1
        };
    }

    private GuildSource ResolveSource(List<string> warnings)
    {
        var mir200Root = Path.Combine(options.BuildRoot, "Mir200");
        var serverConfigPath = Path.Combine(mir200Root, "Server.conf");
        var sectionNames = new GuildSectionNames("公告", "敌对行会", "联盟行会", "行会成员");
        var chiefRankName = "掌门人";
        var guildDirectory = Path.Combine(mir200Root, DefaultGuildDirectory);
        var guildListFile = Path.Combine(mir200Root, DefaultGuildListFile);

        if (File.Exists(serverConfigPath))
        {
            var text = File.ReadAllText(serverConfigPath, Encoding.UTF8);
            guildDirectory = ResolveConfiguredPath(
                mir200Root,
                ReadIniValue(text, "Share", "GuildDir"),
                DefaultGuildDirectory);
            guildListFile = ResolveConfiguredPath(
                mir200Root,
                ReadIniValue(text, "Share", "GuildFile"),
                DefaultGuildListFile);
            sectionNames = new GuildSectionNames(
                ReadIniValue(text, "Guild", "GuildNotice") ?? sectionNames.NoticeHeader,
                ReadIniValue(text, "Guild", "GuildWar") ?? sectionNames.WarHeader,
                ReadIniValue(text, "Guild", "GuildAll") ?? sectionNames.AllyHeader,
                ReadIniValue(text, "Guild", "GuildMember") ?? sectionNames.MemberHeader);
            var configuredChiefRankName = ReadIniValue(text, "Guild", "GuildChief");
            if (!string.IsNullOrWhiteSpace(configuredChiefRankName))
            {
                chiefRankName = configuredChiefRankName;
            }
        }
        else
        {
            warnings.Add("未发现 GameSvr Server.conf，已按默认 GuildBase 路径读取行会数据。");
        }

        guildDirectory = AdminPathGuard.RequirePathUnderRoot(options.BuildRoot, guildDirectory);
        guildListFile = AdminPathGuard.RequirePathUnderRoot(options.BuildRoot, guildListFile);
        return new GuildSource(serverConfigPath, guildDirectory, guildListFile, sectionNames, chiefRankName);
    }

    private static string ResolveConfiguredPath(string baseDirectory, string? value, string fallback)
    {
        var normalized = (value ?? string.Empty).Trim()
            .Trim('"')
            .Replace('/', Path.DirectorySeparatorChar)
            .Replace('\\', Path.DirectorySeparatorChar);
        if (string.IsNullOrWhiteSpace(normalized))
        {
            normalized = fallback;
        }

        return Path.GetFullPath(Path.IsPathRooted(normalized)
            ? normalized
            : Path.Combine(baseDirectory, normalized));
    }

    private static IReadOnlyList<string> ReadGuildNames(string guildListPath, List<string> warnings)
    {
        if (!File.Exists(guildListPath))
        {
            warnings.Add("未发现行会列表文件。");
            return Array.Empty<string>();
        }

        var result = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in File.ReadAllLines(guildListPath, Encoding.UTF8))
        {
            var trimmed = (line ?? string.Empty).Trim();
            if (trimmed.Length == 0 || trimmed.StartsWith(";", StringComparison.Ordinal))
            {
                continue;
            }

            if (!seen.Add(trimmed))
            {
                warnings.Add("行会列表存在重复项：" + trimmed);
                continue;
            }

            result.Add(trimmed);
        }

        return result;
    }

    private static ParsedGuild ParseGuild(
        GuildSource source,
        string guildName,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var guild = new ParsedGuild
        {
            GuildName = guildName,
            GuildFilePath = BuildGuildDataPath(source.GuildDirectoryPath, guildName, ".txt"),
            GuildConfigPath = BuildGuildDataPath(source.GuildDirectoryPath, guildName, ".ini")
        };

        ReadGuildFileMetadata(guild);
        ReadGuildConfig(guild);
        ReadGuildStorageMetadata(source, guild);
        if (!guild.GuildFileExists)
        {
            guild.Warnings.Add("行会详情文件不存在。");
            return guild;
        }

        var section = GuildFileSection.None;
        ParsedGuildRank? currentRank = null;
        var lines = File.ReadAllLines(guild.GuildFilePath, Encoding.UTF8);
        foreach (var rawLine in lines)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var line = (rawLine ?? string.Empty).Trim();
            if (line.Length == 0 || line.StartsWith(";", StringComparison.Ordinal))
            {
                continue;
            }

            if (!line.StartsWith("+", StringComparison.Ordinal))
            {
                if (string.Equals(line, source.SectionNames.NoticeHeader, StringComparison.OrdinalIgnoreCase))
                {
                    section = GuildFileSection.Notice;
                    currentRank = null;
                    continue;
                }

                if (string.Equals(line, source.SectionNames.WarHeader, StringComparison.OrdinalIgnoreCase))
                {
                    section = GuildFileSection.War;
                    currentRank = null;
                    continue;
                }

                if (string.Equals(line, source.SectionNames.AllyHeader, StringComparison.OrdinalIgnoreCase))
                {
                    section = GuildFileSection.Ally;
                    currentRank = null;
                    continue;
                }

                if (string.Equals(line, source.SectionNames.MemberHeader, StringComparison.OrdinalIgnoreCase))
                {
                    section = GuildFileSection.Member;
                    currentRank = null;
                    continue;
                }

                if (line.StartsWith("#", StringComparison.Ordinal))
                {
                    if (section != GuildFileSection.Member)
                    {
                        guild.Warnings.Add("发现不在成员区块内的职位行：" + line);
                        continue;
                    }

                    currentRank = ParseRankHeader(line);
                    guild.Ranks.Add(currentRank);
                    continue;
                }

                guild.Warnings.Add("发现未识别的行会配置行：" + line);
                continue;
            }

            var value = line[1..].Trim();
            if (value.Length == 0)
            {
                continue;
            }

            switch (section)
            {
                case GuildFileSection.Notice:
                    guild.Notices.Add(value);
                    break;
                case GuildFileSection.War:
                    ParseWarLine(guild, value);
                    break;
                case GuildFileSection.Ally:
                    ParseAllyLine(guild, value);
                    break;
                case GuildFileSection.Member:
                    if (currentRank is null)
                    {
                        guild.Warnings.Add("发现没有职位标题的成员行：" + value);
                    }
                    else
                    {
                        AddMembers(currentRank, value);
                    }

                    break;
                default:
                    guild.Warnings.Add("发现不在有效区块内的数据行：" + value);
                    break;
            }
        }

        if (guild.Ranks.Count == 0)
        {
            guild.Warnings.Add("未解析到行会职位和成员。");
        }

        return guild;
    }

    private static IReadOnlyList<string> RewriteAllianceLines(
        IReadOnlyList<string> lines,
        GuildSectionNames sectionNames,
        string allyName,
        bool shouldAdd,
        out bool changed)
    {
        var currentAllies = ReadAllianceNames(lines, sectionNames)
            .ToList();
        var beforeCount = currentAllies.Count;
        currentAllies.RemoveAll(name => string.Equals(name, allyName, StringComparison.OrdinalIgnoreCase));
        if (shouldAdd)
        {
            currentAllies.Add(allyName);
        }

        currentAllies = currentAllies
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(static name => name, StringComparer.OrdinalIgnoreCase)
            .ToList();
        changed = shouldAdd
            ? currentAllies.Count != beforeCount || !currentAllies.Contains(allyName, StringComparer.OrdinalIgnoreCase)
            : currentAllies.Count != beforeCount;
        if (!changed)
        {
            return lines.ToArray();
        }

        var allyHeaderIndex = FindSectionHeader(lines, sectionNames.AllyHeader);
        var newSection = new List<string>
        {
            sectionNames.AllyHeader
        };
        newSection.AddRange(currentAllies.Select(static name => "+" + name));

        if (allyHeaderIndex >= 0)
        {
            var sectionEnd = FindSectionEnd(lines, allyHeaderIndex);
            return lines.Take(allyHeaderIndex)
                .Concat(newSection)
                .Concat(lines.Skip(sectionEnd))
                .ToArray();
        }

        var memberHeaderIndex = FindSectionHeader(lines, sectionNames.MemberHeader);
        if (memberHeaderIndex >= 0)
        {
            return lines.Take(memberHeaderIndex)
                .Concat(newSection)
                .Concat(lines.Skip(memberHeaderIndex))
                .ToArray();
        }

        return lines.Concat(newSection).ToArray();
    }

    private static IReadOnlyList<string> RewriteWarLines(
        IReadOnlyList<string> lines,
        GuildSectionNames sectionNames,
        string targetName,
        bool shouldAdd,
        long durationMilliseconds,
        out bool changed)
    {
        var beforeWars = ReadWarEntries(lines, sectionNames)
            .ToList();
        var currentWars = beforeWars.ToList();
        var beforeCount = currentWars.Count;
        currentWars.RemoveAll(war => string.Equals(war.GuildName, targetName, StringComparison.OrdinalIgnoreCase));
        if (shouldAdd)
        {
            currentWars.Add(new GuildWarLine(targetName, durationMilliseconds));
        }

        currentWars = currentWars
            .GroupBy(static war => war.GuildName, StringComparer.OrdinalIgnoreCase)
            .Select(static group => group.First())
            .OrderBy(static war => war.GuildName, StringComparer.OrdinalIgnoreCase)
            .ToList();
        changed = currentWars.Count != beforeCount
            || !currentWars.SequenceEqual(beforeWars.OrderBy(static war => war.GuildName, StringComparer.OrdinalIgnoreCase));
        if (!changed)
        {
            return lines.ToArray();
        }

        var warHeaderIndex = FindSectionHeader(lines, sectionNames.WarHeader);
        var newSection = new List<string>
        {
            sectionNames.WarHeader
        };
        newSection.AddRange(currentWars.Select(static war => "+"
            + war.GuildName
            + " "
            + war.RemainingMilliseconds.ToString(CultureInfo.InvariantCulture)));

        if (warHeaderIndex >= 0)
        {
            var sectionEnd = FindSectionEnd(lines, warHeaderIndex);
            return lines.Take(warHeaderIndex)
                .Concat(newSection)
                .Concat(lines.Skip(sectionEnd))
                .ToArray();
        }

        var allyHeaderIndex = FindSectionHeader(lines, sectionNames.AllyHeader);
        if (allyHeaderIndex >= 0)
        {
            return lines.Take(allyHeaderIndex)
                .Concat(newSection)
                .Concat(lines.Skip(allyHeaderIndex))
                .ToArray();
        }

        var memberHeaderIndex = FindSectionHeader(lines, sectionNames.MemberHeader);
        if (memberHeaderIndex >= 0)
        {
            return lines.Take(memberHeaderIndex)
                .Concat(newSection)
                .Concat(lines.Skip(memberHeaderIndex))
                .ToArray();
        }

        return lines.Concat(newSection).ToArray();
    }

    private static IReadOnlyList<string> RewriteNoticeLines(
        IReadOnlyList<string> lines,
        GuildSectionNames sectionNames,
        IReadOnlyList<string> notices,
        out bool changed)
    {
        var currentNotices = ReadNoticeLines(lines, sectionNames);
        changed = !currentNotices.SequenceEqual(notices, StringComparer.Ordinal);
        if (!changed)
        {
            return lines.ToArray();
        }

        var noticeHeaderIndex = FindSectionHeader(lines, sectionNames.NoticeHeader);
        var newSection = new List<string>
        {
            sectionNames.NoticeHeader
        };
        newSection.AddRange(notices.Select(static notice => "+" + notice));

        if (noticeHeaderIndex >= 0)
        {
            var sectionEnd = FindSectionEnd(lines, noticeHeaderIndex);
            return lines.Take(noticeHeaderIndex)
                .Concat(newSection)
                .Concat(lines.Skip(sectionEnd))
                .ToArray();
        }

        return newSection.Concat(lines).ToArray();
    }

    private static IReadOnlyList<string> RewriteMemberRankLines(
        IReadOnlyList<string> lines,
        GuildSectionNames sectionNames,
        string memberName,
        int targetRankNo,
        out bool changed)
    {
        var memberHeaderIndex = FindSectionHeader(lines, sectionNames.MemberHeader);
        if (memberHeaderIndex < 0)
        {
            throw new InvalidOperationException("行会成员区块不存在。");
        }

        var ranks = ReadMemberRanks(lines, sectionNames)
            .ToList();
        if (ranks.Count == 0)
        {
            throw new InvalidOperationException("行会成员区块没有可调整的职位。");
        }

        var targetRank = ranks.FirstOrDefault(rank => rank.RankNo == targetRankNo)
            ?? throw new InvalidOperationException("目标职位不存在。");
        var before = ranks
            .Select(rank => new GuildMemberRankLine(rank.RankNo, rank.RankName, rank.Members.ToArray()))
            .ToArray();
        var removed = false;
        foreach (var rank in ranks)
        {
            removed |= rank.Members.RemoveAll(member => string.Equals(member, memberName, StringComparison.OrdinalIgnoreCase)) > 0;
        }

        if (!removed)
        {
            throw new InvalidOperationException("未在当前行会成员中找到该成员。");
        }

        if (!targetRank.Members.Contains(memberName, StringComparer.OrdinalIgnoreCase))
        {
            targetRank.Members.Add(memberName);
        }

        changed = !MemberRanksEqual(before, ranks);
        if (!changed)
        {
            return lines.ToArray();
        }

        var sectionEnd = FindMemberSectionEnd(lines, memberHeaderIndex, sectionNames);
        var newSection = BuildMemberSection(sectionNames, ranks);

        return lines.Take(memberHeaderIndex)
            .Concat(newSection)
            .Concat(lines.Skip(sectionEnd))
            .ToArray();
    }

    private static IReadOnlyList<string> RewriteGuildConfigLines(
        IReadOnlyList<string> lines,
        string guildName,
        int buildPoint,
        int aurae,
        int stability,
        int flourishing,
        int chiefItemCount,
        long experience,
        out bool changed)
    {
        var updatedLines = lines.ToList();
        var guildSectionHeaderIndex = FindIniSectionHeader(updatedLines, "Guild");
        var requiredLines = new[]
        {
            "GuildName=" + guildName,
            "BuildPoint=" + buildPoint.ToString(CultureInfo.InvariantCulture),
            "Aurae=" + aurae.ToString(CultureInfo.InvariantCulture),
            "Stability=" + stability.ToString(CultureInfo.InvariantCulture),
            "Flourishing=" + flourishing.ToString(CultureInfo.InvariantCulture),
            "ChiefItemCount=" + chiefItemCount.ToString(CultureInfo.InvariantCulture),
            "Experience=" + experience.ToString(CultureInfo.InvariantCulture)
        };

        if (guildSectionHeaderIndex < 0)
        {
            updatedLines.Add("[Guild]");
            updatedLines.AddRange(requiredLines);
            changed = !updatedLines.SequenceEqual(lines, StringComparer.Ordinal);
            return updatedLines;
        }

        var guildSectionEnd = FindIniSectionEnd(updatedLines, guildSectionHeaderIndex);
        var sectionLines = updatedLines.Skip(guildSectionHeaderIndex + 1)
            .Take(guildSectionEnd - guildSectionHeaderIndex - 1)
            .ToList();
        UpsertIniSectionKey(sectionLines, "GuildName", guildName);
        UpsertIniSectionKey(sectionLines, "BuildPoint", buildPoint.ToString(CultureInfo.InvariantCulture));
        UpsertIniSectionKey(sectionLines, "Aurae", aurae.ToString(CultureInfo.InvariantCulture));
        UpsertIniSectionKey(sectionLines, "Stability", stability.ToString(CultureInfo.InvariantCulture));
        UpsertIniSectionKey(sectionLines, "Flourishing", flourishing.ToString(CultureInfo.InvariantCulture));
        UpsertIniSectionKey(sectionLines, "ChiefItemCount", chiefItemCount.ToString(CultureInfo.InvariantCulture));
        UpsertIniSectionKey(sectionLines, "Experience", experience.ToString(CultureInfo.InvariantCulture));

        updatedLines = updatedLines.Take(guildSectionHeaderIndex + 1)
            .Concat(sectionLines)
            .Concat(updatedLines.Skip(guildSectionEnd))
            .ToList();
        changed = !updatedLines.SequenceEqual(lines, StringComparer.Ordinal);
        return updatedLines;
    }

    private static IReadOnlyList<string> RewriteMemberPresenceLines(
        IReadOnlyList<string> lines,
        GuildSectionNames sectionNames,
        string memberName,
        bool isMemberActive,
        int? targetRankNo,
        out bool changed)
    {
        var memberHeaderIndex = FindSectionHeader(lines, sectionNames.MemberHeader);
        if (memberHeaderIndex < 0)
        {
            throw new InvalidOperationException("行会成员区块不存在。");
        }

        var ranks = ReadMemberRanks(lines, sectionNames)
            .ToList();
        if (ranks.Count == 0)
        {
            throw new InvalidOperationException("行会成员区块没有可调整的职位。");
        }

        var before = ranks
            .Select(rank => new GuildMemberRankLine(rank.RankNo, rank.RankName, rank.Members.ToArray()))
            .ToArray();
        if (isMemberActive)
        {
            if (targetRankNo is null)
            {
                throw new InvalidOperationException("目标职位不能为空。");
            }

            if (ranks.Any(rank => rank.Members.Contains(memberName, StringComparer.OrdinalIgnoreCase)))
            {
                throw new InvalidOperationException("成员已经在当前行会中。");
            }

            var targetRank = ranks.FirstOrDefault(rank => rank.RankNo == targetRankNo.Value)
                ?? throw new InvalidOperationException("目标职位不存在。");
            targetRank.Members.Add(memberName);
        }
        else
        {
            var removed = false;
            foreach (var rank in ranks)
            {
                removed |= rank.Members.RemoveAll(member => string.Equals(member, memberName, StringComparison.OrdinalIgnoreCase)) > 0;
            }

            if (!removed)
            {
                throw new InvalidOperationException("未在当前行会成员中找到该成员。");
            }
        }

        changed = !MemberRanksEqual(before, ranks);
        if (!changed)
        {
            return lines.ToArray();
        }

        var sectionEnd = FindMemberSectionEnd(lines, memberHeaderIndex, sectionNames);
        var newSection = BuildMemberSection(sectionNames, ranks);
        return lines.Take(memberHeaderIndex)
            .Concat(newSection)
            .Concat(lines.Skip(sectionEnd))
            .ToArray();
    }

    private static IReadOnlyList<string> RewriteRankLines(
        IReadOnlyList<string> lines,
        GuildSectionNames sectionNames,
        string operation,
        int rankNo,
        string rankName,
        int? moveMembersToRankNo,
        out bool changed,
        out int movedMemberCount)
    {
        movedMemberCount = 0;
        var memberHeaderIndex = FindSectionHeader(lines, sectionNames.MemberHeader);
        var ranks = ReadMemberRanks(lines, sectionNames)
            .ToList();
        if (memberHeaderIndex < 0 && operation != GuildRankOperationAdd)
        {
            throw new InvalidOperationException("行会成员区块不存在。");
        }

        var before = ranks
            .Select(rank => new GuildMemberRankLine(rank.RankNo, rank.RankName, rank.Members.ToArray()))
            .ToArray();

        if (operation == GuildRankOperationAdd)
        {
            if (ranks.Any(rank => rank.RankNo == rankNo))
            {
                throw new InvalidOperationException("职位号已经存在。");
            }

            ranks.Add(new GuildMemberRankLine(rankNo, rankName, Array.Empty<string>()));
        }
        else if (operation == GuildRankOperationRename)
        {
            var rank = ranks.FirstOrDefault(rank => rank.RankNo == rankNo)
                ?? throw new InvalidOperationException("职位不存在。");
            rank.RankName = rankName;
        }
        else if (operation == GuildRankOperationDelete)
        {
            var rank = ranks.FirstOrDefault(rank => rank.RankNo == rankNo)
                ?? throw new InvalidOperationException("职位不存在。");
            if (rank.Members.Count > 0)
            {
                if (!moveMembersToRankNo.HasValue)
                {
                    throw new InvalidOperationException("删除有成员的职位前必须选择成员承接职位。");
                }

                if (moveMembersToRankNo.Value == rankNo)
                {
                    throw new InvalidOperationException("成员承接职位不能是被删除职位。");
                }

                var moveTarget = ranks.FirstOrDefault(item => item.RankNo == moveMembersToRankNo.Value)
                    ?? throw new InvalidOperationException("成员承接职位不存在。");
                foreach (var member in rank.Members)
                {
                    if (!moveTarget.Members.Contains(member, StringComparer.OrdinalIgnoreCase))
                    {
                        moveTarget.Members.Add(member);
                        movedMemberCount++;
                    }
                }
            }

            ranks.Remove(rank);
        }
        else
        {
            throw new InvalidOperationException("不支持的职位操作。");
        }

        changed = !MemberRanksEqual(before, ranks);
        if (!changed)
        {
            return lines.ToArray();
        }

        var newSection = BuildMemberSection(sectionNames, ranks);
        if (memberHeaderIndex >= 0)
        {
            var sectionEnd = FindMemberSectionEnd(lines, memberHeaderIndex, sectionNames);
            return lines.Take(memberHeaderIndex)
                .Concat(newSection)
                .Concat(lines.Skip(sectionEnd))
                .ToArray();
        }

        return lines.Concat(newSection).ToArray();
    }

    private static IReadOnlyList<string> BuildMemberSection(
        GuildSectionNames sectionNames,
        IReadOnlyList<GuildMemberRankLine> ranks)
    {
        var newSection = new List<string>
        {
            sectionNames.MemberHeader
        };
        foreach (var rank in ranks)
        {
            newSection.Add("#" + rank.RankNo.ToString(CultureInfo.InvariantCulture)
                + (string.IsNullOrWhiteSpace(rank.RankName) ? string.Empty : " " + rank.RankName));
            if (rank.Members.Count > 0)
            {
                newSection.Add("+" + string.Join(" ", rank.Members));
            }
        }

        return newSection;
    }

    private static bool MemberRanksEqual(
        IReadOnlyList<GuildMemberRankLine> left,
        IReadOnlyList<GuildMemberRankLine> right)
    {
        if (left.Count != right.Count)
        {
            return false;
        }

        for (var index = 0; index < left.Count; index++)
        {
            var before = left[index];
            var after = right[index];
            if (before.RankNo != after.RankNo
                || !string.Equals(before.RankName, after.RankName, StringComparison.Ordinal)
                || before.Members.Count != after.Members.Count)
            {
                return false;
            }

            for (var memberIndex = 0; memberIndex < before.Members.Count; memberIndex++)
            {
                if (!string.Equals(before.Members[memberIndex], after.Members[memberIndex], StringComparison.Ordinal))
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static IReadOnlyList<string> ReadAllianceNames(
        IReadOnlyList<string> lines,
        GuildSectionNames sectionNames)
    {
        var allyHeaderIndex = FindSectionHeader(lines, sectionNames.AllyHeader);
        if (allyHeaderIndex < 0)
        {
            return Array.Empty<string>();
        }

        var sectionEnd = FindSectionEnd(lines, allyHeaderIndex);
        var result = new List<string>();
        for (var index = allyHeaderIndex + 1; index < sectionEnd; index++)
        {
            var line = (lines[index] ?? string.Empty).Trim();
            if (!line.StartsWith("+", StringComparison.Ordinal))
            {
                continue;
            }

            result.AddRange(SplitGuildTokens(line[1..].Trim()));
        }

        return result
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static IReadOnlyList<string> ReadNoticeLines(
        IReadOnlyList<string> lines,
        GuildSectionNames sectionNames)
    {
        var noticeHeaderIndex = FindSectionHeader(lines, sectionNames.NoticeHeader);
        if (noticeHeaderIndex < 0)
        {
            return Array.Empty<string>();
        }

        var sectionEnd = FindSectionEnd(lines, noticeHeaderIndex);
        var result = new List<string>();
        for (var index = noticeHeaderIndex + 1; index < sectionEnd; index++)
        {
            var line = (lines[index] ?? string.Empty).Trim();
            if (!line.StartsWith("+", StringComparison.Ordinal))
            {
                continue;
            }

            result.Add(line[1..].Trim());
        }

        return result;
    }

    private static IReadOnlyList<GuildWarLine> ReadWarEntries(
        IReadOnlyList<string> lines,
        GuildSectionNames sectionNames)
    {
        var warHeaderIndex = FindSectionHeader(lines, sectionNames.WarHeader);
        if (warHeaderIndex < 0)
        {
            return Array.Empty<GuildWarLine>();
        }

        var sectionEnd = FindSectionEnd(lines, warHeaderIndex);
        var result = new List<GuildWarLine>();
        for (var index = warHeaderIndex + 1; index < sectionEnd; index++)
        {
            var line = (lines[index] ?? string.Empty).Trim();
            if (!line.StartsWith("+", StringComparison.Ordinal))
            {
                continue;
            }

            var parts = SplitGuildTokens(line[1..].Trim());
            if (parts.Length == 0)
            {
                continue;
            }

            result.Add(new GuildWarLine(parts[0], parts.Length > 1 ? ParseInt64(parts[1]) : 0));
        }

        return result
            .GroupBy(static war => war.GuildName, StringComparer.OrdinalIgnoreCase)
            .Select(static group => group.First())
            .ToArray();
    }

    private static IReadOnlyList<GuildMemberRankLine> ReadMemberRanks(
        IReadOnlyList<string> lines,
        GuildSectionNames sectionNames)
    {
        var memberHeaderIndex = FindSectionHeader(lines, sectionNames.MemberHeader);
        if (memberHeaderIndex < 0)
        {
            return Array.Empty<GuildMemberRankLine>();
        }

        var sectionEnd = FindMemberSectionEnd(lines, memberHeaderIndex, sectionNames);
        var result = new List<GuildMemberRankLine>();
        GuildMemberRankLine? currentRank = null;
        for (var index = memberHeaderIndex + 1; index < sectionEnd; index++)
        {
            var line = (lines[index] ?? string.Empty).Trim();
            if (line.Length == 0 || line.StartsWith(";", StringComparison.Ordinal))
            {
                continue;
            }

            if (line.StartsWith("#", StringComparison.Ordinal))
            {
                var parsed = ParseRankHeader(line);
                currentRank = new GuildMemberRankLine(parsed.RankNo, parsed.RankName, Array.Empty<string>());
                result.Add(currentRank);
                continue;
            }

            if (line.StartsWith("+", StringComparison.Ordinal) && currentRank is not null)
            {
                foreach (var member in SplitGuildTokens(line[1..].Trim()))
                {
                    if (!currentRank.Members.Contains(member, StringComparer.OrdinalIgnoreCase))
                    {
                        currentRank.Members.Add(member);
                    }
                }
            }
        }

        return result;
    }

    private static int FindSectionHeader(IReadOnlyList<string> lines, string header)
    {
        for (var index = 0; index < lines.Count; index++)
        {
            if ((lines[index] ?? string.Empty).Trim().Equals(header, StringComparison.OrdinalIgnoreCase))
            {
                return index;
            }
        }

        return -1;
    }

    private static int FindSectionEnd(IReadOnlyList<string> lines, int headerIndex)
    {
        for (var index = headerIndex + 1; index < lines.Count; index++)
        {
            var trimmed = (lines[index] ?? string.Empty).Trim();
            if (trimmed.Length == 0
                || trimmed.StartsWith(";", StringComparison.Ordinal)
                || trimmed.StartsWith("+", StringComparison.Ordinal))
            {
                continue;
            }

            return index;
        }

        return lines.Count;
    }

    private static int FindMemberSectionEnd(
        IReadOnlyList<string> lines,
        int headerIndex,
        GuildSectionNames sectionNames)
    {
        for (var index = headerIndex + 1; index < lines.Count; index++)
        {
            var trimmed = (lines[index] ?? string.Empty).Trim();
            if (trimmed.Equals(sectionNames.NoticeHeader, StringComparison.OrdinalIgnoreCase)
                || trimmed.Equals(sectionNames.WarHeader, StringComparison.OrdinalIgnoreCase)
                || trimmed.Equals(sectionNames.AllyHeader, StringComparison.OrdinalIgnoreCase))
            {
                return index;
            }
        }

        return lines.Count;
    }

    private static int FindIniSectionHeader(IReadOnlyList<string> lines, string sectionName)
    {
        for (var index = 0; index < lines.Count; index++)
        {
            var trimmed = (lines[index] ?? string.Empty).Trim();
            if (trimmed.Equals("[" + sectionName + "]", StringComparison.OrdinalIgnoreCase))
            {
                return index;
            }
        }

        return -1;
    }

    private static int FindIniSectionEnd(IReadOnlyList<string> lines, int headerIndex)
    {
        for (var index = headerIndex + 1; index < lines.Count; index++)
        {
            if (IsIniSectionHeader(lines[index]))
            {
                return index;
            }
        }

        return lines.Count;
    }

    private static bool IsIniSectionHeader(string? line)
    {
        var trimmed = (line ?? string.Empty).Trim();
        return trimmed.StartsWith("[", StringComparison.Ordinal)
            && trimmed.EndsWith("]", StringComparison.Ordinal)
            && trimmed.Length > 2;
    }

    private static void UpsertIniSectionKey(List<string> sectionLines, string key, string value)
    {
        var normalizedLine = key + "=" + value;
        var found = false;
        for (var index = 0; index < sectionLines.Count; index++)
        {
            var trimmed = (sectionLines[index] ?? string.Empty).Trim();
            if (trimmed.Length == 0 || trimmed.StartsWith(";", StringComparison.Ordinal))
            {
                continue;
            }

            var equalsIndex = trimmed.IndexOf('=');
            if (equalsIndex <= 0)
            {
                continue;
            }

            if (!trimmed[..equalsIndex].Trim().Equals(key, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            sectionLines[index] = normalizedLine;
            found = true;
        }

        if (!found)
        {
            sectionLines.Add(normalizedLine);
        }
    }

    private static void EnsureGuildListed(IReadOnlyList<string> guildNames, string guildName, string message)
    {
        if (!guildNames.Contains(guildName, StringComparer.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(message);
        }
    }

    private static void EnsureGuildFileExists(ParsedGuild guild)
    {
        if (!guild.GuildFileExists)
        {
            throw new FileNotFoundException("行会详情文件不存在。", guild.GuildFilePath);
        }
    }

    private static void ValidateRankOperation(
        string operation,
        int rankNo,
        ParsedGuildRank? rank,
        int? moveMembersToRankNo,
        ParsedGuildRank? moveTargetRank)
    {
        if (operation == GuildRankOperationAdd)
        {
            if (rank is not null)
            {
                throw new InvalidOperationException("职位号已经存在。");
            }

            return;
        }

        if (rank is null)
        {
            throw new InvalidOperationException("职位不存在。");
        }

        if (operation == GuildRankOperationRename)
        {
            return;
        }

        if (operation != GuildRankOperationDelete)
        {
            throw new InvalidOperationException("不支持的职位操作。");
        }

        if (rank.Members.Count == 0)
        {
            return;
        }

        if (!moveMembersToRankNo.HasValue)
        {
            throw new InvalidOperationException("删除有成员的职位前必须选择成员承接职位。");
        }

        if (moveMembersToRankNo.Value == rankNo)
        {
            throw new InvalidOperationException("成员承接职位不能是被删除职位。");
        }

        if (moveTargetRank is null)
        {
            throw new InvalidOperationException("成员承接职位不存在。");
        }
    }

    private static ParsedGuild? FindMemberGuild(
        GuildSource source,
        IReadOnlyList<string> guildNames,
        string currentGuildName,
        string memberName,
        CancellationToken cancellationToken)
    {
        foreach (var guildName in guildNames)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.Equals(guildName, currentGuildName, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var guild = ParseGuild(source, guildName, cancellationToken);
            if (!guild.GuildFileExists)
            {
                continue;
            }

            if (guild.Ranks.Any(rank => rank.Members.Contains(memberName, StringComparer.OrdinalIgnoreCase)))
            {
                return guild;
            }
        }

        return null;
    }

    private static void TryRestoreGuildFile(string path, IReadOnlyList<string> lines)
    {
        try
        {
            File.WriteAllLines(path, lines, Utf8NoBom);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private static IReadOnlyList<string> BuildInitialGuildLines(GuildSource source, string chiefName)
    {
        return new[]
        {
            source.SectionNames.NoticeHeader,
            " ",
            source.SectionNames.WarHeader,
            " ",
            source.SectionNames.AllyHeader,
            " ",
            source.SectionNames.MemberHeader,
            "#1 " + source.ChiefRankName,
            "+" + chiefName
        };
    }

    private static IReadOnlyList<string> BuildInitialGuildConfigLines(string guildName)
    {
        return new[]
        {
            "[Guild]",
            "GuildName=" + guildName,
            "BuildPoint=0",
            "Aurae=0",
            "Stability=0",
            "Flourishing=0",
            "ChiefItemCount=0",
            "Experience=0"
        };
    }

    private static void RestoreGuildListFile(string path, bool existed, IReadOnlyList<string> lines)
    {
        if (existed)
        {
            TryRestoreGuildFile(path, lines);
            return;
        }

        TryDeleteFile(path);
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

    private async ValueTask WriteGuildLifecycleAuditAsync(
        string actor,
        string? clientIp,
        string operation,
        string reason,
        string guildName,
        ParsedGuild? before,
        ParsedGuild? after,
        IReadOnlyList<AdminBackupRecordDto> backups,
        IReadOnlyList<object> relatedChanges,
        CancellationToken cancellationToken)
    {
        var beforeSnapshot = JsonSerializer.Serialize(new
        {
            Guild = before is null ? null : BuildGuildAuditSnapshot(before)
        }, JsonOptions);
        var afterSnapshot = JsonSerializer.Serialize(new
        {
            Guild = after is null ? null : BuildGuildAuditSnapshot(after),
            RelatedChanges = relatedChanges,
            Backups = backups.Select(static backup => new
            {
                backup.CreatedAtUtc,
                backup.SourcePath,
                backup.BackupPath,
                backup.Sha256,
                backup.SizeBytes
            }).ToArray()
        }, JsonOptions);

        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = operation,
            Target = "行会:" + guildName,
            Result = "Success",
            Detail = reason,
            BeforeSnapshot = beforeSnapshot,
            AfterSnapshot = afterSnapshot,
            Diff = operation
                + "；关联文件变更 " + relatedChanges.Count.ToString(CultureInfo.InvariantCulture)
                + " 项；备份文件 " + backups.Count.ToString(CultureInfo.InvariantCulture)
                + " 个"
        }, cancellationToken).ConfigureAwait(false);
    }

    private async ValueTask WriteGuildRelationAuditAsync(
        string actor,
        string? clientIp,
        string operation,
        string reason,
        ParsedGuild before,
        ParsedGuild allyBefore,
        ParsedGuild after,
        ParsedGuild allyAfter,
        IReadOnlyList<AdminBackupRecordDto> backups,
        CancellationToken cancellationToken)
    {
        var beforeSnapshot = JsonSerializer.Serialize(new
        {
            Primary = BuildGuildAuditSnapshot(before),
            Ally = BuildGuildAuditSnapshot(allyBefore)
        }, JsonOptions);
        var afterSnapshot = JsonSerializer.Serialize(new
        {
            Primary = BuildGuildAuditSnapshot(after),
            Ally = BuildGuildAuditSnapshot(allyAfter),
            Backups = backups.Select(static backup => new
            {
                backup.CreatedAtUtc,
                backup.SourcePath,
                backup.BackupPath,
                backup.Sha256,
                backup.SizeBytes
            }).ToArray()
        }, JsonOptions);

        await auditSink.AppendAsync(new AdminAuditRecordDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            Actor = string.IsNullOrWhiteSpace(actor) ? "unknown" : actor,
            ClientIp = string.IsNullOrWhiteSpace(clientIp) ? null : clientIp,
            Action = operation,
            Target = "行会:" + after.GuildName + "<->" + allyAfter.GuildName,
            Result = "Success",
            Detail = reason,
            BeforeSnapshot = beforeSnapshot,
            AfterSnapshot = afterSnapshot,
            Diff = operation + "；备份文件 " + backups.Count.ToString(CultureInfo.InvariantCulture) + " 个"
        }, cancellationToken).ConfigureAwait(false);
    }

    private async ValueTask WriteGuildRankAuditAsync(
        string actor,
        string? clientIp,
        string operation,
        string reason,
        ParsedGuildRank? beforeRank,
        ParsedGuildRank? afterRank,
        ParsedGuildRank? moveTargetRank,
        ParsedGuild before,
        ParsedGuild after,
        int movedMemberCount,
        AdminBackupRecordDto backup,
        CancellationToken cancellationToken)
    {
        var targetRankNo = beforeRank?.RankNo
            ?? afterRank?.RankNo
            ?? moveTargetRank?.RankNo
            ?? 0;
        var beforeSnapshot = JsonSerializer.Serialize(new
        {
            Guild = BuildGuildAuditSnapshot(before),
            Rank = BuildRankAuditSnapshotOrNull(beforeRank),
            MoveTargetRank = BuildRankAuditSnapshotOrNull(moveTargetRank),
            MovedMemberCount = movedMemberCount
        }, JsonOptions);
        var afterSnapshot = JsonSerializer.Serialize(new
        {
            Guild = BuildGuildAuditSnapshot(after),
            Rank = BuildRankAuditSnapshotOrNull(afterRank),
            MoveTargetRank = BuildRankAuditSnapshotOrNull(moveTargetRank),
            MovedMemberCount = movedMemberCount,
            Backup = new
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
            Target = "行会:" + after.GuildName + ":职位:" + targetRankNo.ToString(CultureInfo.InvariantCulture),
            Result = "Success",
            Detail = reason,
            BeforeSnapshot = beforeSnapshot,
            AfterSnapshot = afterSnapshot,
            Diff = operation
                + (movedMemberCount > 0 ? "；迁移成员 " + movedMemberCount.ToString(CultureInfo.InvariantCulture) + " 人" : string.Empty)
                + "；备份文件 1 个"
        }, cancellationToken).ConfigureAwait(false);
    }

    private async ValueTask WriteGuildMemberAuditAsync(
        string actor,
        string? clientIp,
        string operation,
        string reason,
        string memberName,
        bool isMemberActive,
        ParsedGuildRank rank,
        ParsedGuild before,
        ParsedGuild after,
        AdminBackupRecordDto backup,
        CancellationToken cancellationToken)
    {
        var rankSnapshot = BuildRankAuditSnapshot(rank);
        var beforeSnapshot = JsonSerializer.Serialize(new
        {
            Guild = BuildGuildAuditSnapshot(before),
            MemberName = memberName,
            IsMemberActive = !isMemberActive,
            Rank = rankSnapshot
        }, JsonOptions);
        var afterSnapshot = JsonSerializer.Serialize(new
        {
            Guild = BuildGuildAuditSnapshot(after),
            MemberName = memberName,
            IsMemberActive = isMemberActive,
            Rank = rankSnapshot,
            Backup = new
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
            Target = "行会:" + after.GuildName + ":成员:" + memberName,
            Result = "Success",
            Detail = reason,
            BeforeSnapshot = beforeSnapshot,
            AfterSnapshot = afterSnapshot,
            Diff = (isMemberActive ? "新增到 " : "从 ") + FormatRankName(rank) + (isMemberActive ? string.Empty : " 移除") + "；备份文件 1 个"
        }, cancellationToken).ConfigureAwait(false);
    }

    private async ValueTask WriteMemberRankAuditAsync(
        string actor,
        string? clientIp,
        string operation,
        string reason,
        string memberName,
        ParsedGuildRank sourceRank,
        ParsedGuildRank targetRank,
        ParsedGuild before,
        ParsedGuild after,
        AdminBackupRecordDto backup,
        CancellationToken cancellationToken)
    {
        var beforeSnapshot = JsonSerializer.Serialize(new
        {
            Guild = BuildGuildAuditSnapshot(before),
            MemberName = memberName,
            SourceRank = BuildRankAuditSnapshot(sourceRank)
        }, JsonOptions);
        var afterSnapshot = JsonSerializer.Serialize(new
        {
            Guild = BuildGuildAuditSnapshot(after),
            MemberName = memberName,
            TargetRank = BuildRankAuditSnapshot(targetRank),
            Backup = new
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
            Target = "行会:" + after.GuildName + ":成员:" + memberName,
            Result = "Success",
            Detail = reason,
            BeforeSnapshot = beforeSnapshot,
            AfterSnapshot = afterSnapshot,
            Diff = FormatRankName(sourceRank) + " -> " + FormatRankName(targetRank) + "；备份文件 1 个"
        }, cancellationToken).ConfigureAwait(false);
    }

    private async ValueTask WriteGuildNoticeAuditAsync(
        string actor,
        string? clientIp,
        string operation,
        string reason,
        ParsedGuild before,
        ParsedGuild after,
        AdminBackupRecordDto backup,
        CancellationToken cancellationToken)
    {
        var beforeSnapshot = JsonSerializer.Serialize(new
        {
            Guild = BuildGuildAuditSnapshot(before),
            Notices = before.Notices.ToArray()
        }, JsonOptions);
        var afterSnapshot = JsonSerializer.Serialize(new
        {
            Guild = BuildGuildAuditSnapshot(after),
            Notices = after.Notices.ToArray(),
            Backup = new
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
            Target = "行会:" + after.GuildName + ":公告",
            Result = "Success",
            Detail = reason,
            BeforeSnapshot = beforeSnapshot,
            AfterSnapshot = afterSnapshot,
            Diff = "公告条数 " + before.Notices.Count.ToString(CultureInfo.InvariantCulture)
                + " -> " + after.Notices.Count.ToString(CultureInfo.InvariantCulture)
                + "；备份文件 1 个"
        }, cancellationToken).ConfigureAwait(false);
    }

    private async ValueTask WriteGuildConfigAuditAsync(
        string actor,
        string? clientIp,
        string operation,
        string reason,
        ParsedGuild before,
        ParsedGuild after,
        AdminBackupRecordDto backup,
        CancellationToken cancellationToken)
    {
        var beforeSnapshot = JsonSerializer.Serialize(new
        {
            Guild = BuildGuildAuditSnapshot(before),
            Config = BuildGuildConfigAuditSnapshot(before)
        }, JsonOptions);
        var afterSnapshot = JsonSerializer.Serialize(new
        {
            Guild = BuildGuildAuditSnapshot(after),
            Config = BuildGuildConfigAuditSnapshot(after),
            Backup = new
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
            Target = "行会:" + after.GuildName + ":成长配置",
            Result = "Success",
            Detail = reason,
            BeforeSnapshot = beforeSnapshot,
            AfterSnapshot = afterSnapshot,
            Diff = "建设度 " + before.BuildPoint.ToString(CultureInfo.InvariantCulture)
                + " -> " + after.BuildPoint.ToString(CultureInfo.InvariantCulture)
                + "；行会经验 " + before.Experience.ToString(CultureInfo.InvariantCulture)
                + " -> " + after.Experience.ToString(CultureInfo.InvariantCulture)
                + "；备份文件 1 个"
        }, cancellationToken).ConfigureAwait(false);
    }

    private static object BuildGuildAuditSnapshot(ParsedGuild guild)
    {
        return new
        {
            guild.GuildName,
            guild.ChiefName,
            guild.MemberCount,
            Notices = guild.Notices.ToArray(),
            Config = BuildGuildConfigAuditSnapshot(guild),
            Ranks = guild.Ranks.Select(static rank => BuildRankAuditSnapshot(rank)).ToArray(),
            AllyGuilds = guild.Allies.ToArray(),
            WarGuilds = guild.Wars.Select(static war => new
            {
                war.GuildName,
                war.RemainingMilliseconds
            }).ToArray(),
            guild.GuildFilePath,
            guild.GuildFileSizeBytes,
            guild.GuildFileLastWriteUtc
        };
    }

    private static object BuildGuildConfigAuditSnapshot(ParsedGuild guild)
    {
        return new
        {
            guild.BuildPoint,
            guild.Aurae,
            guild.Stability,
            guild.Flourishing,
            guild.ChiefItemCount,
            guild.Experience,
            guild.GuildConfigPath,
            guild.GuildConfigSizeBytes,
            guild.GuildConfigLastWriteUtc
        };
    }

    private static object BuildRankAuditSnapshot(ParsedGuildRank rank)
    {
        return new
        {
            rank.RankNo,
            rank.RankName,
            Members = rank.Members.ToArray()
        };
    }

    private static object? BuildRankAuditSnapshotOrNull(ParsedGuildRank? rank)
    {
        return rank is null ? null : BuildRankAuditSnapshot(rank);
    }

    private static string BuildGuildDataPath(string guildDirectoryPath, string guildName, string extension)
    {
        var fileName = guildName + extension;
        var path = Path.GetFullPath(Path.Combine(guildDirectoryPath, fileName));
        var normalizedRoot = Path.GetFullPath(guildDirectoryPath)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            + Path.DirectorySeparatorChar;
        if (!path.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("检测到越界行会文件路径。");
        }

        return path;
    }

    private static void ReadGuildFileMetadata(ParsedGuild guild)
    {
        if (File.Exists(guild.GuildFilePath))
        {
            var info = new FileInfo(guild.GuildFilePath);
            guild.GuildFileExists = true;
            guild.GuildFileSizeBytes = info.Length;
            guild.GuildFileLastWriteUtc = new DateTimeOffset(info.LastWriteTimeUtc, TimeSpan.Zero);
        }

        if (File.Exists(guild.GuildConfigPath))
        {
            var info = new FileInfo(guild.GuildConfigPath);
            guild.GuildConfigExists = true;
            guild.GuildConfigSizeBytes = info.Length;
            guild.GuildConfigLastWriteUtc = new DateTimeOffset(info.LastWriteTimeUtc, TimeSpan.Zero);
        }
    }

    private static void ReadGuildConfig(ParsedGuild guild)
    {
        if (!guild.GuildConfigExists)
        {
            guild.Warnings.Add("行会成长配置文件不存在。");
            return;
        }

        var text = File.ReadAllText(guild.GuildConfigPath, Encoding.UTF8);
        guild.BuildPoint = ReadIniInt32(text, "Guild", "BuildPoint");
        guild.Aurae = ReadIniInt32(text, "Guild", "Aurae");
        guild.Stability = ReadIniInt32(text, "Guild", "Stability");
        guild.Flourishing = ReadIniInt32(text, "Guild", "Flourishing");
        guild.ChiefItemCount = ReadIniInt32(text, "Guild", "ChiefItemCount");
        guild.Experience = ReadIniInt64(text, "Guild", "Experience");
    }

    private static void ReadGuildStorageMetadata(GuildSource source, ParsedGuild guild)
    {
        var candidateFiles = BuildGuildStorageCandidatePaths(source, guild.GuildName)
            .Where(File.Exists)
            .ToArray();
        if (candidateFiles.Length == 0)
        {
            guild.Storage = new ParsedGuildStorage
            {
                IsSupported = false,
                Status = "未发现可解析的行会仓库数据源",
                SourceKind = "GameSvr GuildBase",
                SourcePath = source.GuildDirectoryPath
            };
            return;
        }

        guild.Storage = new ParsedGuildStorage
        {
            IsSupported = false,
            Status = "发现疑似行会仓库文件，但当前后台尚未接入该格式解析",
            SourceKind = "UnparsedCandidate",
            SourcePath = string.Join("; ", candidateFiles),
            Warnings = candidateFiles
                .Select(static path => "发现疑似行会仓库文件，尚未解析：" + path)
                .ToList()
        };
        guild.Warnings.AddRange(guild.Storage.Warnings);
    }

    private static IEnumerable<string> BuildGuildStorageCandidatePaths(GuildSource source, string guildName)
    {
        yield return BuildGuildDataPath(source.GuildDirectoryPath, guildName, ".storage");
        yield return BuildGuildDataPath(source.GuildDirectoryPath, guildName, ".warehouse");
        yield return BuildGuildDataPath(source.GuildDirectoryPath, guildName, ".items");
        yield return BuildGuildDataPath(source.GuildDirectoryPath, guildName, ".dat");
        yield return BuildGuildDataPath(source.GuildDirectoryPath, guildName, ".mgd");
    }

    private static ParsedGuildRank ParseRankHeader(string line)
    {
        var content = line[1..].Trim();
        var split = content.IndexOfAny(new[] { ' ', '\t', ',' });
        if (split < 0)
        {
            return new ParsedGuildRank
            {
                RankNo = ParseInt32(content),
                RankName = string.Empty
            };
        }

        return new ParsedGuildRank
        {
            RankNo = ParseInt32(content[..split]),
            RankName = content[(split + 1)..].Trim()
        };
    }

    private static void ParseWarLine(ParsedGuild guild, string value)
    {
        var parts = SplitGuildTokens(value);
        if (parts.Length == 0)
        {
            return;
        }

        guild.Wars.Add(new ParsedGuildWar
        {
            GuildName = parts[0],
            RemainingMilliseconds = parts.Length > 1 ? ParseInt64(parts[1]) : 0
        });
    }

    private static void ParseAllyLine(ParsedGuild guild, string value)
    {
        var parts = SplitGuildTokens(value);
        foreach (var part in parts)
        {
            guild.Allies.Add(part);
        }
    }

    private static void AddMembers(ParsedGuildRank rank, string value)
    {
        var parts = SplitGuildTokens(value);
        foreach (var part in parts)
        {
            rank.Members.Add(part);
        }
    }

    private static string[] SplitGuildTokens(string value)
    {
        return (value ?? string.Empty)
            .Split(new[] { ' ', '\t', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(static item => !string.IsNullOrWhiteSpace(item))
            .ToArray();
    }

    private static AdminGuildListItemDto ToListItem(ParsedGuild guild)
    {
        return new AdminGuildListItemDto
        {
            GuildName = guild.GuildName,
            ChiefName = guild.ChiefName,
            MemberCount = guild.MemberCount,
            RankCount = guild.Ranks.Count,
            NoticeLineCount = guild.Notices.Count,
            AllyGuildCount = guild.Allies.Count,
            WarGuildCount = guild.Wars.Count,
            StorageSupported = guild.Storage.IsSupported,
            StorageItemCount = guild.Storage.ItemCount,
            StorageStatus = guild.Storage.Status,
            BuildPoint = guild.BuildPoint,
            Aurae = guild.Aurae,
            Stability = guild.Stability,
            Flourishing = guild.Flourishing,
            ChiefItemCount = guild.ChiefItemCount,
            Experience = guild.Experience,
            GuildFileExists = guild.GuildFileExists,
            GuildConfigExists = guild.GuildConfigExists,
            GuildFileSizeBytes = guild.GuildFileSizeBytes,
            GuildConfigSizeBytes = guild.GuildConfigSizeBytes,
            GuildFileLastWriteUtc = guild.GuildFileLastWriteUtc,
            GuildConfigLastWriteUtc = guild.GuildConfigLastWriteUtc,
            Warnings = guild.Warnings
        };
    }

    private static AdminGuildStorageDto ToStorageDto(ParsedGuildStorage storage)
    {
        return new AdminGuildStorageDto
        {
            IsSupported = storage.IsSupported,
            Status = storage.Status,
            SourceKind = storage.SourceKind,
            SourcePath = storage.SourcePath,
            Gold = storage.Gold,
            ItemCount = storage.ItemCount,
            Capacity = storage.Capacity,
            Warnings = storage.Warnings,
            Items = storage.Items
                .Select(static item => new AdminGuildStorageItemDto
                {
                    Slot = item.Slot,
                    ItemName = item.ItemName,
                    ItemIndex = item.ItemIndex,
                    MakeIndex = item.MakeIndex,
                    OwnerId = item.OwnerId
                })
                .ToArray()
        };
    }

    private static bool MatchesKeyword(ParsedGuild guild, string keyword)
    {
        if (string.IsNullOrWhiteSpace(keyword))
        {
            return true;
        }

        return Contains(guild.GuildName, keyword)
            || Contains(guild.ChiefName, keyword)
            || guild.Notices.Any(value => Contains(value, keyword))
            || guild.Allies.Any(value => Contains(value, keyword))
            || guild.Wars.Any(war => Contains(war.GuildName, keyword))
            || guild.Ranks.Any(rank =>
                Contains(rank.RankName, keyword)
                || rank.Members.Any(member => Contains(member, keyword)));
    }

    private static bool Contains(string value, string keyword)
    {
        return value.Contains(keyword, StringComparison.OrdinalIgnoreCase);
    }

    private static string BuildSourceStatus(GuildSource source, int guildNameCount)
    {
        if (!File.Exists(source.GuildListPath))
        {
            return "未发现行会列表";
        }

        if (!Directory.Exists(source.GuildDirectoryPath))
        {
            return "未发现行会详情目录";
        }

        return guildNameCount == 0 ? "行会列表为空" : "可用";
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

    private static string NormalizeReason(string? value)
    {
        var normalized = (value ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n').Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new ArgumentException("处置原因不能为空。");
        }

        if (normalized.Length > 200)
        {
            throw new ArgumentException("处置原因不能超过 200 个字符。");
        }

        return normalized;
    }

    private static IReadOnlyList<string> NormalizeGuildNotices(IReadOnlyList<string>? notices)
    {
        var values = notices ?? Array.Empty<string>();
        if (values.Count > 20)
        {
            throw new ArgumentException("行会公告最多只能保留 20 条。");
        }

        var normalized = new List<string>(values.Count);
        for (var index = 0; index < values.Count; index++)
        {
            var value = (values[index] ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n').Trim();
            if (string.IsNullOrWhiteSpace(value))
            {
                continue;
            }

            if (value.Length > 200 || value.Any(char.IsControl))
            {
                throw new ArgumentException("第 " + (index + 1).ToString(CultureInfo.InvariantCulture) + " 条行会公告长度或字符不符合要求。");
            }

            normalized.Add(value);
        }

        return normalized;
    }

    private static int NormalizeNonNegativeInt32(int value, string fieldName)
    {
        if (value < 0)
        {
            throw new ArgumentException(fieldName + "不能小于 0。");
        }

        return value;
    }

    private static long NormalizeNonNegativeInt64(long value, string fieldName)
    {
        if (value < 0)
        {
            throw new ArgumentException(fieldName + "不能小于 0。");
        }

        return value;
    }

    private static int NormalizeWarDurationMinutes(int value)
    {
        if (value < 1 || value > 10_080)
        {
            throw new ArgumentException("行会战持续时间必须在 1 分钟到 10080 分钟之间。");
        }

        return value;
    }

    private static int NormalizeRequiredRankNo(int? value)
    {
        if (!value.HasValue)
        {
            throw new ArgumentException("目标职位不能为空。");
        }

        return NormalizeRankNo(value.Value);
    }

    private static string NormalizeRankOperation(string? value)
    {
        var normalized = (value ?? string.Empty).Trim();
        return normalized.ToLowerInvariant() switch
        {
            "add" => GuildRankOperationAdd,
            "rename" => GuildRankOperationRename,
            "delete" => GuildRankOperationDelete,
            _ => throw new ArgumentException("职位操作类型不支持。")
        };
    }

    private static string NormalizeMemberName(string? value)
    {
        var normalized = (value ?? string.Empty).Trim();
        if (normalized.Length == 0)
        {
            throw new ArgumentException("成员名称不能为空。");
        }

        if (normalized.Length > 64
            || normalized.Any(char.IsControl)
            || normalized.Contains(Path.DirectorySeparatorChar)
            || normalized.Contains(Path.AltDirectorySeparatorChar))
        {
            throw new ArgumentException("成员名称长度或字符不符合要求。");
        }

        return normalized;
    }

    private static int NormalizeRankNo(int value)
    {
        if (value < 0 || value > 999)
        {
            throw new ArgumentException("目标职位号必须在 0 到 999 之间。");
        }

        return value;
    }

    private static string NormalizeRankName(string? value)
    {
        var normalized = (value ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n').Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new ArgumentException("职位名称不能为空。");
        }

        if (normalized.Length > 64 || normalized.Any(char.IsControl))
        {
            throw new ArgumentException("职位名称长度或字符不符合要求。");
        }

        return normalized;
    }

    private static string FormatRankName(ParsedGuildRank rank)
    {
        var rankNo = rank.RankNo.ToString(CultureInfo.InvariantCulture);
        return string.IsNullOrWhiteSpace(rank.RankName) ? rankNo : rankNo + " " + rank.RankName;
    }

    private static string NormalizeGuildName(string value)
    {
        var normalized = (value ?? string.Empty).Trim();
        if (normalized.Length == 0)
        {
            throw new ArgumentException("行会名称不能为空。");
        }

        if (normalized.Length > 64
            || normalized.Any(char.IsControl)
            || normalized.Contains(Path.DirectorySeparatorChar)
            || normalized.Contains(Path.AltDirectorySeparatorChar))
        {
            throw new ArgumentException("行会名称长度或字符不符合要求。");
        }

        return normalized;
    }

    private static int NormalizeTake(int? value)
    {
        return Math.Clamp(value.GetValueOrDefault(DefaultTake), 1, MaxTake);
    }

    private static int ReadIniInt32(string text, string section, string key)
    {
        return ParseInt32(ReadIniValue(text, section, key));
    }

    private static long ReadIniInt64(string text, string section, string key)
    {
        return ParseInt64(ReadIniValue(text, section, key));
    }

    private static int ParseInt32(string? value)
    {
        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) ? result : 0;
    }

    private static long ParseInt64(string? value)
    {
        return long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) ? result : 0;
    }

    private static string? ReadIniValue(string text, string section, string key)
    {
        var inSection = false;
        using var reader = new StringReader(text ?? string.Empty);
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

    private enum GuildFileSection
    {
        None,
        Notice,
        War,
        Ally,
        Member
    }

    private sealed record GuildSource(
        string ServerConfigPath,
        string GuildDirectoryPath,
        string GuildListPath,
        GuildSectionNames SectionNames,
        string ChiefRankName);

    private sealed record GuildSectionNames(
        string NoticeHeader,
        string WarHeader,
        string AllyHeader,
        string MemberHeader);

    private sealed class ParsedGuild
    {
        public string GuildName { get; init; } = string.Empty;

        public string GuildFilePath { get; init; } = string.Empty;

        public string GuildConfigPath { get; init; } = string.Empty;

        public bool GuildFileExists { get; set; }

        public bool GuildConfigExists { get; set; }

        public long GuildFileSizeBytes { get; set; }

        public long GuildConfigSizeBytes { get; set; }

        public DateTimeOffset? GuildFileLastWriteUtc { get; set; }

        public DateTimeOffset? GuildConfigLastWriteUtc { get; set; }

        public int BuildPoint { get; set; }

        public int Aurae { get; set; }

        public int Stability { get; set; }

        public int Flourishing { get; set; }

        public int ChiefItemCount { get; set; }

        public long Experience { get; set; }

        public List<string> Notices { get; } = new();

        public List<ParsedGuildRank> Ranks { get; } = new();

        public List<string> Allies { get; } = new();

        public List<ParsedGuildWar> Wars { get; } = new();

        public ParsedGuildStorage Storage { get; set; } = new();

        public List<string> Warnings { get; } = new();

        public int MemberCount => Ranks.Sum(static rank => rank.Members.Count);

        public string ChiefName => Ranks.Count > 0 && Ranks[0].Members.Count > 0
            ? Ranks[0].Members[0]
            : string.Empty;
    }

    private sealed class ParsedGuildRank
    {
        public int RankNo { get; init; }

        public string RankName { get; init; } = string.Empty;

        public List<string> Members { get; } = new();
    }

    private sealed class GuildMemberRankLine
    {
        public GuildMemberRankLine(int rankNo, string rankName, IEnumerable<string> members)
        {
            RankNo = rankNo;
            RankName = rankName;
            Members.AddRange(members);
        }

        public int RankNo { get; }

        public string RankName { get; set; }

        public List<string> Members { get; } = new();
    }

    private sealed class ParsedGuildWar
    {
        public string GuildName { get; init; } = string.Empty;

        public long RemainingMilliseconds { get; init; }
    }

    private sealed class ParsedGuildStorage
    {
        public bool IsSupported { get; init; }

        public string Status { get; init; } = "未发现可解析的行会仓库数据源";

        public string SourceKind { get; init; } = string.Empty;

        public string SourcePath { get; init; } = string.Empty;

        public long Gold { get; init; }

        public int ItemCount { get; init; }

        public int Capacity { get; init; }

        public List<string> Warnings { get; init; } = new();

        public List<ParsedGuildStorageItem> Items { get; init; } = new();
    }

    private sealed class ParsedGuildStorageItem
    {
        public int Slot { get; init; }

        public string ItemName { get; init; } = string.Empty;

        public int ItemIndex { get; init; }

        public int MakeIndex { get; init; }

        public long OwnerId { get; init; }
    }

    private sealed record GuildWarLine(
        string GuildName,
        long RemainingMilliseconds);

    private sealed record GuildFileRestore(
        string Path,
        IReadOnlyList<string> OriginalLines,
        IReadOnlyList<string> UpdatedLines);
}
