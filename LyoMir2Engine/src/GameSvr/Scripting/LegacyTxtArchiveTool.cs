using System.Text;
using System.Text.Json;
using SystemModule;

namespace GameSvr.Scripting
{
    public sealed class LegacyTxtArchiveOptions
    {
        public string SourceRoot { get; set; }
        public string EnvirRoot { get; set; }
        public bool Apply { get; set; }
        public bool Restore { get; set; }
        public string ManifestPath { get; set; }
    }

    public sealed class LegacyTxtArchiveResult
    {
        private readonly List<string> _lines = new List<string>();

        public IReadOnlyList<string> Lines => _lines;
        public int ErrorCount { get; private set; }
        public int WarningCount { get; private set; }
        public bool Success => ErrorCount == 0;

        internal void Ok(string message)
        {
            _lines.Add("OK " + message);
        }

        internal void Warn(string message)
        {
            WarningCount++;
            _lines.Add("WARN " + message);
        }

        internal void Error(string message)
        {
            ErrorCount++;
            _lines.Add("ERROR " + message);
        }
    }

    public static class LegacyTxtArchiveTool
    {
        public const string BackupDirectoryName = "_LegacyTxtBackup";

        private static readonly string[] WholeScriptTxtEntries =
        {
            "MapQuest_def",
            "Market_Def",
            "MonItems",
            "Npc_Def",
            "Robot_def",
            "MapQuest.txt"
        };

        private static readonly string[] SourceScriptTxtEntries =
        {
            "MapQuest_def",
            "Market_Def",
            "MonItems",
            "Npc_Def",
            "QuestDiary",
            "Robot_def",
            "MapQuest.txt"
        };

        public static IReadOnlyList<string> ScriptTxtEntryNames => SourceScriptTxtEntries;

        public static IReadOnlyList<string> EnumerateArchiveCandidateRelativePaths(string envirRoot)
        {
            var result = new List<string>();
            if (string.IsNullOrWhiteSpace(envirRoot))
            {
                return result;
            }

            envirRoot = Path.GetFullPath(envirRoot);
            foreach (var entry in WholeScriptTxtEntries)
            {
                var path = Path.Combine(envirRoot, entry);
                if (Directory.Exists(path) || File.Exists(path))
                {
                    result.Add(entry);
                }
            }

            result.AddRange(EnumerateQuestDiaryScriptRelativePaths(envirRoot));
            return result;
        }

        public static LegacyTxtArchiveResult Run(LegacyTxtArchiveOptions options)
        {
            var result = new LegacyTxtArchiveResult();
            options ??= new LegacyTxtArchiveOptions();

            var sourceRoot = ResolveSourceRoot(options.SourceRoot);
            var envirRoot = ResolveEnvirRoot(sourceRoot, options.EnvirRoot);
            var backupRoot = Path.Combine(envirRoot, BackupDirectoryName);

            if (!Directory.Exists(sourceRoot))
            {
                result.Error("源运行目录不存在: " + sourceRoot);
                return result;
            }

            if (!Directory.Exists(envirRoot))
            {
                result.Error("Envir 目录不存在: " + envirRoot);
                return result;
            }

            if (!IsSameOrChildPath(sourceRoot, envirRoot))
            {
                result.Error("Envir 目录必须位于源运行目录内，已阻止操作: sourceRoot=" + sourceRoot + " envirRoot=" + envirRoot);
                return result;
            }

            if (!IsSameOrChildPath(envirRoot, backupRoot))
            {
                result.Error("备份目录必须位于 Envir 内，已阻止操作: " + backupRoot);
                return result;
            }

            result.Ok("Mode=" + (options.Restore ? "Restore" : "Archive"));
            result.Ok("Apply=" + options.Apply);
            result.Ok("SourceRoot=" + sourceRoot);
            result.Ok("Envir=" + envirRoot);
            result.Ok("BackupRoot=" + backupRoot);

            if (options.Restore)
            {
                Restore(options, result, envirRoot, backupRoot);
            }
            else
            {
                Archive(options, result, envirRoot, backupRoot);
            }

            return result;
        }

