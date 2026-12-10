using System.Text;

namespace GameSvr.Scripting.Ai
{
    public sealed class ScriptDraftScaffolder
    {
        public ScriptDraft CreateDraft(
            ScriptGenerationRequest request,
            ScriptGenerationContext context,
            string prompt,
            string providerName,
            string modelName)
        {
            request ??= new ScriptGenerationRequest();
            context ??= new ScriptGenerationContext();

            var relativePath = BuildRelativePath(request.TargetKey);
            var moduleKey = request.TargetKey?.Trim().Replace('\\', '/') ?? string.Empty;
            var namespaceName = BuildNamespace(moduleKey);
            var className = BuildClassName(relativePath);

            return new ScriptDraft
            {
                Success = true,
                ProviderName = providerName ?? string.Empty,
                ModelName = modelName ?? string.Empty,
                Prompt = prompt ?? string.Empty,
                GeneratedCode = BuildCode(request, moduleKey, namespaceName, className),
                SuggestedRelativePath = relativePath,
                Warnings = BuildWarnings(context)
            };
        }

        private static IReadOnlyList<string> BuildWarnings(ScriptGenerationContext context)
        {
            var warnings = new List<string>();
            if (context.Options != null && !context.Options.Enabled)
            {
                warnings.Add("当前为离线模板草稿，尚未接入真实 AI Provider。");
            }

            return warnings;
        }

        private static string BuildRelativePath(string targetKey)
        {
            if (string.IsNullOrWhiteSpace(targetKey))
            {
                return Path.Combine("Generated", "NewScript.cs");
            }

            var segments = targetKey
                .Trim()
                .Replace('\\', '/')
                .Split('/', StringSplitOptions.RemoveEmptyEntries)
                .Where(segment => segment != "." && segment != "..")
                .Select(SanitizeFileNameSegment)
                .Where(segment => !string.IsNullOrWhiteSpace(segment))
                .ToArray();

            return segments.Length == 0
                ? Path.Combine("Generated", "NewScript.cs")
                : Path.Combine(segments) + ".cs";
        }

