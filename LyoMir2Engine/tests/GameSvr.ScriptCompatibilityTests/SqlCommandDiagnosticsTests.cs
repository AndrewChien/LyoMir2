using DBSvr;
using SystemModule.Common;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class SqlCommandDiagnosticsTests
{
    [Fact]
    public void SlowCommandConsoleMessageIncludesActionableContext()
    {
        string message = SqlCommandDiagnostics.CreateSlowCommandMessage(
            DatabaseProviderKind.Sqlite,
            SqlCommandKind.Reader,
            durationMs: 321,
            slowThresholdMs: 200,
            "  SELECT *\r\nFROM TBL_CHARACTER  WHERE ID=@ID  ");

        Assert.Equal(
            "SQL 慢命令: 提供程序=Sqlite, 类型=Reader, 耗时=321ms, 阈值=200ms, " +
            "SQL=SELECT * FROM TBL_CHARACTER WHERE ID=@ID",
            message);
    }

    [Fact]
    public void SlowCommandConsoleMessageBoundsSqlLengthAndHandlesEmptySql()
    {
        string longMessage = SqlCommandDiagnostics.CreateSlowCommandMessage(
            DatabaseProviderKind.MySql,
            SqlCommandKind.Execute,
            durationMs: 500,
            slowThresholdMs: 200,
            new string('X', 300));
        string emptyMessage = SqlCommandDiagnostics.CreateSlowCommandMessage(
            DatabaseProviderKind.Sqlite,
            SqlCommandKind.Scalar,
            durationMs: 201,
            slowThresholdMs: 200,
            string.Empty);

        Assert.EndsWith(new string('X', 240) + "...", longMessage, StringComparison.Ordinal);
        Assert.EndsWith("SQL=(空)", emptyMessage, StringComparison.Ordinal);
    }
}
