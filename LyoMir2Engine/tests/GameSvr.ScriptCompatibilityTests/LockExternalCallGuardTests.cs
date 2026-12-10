using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class LockExternalCallGuardTests
{
    private static readonly HashSet<string> ForbiddenMethodNames = new(StringComparer.Ordinal)
    {
        "Close",
        "Dispose",
        "DynamicInvoke",
        "ExecuteNonQuery",
        "ExecuteReader",
        "ExecuteScalar",
        "Flush",
        "FlushAsync",
        "GetStream",
        "GiveItems",
        "Invoke",
        "LoadFromFile",
        "LoadFromStream",
        "OpenAsync",
        "PendingFileCount",
        "ReadExactly",
        "ReadToEnd",
        "ReadToEndAsync",
        "RegisterModules",
        "ResolveMap",
        "SaveToFile",
        "ScriptActionError",
        "TryUnload",
        "WriteAsync"
    };

    private static readonly string[] ForbiddenExpressionPrefixes =
    [
        "Console.Write",
        "DBShare.MainOutMessage",
        "Directory.",
        "File.",
        "GameSqlSaveResilience.Execute",
        "LogQueue.Instance.Enqueue",
        "M2Share.ErrorMessage",
        "M2Share.MainOutMessage",
        "Process.Start",
        "Task.Run"
    ];

    private static readonly HashSet<string> ForbiddenCreatedTypes = new(StringComparer.Ordinal)
    {
        "BinaryReader",
        "BinaryWriter",
        "FileStream",
        "HttpClient",
        "NetworkStream",
        "Socket",
        "SqlCommand",
        "SqlConnection",
        "StreamReader",
        "StreamWriter",
        "TcpClient",
        "UdpClient"
    };

    [Fact]
    public void ProductionLocksDoNotExecuteIoNetworkLoggingScriptsOrCallbacks()
    {
        var root = FindRepositoryRoot();
        var violations = new List<string>();

        foreach (var file in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
                     .OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
        {
            var relativePath = Path.GetRelativePath(root, file).Replace('\\', '/');
            if (IsExcluded(relativePath))
            {
                continue;
            }

            var syntaxTree = CSharpSyntaxTree.ParseText(File.ReadAllText(file), path: file);
            var syntaxRoot = syntaxTree.GetRoot();
            foreach (var lockStatement in syntaxRoot.DescendantNodes().OfType<LockStatementSyntax>())
            {
                var delegateParameters = FindDelegateParameterNames(lockStatement);
                foreach (var invocation in lockStatement.Statement.DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>())
                {
                    if (!IsForbiddenInvocation(invocation, delegateParameters, out var reason))
                    {
                        continue;
                    }

                    violations.Add(FormatViolation(relativePath, syntaxTree, invocation, reason));
                }

                foreach (var creation in lockStatement.Statement.DescendantNodesAndSelf().OfType<ObjectCreationExpressionSyntax>())
                {
                    var typeName = GetSimpleTypeName(creation.Type);
                    if (ForbiddenCreatedTypes.Contains(typeName))
                    {
                        violations.Add(FormatViolation(relativePath, syntaxTree, creation, $"创建外部资源 {typeName}"));
                    }
                }
            }
        }

        Assert.True(
            violations.Count == 0,
            "发现持锁执行脚本、日志、文件/数据库/网络 IO、资源释放或外部回调：\n" + string.Join("\n", violations));
    }

    private static bool IsForbiddenInvocation(
        InvocationExpressionSyntax invocation,
        IReadOnlySet<string> delegateParameters,
        out string reason)
    {
        var expression = Normalize(invocation.Expression.ToString());
        var methodName = GetInvokedMethodName(invocation.Expression);

        if (invocation.Expression is IdentifierNameSyntax identifier
            && delegateParameters.Contains(identifier.Identifier.ValueText))
        {
            reason = $"直接调用委托参数 {identifier.Identifier.ValueText}";
            return true;
        }

        if (ForbiddenExpressionPrefixes.Any(prefix => expression.StartsWith(prefix, StringComparison.Ordinal)))
        {
            reason = $"禁止调用 {expression}";
            return true;
        }

        if ((expression.Contains("LogQueue", StringComparison.Ordinal)
             || expression.Contains("_logQueue", StringComparison.Ordinal))
            && string.Equals(methodName, "Enqueue", StringComparison.Ordinal))
        {
            reason = $"持锁写日志 {expression}";
            return true;
        }

        if (ForbiddenMethodNames.Contains(methodName))
        {
            reason = $"???? {expression}";
            return true;
        }

        if (methodName.StartsWith("Send", StringComparison.Ordinal)
            || methodName.StartsWith("SafeSend", StringComparison.Ordinal)
            || methodName.StartsWith("CompileScript", StringComparison.Ordinal)
            || methodName.StartsWith("CompileInstrumented", StringComparison.Ordinal))
        {
            reason = $"???? {expression}";
            return true;
        }

        if (string.Equals(methodName, "Execute", StringComparison.Ordinal)
            && (expression.Contains("SqlSaveResilience", StringComparison.Ordinal)
                || expression.Contains("DbCommand", StringComparison.Ordinal)
                || expression.Contains("Database", StringComparison.Ordinal)))
        {
            reason = $"持锁执行数据库操作 {expression}";
            return true;
        }

        if (string.Equals(methodName, "Write", StringComparison.Ordinal)
            && !expression.StartsWith("Volatile.", StringComparison.Ordinal)
            && (expression.Contains("stream", StringComparison.OrdinalIgnoreCase)
                || expression.Contains("writer", StringComparison.OrdinalIgnoreCase)
                || expression.Contains("socket", StringComparison.OrdinalIgnoreCase)))
        {
            reason = $"持锁写外部流 {expression}";
            return true;
        }

        reason = string.Empty;
        return false;
    }

    private static HashSet<string> FindDelegateParameterNames(LockStatementSyntax lockStatement)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        var method = lockStatement.Ancestors().OfType<BaseMethodDeclarationSyntax>().FirstOrDefault();
        if (method == null)
        {
            return names;
        }

        foreach (var parameter in method.ParameterList.Parameters)
        {
            var typeText = parameter.Type?.ToString() ?? string.Empty;
            if (typeText.Contains("Action", StringComparison.Ordinal)
                || typeText.Contains("Func", StringComparison.Ordinal)
                || typeText.Contains("Delegate", StringComparison.Ordinal)
                || typeText.Contains("Callback", StringComparison.OrdinalIgnoreCase)
                || typeText.Contains("Visitor", StringComparison.OrdinalIgnoreCase)
                || typeText.Contains("Predicate", StringComparison.OrdinalIgnoreCase))
            {
                names.Add(parameter.Identifier.ValueText);
            }
        }

        return names;
    }

    private static string GetInvokedMethodName(ExpressionSyntax expression)
    {
        return expression switch
        {
            IdentifierNameSyntax identifier => identifier.Identifier.ValueText,
            GenericNameSyntax generic => generic.Identifier.ValueText,
            MemberAccessExpressionSyntax member => member.Name.Identifier.ValueText,
            MemberBindingExpressionSyntax binding => binding.Name.Identifier.ValueText,
            _ => string.Empty
        };
    }

    private static string GetSimpleTypeName(TypeSyntax type)
    {
        return type switch
        {
            IdentifierNameSyntax identifier => identifier.Identifier.ValueText,
            GenericNameSyntax generic => generic.Identifier.ValueText,
            QualifiedNameSyntax qualified => GetSimpleTypeName(qualified.Right),
            AliasQualifiedNameSyntax alias => alias.Name.Identifier.ValueText,
            _ => type.ToString()
        };
    }

    private static string FormatViolation(string relativePath, SyntaxTree tree, SyntaxNode node, string reason)
    {
        var position = tree.GetLineSpan(node.Span).StartLinePosition;
        return $"{relativePath}:{position.Line + 1}:{position.Character + 1} {reason}";
    }

    private static string Normalize(string value)
    {
        return value.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ').Trim();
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
}
