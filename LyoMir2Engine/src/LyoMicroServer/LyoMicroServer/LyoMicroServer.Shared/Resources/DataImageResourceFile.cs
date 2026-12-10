using LyoMicroServer.Shared.Crypto;
using LyoMicroServer.Shared.Formats;

namespace LyoMicroServer.Shared.Resources;

public sealed class DataImageResourceFile : ImageResourceFileBase
{
    public const int EncryptedHeaderSize = PackDataHeader.EncryptedHeaderSize;

    private readonly FileStream _stream;
    private readonly int[] _positions;
    private readonly PackDataHeader _header;

    public DataImageResourceFile(string sourcePath, string relativePath, string password)
        : base(sourcePath, relativePath)
    {
        _stream = File.Open(sourcePath, FileMode.Open, FileAccess.Read, FileShare.Read);
        HeaderBytes = ReadExact(_stream, EncryptedHeaderSize);

        _header = PackDataHeader.Decrypt(HeaderBytes);

        if (_header.XVersion == 1 && !string.IsNullOrEmpty(_header.Password) && !string.Equals(_header.Password, password, StringComparison.Ordinal))
        {
            ImageCount = 0;
            _positions = [];
            return;
        }

        ImageCount = Math.Max(0, _header.ImageCount);
        _positions = new int[ImageCount];
        LoadIndex(_positions);
    }

    public override byte Type => MiniResourceTypes.TypeImgData;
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

        if (_header.XVersion == 0)
        {
            var info = new byte[PackDataImageInfo.PlainSize];
            if (!TryReadExactly(_stream, position, info))
            {
                return [];
            }

            var parsed = PackDataImageInfo.Parse(info);
            var dataSize = (int)parsed.Size;
            var dataOffset = (long)position + PackDataImageInfo.PlainSize;
            var raw = new byte[PackDataImageInfo.PlainSize + dataSize];
            info.AsSpan().CopyTo(raw);
            if (dataSize > 0 && !TryReadExactly(_stream, dataOffset, raw.AsSpan(PackDataImageInfo.PlainSize, dataSize)))
            {
                return [];
            }

            return raw;
        }

        if (_header.XVersion == 1)
        {
            var encInfo = new byte[PackDataImageInfo.EncryptedSize];
            if (!TryReadExactly(_stream, position, encInfo))
            {
                return [];
            }

            var plainInfo = LockBoxCrypto.DecodeDataFromBytes(encInfo, LockBoxCrypto.DataImageInfoKey);
            var parsed = PackDataImageInfo.Parse(plainInfo);
            var dataSize = (int)parsed.Size;
            var dataOffset = (long)position + PackDataImageInfo.EncryptedSize;
            var raw = new byte[PackDataImageInfo.EncryptedSize + dataSize];
            encInfo.AsSpan().CopyTo(raw);
            if (dataSize > 0 && !TryReadExactly(_stream, dataOffset, raw.AsSpan(PackDataImageInfo.EncryptedSize, dataSize)))
            {
                return [];
            }

            return raw;
        }

        return [];
    }

    public override void Dispose()
    {
        base.Dispose();
        _stream.Dispose();
    }

    private void LoadIndex(int[] positions)
    {
        var indexOffset = Math.Max(0, _header.IndexOffset);
        if (indexOffset >= _stream.Length)
        {
            return;
        }

        _stream.Position = indexOffset;
        Span<byte> buf = stackalloc byte[4];
        for (var i = 0; i < positions.Length; i++)
        {
            if (_stream.Position + 4 > _stream.Length)
            {
                break;
            }

            _stream.ReadExactly(buf);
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
