using System.Globalization;
using System.Text;
using SystemModule;
using SystemModule.Common;

namespace GameSvr.Scripting
{
    public sealed class AutoLoginEntry
    {
        public string CharacterName { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
    }

    public sealed class CheckItemRule
    {
        public string ItemName { get; set; } = string.Empty;
        public int ItemIndex { get; set; }
        public bool[] Flags { get; set; } = Array.Empty<bool>();

        public bool GetFlag(int oneBasedIndex)
        {
            var index = oneBasedIndex - 1;
            return index >= 0 && index < Flags.Length && Flags[index];
        }
    }

    public sealed class BotAutoWearEquipmentRule
    {
        public int Job { get; set; }
        public string ItemName { get; set; } = string.Empty;
        public int Weight { get; set; }
    }

    public sealed class PickItemRuntimeRule
    {
        public string ItemName { get; set; } = string.Empty;
        public int RuleValue { get; set; }
        public bool LeaderOnly => (RuleValue & 1) != 0;
        public bool DenyBatchPickup => (RuleValue & 2) != 0;
    }

    public sealed class EnvirRuntimeDataLoadResult
    {
        private readonly List<string> _errors = new List<string>();
        private readonly List<string> _warnings = new List<string>();

        public int AutoLoginCount { get; set; }
        public int BotNoAttackCount { get; set; }
        public int BotAutoWearEquipmentCount { get; set; }
        public int CheckItemCount { get; set; }
        public int PickItemRuleCount { get; set; }
        public int PetPickItemCount { get; set; }
        public int GuildRankNameFilterCount { get; set; }
        public int ShopNameFilterCount { get; set; }
        public int HintItemCount { get; set; }
        public int OprateOnDiskCommandCount { get; set; }
        public int DummyNameCount { get; set; }
        public int DummyHeroNameCount { get; set; }
        public IReadOnlyList<string> Errors => _errors;
        public IReadOnlyList<string> Warnings => _warnings;
        public bool Success => _errors.Count == 0;

        public void AddError(string message)
        {
            if (!string.IsNullOrWhiteSpace(message))
            {
                _errors.Add(message);
            }
        }

        public void AddWarning(string message)
        {
            if (!string.IsNullOrWhiteSpace(message))
            {
                _warnings.Add(message);
            }
        }

        public string GetSummary()
        {
            var builder = new StringBuilder();
            builder.Append("AutoLogin=").Append(AutoLoginCount)
                .Append(", BotNoAttack=").Append(BotNoAttackCount)
                .Append(", BotAutoWear=").Append(BotAutoWearEquipmentCount)
                .Append(", CheckItem=").Append(CheckItemCount)
                .Append(", PickItemRule=").Append(PickItemRuleCount)
                .Append(", PetPickItem=").Append(PetPickItemCount)
                .Append(", GuildRankNameFilter=").Append(GuildRankNameFilterCount)
                .Append(", ShopNameFilter=").Append(ShopNameFilterCount)
                .Append(", HintItem=").Append(HintItemCount)
                .Append(", OprateOnDiskCmd=").Append(OprateOnDiskCommandCount)
                .Append(", DummyName=").Append(DummyNameCount)
                .Append(", DummyHeroName=").Append(DummyHeroNameCount);
            if (_errors.Count > 0)
            {
                builder.Append(", errors=").Append(string.Join(" | ", _errors));
            }
            if (_warnings.Count > 0)
            {
                builder.Append(", warnings=").Append(string.Join(" | ", _warnings));
            }

            return builder.ToString();
        }
    }

    public static class EnvirRuntimeDataService
    {
        public const int CheckItemBind48HourFlagIndex = 18;
        private static readonly object DummyNameLock = new object();