        private static void Archive(
            LegacyTxtArchiveOptions options,
            LegacyTxtArchiveResult result,
            string envirRoot,
            string backupRoot)
        {
            var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            var archiveRoot = Path.Combine(backupRoot, timestamp);
            var manifest = new LegacyTxtArchiveManifest
            {
                CreatedAt = DateTimeOffset.Now,
                EnvirRoot = envirRoot,
                BackupRoot = backupRoot,
                ArchiveRoot = archiveRoot,
                Entries = new List<LegacyTxtArchiveEntry>()
            };

            foreach (var entry in WholeScriptTxtEntries)
            {
                AddArchivePlan(envirRoot, backupRoot, archiveRoot, entry, manifest, result, warnWhenMissing: true);
            }

            var questDiaryScriptCount = 0;
            foreach (var relativePath in EnumerateQuestDiaryScriptRelativePaths(envirRoot))
            {
                questDiaryScriptCount++;
                AddArchivePlan(envirRoot, backupRoot, archiveRoot, relativePath, manifest, result, warnWhenMissing: false);
            }

            if (Directory.Exists(Path.Combine(envirRoot, "QuestDiary")))
            {
                result.Ok("QuestDiaryScriptFiles=" + questDiaryScriptCount + "，仅归档脚本文件，保留 QuestDiary 数据目录。");
            }
            else
            {
                result.Warn("QuestDiary 目录不存在，已跳过: " + Path.Combine(envirRoot, "QuestDiary"));
            }

            if (manifest.Entries.Count == 0)
            {
                result.Warn("未发现可归档的旧脚本入口。");
                return;
            }

            if (!options.Apply)
            {
                result.Warn("dry-run 模式未移动文件；追加 --apply 后才会归档旧脚本入口。");
                return;
            }

            Directory.CreateDirectory(archiveRoot);
            WriteReadme(backupRoot);
            foreach (var entry in manifest.Entries)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(entry.DestinationPath));
                if (entry.IsDirectory)
                {
                    Directory.Move(entry.SourcePath, entry.DestinationPath);
                }
                else
                {
                    File.Move(entry.SourcePath, entry.DestinationPath);
                }
            }

