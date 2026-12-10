using System.Buffers.Binary;
using System.Text;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class UnsafeIntrinsicsPolicyTests
{
    [Fact]
    public void AllSolutionProjectsDisableUnsafeCompilation()
    {
        string[] projects = SolutionProjectPaths().ToArray();

        Assert.Equal(29, projects.Length);
        foreach (string project in projects)
        {
            XDocument document = XDocument.Load(project);
            Assert.DoesNotContain(document.Descendants("AllowUnsafeBlocks"), element =>
                bool.TryParse(element.Value, out bool enabled) && enabled);
        }
    }

    [Fact]
    public void ProductionSourcesContainNeitherUnsafeSyntaxNorExplicitIntrinsics()
    {
        string benchmark = RepositoryPath("Performance", "Benchmarks", "Performance.Benchmarks.csproj");
        var sourceFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (string project in SolutionProjectPaths().Where(path =>
                     !string.Equals(path, benchmark, StringComparison.OrdinalIgnoreCase)))
        {
            foreach (string source in EnumerateSources(Path.GetDirectoryName(project)!))
            {
                sourceFiles.Add(source);
            }
        }

        string intrinsicsNamespace = string.Concat("System.Runtime.", "Intrinsics");
        foreach (string source in sourceFiles.OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
        {
            string text = File.ReadAllText(source);
            Assert.DoesNotContain(intrinsicsNamespace, text, StringComparison.Ordinal);

            if (!text.Contains("unsafe", StringComparison.Ordinal))
            {
                continue;
            }

            SyntaxNode root = CSharpSyntaxTree.ParseText(text, path: source).GetRoot();
            SyntaxToken unsafeToken = root.DescendantTokens().FirstOrDefault(token =>
                token.IsKind(SyntaxKind.UnsafeKeyword));
            Assert.True(unsafeToken.RawKind == 0, $"Production unsafe syntax is prohibited: {source}");
            Assert.Empty(root.DescendantNodes().OfType<PointerTypeSyntax>());
            Assert.Empty(root.DescendantNodes().OfType<FunctionPointerTypeSyntax>());
        }
    }

    [Fact]
    public void LegacyStringBufferEncodingRemainsManagedAndWireEquivalent()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        Assert.Equal([0], HUtil32.StringToByteAry(string.Empty, out int emptyLength));
        Assert.Equal(0, emptyLength);

        byte[] singleByte = HUtil32.StringToByteAry("A\u00ff", out int singleByteLength);
        Assert.Equal(2, singleByteLength);
        Assert.Equal([0, 0x41, 0xff], singleByte);

        const string chineseText = "传奇";
        byte[] expectedChinese = Encoding.GetEncoding("gb2312").GetBytes(chineseText);
        byte[] chinese = HUtil32.StringToByteAry(chineseText, out int chineseLength);
        Assert.Equal(expectedChinese.Length, chineseLength);
        Assert.Equal(0, chinese[0]);
        Assert.Equal(expectedChinese, chinese.AsSpan(1).ToArray());
    }

    [Fact]
    public void MagicFirePayloadUsesManagedExplicitLittleEndianEncoding()
    {
        string source = File.ReadAllText(RepositoryPath("GameSvr", "Players", "TPlayObject.Message.cs"));

        Assert.Contains(
            "BinaryPrimitives.WriteInt32LittleEndian(by, ProcessMsg.nParam3);",
            source,
            StringComparison.Ordinal);
        SyntaxNode root = CSharpSyntaxTree.ParseText(source).GetRoot();
        Assert.DoesNotContain(root.DescendantTokens(), token => token.IsKind(SyntaxKind.UnsafeKeyword));

        Span<byte> payload = stackalloc byte[sizeof(int)];
        BinaryPrimitives.WriteInt32LittleEndian(payload, 0x12345678);
        Assert.Equal([0x78, 0x56, 0x34, 0x12], payload.ToArray());
    }

    [Fact]
    public void IntrinsicsRemainAnIsolatedGuardedBenchmarkWithManagedFallbacks()
    {
        string source = File.ReadAllText(RepositoryPath(
            "Performance",
            "Benchmarks",
            "VectorizationEvaluation.cs"));
        XDocument project = XDocument.Load(RepositoryPath(
            "Performance",
            "Benchmarks",
            "Performance.Benchmarks.csproj"));

        Assert.Equal("false", project.Descendants("AllowUnsafeBlocks").Single().Value);
        Assert.Contains("Avx2.IsSupported", source, StringComparison.Ordinal);
        Assert.Contains("return DistanceScalar", source, StringComparison.Ordinal);
        Assert.Contains("return VisibilityScalar", source, StringComparison.Ordinal);
        Assert.Contains("return AbilityScalar", source, StringComparison.Ordinal);

        string profile = File.ReadAllText(RepositoryPath(
            "Performance",
            "Baselines",
            "hotspots-20260712.md"));
        Assert.DoesNotContain("StringToByteAry", profile, StringComparison.Ordinal);
        Assert.DoesNotContain("SBytePtrToString", profile, StringComparison.Ordinal);
        Assert.DoesNotContain("RM_MAGICFIRE", profile, StringComparison.Ordinal);
    }

    private static IEnumerable<string> SolutionProjectPaths()
    {
        string root = FindRepositoryRoot();
        foreach (string line in File.ReadLines(Path.Combine(root, "LyoMir2.sln")))
        {
            string[] fields = line.Split('"');
            if (fields.Length <= 5 || !fields[5].EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            string relativePath = fields[5]
                .Replace('\\', Path.DirectorySeparatorChar)
                .Replace('/', Path.DirectorySeparatorChar);
            yield return Path.GetFullPath(Path.Combine(root, relativePath));
        }
    }

    private static IEnumerable<string> EnumerateSources(string directory)
    {
        foreach (string file in Directory.EnumerateFiles(directory, "*.cs", SearchOption.TopDirectoryOnly))
        {
            yield return file;
        }

        foreach (string child in Directory.EnumerateDirectories(directory))
        {
            string name = Path.GetFileName(child);
            if (string.Equals(name, "bin", StringComparison.OrdinalIgnoreCase)
                || string.Equals(name, "obj", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            foreach (string file in EnumerateSources(child))
            {
                yield return file;
            }
        }
    }

    private static string RepositoryPath(params string[] segments) =>
        Path.Combine(new[] { FindRepositoryRoot() }.Concat(segments).ToArray());

    private static string FindRepositoryRoot()
    {
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln")))
            {
                return directory.FullName;
            }
        }
        throw new DirectoryNotFoundException("Unable to locate the repository root.");
    }
}
