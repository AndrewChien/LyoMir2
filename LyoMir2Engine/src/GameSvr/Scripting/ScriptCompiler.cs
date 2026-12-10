using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Emit;
using Microsoft.CodeAnalysis.Text;
using GameSvr.Scripting.Debug;
using SystemModule;

namespace GameSvr.Scripting
{
    public sealed class ScriptCompiler
    {
        private static readonly Encoding Utf8Strict = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
        private static readonly byte[] FingerprintSeparator = { 0 };
#pragma warning disable RS2008, RS1032
        private static readonly DiagnosticDescriptor ForbiddenEcsReference = new DiagnosticDescriptor(
            id: "LYOSCRIPT001",
            title: "Scripts may not reference ECS internals",
            messageFormat: "Scripts must use ScriptContext.EcsCommands instead of ECS implementation symbol '{0}'.",
            category: "ScriptBoundary",
            defaultSeverity: DiagnosticSeverity.Error,
            isEnabledByDefault: true);
#pragma warning restore RS2008, RS1032
        private static readonly HashSet<string> ForbiddenScriptAssemblies = new HashSet<string>(
            new[] { "GameSvr.Simulation", "DefaultEcs" },
            StringComparer.OrdinalIgnoreCase);
        private const string ImplicitScriptUsingsSource =
            "global using System;\n" +
            "global using System.Collections.Generic;\n" +
            "global using System.Linq;\n" +
            "global using GameSvr;\n" +
            "global using GameSvr.Scripting;\n" +
            "global using SystemModule;\n";
        private static readonly Lazy<IReadOnlyList<MetadataReference>> CachedMetadataReferences =
            new Lazy<IReadOnlyList<MetadataReference>>(CollectMetadataReferencesCore, isThreadSafe: true);
        private readonly BoundedLruCache<string, SyntaxTreeCacheEntry> _syntaxTreeCache =
            new BoundedLruCache<string, SyntaxTreeCacheEntry>(StringComparer.OrdinalIgnoreCase);
        private readonly BoundedLruCache<string, CSharpCompilation> _symbolCache =
            new BoundedLruCache<string, CSharpCompilation>(StringComparer.Ordinal);
        private readonly BoundedLruCache<string, CompilePayload> _compileResultCache =
            new BoundedLruCache<string, CompilePayload>(StringComparer.Ordinal);

        public bool CacheEnabled { get; set; } = true;
        public int SyntaxTreeCacheMaxEntries { get; set; } = 2048;
        public int SymbolCacheMaxEntries { get; set; } = 8;
        public int CompileResultCacheMaxEntries { get; set; } = 8;

        public ScriptCompileResult CompileFromDirectory(string scriptsRootPath, string assemblyName, bool debugBuild)
        {
            ScriptMainTickIsolation.RejectDynamicCompilation(nameof(CompileFromDirectory));
            return CompileDirectoryCore(scriptsRootPath, assemblyName, debugBuild, instrument: false);
        }

        public ScriptCompileResult CompileInstrumentedFromDirectory(string scriptsRootPath, string assemblyName, bool debugBuild)
        {
            ScriptMainTickIsolation.RejectDynamicCompilation(nameof(CompileInstrumentedFromDirectory));
            return CompileDirectoryCore(scriptsRootPath, assemblyName, debugBuild, instrument: true);
        }

        public ScriptCompileResult CompileFromFiles(string scriptsRootPath, IEnumerable<string> scriptFiles, string assemblyName, bool debugBuild)
        {
            ScriptMainTickIsolation.RejectDynamicCompilation(nameof(CompileFromFiles));
            if (scriptFiles == null)
            {
                throw new ArgumentNullException(nameof(scriptFiles));
            }

            return CompileCore(scriptsRootPath, scriptFiles, assemblyName, debugBuild, instrument: false);
        }

