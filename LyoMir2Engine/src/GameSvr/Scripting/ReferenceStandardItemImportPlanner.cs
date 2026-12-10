using Microsoft.Data.Sqlite;
using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace GameSvr.Scripting
{
    internal readonly struct ReferenceStandardItemImportRequest
    {
        public ReferenceStandardItemImportRequest(
            string itemName,
            int count,
            IReadOnlyList<string> sources,
            string referenceItemNameOverride = null)
        {
            ItemName = itemName ?? string.Empty;
            Count = count;
            Sources = sources ?? Array.Empty<string>();
            ReferenceItemNameOverride = referenceItemNameOverride ?? string.Empty;
        }

        public string ItemName { get; }
        public int Count { get; }
        public IReadOnlyList<string> Sources { get; }
        public string ReferenceItemNameOverride { get; }
    }

    internal static class ReferenceStandardItemImportPlanner
    {
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            WriteIndented = true
        };
        private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

        private static readonly HashSet<int> LegacyStatColumns = new HashSet<int>
        {
            0, // MinAC
            1, // MaxAC
            2, // MinMAC
            3, // MaxMAC
            4, // MinDC
            5, // MaxDC
            6, // MinMC
            7, // MaxMC
            8, // MinSC
            9  // MaxSC
        };

        private static readonly HashSet<int> RuntimeSupportedStatColumns = new HashSet<int>
        {
            0, 1, 2, 3, 4, 5, 6, 7, 8, 9,
            10, // Accuracy
            11, // Agility
            12, // HP
            13, // MP
            14, // AttackSpeed
            15, // Luck
            16, // BagWeight
            17, // HandWeight
            18, // WearWeight
            19, // Reflect
            20, // Strong
            21, // Holy
            22, // FreezingRate
            23, // PoisonAttackRate
            30, // MagicResist
            31, // PoisonResist
            32, // HealthRecovery
            33, // SpellRecovery
            34, // PoisonRecovery
            35, // CriticalRate
            36, // CriticalDamage
            40, // MaxACRatePercent
            41, // MaxMACRatePercent
            42, // MaxDCRatePercent
            43, // MaxMCRatePercent
            44, // MaxSCRatePercent
            45, // AttackSpeedRatePercent
            46, // HPRatePercent
            47, // MPRatePercent
            48, // HPDrainRatePercent
            100, // ExpRatePercent
            101, // ItemDropRatePercent
            102, // GoldDropRatePercent
            107, // SkillGainRatePercent
            108  // AttackBonus
        };

        private static readonly HashSet<int> ExtensionStatColumns = new HashSet<int>(
            RuntimeSupportedStatColumns.Where(stat => !LegacyStatColumns.Contains(stat)));

        private static readonly HashSet<string> RuntimeSupportedRandomStatChanceKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "MaxDuraChance",
            "MaxAcChance",
            "MaxMacChance",
            "MaxDcChance",
            "MaxMcChance",
            "MaxScChance",
            "AccuracyChance",
            "AgilityChance",
            "StrongChance",
            "AttackSpeedChance"
        };

        private const int SupportedRuntimeBindMask =
            GoodItem.BindDontDeathDrop
            | GoodItem.BindDontDrop
            | GoodItem.BindDontSell
            | GoodItem.BindDontStore
            | GoodItem.BindDontTrade
            | GoodItem.BindDontRepair
            | GoodItem.BindDontUpgrade
            | GoodItem.BindDestroyOnDrop
            | GoodItem.BindBreakOnDeath
            | GoodItem.BindBindOnEquip
            | GoodItem.BindNoSpecialRepair
            | GoodItem.BindNoWeddingRing
            | GoodItem.BindUnableToRent
            | GoodItem.BindUnableToDisassemble
            | GoodItem.BindNoMail
            | GoodItem.BindNoHero;

        private const int SupportedRuntimeUniqueMask =
            GoodItem.UniqueParalize
            | GoodItem.UniqueTeleport
            | GoodItem.UniqueClearRing
            | GoodItem.UniqueProtection
            | GoodItem.UniqueRevival
            | GoodItem.UniqueMuscle
            | GoodItem.UniqueFlame
            | GoodItem.UniqueHealing
            | GoodItem.UniqueProbe
            | GoodItem.UniqueSkill;

        public static void Validate(
            string referenceSqliteDatabasePath,
            IReadOnlyList<ReferenceStandardItemImportRequest> missingReferences,
            string currentSqliteDatabasePath,
            string planOutputPath,
            string sqlOutputPath,
            string allowedWarningPrefixList,
            bool suppressStartItemMetadata,
            bool includeLossySqlCandidates,
            bool applySqlToCurrentDatabase,
            bool allowLossyApply,
            string backupDirectory,
            int maxDetails,
            ScriptNameNormalizationValidationResult result)
        {
            if (string.IsNullOrWhiteSpace(referenceSqliteDatabasePath) || missingReferences.Count == 0)
            {
                return;
            }

            if (!TryLoadCatalog(referenceSqliteDatabasePath, result, out var catalog))
            {
                return;
            }

            var shown = 0;
            var evaluatedCount = 0;
            var insertableCount = 0;
            var blockedCount = 0;
            var lossyCount = 0;
            var referenceMissingCount = 0;
            var normalizedMatchCount = 0;
            var unsupportedTypeCount = 0;
            var classGenderLossyCount = 0;
            var statLossyCount = 0;
            var classGenderPreservedCount = 0;
            var extendedStatItemCount = 0;
            var extendedStatValueCount = 0;
            var unsupportedRuntimeStatCount = 0;
            var bindRestrictedCount = 0;
            var bindUnsupportedCount = 0;
            var uniqueModeCount = 0;
            var uniqueModeSupportedCount = 0;
            var uniqueModeUnsupportedCount = 0;
            var randomStatsCount = 0;
            var randomStatsSupportedCount = 0;
            var randomStatsUnsupportedCount = 0;
            var emptyRandomStatsCount = 0;
            var slotsCount = 0;
            var startItemCount = 0;
            var classBasedCount = 0;
            var levelBasedCount = 0;
            var canMineCount = 0;
            var canFastRunCount = 0;
            var canAwakeningCount = 0;
            var planEntries = new List<ReferenceStandardItemImportPlanEntry>();

            foreach (var reference in missingReferences)
            {
                var lookupName = string.IsNullOrWhiteSpace(reference.ReferenceItemNameOverride)
                    ? reference.ItemName
                    : reference.ReferenceItemNameOverride.Trim();
                var explicitNameMapping = !string.Equals(
                    (reference.ItemName ?? string.Empty).Trim(),
                    lookupName,
                    StringComparison.OrdinalIgnoreCase);

                if (!catalog.TryResolve(lookupName, out var row, out var normalizedMatch, out var candidates))
                {
                    referenceMissingCount++;
                    planEntries.Add(CreateReferenceMissingPlanEntry(reference, lookupName, explicitNameMapping, candidates));
                    AddPlanDiagnostic(
                        result,
                        maxDetails,
                        ref shown,
                        "导入计划跳过，对照库未唯一命中: item="
                        + reference.ItemName
                        + (explicitNameMapping ? ", lookup=" + lookupName : string.Empty)
                        + ", candidates="
                        + string.Join(",", candidates.Take(8)));
                    continue;
                }

                evaluatedCount++;
                if (normalizedMatch)
                {
                    normalizedMatchCount++;
                }

                var blockers = new List<string>();
                var warnings = new List<string>();
                if (explicitNameMapping)
                {
                    warnings.Add("显式对照物品名映射: " + reference.ItemName + " -> " + lookupName);
                }

                if (!TryMapStdMode(row, out var stdMode, out var stdModeNote))
                {
                    unsupportedTypeCount++;
                    blockers.Add("不支持的对照 ItemType=" + row.ItemType);
                }
                else if (!string.IsNullOrEmpty(stdModeNote))
                {
                    warnings.Add(stdModeNote);
                }

                if (row.Shape < 0)
                {
                    blockers.Add("Shape 低于最小值: " + row.Shape + " < 0");
                }
                else if (row.Shape > byte.MaxValue)
                {
                    warnings.Add("Shape 超过客户端 byte 外观范围，将作为脚本 UseItemShape 保留，客户端 Shape 按 255 截断: shape=" + row.Shape);
                }
                AddRangeBlocker(blockers, row.Weight, 0, byte.MaxValue, "Weight");
                AddRangeBlocker(blockers, row.Image, 0, ushort.MaxValue, "Looks/Image");
                AddRangeBlocker(blockers, row.Durability, 0, ushort.MaxValue, "DuraMax/Durability");
                AddRangeBlocker(blockers, row.Price, 0, int.MaxValue, "Price");

                if (!CanPreserveClassGender(row))
                {
                    classGenderLossyCount++;
                    warnings.Add("职业/性别限制超出现有三职业/男女模型，扩展元数据也无法完整执行");
                }
                else if (row.RequiredClass != 31 || row.RequiredGender != 3)
                {
                    classGenderPreservedCount++;
                }

                var normalizedBind = NormalizeReferenceBindMask(row.Bind);
                var supportedBind = normalizedBind & SupportedRuntimeBindMask;
                var unsupportedBind = normalizedBind & ~SupportedRuntimeBindMask;
                if (supportedBind != 0)
                {
                    bindRestrictedCount++;
                    warnings.Add("绑定限制位已接入关键运行入口: bind=0x" + supportedBind.ToString("X"));
                }
                if (unsupportedBind != 0)
                {
                    bindUnsupportedCount++;
                    warnings.Add("存在当前运行时未执行的绑定限制位: bind=0x" + unsupportedBind.ToString("X"));
                }
                if (row.UniqueMode != 0)
                {
                    uniqueModeCount++;
                    var supportedUnique = row.UniqueMode & SupportedRuntimeUniqueMask;
                    var unsupportedUnique = row.UniqueMode & ~SupportedRuntimeUniqueMask;
                    if (supportedUnique != 0)
                    {
                        uniqueModeSupportedCount++;
                    }
                    if (unsupportedUnique != 0)
                    {
                        uniqueModeUnsupportedCount++;
                        warnings.Add("存在当前运行时未执行的唯一模式位: uniqueMode=0x" + unsupportedUnique.ToString("X"));
                    }
                }
                if (row.RandomStatsId != 255)
                {
                    var randomStatTemplate = catalog.GetRandomStatTemplate(row.RandomStatsId);
                    if (randomStatTemplate == null)
                    {
                        randomStatsCount++;
                        randomStatsUnsupportedCount++;
                        warnings.Add("随机属性模板未找到，当前运行时无法执行: randomStatsId=" + row.RandomStatsId);
                    }
                    else if (randomStatTemplate.IsRuntimeEmpty)
                    {
                        emptyRandomStatsCount++;
                    }
                    else
                    {
                        randomStatsCount++;
                        var unsupportedRandomStats = randomStatTemplate.GetUnsupportedRuntimeChanceKeys();
                        if (unsupportedRandomStats.Count == 0)
                        {
                            randomStatsSupportedCount++;
                        }
                        else
                        {
                            randomStatsUnsupportedCount++;
                            warnings.Add("随机属性模板包含当前实例模型未承接字段: randomStatsId="
                                + row.RandomStatsId
                                + ", unsupported="
                                + string.Join(",", unsupportedRandomStats.Take(6)));
                        }
                    }
                }
                if (row.Slots != 0)
                {
                    slotsCount++;
                    warnings.Add("槽位/镶嵌仅保留为扩展元数据，当前运行时未执行: slots=" + row.Slots);
                }
                if (suppressStartItemMetadata && (row.StartItem || row.ClassBased || row.LevelBased))
                {
                    warnings.Add("新手物品运行入口已按导入参数抑制，仅保留基础物品和装备限制元数据");
                }
                else if (row.StartItem)
                {
                    startItemCount++;
                    warnings.Add("新手物品标记已接入新建角色发放入口，但正式库尚未导入对照 StartItem 数据并完成客户端建角回归");
                }
                if (!suppressStartItemMetadata && row.ClassBased)
                {
                    classBasedCount++;
                    warnings.Add("新手职业分支已按 RequiredClass 解析，五职业建角入口和候选分支覆盖仍需端到端校验");
                }
                if (!suppressStartItemMetadata && row.LevelBased)
                {
                    levelBasedCount++;
                    if (row.RequiredType == GoodItem.ReferenceRequiredTypeLevel)
                    {
                        warnings.Add("新手等级分支已单独保留 RequiredType/RequiredAmount 并优先用于 StartItem 候选解析，但仍需完整建角回归");
                    }
                    else
                    {
                        warnings.Add("新手等级分支的 RequiredType 不是 Level，当前 StartItem 候选解析不会按等级承接: requiredType=" + row.RequiredType);
                    }
                }
                if (row.CanMine)
                {
                    canMineCount++;
                }
                if (row.CanFastRun)
                {
                    canFastRunCount++;
                    warnings.Add("快速助跑标记已接入装备重算、普通跑助跑窗口和骑乘三格跑校验，但仍需真实客户端移动/骑乘回归");
                }
                if (row.CanAwakening)
                {
                    canAwakeningCount++;
                    warnings.Add("觉醒标记已保留为扩展元数据，当前觉醒系统尚未按对照 CanAwakening 执行");
                }

                var stats = catalog.GetStats(row.ItemId);
                var extensionStats = stats.Keys.Where(stat => ExtensionStatColumns.Contains(stat)).OrderBy(stat => stat).ToArray();
                if (extensionStats.Length > 0)
                {
                    extendedStatItemCount++;
                    extendedStatValueCount += extensionStats.Length;
                }

                var unsupportedStats = stats.Keys.Where(stat => !RuntimeSupportedStatColumns.Contains(stat)).OrderBy(stat => stat).ToArray();
                if (unsupportedStats.Length > 0)
                {
                    statLossyCount++;
                    unsupportedRuntimeStatCount += unsupportedStats.Length;
                    warnings.Add("存在当前运行时不应用的对照属性: " + string.Join(",", unsupportedStats.Take(8)));
                }

                foreach (var pair in stats)
                {
                    if (LegacyStatColumns.Contains(pair.Key))
                    {
                        AddRangeBlocker(blockers, pair.Value, 0, ushort.MaxValue, "Stat[" + pair.Key + "]");
                    }
                }

                if (blockers.Count > 0)
                {
                    blockedCount++;
                    planEntries.Add(CreateMappedPlanEntry("blocked", reference, row, stdMode, normalizedMatch, warnings, blockers, stats, suppressStartItemMetadata));
                    AddPlanDiagnostic(
                        result,
                        maxDetails,
                        ref shown,
                        "导入计划阻断: item="
                        + reference.ItemName
                        + ", refId="
                        + row.ItemId
                        + ", blockers="
                        + string.Join(";", blockers)
                        + ", sources="
                        + string.Join(",", reference.Sources));
                    continue;
                }

                insertableCount++;
                if (warnings.Count > 0)
                {
                    lossyCount++;
                }
                planEntries.Add(CreateMappedPlanEntry("candidate", reference, row, stdMode, normalizedMatch, warnings, blockers, stats, suppressStartItemMetadata));

                AddPlanDiagnostic(
                    result,
                    maxDetails,
                    ref shown,
                    "导入计划候选: item="
                    + reference.ItemName
                    + ", refId="
                    + row.ItemId
                    + ", stdMode="
                    + stdMode
                    + ", looks="
                    + row.Image
                    + ", duraMax="
                    + row.Durability
                    + ", warnings="
                    + (warnings.Count == 0 ? "none" : string.Join(";", warnings.Take(4))));
            }

            if (shown == maxDetails && missingReferences.Count > maxDetails)
            {
                result.Diagnostic("对照物品导入计划详情已省略，使用 --max-details 调整输出数量。");
            }

            var planSummary = new ReferenceStandardItemImportPlanSummary
            {
                CurrentMissing = missingReferences.Count,
                ReferenceRows = catalog.Count,
                Evaluated = evaluatedCount,
                InsertableCandidates = insertableCount,
                Blocked = blockedCount,
                Lossy = lossyCount,
                ReferenceMissing = referenceMissingCount,
                NormalizedMatches = normalizedMatchCount,
                UnsupportedTypes = unsupportedTypeCount,
                ClassGenderLossy = classGenderLossyCount,
                StatLossy = statLossyCount,
                ClassGenderPreserved = classGenderPreservedCount,
                ExtendedStatItems = extendedStatItemCount,
                ExtendedStatValues = extendedStatValueCount,
                UnsupportedRuntimeStats = unsupportedRuntimeStatCount,
                BindRestrictedItems = bindRestrictedCount,
                BindUnsupportedItems = bindUnsupportedCount,
                UniqueModeItems = uniqueModeCount,
                UniqueModeSupportedItems = uniqueModeSupportedCount,
                UniqueModeUnsupportedItems = uniqueModeUnsupportedCount,
                RandomStatsItems = randomStatsCount,
                RandomStatsSupportedItems = randomStatsSupportedCount,
                RandomStatsUnsupportedItems = randomStatsUnsupportedCount,
                EmptyRandomStatsItems = emptyRandomStatsCount,
                SlotItems = slotsCount,
                StartItemMetadata = startItemCount,
                ClassBasedMetadata = classBasedCount,
                LevelBasedMetadata = levelBasedCount,
                CanMineMetadata = canMineCount,
                CanFastRunMetadata = canFastRunCount,
                CanAwakeningMetadata = canAwakeningCount
            };

            result.Ok("对照基础物品导入计划 dry-run 完成: currentMissing="
                + missingReferences.Count
                + ", referenceRows="
                + catalog.Count
                + ", evaluated="
                + evaluatedCount
                + ", insertableCandidates="
                + insertableCount
                + ", blocked="
                + blockedCount
                + ", lossy="
                + lossyCount
                + ", referenceMissing="
                + referenceMissingCount
                + ", normalizedMatches="
                + normalizedMatchCount
                + ", unsupportedTypes="
                + unsupportedTypeCount
                + ", classGenderLossy="
                + classGenderLossyCount
                + ", statLossy="
                + statLossyCount
                + ", classGenderPreserved="
                + classGenderPreservedCount
                + ", extendedStatItems="
                + extendedStatItemCount
                + ", extendedStatValues="
                + extendedStatValueCount
                + ", unsupportedRuntimeStats="
                + unsupportedRuntimeStatCount
                + ", bindRestrictedItems="
                + bindRestrictedCount
                + ", bindUnsupportedItems="
                + bindUnsupportedCount
                + ", uniqueModeItems="
                + uniqueModeCount
                + ", uniqueModeSupportedItems="
                + uniqueModeSupportedCount
                + ", uniqueModeUnsupportedItems="
                + uniqueModeUnsupportedCount
                + ", randomStatsItems="
                + randomStatsCount
                + ", randomStatsSupportedItems="
                + randomStatsSupportedCount
                + ", randomStatsUnsupportedItems="
                + randomStatsUnsupportedCount
                + ", emptyRandomStatsItems="
                + emptyRandomStatsCount
                + ", slotItems="
                + slotsCount
                + ", startItemMetadata="
                + startItemCount
                + ", classBasedMetadata="
                + classBasedCount
                + ", levelBasedMetadata="
                + levelBasedCount
                + ", canMineMetadata="
                + canMineCount
                + ", canFastRunMetadata="
                + canFastRunCount
                + ", canAwakeningMetadata="
                + canAwakeningCount);

            if (blockedCount > 0 || lossyCount > 0 || referenceMissingCount > 0)
            {
                result.Warn("对照基础物品导入计划仍非无损: blocked="
                    + blockedCount
                    + ", lossy="
                    + lossyCount
                    + ", referenceMissing="
                    + referenceMissingCount
                    + "。本轮只做 dry-run，不写入正式 TBL_StdItems。");
            }

            WritePlanIfRequested(
                planOutputPath,
                referenceSqliteDatabasePath,
                planSummary,
                planEntries,
                result);

            WriteSqlIfRequested(
                sqlOutputPath,
                currentSqliteDatabasePath,
                planEntries,
                allowedWarningPrefixList,
                includeLossySqlCandidates,
                applySqlToCurrentDatabase,
                allowLossyApply,
                backupDirectory,
                suppressStartItemMetadata,
                result);
        }

        private static ReferenceStandardItemImportPlanEntry CreateReferenceMissingPlanEntry(
            ReferenceStandardItemImportRequest reference,
            string referenceLookupName,
            bool explicitNameMapping,
            IReadOnlyList<string> candidates)
        {
            return new ReferenceStandardItemImportPlanEntry
            {
                Status = "referenceMissing",
                ItemName = reference.ItemName,
                ReferenceLookupName = explicitNameMapping ? referenceLookupName : string.Empty,
                ReferenceCount = reference.Count,
                Sources = reference.Sources.ToArray(),
                CandidateNames = candidates?.ToArray() ?? Array.Empty<string>(),
                Warnings = Array.Empty<string>(),
                Blockers = Array.Empty<string>()
            };
        }

        private static ReferenceStandardItemImportPlanEntry CreateMappedPlanEntry(
            string status,
            ReferenceStandardItemImportRequest reference,
            ReferenceItemRow row,
            int stdMode,
            bool normalizedMatch,
            IReadOnlyList<string> warnings,
            IReadOnlyList<string> blockers,
            IReadOnlyDictionary<int, int> stats,
            bool suppressStartItemMetadata)
        {
            return new ReferenceStandardItemImportPlanEntry
            {
                Status = status,
                ItemName = reference.ItemName,
                ReferenceLookupName = reference.ReferenceItemNameOverride,
                ReferenceCount = reference.Count,
                Sources = reference.Sources.ToArray(),
                CandidateNames = Array.Empty<string>(),
                ReferenceItemId = row.ItemId,
                ReferenceItemName = row.Name,
                NormalizedMatch = normalizedMatch,
                ReferenceItemType = row.ItemType,
                StdItemPreview = CreateStdItemPreview(reference.ItemName, row, stdMode, stats),
                ExtMetaPreview = CreateExtMetaPreview(row, suppressStartItemMetadata),
                ExtStatsPreview = CreateExtStatsPreview(stats),
                Warnings = warnings?.ToArray() ?? Array.Empty<string>(),
                Blockers = blockers?.ToArray() ?? Array.Empty<string>()
            };
        }

        private static ReferenceStandardItemStdItemPreview CreateStdItemPreview(
            string itemName,
            ReferenceItemRow row,
            int stdMode,
            IReadOnlyDictionary<int, int> stats)
        {
            return new ReferenceStandardItemStdItemPreview
            {
                Name = (itemName ?? string.Empty).Trim(),
                StdMode = stdMode,
                Shape = row.Shape,
                UseItemShape = row.Shape > byte.MaxValue ? row.Shape : -1,
                Weight = row.Weight,
                AniCount = 0,
                Source = 0,
                Reserved = 0,
                Looks = row.Image,
                DuraMax = row.Durability,
                Ac = GetStat(stats, 0),
                Ac2 = GetStat(stats, 1),
                Mac = GetStat(stats, 2),
                Mac2 = GetStat(stats, 3),
                Dc = GetStat(stats, 4),
                Dc2 = GetStat(stats, 5),
                Mc = GetStat(stats, 6),
                Mc2 = GetStat(stats, 7),
                Sc = GetStat(stats, 8),
                Sc2 = GetStat(stats, 9),
                Need = row.RequiredType,
                NeedLevel = row.RequiredAmount,
                Price = ClampLongToInt(row.Price, 0, int.MaxValue)
            };
        }

        private static ReferenceStandardItemExtMetaPreview CreateExtMetaPreview(ReferenceItemRow row, bool suppressStartItemMetadata)
        {
            return new ReferenceStandardItemExtMetaPreview
            {
                ReferenceItemType = row.ItemType,
                ReferenceRequiredType = row.RequiredType,
                ReferenceRequiredAmount = row.RequiredAmount,
                RequiredClass = row.RequiredClass,
                RequiredGender = row.RequiredGender,
                BindMode = NormalizeReferenceBindMask(row.Bind),
                UniqueMode = row.UniqueMode,
                RandomStatsId = row.RandomStatsId,
                Slots = row.Slots,
                StackSize = row.StackSize,
                ReferenceLight = row.Light,
                ReferenceEffect = row.Effect,
                StartItem = suppressStartItemMetadata ? false : row.StartItem,
                ClassBased = suppressStartItemMetadata ? false : row.ClassBased,
                LevelBased = suppressStartItemMetadata ? false : row.LevelBased,
                CanMine = row.CanMine,
                CanFastRun = row.CanFastRun,
                CanAwakening = row.CanAwakening
            };
        }

        private static Dictionary<int, int> CreateExtStatsPreview(IReadOnlyDictionary<int, int> stats)
        {
            return (stats ?? new Dictionary<int, int>())
                .Where(pair => !LegacyStatColumns.Contains(pair.Key) && pair.Value != 0)
                .OrderBy(pair => pair.Key)
                .ToDictionary(pair => pair.Key, pair => pair.Value);
        }

        private static int GetStat(IReadOnlyDictionary<int, int> stats, int stat)
        {
            return stats != null && stats.TryGetValue(stat, out var value) ? value : 0;
        }

        private static int Clamp(int value, int min, int max)
        {
            if (value < min)
            {
                return min;
            }

            return value > max ? max : value;
        }

        private static int ClampLongToInt(long value, int min, int max)
        {
            if (value < min)
            {
                return min;
            }

            return value > max ? max : (int)value;
        }

        private static void WritePlanIfRequested(
            string planOutputPath,
            string referenceSqliteDatabasePath,
            ReferenceStandardItemImportPlanSummary summary,
            IReadOnlyList<ReferenceStandardItemImportPlanEntry> entries,
            ScriptNameNormalizationValidationResult result)
        {
            if (string.IsNullOrWhiteSpace(planOutputPath))
            {
                return;
            }

            try
            {
                var fullPath = Path.GetFullPath(planOutputPath);
                var directory = Path.GetDirectoryName(fullPath);
                if (!string.IsNullOrWhiteSpace(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var document = new ReferenceStandardItemImportPlanDocument
                {
                    SchemaVersion = 1,
                    GeneratedAtUtc = DateTimeOffset.UtcNow.ToString("O"),
                    ReferenceSqliteDatabasePath = Path.GetFullPath(referenceSqliteDatabasePath),
                    Summary = summary,
                    Entries = entries.ToArray()
                };
                File.WriteAllText(fullPath, JsonSerializer.Serialize(document, JsonOptions), Utf8NoBom);
                result.Ok("对照基础物品导入计划 JSON 已写入: entries="
                    + entries.Count
                    + ", path="
                    + fullPath);
            }
            catch (Exception ex)
            {
                result.Error("写入对照基础物品导入计划 JSON 失败: path="
                    + planOutputPath
                    + ", error="
                    + ex.Message);
            }
        }

        private static void WriteSqlIfRequested(
            string sqlOutputPath,
            string currentSqliteDatabasePath,
            IReadOnlyList<ReferenceStandardItemImportPlanEntry> entries,
            string allowedWarningPrefixList,
            bool includeLossySqlCandidates,
            bool applySqlToCurrentDatabase,
            bool allowLossyApply,
            string backupDirectory,
            bool suppressStartItemMetadata,
            ScriptNameNormalizationValidationResult result)
        {
            if (string.IsNullOrWhiteSpace(sqlOutputPath) && !applySqlToCurrentDatabase)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(currentSqliteDatabasePath) || !File.Exists(currentSqliteDatabasePath))
            {
                result.Error("无法生成对照基础物品导入 SQL，当前 SQLite 基础库不存在: " + currentSqliteDatabasePath);
                return;
            }

            try
            {
                var allowedWarningPrefixes = ParseAllowedWarningPrefixes(allowedWarningPrefixList);
                var writesSqlFile = !string.IsNullOrWhiteSpace(sqlOutputPath);
                var fullPath = writesSqlFile
                    ? Path.GetFullPath(sqlOutputPath)
                    : Path.Combine(
                        Path.GetTempPath(),
                        "lyomir2-standard-item-import."
                        + Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture)
                        + ".sql");
                var directory = Path.GetDirectoryName(fullPath);
                if (!string.IsNullOrWhiteSpace(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var maxIdx = ReadLongScalar(currentSqliteDatabasePath, "SELECT COALESCE(MAX(Idx), 0) FROM TBL_StdItems");
                var beforeStdItems = ReadLongScalar(currentSqliteDatabasePath, "SELECT COUNT(*) FROM TBL_StdItems");
                var candidates = SelectSqlCandidates(entries, includeLossySqlCandidates, allowedWarningPrefixes).ToArray();
                var skippedLossy = entries.Count(entry =>
                    IsCandidate(entry) &&
                    HasWarnings(entry) &&
                    !CanIncludeSqlCandidate(entry, includeLossySqlCandidates, allowedWarningPrefixes));
                var skippedBlocked = entries.Count(entry => string.Equals(entry.Status, "blocked", StringComparison.Ordinal));
                var referenceMissing = entries.Count(entry => string.Equals(entry.Status, "referenceMissing", StringComparison.Ordinal));
                var expectedExtStats = candidates.Sum(entry => entry.ExtStatsPreview?.Count ?? 0);
                var expectedHighUseShapes = candidates.Count(entry => entry.StdItemPreview?.Shape > byte.MaxValue);
                var sql = BuildSqlScript(
                    currentSqliteDatabasePath,
                    maxIdx,
                    candidates,
                    includeLossySqlCandidates,
                    allowedWarningPrefixes,
                    suppressStartItemMetadata,
                    skippedLossy,
                    skippedBlocked,
                    referenceMissing);

                File.WriteAllText(fullPath, sql, Utf8NoBom);
                var validated = ValidateSqlScriptAgainstTemporaryCopy(
                        currentSqliteDatabasePath,
                        fullPath,
                        sql,
                        maxIdx,
                        beforeStdItems,
                        candidates.Length,
                        expectedExtStats,
                        expectedHighUseShapes,
                        result);
                if (validated && writesSqlFile)
                {
                    result.Ok("对照基础物品导入 SQL 已写入并通过临时库执行校验: included="
                        + candidates.Length
                        + ", skippedLossy="
                        + skippedLossy
                        + ", skippedBlocked="
                        + skippedBlocked
                        + ", referenceMissing="
                        + referenceMissing
                        + ", includeLossy="
                        + includeLossySqlCandidates
                        + ", path="
                        + fullPath);
                }
                else if (validated)
                {
                    result.Ok("对照基础物品导入 SQL 已通过临时库执行校验: included="
                        + candidates.Length
                        + ", includeLossy="
                        + includeLossySqlCandidates);
                }

                if (validated && applySqlToCurrentDatabase)
                {
                    ApplySqlToCurrentDatabase(
                        currentSqliteDatabasePath,
                        sql,
                        maxIdx,
                        beforeStdItems,
                        candidates,
                        expectedExtStats,
                        expectedHighUseShapes,
                        includeLossySqlCandidates,
                        allowedWarningPrefixes,
                        allowLossyApply,
                        backupDirectory,
                        result);
                }

                var hasAllowedWarningCandidates = allowedWarningPrefixes.Count > 0
                    && candidates.Any(entry => HasWarnings(entry) && WarningsAreCoveredByAllowedPrefixes(entry, allowedWarningPrefixes));
                var hasUnapprovedWarningCandidates = candidates.Any(entry => HasWarnings(entry)
                    && !WarningsAreCoveredByAllowedPrefixes(entry, allowedWarningPrefixes));

                if (hasAllowedWarningCandidates)
                {
                    result.Warn("对照基础物品导入 SQL 已包含允许警告前缀筛选后的候选: allowedWarnings="
                        + string.Join(" | ", allowedWarningPrefixes));
                }

                if (skippedLossy > 0)
                {
                    var skippedMessage = allowedWarningPrefixes.Count > 0
                        ? "对照基础物品导入 SQL 已跳过未被允许警告前缀覆盖的带警告候选: skippedLossy="
                        : "对照基础物品导入 SQL 默认跳过带警告候选: skippedLossy=";
                    result.Warn(skippedMessage
                        + skippedLossy
                        + "。如需生成全部含警告脚本，必须显式追加 --include-lossy-reference-standard-item-import-sql。");
                }
                else if (includeLossySqlCandidates && hasUnapprovedWarningCandidates)
                {
                    result.Warn("对照基础物品导入 SQL 已包含带警告候选，只应用于人工审查后的数据库副本，不应直接覆盖正式库。");
                }

                if (!writesSqlFile)
                {
                    TryDeleteFile(fullPath);
                }
            }
            catch (Exception ex)
            {
                result.Error("写入对照基础物品导入 SQL 失败: path="
                    + sqlOutputPath
                    + ", error="
                    + ex.Message);
            }
        }

        private static void ApplySqlToCurrentDatabase(
            string currentSqliteDatabasePath,
            string sql,
            long maxIdx,
            long beforeStdItems,
            IReadOnlyList<ReferenceStandardItemImportPlanEntry> candidates,
            int expectedExtStats,
            int expectedHighUseShapes,
            bool includeLossySqlCandidates,
            IReadOnlyList<string> allowedWarningPrefixes,
            bool allowLossyApply,
            string backupDirectory,
            ScriptNameNormalizationValidationResult result)
        {
            if (candidates.Count == 0)
            {
                result.Warn("对照基础物品正式导入跳过：没有可写入候选。");
                return;
            }

            if (HasUnapprovedApplyWarnings(candidates, includeLossySqlCandidates, allowedWarningPrefixes) && !allowLossyApply)
            {
                result.Error("拒绝正式导入未被允许警告前缀覆盖的候选；如已人工审查副本并确认可接受，需显式追加 --allow-lossy-reference-standard-item-import-apply。");
                return;
            }

            var backupPath = CreateDatabaseBackup(currentSqliteDatabasePath, backupDirectory, result);
            if (string.IsNullOrWhiteSpace(backupPath))
            {
                return;
            }

            try
            {
                var connectionString = new SqliteConnectionStringBuilder
                {
                    DataSource = currentSqliteDatabasePath,
                    Mode = SqliteOpenMode.ReadWrite,
                    Pooling = false
                }.ToString();
                using (var connection = new SqliteConnection(connectionString))
                {
                    connection.Open();
                    using var command = connection.CreateCommand();
                    command.CommandText = sql;
                    command.CommandTimeout = 60;
                    command.ExecuteNonQuery();
                }

                var afterStdItems = ReadLongScalar(currentSqliteDatabasePath, "SELECT COUNT(*) FROM TBL_StdItems");
                var insertedStdItems = ReadLongScalar(currentSqliteDatabasePath, "SELECT COUNT(*) FROM TBL_StdItems WHERE Idx > " + maxIdx.ToString(CultureInfo.InvariantCulture));
                var insertedExtMeta = ReadLongScalar(currentSqliteDatabasePath, "SELECT COUNT(*) FROM TBL_StdItemExtMeta WHERE Idx > " + maxIdx.ToString(CultureInfo.InvariantCulture));
                var insertedExtStats = ReadLongScalar(currentSqliteDatabasePath, "SELECT COUNT(*) FROM TBL_StdItemExtStats WHERE Idx > " + maxIdx.ToString(CultureInfo.InvariantCulture));
                var insertedHighUseShapes = ReadLongScalar(currentSqliteDatabasePath, "SELECT COUNT(*) FROM TBL_StdItems WHERE Idx > " + maxIdx.ToString(CultureInfo.InvariantCulture) + " AND Shape > " + byte.MaxValue.ToString(CultureInfo.InvariantCulture));
                if (afterStdItems != beforeStdItems + candidates.Count ||
                    insertedStdItems != candidates.Count ||
                    insertedExtMeta != candidates.Count ||
                    insertedExtStats != expectedExtStats ||
                    insertedHighUseShapes != expectedHighUseShapes)
                {
                    result.Error("对照基础物品正式导入后计数不一致，请使用备份回滚: backup="
                        + backupPath
                        + ", expectedStdItems="
                        + candidates.Count
                        + ", insertedStdItems="
                        + insertedStdItems
                        + ", insertedExtMeta="
                        + insertedExtMeta
                        + ", expectedExtStats="
                        + expectedExtStats
                        + ", insertedExtStats="
                        + insertedExtStats
                        + ", expectedHighUseShapes="
                        + expectedHighUseShapes
                        + ", insertedHighUseShapes="
                        + insertedHighUseShapes);
                    return;
                }

                result.Ok("对照基础物品正式导入完成: inserted="
                    + candidates.Count
                    + ", extStats="
                    + insertedExtStats
                    + ", highUseShapes="
                    + insertedHighUseShapes
                    + ", backup="
                    + backupPath
                    + ", db="
                    + currentSqliteDatabasePath);
            }
            catch (Exception ex)
            {
                result.Error("对照基础物品正式导入失败；数据库备份保留在: "
                    + backupPath
                    + " error="
                    + ex.Message);
            }
        }

        private static string CreateDatabaseBackup(
            string currentSqliteDatabasePath,
            string backupDirectory,
            ScriptNameNormalizationValidationResult result)
        {
            try
            {
                SqliteConnection.ClearAllPools();
                var sourcePath = Path.GetFullPath(currentSqliteDatabasePath);
                var sourceDirectory = Path.GetDirectoryName(sourcePath);
                var targetDirectory = string.IsNullOrWhiteSpace(backupDirectory)
                    ? Path.Combine(sourceDirectory ?? Path.GetTempPath(), "Backups")
                    : Path.GetFullPath(backupDirectory);
                Directory.CreateDirectory(targetDirectory);

                var stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff", CultureInfo.InvariantCulture);
                var backupPath = Path.Combine(
                    targetDirectory,
                    Path.GetFileName(sourcePath) + ".pre-standard-item-import." + stamp + ".bak");
                File.Copy(sourcePath, backupPath, overwrite: false);
                TryCopyFile(sourcePath + "-wal", backupPath + "-wal");
                TryCopyFile(sourcePath + "-shm", backupPath + "-shm");
                result.Ok("正式导入前已备份当前 SQLite 基础库: " + backupPath);
                return backupPath;
            }
            catch (Exception ex)
            {
                result.Error("创建正式导入前 SQLite 备份失败: db="
                    + currentSqliteDatabasePath
                    + ", error="
                    + ex.Message);
                return string.Empty;
            }
        }

        private static void TryCopyFile(string sourcePath, string targetPath)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(sourcePath) && File.Exists(sourcePath))
                {
                    File.Copy(sourcePath, targetPath, overwrite: false);
                }
            }
            catch
            {
                // Sidecar files are best-effort; the main database backup is the rollback anchor.
            }
        }

        private static IReadOnlyList<string> ParseAllowedWarningPrefixes(string allowedWarningPrefixList)
        {
            if (string.IsNullOrWhiteSpace(allowedWarningPrefixList))
            {
                return Array.Empty<string>();
            }

            return allowedWarningPrefixList
                .Split(new[] { '|', ';' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(item => item.Trim())
                .Where(item => item.Length > 0)
                .Distinct(StringComparer.Ordinal)
                .ToArray();
        }

        private static IEnumerable<ReferenceStandardItemImportPlanEntry> SelectSqlCandidates(
            IEnumerable<ReferenceStandardItemImportPlanEntry> entries,
            bool includeLossySqlCandidates,
            IReadOnlyList<string> allowedWarningPrefixes)
        {
            return (entries ?? Array.Empty<ReferenceStandardItemImportPlanEntry>())
                .Where(entry => IsCandidate(entry) && !HasBlockers(entry))
                .Where(entry => CanIncludeSqlCandidate(entry, includeLossySqlCandidates, allowedWarningPrefixes));
        }

        private static bool CanIncludeSqlCandidate(
            ReferenceStandardItemImportPlanEntry entry,
            bool includeLossySqlCandidates,
            IReadOnlyList<string> allowedWarningPrefixes)
        {
            if (!HasWarnings(entry))
            {
                return true;
            }

            if (WarningsAreCoveredByAllowedPrefixes(entry, allowedWarningPrefixes))
            {
                return true;
            }

            return includeLossySqlCandidates;
        }

        private static bool HasUnapprovedApplyWarnings(
            IReadOnlyList<ReferenceStandardItemImportPlanEntry> candidates,
            bool includeLossySqlCandidates,
            IReadOnlyList<string> allowedWarningPrefixes)
        {
            if (!includeLossySqlCandidates)
            {
                return false;
            }

            return candidates.Any(entry => HasWarnings(entry) && !WarningsAreCoveredByAllowedPrefixes(entry, allowedWarningPrefixes));
        }

        private static bool WarningsAreCoveredByAllowedPrefixes(
            ReferenceStandardItemImportPlanEntry entry,
            IReadOnlyList<string> allowedWarningPrefixes)
        {
            if (!HasWarnings(entry) || allowedWarningPrefixes == null || allowedWarningPrefixes.Count == 0)
            {
                return false;
            }

            return entry.Warnings.All(warning =>
                allowedWarningPrefixes.Any(prefix => warning.StartsWith(prefix, StringComparison.Ordinal)));
        }

        private static bool IsCandidate(ReferenceStandardItemImportPlanEntry entry)
        {
            return string.Equals(entry?.Status, "candidate", StringComparison.Ordinal);
        }

        private static bool HasWarnings(ReferenceStandardItemImportPlanEntry entry)
        {
            return entry?.Warnings != null && entry.Warnings.Length > 0;
        }

        private static bool HasBlockers(ReferenceStandardItemImportPlanEntry entry)
        {
            return entry?.Blockers != null && entry.Blockers.Length > 0;
        }

        private static string BuildSqlScript(
            string currentSqliteDatabasePath,
            long maxIdx,
            IReadOnlyList<ReferenceStandardItemImportPlanEntry> candidates,
            bool includeLossySqlCandidates,
            IReadOnlyList<string> allowedWarningPrefixes,
            bool suppressStartItemMetadata,
            int skippedLossy,
            int skippedBlocked,
            int referenceMissing)
        {
            var builder = new StringBuilder();
            builder.AppendLine("-- LyoMir2 reference standard item import preview.");
            builder.AppendLine("-- GeneratedAtUtc: " + DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture));
            builder.AppendLine("-- CurrentSqliteDatabasePath: " + currentSqliteDatabasePath);
            builder.AppendLine("-- IncludeLossyCandidates: " + includeLossySqlCandidates);
            builder.AppendLine("-- AllowedWarningPrefixes: " + (allowedWarningPrefixes.Count == 0 ? string.Empty : string.Join(" | ", allowedWarningPrefixes)));
            builder.AppendLine("-- SuppressStartItemMetadata: " + suppressStartItemMetadata);
            builder.AppendLine("-- IncludedCandidates: " + candidates.Count);
            builder.AppendLine("-- SkippedLossyCandidates: " + skippedLossy);
            builder.AppendLine("-- SkippedBlockedCandidates: " + skippedBlocked);
            builder.AppendLine("-- ReferenceMissingCandidates: " + referenceMissing);
            builder.AppendLine("-- This script is generated for review; validate it on a database copy before applying to a live database.");
            builder.AppendLine("PRAGMA foreign_keys = ON;");
            builder.AppendLine("BEGIN IMMEDIATE TRANSACTION;");

            var nextIdx = maxIdx;
            foreach (var candidate in candidates)
            {
                nextIdx++;
                AppendStdItemInsert(builder, nextIdx, candidate);
                AppendExtMetaInsert(builder, nextIdx, candidate);
                AppendExtStatsInserts(builder, nextIdx, candidate);
            }

            builder.AppendLine("COMMIT;");
            return builder.ToString();
        }

        private static void AppendStdItemInsert(
            StringBuilder builder,
            long idx,
            ReferenceStandardItemImportPlanEntry entry)
        {
            var item = entry.StdItemPreview;
            builder.AppendLine();
            builder.AppendLine("-- item=" + entry.ItemName + ", refId=" + entry.ReferenceItemId + ", refs=" + entry.ReferenceCount);
            builder.Append("INSERT INTO \"TBL_StdItems\" (\"Idx\", \"Name\", \"StdMode\", \"Shape\", \"Weight\", \"AniCount\", \"Source\", \"Reserved\", \"Looks\", \"DuraMax\", \"AC\", \"AC2\", \"MAC\", \"MAC2\", \"DC\", \"DC2\", \"MC\", \"MC2\", \"SC\", \"SC2\", \"Need\", \"NeedLevel\", \"Price\") VALUES (");
            AppendSqlValues(
                builder,
                idx,
                item.Name,
                item.StdMode,
                item.Shape,
                item.Weight,
                item.AniCount,
                item.Source,
                item.Reserved,
                item.Looks,
                item.DuraMax,
                item.Ac,
                item.Ac2,
                item.Mac,
                item.Mac2,
                item.Dc,
                item.Dc2,
                item.Mc,
                item.Mc2,
                item.Sc,
                item.Sc2,
                item.Need,
                item.NeedLevel,
                item.Price);
            builder.AppendLine(");");
        }

        private static void AppendExtMetaInsert(
            StringBuilder builder,
            long idx,
            ReferenceStandardItemImportPlanEntry entry)
        {
            var meta = entry.ExtMetaPreview;
            builder.Append("INSERT INTO \"TBL_StdItemExtMeta\" (\"Idx\", \"ReferenceItemType\", \"ReferenceRequiredType\", \"ReferenceRequiredAmount\", \"RequiredClass\", \"RequiredGender\", \"BindMode\", \"UniqueMode\", \"RandomStatsId\", \"Slots\", \"StackSize\", \"ReferenceLight\", \"ReferenceEffect\", \"StartItem\", \"ClassBased\", \"LevelBased\", \"CanMine\", \"CanFastRun\", \"CanAwakening\") VALUES (");
            AppendSqlValues(
                builder,
                idx,
                meta.ReferenceItemType,
                meta.ReferenceRequiredType,
                meta.ReferenceRequiredAmount,
                meta.RequiredClass,
                meta.RequiredGender,
                meta.BindMode,
                meta.UniqueMode,
                meta.RandomStatsId,
                meta.Slots,
                meta.StackSize,
                meta.ReferenceLight,
                meta.ReferenceEffect,
                ToInt(meta.StartItem),
                ToInt(meta.ClassBased),
                ToInt(meta.LevelBased),
                ToInt(meta.CanMine),
                ToInt(meta.CanFastRun),
                ToInt(meta.CanAwakening));
            builder.AppendLine(");");
        }

        private static void AppendExtStatsInserts(
            StringBuilder builder,
            long idx,
            ReferenceStandardItemImportPlanEntry entry)
        {
            if (entry.ExtStatsPreview == null || entry.ExtStatsPreview.Count == 0)
            {
                return;
            }

            foreach (var pair in entry.ExtStatsPreview.OrderBy(pair => pair.Key))
            {
                builder.Append("INSERT INTO \"TBL_StdItemExtStats\" (\"Idx\", \"Stat\", \"Value\") VALUES (");
                AppendSqlValues(builder, idx, pair.Key, pair.Value);
                builder.AppendLine(");");
            }
        }

        private static void AppendSqlValues(StringBuilder builder, params object[] values)
        {
            for (var i = 0; i < values.Length; i++)
            {
                if (i > 0)
                {
                    builder.Append(", ");
                }

                builder.Append(ToSqlLiteral(values[i]));
            }
        }

        private static string ToSqlLiteral(object value)
        {
            if (value == null)
            {
                return "NULL";
            }

            if (value is string text)
            {
                return "'" + text.Replace("'", "''") + "'";
            }

            if (value is bool flag)
            {
                return flag ? "1" : "0";
            }

            if (value is IFormattable formattable)
            {
                return formattable.ToString(null, CultureInfo.InvariantCulture);
            }

            return "'" + value.ToString()?.Replace("'", "''") + "'";
        }

        private static int ToInt(bool value)
        {
            return value ? 1 : 0;
        }

        private static bool ValidateSqlScriptAgainstTemporaryCopy(
            string currentSqliteDatabasePath,
            string sqlOutputPath,
            string sql,
            long maxIdx,
            long beforeStdItems,
            int expectedStdItems,
            int expectedExtStats,
            int expectedHighUseShapes,
            ScriptNameNormalizationValidationResult result)
        {
            var directory = Path.GetDirectoryName(Path.GetFullPath(sqlOutputPath));
            var tempPath = Path.Combine(
                string.IsNullOrWhiteSpace(directory) ? Path.GetTempPath() : directory,
                Path.GetFileNameWithoutExtension(sqlOutputPath)
                + ".validate."
                + Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture)
                + ".db");

            try
            {
                File.Copy(currentSqliteDatabasePath, tempPath, overwrite: true);
                var connectionString = new SqliteConnectionStringBuilder
                {
                    DataSource = tempPath,
                    Mode = SqliteOpenMode.ReadWrite,
                    Pooling = false
                }.ToString();
                using (var connection = new SqliteConnection(connectionString))
                {
                    connection.Open();
                    using (var command = connection.CreateCommand())
                    {
                        command.CommandText = sql;
                        command.CommandTimeout = 60;
                        command.ExecuteNonQuery();
                    }
                }

                var afterStdItems = ReadLongScalar(tempPath, "SELECT COUNT(*) FROM TBL_StdItems");
                var insertedStdItems = ReadLongScalar(tempPath, "SELECT COUNT(*) FROM TBL_StdItems WHERE Idx > " + maxIdx.ToString(CultureInfo.InvariantCulture));
                var insertedExtMeta = ReadLongScalar(tempPath, "SELECT COUNT(*) FROM TBL_StdItemExtMeta WHERE Idx > " + maxIdx.ToString(CultureInfo.InvariantCulture));
                var insertedExtStats = ReadLongScalar(tempPath, "SELECT COUNT(*) FROM TBL_StdItemExtStats WHERE Idx > " + maxIdx.ToString(CultureInfo.InvariantCulture));
                var insertedHighUseShapes = ReadLongScalar(tempPath, "SELECT COUNT(*) FROM TBL_StdItems WHERE Idx > " + maxIdx.ToString(CultureInfo.InvariantCulture) + " AND Shape > " + byte.MaxValue.ToString(CultureInfo.InvariantCulture));
                if (afterStdItems != beforeStdItems + expectedStdItems ||
                    insertedStdItems != expectedStdItems ||
                    insertedExtMeta != expectedStdItems ||
                    insertedExtStats != expectedExtStats ||
                    insertedHighUseShapes != expectedHighUseShapes)
                {
                    result.Error("对照基础物品导入 SQL 临时库校验计数不一致: expectedStdItems="
                        + expectedStdItems
                        + ", insertedStdItems="
                        + insertedStdItems
                        + ", insertedExtMeta="
                        + insertedExtMeta
                        + ", expectedExtStats="
                        + expectedExtStats
                        + ", insertedExtStats="
                        + insertedExtStats
                        + ", expectedHighUseShapes="
                        + expectedHighUseShapes
                        + ", insertedHighUseShapes="
                        + insertedHighUseShapes);
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                result.Error("对照基础物品导入 SQL 临时库执行失败: path="
                    + sqlOutputPath
                    + ", error="
                    + ex.Message);
                return false;
            }
            finally
            {
                SqliteConnection.ClearAllPools();
                TryDeleteSqliteDatabaseFiles(tempPath);
            }
        }

        private static long ReadLongScalar(string sqliteDatabasePath, string sql)
        {
            var connectionString = new SqliteConnectionStringBuilder
            {
                DataSource = sqliteDatabasePath,
                Mode = SqliteOpenMode.ReadOnly,
                Pooling = false
            }.ToString();
            using var connection = new SqliteConnection(connectionString);
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = sql;
            var value = command.ExecuteScalar();
            return value == null || value is DBNull ? 0L : Convert.ToInt64(value, CultureInfo.InvariantCulture);
        }

        private static void TryDeleteFile(string filePath)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(filePath) && File.Exists(filePath))
                {
                    File.Delete(filePath);
                }
            }
            catch
            {
                // Best-effort cleanup for validation copies.
            }
        }

        private static void TryDeleteSqliteDatabaseFiles(string databasePath)
        {
            TryDeleteFile(databasePath);
            TryDeleteFile(databasePath + "-wal");
            TryDeleteFile(databasePath + "-shm");

            var directory = Path.GetDirectoryName(databasePath);
            var fileName = Path.GetFileName(databasePath);
            if (string.IsNullOrWhiteSpace(directory) || string.IsNullOrWhiteSpace(fileName) || !Directory.Exists(directory))
            {
                return;
            }

            foreach (var sidecarPath in Directory.EnumerateFiles(directory, fileName + "*"))
            {
                TryDeleteFile(sidecarPath);
            }
        }

        private static bool CanPreserveClassGender(ReferenceItemRow row)
        {
            if (row.RequiredGender < 0 || (row.RequiredGender & ~3) != 0)
            {
                return false;
            }

            return GoodItem.CanRepresentRequiredClassMask(row.RequiredClass);
        }

        private static int NormalizeReferenceBindMask(int bind)
        {
            return bind & ushort.MaxValue;
        }

        private static void AddPlanDiagnostic(
            ScriptNameNormalizationValidationResult result,
            int maxDetails,
            ref int shown,
            string message)
        {
            if (shown >= maxDetails)
            {
                return;
            }

            result.Diagnostic(message);
            shown++;
        }

        private static bool TryLoadCatalog(
            string referenceSqliteDatabasePath,
            ScriptNameNormalizationValidationResult result,
            out ReferenceItemCatalog catalog)
        {
            catalog = null;

            try
            {
                var connectionString = new SqliteConnectionStringBuilder
                {
                    DataSource = referenceSqliteDatabasePath,
                    Mode = SqliteOpenMode.ReadOnly
                }.ToString();
                using var connection = new SqliteConnection(connectionString);
                connection.Open();

                var rows = LoadRows(connection);
                var stats = LoadStats(connection);
                var randomStats = LoadRandomStatTemplates(referenceSqliteDatabasePath, result);
                catalog = new ReferenceItemCatalog(rows, stats, randomStats);
                result.Ok("对照 SQLite 物品导入 dry-run 数据已加载: items="
                    + catalog.Count
                    + ", statRows="
                    + stats.Sum(pair => pair.Value.Count)
                    + ", randomStatTemplates="
                    + randomStats.Count
                    + ", nonEmptyRandomStatTemplates="
                    + randomStats.Count(pair => !pair.Value.IsRuntimeEmpty)
                    + ", runtimeCompatibleRandomStatTemplates="
                    + randomStats.Count(pair => !pair.Value.IsRuntimeEmpty && pair.Value.GetUnsupportedRuntimeChanceKeys().Count == 0)
                    + ", runtimeUnsupportedRandomStatTemplates="
                    + randomStats.Count(pair => !pair.Value.IsRuntimeEmpty && pair.Value.GetUnsupportedRuntimeChanceKeys().Count > 0)
                    + ", db="
                    + referenceSqliteDatabasePath);
                return true;
            }
            catch (Exception ex)
            {
                result.Warn("读取对照 SQLite 物品导入 dry-run 数据失败: " + referenceSqliteDatabasePath + " error=" + ex.Message);
                return false;
            }
        }

        private static List<ReferenceItemRow> LoadRows(SqliteConnection connection)
        {
            var rows = new List<ReferenceItemRow>();
            using var command = connection.CreateCommand();
            command.CommandText =
                "SELECT item_id, name, item_type, required_type, required_class, required_gender, shape, weight, image, durability, price, stack_size, light, required_amount, effect, need_identify, bind, unique_mode, random_stats_id, slots, start_item, class_based, level_based, can_mine, can_fast_run, can_awakening " +
                "FROM item_infos WHERE name IS NOT NULL ORDER BY item_id";
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                rows.Add(new ReferenceItemRow
                {
                    ItemId = reader.GetInt64(0),
                    Name = ReadString(reader, 1),
                    ItemType = ReadInt(reader, 2),
                    RequiredType = ReadInt(reader, 3),
                    RequiredClass = ReadInt(reader, 4),
                    RequiredGender = ReadInt(reader, 5),
                    Shape = ReadInt(reader, 6),
                    Weight = ReadInt(reader, 7),
                    Image = ReadInt(reader, 8),
                    Durability = ReadInt(reader, 9),
                    Price = ReadLong(reader, 10),
                    StackSize = ReadInt(reader, 11),
                    Light = ReadInt(reader, 12),
                    RequiredAmount = ReadInt(reader, 13),
                    Effect = ReadInt(reader, 14),
                    NeedIdentify = ReadInt(reader, 15),
                    Bind = ReadInt(reader, 16),
                    UniqueMode = ReadInt(reader, 17),
                    RandomStatsId = ReadInt(reader, 18),
                    Slots = ReadInt(reader, 19),
                    StartItem = ReadInt(reader, 20) != 0,
                    ClassBased = ReadInt(reader, 21) != 0,
                    LevelBased = ReadInt(reader, 22) != 0,
                    CanMine = ReadInt(reader, 23) != 0,
                    CanFastRun = ReadInt(reader, 24) != 0,
                    CanAwakening = ReadInt(reader, 25) != 0
                });
            }

            return rows;
        }

        private static Dictionary<long, Dictionary<int, int>> LoadStats(SqliteConnection connection)
        {
            var stats = new Dictionary<long, Dictionary<int, int>>();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT item_id, stat, stat_value FROM item_info_stats ORDER BY item_id, stat";
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                var itemId = reader.GetInt64(0);
                var stat = ReadInt(reader, 1);
                var value = ReadInt(reader, 2);
                if (!stats.TryGetValue(itemId, out var itemStats))
                {
                    itemStats = new Dictionary<int, int>();
                    stats.Add(itemId, itemStats);
                }

                itemStats[stat] = value;
            }

            return stats;
        }

        private static Dictionary<int, ReferenceRandomStatTemplate> LoadRandomStatTemplates(
            string referenceSqliteDatabasePath,
            ScriptNameNormalizationValidationResult result)
        {
            var templates = new Dictionary<int, ReferenceRandomStatTemplate>();
            var configPath = TryResolveRandomItemStatsPath(referenceSqliteDatabasePath);
            if (configPath == null || !File.Exists(configPath))
            {
                AddDefaultRandomStatTemplates(templates);

                result.Diagnostic("对照随机属性模板文件未找到，按默认 RandomItemStats 模板判断: empty=Item0, nonEmpty=Item1..Item7。");
                return templates;
            }

            var currentIndex = -1;
            var currentChanceKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var rawLine in File.ReadLines(configPath))
            {
                var line = rawLine.Trim();
                if (line.Length == 0 || line.StartsWith(";", StringComparison.Ordinal))
                {
                    continue;
                }

                if (line.StartsWith("[Item", StringComparison.OrdinalIgnoreCase) && line.EndsWith("]", StringComparison.Ordinal))
                {
                    CommitRandomStatTemplate(templates, currentIndex, currentChanceKeys);
                    var indexText = line.Substring(5, line.Length - 6);
                    currentIndex = int.TryParse(indexText, out var parsedIndex) ? parsedIndex : -1;
                    currentChanceKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    continue;
                }

                if (currentIndex < 0)
                {
                    continue;
                }

                var separator = line.IndexOf('=');
                if (separator <= 0)
                {
                    continue;
                }

                var key = line.Substring(0, separator).Trim();
                var valueText = line.Substring(separator + 1).Trim();
                if (key.Equals("MaxDuraChance", StringComparison.OrdinalIgnoreCase)
                    && int.TryParse(valueText, out var sentinelValue)
                    && sentinelValue == 255)
                {
                    currentIndex = -1;
                    currentChanceKeys.Clear();
                    break;
                }

                if (!IsRuntimeRandomChanceKey(key))
                {
                    continue;
                }

                if (int.TryParse(valueText, out var value) && value > 0)
                {
                    currentChanceKeys.Add(key);
                }
            }

            CommitRandomStatTemplate(templates, currentIndex, currentChanceKeys);
            return templates;
        }

        private static string TryResolveRandomItemStatsPath(string referenceSqliteDatabasePath)
        {
            if (string.IsNullOrWhiteSpace(referenceSqliteDatabasePath))
            {
                return null;
            }

            var dataDirectory = Path.GetDirectoryName(Path.GetFullPath(referenceSqliteDatabasePath));
            if (string.IsNullOrWhiteSpace(dataDirectory))
            {
                return null;
            }

            return Path.GetFullPath(Path.Combine(dataDirectory, "..", "Configs", "RandomItemStats.ini"));
        }

        private static bool IsRuntimeRandomChanceKey(string key)
        {
            return key.EndsWith("Chance", StringComparison.Ordinal)
                && !key.EndsWith("StatChance", StringComparison.Ordinal);
        }

        private static void AddDefaultRandomStatTemplates(Dictionary<int, ReferenceRandomStatTemplate> templates)
        {
            templates[0] = new ReferenceRandomStatTemplate(0, Array.Empty<string>());
            templates[1] = new ReferenceRandomStatTemplate(1, new[]
            {
                "MaxDuraChance",
                "MaxDcChance",
                "MaxMcChance",
                "MaxScChance",
                "AccuracyChance",
                "StrongChance",
                "AttackSpeedChance"
            });
            templates[2] = CreateDefaultFiveStatTemplate(2);
            templates[3] = CreateDefaultFiveStatTemplate(3);
            templates[4] = new ReferenceRandomStatTemplate(4, new[]
            {
                "MaxDuraChance",
                "MaxDcChance",
                "MaxMcChance",
                "MaxScChance",
                "AccuracyChance",
                "AgilityChance"
            });
            templates[5] = CreateDefaultFiveStatTemplate(5);
            templates[6] = CreateDefaultFiveStatTemplate(6);
            templates[7] = new ReferenceRandomStatTemplate(7, new[]
            {
                "MaxDuraChance",
                "MaxAcChance",
                "MaxMacChance",
                "MaxDcChance",
                "MaxMcChance",
                "MaxScChance",
                "AgilityChance"
            });
        }

        private static ReferenceRandomStatTemplate CreateDefaultFiveStatTemplate(int index)
        {
            return new ReferenceRandomStatTemplate(index, new[]
            {
                "MaxDuraChance",
                "MaxAcChance",
                "MaxMacChance",
                "MaxDcChance",
                "MaxMcChance",
                "MaxScChance"
            });
        }

        private static void CommitRandomStatTemplate(
            Dictionary<int, ReferenceRandomStatTemplate> templates,
            int index,
            IReadOnlyCollection<string> activeChanceKeys)
        {
            if (index >= 0)
            {
                templates[index] = new ReferenceRandomStatTemplate(index, activeChanceKeys);
            }
        }

        private static bool TryMapStdMode(ReferenceItemRow row, out int stdMode, out string note)
        {
            note = string.Empty;
            switch (row.ItemType)
            {
                case 0:
                    stdMode = 0;
                    return true;
                case 1:
                    stdMode = 5;
                    note = "武器默认映射为 StdMode=5，单双手差异需后续人工校验";
                    return true;
                case 2:
                    stdMode = row.RequiredGender == 2 || row.Name.Contains("(女)", StringComparison.Ordinal) ? 11 : 10;
                    return true;
                case 4:
                    stdMode = 15;
                    return true;
                case 5:
                    stdMode = 20;
                    note = "项链默认映射为 StdMode=20，特殊项链模式需后续人工校验";
                    return true;
                case 6:
                    stdMode = 26;
                    note = "手镯默认映射为 StdMode=26，特殊手镯模式需后续人工校验";
                    return true;
                case 7:
                    stdMode = 22;
                    note = "戒指默认映射为 StdMode=22，特殊戒指模式需后续人工校验";
                    return true;
                case 8:
                    stdMode = 25;
                    return true;
                case 9:
                    stdMode = 54;
                    return true;
                case 10:
                    stdMode = 52;
                    return true;
                case 11:
                    stdMode = 30;
                    note = "守护石按旧勋章/照明物槽位 StdMode=30 映射，服务端右手槽和属性重算已接入但客户端显示仍需回归";
                    return true;
                case 12:
                    stdMode = 30;
                    return true;
                case 13:
                    stdMode = 0;
                    return true;
                case 14:
                    stdMode = 43;
                    return true;
                case 15:
                    stdMode = 40;
                    return true;
                case 16:
                case 18:
                case 34:
                    stdMode = 42;
                    note = "材料/宝玉/任务物品默认映射为 StdMode=42，实际使用语义需后续人工校验";
                    return true;
                case 17:
                case 21:
                    stdMode = 3;
                    return true;
                case 20:
                    stdMode = 4;
                    return true;
                case 27:
                    stdMode = 0;
                    note = "坐骑食物/食物类按旧普通消耗品 StdMode=0 泛化映射，坐骑喂养语义当前不落库";
                    return true;
                case 28:
                case 29:
                case 30:
                case 31:
                case 32:
                case 33:
                    stdMode = 42;
                    note = "钓鱼相关物品按旧材料 StdMode=42 泛化映射，钓鱼槽位/器具语义当前不落库";
                    return true;
                case 35:
                case 36:
                case 37:
                case 38:
                case 39:
                case 40:
                case 41:
                case 42:
                case 43:
                case 44:
                case 45:
                case 46:
                    stdMode = 42;
                    note = "觉醒/灵物/外形/镶嵌/绝技等扩展物品按旧材料 StdMode=42 泛化映射，扩展系统语义当前不落库";
                    return true;
                default:
                    stdMode = 0;
                    return false;
            }
        }

        private static void AddRangeBlocker(List<string> blockers, long value, long min, long max, string name)
        {
            if (value < min || value > max)
            {
                blockers.Add(name + " 超出范围: " + value + " not in [" + min + "," + max + "]");
            }
        }

        private static string ReadString(SqliteDataReader reader, int index)
        {
            return reader.IsDBNull(index) ? string.Empty : reader.GetString(index);
        }

        private static int ReadInt(SqliteDataReader reader, int index)
        {
            return reader.IsDBNull(index) ? 0 : Convert.ToInt32(reader.GetValue(index));
        }

        private static long ReadLong(SqliteDataReader reader, int index)
        {
            return reader.IsDBNull(index) ? 0L : Convert.ToInt64(reader.GetValue(index));
        }

        private sealed class ReferenceStandardItemImportPlanDocument
        {
            public int SchemaVersion { get; set; }
            public string GeneratedAtUtc { get; set; }
            public string ReferenceSqliteDatabasePath { get; set; }
            public ReferenceStandardItemImportPlanSummary Summary { get; set; }
            public ReferenceStandardItemImportPlanEntry[] Entries { get; set; }
        }

        private sealed class ReferenceStandardItemImportPlanSummary
        {
            public int CurrentMissing { get; set; }
            public int ReferenceRows { get; set; }
            public int Evaluated { get; set; }
            public int InsertableCandidates { get; set; }
            public int Blocked { get; set; }
            public int Lossy { get; set; }
            public int ReferenceMissing { get; set; }
            public int NormalizedMatches { get; set; }
            public int UnsupportedTypes { get; set; }
            public int ClassGenderLossy { get; set; }
            public int StatLossy { get; set; }
            public int ClassGenderPreserved { get; set; }
            public int ExtendedStatItems { get; set; }
            public int ExtendedStatValues { get; set; }
            public int UnsupportedRuntimeStats { get; set; }
            public int BindRestrictedItems { get; set; }
            public int BindUnsupportedItems { get; set; }
            public int UniqueModeItems { get; set; }
            public int UniqueModeSupportedItems { get; set; }
            public int UniqueModeUnsupportedItems { get; set; }
            public int RandomStatsItems { get; set; }
            public int RandomStatsSupportedItems { get; set; }
            public int RandomStatsUnsupportedItems { get; set; }
            public int EmptyRandomStatsItems { get; set; }
            public int SlotItems { get; set; }
            public int StartItemMetadata { get; set; }
            public int ClassBasedMetadata { get; set; }
            public int LevelBasedMetadata { get; set; }
            public int CanMineMetadata { get; set; }
            public int CanFastRunMetadata { get; set; }
            public int CanAwakeningMetadata { get; set; }
        }

        private sealed class ReferenceStandardItemImportPlanEntry
        {
            public string Status { get; set; }
            public string ItemName { get; set; }
            public string ReferenceLookupName { get; set; }
            public int ReferenceCount { get; set; }
            public string[] Sources { get; set; }
            public string[] CandidateNames { get; set; }
            public long ReferenceItemId { get; set; }
            public string ReferenceItemName { get; set; }
            public bool NormalizedMatch { get; set; }
            public int ReferenceItemType { get; set; }
            public ReferenceStandardItemStdItemPreview StdItemPreview { get; set; }
            public ReferenceStandardItemExtMetaPreview ExtMetaPreview { get; set; }
            public Dictionary<int, int> ExtStatsPreview { get; set; }
            public string[] Warnings { get; set; }
            public string[] Blockers { get; set; }
        }

        private sealed class ReferenceStandardItemStdItemPreview
        {
            public string Name { get; set; }
            public int StdMode { get; set; }
            public int Shape { get; set; }
            public int UseItemShape { get; set; }
            public int Weight { get; set; }
            public int AniCount { get; set; }
            public int Source { get; set; }
            public int Reserved { get; set; }
            public int Looks { get; set; }
            public int DuraMax { get; set; }
            public int Ac { get; set; }
            public int Ac2 { get; set; }
            public int Mac { get; set; }
            public int Mac2 { get; set; }
            public int Dc { get; set; }
            public int Dc2 { get; set; }
            public int Mc { get; set; }
            public int Mc2 { get; set; }
            public int Sc { get; set; }
            public int Sc2 { get; set; }
            public int Need { get; set; }
            public int NeedLevel { get; set; }
            public int Price { get; set; }
        }

        private sealed class ReferenceStandardItemExtMetaPreview
        {
            public int ReferenceItemType { get; set; }
            public int ReferenceRequiredType { get; set; }
            public int ReferenceRequiredAmount { get; set; }
            public int RequiredClass { get; set; }
            public int RequiredGender { get; set; }
            public int BindMode { get; set; }
            public int UniqueMode { get; set; }
            public int RandomStatsId { get; set; }
            public int Slots { get; set; }
            public int StackSize { get; set; }
            public int ReferenceLight { get; set; }
            public int ReferenceEffect { get; set; }
            public bool StartItem { get; set; }
            public bool ClassBased { get; set; }
            public bool LevelBased { get; set; }
            public bool CanMine { get; set; }
            public bool CanFastRun { get; set; }
            public bool CanAwakening { get; set; }
        }

        private sealed class ReferenceItemCatalog
        {
            private readonly Dictionary<long, Dictionary<int, int>> _stats;
            private readonly Dictionary<int, ReferenceRandomStatTemplate> _randomStatTemplates;
            private readonly Dictionary<string, ReferenceItemRow> _exactRows;
            private readonly Dictionary<string, List<ReferenceItemRow>> _normalizedRows;

            public ReferenceItemCatalog(
                IReadOnlyList<ReferenceItemRow> rows,
                Dictionary<long, Dictionary<int, int>> stats,
                Dictionary<int, ReferenceRandomStatTemplate> randomStatTemplates)
            {
                Rows = rows ?? Array.Empty<ReferenceItemRow>();
                _stats = stats ?? new Dictionary<long, Dictionary<int, int>>();
                _randomStatTemplates = randomStatTemplates ?? new Dictionary<int, ReferenceRandomStatTemplate>();
                _exactRows = new Dictionary<string, ReferenceItemRow>(StringComparer.OrdinalIgnoreCase);
                _normalizedRows = new Dictionary<string, List<ReferenceItemRow>>(StringComparer.OrdinalIgnoreCase);

                foreach (var row in Rows)
                {
                    if (string.IsNullOrWhiteSpace(row.Name) || _exactRows.ContainsKey(row.Name))
                    {
                        continue;
                    }

                    _exactRows.Add(row.Name, row);
                    var normalized = ItemNameNormalizer.NormalizeForLookup(row.Name);
                    if (string.IsNullOrWhiteSpace(normalized))
                    {
                        continue;
                    }

                    if (!_normalizedRows.TryGetValue(normalized, out var normalizedRows))
                    {
                        normalizedRows = new List<ReferenceItemRow>();
                        _normalizedRows.Add(normalized, normalizedRows);
                    }

                    normalizedRows.Add(row);
                }
            }

            public IReadOnlyList<ReferenceItemRow> Rows { get; }
            public int Count => _exactRows.Count;

            public IReadOnlyDictionary<int, int> GetStats(long itemId)
            {
                return _stats.TryGetValue(itemId, out var stats)
                    ? stats
                    : new Dictionary<int, int>();
            }

            public bool IsRandomStatTemplateRuntimeEmpty(int randomStatsId)
            {
                return _randomStatTemplates.TryGetValue(randomStatsId, out var template) && template.IsRuntimeEmpty;
            }

            public ReferenceRandomStatTemplate GetRandomStatTemplate(int randomStatsId)
            {
                return _randomStatTemplates.TryGetValue(randomStatsId, out var template) ? template : null;
            }

            public bool TryResolve(
                string itemName,
                out ReferenceItemRow row,
                out bool normalizedMatch,
                out IReadOnlyList<string> candidates)
            {
                row = null;
                normalizedMatch = false;
                candidates = Array.Empty<string>();
                if (string.IsNullOrWhiteSpace(itemName))
                {
                    return false;
                }

                if (_exactRows.TryGetValue(itemName.Trim(), out row))
                {
                    return true;
                }

                var normalized = ItemNameNormalizer.NormalizeForLookup(itemName);
                if (string.IsNullOrWhiteSpace(normalized) ||
                    !_normalizedRows.TryGetValue(normalized, out var normalizedRows) ||
                    normalizedRows.Count == 0)
                {
                    return false;
                }

                candidates = normalizedRows.Select(item => item.Name).Take(16).ToArray();
                if (normalizedRows.Count != 1)
                {
                    return false;
                }

                row = normalizedRows[0];
                normalizedMatch = true;
                return true;
            }
        }

        private sealed class ReferenceRandomStatTemplate
        {
            private readonly IReadOnlyList<string> _activeChanceKeys;
            private readonly IReadOnlyList<string> _unsupportedRuntimeChanceKeys;

            public ReferenceRandomStatTemplate(int index, IEnumerable<string> activeChanceKeys)
            {
                Index = index;
                _activeChanceKeys = (activeChanceKeys ?? Array.Empty<string>())
                    .Where(key => !string.IsNullOrWhiteSpace(key))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(key => key, StringComparer.OrdinalIgnoreCase)
                    .ToArray();
                _unsupportedRuntimeChanceKeys = _activeChanceKeys
                    .Where(key => !RuntimeSupportedRandomStatChanceKeys.Contains(key))
                    .OrderBy(key => key, StringComparer.OrdinalIgnoreCase)
                    .ToArray();
            }

            public int Index { get; }

            public bool IsRuntimeEmpty => _activeChanceKeys.Count == 0;

            public IReadOnlyList<string> GetUnsupportedRuntimeChanceKeys()
            {
                return _unsupportedRuntimeChanceKeys;
            }
        }

        private sealed class ReferenceItemRow
        {
            public long ItemId { get; set; }
            public string Name { get; set; }
            public int ItemType { get; set; }
            public int RequiredType { get; set; }
            public int RequiredClass { get; set; }
            public int RequiredGender { get; set; }
            public int Shape { get; set; }
            public int Weight { get; set; }
            public int Image { get; set; }
            public int Durability { get; set; }
            public long Price { get; set; }
            public int StackSize { get; set; }
            public int Light { get; set; }
            public int RequiredAmount { get; set; }
            public int Effect { get; set; }
            public int NeedIdentify { get; set; }
            public int Bind { get; set; }
            public int UniqueMode { get; set; }
            public int RandomStatsId { get; set; }
            public int Slots { get; set; }
            public bool StartItem { get; set; }
            public bool ClassBased { get; set; }
            public bool LevelBased { get; set; }
            public bool CanMine { get; set; }
            public bool CanFastRun { get; set; }
            public bool CanAwakening { get; set; }
        }
    }
}