        public static EnvirRuntimeDataLoadResult LoadFromEnvir()
        {
            var result = new EnvirRuntimeDataLoadResult();

            var autoLogins = new List<AutoLoginEntry>();
            var botNoAttack = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var botAutoWear = new List<BotAutoWearEquipmentRule>();
            var checkItems = new Dictionary<string, CheckItemRule>(StringComparer.OrdinalIgnoreCase);
            var pickItemRules = new Dictionary<string, PickItemRuntimeRule>(StringComparer.OrdinalIgnoreCase);
            var petPickItems = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var guildRankFilters = new List<string>();
            var shopNameFilters = new List<string>();
            var hintItems = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var oprateOnDiskCommands = new HashSet<int>();
            var dummyNames = new List<string>();
            var dummyHeroNames = new List<string>();

            LoadAutoLogin(ResolveEnvirFile("AutoLogin.txt"), autoLogins, result);
            LoadBotNoAttackList(ResolveEnvirFile("BotNoAttackList.txt"), botNoAttack, result);
            LoadBotAutoWearEquipments(ResolveEnvirFile("BotAutoWearEquipments.txt"), botAutoWear, result);
            LoadCheckItemList(ResolveEnvirFile("CheckItemList.txt"), checkItems, result);
            LoadPickItemRule(ResolveEnvirFile("PickItemRule.txt"), pickItemRules, result);
            LoadPetPickItem(ResolveEnvirFile("PetPickItem.txt"), petPickItems, result);
            LoadSimpleNameList(ResolveEnvirFile("GuildRankNameFilter.txt"), guildRankFilters, result, "GuildRankNameFilter.txt");
            LoadSimpleNameList(ResolveEnvirFile("ShopNameFilter.txt"), shopNameFilters, result, "ShopNameFilter.txt");
            LoadSimpleNameSet(ResolveEnvirFile("HintItemList.txt"), hintItems, result, "HintItemList.txt");
            LoadOprateOnDiskCmd(ResolveEnvirFile("OprateOnDiskCmd.txt"), oprateOnDiskCommands, result);
            LoadSimpleNameList(ResolveEnvirFile("DummyNameList.txt"), dummyNames, result, "DummyNameList.txt");
            LoadSimpleNameList(ResolveEnvirFile("DummyHeroNameList.txt"), dummyHeroNames, result, "DummyHeroNameList.txt");

            M2Share.g_AutoLoginList = autoLogins;
            M2Share.g_BotNoAttackList = botNoAttack;
            M2Share.g_BotAutoWearEquipmentRules = botAutoWear;
            M2Share.g_CheckItemList = checkItems;
            M2Share.g_PickItemRuleList = pickItemRules;
            M2Share.g_PetPickItemList = petPickItems;
            M2Share.g_GuildRankNameFilterList = guildRankFilters;
            M2Share.g_ShopNameFilterList = shopNameFilters;
            M2Share.g_HintItemList = hintItems;
            M2Share.g_OprateOnDiskCmdList = oprateOnDiskCommands;
            M2Share.g_DummyNameList = dummyNames;
            M2Share.g_DummyHeroNameList = dummyHeroNames;
            M2Share.g_DummyNameIndex = 0;
            M2Share.g_DummyHeroNameIndex = 0;

            result.AutoLoginCount = autoLogins.Count;
            result.BotNoAttackCount = botNoAttack.Count;
            result.BotAutoWearEquipmentCount = botAutoWear.Count;
            result.CheckItemCount = checkItems.Count;
            result.PickItemRuleCount = pickItemRules.Count;
            result.PetPickItemCount = petPickItems.Count;
            result.GuildRankNameFilterCount = guildRankFilters.Count;
            result.ShopNameFilterCount = shopNameFilters.Count;
            result.HintItemCount = hintItems.Count;
            result.OprateOnDiskCommandCount = oprateOnDiskCommands.Count;
            result.DummyNameCount = dummyNames.Count;
            result.DummyHeroNameCount = dummyHeroNames.Count;
            return result;
        }

