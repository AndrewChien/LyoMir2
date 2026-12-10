using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Robot.Core;
using RobotSvr.Host;

namespace Robot.Core.Tests;

public sealed class RobotSvrHostTests
{
    [Fact]
    public async Task ReplayHostRunsSharedCoreAndProducesStableCommandStream()
    {
        var input = string.Join('\n',
            Serialize(Frame(10, 30, [new RobotVisibleActor(9, 12, 10, true, true)])),
            Serialize(Frame(11, 80, [new RobotVisibleActor(9, 11, 10, true, true)])));
        using var reader = new StringReader(input);
        using var output = new StringWriter();
        using var error = new StringWriter();

        var exitCode = await RobotSvrApplication.RunAsync(
            ["--replay", "-", "--seed", "42"],
            reader,
            output,
            error);

        Assert.Equal(0, exitCode);
        var commands = output.ToString().Split(
            ['\r', '\n'],
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Assert.Equal(2, commands.Length);
        Assert.Contains("useHealthItem", commands[0], StringComparison.Ordinal);
        Assert.Contains("attack", commands[1], StringComparison.Ordinal);
        Assert.Contains("hash=", error.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void CreateHostRegistersRealHostedServiceAndStartsNonSuccessful()
    {
        Assert.True(
            RobotHostOptions.TryParse([], out RobotHostOptions options, out string parseError),
            parseError);
        using var input = new StringReader(string.Empty);
        using var output = new StringWriter();
        using var error = new StringWriter();
        using IHost host = RobotSvrApplication.CreateHost(options, input, output, error);

        IHostedService[] hostedServices = host.Services
            .GetServices<IHostedService>()
            .ToArray();
        RobotSvrProcessState processState = host.Services
            .GetRequiredService<RobotSvrProcessState>();

        Assert.True(options.WaitForShutdown);
        Assert.False(options.UseBuiltInScenario);
        Assert.Single(hostedServices);
        Assert.IsType<RobotSvrHostedService>(hostedServices[0]);
        Assert.False(processState.IsCompleted);
        Assert.Equal(1, processState.ExitCode);
    }

    [Fact]
    public async Task DefaultHostRemainsRunningUntilStopped()
    {
        Assert.True(
            RobotHostOptions.TryParse([], out RobotHostOptions options, out string parseError),
            parseError);
        using var input = new StringReader(string.Empty);
        using var output = new StartupSignalWriter();
        using var error = new StringWriter();
        using IHost host = RobotSvrApplication.CreateHost(options, input, output, error);
        RobotSvrProcessState processState = host.Services
            .GetRequiredService<RobotSvrProcessState>();

        await host.StartAsync();
        await output.Started.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.False(processState.IsCompleted);
        Assert.Contains("常驻服务已启动", output.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("\"tick\"", output.ToString(), StringComparison.Ordinal);

        await host.StopAsync();

        Assert.True(processState.IsCompleted);
        Assert.Equal(130, processState.ExitCode);
    }

    [Fact]
    public async Task ExplicitSmokeExecutesFourFramesCompletesStateAndStopsHost()
    {
        Assert.True(
            RobotHostOptions.TryParse(["--smoke"], out RobotHostOptions options, out string parseError),
            parseError);
        using var input = new StringReader(string.Empty);
        using var output = new StringWriter();
        using var error = new StringWriter();
        using IHost host = RobotSvrApplication.CreateHost(options, input, output, error);
        RobotSvrProcessState processState = host.Services
            .GetRequiredService<RobotSvrProcessState>();

        await host.RunAsync();

        Assert.False(options.WaitForShutdown);
        Assert.True(options.UseBuiltInScenario);
        Assert.True(processState.IsCompleted);
        Assert.Equal(0, processState.ExitCode);
        Assert.Equal(4, output.ToString().Split(
            ['\r', '\n'],
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Length);
        Assert.Contains("frames=4", error.ToString(), StringComparison.Ordinal);
        Assert.Contains("hash=", error.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("Hosting environment", error.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void StandbyRejectsFiniteReplayOnlyArguments()
    {
        Assert.False(RobotHostOptions.TryParse(
            ["--repeat", "2"],
            out _,
            out string repeatError));
        Assert.Contains("--smoke", repeatError, StringComparison.Ordinal);

        Assert.False(RobotHostOptions.TryParse(
            ["--standby", "--smoke"],
            out _,
            out string modeError));
        Assert.Contains("互斥", modeError, StringComparison.Ordinal);
    }

    [Fact]
    public void HostOptionsProduceTheUnifiedRobotConfiguration()
    {
        bool parsed = RobotHostOptions.TryParse(
            ["--replay", "-", "--robot-id", "99", "--seed", "42"],
            out RobotHostOptions options,
            out string error);

        Assert.True(parsed, error);
        Assert.Equal(99, options.Robot.Identity.Value);
        Assert.Equal(42u, options.Robot.RandomSeed);
        Assert.Equal(RobotConfiguration.CurrentSchemaVersion, options.Robot.SchemaVersion);
    }

    [Fact]
    public async Task CancellationReturnsDedicatedExitCode()
    {
        using var reader = new StringReader(string.Empty);
        using var output = new StringWriter();
        using var error = new StringWriter();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        int exitCode = await RobotSvrApplication.RunAsync(
            [],
            reader,
            output,
            error,
            cancellation.Token);

        Assert.Equal(130, exitCode);
        Assert.Contains("已取消", error.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task InvalidReplayReturnsNonZeroWithoutStartingLegacyClient()
    {
        using var reader = new StringReader("not-json");
        using var output = new StringWriter();
        using var error = new StringWriter();

        var exitCode = await RobotSvrApplication.RunAsync(
            ["--replay", "-"],
            reader,
            output,
            error);

        Assert.Equal(1, exitCode);
        Assert.Contains("第 1 行", error.ToString(), StringComparison.Ordinal);
    }

    private sealed class StartupSignalWriter : StringWriter
    {
        public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public override async Task WriteLineAsync(string? value)
        {
            await base.WriteLineAsync(value);
            if (value?.Contains("常驻服务已启动", StringComparison.Ordinal) == true)
            {
                Started.TrySetResult();
            }
        }
    }

    private static RobotReplayFrame Frame(long tick, int health, RobotVisibleActor[] actors) =>
        new(
            tick,
            new RobotSelfState(10, 10, health, 100, 1, 2, true, true),
            actors,
            []);

    private static string Serialize(RobotReplayFrame frame) =>
        JsonSerializer.Serialize(frame, new JsonSerializerOptions(JsonSerializerDefaults.Web));
}
