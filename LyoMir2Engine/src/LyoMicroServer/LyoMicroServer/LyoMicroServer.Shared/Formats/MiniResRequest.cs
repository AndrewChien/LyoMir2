using LyoMicroServer.Shared.Crypto;

namespace LyoMicroServer.Shared.Formats;

public sealed class MiniResRequest
{
    public byte Type { get; init; } // 0: image, 1: file
    public bool Important { get; init; }
    public string FileName { get; init; } = string.Empty;
    public int Index { get; init; }
    public ushort FailCount { get; init; }

    public static MiniResRequest DecodeFromQueryParam(string urlDecodedParam, string password)
    {
        var plain = LockBoxCrypto.DecodeDataFromBase64(urlDecodedParam, password);
        return DecodeFromBytes(plain);
    }

    public static MiniResRequest DecodeFromBytes(ReadOnlySpan<byte> plain)
    {
        // Delphi packed record layout (32-bit):
        //   0: byte _Type
        //   1: byte Important (Boolean)
        //   2: ShortString[200] (201 bytes)
        // 203: Int32 Index
        // 207: UInt16 FailCount
        // 209: Pointer Data (ignored; 4 bytes in 32-bit)
        //
        // Delphi 64-bit would have an 8-byte pointer at the end. We ignore it.
        if (plain.Length < 209)
        {
            throw new InvalidDataException($"MiniResRequest buffer too small ({plain.Length} bytes).");
        }

        var type = plain[0];
        var important = plain[1] != 0;
        var fileName = DelphiBinary.ReadShortString(plain, 2, 200);
        var index = BinaryPrimitives.ReadInt32LittleEndian(plain.Slice(203, 4));
        var failCount = BinaryPrimitives.ReadUInt16LittleEndian(plain.Slice(207, 2));

        return new MiniResRequest
        {
            Type = type,
            Important = important,
            FileName = fileName,
            Index = index,
            FailCount = failCount
        };
    }
}

