using LyoMicroServer.Shared.Crypto;

namespace LyoMicroServer.Shared.Formats;

public sealed record PackDataHeader(
    string Title,
    int ImageCount,
    int IndexOffset,
    ushort XVersion,
    string Password)
{
    public const int EncryptedHeaderSize = 80;
    public const int PlainHeaderSize = 72;

    public static PackDataHeader Decrypt(ReadOnlySpan<byte> encryptedHeader80)
    {
        if (encryptedHeader80.Length != EncryptedHeaderSize)
        {
            throw new ArgumentOutOfRangeException(nameof(encryptedHeader80), encryptedHeader80.Length, "PackData encrypted header must be 80 bytes.");
        }

        var plain = LockBoxCrypto.DecodeDataFromBytes(encryptedHeader80, LockBoxCrypto.DataHeaderKey);
        if (plain.Length < PlainHeaderSize)
        {
            throw new InvalidDataException($"Decrypted PackData header too small ({plain.Length} bytes).");
        }

        var span = plain.AsSpan(0, PlainHeaderSize);
        var title = DelphiBinary.ReadShortString(span, 0, 40);

        var imageCount = BinaryPrimitives.ReadInt32LittleEndian(span.Slice(44, 4));
        var indexOffset = BinaryPrimitives.ReadInt32LittleEndian(span.Slice(48, 4));
        var xVersion = BinaryPrimitives.ReadUInt16LittleEndian(span.Slice(52, 2));
        var password = DelphiBinary.ReadShortString(span, 54, 16);

        return new PackDataHeader(title, imageCount, indexOffset, xVersion, password);
    }

    public byte[] Encrypt()
    {
        Span<byte> plain = stackalloc byte[PlainHeaderSize];
        plain.Clear();

        DelphiBinary.WriteShortString(plain, 0, 40, Title);
        BinaryPrimitives.WriteInt32LittleEndian(plain.Slice(44, 4), ImageCount);
        BinaryPrimitives.WriteInt32LittleEndian(plain.Slice(48, 4), IndexOffset);
        BinaryPrimitives.WriteUInt16LittleEndian(plain.Slice(52, 2), XVersion);
        DelphiBinary.WriteShortString(plain, 54, 16, Password);

        return LockBoxCrypto.EncodeDataToBytes(plain, LockBoxCrypto.DataHeaderKey);
    }
}

public readonly record struct PackDataImageInfo(
    ushort Width,
    ushort Height,
    byte BitCount,
    short Px,
    short Py,
    uint Size,
    byte GraphicType)
{
    public const int PlainSize = 14;
    public const int EncryptedSize = 22; // 8 IV + 14 plaintext

    public static PackDataImageInfo Parse(ReadOnlySpan<byte> plain14)
    {
        if (plain14.Length < PlainSize)
        {
            throw new ArgumentOutOfRangeException(nameof(plain14), plain14.Length, "PackData image info must be at least 14 bytes.");
        }

        var width = BinaryPrimitives.ReadUInt16LittleEndian(plain14.Slice(0, 2));
        var height = BinaryPrimitives.ReadUInt16LittleEndian(plain14.Slice(2, 2));
        var bitCount = plain14[4];
        var px = BinaryPrimitives.ReadInt16LittleEndian(plain14.Slice(5, 2));
        var py = BinaryPrimitives.ReadInt16LittleEndian(plain14.Slice(7, 2));
        var size = BinaryPrimitives.ReadUInt32LittleEndian(plain14.Slice(9, 4));
        var graphicType = plain14[13];

        return new PackDataImageInfo(width, height, bitCount, px, py, size, graphicType);
    }
}

