using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace GameSvr
{
    internal sealed class RandomItemStatTemplate
    {
        private static readonly HashSet<string> SupportedChanceKeys = new(StringComparer.OrdinalIgnoreCase)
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

        private IReadOnlyList<string> _unsupportedChanceKeys;

        private RandomItemStatTemplate(int index)
        {
            Index = index;
            _unsupportedChanceKeys = Array.Empty<string>();
        }

        public int Index { get; }
        public RandomStatRoll MaxDura { get; private set; }
        public RandomStatRoll MaxAc { get; private set; }
        public RandomStatRoll MaxMac { get; private set; }
        public RandomStatRoll MaxDc { get; private set; }
        public RandomStatRoll MaxMc { get; private set; }
        public RandomStatRoll MaxSc { get; private set; }
        public RandomStatRoll Accuracy { get; private set; }
        public RandomStatRoll Agility { get; private set; }
        public RandomStatRoll Strong { get; private set; }
        public RandomStatRoll AttackSpeed { get; private set; }

        public bool IsEmpty => !EnumerateRolls().Any(roll => roll.IsActive) && _unsupportedChanceKeys.Count == 0;
        public bool IsRuntimeCompatible => _unsupportedChanceKeys.Count == 0;

        public static IReadOnlyDictionary<int, RandomItemStatTemplate> LoadForRuntime()
        {
            var configPath = TryResolveRuntimeConfigPath();
            return configPath != null && File.Exists(configPath)
                ? LoadFromFile(configPath)
                : CreateDefaultTemplates();
        }

        public static IReadOnlyDictionary<int, RandomItemStatTemplate> CreateDefaultTemplates()
        {
            var templates = new Dictionary<int, RandomItemStatTemplate>();
            templates[0] = new RandomItemStatTemplate(0);
            templates[1] = CreateWeaponTemplate();
            templates[2] = CreateArmourTemplate(2);
            templates[3] = CreateArmourTemplate(3);
            templates[4] = CreateNecklaceTemplate();
            templates[5] = CreateBraceletTemplate();
            templates[6] = CreateRingTemplate();
            templates[7] = CreateBeltBootsTemplate();
            return templates;
        }

        private static IReadOnlyDictionary<int, RandomItemStatTemplate> LoadFromFile(string path)
        {
            var templates = new Dictionary<int, RandomItemStatTemplate>();
            var values = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var currentIndex = -1;

            foreach (var rawLine in File.ReadLines(path))
            {
                var line = rawLine.Trim();
                if (line.Length == 0 || line.StartsWith(";", StringComparison.Ordinal))
                {
                    continue;
                }

                if (line.StartsWith("[Item", StringComparison.OrdinalIgnoreCase) && line.EndsWith("]", StringComparison.Ordinal))
                {
                    CommitTemplate(templates, currentIndex, values);
                    var indexText = line.Substring(5, line.Length - 6);
                    currentIndex = int.TryParse(indexText, out var parsedIndex) ? parsedIndex : -1;
                    values = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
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
                    values.Clear();
                    break;
                }

                if (int.TryParse(valueText, out var value))
                {
                    values[key] = value;
                }
            }

            CommitTemplate(templates, currentIndex, values);
            return templates;
        }

        private static void CommitTemplate(
            IDictionary<int, RandomItemStatTemplate> templates,
            int index,
            IReadOnlyDictionary<string, int> values)
        {
            if (index < 0)
            {
                return;
            }

            var template = new RandomItemStatTemplate(index)
            {
                MaxDura = ReadRoll(values, "MaxDura"),
                MaxAc = ReadRoll(values, "MaxAc"),
                MaxMac = ReadRoll(values, "MaxMac", "MaxMAC"),
                MaxDc = ReadRoll(values, "MaxDc"),
                MaxMc = ReadRoll(values, "MaxMc"),
                MaxSc = ReadRoll(values, "MaxSc"),
                Accuracy = ReadRoll(values, "Accuracy"),
                Agility = ReadRoll(values, "Agility"),
                Strong = ReadRoll(values, "Strong"),
                AttackSpeed = ReadRoll(values, "AttackSpeed")
            };
            template.SetUnsupportedChanceKeys(values
                .Where(pair => IsRuntimeChanceKey(pair.Key) && pair.Value > 0 && !SupportedChanceKeys.Contains(pair.Key))
                .Select(pair => pair.Key));
            templates[index] = template;
        }

        private static RandomStatRoll ReadRoll(IReadOnlyDictionary<string, int> values, string prefix, string statPrefix = null)
        {
            statPrefix ??= prefix;
            return new RandomStatRoll(
                ReadInt(values, prefix + "Chance"),
                ReadInt(values, prefix + "StatChance"),
                ReadInt(values, statPrefix + "MaxStat"));
        }

        private static int ReadInt(IReadOnlyDictionary<string, int> values, string key)
        {
            return values.TryGetValue(key, out var value) ? value : 0;
        }

        private static bool IsRuntimeChanceKey(string key)
        {
            return key.EndsWith("Chance", StringComparison.Ordinal)
                && !key.EndsWith("StatChance", StringComparison.Ordinal);
        }

        private void SetUnsupportedChanceKeys(IEnumerable<string> keys)
        {
            _unsupportedChanceKeys = (keys ?? Array.Empty<string>())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(key => key, StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        private IEnumerable<RandomStatRoll> EnumerateRolls()
        {
            yield return MaxDura;
            yield return MaxAc;
            yield return MaxMac;
            yield return MaxDc;
            yield return MaxMc;
            yield return MaxSc;
            yield return Accuracy;
            yield return Agility;
            yield return Strong;
            yield return AttackSpeed;
        }

        private static string TryResolveRuntimeConfigPath()
        {
            var baseDirectory = AppContext.BaseDirectory;
            if (string.IsNullOrWhiteSpace(baseDirectory))
            {
                return null;
            }

            var localPath = Path.Combine(baseDirectory, "Configs", "RandomItemStats.ini");
            if (File.Exists(localPath))
            {
                return localPath;
            }

            var parentPath = Path.GetFullPath(Path.Combine(baseDirectory, "..", "Configs", "RandomItemStats.ini"));
            return File.Exists(parentPath) ? parentPath : null;
        }

        private static RandomItemStatTemplate CreateWeaponTemplate()
        {
            var template = new RandomItemStatTemplate(1)
            {
                MaxDura = new RandomStatRoll(2, 13, 13),
                MaxDc = new RandomStatRoll(15, 15, 13),
                MaxMc = new RandomStatRoll(20, 15, 13),
                MaxSc = new RandomStatRoll(20, 15, 13),
                Accuracy = new RandomStatRoll(30, 20, 2),
                Strong = new RandomStatRoll(24, 20, 2),
                AttackSpeed = new RandomStatRoll(60, 30, 3)
            };
            return template;
        }

        private static RandomItemStatTemplate CreateArmourTemplate(int index)
        {
            return new RandomItemStatTemplate(index)
            {
                MaxDura = new RandomStatRoll(2, 10, 3),
                MaxAc = new RandomStatRoll(30, 15, 7),
                MaxMac = new RandomStatRoll(30, 15, 7),
                MaxDc = new RandomStatRoll(40, 20, 7),
                MaxMc = new RandomStatRoll(40, 20, 7),
                MaxSc = new RandomStatRoll(40, 20, 7)
            };
        }

        private static RandomItemStatTemplate CreateNecklaceTemplate()
        {
            var template = new RandomItemStatTemplate(4)
            {
                MaxDura = new RandomStatRoll(2, 10, 3),
                MaxDc = new RandomStatRoll(15, 30, 7),
                MaxMc = new RandomStatRoll(15, 30, 7),
                MaxSc = new RandomStatRoll(15, 30, 7),
                Accuracy = new RandomStatRoll(60, 30, 7),
                Agility = new RandomStatRoll(60, 30, 7)
            };
            return template;
        }

        private static RandomItemStatTemplate CreateBraceletTemplate()
        {
            return new RandomItemStatTemplate(5)
            {
                MaxDura = new RandomStatRoll(2, 10, 3),
                MaxAc = new RandomStatRoll(20, 30, 6),
                MaxMac = new RandomStatRoll(20, 30, 6),
                MaxDc = new RandomStatRoll(30, 30, 6),
                MaxMc = new RandomStatRoll(30, 30, 6),
                MaxSc = new RandomStatRoll(30, 30, 6)
            };
        }

        private static RandomItemStatTemplate CreateRingTemplate()
        {
            return new RandomItemStatTemplate(6)
            {
                MaxDura = new RandomStatRoll(2, 10, 3),
                MaxAc = new RandomStatRoll(25, 20, 6),
                MaxMac = new RandomStatRoll(25, 20, 6),
                MaxDc = new RandomStatRoll(15, 30, 6),
                MaxMc = new RandomStatRoll(15, 30, 6),
                MaxSc = new RandomStatRoll(15, 30, 6)
            };
        }

        private static RandomItemStatTemplate CreateBeltBootsTemplate()
        {
            var template = new RandomItemStatTemplate(7)
            {
                MaxDura = new RandomStatRoll(2, 10, 3),
                MaxAc = new RandomStatRoll(30, 30, 3),
                MaxMac = new RandomStatRoll(30, 30, 3),
                MaxDc = new RandomStatRoll(30, 30, 3),
                MaxMc = new RandomStatRoll(30, 30, 3),
                MaxSc = new RandomStatRoll(30, 30, 3),
                Agility = new RandomStatRoll(60, 30, 3)
            };
            return template;
        }
    }

    internal readonly struct RandomStatRoll
    {
        public RandomStatRoll(int chance, int statChance, int maxStat)
        {
            Chance = chance;
            StatChance = statChance;
            MaxStat = maxStat;
        }

        public int Chance { get; }
        public int StatChance { get; }
        public int MaxStat { get; }
        public bool IsActive => Chance > 0 && StatChance > 0 && MaxStat > 0;
    }
}
