using LyoMicroServer.Shared.Formats;

namespace LyoMicroServer.Shared.Resources;

public sealed class WzlImageResourceFile : ImageResourceFileBase
{
    private const int WzlHeaderSize = 64;
    private const int WzxHeaderSize = 48;
    private const int WzlImageInfoSize = 16;

    private readonly FileStream _stream;
    private readonly int[] _positions;

    public WzlImageResourceFile(string sourcePath, string relativePath)
        : base(sourcePath, relativePath)
    {
        _stream = File.Open(sourcePath, FileMode.Open, FileAccess.Read, FileShare.Read);

        HeaderBytes = ReadExact(_stream, WzlHeaderSize);
        ImageCount = BinaryPrimitives.ReadInt32LittleEndian(HeaderBytes.AsSpan(44, 4));
        _positions = new int[Math.Max(0, ImageCount)];
        LoadWzxIndex(_positions);
    }

    public override byte Type => MiniResourceTypes.TypeImgWzl;
    public override int ImageCount { get; }
    public override byte[] HeaderBytes { get; }

    protected override byte[] ReadEntryBytes(int index)
    {
        if ((uint)index >= (uint)ImageCount)
        {
            return [];
        }

        var position = _positions[index];
        if (position <= 0)
        {
            return [];
        }

        var info = new byte[WzlImageInfoSize];
        if (!TryReadExactly(_stream, position, info))
        {
            return [];
        }

        var enc1 = info[0];
        var width = BinaryPrimitives.ReadInt16LittleEndian(info.AsSpan(4, 2));
        var height = BinaryPrimitives.ReadInt16LittleEndian(info.AsSpan(6, 2));
        var len = BinaryPrimitives.ReadUInt32LittleEndian(info.AsSpan(12, 4));

        var bpp = enc1 switch
        {
            3 => 1,
            5 => 2,
            _ => 1
        };

        var dataSize = len > 0 ? (int)len : Math.Max(0, (int)width) * Math.Max(0, (int)height) * bpp;
        var dataOffset = (long)position + WzlImageInfoSize;
        var raw = new byte[WzlImageInfoSize + dataSize];
        info.AsSpan().CopyTo(raw);
        if (dataSize > 0 && !TryReadExactly(_stream, dataOffset, raw.AsSpan(WzlImageInfoSize, dataSize)))
        {
            return [];
        }

        return raw;
    }

    public override void Dispose()
    {
        base.Dispose();
        _stream.Dispose();
    }

    private void LoadWzxIndex(int[] positions)
    {
        var wzxPath = Path.ChangeExtension(SourcePath, ".wzx");
        if (!File.Exists(wzxPath))
        {
            return;
        }

        using var wzx = File.Open(wzxPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (wzx.Length < WzxHeaderSize)
        {
            return;
        }

        wzx.Position = WzxHeaderSize;
        Span<byte> buf = stackalloc byte[4];
        for (var i = 0; i < positions.Length; i++)
        {
            if (wzx.Position + 4 > wzx.Length)
            {
                break;
            }

            wzx.ReadExactly(buf);
            positions[i] = BinaryPrimitives.ReadInt32LittleEndian(buf);
        }
    }

    private static byte[] ReadExact(Stream stream, int len)
    {
        var buffer = new byte[len];
        stream.ReadExactly(buffer);
        return buffer;
    }
}
