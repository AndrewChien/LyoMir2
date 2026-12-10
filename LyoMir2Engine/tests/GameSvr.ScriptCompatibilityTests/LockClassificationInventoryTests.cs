using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class LockClassificationInventoryTests
{
    private const string ScopeVariableName = "__lyoLockScope";

    private static readonly HashSet<string> Categories = new(StringComparer.Ordinal)
    {
        "必要",
        "所有权消除",
        "快照替代",
        "可分片"
    };

    [Fact]
    public void ProductionLocksAreCompletelyClassifiedAndUseCanonicalDiagnosticsWrappers()
    {
        var root = FindRepositoryRoot();
        var manifestPath = Path.Combine(root, "docs", "Architecture", "Concurrency", "lock-classification-v1.json");
        var manifest = JsonSerializer.Deserialize<LockClassificationManifest>(
                           File.ReadAllText(manifestPath),
                           new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                       ?? throw new InvalidDataException($"无法读取 lock 分类清单：{manifestPath}");

        Assert.Equal(2, manifest.SchemaVersion);
        Assert.Equal(416, manifest.TotalOccurrences);
        Assert.Equal(101, manifest.TotalGroups);
        Assert.Equal(manifest.TotalGroups, manifest.Entries.Count);
        Assert.Equal(manifest.Entries.Count, manifest.Entries.Select(CreateKey).Distinct(StringComparer.Ordinal).Count());

        var orderedRanks = manifest.Entries.Select(entry => entry.OrderRank).OrderBy(rank => rank).ToArray();
        Assert.Equal(Enumerable.Range(1, manifest.TotalGroups), orderedRanks);

        foreach (var entry in manifest.Entries)
        {
            Assert.True(Categories.Contains(entry.Category), $"未知 lock 分类：{entry.Path} | {entry.Expression} | {entry.Category}");
            Assert.True(entry.ExpectedOccurrences > 0, $"lock 出现次数必须为正数：{entry.Path} | {entry.Expression}");
            Assert.False(string.IsNullOrWhiteSpace(entry.Rationale), $"lock 分类缺少理由：{entry.Path} | {entry.Expression}");
            Assert.NotEmpty(entry.Members);
            Assert.InRange(entry.OrderRank, 1, manifest.TotalGroups);
        }

        var expectedEntries = manifest.Entries.ToDictionary(CreateKey, StringComparer.Ordinal);
        var actualSites = ScanProductionLocks(root, expectedEntries);
        var actualGroups = actualSites
            .GroupBy(site => CreateKey(site.Path, site.Expression), StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);
        var expectedGroups = manifest.Entries.ToDictionary(CreateKey, entry => entry.ExpectedOccurrences, StringComparer.Ordinal);

        Assert.Equal(manifest.TotalOccurrences, actualSites.Count);
        Assert.Equal(manifest.TotalOccurrences, actualGroups.Values.Sum());
        Assert.Equal(manifest.TotalGroups, actualGroups.Count);
        Assert.Equal(expectedGroups.Count, actualGroups.Count);

        foreach (var expected in expectedGroups)
        {
            Assert.True(
                actualGroups.TryGetValue(expected.Key, out var actualCount),
                $"分类清单中的 lock 已不存在或表达式变化：{expected.Key}");
            Assert.True(
                expected.Value == actualCount,
                $"lock 出现次数变化，必须重新分类：{expected.Key}，期望 {expected.Value}，实际 {actualCount}");
        }

        foreach (var actual in actualGroups)
        {
            Assert.True(expectedGroups.ContainsKey(actual.Key), $"发现未分类的新 lock：{actual.Key}，出现 {actual.Value} 次");
        }

        AssertCategoryTotals(manifest, actualGroups);

        var csvPath = Path.Combine(root, "docs", "Architecture", "Concurrency", "lock-sites-20260713.csv");
        var csvLines = File.ReadAllLines(csvPath);
        Assert.Equal(manifest.TotalOccurrences + 1, csvLines.Length);
        Assert.Equal("\"Path\",\"Line\",\"Column\",\"Type\",\"Member\",\"Expression\",\"Category\",\"GroupOccurrences\"", csvLines[0]);
        foreach (var category in Categories)
        {
            var csvCount = csvLines.Skip(1).Count(line => line.Contains($",\"{category}\",", StringComparison.Ordinal));
            Assert.Equal(manifest.CategoryOccurrenceTotals[category], csvCount);
        }
    }

    private static void AssertCategoryTotals(
        LockClassificationManifest manifest,
        IReadOnlyDictionary<string, int> actualGroups)
    {
        foreach (var category in Categories)
        {
            var entries = manifest.Entries.Where(entry => string.Equals(entry.Category, category, StringComparison.Ordinal)).ToArray();
            Assert.True(manifest.CategoryGroupTotals.TryGetValue(category, out var expectedGroupTotal));
            Assert.True(manifest.CategoryOccurrenceTotals.TryGetValue(category, out var expectedOccurrenceTotal));
            Assert.Equal(expectedGroupTotal, entries.Length);
            Assert.Equal(expectedOccurrenceTotal, entries.Sum(entry => actualGroups[CreateKey(entry)]));
        }

        Assert.Equal(manifest.TotalGroups, manifest.CategoryGroupTotals.Values.Sum());
        Assert.Equal(manifest.TotalOccurrences, manifest.CategoryOccurrenceTotals.Values.Sum());
    }

    private static IReadOnlyList<LockSite> ScanProductionLocks(
        string root,
        IReadOnlyDictionary<string, LockClassificationEntry> expectedEntries)
    {
        var sites = new List<LockSite>();
        foreach (var file in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
                     .OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
        {
            var relativePath = Path.GetRelativePath(root, file).Replace('\\', '/');
            if (IsExcluded(relativePath))
            {
                continue;
            }

            var syntaxTree = CSharpSyntaxTree.ParseText(File.ReadAllText(file), path: file);
            foreach (var statement in syntaxTree.GetRoot().DescendantNodes().OfType<LockStatementSyntax>())
            {
                var position = syntaxTree.GetLineSpan(statement.Span).StartLinePosition;
                string location = $"{relativePath}:{position.Line + 1}:{position.Character + 1}";
                var wrapper = ParseCanonicalWrapper(statement, relativePath, location);
                string key = CreateKey(relativePath, wrapper.Expression);
                if (!expectedEntries.TryGetValue(key, out var expected))
                {
                    throw new InvalidDataException($"{location} 发现未分类的新 lock：{key}");
                }

                if (wrapper.OrderRank != expected.OrderRank)
                {
                    throw new InvalidDataException(
                        $"{location} LockDiagnostics rank 与清单不一致：期望 {expected.OrderRank}，实际 {wrapper.OrderRank}");
                }

                string expectedName = $"{relativePath} :: {wrapper.Expression}";
                if (!string.Equals(wrapper.Name, expectedName, StringComparison.Ordinal))
                {
                    throw new InvalidDataException(
                        $"{location} LockDiagnostics name 与冻结名称不一致：期望 '{expectedName}'，实际 '{wrapper.Name}'");
                }

                sites.Add(new LockSite(relativePath, wrapper.Expression));
            }
        }

        return sites;
    }

    private static LockWrapper ParseCanonicalWrapper(
        LockStatementSyntax statement,
        string relativePath,
        string location)
    {
        if (statement.Expression is not MemberAccessExpressionSyntax lockTarget
            || lockTarget.Expression is not IdentifierNameSyntax lockScopeIdentifier
            || !string.Equals(lockScopeIdentifier.Identifier.ValueText, ScopeVariableName, StringComparison.Ordinal)
            || !string.Equals(lockTarget.Name.Identifier.ValueText, "Target", StringComparison.Ordinal))
        {
            throw new InvalidDataException($"{location} 生产 lock 未使用 {ScopeVariableName}.Target");
        }

        if (statement.Statement is not BlockSyntax lockBody || lockBody.Statements.Count == 0)
        {
            throw new InvalidDataException($"{location} lock 必须使用块并以 MarkAcquired 开始");
        }

        if (!IsMarkAcquired(lockBody.Statements[0]))
        {
            throw new InvalidDataException($"{location} lock 体第一条语句必须是 {ScopeVariableName}.MarkAcquired()");
        }

        var rawWait = lockBody.DescendantNodes()
            .OfType<InvocationExpressionSyntax>()
            .FirstOrDefault(IsRawMonitorWait);
        if (rawWait != null)
        {
            throw new InvalidDataException($"{location} 锁内 Monitor.Wait 必须改用诊断作用域 Wait：{rawWait}");
        }

        if (lockBody.DescendantNodes().OfType<LockStatementSyntax>().Any())
        {
            throw new InvalidDataException($"{location} 禁止直接嵌套 lock；必须先按冻结顺序拆分或显式包装");
        }

        if (statement.Parent is not BlockSyntax wrapperBody
            || wrapperBody.Parent is not UsingStatementSyntax usingStatement
            || usingStatement.Statement != wrapperBody
            || wrapperBody.Statements.Count != 1
            || wrapperBody.Statements[0] != statement)
        {
            throw new InvalidDataException($"{location} lock 必须是规范 using 诊断作用域中的唯一语句");
        }

        var variable = usingStatement.Declaration?.Variables.SingleOrDefault();
        if (variable == null
            || !string.Equals(variable.Identifier.ValueText, ScopeVariableName, StringComparison.Ordinal)
            || variable.Initializer?.Value is not InvocationExpressionSyntax trackInvocation
            || trackInvocation.Expression is not MemberAccessExpressionSyntax trackMember
            || !string.Equals(trackMember.Name.Identifier.ValueText, "Track", StringComparison.Ordinal))
        {
            throw new InvalidDataException($"{location} 缺少规范 {ScopeVariableName} = LockDiagnostics.Track(...) 声明");
        }

        string expectedOwner = (relativePath.StartsWith("Robot.Core/", StringComparison.OrdinalIgnoreCase)
                                || relativePath.StartsWith("RobotSvr/", StringComparison.OrdinalIgnoreCase))
            ? "Robot.Core.LockDiagnostics"
            : relativePath.StartsWith("LyoMicroServer/", StringComparison.OrdinalIgnoreCase)
                ? "LyoMicroServer.Shared.Diagnostics.LockDiagnostics"
                : "SystemModule.Common.LockDiagnostics";
        if (!string.Equals(trackMember.Expression.ToString(), expectedOwner, StringComparison.Ordinal))
        {
            throw new InvalidDataException(
                $"{location} LockDiagnostics 所属程序集不正确：期望 {expectedOwner}，实际 {trackMember.Expression}");
        }

        var arguments = trackInvocation.ArgumentList.Arguments;
        if (arguments.Count != 3)
        {
            throw new InvalidDataException($"{location} LockDiagnostics.Track 必须提供 target、orderRank、name 三个参数");
        }

        string expression = NormalizeExpression(arguments[0].Expression.ToString());
        if (!int.TryParse(arguments[1].Expression.ToString(), out int orderRank) || orderRank <= 0)
        {
            throw new InvalidDataException($"{location} LockDiagnostics.Track 的 orderRank 必须是正整数字面量");
        }

        if (arguments[2].Expression is not LiteralExpressionSyntax nameLiteral
            || !nameLiteral.IsKind(SyntaxKind.StringLiteralExpression))
        {
            throw new InvalidDataException($"{location} LockDiagnostics.Track 的 name 必须是字符串字面量");
        }

        return new LockWrapper(expression, orderRank, nameLiteral.Token.ValueText);
    }

    private static bool IsMarkAcquired(StatementSyntax statement)
    {
        return statement is ExpressionStatementSyntax
        {
            Expression: InvocationExpressionSyntax
            {
                Expression: MemberAccessExpressionSyntax
                {
                    Expression: IdentifierNameSyntax identifier,
                    Name.Identifier.ValueText: "MarkAcquired"
                },
                ArgumentList.Arguments.Count: 0
            }
        } && string.Equals(identifier.Identifier.ValueText, ScopeVariableName, StringComparison.Ordinal);
    }

    private static bool IsRawMonitorWait(InvocationExpressionSyntax invocation)
    {
        return invocation.Expression is MemberAccessExpressionSyntax
        {
            Expression: IdentifierNameSyntax identifier,
            Name.Identifier.ValueText: "Wait"
        } && string.Equals(identifier.Identifier.ValueText, "Monitor", StringComparison.Ordinal);
    }

    private static bool IsExcluded(string relativePath)
    {
        var segments = relativePath.Split('/');
        if (segments.Any(segment =>
                string.Equals(segment, "00-LyoCrystalServer禁止修改", StringComparison.OrdinalIgnoreCase)
                || string.Equals(segment, "01-OpenMir2-C禁止修改", StringComparison.OrdinalIgnoreCase)
                || string.Equals(segment, "bin", StringComparison.OrdinalIgnoreCase)
                || string.Equals(segment, "obj", StringComparison.OrdinalIgnoreCase)
                || string.Equals(segment, ".git", StringComparison.OrdinalIgnoreCase)
                || string.Equals(segment, ".game-test", StringComparison.OrdinalIgnoreCase)
                || segment.EndsWith("Tests", StringComparison.OrdinalIgnoreCase)))
        {
            return true;
        }

        return relativePath.StartsWith(
            "src/GameSvr/ScriptSystem/ReferenceOpenMir2/",
            StringComparison.OrdinalIgnoreCase);
    }

    private static string NormalizeExpression(string expression)
    {
        return expression.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ').Trim();
    }

    private static string CreateKey(LockClassificationEntry entry)
    {
        return CreateKey(entry.Path, entry.Expression);
    }

    private static string CreateKey(string path, string expression)
    {
        return $"{path}|{expression}";
    }

    private static string FindRepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current != null)
        {
            if (File.Exists(Path.Combine(current.FullName, "LyoMir2.sln")))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        throw new DirectoryNotFoundException("Repository root was not found.");
    }

    private sealed record LockSite(string Path, string Expression);

    private sealed record LockWrapper(string Expression, int OrderRank, string Name);

    private sealed class LockClassificationManifest
    {
        public int SchemaVersion { get; init; }
        public int TotalOccurrences { get; init; }
        public int TotalGroups { get; init; }
        public Dictionary<string, int> CategoryGroupTotals { get; init; } = new(StringComparer.Ordinal);
        public Dictionary<string, int> CategoryOccurrenceTotals { get; init; } = new(StringComparer.Ordinal);
        public List<LockClassificationEntry> Entries { get; init; } = new();
    }

    private sealed class LockClassificationEntry
    {
        public string Path { get; init; } = string.Empty;
        public string Expression { get; init; } = string.Empty;
        public int ExpectedOccurrences { get; init; }
        public List<string> Members { get; init; } = new();
        public string Category { get; init; } = string.Empty;
        public string Rationale { get; init; } = string.Empty;
        public int OrderRank { get; init; }
    }
}