        public ScriptCompileResult CompileInstrumentedFromFiles(string scriptsRootPath, IEnumerable<string> scriptFiles, string assemblyName, bool debugBuild)
        {
            ScriptMainTickIsolation.RejectDynamicCompilation(nameof(CompileInstrumentedFromFiles));
            if (scriptFiles == null)
            {
                throw new ArgumentNullException(nameof(scriptFiles));
            }

            return CompileCore(scriptsRootPath, scriptFiles, assemblyName, debugBuild, instrument: true);
        }

        private ScriptCompileResult CompileDirectoryCore(string scriptsRootPath, string assemblyName, bool debugBuild, bool instrument)
        {
            if (string.IsNullOrWhiteSpace(scriptsRootPath))
            {
                throw new ArgumentException("The script root path cannot be empty.", nameof(scriptsRootPath));
            }

            Directory.CreateDirectory(scriptsRootPath);
            var scriptFiles = Directory.GetFiles(scriptsRootPath, "*.cs", SearchOption.AllDirectories);
            return CompileCore(scriptsRootPath, scriptFiles, assemblyName, debugBuild, instrument);
        }

        private ScriptCompileResult CompileCore(
            string scriptsRootPath,
            IEnumerable<string> scriptFiles,
            string assemblyName,
            bool debugBuild,
            bool instrument)
        {
            if (string.IsNullOrWhiteSpace(scriptsRootPath))
            {
                throw new ArgumentException("The script root path cannot be empty.", nameof(scriptsRootPath));
            }

            var sw = Stopwatch.StartNew();
            var normalizedScriptsRootPath = Path.GetFullPath(scriptsRootPath);
            var syntaxTreeCacheMaxEntries = CacheEnabled ? Math.Max(0, SyntaxTreeCacheMaxEntries) : 0;
            var symbolCacheMaxEntries = CacheEnabled ? Math.Max(0, SymbolCacheMaxEntries) : 0;
            var compileResultCacheMaxEntries = CacheEnabled ? Math.Max(0, CompileResultCacheMaxEntries) : 0;
            ApplyCacheLimits(syntaxTreeCacheMaxEntries, symbolCacheMaxEntries, compileResultCacheMaxEntries);
            var normalizedScriptFiles = scriptFiles
                .Where(path => !string.IsNullOrWhiteSpace(path))
                .Select(Path.GetFullPath)
                .Where(File.Exists)
                .Where(path => ShouldIncludeScriptFile(normalizedScriptsRootPath, path))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            if (normalizedScriptFiles.Length == 0)
            {
                sw.Stop();
                return new ScriptCompileResult(
                    hasScripts: false,
                    success: true,
                    assemblyName: assemblyName,
                    assemblyBytes: Array.Empty<byte>(),
                    pdbBytes: Array.Empty<byte>(),
                    diagnostics: Array.Empty<ScriptDiagnostic>(),
                    elapsedMilliseconds: sw.ElapsedMilliseconds,
                    scriptFileCount: 0);
            }

            Array.Sort(normalizedScriptFiles, StringComparer.OrdinalIgnoreCase);

            var parseOptions = new CSharpParseOptions(
                languageVersion: LanguageVersion.Latest,
                preprocessorSymbols: debugBuild ? new[] { "DEBUG", "SCRIPTING" } : new[] { "SCRIPTING" });

            var compilationOptions = new CSharpCompilationOptions(
                outputKind: OutputKind.DynamicallyLinkedLibrary,
                optimizationLevel: debugBuild ? OptimizationLevel.Debug : OptimizationLevel.Release,
                nullableContextOptions: NullableContextOptions.Disable);

            var syntaxTrees = new List<SyntaxTree>(normalizedScriptFiles.Length + 1)
            {
                CreateImplicitUsingsSyntaxTree(parseOptions)
            };

            using var fingerprintHash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            AppendFingerprint(fingerprintHash, "compiler-cache-v2-ecs-boundary");
            AppendFingerprint(fingerprintHash, debugBuild ? "debug" : "release");
            AppendFingerprint(fingerprintHash, instrument ? "instrumented" : "plain");
            AppendFingerprint(fingerprintHash, ImplicitScriptUsingsSource);

            foreach (var path in normalizedScriptFiles)
            {
                var sourceText = ReadSourceTextWithRetry(path);
                var checksum = Convert.ToHexString(sourceText.GetChecksum().ToArray());
                AppendFingerprint(fingerprintHash, path);
                AppendFingerprint(fingerprintHash, checksum);

                var syntaxCacheKey = path + "|" + (debugBuild ? "D" : "R") + "|" + (instrument ? "I" : "P");
                SyntaxTreeCacheEntry cachedTree = null;
                SyntaxTree tree;
                if (syntaxTreeCacheMaxEntries > 0
                    && _syntaxTreeCache.TryGetValue(syntaxCacheKey, out cachedTree)
                    && string.Equals(cachedTree.Checksum, checksum, StringComparison.Ordinal))
                {
                    ScriptCacheMetrics.RecordHit(ScriptCacheArea.SyntaxTree);
                    tree = cachedTree.Tree;
                }
                else
                {
                    if (syntaxTreeCacheMaxEntries > 0)
                    {
                        ScriptCacheMetrics.RecordMiss(ScriptCacheArea.SyntaxTree);
                        if (cachedTree != null)
                        {
                            ScriptCacheMetrics.RecordInvalidation(ScriptCacheArea.SyntaxTree);
                        }
                    }

                    tree = CSharpSyntaxTree.ParseText(sourceText, parseOptions, path: path);
                    if (instrument)
                    {
                        var instrumenter = new ScriptDebugInstrumenter(path);
                        tree = instrumenter.Instrument(tree);
                    }

                    if (syntaxTreeCacheMaxEntries > 0)
                    {
                        var evicted = _syntaxTreeCache.Set(
                            syntaxCacheKey,
                            new SyntaxTreeCacheEntry(checksum, tree),
                            syntaxTreeCacheMaxEntries);
                        ScriptCacheMetrics.RecordEvictions(ScriptCacheArea.SyntaxTree, evicted);
                    }
                }

                syntaxTrees.Add(tree);
            }

            var fingerprint = Convert.ToHexString(fingerprintHash.GetHashAndReset());
            var resultCacheKey = fingerprint + "|" + (assemblyName ?? string.Empty);
            if (compileResultCacheMaxEntries > 0 && _compileResultCache.TryGetValue(resultCacheKey, out var cachedPayload))
            {
                ScriptCacheMetrics.RecordHit(ScriptCacheArea.CompileResult);
                ScriptCacheMetrics.RecordCompileSkipped();
                sw.Stop();
                return cachedPayload.ToResult(assemblyName, sw.ElapsedMilliseconds, normalizedScriptFiles.Length, fingerprint, fromCache: true);
            }

            if (compileResultCacheMaxEntries > 0)
            {
                ScriptCacheMetrics.RecordMiss(ScriptCacheArea.CompileResult);
            }

            CSharpCompilation compilation;
            if (symbolCacheMaxEntries > 0 && _symbolCache.TryGetValue(fingerprint, out var cachedCompilation))
            {
                ScriptCacheMetrics.RecordHit(ScriptCacheArea.Symbol);
                compilation = cachedCompilation.WithAssemblyName(assemblyName);
            }
            else
            {
                if (symbolCacheMaxEntries > 0)
                {
                    ScriptCacheMetrics.RecordMiss(ScriptCacheArea.Symbol);
                }

                compilation = CSharpCompilation.Create(
                    assemblyName: assemblyName,
                    syntaxTrees: syntaxTrees,
                    references: CachedMetadataReferences.Value,
                    options: compilationOptions);

                if (symbolCacheMaxEntries > 0)
                {
                    var evicted = _symbolCache.Set(fingerprint, compilation, symbolCacheMaxEntries);
                    ScriptCacheMetrics.RecordEvictions(ScriptCacheArea.Symbol, evicted);
                }
            }

            IReadOnlyList<Diagnostic> boundaryDiagnostics = FindForbiddenEcsReferences(compilation);
            if (boundaryDiagnostics.Count > 0)
            {
                var boundaryPayload = new CompilePayload(
                    false,
                    Array.Empty<byte>(),
                    Array.Empty<byte>(),
                    ConvertDiagnostics(boundaryDiagnostics));
                if (compileResultCacheMaxEntries > 0)
                {
                    var evicted = _compileResultCache.Set(resultCacheKey, boundaryPayload, compileResultCacheMaxEntries);
                    ScriptCacheMetrics.RecordEvictions(ScriptCacheArea.CompileResult, evicted);
                }

                sw.Stop();
                return boundaryPayload.ToResult(
                    assemblyName,
                    sw.ElapsedMilliseconds,
                    normalizedScriptFiles.Length,
                    fingerprint,
                    fromCache: false);
            }

            using var peStream = new MemoryStream();
            using var pdbStream = new MemoryStream();
            var emitResult = compilation.Emit(
                peStream: peStream,
                pdbStream: pdbStream,
                options: new EmitOptions(debugInformationFormat: DebugInformationFormat.PortablePdb));
            var diagnostics = ConvertDiagnostics(emitResult.Diagnostics);

            var payload = emitResult.Success
                ? new CompilePayload(true, peStream.ToArray(), pdbStream.ToArray(), diagnostics)
                : new CompilePayload(false, Array.Empty<byte>(), Array.Empty<byte>(), diagnostics);

            if (compileResultCacheMaxEntries > 0)
            {
                var evicted = _compileResultCache.Set(resultCacheKey, payload, compileResultCacheMaxEntries);
                ScriptCacheMetrics.RecordEvictions(ScriptCacheArea.CompileResult, evicted);
            }

            sw.Stop();
            return payload.ToResult(assemblyName, sw.ElapsedMilliseconds, normalizedScriptFiles.Length, fingerprint, fromCache: false);
        }

