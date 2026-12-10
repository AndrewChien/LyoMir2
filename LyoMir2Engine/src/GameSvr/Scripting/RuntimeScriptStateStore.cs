using System.Text;
using System.Text.Json;

namespace GameSvr.Scripting
{
    internal sealed class RuntimeScriptStateLoadResult
    {
        public int NameListCount { get; set; }
        public int ValueTableCount { get; set; }
        public bool Loaded => NameListCount > 0 || ValueTableCount > 0;
    }

    internal static class RuntimeScriptStateStore
    {
        private static readonly SystemModule.Common.BoundedSerialExecutor IoExecutor = new SystemModule.Common.BoundedSerialExecutor(128);
        private static readonly Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true
        };

        public static string ResolveDefaultFilePath(string scriptsRootPath = null)
        {
            var envirRoot = string.Empty;
            if (!string.IsNullOrWhiteSpace(M2Share.sConfigPath) && M2Share.g_Config != null)
            {
                envirRoot = Path.Combine(M2Share.sConfigPath, M2Share.g_Config.sEnvirDir ?? string.Empty);
            }
            else if (!string.IsNullOrWhiteSpace(scriptsRootPath))
            {
                var fullScriptsRoot = Path.GetFullPath(scriptsRootPath);
                envirRoot = string.Equals(Path.GetFileName(fullScriptsRoot), "CSharpScripts", StringComparison.OrdinalIgnoreCase)
                    ? Directory.GetParent(fullScriptsRoot)?.FullName ?? fullScriptsRoot
                    : fullScriptsRoot;
            }
            else
            {
                envirRoot = AppContext.BaseDirectory;
            }

            return Path.Combine(Path.GetFullPath(envirRoot), "CSharpRuntimeState", "runtime-state.json");
        }

        public static void Save(ScriptRegistry registry, string filePath)
        {
            if (registry == null || string.IsNullOrWhiteSpace(filePath))
            {
                return;
            }

            var document = BuildDocument(registry);
            IoExecutor.Execute(() =>
            {
                var fullPath = Path.GetFullPath(filePath);
                Directory.CreateDirectory(Path.GetDirectoryName(fullPath) ?? ".");
                var tempPath = fullPath + ".tmp";
                var json = JsonSerializer.Serialize(document, JsonOptions);
                File.WriteAllText(tempPath, json, Utf8NoBom);
                File.Move(tempPath, fullPath, overwrite: true);
            });
        }

        public static RuntimeScriptStateLoadResult LoadInto(ScriptRegistry registry, string filePath)
        {
            var result = new RuntimeScriptStateLoadResult();
            if (registry == null || string.IsNullOrWhiteSpace(filePath))
            {
                return result;
            }

            var fullPath = Path.GetFullPath(filePath);
            if (!File.Exists(fullPath))
            {
                return result;
            }

            RuntimeScriptStateDocument document = IoExecutor.Execute(() =>
            {
                var json = File.ReadAllText(fullPath, Encoding.UTF8);
                return JsonSerializer.Deserialize<RuntimeScriptStateDocument>(json, JsonOptions);
            });

            if (document == null)
            {
                return result;
            }

            foreach (var state in document.NameLists ?? new List<NameListState>())
            {
                if (string.IsNullOrWhiteSpace(state.Key))
                {
                    continue;
                }

                var definition = new NameListDefinition(state.Key);
                foreach (var value in state.Values ?? new List<string>())
                {
                    definition.Add(value);
                }

                registry.RestoreRuntimeNameListState(definition);
                result.NameListCount++;
            }

            foreach (var state in document.ValueTables ?? new List<ValueTableState>())
            {
                if (string.IsNullOrWhiteSpace(state.Key))
                {
                    continue;
                }

                var definition = new ValueTableDefinition(state.Key);
                foreach (var section in state.Sections ?? new List<ValueSectionState>())
                {
                    foreach (var value in section.Values ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase))
                    {
                        definition.Set(section.Name ?? string.Empty, value.Key, value.Value);
                    }
                }

                registry.RestoreRuntimeValueTableState(definition);
                result.ValueTableCount++;
            }

            return result;
        }

        private static RuntimeScriptStateDocument BuildDocument(ScriptRegistry registry)
        {
            var document = new RuntimeScriptStateDocument
            {
                Version = 1
            };

            foreach (var definition in registry.GetRuntimeNameListState())
            {
                document.NameLists.Add(new NameListState
                {
                    Key = definition.Key,
                    Values = definition.Values.ToList()
                });
            }

            foreach (var definition in registry.GetRuntimeValueTableState())
            {
                var table = new ValueTableState
                {
                    Key = definition.Key
                };

                foreach (var section in definition.GetSections())
                {
                    var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    foreach (var value in section.Value)
                    {
                        values[value.Key] = value.Value;
                    }

                    table.Sections.Add(new ValueSectionState
                    {
                        Name = section.Key,
                        Values = values
                    });
                }

                document.ValueTables.Add(table);
            }

            return document;
        }

        private sealed class RuntimeScriptStateDocument
        {
            public int Version { get; set; }
            public List<NameListState> NameLists { get; set; } = new List<NameListState>();
            public List<ValueTableState> ValueTables { get; set; } = new List<ValueTableState>();
        }

        private sealed class NameListState
        {
            public string Key { get; set; } = string.Empty;
            public List<string> Values { get; set; } = new List<string>();
        }

        private sealed class ValueTableState
        {
            public string Key { get; set; } = string.Empty;
            public List<ValueSectionState> Sections { get; set; } = new List<ValueSectionState>();
        }

        private sealed class ValueSectionState
        {
            public string Name { get; set; } = string.Empty;
            public Dictionary<string, string> Values { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }
    }
}
