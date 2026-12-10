using LyoMicroServer.Shared.Formats;

namespace LyoMicroServer.Shared.Resources;

public sealed class WilImageResourceFile : ImageResourceFileBase
{
    private const int WilHeaderSize = 60;
    private const int WixHeaderSize = 52;
    private const int WixHeaderSizeVerFlag = 48;
    private const int WilImageInfoSize = 12;
    private const int WilImageInfoSizeVerFlag = 8;

    private readonly FileStream _stream;
    private readonly int[] _positions;
    private readonly int _bytesPerPixel;
    private readonly int _verFlag;

    public WilImageResourceFile(string sourcePath, string relativePath)
        : base(sourcePath, relativePath)
    {
        _stream = File.Open(sourcePath, FileMode.Open, FileAccess.Read, FileShare.Read);

        HeaderBytes = ReadExact(_stream, WilHeaderSize);
        ImageCount = BinaryPrimitives.ReadInt32LittleEndian(HeaderBytes.AsSpan(44, 4));
        var colorCount = BinaryPrimitives.ReadInt32LittleEndian(HeaderBytes.AsSpan(48, 4));
        _verFlag = BinaryPrimitives.ReadInt32LittleEndian(HeaderBytes.AsSpan(56, 4));

        _bytesPerPixel = colorCount switch
        {
            256 => 1,
            65536 => 2,
            16777216 => 4,
            > 16777216 => 4,
            _ => 1
        };

        _positions = new int[Math.Max(0, ImageCount)];
        LoadWixIndex(_positions);
    }

    public override byte Type => MiniResourceTypes.TypeImgWil;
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

        var infoReadSize = _verFlag != 0 ? WilImageInfoSizeVerFlag : WilImageInfoSize;
        var infoRead = new byte[infoReadSize];
        if (!TryReadExactly(_stream, position, infoRead))
        {
            return [];
        }

        Span<byte> info12 = stackalloc byte[WilImageInfoSize];
        info12.Clear();
        infoRead.CopyTo(info12);

        var width = BinaryPrimitives.ReadUInt16LittleEndian(info12.Slice(0, 2));
        var height = BinaryPrimitives.ReadUInt16LittleEndian(info12.Slice(2, 2));
        var dataSize = Math.Max(0, width * height * _bytesPerPixel);
        var dataOffset = (long)position + infoReadSize;
        var raw = new byte[WilImageInfoSize + dataSize];
        info12.CopyTo(raw);
        if (dataSize > 0 && !TryReadExactly(_stream, dataOffset, raw.AsSpan(WilImageInfoSize, dataSize)))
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

    private void LoadWixIndex(int[] positions)
    {
        var wixPath = Path.ChangeExtension(SourcePath, ".wix");
        if (!File.Exists(wixPath))
        {
            return;
        }

        using var wix = File.Open(wixPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        var headerSize = _verFlag != 0 ? WixHeaderSizeVerFlag : WixHeaderSize;
        if (wix.Length < headerSize)
        {
            return;
        }

        wix.Position = headerSize;
        Span<byte> buf = stackalloc byte[4];
        for (var i = 0; i < positions.Length; i++)
        {
            if (wix.Position + 4 > wix.Length)
            {
                break;
            }

            wix.ReadExactly(buf);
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
