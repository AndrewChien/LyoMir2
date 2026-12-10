using System.Buffers;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using SystemModule;
using SystemModule.Common;

namespace RobotSvr.Host;

public sealed class ProtocolGatewayConnection : IAsyncDisposable
{
    private readonly TcpClient _client;
    private readonly NetworkStream _stream;
    private const int IoBufferSize = 4096;
    private const int MaximumFrameBytes = 1024 * 1024;
    private static readonly Encoding GatewayEncoding;
    private readonly List<byte> _pending = [];
    private readonly SemaphoreSlim _sendLock = new(1, 1);
    private int _sequence;
    private bool _disposed;

    private ProtocolGatewayConnection(TcpClient client)
    {
        _client = client;
        _client.NoDelay = true;
        _stream = client.GetStream();
    }

    static ProtocolGatewayConnection()
    {
        GatewayEncoding = LegacyProtocolEncoding.Gb2312;
    }

    public static async Task<ProtocolGatewayConnection> ConnectAsync(
        string host,
        int port,
        int timeoutMilliseconds,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(host);
        ArgumentOutOfRangeException.ThrowIfLessThan(port, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(port, ushort.MaxValue);

        var client = new TcpClient();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(timeoutMilliseconds);
        try
        {
            await client.ConnectAsync(host, port, timeout.Token).ConfigureAwait(false);
            return new ProtocolGatewayConnection(client);
        }
        catch
        {
            client.Dispose();
            throw;
        }
    }

    public async ValueTask SendPayloadAsync(
        string payload,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(payload);

        await _sendLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            int sequence = _sequence;
            _sequence = sequence >= 9 ? 1 : sequence + 1;
            string frame = string.Concat("#", sequence.ToString(), payload, "!");
            int byteCount = GatewayEncoding.GetByteCount(frame);
            byte[] bytes = PooledByteBuffer.Rent(
                ArrayPool<byte>.Shared,
                byteCount,
                MaximumFrameBytes,
                nameof(payload));
            int written = 0;
            try
            {
                written = GatewayEncoding.GetBytes(frame.AsSpan(), bytes.AsSpan());
                await _stream.WriteAsync(bytes.AsMemory(0, written), cancellationToken)
                    .ConfigureAwait(false);
                await _stream.FlushAsync(cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                PooledByteBuffer.ClearAndReturn(ArrayPool<byte>.Shared, bytes, byteCount);
            }
        }
        finally
        {
            _sendLock.Release();
        }
    }

    public async ValueTask<string> ReadPayloadAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        while (true)
        {
            if (TryExtractPayload(out string payload))
            {
                if (payload.Length == 0 || payload[0] == '+')
                {
                    continue;
                }

                return payload;
            }

            byte[] buffer = PooledByteBuffer.Rent(
                ArrayPool<byte>.Shared,
                IoBufferSize,
                IoBufferSize,
                nameof(IoBufferSize));
            int read = 0;
            try
            {
                read = await _stream.ReadAsync(
                    buffer.AsMemory(0, IoBufferSize),
                    cancellationToken).ConfigureAwait(false);
                if (read == 0)
                {
                    throw new EndOfStreamException("Gateway closed the connection.");
                }

                for (var index = 0; index < read; index++)
                {
                    _pending.Add(buffer[index]);
                }
            }
            finally
            {
                PooledByteBuffer.ClearAndReturn(ArrayPool<byte>.Shared, buffer, read);
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _stream.Close();
        _client.Dispose();
        _sendLock.Dispose();
        await ValueTask.CompletedTask;
    }

    private bool TryExtractPayload(out string payload)
    {
        int start = _pending.IndexOf((byte)'#');
        if (start < 0)
        {
            _pending.Clear();
            payload = string.Empty;
            return false;
        }

        if (start > 0)
        {
            _pending.RemoveRange(0, start);
        }

        int end = _pending.IndexOf((byte)'!', 1);
        if (end < 0)
        {
            payload = string.Empty;
            return false;
        }

        ReadOnlySpan<byte> bytes = CollectionsMarshal.AsSpan(_pending).Slice(1, end - 1);
        payload = GatewayEncoding.GetString(bytes);
        _pending.RemoveRange(0, end + 1);
        return true;
    }
}
