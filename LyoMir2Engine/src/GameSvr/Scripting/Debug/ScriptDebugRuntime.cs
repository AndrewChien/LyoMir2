using System.Reflection;
using SystemModule.Common;

namespace GameSvr.Scripting.Debug
{
    public sealed class ScriptDebugRuntime : IDisposable
    {
        private readonly BoundedSerialExecutor _gate = new BoundedSerialExecutor(4);
        private readonly ScriptCompiler _compiler = new ScriptCompiler();
        private readonly ScriptContext _context = new ScriptContext();
        private ScriptLoadContext _loadContext;
        private ScriptRegistry _registry = new ScriptRegistry();
        private long _compileCounter;

        public ScriptContext Context => _context;

        public ScriptRegistry Registry => _registry;

        public ScriptCompileResult LastCompileResult { get; private set; }

        public string LastError { get; private set; } = string.Empty;

        public void ReloadInstrumented(string scriptsRootPath)
        {
            if (string.IsNullOrWhiteSpace(scriptsRootPath))
            {
                throw new ArgumentException("脚本根目录不能为空。", nameof(scriptsRootPath));
            }

            _gate.Execute(() =>
            {
                var attempt = Interlocked.Increment(ref _compileCounter);
                var assemblyName = "LyoMir2Scripts_Debug_" + attempt;

                var result = _compiler.CompileInstrumentedFromDirectory(
                    scriptsRootPath: scriptsRootPath,
                    assemblyName: assemblyName,
                    debugBuild: true);

                LastCompileResult = result;

                if (!result.Success)
                {
                    LastError = $"脚本插桩编译失败（{result.ElapsedMilliseconds}ms，files={result.ScriptFileCount}）";
                    ReplaceRegistry(new ScriptRegistry(), unload: true);
                    return;
                }

                if (!result.HasScripts)
                {
                    LastError = string.Empty;
                    ReplaceRegistry(new ScriptRegistry(), unload: true);
                    return;
                }

                ScriptLoadContext newContext = null;
                ScriptRegistry newRegistry = null;

                try
                {
                    newContext = new ScriptLoadContext();
                    Assembly assembly;
                    using (var peStream = new MemoryStream(result.AssemblyBytes))
                    using (var pdbStream = new MemoryStream(result.PdbBytes))
                    {
                        assembly = newContext.LoadFromStream(peStream, pdbStream);
                    }

                    newRegistry = new ScriptRegistry();
                    ScriptManager.RegisterModules(assembly, newRegistry);
                }
                catch (Exception ex)
                {
                    ScriptManager.TryUnload(newContext);
                    LastError = "脚本插桩加载失败：" + ex;
                    ReplaceRegistry(new ScriptRegistry(), unload: true);
                    return;
                }

                LastError = string.Empty;
                ReplaceRegistry(newRegistry, unload: true, newContext: newContext);
            });
        }

        public bool TryInvoke<TDelegate>(string key, Func<TDelegate, bool> invoke) where TDelegate : Delegate
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return false;
            }

            if (invoke == null)
            {
                throw new ArgumentNullException(nameof(invoke));
            }

            var registry = _registry;
            if (!registry.TryGetHandler<TDelegate>(key, out var handler))
            {
                return false;
            }

            try
            {
                return invoke(handler);
            }
            catch (Exception ex)
            {
                M2Share.MainOutMessage("[CSharpScriptsDebug] Hook 执行异常：" + ex);
                return false;
            }
        }

        private void ReplaceRegistry(ScriptRegistry registry, bool unload, ScriptLoadContext newContext = null)
        {
            var oldContext = _loadContext;
            _loadContext = newContext;
            _registry = registry ?? new ScriptRegistry();

            if (unload)
            {
                ScriptManager.TryUnload(oldContext);
            }
        }

        public void Dispose()
        {
            _gate.Execute(() => ReplaceRegistry(new ScriptRegistry(), unload: true));
        }
    }
}