            var manifestPath = Path.Combine(archiveRoot, "legacy-txt-archive-manifest.json");
            File.WriteAllText(
                manifestPath,
                JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }),
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            result.Ok("Manifest=" + manifestPath);
            result.Ok("旧脚本入口已归档到: " + archiveRoot);
        }

        private static void AddArchivePlan(
            string envirRoot,
            string backupRoot,
            string archiveRoot,
            string relativePath,
            LegacyTxtArchiveManifest manifest,
            LegacyTxtArchiveResult result,
            bool warnWhenMissing)
        {
            var sourcePath = Path.GetFullPath(Path.Combine(envirRoot, relativePath));
            if (!IsSameOrChildPath(envirRoot, sourcePath))
            {
                result.Error("源路径越界，已阻止: " + sourcePath);
                return;
            }

            var existsAsDirectory = Directory.Exists(sourcePath);
            var existsAsFile = File.Exists(sourcePath);
            if (!existsAsDirectory && !existsAsFile)
            {
                if (warnWhenMissing)
                {
                    result.Warn("旧脚本入口不存在，跳过: " + sourcePath);
                }

                return;
            }

            var destinationPath = Path.GetFullPath(Path.Combine(archiveRoot, relativePath));
            if (!IsSameOrChildPath(backupRoot, destinationPath))
            {
                result.Error("目标路径越界，已阻止: " + destinationPath);
                return;
            }

            if (Directory.Exists(destinationPath) || File.Exists(destinationPath))
            {
                result.Error("目标路径已存在，已阻止覆盖: " + destinationPath);
                return;
            }

            manifest.Entries.Add(new LegacyTxtArchiveEntry
            {
                RelativePath = relativePath,
                SourcePath = sourcePath,
                DestinationPath = destinationPath,
                IsDirectory = existsAsDirectory
            });
            result.Ok("ArchivePlan " + sourcePath + " -> " + destinationPath);
        }

        private static void Restore(
            LegacyTxtArchiveOptions options,
            LegacyTxtArchiveResult result,
            string envirRoot,
            string backupRoot)
        {
            var manifestPath = ResolveManifestPath(options.ManifestPath, backupRoot);
            if (string.IsNullOrWhiteSpace(manifestPath) || !File.Exists(manifestPath))
            {
                result.Error("恢复清单不存在，请使用 --manifest 指定 legacy-txt-archive-manifest.json: " + (manifestPath ?? string.Empty));
                return;
            }

            manifestPath = Path.GetFullPath(manifestPath);
            if (!IsSameOrChildPath(backupRoot, manifestPath))
            {
                result.Error("恢复清单必须位于 _LegacyTxtBackup 内，已阻止: " + manifestPath);
                return;
            }

            var manifest = JsonSerializer.Deserialize<LegacyTxtArchiveManifest>(
                File.ReadAllText(manifestPath, Encoding.UTF8));
            if (manifest?.Entries == null || manifest.Entries.Count == 0)
            {
                result.Error("恢复清单没有可恢复条目: " + manifestPath);
                return;
            }

            result.Ok("Manifest=" + manifestPath);
            foreach (var entry in manifest.Entries)
            {
                var sourcePath = Path.GetFullPath(entry.DestinationPath ?? string.Empty);
                var destinationPath = Path.GetFullPath(Path.Combine(envirRoot, entry.RelativePath ?? string.Empty));
                if (!IsSameOrChildPath(backupRoot, sourcePath))
                {
                    result.Error("恢复源路径越界，已阻止: " + sourcePath);
                    continue;
                }

                if (!IsSameOrChildPath(envirRoot, destinationPath))
                {
                    result.Error("恢复目标路径越界，已阻止: " + destinationPath);
                    continue;
                }

                var sourceExists = entry.IsDirectory ? Directory.Exists(sourcePath) : File.Exists(sourcePath);
                if (!sourceExists)
                {
                    result.Error("恢复源不存在: " + sourcePath);
                    continue;
                }

                if (Directory.Exists(destinationPath) || File.Exists(destinationPath))
                {
                    result.Error("恢复目标已存在，已阻止覆盖: " + destinationPath);
                    continue;
                }

                result.Ok("RestorePlan " + sourcePath + " -> " + destinationPath);
            }

            if (result.ErrorCount > 0)
            {
                return;
            }

            if (!options.Apply)
            {
                result.Warn("dry-run 模式未移动文件；追加 --apply 后才会恢复旧脚本入口。");
                return;
            }

            foreach (var entry in manifest.Entries)
            {
                var sourcePath = Path.GetFullPath(entry.DestinationPath);
                var destinationPath = Path.GetFullPath(Path.Combine(envirRoot, entry.RelativePath));
                Directory.CreateDirectory(Path.GetDirectoryName(destinationPath));
                if (entry.IsDirectory)
                {
                    Directory.Move(sourcePath, destinationPath);
                }
                else
                {
                    File.Move(sourcePath, destinationPath);
                }
            }

            result.Ok("旧脚本入口已按清单恢复到 Envir 执行位置。");
        }

        private static string ResolveManifestPath(string manifestPath, string backupRoot)
        {
            if (!string.IsNullOrWhiteSpace(manifestPath))
            {
                return Path.GetFullPath(manifestPath);
            }

            if (!Directory.Exists(backupRoot))
            {
                return string.Empty;
            }

            return Directory
                .EnumerateFiles(backupRoot, "legacy-txt-archive-manifest.json", SearchOption.AllDirectories)
                .OrderByDescending(File.GetLastWriteTimeUtc)
                .FirstOrDefault();
        }

        private static string ResolveSourceRoot(string sourceRoot)
        {
            return Path.GetFullPath(string.IsNullOrWhiteSpace(sourceRoot)
                ? AppContext.BaseDirectory
                : sourceRoot);
        }

        private static string ResolveEnvirRoot(string sourceRoot, string envirRoot)
        {
            return Path.GetFullPath(string.IsNullOrWhiteSpace(envirRoot)
                ? Path.Combine(sourceRoot, "Envir")
                : envirRoot);
        }

        private static bool IsSameOrChildPath(string parentPath, string childPath)
        {
            var parent = Path.GetFullPath(parentPath)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;
            var child = Path.GetFullPath(childPath)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

            return child.Equals(parent.TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase)
                || child.StartsWith(parent, StringComparison.OrdinalIgnoreCase);
        }

        private static IEnumerable<string> EnumerateQuestDiaryScriptRelativePaths(string envirRoot)
        {
            var questDiaryRoot = Path.Combine(envirRoot, "QuestDiary");
            if (!Directory.Exists(questDiaryRoot))
            {
                yield break;
            }

            foreach (var filePath in Directory.EnumerateFiles(questDiaryRoot, "*.txt", SearchOption.AllDirectories)
                         .OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
            {
                var key = BuildLogicKey(envirRoot, filePath);
                if (IsKnownQuestDiaryDataFile(key) || !LooksLikeLegacyScript(filePath))
                {
                    continue;
                }

                yield return NormalizeRelativePath(envirRoot, filePath);
            }
        }

        private static bool IsKnownQuestDiaryDataFile(string key)
        {
            return QuestDiaryKeyEquals(key, "QuestDiary/LEGM2.CC假人系统/假人全局变量")
                || QuestDiaryKeyEquals(key, "QuestDiary/数据文件/杀人次数Save")
                || QuestDiaryKeyEquals(key, "QuestDiary/数据文件/死亡次数Save")
                || QuestDiaryKeyEquals(key, "QuestDiary/数据文件/经验次数Save")
                || QuestDiaryKeyEquals(key, "QuestDiary/红包系统/个人变量")
                || QuestDiaryKeyEquals(key, "QuestDiary/红包系统/固定变量");
        }

        private static bool QuestDiaryKeyEquals(string actualKey, string expectedKey)
        {
            return LogicKey.TryNormalize(expectedKey, out var normalizedExpected)
                && string.Equals(actualKey, normalizedExpected, StringComparison.Ordinal);
        }

        private static bool LooksLikeLegacyScript(string filePath)
        {
            foreach (var line in ReadLegacyLines(filePath))
            {
                var trimmed = (line ?? string.Empty).Trim();
                if (trimmed.Length == 0 || trimmed.StartsWith(";", StringComparison.Ordinal))
                {
                    continue;
                }

                if (trimmed.StartsWith("#IF", StringComparison.OrdinalIgnoreCase)
                    || trimmed.StartsWith("#ACT", StringComparison.OrdinalIgnoreCase)
                    || trimmed.StartsWith("#SAY", StringComparison.OrdinalIgnoreCase)
                    || trimmed.StartsWith("#ELSEACT", StringComparison.OrdinalIgnoreCase)
                    || trimmed.StartsWith("#ELSESAY", StringComparison.OrdinalIgnoreCase)
                    || trimmed.StartsWith("#CALL", StringComparison.OrdinalIgnoreCase)
                    || !string.IsNullOrEmpty(TryExtractBracketLabel(trimmed)))
                {
                    return true;
                }
            }

            return false;
        }

        private static string TryExtractBracketLabel(string line)
        {
            var trimmed = (line ?? string.Empty).Trim();
            if (!trimmed.StartsWith("[", StringComparison.Ordinal))
            {
                return string.Empty;
            }

            var close = trimmed.IndexOf(']');
            if (close <= 1)
            {
                return string.Empty;
            }

            return trimmed.Substring(1, close - 1).Trim();
        }

        private static IReadOnlyList<string> ReadLegacyLines(string filePath)
        {
            try
            {
                using var stream = File.OpenRead(filePath);
                using var reader = new StreamReader(stream, GetLegacyTextEncoding(), detectEncodingFromByteOrderMarks: true);
                var lines = new List<string>();
                while (!reader.EndOfStream)
                {
                    lines.Add(reader.ReadLine() ?? string.Empty);
                }

                return lines;
            }
            catch
            {
                return Array.Empty<string>();
            }
        }

        private static Encoding GetLegacyTextEncoding()
        {
            try
            {
                return LegacyProtocolEncoding.Gb2312;
            }
            catch
            {
                return Encoding.UTF8;
            }
        }

        private static string BuildLogicKey(string envirRoot, string filePath)
        {
            var relativePath = NormalizeRelativePath(envirRoot, filePath);
            var relativeNoExtension = relativePath.EndsWith(".txt", StringComparison.OrdinalIgnoreCase)
                ? relativePath.Substring(0, relativePath.Length - 4)
                : relativePath;
            return LogicKey.TryNormalize(relativeNoExtension, out var normalizedKey)
                ? normalizedKey
                : relativeNoExtension.ToLowerInvariant();
        }

        private static string NormalizeRelativePath(string root, string filePath)
        {
            return Path.GetRelativePath(root, filePath).Replace('\\', '/');
        }

        private static void WriteReadme(string backupRoot)
        {
            Directory.CreateDirectory(backupRoot);
            var readmePath = Path.Combine(backupRoot, "README.md");
            if (File.Exists(readmePath))
            {
                return;
            }

            var text =
                "# Legacy txt backup\n\n" +
                "旧脚本型 txt 入口归档在此目录下，活动 `Envir` 目录不应继续扫描执行它们。\n" +
                "`QuestDiary` 只归档含 legacy 脚本语法的 txt 文件，名单、变量等数据 txt 应继续保留在活动目录。\n" +
                "如需回滚，请使用对应归档目录中的 `legacy-txt-archive-manifest.json` 执行恢复命令。\n";
            File.WriteAllText(readmePath, text, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        }

        private sealed class LegacyTxtArchiveManifest
        {
            public DateTimeOffset CreatedAt { get; set; }
            public string EnvirRoot { get; set; }
            public string BackupRoot { get; set; }
            public string ArchiveRoot { get; set; }
            public List<LegacyTxtArchiveEntry> Entries { get; set; }
        }

        private sealed class LegacyTxtArchiveEntry
        {
            public string RelativePath { get; set; }
            public string SourcePath { get; set; }
            public string DestinationPath { get; set; }
            public bool IsDirectory { get; set; }
        }
    }
}
