using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using GameSvr.Scripting;

namespace GameSvr.ScriptCompatibilityTests;

[Collection(ScriptMainTickIsolationCollection.Name)]
public sealed class LegacyScriptDifferentialReplayTests
{
    private static readonly MethodInfo QuestActionParser = GetPrivateMethod(typeof(ScriptSystem), "LoadScriptFile_QuestAction");
    private static readonly MethodInfo QuestConditionParser = GetPrivateMethod(typeof(ScriptSystem), "LoadScriptFile_QuestCondition");

    private static readonly IReadOnlyDictionary<string, MethodInfo> ActionHandlers =
        new Dictionary<string, MethodInfo>(StringComparer.OrdinalIgnoreCase)
        {
            ["MOV"] = GetPrivateMethod(typeof(NormNpc), "MovData"),
            ["INC"] = GetPrivateMethod(typeof(NormNpc), "IncInteger"),
            ["DEC"] = GetPrivateMethod(typeof(NormNpc), "DecInteger"),
            ["MUL"] = GetPrivateMethod(typeof(NormNpc), "MulData"),
            ["DIV"] = GetPrivateMethod(typeof(NormNpc), "DivData"),
            ["PERCENT"] = GetPrivateMethod(typeof(NormNpc), "PercentData"),
            ["SUM"] = GetPrivateMethod(typeof(NormNpc), "SumData")
        };

    private static readonly IReadOnlyDictionary<string, MethodInfo> ConditionHandlers =
        new Dictionary<string, MethodInfo>(StringComparer.OrdinalIgnoreCase)
        {
            ["EQUAL"] = GetPrivateMethod(typeof(NormNpc), "EqualData"),
            ["LARGE"] = GetPrivateMethod(typeof(NormNpc), "LargeData"),
            ["SMALL"] = GetPrivateMethod(typeof(NormNpc), "Smalldata")
        };

    private static readonly Lazy<LegacyReplayFixture> Fixture = new(LoadFixture);

    [Fact]
    public void ReferenceSourceFingerprintsAndMarkersAreFrozen()
    {
        var fixture = Fixture.Value;
        var root = FindRepositoryRoot();

        Assert.Equal(1, fixture.SchemaVersion);
        Assert.Equal(5, fixture.ReferenceFiles.Count);
        Assert.Equal(8, fixture.SourceMarkers.Count);

        foreach (var reference in fixture.ReferenceFiles)
        {
            var path = ResolveRepositoryPath(root, reference.Path);
            Assert.True(File.Exists(path), $"冻结的旧引擎源码不存在：{reference.Path}");

            var bytes = File.ReadAllBytes(path);
            Assert.Equal(reference.Length, bytes.LongLength);
            var actualHash = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
            Assert.True(
                string.Equals(reference.Sha256, actualHash, StringComparison.Ordinal),
                $"旧引擎源码指纹变化，必须人工重新取证：{reference.Path}，期望 {reference.Sha256}，实际 {actualHash}");
        }

        foreach (var marker in fixture.SourceMarkers)
        {
            var path = ResolveRepositoryPath(root, marker.Path);
            var source = File.ReadAllText(path);
            Assert.Contains(marker.Contains, source, StringComparison.Ordinal);
        }
    }

    public static IEnumerable<object[]> ParserCases()
    {
        return Fixture.Value.ParserCases.Select(parserCase => new object[] { parserCase.Name });
    }

    [Theory]
    [MemberData(nameof(ParserCases))]
    public void ParserSnapshotMatchesLegacyGolden(string caseName)
    {
        var parserCase = Fixture.Value.ParserCases.Single(item => item.Name == caseName);

        if (string.Equals(parserCase.Kind, "action", StringComparison.OrdinalIgnoreCase))
        {
            var info = ParseAction(parserCase.Text);
            AssertParserSnapshot(parserCase, info.CommandName, info.sOpName, false, info.sParam1, info.sParam2, info.sParam3);
            return;
        }

        var condition = ParseCondition(parserCase.Text);
        AssertParserSnapshot(
            parserCase,
            condition.CommandName,
            condition.sOpName,
            condition.boNot,
            condition.sParam1,
            condition.sParam2,
            condition.sParam3);
    }

    public static IEnumerable<object[]> ReplayCases()
    {
        foreach (var scenario in Fixture.Value.Scenarios)
        {
            yield return new object[] { scenario.Name, true };
            yield return new object[] { scenario.Name, false };
        }
    }