        public static string GetDummyName(int listType, int getType, bool removeUsed)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(DummyNameLock, 33, "GameSvr/Scripting/EnvirRuntimeDataService.cs :: DummyNameLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    var source = listType == 1 ? M2Share.g_DummyHeroNameList : M2Share.g_DummyNameList;
                    if (source == null || source.Count == 0)
                    {
                        return string.Empty;
                    }

                    var usedNames = BuildUsedDummyNameSet();
                    var availableIndices = new List<int>();
                    for (var i = 0; i < source.Count; i++)
                    {
                        var name = (source[i] ?? string.Empty).Trim();
                        if (name.Length > 0 && !usedNames.Contains(name))
                        {
                            availableIndices.Add(i);
                        }
                    }

                    if (availableIndices.Count == 0)
                    {
                        return string.Empty;
                    }

                    int sourceIndex;
                    if (getType == 1)
                    {
                        M2Share.RandomNumber ??= RandomNumber.GetInstance();
                        sourceIndex = availableIndices[M2Share.RandomNumber.Random(availableIndices.Count)];
                    }
                    else if (listType == 1)
                    {
                        sourceIndex = GetSequentialDummyNameIndex(availableIndices, M2Share.g_DummyHeroNameIndex);
                        M2Share.g_DummyHeroNameIndex = sourceIndex + 1;
                    }
                    else
                    {
                        sourceIndex = GetSequentialDummyNameIndex(availableIndices, M2Share.g_DummyNameIndex);
                        M2Share.g_DummyNameIndex = sourceIndex + 1;
                    }

                    var result = (source[sourceIndex] ?? string.Empty).Trim();
                    if (removeUsed)
                    {
                        source.RemoveAt(sourceIndex);
                    }

                    return result;
                }
            }
        }

        public static void SetDummyHeroName(string heroName)
        {
            M2Share.g_DummyHeroName = (heroName ?? string.Empty).Trim();
        }

        private static HashSet<string> BuildUsedDummyNameSet()
        {
            var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var userEngine = M2Share.UserEngine;
            if (userEngine == null)
            {
                return result;
            }

            foreach (var name in userEngine.SnapshotQueuedAICharacterNames())
            {
                AddUsedDummyName(result, name);
            }

            foreach (var name in userEngine.SnapshotActiveAICharacterNames())
            {
                AddUsedDummyName(result, name);
            }

            return result;
        }

        private static void AddUsedDummyName(ISet<string> target, string name)
        {
            var normalized = (name ?? string.Empty).Trim();
            if (normalized.Length > 0)
            {
                target.Add(normalized);
            }
        }

        private static int GetSequentialDummyNameIndex(IReadOnlyList<int> availableIndices, int startIndex)
        {
            if (availableIndices == null || availableIndices.Count == 0)
            {
                return -1;
            }

            for (var i = 0; i < availableIndices.Count; i++)
            {
                if (availableIndices[i] >= startIndex)
                {
                    return availableIndices[i];
                }
            }

            return availableIndices[0];
        }

        public static bool IsBotNoAttackTarget(TBaseObject target)
        {
            if (target == null || M2Share.g_BotNoAttackList == null || M2Share.g_BotNoAttackList.Count == 0)
            {
                return false;
            }

            var name = (target.m_sCharName ?? string.Empty).Trim();
            return name.Length > 0 && M2Share.g_BotNoAttackList.Contains(name);
        }

        public static bool TryGetBotAutoWearWeight(int job, string itemName, out int weight)
        {
            weight = 0;
            if (job < 0
                || string.IsNullOrWhiteSpace(itemName)
                || M2Share.g_BotAutoWearEquipmentRules == null
                || M2Share.g_BotAutoWearEquipmentRules.Count == 0)
            {
                return false;
            }

            var normalized = itemName.Trim();
            for (var i = 0; i < M2Share.g_BotAutoWearEquipmentRules.Count; i++)
            {
                var rule = M2Share.g_BotAutoWearEquipmentRules[i];
                if (rule != null
                    && rule.Job == job
                    && string.Equals(rule.ItemName, normalized, StringComparison.OrdinalIgnoreCase))
                {
                    weight = rule.Weight;
                    return true;
                }
            }

            return false;
        }