        private static IReadOnlyList<Diagnostic> FindForbiddenEcsReferences(CSharpCompilation compilation)
        {
            var diagnostics = new List<Diagnostic>();
            var reportedLocations = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (SyntaxTree tree in compilation.SyntaxTrees)
            {
                if (string.Equals(
                    tree.FilePath,
                    "LyoMir2.CSharpScripts.GlobalUsings.g.cs",
                    StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                SemanticModel model = compilation.GetSemanticModel(tree, ignoreAccessibility: true);
                SyntaxNode root = tree.GetRoot();
                foreach (SyntaxNode node in root.DescendantNodesAndSelf())
                {
                    if (node is not NameSyntax && node is not MemberAccessExpressionSyntax)
                    {
                        continue;
                    }

                    SymbolInfo symbolInfo = model.GetSymbolInfo(node);
                    ISymbol symbol = symbolInfo.Symbol;
                    if (symbol == null)
                    {
                        symbol = symbolInfo.CandidateSymbols.FirstOrDefault(IsForbiddenEcsSymbol);
                    }

                    ITypeSymbol type = model.GetTypeInfo(node).Type;
                    ISymbol forbidden = IsForbiddenEcsSymbol(symbol)
                        ? symbol
                        : IsForbiddenEcsSymbol(type)
                            ? type
                            : null;
                    if (forbidden == null)
                    {
                        continue;
                    }

                    Location location = node.GetLocation();
                    string locationKey = (location.SourceTree?.FilePath ?? string.Empty) + "|" + location.SourceSpan.Start;
                    if (!reportedLocations.Add(locationKey))
                    {
                        continue;
                    }

                    diagnostics.Add(Diagnostic.Create(
                        ForbiddenEcsReference,
                        location,
                        forbidden.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat)));
                }
            }

            return diagnostics;
        }

        private static bool IsForbiddenEcsSymbol(ISymbol symbol)
        {
            if (symbol == null)
            {
                return false;
            }

            if (symbol is IAliasSymbol alias)
            {
                symbol = alias.Target;
            }

            string assemblyName = symbol.ContainingAssembly?.Name;
            if (!string.IsNullOrWhiteSpace(assemblyName) && ForbiddenScriptAssemblies.Contains(assemblyName))
            {
                return true;
            }

            string namespaceName = symbol is INamespaceSymbol namespaceSymbol
                ? namespaceSymbol.ToDisplayString()
                : symbol.ContainingNamespace?.ToDisplayString();
            return !string.IsNullOrWhiteSpace(namespaceName) &&
                   (namespaceName.Equals("GameSvr.Simulation", StringComparison.Ordinal) ||
                    namespaceName.StartsWith("GameSvr.Simulation.", StringComparison.Ordinal) ||
                    namespaceName.Equals("DefaultEcs", StringComparison.Ordinal) ||
                    namespaceName.StartsWith("DefaultEcs.", StringComparison.Ordinal));
        }

        private void ApplyCacheLimits(
            int syntaxTreeCacheMaxEntries,
            int symbolCacheMaxEntries,
            int compileResultCacheMaxEntries)
        {
            ScriptCacheMetrics.RecordEvictions(
                ScriptCacheArea.SyntaxTree,
                _syntaxTreeCache.Trim(syntaxTreeCacheMaxEntries));
            ScriptCacheMetrics.RecordEvictions(
                ScriptCacheArea.Symbol,
                _symbolCache.Trim(symbolCacheMaxEntries));
            ScriptCacheMetrics.RecordEvictions(
                ScriptCacheArea.CompileResult,
                _compileResultCache.Trim(compileResultCacheMaxEntries));
        }

        private static void AppendFingerprint(IncrementalHash hash, string value)
        {
            var bytes = Utf8Strict.GetBytes(value ?? string.Empty);
            hash.AppendData(bytes);
            hash.AppendData(FingerprintSeparator);
        }

        private sealed class SyntaxTreeCacheEntry
        {
            public SyntaxTreeCacheEntry(string checksum, SyntaxTree tree)
            {
                Checksum = checksum;
                Tree = tree;
            }

            public string Checksum { get; }
            public SyntaxTree Tree { get; }
        }

        private sealed class CompilePayload
        {
            public CompilePayload(
                bool success,
                byte[] assemblyBytes,
                byte[] pdbBytes,
                IReadOnlyList<ScriptDiagnostic> diagnostics)
            {
                Success = success;
                AssemblyBytes = assemblyBytes;
                PdbBytes = pdbBytes;
                Diagnostics = diagnostics;
            }

            public bool Success { get; }
            public byte[] AssemblyBytes { get; }
            public byte[] PdbBytes { get; }
            public IReadOnlyList<ScriptDiagnostic> Diagnostics { get; }

            public ScriptCompileResult ToResult(
                string assemblyName,
                long elapsedMilliseconds,
                int scriptFileCount,
                string fingerprint,
                bool fromCache)
            {
                return new ScriptCompileResult(
                    hasScripts: true,
                    success: Success,
                    assemblyName: assemblyName,
                    assemblyBytes: AssemblyBytes,
                    pdbBytes: PdbBytes,
                    diagnostics: Diagnostics,
                    elapsedMilliseconds: elapsedMilliseconds,
                    scriptFileCount: scriptFileCount,
                    fromCache: fromCache,
                    fingerprint: fingerprint);
            }
        }

        private static bool ShouldIncludeScriptFile(string scriptsRootPath, string scriptFilePath)
        {
            try
            {
                var root = Path.GetFullPath(scriptsRootPath)
                    .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
                var fullPath = Path.GetFullPath(scriptFilePath);
                if (!fullPath.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }

                var relative = fullPath.Substring(root.Length);
                var segments = relative.Split(
                    new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
                    StringSplitOptions.RemoveEmptyEntries);

                for (var i = 0; i < segments.Length - 1; i++)
                {
                    if (segments[i].StartsWith("_", StringComparison.Ordinal))
                    {
                        return false;
                    }
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        private static SyntaxTree CreateImplicitUsingsSyntaxTree(CSharpParseOptions parseOptions)
        {
            return CSharpSyntaxTree.ParseText(
                SourceText.From(ImplicitScriptUsingsSource, Utf8Strict),
                parseOptions,
                path: "LyoMir2.CSharpScripts.GlobalUsings.g.cs");
        }

        private static IReadOnlyList<MetadataReference> CollectMetadataReferencesCore()
        {
            var references = new List<MetadataReference>();
            var added = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            AddReferenceFromAssemblyLocation(references, added, typeof(object).Assembly);
            AddReferenceFromAssemblyLocation(references, added, typeof(Enumerable).Assembly);
            AddReferenceFromAssemblyLocation(references, added, typeof(ScriptCompiler).Assembly);
            AddReferenceFromAssemblyLocation(references, added, typeof(M2Share).Assembly);
            AddReferenceFromAssemblyLocation(references, added, typeof(SystemModule.Grobal2).Assembly);

            var tpa = AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string;
            if (!string.IsNullOrWhiteSpace(tpa))
            {
                foreach (var path in tpa.Split(Path.PathSeparator))
                {
                    if (string.IsNullOrWhiteSpace(path) || !File.Exists(path) || !added.Add(path))
                    {
                        continue;
                    }

                    references.Add(MetadataReference.CreateFromFile(path));
                }
            }

            return references.ToArray();
        }

        private static void AddReferenceFromAssemblyLocation(List<MetadataReference> references, HashSet<string> added, Assembly assembly)
        {
            if (assembly == null)
            {
                return;
            }

            var location = assembly.Location;
            if (string.IsNullOrWhiteSpace(location) || !File.Exists(location) || !added.Add(location))
            {
                return;
            }

            references.Add(MetadataReference.CreateFromFile(location));
        }

        private static SourceText ReadSourceTextWithRetry(string path)
        {
            const int maxRetries = 5;
            const int delayMs = 80;

            for (var attempt = 0; attempt < maxRetries; attempt++)
            {
                try
                {
                    return ReadSourceText(path);
                }
                catch (IOException)
                {
                    Thread.Sleep(delayMs);
                }
                catch (UnauthorizedAccessException)
                {
                    Thread.Sleep(delayMs);
                }
            }

            return ReadSourceText(path);
        }

        private static SourceText ReadSourceText(string path)
        {
            var bytes = ReadAllBytesShared(path);
            try
            {
                var text = Utf8Strict.GetString(bytes);
                if (text.Length > 0 && text[0] == '\uFEFF')
                {
                    text = text.Substring(1);
                }

                return SourceText.From(text, Utf8Strict);
            }
            catch (DecoderFallbackException)
            {
                var gbk = LegacyProtocolEncoding.Gb2312;
                return SourceText.From(gbk.GetString(bytes), gbk);
            }
        }

        private static byte[] ReadAllBytesShared(string path)
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var ms = new MemoryStream();
            stream.CopyTo(ms);
            return ms.ToArray();
        }

        private static IReadOnlyList<ScriptDiagnostic> ConvertDiagnostics(IEnumerable<Diagnostic> diagnostics)
        {
            var list = new List<ScriptDiagnostic>();
            foreach (var d in diagnostics)
            {
                if (d.Severity == DiagnosticSeverity.Hidden)
                {
                    continue;
                }

                var filePath = string.Empty;
                var line = 0;
                var column = 0;

                if (d.Location != Location.None && d.Location.IsInSource)
                {
                    var span = d.Location.GetLineSpan();
                    filePath = span.Path ?? string.Empty;
                    line = span.StartLinePosition.Line + 1;
                    column = span.StartLinePosition.Character + 1;
                }

                list.Add(new ScriptDiagnostic(d.Id, d.Severity.ToString(), d.GetMessage(), filePath, line, column));
            }

            return list;
        }
    }
}
