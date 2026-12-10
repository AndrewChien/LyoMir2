using System.Globalization;

namespace GameSvr.Scripting
{
    public static class CSharpQuestProvider
    {
        public static bool TryLoad(
            QuestRegistry registry,
            out IList<IList<TQDDinfo>> questDiaryList,
            out string error)
        {
            questDiaryList = null;
            error = string.Empty;

            if (registry == null || registry.Count == 0)
            {
                return false;
            }

            var indexedDiaries = new Dictionary<int, IList<TQDDinfo>>();
            var nonIndexedDiaries = new List<IList<TQDDinfo>>();
            var maxQuestIndex = 0;
            foreach (var kv in registry.Definitions)
            {
                var definition = kv.Value;
                if (definition == null)
                {
                    continue;
                }

                var diary = BuildDiary(definition);
                if (TryResolveQuestIndex(definition.Key, out var questIndex))
                {
                    if (indexedDiaries.ContainsKey(questIndex))
                    {
                        error = "重复的任务编号: " + questIndex.ToString(CultureInfo.InvariantCulture);
                        return false;
                    }

                    indexedDiaries.Add(questIndex, diary);
                    if (questIndex > maxQuestIndex)
                    {
                        maxQuestIndex = questIndex;
                    }
                }
                else
                {
                    nonIndexedDiaries.Add(diary);
                }
            }

            var list = new List<IList<TQDDinfo>>();
            if (indexedDiaries.Count > 0)
            {
                for (var i = 0; i < maxQuestIndex; i++)
                {
                    list.Add(null);
                }

                foreach (var kv in indexedDiaries)
                {
                    list[kv.Key - 1] = kv.Value;
                }
            }
            else
            {
                list.AddRange(nonIndexedDiaries);
            }

            questDiaryList = list;
            return list.Count > 0;
        }

        private static bool TryResolveQuestIndex(string key, out int questIndex)
        {
            questIndex = 0;

            if (!LogicKey.TryNormalize(key, out var normalizedKey))
            {
                return false;
            }

            const string prefix = "quests/";
            if (!normalizedKey.StartsWith(prefix, StringComparison.Ordinal))
            {
                return false;
            }

            var suffix = normalizedKey.Substring(prefix.Length);
            var slashIndex = suffix.IndexOf('/');
            if (slashIndex >= 0)
            {
                suffix = suffix.Substring(0, slashIndex);
            }

            return int.TryParse(
                    suffix,
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out questIndex)
                && questIndex > 0;
        }

        private static IList<TQDDinfo> BuildDiary(QuestDefinition definition)
        {
            var list = new List<TQDDinfo>();
            var sectionIndex = 1;

            AddSection(list, sectionIndex++, "Description", definition.Description);
            AddSection(list, sectionIndex++, "TaskDescription", definition.TaskDescription);
            AddSection(list, sectionIndex++, "ReturnDescription", definition.ReturnDescription);
            AddSection(list, sectionIndex++, "CompletionDescription", definition.CompletionDescription);
            AddQuestItems(list, sectionIndex++, "CarryItems", definition.CarryItems.Select(x => $"{x.ItemName} x{x.Count} {x.Message}".Trim()).ToArray());
            AddQuestItems(list, sectionIndex++, "KillTasks", definition.KillTasks.Select(x => $"{x.MonsterName} x{x.Count} {x.Message}".Trim()).ToArray());
            AddQuestItems(list, sectionIndex++, "ItemTasks", definition.ItemTasks.Select(x => $"{x.ItemName} x{x.Count} {x.Message}".Trim()).ToArray());
            AddQuestItems(list, sectionIndex++, "FlagTasks", definition.FlagTasks.Select(x => $"Flag[{x.Number}] {x.Message}".Trim()).ToArray());
            AddQuestItems(list, sectionIndex++, "Rewards", BuildRewardLines(definition).ToArray());

            return list;
        }

        private static IEnumerable<string> BuildRewardLines(QuestDefinition definition)
        {
            if (definition.GoldReward > 0)
            {
                yield return "Gold " + definition.GoldReward;
            }
            if (definition.ExpReward > 0)
            {
                yield return "Exp " + definition.ExpReward;
            }
            if (definition.CreditReward > 0)
            {
                yield return "Credit " + definition.CreditReward;
            }

            foreach (var reward in definition.FixedRewards)
            {
                yield return $"{reward.ItemName} x{reward.Count}";
            }

            foreach (var reward in definition.SelectRewards)
            {
                yield return $"Select {reward.ItemName} x{reward.Count}";
            }
        }

        private static void AddSection(IList<TQDDinfo> list, int index, string name, IReadOnlyList<string> lines)
        {
            if (lines == null || lines.Count == 0)
            {
                return;
            }

            var info = new TQDDinfo
            {
                n00 = index,
                s04 = name,
                sList = new List<string>()
            };

            foreach (var line in lines)
            {
                if (line == null)
                {
                    continue;
                }

                info.sList.Add(line);
            }

            if (info.sList.Count > 0)
            {
                list.Add(info);
            }
        }

        private static void AddQuestItems(IList<TQDDinfo> list, int index, string name, string[] lines)
        {
            if (lines == null || lines.Length == 0)
            {
                return;
            }

            var info = new TQDDinfo
            {
                n00 = index,
                s04 = name,
                sList = new List<string>()
            };

            for (var i = 0; i < lines.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(lines[i]))
                {
                    continue;
                }

                info.sList.Add(lines[i]);
            }

            if (info.sList.Count > 0)
            {
                list.Add(info);
            }
        }
    }
}
