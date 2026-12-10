using System.Diagnostics;
using System.Text;

namespace Performance.LoadTests.Protocol;

internal enum ProtocolDirection : byte { ClientToServer = 0, ServerToClient = 1 }
internal sealed record ProtocolFrame(long ElapsedTimestamp, ProtocolDirection Direction, byte[] Payload);

internal sealed class ProtocolCaptureWriter : IAsyncDisposable
{
    private static readonly byte[] Magic = "LYOMIR2R"u8.ToArray();
    private const int Version = 1;
    private readonly FileStream _stream;
    private readonly BinaryWriter _writer;
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private readonly long _startedTimestamp = Stopwatch.GetTimestamp();

    private ProtocolCaptureWriter(FileStream stream)
    {
        _stream = stream;
        _writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
        _writer.Write(Magic);
        _writer.Write(Version);
        _writer.Write(Stopwatch.Frequency);
    }

    public static ProtocolCaptureWriter Create(string path)
    {
        string fullPath = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath) ?? Environment.CurrentDirectory);
        return new ProtocolCaptureWriter(new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.Read, 65536,
            FileOptions.Asynchronous | FileOptions.SequentialScan));
    }

    public async ValueTask WriteAsync(ProtocolDirection direction, ReadOnlyMemory<byte> payload, CancellationToken cancellationToken)
    {
        if (payload.Length == 0) return;
        await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            _writer.Write(Stopwatch.GetTimestamp() - _startedTimestamp);
            _writer.Write((byte)direction);
            _writer.Write(payload.Length);
            _writer.Write(payload.Span);
        }
        finally { _writeLock.Release(); }
    }

    public async ValueTask DisposeAsync()
    {
        await _writeLock.WaitAsync().ConfigureAwait(false);
        try
        {
            _writer.Flush();
            await _stream.FlushAsync().ConfigureAwait(false);
            _writer.Dispose();
            await _stream.DisposeAsync().ConfigureAwait(false);
        }
        finally
        {
            _writeLock.Release();
            _writeLock.Dispose();
        }
    }

    public static ProtocolCapture Read(string path, int maximumFrameBytes = 4 * 1024 * 1024)
    {
        using FileStream stream = File.OpenRead(path);
        using BinaryReader reader = new(stream, Encoding.UTF8, leaveOpen: false);
        if (!reader.ReadBytes(Magic.Length).AsSpan().SequenceEqual(Magic))
            throw new InvalidDataException("不是 LyoMir2 协议录制文件。");
        int version = reader.ReadInt32();
        if (version != Version) throw new InvalidDataException($"不支持的录制格式版本: {version}。");
        long frequency = reader.ReadInt64();
        if (frequency <= 0) throw new InvalidDataException("录制文件中的计时频率无效。");
        List<ProtocolFrame> frames = [];
        while (stream.Position < stream.Length)
        {
            long elapsed = reader.ReadInt64();
            ProtocolDirection direction = (ProtocolDirection)reader.ReadByte();
            int length = reader.ReadInt32();
            if (direction is not ProtocolDirection.ClientToServer and not ProtocolDirection.ServerToClient)
                throw new InvalidDataException($"未知协议方向: {(byte)direction}。");
            if (length <= 0 || length > maximumFrameBytes)
                throw new InvalidDataException($"协议帧长度超出范围: {length}。");
            byte[] payload = reader.ReadBytes(length);
            if (payload.Length != length) throw new EndOfStreamException("协议录制文件在帧负载结束前被截断。");
            frames.Add(new ProtocolFrame(elapsed, direction, payload));
        }
        return new ProtocolCapture(frequency, frames);
    }
}

internal sealed record ProtocolCapture(long TimestampFrequency, IReadOnlyList<ProtocolFrame> Frames)
{
    public TimeSpan ToTimeSpan(long timestamp) => TimeSpan.FromSeconds((double)timestamp / TimestampFrequency);
}