        private static string BuildNamespace(string moduleKey)
        {
            var firstSegment = (moduleKey ?? string.Empty)
                .Split(new[] { '/', '\\' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(SanitizeIdentifier)
                .FirstOrDefault(segment => !string.IsNullOrWhiteSpace(segment));

            if (string.IsNullOrWhiteSpace(firstSegment))
            {
                return "LyoMir2Scripts.Generated";
            }

            if (!char.IsLetter(firstSegment[0]) && firstSegment[0] != '_')
            {
                firstSegment = "_" + firstSegment;
            }

            return "LyoMir2Scripts." + firstSegment;
        }

        private static string BuildClassName(string relativePath)
        {
            var name = Path.GetFileNameWithoutExtension(relativePath) ?? "GeneratedScript";
            var sanitized = SanitizeIdentifier(name);
            if (string.IsNullOrWhiteSpace(sanitized))
            {
                return "GeneratedScript";
            }

            if (!char.IsLetter(sanitized[0]) && sanitized[0] != '_')
            {
                sanitized = "_" + sanitized;
            }

            return sanitized;
        }

        private static string BuildCode(ScriptGenerationRequest request, string moduleKey, string namespaceName, string className)
        {
            var sb = new StringBuilder();
            sb.AppendLine("using GameSvr;");
            sb.AppendLine("using GameSvr.Scripting;");
            sb.AppendLine();
            sb.AppendLine($"namespace {namespaceName}");
            sb.AppendLine("{");
            sb.AppendLine($"    [ScriptModule(\"{EscapeForString(moduleKey)}\")]");
            sb.AppendLine($"    public sealed class {className} : IScriptModule");
            sb.AppendLine("    {");
            sb.AppendLine("        public void Register(ScriptRegistry registry)");
            sb.AppendLine("        {");

            foreach (var line in BuildRegisterLines(request.Kind, moduleKey))
            {
                sb.AppendLine("            " + line);
            }

            sb.AppendLine("        }");
            sb.AppendLine();

            foreach (var block in BuildHandlerBlocks(request))
            {
                foreach (var line in block)
                {
                    sb.AppendLine("        " + line);
                }

                sb.AppendLine();
            }

            sb.AppendLine("    }");
            sb.AppendLine("}");
            return sb.ToString().TrimEnd();
        }

        private static IReadOnlyList<string> BuildRegisterLines(ScriptGenerationKind kind, string moduleKey)
        {
            return kind switch
            {
                ScriptGenerationKind.Dialog => new[] { "registry.RegisterOnPlayerTrigger(OnTrigger);", "// 可按需改为 NPC 页面或输入处理模块。" },
                ScriptGenerationKind.DropTable => new[]
                {
                    $"var table = new DropTableDefinition(\"{EscapeForString(string.IsNullOrWhiteSpace(moduleKey) ? "drops/example" : moduleKey)}\");",
                    "// TODO: 按需求填充掉落表，例如 table.Drops.Add(DropEntryDefinition.Item(1, \"金币\", 1));",
                    "registry.RegisterDropTable(table);"
                },
                ScriptGenerationKind.Quest => new[]
                {
                    "registry.RegisterOnPlayerAcceptQuest(OnAcceptQuest);",
                    "registry.RegisterOnPlayerFinishQuest(OnFinishQuest);"
                },
                ScriptGenerationKind.Route => new[] { "// TODO: 构建 RouteDefinition 并调用 registry.RegisterRoute(...)。" },
                ScriptGenerationKind.ValueTable => new[] { "// TODO: 构建 ValueTableDefinition 并调用 registry.RegisterValueTable(...)。" },
                ScriptGenerationKind.NameList => new[] { "// TODO: 构建 NameListDefinition 并调用 registry.RegisterNameList(...)。" },
                ScriptGenerationKind.TextFile => new[] { "// TODO: 构建 TextFileDefinition 并调用 registry.RegisterTextFile(...)。" },
                _ => new[] { "registry.RegisterOnPlayerTrigger(OnTrigger);" }
            };
        }

        private static IReadOnlyList<string[]> BuildHandlerBlocks(ScriptGenerationRequest request)
        {
            return request.Kind switch
            {
                ScriptGenerationKind.Quest => new[]
                {
                    new[]
                    {
                        "private static ScriptHookResult OnAcceptQuest(ScriptContext context, TPlayObject player, int questIndex)",
                        "{",
                        $"    context?.Log(\"[AiDraft] AcceptQuest: {EscapeForString(request.TargetKey)} index=\" + questIndex);",
                        "    return ScriptHookResult.Continue;",
                        "}"
                    },
                    new[]
                    {
                        "private static ScriptHookResult OnFinishQuest(ScriptContext context, TPlayObject player, int questIndex)",
                        "{",
                        $"    context?.Log(\"[AiDraft] FinishQuest: {EscapeForString(request.TargetKey)} index=\" + questIndex);",
                        "    return ScriptHookResult.Continue;",
                        "}"
                    }
                },
                ScriptGenerationKind.DropTable => Array.Empty<string[]>(),
                ScriptGenerationKind.Route => Array.Empty<string[]>(),
                ScriptGenerationKind.ValueTable => Array.Empty<string[]>(),
                ScriptGenerationKind.NameList => Array.Empty<string[]>(),
                ScriptGenerationKind.TextFile => Array.Empty<string[]>(),
                _ => new[]
                {
                    new[]
                    {
                        "private static ScriptHookResult OnTrigger(ScriptContext context, TPlayObject player, string triggerKey)",
                        "{",
                        $"    context?.Log(\"[AiDraft] Trigger: {EscapeForString(request.TargetKey)} trigger=\" + triggerKey);",
                        "    return ScriptHookResult.Continue;",
                        "}"
                    }
                }
            };
        }

        private static string SanitizeIdentifier(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            var sb = new StringBuilder(value.Length);
            foreach (var ch in value)
            {
                sb.Append(char.IsLetterOrDigit(ch) || ch == '_' ? ch : '_');
            }

            return sb.ToString();
        }

        private static string EscapeForString(string value)
        {
            return (value ?? string.Empty).Replace("\\", "\\\\").Replace("\"", "\\\"");
        }

        private static string SanitizeFileNameSegment(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            var invalidChars = Path.GetInvalidFileNameChars();
            var sb = new StringBuilder(value.Length);
            foreach (var ch in value.Trim())
            {
                sb.Append(invalidChars.Contains(ch) ? '_' : ch);
            }

            return sb.ToString();
        }
    }
}
