using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace GameSvr.Scripting.Ai
{
    public sealed class ScriptDraftReviewOptions
    {
        public string ScriptsRoot { get; set; } = string.Empty;
        public string OutputPath { get; set; } = string.Empty;
        public string AuditRoot { get; set; } = string.Empty;
        public bool Approve { get; set; }
        public string ApprovedBy { get; set; } = string.Empty;
        public string ApprovalReason { get; set; } = string.Empty;
        public bool CompileAfterWrite { get; set; } = true;
    }

    public sealed class ScriptDraftRollbackOptions
    {
        public string ManifestPath { get; set; } = string.Empty;
    }

    public sealed class ScriptDraftReviewResult
    {
        private readonly List<string> _lines = new List<string>();

        public IReadOnlyList<string> Lines => _lines;
        public int ErrorCount { get; private set; }
        public int WarningCount { get; private set; }
        public bool Success => ErrorCount == 0;
        public string ManifestPath { get; internal set; } = string.Empty;
        public string TargetPath { get; internal set; } = string.Empty;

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

    public static class ScriptDraftReviewService
    {
        private const string AuditDirectoryName = "_AiDraftAudit";
        private static readonly Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions { WriteIndented = true };

        public static ScriptDraftReviewResult ReviewAndMaybeApply(
            ScriptDraft draft,
            ScriptGenerationRequest request,
            ScriptDraftReviewOptions options)
        {
            var result = new ScriptDraftReviewResult();
            options ??= new ScriptDraftReviewOptions();
            request ??= new ScriptGenerationRequest();

            if (draft == null)
            {
                result.Error("AI 草稿为空。");
                return result;
            }

            if (!draft.Success)
            {
                result.Error("AI 草稿未成功生成: " + draft.ErrorMessage);
                return result;
            }

            if (string.IsNullOrWhiteSpace(draft.GeneratedCode))
            {
                result.Error("AI 草稿源码为空。");
                return result;
            }

            var scriptsRoot = ResolveScriptsRoot(options.ScriptsRoot);
            var targetPath = ResolveTargetPath(options.OutputPath, scriptsRoot, draft.SuggestedRelativePath);
            var auditRoot = ResolveAuditRoot(options.AuditRoot, scriptsRoot, targetPath);
            var auditDirectory = Path.Combine(
                auditRoot,
                DateTime.Now.ToString("yyyyMMdd_HHmmss", System.Globalization.CultureInfo.InvariantCulture)
                    + "_"
                    + Guid.NewGuid().ToString("N")[..8]);
            var draftPath = Path.Combine(auditDirectory, "draft.cs");
            var manifestPath = Path.Combine(auditDirectory, "ai-draft-manifest.json");

            result.TargetPath = targetPath;
            result.ManifestPath = manifestPath;

            var manifest = new ScriptDraftAuditManifest
            {
                Id = Guid.NewGuid().ToString("N"),
                CreatedAt = DateTimeOffset.Now,
                ProviderName = draft.ProviderName,
                ModelName = draft.ModelName,
                RequestKind = request.Kind.ToString(),
                TargetKey = request.TargetKey ?? string.Empty,
                SuggestedRelativePath = draft.SuggestedRelativePath ?? string.Empty,
                ScriptsRoot = scriptsRoot,
                TargetPath = targetPath,
                AuditDirectory = auditDirectory,
                DraftPath = draftPath,
                Approved = options.Approve,
                ApprovedBy = options.ApprovedBy ?? string.Empty,
                ApprovalReason = options.ApprovalReason ?? string.Empty,
                PromptSha256 = ComputeSha256(draft.Prompt),
                GeneratedCodeSha256 = ComputeSha256(draft.GeneratedCode),
                Warnings = draft.Warnings?.ToArray() ?? Array.Empty<string>()
            };

            try
            {
                ValidateTargetPath(scriptsRoot, targetPath);
                Directory.CreateDirectory(auditDirectory);
                File.WriteAllText(draftPath, draft.GeneratedCode.TrimEnd() + Environment.NewLine, Utf8NoBom);
                result.Ok("DraftAuditDirectory=" + auditDirectory);
                result.Ok("DraftSource=" + draftPath);

                var guardIssues = AiScriptOutputGuard.Check(draft.GeneratedCode);
                manifest.GuardIssues = guardIssues.ToArray();
                foreach (var warning in draft.Warnings ?? Array.Empty<string>())
                {
                    result.Warn(warning);
                }

                foreach (var issue in guardIssues)
                {
                    result.Error("安全检查失败: " + issue);
                }

                ValidateDraftCompiles(draftPath, manifest, result);

                if (!options.Approve)
                {
                    result.Warn("未提供 --approve-ai-draft，已保留审计草稿但未写入目标脚本。");
                    WriteManifest(manifestPath, manifest);
                    result.Ok("Manifest=" + manifestPath);
                    return result;
                }

                if (string.IsNullOrWhiteSpace(options.ApprovedBy))
                {
                    result.Error("批准写入 AI 草稿时必须提供 --approved-by。");
                }

                if (result.ErrorCount > 0)
                {
                    WriteManifest(manifestPath, manifest);
                    result.Ok("Manifest=" + manifestPath);
                    return result;
                }

                ApplyDraft(draft, options, scriptsRoot, targetPath, auditDirectory, manifest, result);
                WriteManifest(manifestPath, manifest);
                result.Ok("Manifest=" + manifestPath);
                return result;
            }
            catch (Exception ex)
            {
                result.Error("AI 草稿审核流程异常: " + ex.Message);
                manifest.Errors = manifest.Errors.Concat(new[] { ex.ToString() }).ToArray();
                TryWriteManifest(manifestPath, manifest, result);
                return result;
            }
        }

        public static ScriptDraftReviewResult Rollback(ScriptDraftRollbackOptions options)
        {
            var result = new ScriptDraftReviewResult();
            options ??= new ScriptDraftRollbackOptions();

            if (string.IsNullOrWhiteSpace(options.ManifestPath))
            {
                result.Error("必须提供 --manifest。");
                return result;
            }

            var manifestPath = Path.GetFullPath(options.ManifestPath);
            if (!File.Exists(manifestPath))
            {
                result.Error("AI 草稿清单不存在: " + manifestPath);
                return result;
            }

            try
            {
                var manifest = JsonSerializer.Deserialize<ScriptDraftAuditManifest>(
                    File.ReadAllText(manifestPath, Encoding.UTF8),
                    JsonOptions);
                if (manifest == null)
                {
                    result.Error("AI 草稿清单解析为空: " + manifestPath);
                    return result;
                }

                result.ManifestPath = manifestPath;
                result.TargetPath = manifest.TargetPath ?? string.Empty;
                if (!manifest.Applied)
                {
                    result.Warn("该清单未写入目标脚本，无需回滚。");
                    return result;
                }

                ValidateRollbackPaths(manifest);

                if (manifest.ExistingFileExisted)
                {
                    if (string.IsNullOrWhiteSpace(manifest.BackupPath) || !File.Exists(manifest.BackupPath))
                    {
                        result.Error("缺少备份文件，无法回滚: " + manifest.BackupPath);
                        return result;
                    }

                    Directory.CreateDirectory(Path.GetDirectoryName(manifest.TargetPath));
                    File.Copy(manifest.BackupPath, manifest.TargetPath, overwrite: true);
                    result.Ok("已从备份恢复目标脚本: " + manifest.TargetPath);
                }
                else
                {
                    if (File.Exists(manifest.TargetPath))
                    {
                        File.Delete(manifest.TargetPath);
                    }

                    result.Ok("已删除 AI 新增目标脚本: " + manifest.TargetPath);
                }

                manifest.RolledBack = true;
                manifest.RolledBackAt = DateTimeOffset.Now;
                WriteManifest(manifestPath, manifest);
                result.Ok("Manifest=" + manifestPath);
            }
            catch (Exception ex)
            {
                result.Error("AI 草稿回滚失败: " + ex.Message);
            }

            return result;
        }

        private static void ValidateDraftCompiles(
            string draftPath,
            ScriptDraftAuditManifest manifest,
            ScriptDraftReviewResult result)
        {
            var tempRoot = Path.Combine(Path.GetTempPath(), "LyoMir2_AiDraftCompile_" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(tempRoot);
                var stagedPath = Path.Combine(tempRoot, "Draft.cs");
                File.Copy(draftPath, stagedPath);

                var compiler = new ScriptCompiler();
                var compileResult = compiler.CompileFromDirectory(tempRoot, "LyoMir2AiDraftReview", debugBuild: true);
                manifest.CompileDiagnostics = compileResult.Diagnostics.Select(diagnostic => diagnostic.ToString()).ToArray();
                manifest.CompileSuccess = compileResult.Success;

                foreach (var diagnostic in compileResult.Diagnostics)
                {
                    result.Warn("编译诊断: " + diagnostic);
                }

                if (!compileResult.Success)
                {
                    result.Error("AI 草稿未通过独立脚本编译。");
                    return;
                }

                result.Ok("AI 草稿独立编译通过。");
            }
            finally
            {
                TryDeleteDirectory(tempRoot);
            }
        }

        private static void ApplyDraft(
            ScriptDraft draft,
            ScriptDraftReviewOptions options,
            string scriptsRoot,
            string targetPath,
            string auditDirectory,
            ScriptDraftAuditManifest manifest,
            ScriptDraftReviewResult result)
        {
            var existed = File.Exists(targetPath);
            manifest.ExistingFileExisted = existed;

            if (existed)
            {
                var backupPath = Path.Combine(auditDirectory, "backup", GetBackupRelativePath(scriptsRoot, targetPath));
                Directory.CreateDirectory(Path.GetDirectoryName(backupPath));
                File.Copy(targetPath, backupPath, overwrite: false);
                manifest.BackupPath = backupPath;
                result.Ok("ExistingScriptBackup=" + backupPath);
            }

            Directory.CreateDirectory(Path.GetDirectoryName(targetPath));
            File.WriteAllText(targetPath, draft.GeneratedCode.TrimEnd() + Environment.NewLine, Utf8NoBom);
            manifest.Applied = true;
            manifest.AppliedAt = DateTimeOffset.Now;
            result.Ok("DraftWritten=" + targetPath);

            if (!options.CompileAfterWrite || string.IsNullOrWhiteSpace(scriptsRoot) || !Directory.Exists(scriptsRoot))
            {
                return;
            }

            var compiler = new ScriptCompiler();
            var compileResult = compiler.CompileFromDirectory(scriptsRoot, "LyoMir2AiDraftPostApply", debugBuild: true);
            manifest.PostApplyCompileSuccess = compileResult.Success;
            manifest.PostApplyCompileDiagnostics = compileResult.Diagnostics.Select(diagnostic => diagnostic.ToString()).ToArray();

            foreach (var diagnostic in compileResult.Diagnostics)
            {
                result.Warn("落盘后编译诊断: " + diagnostic);
            }

            if (compileResult.Success)
            {
                result.Ok("目标脚本目录落盘后编译通过。");
                return;
            }

            RestoreAppliedTarget(targetPath, manifest);
            manifest.RolledBack = true;
            manifest.RolledBackAt = DateTimeOffset.Now;
            result.Error("目标脚本目录落盘后编译失败，已回滚目标脚本。");
        }

        private static void RestoreAppliedTarget(string targetPath, ScriptDraftAuditManifest manifest)
        {
            if (manifest.ExistingFileExisted)
            {
                if (!string.IsNullOrWhiteSpace(manifest.BackupPath) && File.Exists(manifest.BackupPath))
                {
                    File.Copy(manifest.BackupPath, targetPath, overwrite: true);
                }

                return;
            }

            if (File.Exists(targetPath))
            {
                File.Delete(targetPath);
            }
        }

        private static string ResolveScriptsRoot(string scriptsRoot)
        {
            if (string.IsNullOrWhiteSpace(scriptsRoot))
            {
                return string.Empty;
            }

            return Path.GetFullPath(scriptsRoot);
        }

        private static string ResolveTargetPath(string outputPath, string scriptsRoot, string suggestedRelativePath)
        {
            if (!string.IsNullOrWhiteSpace(outputPath))
            {
                return Path.GetFullPath(outputPath);
            }

            if (string.IsNullOrWhiteSpace(scriptsRoot))
            {
                return string.Empty;
            }

            var relativePath = string.IsNullOrWhiteSpace(suggestedRelativePath)
                ? Path.Combine("Generated", "NewScript.cs")
                : suggestedRelativePath;
            return Path.GetFullPath(Path.Combine(scriptsRoot, relativePath));
        }

        private static string ResolveAuditRoot(string auditRoot, string scriptsRoot, string targetPath)
        {
            if (!string.IsNullOrWhiteSpace(auditRoot))
            {
                return Path.GetFullPath(auditRoot);
            }

            if (!string.IsNullOrWhiteSpace(scriptsRoot))
            {
                return Path.Combine(scriptsRoot, AuditDirectoryName);
            }

            if (!string.IsNullOrWhiteSpace(targetPath))
            {
                return Path.Combine(Path.GetDirectoryName(targetPath), AuditDirectoryName);
            }

            return Path.Combine(Path.GetTempPath(), "LyoMir2", AuditDirectoryName);
        }

        private static void ValidateTargetPath(string scriptsRoot, string targetPath)
        {
            if (string.IsNullOrWhiteSpace(targetPath))
            {
                return;
            }

            if (!targetPath.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("AI 草稿目标必须是 .cs 文件: " + targetPath);
            }

            if (!string.IsNullOrWhiteSpace(scriptsRoot) && !IsSameOrChildPath(scriptsRoot, targetPath))
            {
                throw new InvalidOperationException("AI 草稿目标路径越界: " + targetPath);
            }
        }

        private static void ValidateRollbackPaths(ScriptDraftAuditManifest manifest)
        {
            var auditDirectory = Path.GetFullPath(manifest.AuditDirectory ?? string.Empty);
            var targetPath = Path.GetFullPath(manifest.TargetPath ?? string.Empty);
            if (string.IsNullOrWhiteSpace(targetPath))
            {
                throw new InvalidOperationException("清单缺少目标脚本路径。");
            }

            if (!string.IsNullOrWhiteSpace(manifest.ScriptsRoot)
                && !IsSameOrChildPath(Path.GetFullPath(manifest.ScriptsRoot), targetPath))
            {
                throw new InvalidOperationException("清单目标路径不在脚本根目录内: " + targetPath);
            }

            if (!string.IsNullOrWhiteSpace(manifest.BackupPath)
                && !IsSameOrChildPath(auditDirectory, Path.GetFullPath(manifest.BackupPath)))
            {
                throw new InvalidOperationException("清单备份路径不在审计目录内: " + manifest.BackupPath);
            }
        }

        private static string GetBackupRelativePath(string scriptsRoot, string targetPath)
        {
            if (!string.IsNullOrWhiteSpace(scriptsRoot) && IsSameOrChildPath(scriptsRoot, targetPath))
            {
                return Path.GetRelativePath(scriptsRoot, targetPath);
            }

            return Path.GetFileName(targetPath);
        }

        private static bool IsSameOrChildPath(string rootPath, string candidatePath)
        {
            if (string.IsNullOrWhiteSpace(rootPath) || string.IsNullOrWhiteSpace(candidatePath))
            {
                return false;
            }

            var root = Path.GetFullPath(rootPath)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;
            var candidate = Path.GetFullPath(candidatePath);
            return candidate.StartsWith(root, StringComparison.OrdinalIgnoreCase)
                || string.Equals(
                    candidate.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                    root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                    StringComparison.OrdinalIgnoreCase);
        }

        private static string ComputeSha256(string value)
        {
            var bytes = Encoding.UTF8.GetBytes(value ?? string.Empty);
            var hash = SHA256.HashData(bytes);
            return Convert.ToHexString(hash).ToLowerInvariant();
        }

        private static void WriteManifest(string manifestPath, ScriptDraftAuditManifest manifest)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(manifestPath));
            File.WriteAllText(manifestPath, JsonSerializer.Serialize(manifest, JsonOptions), Utf8NoBom);
        }

        private static void TryWriteManifest(
            string manifestPath,
            ScriptDraftAuditManifest manifest,
            ScriptDraftReviewResult result)
        {
            try
            {
                WriteManifest(manifestPath, manifest);
                result.Ok("Manifest=" + manifestPath);
            }
            catch (Exception ex)
            {
                result.Warn("AI 草稿清单写入失败: " + ex.Message);
            }
        }

        private static void TryDeleteDirectory(string path)
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(path) && Directory.Exists(path))
                {
                    Directory.Delete(path, recursive: true);
                }
            }
            catch
            {
            }
        }

        public sealed class ScriptDraftAuditManifest
        {
            public string Id { get; set; } = string.Empty;
            public DateTimeOffset CreatedAt { get; set; }
            public string ProviderName { get; set; } = string.Empty;
            public string ModelName { get; set; } = string.Empty;
            public string RequestKind { get; set; } = string.Empty;
            public string TargetKey { get; set; } = string.Empty;
            public string SuggestedRelativePath { get; set; } = string.Empty;
            public string ScriptsRoot { get; set; } = string.Empty;
            public string TargetPath { get; set; } = string.Empty;
            public string AuditDirectory { get; set; } = string.Empty;
            public string DraftPath { get; set; } = string.Empty;
            public string BackupPath { get; set; } = string.Empty;
            public bool ExistingFileExisted { get; set; }
            public bool Approved { get; set; }
            public string ApprovedBy { get; set; } = string.Empty;
            public string ApprovalReason { get; set; } = string.Empty;
            public bool Applied { get; set; }
            public DateTimeOffset? AppliedAt { get; set; }
            public bool RolledBack { get; set; }
            public DateTimeOffset? RolledBackAt { get; set; }
            public string PromptSha256 { get; set; } = string.Empty;
            public string GeneratedCodeSha256 { get; set; } = string.Empty;
            public string[] Warnings { get; set; } = Array.Empty<string>();
            public string[] GuardIssues { get; set; } = Array.Empty<string>();
            public bool CompileSuccess { get; set; }
            public string[] CompileDiagnostics { get; set; } = Array.Empty<string>();
            public bool PostApplyCompileSuccess { get; set; }
            public string[] PostApplyCompileDiagnostics { get; set; } = Array.Empty<string>();
            public string[] Errors { get; set; } = Array.Empty<string>();
        }
    }
}
