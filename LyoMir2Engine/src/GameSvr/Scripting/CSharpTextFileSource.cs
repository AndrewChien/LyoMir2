using SystemModule.Common;

namespace GameSvr.Scripting
{
    public static class CSharpTextFileSource
    {
        private static readonly bool LegacyTextFileBridgeEnabled = false;

        public static bool CanLoad(string logicKey)
        {
            if (!LegacyTextFileBridgeEnabled)
            {
                return false;
            }

            if (!LogicKey.TryNormalize(logicKey, out var normalizedKey))
            {
                return false;
            }

            if (!IsScriptRuntimeActive() || !ScriptDispatchPolicy.ShouldTryCSharp(normalizedKey))
            {
                return false;
            }

            var registry = M2Share.CSharpScriptManager?.CurrentRegistry;
            return registry?.TextFiles != null
                   && registry.TextFiles.TryGet(normalizedKey, out var definition)
                   && definition != null;
        }

        public static bool TryLoadStringList(string logicKey, string source, out StringList lines)
        {
            lines = null;

            if (!TryLoadLines(logicKey, source, out var sourceLines))
            {
                return false;
            }

            lines = new StringList(sourceLines.Count);
            for (var i = 0; i < sourceLines.Count; i++)
            {
                lines.AppendText(sourceLines[i]);
            }

            return true;
        }

        public static bool TryLoadLines(string logicKey, string source, out IReadOnlyList<string> lines)
        {
            lines = null;

            if (!LegacyTextFileBridgeEnabled)
            {
                return false;
            }

            if (!TryResolve(logicKey, source, out var definition, out var normalizedKey, out _))
            {
                return false;
            }

            var result = new List<string>(definition.Lines.Count);
            for (var i = 0; i < definition.Lines.Count; i++)
            {
                result.Add(definition.Lines[i] ?? string.Empty);
            }

            lines = result;
            CSharpTextFileUsageTracker.Record(normalizedKey, source, result.Count);
            M2Share.MainOutMessage("[CSharpScripts] 已从 C# TextFileDefinition 加载脚本源: key="
                + normalizedKey
                + " lines="
                + result.Count
                + " source="
                + NormalizeSource(source));
            return true;
        }

        public static bool ShouldBlockDiskRead(string logicKey, string source, out string normalizedKey)
        {
            normalizedKey = string.Empty;
            if (!ScriptModePolicy.ShouldBlockTxtScript(logicKey))
            {
                return false;
            }

            if (!LogicKey.TryNormalize(logicKey, out normalizedKey))
            {
                return true;
            }

            M2Share.MainOutMessage("[Scripts] 当前模式为仅 C#，跳过磁盘 txt 脚本: key="
                + normalizedKey
                + " source="
                + NormalizeSource(source));
            return true;
        }

        private static bool TryResolve(
            string logicKey,
            string source,
            out TextFileDefinition definition,
            out string normalizedKey,
            out bool blocked)
        {
            definition = null;
            normalizedKey = string.Empty;
            blocked = false;

            if (!LogicKey.TryNormalize(logicKey, out normalizedKey))
            {
                return false;
            }

            if (!IsScriptRuntimeActive())
            {
                return false;
            }

            if (ScriptDispatchPolicy.ShouldTryCSharp(normalizedKey))
            {
                var registry = M2Share.CSharpScriptManager?.CurrentRegistry;
                if (registry?.TextFiles != null && registry.TextFiles.TryGet(normalizedKey, out definition))
                {
                    return definition != null;
                }

                if (ScriptModePolicy.ShouldBlockTxtScript(normalizedKey))
                {
                    blocked = true;
                    M2Share.MainOutMessage("[Scripts] 当前模式为仅 C#，C# TextFileDefinition 缺失: key="
                        + normalizedKey
                        + " source="
                        + NormalizeSource(source));
                }

                return false;
            }

            if (ScriptModePolicy.ShouldBlockTxtScript(normalizedKey))
            {
                blocked = true;
                M2Share.MainOutMessage("[Scripts] 当前模式为仅 C#，当前策略跳过 C# TextFileDefinition: key="
                    + normalizedKey
                    + " source="
                    + NormalizeSource(source));
            }

            return false;
        }

        private static bool IsScriptRuntimeActive()
        {
            return (M2Share.g_Config?.CSharpScriptsEnabled ?? false)
                   && (M2Share.CSharpScriptManager?.Enabled ?? false);
        }

        private static string NormalizeSource(string source)
        {
            return string.IsNullOrWhiteSpace(source) ? "unknown" : source.Trim();
        }
    }
}