        public static bool CanRobotPickItem(TPlayObject player, string itemName, bool isBatchPickup = false)
        {
            if (string.IsNullOrWhiteSpace(itemName))
            {
                return true;
            }

            var normalized = itemName.Trim();
            var dummyPickList = M2Share.g_DummyPickItemList;
            if (M2Share.g_DummyPickItemAllowListOnly)
            {
                if (dummyPickList == null
                    || dummyPickList.Count == 0
                    || !dummyPickList.Contains(normalized))
                {
                    return false;
                }
            }
            else if (dummyPickList != null
                && dummyPickList.Count > 0
                && dummyPickList.Contains(normalized))
            {
                return true;
            }

            if (M2Share.g_PickItemRuleList == null
                || M2Share.g_PickItemRuleList.Count == 0
                || !M2Share.g_PickItemRuleList.TryGetValue(normalized, out var rule)
                || rule == null)
            {
                return true;
            }

            if (isBatchPickup && rule.DenyBatchPickup)
            {
                return false;
            }

            if (rule.LeaderOnly && !IsGroupLeaderOrSolo(player))
            {
                return false;
            }

            return true;
        }

        public static bool TryLoadDummyPickItemFile(
            string fileName,
            bool allowListOnly,
            out string resolvedFileName,
            out string errorMessage)
        {
            resolvedFileName = ResolveScriptDataFile(fileName);
            errorMessage = string.Empty;

            if (string.IsNullOrWhiteSpace(fileName))
            {
                errorMessage = "假人拾取列表文件名为空。";
                return false;
            }

            if (!File.Exists(resolvedFileName))
            {
                errorMessage = "假人拾取列表文件不存在: " + resolvedFileName;
                return false;
            }

            ConfigTextEncodingInfo encoding;
            try
            {
                encoding = ConfigTextEncoding.DetectFile(resolvedFileName);
            }
            catch (Exception ex)
            {
                errorMessage = "假人拾取列表编码探测失败: " + ex.Message;
                return false;
            }

            var itemNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using var reader = ConfigTextEncoding.OpenReader(resolvedFileName, encoding);
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    var text = StripInlineComment(line, "//").Trim();
                    if (text.Length == 0
                        || text.StartsWith(";", StringComparison.Ordinal)
                        || text.StartsWith("#", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    itemNames.Add(text);
                }
            }
            catch (Exception ex)
            {
                errorMessage = "假人拾取列表读取失败: " + ex.Message;
                return false;
            }

            M2Share.g_DummyPickItemList = itemNames;
            M2Share.g_DummyPickItemAllowListOnly = allowListOnly;
            return true;
        }

        public static bool IsPetPickItemAllowed(string itemName)
        {
            return string.IsNullOrWhiteSpace(itemName)
                || M2Share.g_PetPickItemList == null
                || M2Share.g_PetPickItemList.Count == 0
                || M2Share.g_PetPickItemList.Contains(itemName.Trim());
        }

        public static bool GetCheckItemFlag(int flagIndex, string itemName)
        {
            if (flagIndex <= 0
                || string.IsNullOrWhiteSpace(itemName)
                || M2Share.g_CheckItemList == null
                || M2Share.g_CheckItemList.Count == 0)
            {
                return false;
            }

            return M2Share.g_CheckItemList.TryGetValue(itemName.Trim(), out var rule) && rule.GetFlag(flagIndex);
        }

        private static bool IsGroupLeaderOrSolo(TPlayObject player)
        {
            return player == null || player.m_GroupOwner == null || ReferenceEquals(player.m_GroupOwner, player);
        }

        public static bool ContainsGuildRankNameFilter(string rankName, out string matchedFilter)
        {
            matchedFilter = string.Empty;
            if (string.IsNullOrWhiteSpace(rankName)
                || M2Share.g_GuildRankNameFilterList == null
                || M2Share.g_GuildRankNameFilterList.Count == 0)
            {
                return false;
            }

            for (var i = 0; i < M2Share.g_GuildRankNameFilterList.Count; i++)
            {
                var filter = M2Share.g_GuildRankNameFilterList[i];
                if (!string.IsNullOrWhiteSpace(filter)
                    && rankName.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    matchedFilter = filter;
                    return true;
                }
            }

            return false;
        }

