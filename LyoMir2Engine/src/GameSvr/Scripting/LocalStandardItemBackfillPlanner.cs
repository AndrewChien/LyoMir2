using Microsoft.Data.Sqlite;
using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace GameSvr.Scripting
{
    internal static class LocalStandardItemBackfillPlanner
    {
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            WriteIndented = true
        };

        private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

        private static readonly IReadOnlyDictionary<string, LocalStandardItemBackfillDefinition> Definitions =
            CreateDefinitions();

        public static void Validate(
            IReadOnlyList<ReferenceStandardItemImportRequest> missingReferences,
            string currentSqliteDatabasePath,
            string planOutputPath,
            string sqlOutputPath,
            bool applySqlToCurrentDatabase,
            string backupDirectory,
            int maxDetails,
            ScriptNameNormalizationValidationResult result)
        {
            if (missingReferences == null || missingReferences.Count == 0)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(currentSqliteDatabasePath) || !File.Exists(currentSqliteDatabasePath))
            {
                result.Error("无法执行本地基础物品补库规划，当前 SQLite 基础库不存在: " + currentSqliteDatabasePath);
                return;
            }

            if (!TryLoadCurrentCatalog(currentSqliteDatabasePath, result, out var catalog))
            {
                return;
            }

            var shown = 0;
            var noDefinitionCount = 0;
            var alreadyPresentCount = 0;
            var templateMissingCount = 0;
            var candidateCount = 0;
            var entries = new List<LocalStandardItemBackfillPlanEntry>();

            foreach (var reference in missingReferences)
            {
                if (!Definitions.TryGetValue(reference.ItemName, out var definition))
                {
                    noDefinitionCount++;
                    entries.Add(CreateNoDefinitionEntry(reference));
                    continue;
                }

                if (catalog.TryResolve(reference.ItemName, out var existingCandidates))
                {
                    alreadyPresentCount++;
                    entries.Add(CreateAlreadyPresentEntry(reference, definition, existingCandidates));
                    AddPlanDiagnostic(
                        result,
                        maxDetails,
                        ref shown,
                        "本地补库跳过，当前库已可命中: item="
                        + reference.ItemName
                        + ", candidates="
                        + string.Join(",", existingCandidates.Take(8)));
                    continue;
                }

                var blockers = new List<string>();
                var warnings = new List<string>();
                var preview = CreatePreview(definition, catalog, blockers, warnings);
                if (blockers.Count > 0 || preview == null)
                {
                    templateMissingCount++;
                    entries.Add(CreateBlockedEntry(reference, definition, blockers, warnings));
                    AddPlanDiagnostic(
                        result,
                        maxDetails,
                        ref shown,
                        "本地补库阻断: item="
                        + reference.ItemName
                        + ", blockers="
                        + string.Join(";", blockers));
                    continue;
                }

                candidateCount++;
                entries.Add(CreateCandidateEntry(reference, definition, preview, warnings));
                AddPlanDiagnostic(
                    result,
                    maxDetails,
                    ref shown,
                    "本地补库候选: item="
                    + reference.ItemName
                    + ", category="
                    + definition.Category
                    + ", template="
                    + (definition.TemplateName ?? "none")
                    + ", stdMode="
                    + preview.StdMode
                    + ", looks="
                    + preview.Looks);
            }

            if (shown == maxDetails && missingReferences.Count > maxDetails)
            {
                result.Diagnostic("本地基础物品补库详情已省略，使用 --max-details 调整输出数量。");
            }

            var summary = new LocalStandardItemBackfillPlanSummary
            {
                CurrentMissing = missingReferences.Count,
                KnownDefinitions = Definitions.Count,
                InsertableCandidates = candidateCount,
                AlreadyPresent = alreadyPresentCount,
                MissingTemplate = templateMissingCount,
                NoDefinition = noDefinitionCount
            };

            result.Ok("本地基础物品补库 dry-run 完成: currentMissing="
                + summary.CurrentMissing
                + ", knownDefinitions="
                + summary.KnownDefinitions
                + ", insertableCandidates="
                + summary.InsertableCandidates
                + ", alreadyPresent="
                + summary.AlreadyPresent
                + ", missingTemplate="
                + summary.MissingTemplate
                + ", noDefinition="
                + summary.NoDefinition);

            WritePlanIfRequested(planOutputPath, currentSqliteDatabasePath, summary, entries, result);
            WriteSqlIfRequested(
                sqlOutputPath,
                currentSqliteDatabasePath,
                entries,
                applySqlToCurrentDatabase,
                backupDirectory,
                result);
        }

        private static IReadOnlyDictionary<string, LocalStandardItemBackfillDefinition> CreateDefinitions()
        {
            var definitions = new[]
            {
                LocalStandardItemBackfillDefinition.Explicit(
                    "月卡",
                    "运行期使用物品",
                    "月卡由 StdModeFunc11 充值逻辑、杂货铺售卖和登录 Hook 共同引用；这里只补齐基础物品名与使用入口承载。",
                    new LocalStandardItemPreview
                    {
                        Name = "月卡",
                        StdMode = 31,
                        Shape = 0,
                        Weight = 1,
                        AniCount = 11,
                        Source = 0,
                        Reserved = 0,
                        Looks = 0,
                        DuraMax = 1,
                        Ac = 0,
                        Ac2 = 0,
                        Mac = 0,
                        Mac2 = 0,
                        Dc = 0,
                        Dc2 = 0,
                        Mc = 0,
                        Mc2 = 0,
                        Sc = 0,
                        Sc2 = 0,
                        Need = 0,
                        NeedLevel = 0,
                        Price = 200
                    }),
                LocalStandardItemBackfillDefinition.TemplateCopy(
                    "HP强化水",
                    "旧掉落消耗品别名实物化",
                    "体力神水",
                    "旧掉落表使用 HP 强化水命名；当前运行库已有体力神水同类模板，本地补库复制模板字段并保留旧名。"),
                LocalStandardItemBackfillDefinition.TemplateCopy(
                    "MP强化水",
                    "旧掉落消耗品别名实物化",
                    "魔法力神水",
                    "旧掉落表使用 MP 强化水命名；当前运行库已有魔法力神水同类模板，本地补库复制模板字段并保留旧名。"),
                LocalStandardItemBackfillDefinition.TemplateCopy(
                    "疾风神水",
                    "旧掉落消耗品别名实物化",
                    "疾速神水",
                    "旧掉落表使用疾风神水命名；当前运行库已有疾速神水同类模板，本地补库复制模板字段并保留旧名。"),
                LocalStandardItemBackfillDefinition.TemplateCopy(
                    "道力神水",
                    "旧掉落消耗品别名实物化",
                    "精神神水",
                    "旧掉落表使用道力神水命名；当前运行库已有精神神水道术模板，本地补库复制模板字段并保留旧名。"),
                LocalStandardItemBackfillDefinition.TemplateCopy(
                    "回复文书",
                    "任务携带物品",
                    "秘方",
                    "任务 CarryItems 只要求基础物品名、背包格和重量承载；复制现有文书类任务物品模板。"),
                LocalStandardItemBackfillDefinition.TemplateCopy(
                    "菜谱",
                    "任务携带物品",
                    "秘方",
                    "任务 CarryItems 只要求基础物品名、背包格和重量承载；复制现有文书类任务物品模板。"),
                LocalStandardItemBackfillDefinition.TemplateCopy(
                    "潘夜史书",
                    "任务携带物品",
                    "秘方",
                    "任务 CarryItems/ItemTasks 只要求基础物品名、背包格和重量承载；复制现有文书类任务物品模板。"),
                LocalStandardItemBackfillDefinition.TemplateCopy(
                    "怪物血",
                    "任务携带物品",
                    "死亡之心",
                    "任务 CarryItems 只要求基础物品名、背包格和重量承载；复制现有怪物心脏类任务物品模板。"),
                LocalStandardItemBackfillDefinition.TemplateCopy(
                    "EvilHeart",
                    "任务掉落物品",
                    "死亡之心",
                    "英文任务 ItemTasks 只要求基础物品名、掉落和背包承载；复制现有怪物心脏类任务物品模板。"),
                LocalStandardItemBackfillDefinition.TemplateCopy(
                    "AncientScyther",
                    "任务掉落物品",
                    "旧斧子",
                    "英文任务 ItemTasks 只要求基础物品名、掉落和背包承载；复制现有旧武器类任务物品模板。"),
                LocalStandardItemBackfillDefinition.TemplateCopy(
                    "雪白的骷髅",
                    "任务掉落物品",
                    "骷髅头骨",
                    "任务 ItemTasks 只要求基础物品名、掉落和背包承载；复制现有骷髅材料类任务物品模板。"),
                LocalStandardItemBackfillDefinition.Explicit(
                    "BoxofHolyWater(1)",
                    "任务奖励物品",
                    "旧英文任务奖励只要求基础物品名、背包格和重量承载；不声明圣水箱使用逻辑已回归。",
                    CreateLocalMaterial("BoxofHolyWater(1)", looks: 119, price: 100)),
                LocalStandardItemBackfillDefinition.Explicit(
                    "BoxofHolyWater(3)",
                    "任务奖励物品",
                    "旧英文任务奖励只要求基础物品名、背包格和重量承载；不声明圣水箱使用逻辑已回归。",
                    CreateLocalMaterial("BoxofHolyWater(3)", looks: 119, price: 100)),
                LocalStandardItemBackfillDefinition.Explicit(
                    "圣水箱子",
                    "任务可选奖励物品",
                    "中文任务可选奖励只要求基础物品名、背包格和重量承载；不声明箱子开启逻辑已回归。",
                    CreateLocalMaterial("圣水箱子", looks: 1105, price: 100)),
                LocalStandardItemBackfillDefinition.Explicit(
                    "见习套装",
                    "任务携带物品",
                    "任务 CarryItems 只要求基础物品名、背包格和重量承载；不声明为可穿戴套装装备。",
                    CreateLocalMaterial("见习套装", looks: 1105, price: 100)),
                LocalStandardItemBackfillDefinition.Explicit(
                    "商品",
                    "NPC 商店占位物品",
                    "彩票 NPC 售卖的旧占位商品只补齐商店基础物品名，不声明彩票玩法完整回归。",
                    CreateLocalMaterial("商品", looks: 0, price: 50)),
                LocalStandardItemBackfillDefinition.TemplateCopy(
                    "RedMoonBow",
                    "任务可选奖励武器",
                    "杉木铁弓",
                    "旧任务 151 的弓手可选奖励只要求旧英文物品名、背包和武器基础承载；当前 CrystalDB 无精确同名物品，复制现有弓类模板，不声明赤月弓外观或职业手感已回归。"),
                LocalStandardItemBackfillDefinition.TemplateCopy(
                    "丝绸宝鞋",
                    "任务可选奖励鞋子",
                    "白金鞋",
                    "旧任务奖励只要求旧物品名和鞋子槽位基础承载；复制现有鞋子模板，不声明客户端外观或数值平衡已回归。"),
                LocalStandardItemBackfillDefinition.TemplateCopy(
                    "嗜血",
                    "旧掉落与装备回收武器",
                    "井中月",
                    "旧掉落和金刚石回收列表引用嗜血；当前 CrystalDB 无精确同名物品，复制同级回收武器模板，仅承接基础武器名与回收入口。"),
                LocalStandardItemBackfillDefinition.TemplateCopy(
                    "固魂靴",
                    "任务固定奖励靴子",
                    "光芒道靴",
                    "旧任务奖励只要求旧物品名和靴子槽位基础承载；复制现有道术靴子模板，不声明客户端外观或数值平衡已回归。"),
                LocalStandardItemBackfillDefinition.TemplateCopy(
                    "坚实盔甲",
                    "任务可选奖励盔甲",
                    "重盔甲(男)",
                    "旧任务奖励只要求旧物品名和基础盔甲承载；复制现有低阶盔甲模板，不声明男女外观拆分或客户端穿戴表现已回归。"),
                LocalStandardItemBackfillDefinition.TemplateCopy(
                    "幻魔头盔",
                    "任务固定奖励头盔",
                    "幻影头盔",
                    "旧任务奖励只要求旧物品名和头盔槽位基础承载；复制现有相近头盔模板，不声明幻魔套装表现已回归。"),
                LocalStandardItemBackfillDefinition.TemplateCopy(
                    "恶魔项链",
                    "任务可选奖励项链",
                    "恶魔铃铛",
                    "旧任务奖励只要求旧物品名和项链槽位基础承载；复制现有恶魔铃铛模板，不把旧名强制设为全局别名。"),
                LocalStandardItemBackfillDefinition.TemplateCopy(
                    "战神宝盔",
                    "任务可选奖励头盔",
                    "圣战头盔",
                    "旧任务奖励只要求旧物品名和战士头盔基础承载；复制现有圣战头盔模板，不声明宝盔外观或套装回归。"),
                LocalStandardItemBackfillDefinition.TemplateCopy(
                    "显微镜",
                    "任务可选奖励项链",
                    "放大镜",
                    "旧任务奖励只要求旧物品名和首饰基础承载；复制现有放大镜模板，不声明特殊观察功能。"),
                LocalStandardItemBackfillDefinition.TemplateCopy(
                    "法师之戒",
                    "任务可选奖励戒指",
                    "天之法神戒指",
                    "旧任务奖励只要求旧物品名和法师戒指基础承载；复制现有法神戒指模板，不声明套装或客户端显示回归。"),
                LocalStandardItemBackfillDefinition.TemplateCopy(
                    "潇湘笛",
                    "任务可选奖励项链",
                    "竹笛",
                    "旧任务奖励只要求旧物品名和首饰基础承载；复制现有竹笛模板，不声明特殊玩法。"),
                LocalStandardItemBackfillDefinition.TemplateCopy(
                    "火之法袍",
                    "任务可选奖励法袍",
                    "火龙魔衣(男)",
                    "旧任务奖励只要求旧物品名和法袍基础承载；复制现有火系法衣模板，不声明男女外观拆分或客户端穿戴表现已回归。"),
                LocalStandardItemBackfillDefinition.TemplateCopy(
                    "硬皮鞋",
                    "任务固定奖励鞋子",
                    "布鞋",
                    "旧任务奖励只要求旧物品名和鞋子槽位基础承载；复制现有低阶鞋子模板。"),
                LocalStandardItemBackfillDefinition.TemplateCopy(
                    "精密吊坠",
                    "任务固定奖励吊坠",
                    "蓝翡翠吊坠",
                    "旧任务奖励只要求旧物品名和吊坠基础承载；复制现有吊坠模板，不声明客户端图标已回归。"),
                LocalStandardItemBackfillDefinition.TemplateCopy(
                    "精锐双极刀",
                    "任务可选奖励武器",
                    "双极刀",
                    "旧任务奖励只要求旧物品名和武器基础承载；复制现有双极刀模板，不声明精锐外观或数值平衡已回归。"),
                LocalStandardItemBackfillDefinition.TemplateCopy(
                    "纯铜头盔",
                    "任务固定奖励头盔",
                    "青铜头盔",
                    "旧任务奖励只要求旧物品名和头盔槽位基础承载；复制现有青铜头盔模板。"),
                LocalStandardItemBackfillDefinition.TemplateCopy(
                    "罗刹",
                    "旧掉落武器",
                    "修罗刀",
                    "旧掉落表引用罗刹；当前 CrystalDB 无精确同名物品，复制现有刀类模板，只补齐掉落和背包承载。"),
                LocalStandardItemBackfillDefinition.TemplateCopy(
                    "落魄神兵",
                    "旧掉落与假人拾取武器",
                    "命运之刃",
                    "旧掉落表和假人拾取名单引用落魄神兵；当前 CrystalDB 无精确同名物品，复制现有武器模板，只补齐掉落、拾取和背包承载。"),
                LocalStandardItemBackfillDefinition.TemplateCopy(
                    "赤血魔刀",
                    "任务可选奖励武器",
                    "邪魔血刀",
                    "旧任务 151 的可选奖励只要求旧物品名和刀类基础承载；复制现有血刀模板，不声明赤月套装外观或手感已回归。"),
                LocalStandardItemBackfillDefinition.TemplateCopy(
                    "远古战甲",
                    "任务可选奖励盔甲",
                    "战神盔甲(男)",
                    "旧任务奖励只要求旧物品名和基础盔甲承载；复制现有战士盔甲模板，不声明男女外观拆分或客户端穿戴表现已回归。"),
                LocalStandardItemBackfillDefinition.TemplateCopy(
                    "钢扣带",
                    "任务固定奖励腰带",
                    "钢铁腰带",
                    "旧任务奖励只要求旧物品名和腰带槽位基础承载；复制现有钢铁腰带模板。"),
                LocalStandardItemBackfillDefinition.TemplateCopy(
                    "阴阳道袍",
                    "任务可选奖励道袍",
                    "阴阳圣衣(男)",
                    "旧任务奖励只要求旧物品名和道袍基础承载；复制现有阴阳圣衣模板，不声明男女外观拆分或客户端穿戴表现已回归。"),
                LocalStandardItemBackfillDefinition.TemplateCopy(
                    "降魔环",
                    "任务固定奖励戒指",
                    "太极环",
                    "旧任务奖励只要求旧物品名和戒指槽位基础承载；复制现有环类首饰模板。"),
                LocalStandardItemBackfillDefinition.TemplateCopy(
                    "青铜虎牙刀",
                    "任务可选奖励武器",
                    "虎牙刀",
                    "旧任务奖励只要求旧物品名和虎牙刀基础承载；复制现有虎牙刀模板，不复用全局别名以保留脚本原名。"),
                LocalStandardItemBackfillDefinition.TemplateCopy(
                    "黑铁之靴",
                    "任务固定奖励靴子",
                    "烈焰魔靴",
                    "旧任务奖励只要求旧物品名和靴子槽位基础承载；当前无黑铁靴精确数据，复制现有靴子模板。"),
                LocalStandardItemBackfillDefinition.TemplateCopy(
                    "黑铁刀",
                    "任务可选奖励武器",
                    "墨铁刀",
                    "旧任务奖励只要求旧物品名和刀类基础承载；复制现有墨铁刀模板。")
            };

            return definitions.ToDictionary(item => item.ItemName, item => item, StringComparer.OrdinalIgnoreCase);
        }

        private static LocalStandardItemPreview CreateLocalMaterial(string name, int looks, int price)
        {
            return new LocalStandardItemPreview
            {
                Name = name,
                StdMode = 42,
                Shape = 0,
                Weight = 1,
                AniCount = 0,
                Source = 0,
                Reserved = 0,
                Looks = looks,
                DuraMax = 0,
                Ac = 0,
                Ac2 = 0,
                Mac = 0,
                Mac2 = 0,
                Dc = 0,
                Dc2 = 0,
                Mc = 0,
                Mc2 = 0,
                Sc = 0,
                Sc2 = 0,
                Need = 0,
                NeedLevel = 0,
                Price = price
            };
        }

        private static LocalStandardItemPreview CreatePreview(
            LocalStandardItemBackfillDefinition definition,
            LocalStandardItemCatalog catalog,
            List<string> blockers,
            List<string> warnings)
        {
            if (definition.Preview != null)
            {
                return definition.Preview.CloneWithName(definition.ItemName);
            }

            if (string.IsNullOrWhiteSpace(definition.TemplateName))
            {
                blockers.Add("本地补库定义缺少显式字段或模板名。");
                return null;
            }

            if (!catalog.TryGetExact(definition.TemplateName, out var template))
            {
                blockers.Add("当前基础库缺少本地补库模板物品: " + definition.TemplateName);
                return null;
            }

            warnings.Add("复制当前基础库模板字段: " + definition.TemplateName);
            return template.CloneWithName(definition.ItemName);
        }

        private static LocalStandardItemBackfillPlanEntry CreateNoDefinitionEntry(
            ReferenceStandardItemImportRequest reference)
        {
            return new LocalStandardItemBackfillPlanEntry
            {
                Status = "noDefinition",
                ItemName = reference.ItemName,
                ReferenceCount = reference.Count,
                Sources = reference.Sources.ToArray(),
                Warnings = Array.Empty<string>(),
                Blockers = new[] { "本地白名单未定义该物品；需要对照真实数据资产或人工确认后再补库。" }
            };
        }

        private static LocalStandardItemBackfillPlanEntry CreateAlreadyPresentEntry(
            ReferenceStandardItemImportRequest reference,
            LocalStandardItemBackfillDefinition definition,
            IReadOnlyList<string> candidates)
        {
            return new LocalStandardItemBackfillPlanEntry
            {
                Status = "alreadyPresent",
                ItemName = reference.ItemName,
                ReferenceCount = reference.Count,
                Sources = reference.Sources.ToArray(),
                Category = definition.Category,
                TemplateName = definition.TemplateName,
                Note = definition.Note,
                CandidateNames = candidates.ToArray(),
                Warnings = Array.Empty<string>(),
                Blockers = Array.Empty<string>()
            };
        }

        private static LocalStandardItemBackfillPlanEntry CreateBlockedEntry(
            ReferenceStandardItemImportRequest reference,
            LocalStandardItemBackfillDefinition definition,
            IReadOnlyList<string> blockers,
            IReadOnlyList<string> warnings)
        {
            return new LocalStandardItemBackfillPlanEntry
            {
                Status = "blocked",
                ItemName = reference.ItemName,
                ReferenceCount = reference.Count,
                Sources = reference.Sources.ToArray(),
                Category = definition.Category,
                TemplateName = definition.TemplateName,
                Note = definition.Note,
                Warnings = warnings.ToArray(),
                Blockers = blockers.ToArray()
            };
        }

        private static LocalStandardItemBackfillPlanEntry CreateCandidateEntry(
            ReferenceStandardItemImportRequest reference,
            LocalStandardItemBackfillDefinition definition,
            LocalStandardItemPreview preview,
            IReadOnlyList<string> warnings)
        {
            return new LocalStandardItemBackfillPlanEntry
            {
                Status = "candidate",
                ItemName = reference.ItemName,
                ReferenceCount = reference.Count,
                Sources = reference.Sources.ToArray(),
                Category = definition.Category,
                TemplateName = definition.TemplateName,
                Note = definition.Note,
                StdItemPreview = preview,
                ExtMetaPreview = LocalStandardItemExtMetaPreview.Default(),
                Warnings = warnings.ToArray(),
                Blockers = Array.Empty<string>()
            };
        }

        private static void WritePlanIfRequested(
            string planOutputPath,
            string currentSqliteDatabasePath,
            LocalStandardItemBackfillPlanSummary summary,
            IReadOnlyList<LocalStandardItemBackfillPlanEntry> entries,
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

                var document = new LocalStandardItemBackfillPlanDocument
                {
                    SchemaVersion = 1,
                    GeneratedAtUtc = DateTimeOffset.UtcNow.ToString("O"),
                    CurrentSqliteDatabasePath = Path.GetFullPath(currentSqliteDatabasePath),
                    Summary = summary,
                    Entries = entries.ToArray()
                };
                File.WriteAllText(fullPath, JsonSerializer.Serialize(document, JsonOptions), Utf8NoBom);
                result.Ok("本地基础物品补库计划 JSON 已写入: entries="
                    + entries.Count
                    + ", path="
                    + fullPath);
            }
            catch (Exception ex)
            {
                result.Error("写入本地基础物品补库计划 JSON 失败: path="
                    + planOutputPath
                    + ", error="
                    + ex.Message);
            }
        }

        private static void WriteSqlIfRequested(
            string sqlOutputPath,
            string currentSqliteDatabasePath,
            IReadOnlyList<LocalStandardItemBackfillPlanEntry> entries,
            bool applySqlToCurrentDatabase,
            string backupDirectory,
            ScriptNameNormalizationValidationResult result)
        {
            if (string.IsNullOrWhiteSpace(sqlOutputPath) && !applySqlToCurrentDatabase)
            {
                return;
            }

            try
            {
                var candidates = entries
                    .Where(entry => string.Equals(entry.Status, "candidate", StringComparison.Ordinal))
                    .ToArray();
                if (candidates.Length == 0)
                {
                    result.Warn("本地基础物品补库 SQL 跳过：没有可写入候选。");
                    return;
                }

                var writesSqlFile = !string.IsNullOrWhiteSpace(sqlOutputPath);
                var fullPath = writesSqlFile
                    ? Path.GetFullPath(sqlOutputPath)
                    : Path.Combine(
                        Path.GetTempPath(),
                        "lyomir2-local-standard-item-backfill."
                        + Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture)
                        + ".sql");
                var directory = Path.GetDirectoryName(fullPath);
                if (!string.IsNullOrWhiteSpace(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var maxIdx = ReadLongScalar(currentSqliteDatabasePath, "SELECT COALESCE(MAX(Idx), 0) FROM TBL_StdItems");
                var beforeStdItems = ReadLongScalar(currentSqliteDatabasePath, "SELECT COUNT(*) FROM TBL_StdItems");
                var sql = BuildSqlScript(maxIdx, candidates);
                File.WriteAllText(fullPath, sql, Utf8NoBom);

                var validated = ValidateSqlScriptAgainstTemporaryCopy(
                    currentSqliteDatabasePath,
                    fullPath,
                    sql,
                    maxIdx,
                    beforeStdItems,
                    candidates.Length,
                    result);

                if (validated && writesSqlFile)
                {
                    result.Ok("本地基础物品补库 SQL 已写入并通过临时库执行校验: included="
                        + candidates.Length
                        + ", path="
                        + fullPath);
                }
                else if (validated)
                {
                    result.Ok("本地基础物品补库 SQL 已通过临时库执行校验: included="
                        + candidates.Length);
                }

                if (validated && applySqlToCurrentDatabase)
                {
                    ApplySqlToCurrentDatabase(
                        currentSqliteDatabasePath,
                        sql,
                        maxIdx,
                        beforeStdItems,
                        candidates,
                        backupDirectory,
                        result);
                }

                if (!writesSqlFile)
                {
                    TryDeleteFile(fullPath);
                }
            }
            catch (Exception ex)
            {
                result.Error("写入本地基础物品补库 SQL 失败: path="
                    + sqlOutputPath
                    + ", error="
                    + ex.Message);
            }
        }

        private static string BuildSqlScript(
            long maxIdx,
            IReadOnlyList<LocalStandardItemBackfillPlanEntry> candidates)
        {
            var builder = new StringBuilder();
            builder.AppendLine("-- LyoMir2 local standard item backfill");
            builder.AppendLine("-- GeneratedAtUtc=" + DateTimeOffset.UtcNow.ToString("O"));
            builder.AppendLine("BEGIN IMMEDIATE TRANSACTION;");

            for (var i = 0; i < candidates.Count; i++)
            {
                var nextIdx = maxIdx + i + 1;
                AppendStdItemInsert(builder, nextIdx, candidates[i]);
                AppendExtMetaInsert(builder, nextIdx);
            }

            builder.AppendLine("COMMIT;");
            return builder.ToString();
        }

        private static void AppendStdItemInsert(
            StringBuilder builder,
            long idx,
            LocalStandardItemBackfillPlanEntry entry)
        {
            var item = entry.StdItemPreview;
            builder.AppendLine();
            builder.AppendLine("-- item=" + entry.ItemName + ", category=" + entry.Category + ", refs=" + entry.ReferenceCount);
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

        private static void AppendExtMetaInsert(StringBuilder builder, long idx)
        {
            var meta = LocalStandardItemExtMetaPreview.Default();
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

        private static void ApplySqlToCurrentDatabase(
            string currentSqliteDatabasePath,
            string sql,
            long maxIdx,
            long beforeStdItems,
            IReadOnlyList<LocalStandardItemBackfillPlanEntry> candidates,
            string backupDirectory,
            ScriptNameNormalizationValidationResult result)
        {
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
                if (afterStdItems != beforeStdItems + candidates.Count ||
                    insertedStdItems != candidates.Count ||
                    insertedExtMeta != candidates.Count)
                {
                    result.Error("本地基础物品正式补库后计数不一致，请使用备份回滚: backup="
                        + backupPath
                        + ", expectedStdItems="
                        + candidates.Count
                        + ", insertedStdItems="
                        + insertedStdItems
                        + ", insertedExtMeta="
                        + insertedExtMeta);
                    return;
                }

                result.Ok("本地基础物品正式补库完成: inserted="
                    + candidates.Count
                    + ", backup="
                    + backupPath
                    + ", db="
                    + currentSqliteDatabasePath);
            }
            catch (Exception ex)
            {
                result.Error("本地基础物品正式补库失败；数据库备份保留在: "
                    + backupPath
                    + " error="
                    + ex.Message);
            }
        }

        private static bool ValidateSqlScriptAgainstTemporaryCopy(
            string currentSqliteDatabasePath,
            string sqlOutputPath,
            string sql,
            long maxIdx,
            long beforeStdItems,
            int expectedStdItems,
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
                    using var command = connection.CreateCommand();
                    command.CommandText = sql;
                    command.CommandTimeout = 60;
                    command.ExecuteNonQuery();
                }

                var afterStdItems = ReadLongScalar(tempPath, "SELECT COUNT(*) FROM TBL_StdItems");
                var insertedStdItems = ReadLongScalar(tempPath, "SELECT COUNT(*) FROM TBL_StdItems WHERE Idx > " + maxIdx.ToString(CultureInfo.InvariantCulture));
                var insertedExtMeta = ReadLongScalar(tempPath, "SELECT COUNT(*) FROM TBL_StdItemExtMeta WHERE Idx > " + maxIdx.ToString(CultureInfo.InvariantCulture));
                if (afterStdItems != beforeStdItems + expectedStdItems ||
                    insertedStdItems != expectedStdItems ||
                    insertedExtMeta != expectedStdItems)
                {
                    result.Error("本地基础物品补库 SQL 临时库校验计数不一致: expectedStdItems="
                        + expectedStdItems
                        + ", insertedStdItems="
                        + insertedStdItems
                        + ", insertedExtMeta="
                        + insertedExtMeta);
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                result.Error("本地基础物品补库 SQL 临时库执行失败: path="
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
                    Path.GetFileName(sourcePath) + ".pre-local-standard-item-backfill." + stamp + ".bak");
                File.Copy(sourcePath, backupPath, overwrite: false);
                TryCopyFile(sourcePath + "-wal", backupPath + "-wal");
                TryCopyFile(sourcePath + "-shm", backupPath + "-shm");
                result.Ok("本地补库前已备份当前 SQLite 基础库: " + backupPath);
                return backupPath;
            }
            catch (Exception ex)
            {
                result.Error("创建本地补库前 SQLite 备份失败: db="
                    + currentSqliteDatabasePath
                    + ", error="
                    + ex.Message);
                return string.Empty;
            }
        }

        private static bool TryLoadCurrentCatalog(
            string sqliteDatabasePath,
            ScriptNameNormalizationValidationResult result,
            out LocalStandardItemCatalog catalog)
        {
            catalog = null;
            try
            {
                var rows = new List<LocalStandardItemPreview>();
                var connectionString = new SqliteConnectionStringBuilder
                {
                    DataSource = sqliteDatabasePath,
                    Mode = SqliteOpenMode.ReadOnly,
                    Pooling = false
                }.ToString();
                using var connection = new SqliteConnection(connectionString);
                connection.Open();
                using var command = connection.CreateCommand();
                command.CommandText =
                    "SELECT Name, StdMode, Shape, Weight, AniCount, Source, Reserved, Looks, DuraMax, AC, AC2, MAC, MAC2, DC, DC2, MC, MC2, SC, SC2, Need, NeedLevel, Price " +
                    "FROM TBL_StdItems WHERE Name IS NOT NULL ORDER BY Idx";
                using var reader = command.ExecuteReader();
                while (reader.Read())
                {
                    var name = ReadString(reader, 0);
                    if (string.IsNullOrWhiteSpace(name))
                    {
                        continue;
                    }

                    rows.Add(new LocalStandardItemPreview
                    {
                        Name = name.Trim(),
                        StdMode = ReadInt(reader, 1),
                        Shape = ReadInt(reader, 2),
                        Weight = ReadInt(reader, 3),
                        AniCount = ReadInt(reader, 4),
                        Source = ReadInt(reader, 5),
                        Reserved = ReadInt(reader, 6),
                        Looks = ReadInt(reader, 7),
                        DuraMax = ReadInt(reader, 8),
                        Ac = ReadInt(reader, 9),
                        Ac2 = ReadInt(reader, 10),
                        Mac = ReadInt(reader, 11),
                        Mac2 = ReadInt(reader, 12),
                        Dc = ReadInt(reader, 13),
                        Dc2 = ReadInt(reader, 14),
                        Mc = ReadInt(reader, 15),
                        Mc2 = ReadInt(reader, 16),
                        Sc = ReadInt(reader, 17),
                        Sc2 = ReadInt(reader, 18),
                        Need = ReadInt(reader, 19),
                        NeedLevel = ReadInt(reader, 20),
                        Price = ReadInt(reader, 21)
                    });
                }

                catalog = new LocalStandardItemCatalog(rows);
                result.Ok("本地基础物品模板已加载: db=" + sqliteDatabasePath + ", count=" + catalog.Count);
                return true;
            }
            catch (Exception ex)
            {
                result.Error("读取本地基础物品模板失败: db=" + sqliteDatabasePath + " error=" + ex.Message);
                return false;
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

        private static string ReadString(SqliteDataReader reader, int index)
        {
            return reader.IsDBNull(index) ? string.Empty : reader.GetString(index);
        }

        private static int ReadInt(SqliteDataReader reader, int index)
        {
            return reader.IsDBNull(index) ? 0 : Convert.ToInt32(reader.GetValue(index), CultureInfo.InvariantCulture);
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

        private sealed class LocalStandardItemBackfillDefinition
        {
            public string ItemName { get; private set; }
            public string Category { get; private set; }
            public string TemplateName { get; private set; }
            public string Note { get; private set; }
            public LocalStandardItemPreview Preview { get; private set; }

            public static LocalStandardItemBackfillDefinition TemplateCopy(
                string itemName,
                string category,
                string templateName,
                string note)
            {
                return new LocalStandardItemBackfillDefinition
                {
                    ItemName = itemName,
                    Category = category,
                    TemplateName = templateName,
                    Note = note
                };
            }

            public static LocalStandardItemBackfillDefinition Explicit(
                string itemName,
                string category,
                string note,
                LocalStandardItemPreview preview)
            {
                return new LocalStandardItemBackfillDefinition
                {
                    ItemName = itemName,
                    Category = category,
                    Note = note,
                    Preview = preview
                };
            }
        }

        private sealed class LocalStandardItemCatalog
        {
            private readonly Dictionary<string, LocalStandardItemPreview> _exactRows;
            private readonly Dictionary<string, List<string>> _normalizedNames;

            public LocalStandardItemCatalog(IReadOnlyList<LocalStandardItemPreview> rows)
            {
                _exactRows = new Dictionary<string, LocalStandardItemPreview>(StringComparer.OrdinalIgnoreCase);
                _normalizedNames = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

                foreach (var row in rows ?? Array.Empty<LocalStandardItemPreview>())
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

                    if (!_normalizedNames.TryGetValue(normalized, out var names))
                    {
                        names = new List<string>();
                        _normalizedNames.Add(normalized, names);
                    }

                    names.Add(row.Name);
                }
            }

            public int Count => _exactRows.Count;

            public bool TryGetExact(string itemName, out LocalStandardItemPreview row)
            {
                row = null;
                return !string.IsNullOrWhiteSpace(itemName)
                    && _exactRows.TryGetValue(itemName.Trim(), out row);
            }

            public bool TryResolve(string itemName, out IReadOnlyList<string> candidates)
            {
                candidates = Array.Empty<string>();
                if (string.IsNullOrWhiteSpace(itemName))
                {
                    return false;
                }

                var trimmed = itemName.Trim();
                if (_exactRows.ContainsKey(trimmed))
                {
                    candidates = new[] { trimmed };
                    return true;
                }

                var normalized = ItemNameNormalizer.NormalizeForLookup(trimmed);
                if (string.IsNullOrWhiteSpace(normalized) ||
                    !_normalizedNames.TryGetValue(normalized, out var normalizedCandidates) ||
                    normalizedCandidates.Count == 0)
                {
                    return false;
                }

                candidates = normalizedCandidates.ToArray();
                return normalizedCandidates.Count == 1;
            }
        }

        private sealed class LocalStandardItemBackfillPlanDocument
        {
            public int SchemaVersion { get; set; }
            public string GeneratedAtUtc { get; set; }
            public string CurrentSqliteDatabasePath { get; set; }
            public LocalStandardItemBackfillPlanSummary Summary { get; set; }
            public LocalStandardItemBackfillPlanEntry[] Entries { get; set; }
        }

        private sealed class LocalStandardItemBackfillPlanSummary
        {
            public int CurrentMissing { get; set; }
            public int KnownDefinitions { get; set; }
            public int InsertableCandidates { get; set; }
            public int AlreadyPresent { get; set; }
            public int MissingTemplate { get; set; }
            public int NoDefinition { get; set; }
        }

        private sealed class LocalStandardItemBackfillPlanEntry
        {
            public string Status { get; set; }
            public string ItemName { get; set; }
            public int ReferenceCount { get; set; }
            public string[] Sources { get; set; }
            public string Category { get; set; }
            public string TemplateName { get; set; }
            public string Note { get; set; }
            public string[] CandidateNames { get; set; }
            public LocalStandardItemPreview StdItemPreview { get; set; }
            public LocalStandardItemExtMetaPreview ExtMetaPreview { get; set; }
            public string[] Warnings { get; set; }
            public string[] Blockers { get; set; }
        }

        private sealed class LocalStandardItemPreview
        {
            public string Name { get; set; }
            public int StdMode { get; set; }
            public int Shape { get; set; }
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

            public LocalStandardItemPreview CloneWithName(string name)
            {
                return new LocalStandardItemPreview
                {
                    Name = name,
                    StdMode = StdMode,
                    Shape = Shape,
                    Weight = Weight,
                    AniCount = AniCount,
                    Source = Source,
                    Reserved = Reserved,
                    Looks = Looks,
                    DuraMax = DuraMax,
                    Ac = Ac,
                    Ac2 = Ac2,
                    Mac = Mac,
                    Mac2 = Mac2,
                    Dc = Dc,
                    Dc2 = Dc2,
                    Mc = Mc,
                    Mc2 = Mc2,
                    Sc = Sc,
                    Sc2 = Sc2,
                    Need = Need,
                    NeedLevel = NeedLevel,
                    Price = Price
                };
            }
        }

        private sealed class LocalStandardItemExtMetaPreview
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

            public static LocalStandardItemExtMetaPreview Default()
            {
                return new LocalStandardItemExtMetaPreview
                {
                    ReferenceItemType = 0,
                    ReferenceRequiredType = -1,
                    ReferenceRequiredAmount = 0,
                    RequiredClass = 31,
                    RequiredGender = 3,
                    BindMode = 0,
                    UniqueMode = 0,
                    RandomStatsId = 255,
                    Slots = 0,
                    StackSize = 1,
                    ReferenceLight = 0,
                    ReferenceEffect = 0,
                    StartItem = false,
                    ClassBased = false,
                    LevelBased = false,
                    CanMine = false,
                    CanFastRun = false,
                    CanAwakening = false
                };
            }
        }
    }
}
