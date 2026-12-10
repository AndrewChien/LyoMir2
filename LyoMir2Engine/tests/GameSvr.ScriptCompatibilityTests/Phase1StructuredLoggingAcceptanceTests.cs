using System.Text;
using System.Text.Json;
using AdminContracts;
using SystemModule;
using SystemModule.Common;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class Phase1StructuredLoggingAcceptanceTests
{
    [Fact]
    public void JsonLineContainsStableEnvelopeAndTypedProperties()
    {
        var entry = new StructuredLogEntry(
            new DateTimeOffset(2026, 7, 14, 12, 34, 56, TimeSpan.Zero),
            42,
            StructuredLogSeverity.Warning,
            "GameSvr",
            "Database.Sql",
            "Sql.SlowCommand",
            "SQL command exceeded threshold.",
            new StructuredLogFields(
                StructuredLogField.Text("provider", "Sqlite"),
                StructuredLogField.Integer("durationMs", 321),
                StructuredLogField.FloatingPoint("ratio", 1.25),
                StructuredLogField.Boolean("slow", true),
                StructuredLogField.Text("escaped", "quote=\" line=\n emoji=\ud83d\ude00 invalid=\ud800")));

        string jsonLine = StructuredLogJsonFormatter.Format(entry);
        using JsonDocument document = JsonDocument.Parse(jsonLine);
        JsonElement root = document.RootElement;

        Assert.Equal("2026-07-14T12:34:56.0000000Z", root.GetProperty("timestampUtc").GetString());
        Assert.Equal(42, root.GetProperty("sequence").GetInt64());
        Assert.Equal("Warning", root.GetProperty("severity").GetString());
        Assert.Equal("GameSvr", root.GetProperty("source").GetString());
        Assert.Equal("Database.Sql", root.GetProperty("category").GetString());
        Assert.Equal("Sql.SlowCommand", root.GetProperty("event").GetString());
        Assert.Equal("SQL command exceeded threshold.", root.GetProperty("message").GetString());

        JsonElement properties = root.GetProperty("properties");
        Assert.Equal(JsonValueKind.String, properties.GetProperty("provider").ValueKind);
        Assert.Equal("Sqlite", properties.GetProperty("provider").GetString());
        Assert.Equal(JsonValueKind.Number, properties.GetProperty("durationMs").ValueKind);
        Assert.Equal(321, properties.GetProperty("durationMs").GetInt64());
        Assert.Equal(1.25, properties.GetProperty("ratio").GetDouble());
        Assert.True(properties.GetProperty("slow").GetBoolean());
        Assert.Equal("quote=\" line=\n emoji=\ud83d\ude00 invalid=\ufffd", properties.GetProperty("escaped").GetString());
    }

    [Fact]
    public void ConsoleFormatterContainsOnlyMessageContent()
    {
        var entries = new[]
        {
            new StructuredLogEntry(
                DateTimeOffset.UtcNow,
                1,
                StructuredLogSeverity.Information,
                "DBSvr",
                "Legacy",
                "Legacy.Message",
                "服务器已启动..."),
            new StructuredLogEntry(
                DateTimeOffset.UtcNow,
                2,
                StructuredLogSeverity.Warning,
                "SelGate",
                "Gateway",
                "Gateway.Warning",
                "端口即将重试。")
        };

        Assert.Equal(
            "服务器已启动..." + Environment.NewLine + "端口即将重试。" + Environment.NewLine,
            StructuredLogMessageFormatter.FormatBatch(entries));
        Assert.Equal("服务器已启动..." + Environment.NewLine, StructuredLogMessageFormatter.Format(entries[0]));
    }

    [Fact]
    public void QueueIsBoundedBatchedAndFallsBackForErrors()
    {
        TextWriter originalOut = Console.Out;
        TextWriter originalError = Console.Error;
        var output = new CountingStringWriter();
        var error = new CountingStringWriter();
        try
        {
            Console.SetOut(output);
            Console.SetError(error);
            using var queue = new StructuredConsoleLogQueue(
                queueCapacity: 2,
                batchSize: 2,
                flushInterval: Timeout.InfiniteTimeSpan);

            Assert.True(queue.Write(StructuredLogSeverity.Information, "Test", "Queue", "Info.One", "one"));
            Assert.True(queue.Write(StructuredLogSeverity.Information, "Test", "Queue", "Info.Two", "two"));
            Assert.False(queue.Write(StructuredLogSeverity.Information, "Test", "Queue", "Info.Dropped", "drop"));
            Assert.True(queue.Write(StructuredLogSeverity.Error, "Test", "Queue", "Error.Fallback", "critical"));

            Assert.Equal(2, queue.QueuedCount);
            Assert.Equal(2, queue.DroppedCount);
            Assert.Equal(new[] { "critical" }, ParseMessageLines(error.ToString()));

            Assert.Equal(2, queue.DrainToConsole());
            Assert.Equal(0, queue.QueuedCount);
            Assert.Equal(1, output.WriteCalls);
            Assert.Equal(new[] { "one", "two" }, ParseMessageLines(output.ToString()));
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }
    }

    [Fact]
    public void QueueSamplingFilteringBatchingAndShutdownAreDeterministic()
    {
        TextWriter originalOut = Console.Out;
        var output = new CountingStringWriter();
        try
        {
            Console.SetOut(output);
            var sampled = new StructuredConsoleLogQueue(
                queueCapacity: 8,
                batchSize: 2,
                lowSeveritySampleRate: 3,
                flushInterval: Timeout.InfiniteTimeSpan);
            Assert.True(sampled.Write(StructuredLogSeverity.Debug, "Test", "Sampling", "Debug.One", "one"));
            Assert.True(sampled.Write(StructuredLogSeverity.Debug, "Test", "Sampling", "Debug.Two", "two"));
            Assert.True(sampled.Write(StructuredLogSeverity.Debug, "Test", "Sampling", "Debug.Three", "three"));
            Assert.Equal(2, sampled.SampledOutCount);
            Assert.Equal(1, sampled.QueuedCount);
            sampled.Dispose();

            Assert.Equal(0, sampled.QueuedCount);
            Assert.False(sampled.Write(StructuredLogSeverity.Error, "Test", "Sampling", "After.Dispose", "ignored"));
            Assert.Equal("three", Assert.Single(ParseMessageLines(output.ToString())));

            using var filtered = new StructuredConsoleLogQueue(
                queueCapacity: 4,
                batchSize: 2,
                minimumSeverity: StructuredLogSeverity.Warning,
                flushInterval: Timeout.InfiniteTimeSpan);
            Assert.True(filtered.Write(StructuredLogSeverity.Information, "Test", "Filter", "Info.Filtered", "filtered"));
            Assert.Equal(1, filtered.FilteredCount);
            Assert.Equal(0, filtered.QueuedCount);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    [Fact]
    public void QueueCountsConsoleWriteFailuresWithoutEscapingTimerPath()
    {
        TextWriter originalOut = Console.Out;
        var queue = new StructuredConsoleLogQueue(
            queueCapacity: 2,
            batchSize: 2,
            flushInterval: Timeout.InfiniteTimeSpan);
        try
        {
            Console.SetOut(new ThrowingTextWriter());
            Assert.True(queue.Write(StructuredLogSeverity.Warning, "Test", "Output", "Output.Failure", "failure"));
            Assert.Equal(1, queue.DrainToConsole());
            Assert.Equal(1, queue.WriteFailureCount);
        }
        finally
        {
            Console.SetOut(originalOut);
            queue.Dispose();
        }
    }

    [Fact]
    public void AdminBufferPreservesStructuredEnvelopeAndFields()
    {
        var admin = new GameAdminLogBuffer(100);
        using var log = new MirLog(
            admin,
            new NoOpLogBatchSink(),
            queueCapacity: 4,
            batchSize: 4,
            flushInterval: Timeout.InfiniteTimeSpan);

        log.LogStructured(
            StructuredLogSeverity.Error,
            "Database.Save",
            "Save.Failed",
            "write failed",
            new StructuredLogFields(
                StructuredLogField.Text("provider", "MySql"),
                StructuredLogField.Integer("attempts", 3)));

        GameServerAdminLogEntryDto entry = Assert.Single(admin.GetRecent(10));
        Assert.Equal("Error", entry.Severity);
        Assert.Equal("GameSvr", entry.Source);
        Assert.Equal("Database.Save", entry.Category);
        Assert.Equal("Save.Failed", entry.EventName);
        Assert.Equal("write failed", entry.Message);
        Assert.Collection(
            entry.Fields,
            field =>
            {
                Assert.Equal("provider", field.Key);
                Assert.Equal("MySql", field.Value);
                Assert.Equal("Text", field.ValueKind);
                Assert.Equal("MySql", field.TextValue);
                Assert.Null(field.IntegerValue);
            },
            field =>
            {
                Assert.Equal("attempts", field.Key);
                Assert.Equal("3", field.Value);
                Assert.Equal("Integer", field.ValueKind);
                Assert.Equal(3, field.IntegerValue);
                Assert.Equal(string.Empty, field.TextValue);
            });
    }

    [Fact]
    public void ProductionHostsUseSharedStructuredPipelines()
    {
        string root = FindRepositoryRoot();
        foreach (string gate in new[] { "GameGate", "LoginGate", "SelGate", "LoginSvr" })
        {
            string queueSource = File.ReadAllText(Path.Combine(root, gate, "LogQueue.cs"));
            string serviceSource = File.ReadAllText(Path.Combine(root, gate, "TimedService.cs"));
            Assert.Contains("StructuredConsoleLogQueue", queueSource, StringComparison.Ordinal);
            Assert.DoesNotContain("ConcurrentQueue<string>", queueSource, StringComparison.Ordinal);
            Assert.Contains("DrainToConsole", serviceSource, StringComparison.Ordinal);
            Assert.Contains("Dispose", serviceSource, StringComparison.Ordinal);

            string programSource = File.ReadAllText(Path.Combine(root, gate, "Program.cs"));
            Assert.Contains(
                "ConfigureLogging(logging => logging.ClearProviders())",
                programSource,
                StringComparison.Ordinal);
        }

        foreach (string relativePath in new[]
        {
            Path.Combine("GameGate", "ClientSession.cs"),
            Path.Combine("LoginGate", "ClientSession.cs"),
            Path.Combine("LoginGate", "Services", "SessionManager.cs"),
            Path.Combine("SelGate", "ClientSession.cs"),
            Path.Combine("SelGate", "Services", "SessionManager.cs"),
            Path.Combine("LoginSvr", "AppService.cs"),
            Path.Combine("LoginSvr", "Services", "LoginService.cs"),
            Path.Combine("LoginSvr", "Services", "MasSocService.cs")
        })
        {
            string source = File.ReadAllText(Path.Combine(root, relativePath));
            Assert.DoesNotMatch(@"(?<!Ansi)Console\.(WriteLine|Write|Error)", source);
        }

        foreach (string relativePath in new[]
        {
            Path.Combine("DBSvr", "DBShare.cs"),
            Path.Combine("DBSvr", "Program.cs"),
            Path.Combine("DBSvr", "Services", "HumDataService.cs"),
            Path.Combine("DBSvr", "DB", "impl", "MySqlPlayDataService.cs"),
            Path.Combine("DBSvr", "DB", "impl", "SqlitePlayDataService.cs")
        })
        {
            string source = File.ReadAllText(Path.Combine(root, relativePath));
            Assert.DoesNotContain("Console.WriteLine", source, StringComparison.Ordinal);
        }

        string dbProgram = File.ReadAllText(Path.Combine(root, "src", "DBSvr", "Program.cs"));
        Assert.Contains("ConfigureLogging(logging => logging.ClearProviders())", dbProgram, StringComparison.Ordinal);
        Assert.Contains("DBShare.DisposeLogging()", dbProgram, StringComparison.Ordinal);

        foreach (string relativePath in new[]
        {
            Path.Combine("GameSvr", "DataStores", "GameSqlCommandDiagnostics.cs"),
            Path.Combine("GameSvr", "DataStores", "GameSqlSaveResilience.cs"),
            Path.Combine("LoginSvr", "DB", "LoginSqlCommandDiagnostics.cs"),
            Path.Combine("LoginSvr", "DB", "LoginSqlSaveResilience.cs"),
            Path.Combine("DBSvr", "DB", "SqlCommandDiagnostics.cs"),
            Path.Combine("DBSvr", "DB", "SqlSaveResilience.cs")
        })
        {
            string source = File.ReadAllText(Path.Combine(root, relativePath));
            Assert.Contains("StructuredLogField", source, StringComparison.Ordinal);
            Assert.DoesNotContain("MainOutMessage($\"[SQL:", source, StringComparison.Ordinal);
            Assert.DoesNotContain("MainOutMessage($\"[SAVE:", source, StringComparison.Ordinal);
        }
    }

    private static string[] ParseMessageLines(string text)
    {
        return text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries)
            .ToArray();
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln")))
        {
            directory = directory.Parent;
        }
        return directory?.FullName ?? throw new DirectoryNotFoundException("Repository root not found.");
    }

    private sealed class CountingStringWriter : StringWriter
    {
        public int WriteCalls { get; private set; }

        public override void Write(string? value)
        {
            WriteCalls++;
            base.Write(value);
        }
    }

    private sealed class ThrowingTextWriter : TextWriter
    {
        public override Encoding Encoding => Encoding.UTF8;

        public override void Write(string? value) => throw new IOException("Injected console failure.");
    }

    private sealed class NoOpLogBatchSink : ILogBatchSink
    {
        public void Write(ReadOnlySpan<LogRecord> records)
        {
        }
    }
}

public sealed class ScriptFormulaStatusParserTests
{
    [Theory]
    [InlineData("1+2*3", "7")]
    [InlineData("(1+2)*3", "9")]
    [InlineData("2^3^2", "512")]
    [InlineData("-2^2", "4")]
    [InlineData("TRUNC(3.9)", "3")]
    [InlineData("int(-3.9)", "-3")]
    [InlineData("MOD(10,3)", "1")]
    [InlineData("10%4", "2")]
    [InlineData("1.5+2.25", "3.75")]
    [InlineData("RANDOM(4,4)", "4")]
    [InlineData("7922816251426433759354395033.5/0.1", "79228162514264337593543950335")]
    [InlineData("-7922816251426433759354395033.5/0.1", "-79228162514264337593543950335")]
    public void ValidFormulaSemanticsRemainStable(string formula, string expectedText)
    {
        Assert.True(NormNpc.TryEvaluateScriptFormula(formula, out decimal value));
        Assert.Equal(decimal.Parse(expectedText, System.Globalization.CultureInfo.InvariantCulture), value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("1/0")]
    [InlineData("1%0")]
    [InlineData("MOD(1,0)")]
    [InlineData("UNKNOWN(1)")]
    [InlineData("1+")]
    [InlineData("(1+2")]
    [InlineData("1,2")]
    [InlineData(".")]
    [InlineData("79228162514264337593543950335+1")]
    [InlineData("79228162514264337593543950335*2")]
    [InlineData("79228162514264337593543950335/0.1")]
    [InlineData("(-1)^0.5")]
    [InlineData("10^1000")]
    public void InvalidFormulaReturnsFalseWithoutThrowing(string? formula)
    {
        Exception? exception = Record.Exception(() =>
            Assert.False(NormNpc.TryEvaluateScriptFormula(formula!, out _)));

        Assert.Null(exception);
    }

    [Fact]
    public void StableInvalidFormulaLoopAllocatesNothing()
    {
        const int iterations = 20_000;
        for (var index = 0; index < 128; index++)
        {
            _ = NormNpc.TryEvaluateScriptFormula("1/(2-2)", out _);
        }

        long before = GC.GetAllocatedBytesForCurrentThread();
        int accepted = 0;
        for (var index = 0; index < iterations; index++)
        {
            if (NormNpc.TryEvaluateScriptFormula("1/(2-2)", out _))
            {
                accepted++;
            }
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0, accepted);
        Assert.Equal(0, allocated);
    }
}