        public static bool ContainsShopNameFilter(string shopName, out string matchedFilter)
        {
            matchedFilter = string.Empty;
            if (string.IsNullOrWhiteSpace(shopName)
                || M2Share.g_ShopNameFilterList == null
                || M2Share.g_ShopNameFilterList.Count == 0)
            {
                return false;
            }

            for (var i = 0; i < M2Share.g_ShopNameFilterList.Count; i++)
            {
                var filter = M2Share.g_ShopNameFilterList[i];
                if (!string.IsNullOrWhiteSpace(filter)
                    && shopName.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    matchedFilter = filter;
                    return true;
                }
            }

            return false;
        }

        public static bool IsHintItem(string itemName)
        {
            return !string.IsNullOrWhiteSpace(itemName)
                && M2Share.g_HintItemList != null
                && M2Share.g_HintItemList.Contains(itemName.Trim());
        }

        public static bool IsOprateOnDiskCommandAllowed(int commandCode)
        {
            return M2Share.g_OprateOnDiskCmdList != null && M2Share.g_OprateOnDiskCmdList.Contains(commandCode);
        }

        private static void LoadAutoLogin(string fileName, IList<AutoLoginEntry> target, EnvirRuntimeDataLoadResult result)
        {
            foreach (var line in ReadDataLines(fileName, result, "AutoLogin.txt"))
            {
                var parts = SplitByWhitespace(line.Text, 2);
                if (parts.Length == 0 || string.IsNullOrWhiteSpace(parts[0]))
                {
                    continue;
                }

                target.Add(new AutoLoginEntry
                {
                    CharacterName = parts[0].Trim(),
                    DisplayName = parts.Length > 1 ? parts[1].Trim() : string.Empty
                });
            }
        }