    [Theory]
    [MemberData(nameof(ReplayCases))]
    public void CurrentReplayMatchesLegacyOracle(string scenarioName, bool integerIdsEnabled)
    {
        var scenario = Fixture.Value.Scenarios.Single(item => item.Name == scenarioName);
        _ = ReplayScenario(scenario, integerIdsEnabled);
    }

    [Fact]
    public void RepeatedReplayProducesStableTraceHash()
    {
        string? expectedHash = null;
        for (var iteration = 0; iteration < 16; iteration++)
        {
            var trace = new StringBuilder();
            foreach (var scenario in Fixture.Value.Scenarios)
            {
                trace.Append(ReplayScenario(scenario, true));
                trace.Append(ReplayScenario(scenario, false));
            }

            var actualHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(trace.ToString())));
            expectedHash ??= actualHash;
            Assert.Equal(expectedHash, actualHash);
        }
    }

    private static string ReplayScenario(LegacyReplayScenario scenario, bool integerIdsEnabled)
    {
        var previousConfig = M2Share.g_Config;
        try
        {
            M2Share.g_Config = new GameSvrConfig
            {
                TxtScriptsVariableIntegerIdsEnabled = integerIdsEnabled,
                TxtScriptsLookupCacheEnabled = true,
                TxtScriptsVariableCacheMaxEntries = 64
            };
            ScriptVariableLookupCache.ResetForTests();
            ScriptVariableAccess.ResetForTests();

            var oracle = new LegacyVariableOracle(scenario.Initial);
            var player = new TPlayObject();
            var npc = new NormNpc();
            ApplyInitialState(player, scenario.Initial);

            var trace = new StringBuilder();
            trace.Append(scenario.Name).Append('|').Append(integerIdsEnabled ? "ids" : "fallback").AppendLine();
            AssertObservedState(scenario, -1, oracle, player, trace, null);

            for (var stepIndex = 0; stepIndex < scenario.Steps.Count; stepIndex++)
            {
                var step = scenario.Steps[stepIndex];
                bool? oracleCondition = null;
                bool? currentCondition = null;

                if (string.Equals(step.Kind, "action", StringComparison.OrdinalIgnoreCase))
                {
                    oracle.ExecuteAction(step.Text);
                    ExecuteCurrentAction(npc, player, step.Text);
                }
                else if (string.Equals(step.Kind, "condition", StringComparison.OrdinalIgnoreCase))
                {
                    oracleCondition = oracle.EvaluateCondition(step.Text);
                    currentCondition = EvaluateCurrentCondition(npc, player, step.Text);
                    Assert.True(
                        oracleCondition == currentCondition,
                        $"场景 {scenario.Name} 第 {stepIndex} 步条件差异：{step.Text}，旧 Oracle={oracleCondition}，当前={currentCondition}");
                    Assert.True(
                        step.Expected.HasValue && step.Expected.Value == currentCondition,
                        $"场景 {scenario.Name} 第 {stepIndex} 步条件不符合冻结 Golden：{step.Text}，期望={step.Expected}，实际={currentCondition}");
                }
                else
                {
                    throw new InvalidDataException($"未知回放步骤类型：{step.Kind}");
                }

                AssertObservedState(scenario, stepIndex, oracle, player, trace, currentCondition);
            }

            foreach (var expected in scenario.ExpectedFinal)
            {
                var oracleValue = oracle.ReadObserved(expected.Key);
                var currentValue = ReadCurrentObserved(player, expected.Key);
                Assert.True(
                    string.Equals(expected.Value, oracleValue, StringComparison.Ordinal),
                    $"场景 {scenario.Name} 的旧 Oracle 最终状态偏离 Golden：{expected.Key}，期望={expected.Value}，实际={oracleValue}");
                Assert.True(
                    string.Equals(expected.Value, currentValue, StringComparison.Ordinal),
                    $"场景 {scenario.Name} 的当前引擎最终状态偏离 Golden：{expected.Key}，期望={expected.Value}，实际={currentValue}");
            }

            return trace.ToString();
        }
        finally
        {
            ScriptVariableLookupCache.ResetForTests();
            ScriptVariableAccess.ResetForTests();
            M2Share.g_Config = previousConfig;
        }
    }

    private static void AssertObservedState(
        LegacyReplayScenario scenario,
        int stepIndex,
        LegacyVariableOracle oracle,
        TPlayObject player,
        StringBuilder trace,
        bool? conditionResult)
    {
        trace.Append(stepIndex.ToString(CultureInfo.InvariantCulture)).Append('|');
        trace.Append(conditionResult.HasValue ? (conditionResult.Value ? "true" : "false") : "-");

        foreach (var variableName in scenario.Observe)
        {
            var expected = oracle.ReadObserved(variableName);
            var actual = ReadCurrentObserved(player, variableName);
            Assert.True(
                string.Equals(expected, actual, StringComparison.Ordinal),
                $"场景 {scenario.Name} 第 {stepIndex} 步状态差异：{variableName}，旧 Oracle={expected}，当前={actual}");
            trace.Append('|').Append(variableName).Append('=').Append(actual);
        }

        trace.AppendLine();
    }

    private static void ExecuteCurrentAction(NormNpc npc, TPlayObject player, string script)
    {
        var info = ParseAction(script);
        Assert.True(ActionHandlers.TryGetValue(info.CommandName, out var handler), $"未登记的动作处理器：{info.CommandName}");
        handler.Invoke(npc, new object[] { player, info });
    }

    private static bool EvaluateCurrentCondition(NormNpc npc, TPlayObject player, string script)
    {
        var info = ParseCondition(script);
        Assert.True(ConditionHandlers.TryGetValue(info.CommandName, out var handler), $"未登记的条件处理器：{info.CommandName}");
        var rawResult = (bool)handler.Invoke(npc, new object[] { player, info })!;
        return info.boNot ? !rawResult : rawResult;
    }

    private static void ApplyInitialState(TPlayObject player, IReadOnlyDictionary<string, string> initial)
    {
        foreach (var item in initial)
        {
            WriteCurrentObserved(player, item.Key, item.Value);
        }
    }

    private static void WriteCurrentObserved(TPlayObject player, string variableName, string value)
    {
        var variable = ParseVariable(variableName);
        switch (variable.Family)
        {
            case 'P':
                player.m_nVal[variable.Index] = ParseInteger(value);
                break;
            case 'N':
                player.m_nInteger[variable.Index] = ParseInteger(value);
                break;
            case 'S':
                player.m_sString[variable.Index] = value;
                break;
            case 'U':
                Assert.True(player.SetScriptPersistentIntegerVariable(variable.Index, ParseInteger(value)));
                break;
            case 'T':
                Assert.True(player.SetScriptPersistentStringVariable(variable.Index, value));
                break;
            default:
                throw new InvalidDataException($"Fixture 使用了未支持的变量族：{variableName}");
        }
    }

    private static string ReadCurrentObserved(TPlayObject player, string variableName)
    {
        var variable = ParseVariable(variableName);
        return variable.Family switch
        {
            'P' => player.m_nVal[variable.Index].ToString(CultureInfo.InvariantCulture),
            'N' => player.m_nInteger[variable.Index].ToString(CultureInfo.InvariantCulture),
            'S' => player.m_sString[variable.Index] ?? string.Empty,
            'U' => player.GetScriptPersistentIntegerVariable(variable.Index).ToString(CultureInfo.InvariantCulture),
            'T' => player.GetScriptPersistentStringVariable(variable.Index),
            _ => throw new InvalidDataException($"Fixture 使用了未支持的变量族：{variableName}")
        };
    }

    private static ParsedVariable ParseVariable(string variableName)
    {
        if (string.IsNullOrWhiteSpace(variableName) || variableName.Length < 2)
        {
            throw new InvalidDataException($"无效变量名：{variableName}");
        }

        var family = char.ToUpperInvariant(variableName[0]);
        if (family is not ('P' or 'N' or 'S' or 'U' or 'T')
            || !int.TryParse(variableName.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out var index)
            || index < 0)
        {
            throw new InvalidDataException($"Fixture 使用了无效或未支持的变量名：{variableName}");
        }

        return new ParsedVariable(family, index);
    }

    private static void AssertParserSnapshot(
        LegacyParserCase parserCase,
        string actualCommand,
        string actualOpName,
        bool actualNegated,
        string actualParam1,
        string actualParam2,
        string actualParam3)
    {
        Assert.Equal(parserCase.Command, actualCommand ?? string.Empty);
        Assert.Equal(parserCase.OpName, actualOpName ?? string.Empty);
        Assert.Equal(parserCase.Negated, actualNegated);
        Assert.Equal(parserCase.Parameters[0], actualParam1 ?? string.Empty);
        Assert.Equal(parserCase.Parameters[1], actualParam2 ?? string.Empty);
        Assert.Equal(parserCase.Parameters[2], actualParam3 ?? string.Empty);
    }

    private static TQuestActionInfo ParseAction(string script)
    {
        var parser = new ScriptSystem();
        var info = new TQuestActionInfo();
        Assert.True((bool)QuestActionParser.Invoke(parser, new object[] { script, info })!, $"当前动作解析失败：{script}");
        return info;
    }

    private static TQuestConditionInfo ParseCondition(string script)
    {
        var parser = new ScriptSystem();
        var info = new TQuestConditionInfo();
        Assert.True((bool)QuestConditionParser.Invoke(parser, new object[] { script, info })!, $"当前条件解析失败：{script}");
        return info;
    }

    private static MethodInfo GetPrivateMethod(Type type, string name)
    {
        return type.GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException($"找不到私有方法：{type.FullName}.{name}");
    }

    private static LegacyReplayFixture LoadFixture()
    {
        var root = FindRepositoryRoot();
        var path = Path.Combine(root, "tests", "GameSvr.ScriptCompatibilityTests", "Fixtures", "legacy-script-replay-v1.json");
        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<LegacyReplayFixture>(
                   json,
                   new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
               ?? throw new InvalidDataException($"无法反序列化旧引擎回放 Fixture：{path}");
    }

    private static string ResolveRepositoryPath(string root, string relativePath)
    {
        return Path.Combine(root, relativePath.Replace('/', Path.DirectorySeparatorChar));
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

    private static int ParseInteger(string value)
    {
        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) ? result : 0;
    }

    private readonly record struct ParsedVariable(char Family, int Index);

    private sealed class LegacyVariableOracle
    {
        private readonly Dictionary<string, string> values;

        public LegacyVariableOracle(IReadOnlyDictionary<string, string> initial)
        {
            values = new Dictionary<string, string>(initial, StringComparer.OrdinalIgnoreCase);
        }

        public string ReadObserved(string variableName)
        {
            if (values.TryGetValue(variableName, out var value))
            {
                return value;
            }

            return IsStringVariable(variableName) ? string.Empty : "0";
        }

        public void ExecuteAction(string script)
        {
            var tokens = Tokenize(script);
            if (tokens.Length < 2)
            {
                throw new InvalidDataException($"旧 Oracle 无法执行动作：{script}");
            }

            var command = tokens[0].ToUpperInvariant();
            var target = tokens[1];
            switch (command)
            {
                case "MOV":
                    RequireArity(tokens, 3, script);
                    Write(target, IsStringVariable(target) ? ReadText(tokens[2]) : ReadNumber(tokens[2]).ToString(CultureInfo.InvariantCulture));
                    break;
                case "INC":
                    RequireArity(tokens, 3, script);
                    WriteNumber(target, ReadNumber(target) + ReadNumber(tokens[2]));
                    break;
                case "DEC":
                    RequireArity(tokens, 3, script);
                    WriteNumber(target, ReadNumber(target) - ReadNumber(tokens[2]));
                    break;
                case "SUM":
                    ExecuteSum(tokens, script);
                    break;
                case "MUL":
                    ExecuteNumericBinary(tokens, script, static (left, right) => left * right);
                    break;
                case "DIV":
                    ExecuteNumericBinary(tokens, script, static (left, right) => left / right);
                    break;
                case "PERCENT":
                    RequireArity(tokens, 4, script);
                    WriteNumber(target, ReadNumber(tokens[2]) / ReadNumber(tokens[3]) * 100);
                    break;
                default:
                    throw new InvalidDataException($"旧 Oracle 未登记动作：{command}");
            }
        }

        public bool EvaluateCondition(string script)
        {
            var tokens = Tokenize(script).ToList();
            var negated = false;
            if (tokens.Count > 0 && string.Equals(tokens[0], "NOT", StringComparison.OrdinalIgnoreCase))
            {
                negated = true;
                tokens.RemoveAt(0);
            }
            else if (tokens.Count > 0 && tokens[0].StartsWith('!'))
            {
                negated = true;
                tokens[0] = tokens[0][1..];
            }

            if (tokens.Count != 3)
            {
                throw new InvalidDataException($"旧 Oracle 无法计算条件：{script}");
            }

            var command = tokens[0].ToUpperInvariant();
            var result = command switch
            {
                "EQUAL" => IsNumericOperand(tokens[1]) && IsNumericOperand(tokens[2])
                    ? ReadNumber(tokens[1]) == ReadNumber(tokens[2])
                    : string.Equals(ReadText(tokens[1]), ReadText(tokens[2]), StringComparison.OrdinalIgnoreCase),
                "LARGE" => ReadNumber(tokens[1]) > ReadNumber(tokens[2]),
                "SMALL" => ReadNumber(tokens[1]) < ReadNumber(tokens[2]),
                _ => throw new InvalidDataException($"旧 Oracle 未登记条件：{command}")
            };
            return negated ? !result : result;
        }

        private void ExecuteSum(string[] tokens, string script)
        {
            if (tokens.Length is not (3 or 4))
            {
                throw new InvalidDataException($"旧 Oracle 的 SUM 参数数量无效：{script}");
            }

            var target = tokens[1];
            var left = tokens.Length == 3 ? target : tokens[2];
            var right = tokens.Length == 3 ? tokens[2] : tokens[3];
            if (IsStringVariable(target))
            {
                Write(target, ReadText(left) + ReadText(right));
            }
            else
            {
                WriteNumber(target, ReadNumber(left) + ReadNumber(right));
            }
        }

        private void ExecuteNumericBinary(string[] tokens, string script, Func<int, int, int> operation)
        {
            if (tokens.Length is not (3 or 4))
            {
                throw new InvalidDataException($"旧 Oracle 的算术参数数量无效：{script}");
            }

            var target = tokens[1];
            var left = tokens.Length == 3 ? ReadNumber(target) : ReadNumber(tokens[2]);
            var right = ReadNumber(tokens[^1]);
            WriteNumber(target, operation(left, right));
        }

        private int ReadNumber(string token)
        {
            return IsVariable(token) ? ParseInteger(ReadObserved(token)) : ParseInteger(token);
        }

        private string ReadText(string token)
        {
            return IsVariable(token) ? ReadObserved(token) : token;
        }

        private void WriteNumber(string target, int value)
        {
            Write(target, value.ToString(CultureInfo.InvariantCulture));
        }

        private void Write(string target, string value)
        {
            _ = ParseVariable(target);
            values[target] = value;
        }

        private static bool IsVariable(string token)
        {
            if (string.IsNullOrEmpty(token) || token.Length < 2)
            {
                return false;
            }

            var family = char.ToUpperInvariant(token[0]);
            return family is 'P' or 'N' or 'S' or 'U' or 'T'
                   && token.AsSpan(1).IndexOfAnyExceptInRange('0', '9') < 0;
        }

        private static bool IsStringVariable(string token)
        {
            return IsVariable(token) && char.ToUpperInvariant(token[0]) is 'S' or 'T';
        }

        private static bool IsNumericOperand(string token)
        {
            return IsVariable(token) ? !IsStringVariable(token) : int.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out _);
        }

        private static string[] Tokenize(string script)
        {
            return script.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }

        private static void RequireArity(string[] tokens, int expected, string script)
        {
            if (tokens.Length != expected)
            {
                throw new InvalidDataException($"旧 Oracle 参数数量无效：{script}");
            }
        }
    }

    private sealed class LegacyReplayFixture
    {
        public int SchemaVersion { get; init; }
        public List<LegacyReferenceFile> ReferenceFiles { get; init; } = new();
        public List<LegacySourceMarker> SourceMarkers { get; init; } = new();
        public List<LegacyParserCase> ParserCases { get; init; } = new();
        public List<LegacyReplayScenario> Scenarios { get; init; } = new();
    }

    private sealed class LegacyReferenceFile
    {
        public string Path { get; init; } = string.Empty;
        public string Sha256 { get; init; } = string.Empty;
        public long Length { get; init; }
    }

    private sealed class LegacySourceMarker
    {
        public string Path { get; init; } = string.Empty;
        public string Contains { get; init; } = string.Empty;
    }

    private sealed class LegacyParserCase
    {
        public string Name { get; init; } = string.Empty;
        public string Kind { get; init; } = string.Empty;
        public string Text { get; init; } = string.Empty;
        public string Command { get; init; } = string.Empty;
        public string OpName { get; init; } = string.Empty;
        public bool Negated { get; init; }
        public List<string> Parameters { get; init; } = new();
    }

    private sealed class LegacyReplayScenario
    {
        public string Name { get; init; } = string.Empty;
        public Dictionary<string, string> Initial { get; init; } = new(StringComparer.OrdinalIgnoreCase);
        public List<string> Observe { get; init; } = new();
        public List<LegacyReplayStep> Steps { get; init; } = new();
        public Dictionary<string, string> ExpectedFinal { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    }

    private sealed class LegacyReplayStep
    {
        public string Kind { get; init; } = string.Empty;
        public string Text { get; init; } = string.Empty;
        public bool? Expected { get; init; }
    }
}
