using System.Net;
using System.Net.Sockets;

namespace Performance.LoadTests.Protocol;

internal static class ProtocolCommand
{
    public static async Task<int> RunAsync(string[] args)
    {
        string? action = ReadOption(args, "--protocol");
        if (action is null) return -1;
        using CancellationTokenSource cancellation = new();
        ConsoleCancelEventHandler handler = (_, e) => { e.Cancel = true; cancellation.Cancel(); };
        Console.CancelKeyPress += handler;
        try
        {
            switch (action.ToLowerInvariant())
            {
                case "record":
                    await TcpProtocolRecorder.RunAsync(
                        ProtocolEndpoint.Parse(RequireOption(args, "--listen")),
                        ProtocolEndpoint.Parse(RequireOption(args, "--target")),
                        RequireOption(args, "--output"), cancellation.Token).ConfigureAwait(false);
                    return 0;
                case "replay":
                    ProtocolReplayResult result = await TcpProtocolReplayer.RunAsync(
                        ProtocolEndpoint.Parse(RequireOption(args, "--target")),
                        RequireOption(args, "--input"), ReadDoubleOption(args, "--speed") ?? 0,
                        args.Contains("--validate-server", StringComparer.OrdinalIgnoreCase), cancellation.Token).ConfigureAwait(false);
                    Console.WriteLine($"回放完成: sentFrames={result.SentFrames}, sentBytes={result.SentBytes}, " +
                                      $"validatedFrames={result.ValidatedFrames}, validatedBytes={result.ValidatedBytes}");
                    return 0;
                case "self-test":
                    await RunSelfTestAsync(cancellation.Token).ConfigureAwait(false);
                    return 0;
                default:
                    Console.Error.WriteLine($"未知协议工具命令: {action}");
                    return 2;
            }
        }
        catch (OperationCanceledException)
        {
            Console.Error.WriteLine("协议工具已取消。");
            return 130;
        }
        finally { Console.CancelKeyPress -= handler; }
    }

    private static async Task RunSelfTestAsync(CancellationToken cancellationToken)
    {
        string path = Path.Combine(Path.GetTempPath(), $"lyomir2-protocol-{Guid.NewGuid():N}.lyoreplay");
        TcpListener listener = new(IPAddress.Loopback, 0);
        listener.Start(1);
        try
        {
            await using (ProtocolCaptureWriter writer = ProtocolCaptureWriter.Create(path))
            {
                await writer.WriteAsync(ProtocolDirection.ClientToServer, new byte[] { 1, 2, 3 }, cancellationToken);
                await writer.WriteAsync(ProtocolDirection.ServerToClient, new byte[] { 9, 8 }, cancellationToken);
                await writer.WriteAsync(ProtocolDirection.ClientToServer, new byte[] { 4 }, cancellationToken);
                await writer.WriteAsync(ProtocolDirection.ServerToClient, new byte[] { 7 }, cancellationToken);
            }
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;
            Task server = RunScriptedServerAsync(listener, cancellationToken);
            ProtocolReplayResult result = await TcpProtocolReplayer.RunAsync(
                new ProtocolEndpoint("127.0.0.1", port), path, 0, true, cancellationToken);
            await server.ConfigureAwait(false);
            if (result != new ProtocolReplayResult(2, 4, 2, 3))
                throw new InvalidOperationException($"协议回放自测统计不匹配: {result}");
            Console.WriteLine("协议录制格式与无客户端回放自测通过。");
        }
        finally
        {
            listener.Stop();
            File.Delete(path);
        }
    }

    private static async Task RunScriptedServerAsync(TcpListener listener, CancellationToken cancellationToken)
    {
        using TcpClient client = await listener.AcceptTcpClientAsync(cancellationToken).ConfigureAwait(false);
        NetworkStream stream = client.GetStream();
        byte[] first = new byte[3];
        await stream.ReadExactlyAsync(first, cancellationToken).ConfigureAwait(false);
        if (!first.AsSpan().SequenceEqual(new byte[] { 1, 2, 3 })) throw new InvalidDataException("自测首帧不匹配。");
        await stream.WriteAsync(new byte[] { 9, 8 }, cancellationToken).ConfigureAwait(false);
        byte[] second = new byte[1];
        await stream.ReadExactlyAsync(second, cancellationToken).ConfigureAwait(false);
        if (second[0] != 4) throw new InvalidDataException("自测第二帧不匹配。");
        await stream.WriteAsync(new byte[] { 7 }, cancellationToken).ConfigureAwait(false);
    }

    private static string RequireOption(string[] args, string name) =>
        ReadOption(args, name) ?? throw new ArgumentException($"缺少参数 {name}。");

    private static string? ReadOption(string[] args, string name)
    {
        int index = Array.FindIndex(args, x => x.Equals(name, StringComparison.OrdinalIgnoreCase));
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }

    private static double? ReadDoubleOption(string[] args, string name)
    {
        string? value = ReadOption(args, name);
        if (value is null) return null;
        if (!double.TryParse(value, System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out double parsed))
            throw new ArgumentException($"{name} 必须是数字。");
        return parsed;
    }
}