        private static void LoadBotNoAttackList(string fileName, ISet<string> target, EnvirRuntimeDataLoadResult result)
        {
            foreach (var line in ReadDataLines(fileName, result, "BotNoAttackList.txt"))
            {
                var parts = SplitByWhitespace(line.Text, 3);
                if (parts.Length == 0 || string.IsNullOrWhiteSpace(parts[0]))
                {
                    continue;
                }

                var option = 1;
                if (parts.Length > 1
                    && !int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out option))
                {
                    result.AddWarning("BotNoAttackList.txt 第 " + line.LineNumber.ToString(CultureInfo.InvariantCulture) + " 行选项非法，已按 1 处理。");
                    option = 1;
                }

                if (option == 1)
                {
                    target.Add(parts[0].Trim());
                }
            }
        }

        private static void LoadBotAutoWearEquipments(string fileName, IList<BotAutoWearEquipmentRule> target, EnvirRuntimeDataLoadResult result)
        {
            foreach (var line in ReadDataLines(fileName, result, "BotAutoWearEquipments.txt"))
            {
                var text = StripInlineComment(line.Text, "//").Trim();
                if (text.Length == 0)
                {
                    continue;
                }

                var parts = SplitByWhitespace(text, 3);
                if (parts.Length < 3)
                {
                    result.AddWarning("BotAutoWearEquipments.txt 第 " + line.LineNumber.ToString(CultureInfo.InvariantCulture) + " 行字段不足，已跳过。");
                    continue;
                }

                if (!int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var job)
                    || job < 0
                    || job > 2)
                {
                    result.AddWarning("BotAutoWearEquipments.txt 第 " + line.LineNumber.ToString(CultureInfo.InvariantCulture) + " 行职业非法，已跳过。");
                    continue;
                }

                var itemName = parts[1].Trim();
                if (itemName.Length == 0)
                {
                    result.AddWarning("BotAutoWearEquipments.txt 第 " + line.LineNumber.ToString(CultureInfo.InvariantCulture) + " 行物品名为空，已跳过。");
                    continue;
                }

                if (!int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var weight)
                    || weight <= 0)
                {
                    result.AddWarning("BotAutoWearEquipments.txt 第 " + line.LineNumber.ToString(CultureInfo.InvariantCulture) + " 行权重非法，已跳过。");
                    continue;
                }

                target.Add(new BotAutoWearEquipmentRule
                {
                    Job = job,
                    ItemName = itemName,
                    Weight = weight
                });
            }
        }

        private static void LoadCheckItemList(string fileName, IDictionary<string, CheckItemRule> target, EnvirRuntimeDataLoadResult result)
        {
            foreach (var line in ReadDataLines(fileName, result, "CheckItemList.txt"))
            {
                var parts = line.Text.Split(new[] { '\t' }, StringSplitOptions.None);
                if (parts.Length < 3)
                {
                    result.AddWarning("CheckItemList.txt 第 " + line.LineNumber.ToString(CultureInfo.InvariantCulture) + " 行字段不足，已跳过。");
                    continue;
                }

                var itemName = (parts[0] ?? string.Empty).Trim();
                if (itemName.Length == 0)
                {
                    result.AddWarning("CheckItemList.txt 第 " + line.LineNumber.ToString(CultureInfo.InvariantCulture) + " 行物品名为空，已跳过。");
                    continue;
                }

                if (!int.TryParse((parts[1] ?? string.Empty).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var itemIndex))
                {
                    result.AddWarning("CheckItemList.txt 第 " + line.LineNumber.ToString(CultureInfo.InvariantCulture) + " 行物品序号非法，已按 -1 处理。");
                    itemIndex = -1;
                }

                var flags = new bool[parts.Length - 2];
                for (var i = 2; i < parts.Length; i++)
                {
                    flags[i - 2] = ParseBoolean(parts[i]);
                }

                target[itemName] = new CheckItemRule
                {
                    ItemName = itemName,
                    ItemIndex = itemIndex,
                    Flags = flags
                };
            }
        }

        private static void LoadPickItemRule(string fileName, IDictionary<string, PickItemRuntimeRule> target, EnvirRuntimeDataLoadResult result)
        {
            foreach (var line in ReadDataLines(fileName, result, "PickItemRule.txt"))
            {
                var text = StripInlineComment(line.Text, "//").Trim();
                if (text.Length == 0)
                {
                    continue;
                }

                var parts = SplitByWhitespace(text, 3);
                if (parts.Length < 2)
                {
                    result.AddWarning("PickItemRule.txt 第 " + line.LineNumber.ToString(CultureInfo.InvariantCulture) + " 行字段不足，已跳过。");
                    continue;
                }

                var itemName = parts[0].Trim();
                if (itemName.Length == 0)
                {
                    result.AddWarning("PickItemRule.txt 第 " + line.LineNumber.ToString(CultureInfo.InvariantCulture) + " 行物品名为空，已跳过。");
                    continue;
                }

                if (!int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var ruleValue)
                    || ruleValue < 0)
                {
                    result.AddWarning("PickItemRule.txt 第 " + line.LineNumber.ToString(CultureInfo.InvariantCulture) + " 行规则值非法，已跳过。");
                    continue;
                }

                target[itemName] = new PickItemRuntimeRule
                {
                    ItemName = itemName,
                    RuleValue = ruleValue
                };
            }
        }

        private static void LoadPetPickItem(string fileName, ISet<string> target, EnvirRuntimeDataLoadResult result)
        {
            foreach (var line in ReadDataLines(fileName, result, "PetPickItem.txt"))
            {
                var text = StripInlineComment(line.Text, "//").Trim();
                if (text.Length == 0)
                {
                    continue;
                }

                var parts = SplitByWhitespace(text, 2);
                if (parts.Length > 0 && !string.IsNullOrWhiteSpace(parts[0]))
                {
                    target.Add(parts[0].Trim());
                }
            }
        }

        private static void LoadSimpleNameList(
            string fileName,
            IList<string> target,
            EnvirRuntimeDataLoadResult result,
            string logicalName)
        {
            foreach (var line in ReadDataLines(fileName, result, logicalName))
            {
                var value = line.Text.Trim();
                if (value.Length > 0)
                {
                    target.Add(value);
                }
            }
        }

        private static void LoadSimpleNameSet(
            string fileName,
            ISet<string> target,
            EnvirRuntimeDataLoadResult result,
            string logicalName)
        {
            foreach (var line in ReadDataLines(fileName, result, logicalName))
            {
                var value = line.Text.Trim();
                if (value.Length > 0)
                {
                    target.Add(value);
                }
            }
        }

        private static void LoadOprateOnDiskCmd(string fileName, ISet<int> target, EnvirRuntimeDataLoadResult result)
        {
            foreach (var line in ReadDataLines(fileName, result, "OprateOnDiskCmd.txt"))
            {
                var text = StripInlineComment(line.Text, "//").Trim();
                if (text.Length == 0)
                {
                    continue;
                }

                var parts = SplitByWhitespace(text, 2);
                if (parts.Length == 0
                    || !int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var commandCode))
                {
                    result.AddWarning("OprateOnDiskCmd.txt 第 " + line.LineNumber.ToString(CultureInfo.InvariantCulture) + " 行命令号非法，已跳过。");
                    continue;
                }

                target.Add(commandCode);
            }
        }

        private static IEnumerable<StructuredLine> ReadDataLines(
            string fileName,
            EnvirRuntimeDataLoadResult result,
            string logicalName)
        {
            if (!File.Exists(fileName))
            {
                result.AddWarning(logicalName + " 不存在: " + fileName);
                yield break;
            }

            ConfigTextEncodingInfo encoding;
            try
            {
                encoding = ConfigTextEncoding.DetectFile(fileName);
            }
            catch (Exception ex)
            {
                result.AddError(logicalName + " 编码探测失败: " + ex.Message);
                yield break;
            }

            using var reader = ConfigTextEncoding.OpenReader(fileName, encoding);
            string line;
            var lineNumber = 0;
            while ((line = reader.ReadLine()) != null)
            {
                lineNumber++;
                var trimmed = (line ?? string.Empty).Trim();
                if (trimmed.Length == 0
                    || trimmed.StartsWith(";", StringComparison.Ordinal)
                    || trimmed.StartsWith("#", StringComparison.Ordinal)
                    || trimmed.StartsWith("//", StringComparison.Ordinal))
                {
                    continue;
                }

                yield return new StructuredLine(lineNumber, trimmed);
            }
        }

        private static string ResolveEnvirFile(string fileName)
        {
            var basePath = string.IsNullOrWhiteSpace(M2Share.sConfigPath) ? AppContext.BaseDirectory : M2Share.sConfigPath;
            var envirDir = M2Share.g_Config?.sEnvirDir ?? ".\\Envir\\";
            return Path.GetFullPath(Path.Combine(basePath, envirDir, fileName));
        }

        private static string ResolveScriptDataFile(string fileName)
        {
            var trimmed = (fileName ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                return string.Empty;
            }

            return Path.IsPathRooted(trimmed)
                ? Path.GetFullPath(trimmed)
                : ResolveEnvirFile(trimmed);
        }

        private static string[] SplitByWhitespace(string text, int maxParts)
        {
            return (text ?? string.Empty).Split(
                new[] { ' ', '\t' },
                maxParts,
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }

        private static bool ParseBoolean(string value)
        {
            var normalized = (value ?? string.Empty).Trim();
            return normalized.Equals("TRUE", StringComparison.OrdinalIgnoreCase)
                || normalized.Equals("1", StringComparison.OrdinalIgnoreCase)
                || normalized.Equals("YES", StringComparison.OrdinalIgnoreCase)
                || normalized.Equals("Y", StringComparison.OrdinalIgnoreCase);
        }

        private static string StripInlineComment(string text, string marker)
        {
            var index = (text ?? string.Empty).IndexOf(marker, StringComparison.Ordinal);
            return index >= 0 ? text.Substring(0, index) : text;
        }

        private readonly struct StructuredLine
        {
            public StructuredLine(int lineNumber, string text)
            {
                LineNumber = lineNumber;
                Text = text;
            }

            public int LineNumber { get; }
            public string Text { get; }
        }
    }
}
