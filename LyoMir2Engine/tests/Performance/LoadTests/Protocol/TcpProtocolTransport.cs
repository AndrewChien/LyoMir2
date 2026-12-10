using System.Buffers;
using System.Net;
using System.Net.Sockets;
using SystemModule.Common;

namespace Performance.LoadTests.Protocol;

internal readonly record struct ProtocolEndpoint(string Host, int Port)
{
    public static ProtocolEndpoint Parse(string value)
    {
        int separator = value.LastIndexOf(':');
        if (separator <= 0 || separator == value.Length - 1 || !int.TryParse(value[(separator + 1)..], out int port) || port is <= 0 or > 65535)
            throw new ArgumentException($"端点必须使用 host:port 格式: {value}");
        return new ProtocolEndpoint(value[..separator].Trim('[', ']'), port);
    }

    public IPAddress ResolveListenAddress()
    {
        if (Host.Equals("localhost", StringComparison.OrdinalIgnoreCase)) return IPAddress.Loopback;
        if (Host is "*" or "+") return IPAddress.Any;
        return IPAddress.TryParse(Host, out IPAddress? address)
            ? address
            : Dns.GetHostAddresses(Host).First(x => x.AddressFamily == AddressFamily.InterNetwork);
    }

    public override string ToString() => $"{Host}:{Port}";
}

internal static class TcpProtocolRecorder
{
    private const int PumpBufferSize = 64 * 1024;

    public static async Task RunAsync(ProtocolEndpoint listen, ProtocolEndpoint target, string outputPath, CancellationToken cancellationToken)
    {
        TcpListener listener = new(listen.ResolveListenAddress(), listen.Port);
        listener.Start(1);
        try
        {
            Console.WriteLine($"协议录制代理正在监听 {listen}，上游 {target}。");
            using TcpClient downstream = await listener.AcceptTcpClientAsync(cancellationToken).ConfigureAwait(false);
            using TcpClient upstream = new();
            await upstream.ConnectAsync(target.Host, target.Port, cancellationToken).ConfigureAwait(false);
            await using ProtocolCaptureWriter capture = ProtocolCaptureWriter.Create(outputPath);
            using CancellationTokenSource completed = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            Task clientPump = PumpAsync(downstream.GetStream(), upstream.GetStream(), ProtocolDirection.ClientToServer, capture, completed.Token);
            Task serverPump = PumpAsync(upstream.GetStream(), downstream.GetStream(), ProtocolDirection.ServerToClient, capture, completed.Token);
            await Task.WhenAny(clientPump, serverPump).ConfigureAwait(false);
            completed.Cancel();
            await IgnoreConnectionEndAsync(clientPump).ConfigureAwait(false);
            await IgnoreConnectionEndAsync(serverPump).ConfigureAwait(false);
            Console.WriteLine($"协议录制完成: {Path.GetFullPath(outputPath)}");
        }
        finally { listener.Stop(); }
    }

    private static async Task PumpAsync(Stream source, Stream destination, ProtocolDirection direction, ProtocolCaptureWriter capture, CancellationToken cancellationToken)
    {
        byte[] buffer = PooledByteBuffer.Rent(
            ArrayPool<byte>.Shared,
            PumpBufferSize,
            PumpBufferSize,
            nameof(PumpBufferSize));
        int clearLength = 0;
        try
        {
            while (true)
            {
                int read = await source.ReadAsync(buffer.AsMemory(), cancellationToken).ConfigureAwait(false);
                if (read == 0) return;
                clearLength = Math.Max(clearLength, read);
                await capture.WriteAsync(direction, buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
                await destination.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
            }
        }
        finally { PooledByteBuffer.ClearAndReturn(ArrayPool<byte>.Shared, buffer, clearLength); }
    }

    private static async Task IgnoreConnectionEndAsync(Task task)
    {
        try { await task.ConfigureAwait(false); }
        catch (OperationCanceledException) { }
        catch (IOException) { }
        catch (SocketException) { }
    }
}

internal static class TcpProtocolReplayer
{
    public static async Task<ProtocolReplayResult> RunAsync(ProtocolEndpoint target, string inputPath, double speed, bool validateServer, CancellationToken cancellationToken)
    {
        if (speed < 0 || double.IsNaN(speed) || double.IsInfinity(speed))
            throw new ArgumentOutOfRangeException(nameof(speed), "speed 必须为 0 或正数。");
        ProtocolCapture capture = ProtocolCaptureWriter.Read(inputPath);
        using TcpClient client = new();
        await client.ConnectAsync(target.Host, target.Port, cancellationToken).ConfigureAwait(false);
        NetworkStream stream = client.GetStream();
        long previousTimestamp = 0;
        int sentFrames = 0, validatedFrames = 0;
        long sentBytes = 0, validatedBytes = 0;
        foreach (ProtocolFrame frame in capture.Frames)
        {
            long delta = Math.Max(0, frame.ElapsedTimestamp - previousTimestamp);
            previousTimestamp = frame.ElapsedTimestamp;
            if (speed > 0 && delta > 0)
            {
                TimeSpan delay = capture.ToTimeSpan(delta) / speed;
                if (delay > TimeSpan.Zero) await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
            }
            if (frame.Direction == ProtocolDirection.ClientToServer)
            {
                await stream.WriteAsync(frame.Payload, cancellationToken).ConfigureAwait(false);
                sentFrames++;
                sentBytes += frame.Payload.Length;
            }
            else if (validateServer)
            {
                byte[] actual = new byte[frame.Payload.Length];
                await stream.ReadExactlyAsync(actual, cancellationToken).ConfigureAwait(false);
                if (!actual.AsSpan().SequenceEqual(frame.Payload))
                    throw new InvalidDataException($"服务端响应与录制不一致，服务端帧序号 {validatedFrames + 1}。");
                validatedFrames++;
                validatedBytes += actual.Length;
            }
        }
        return new ProtocolReplayResult(sentFrames, sentBytes, validatedFrames, validatedBytes);
    }
}

internal readonly record struct ProtocolReplayResult(int SentFrames, long SentBytes, int ValidatedFrames, long ValidatedBytes);
