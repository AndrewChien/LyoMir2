namespace LyoMicroServer.Shared.Formats;

public enum WzlDataFormat
{
    None = 0,
    Wzl = 1,
    Data = 2
}

public sealed class MiniDataDescriptor
{
    public const uint MiniDataCheckCode = 0xFFBBCCDD;
    public const uint MiniWzlCheckCode = 0xFFCCBBEE;
    public const uint PartCheckCode = 0xCCFFEEDD;

    public required WzlDataFormat Format { get; init; }
    public required string Md5 { get; init; } // 32 chars
    public required int ImageCount { get; init; }
    public required int PartCount { get; init; }
    public required int[] PartEndIndexes { get; init; }
    public byte[]? DataHeader80 { get; init; } // only for Data format; stored encrypted in source data file

    public static MiniDataDescriptor LoadFromFile(string filePath)
    {
        using var fs = File.OpenRead(filePath);
        return LoadFromStream(fs);
    }

    public static MiniDataDescriptor LoadFromStream(Stream stream)
    {
        Span<byte> u32 = stackalloc byte[4];
        stream.ReadExactly(u32);
        var flag = BinaryPrimitives.ReadUInt32LittleEndian(u32);

        if (flag is not (MiniDataCheckCode or MiniWzlCheckCode))
        {
            throw new InvalidDataException($"Invalid MiniData header flag: 0x{flag:X8}");
        }

        Span<byte> md5Bytes = stackalloc byte[32];
        stream.ReadExactly(md5Bytes);
        var md5 = Encoding.Latin1.GetString(md5Bytes);

        Span<byte> i32 = stackalloc byte[4];
        stream.ReadExactly(i32);
        var imageCount = BinaryPrimitives.ReadInt32LittleEndian(i32);
        stream.ReadExactly(i32);
        var partCount = BinaryPrimitives.ReadInt32LittleEndian(i32);

        byte[]? dataHeader = null;
        var format = flag == MiniWzlCheckCode ? WzlDataFormat.Wzl : WzlDataFormat.Data;

        if (format == WzlDataFormat.Data)
        {
            dataHeader = new byte[80];
            stream.ReadExactly(dataHeader);
        }

        var partEndIndexes = new int[Math.Max(partCount, 0)];
        for (var i = 0; i < partEndIndexes.Length; i++)
        {
            stream.ReadExactly(i32);
            partEndIndexes[i] = BinaryPrimitives.ReadInt32LittleEndian(i32);
        }

        return new MiniDataDescriptor
        {
            Format = format,
            Md5 = md5,
            ImageCount = imageCount,
            PartCount = partCount,
            PartEndIndexes = partEndIndexes,
            DataHeader80 = dataHeader
        };
    }

    public void SaveToFile(string filePath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(filePath) ?? ".");
        using var fs = File.Create(filePath);
        SaveToStream(fs);
    }

    public void SaveToStream(Stream stream)
    {
        var flag = Format switch
        {
            WzlDataFormat.Wzl => MiniWzlCheckCode,
            WzlDataFormat.Data => MiniDataCheckCode,
            _ => throw new InvalidOperationException("Invalid format.")
        };

        Span<byte> u32 = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32LittleEndian(u32, flag);
        stream.Write(u32);

        var md5Bytes = Encoding.Latin1.GetBytes((Md5 ?? string.Empty).PadRight(32, '0')[..32]);
        stream.Write(md5Bytes);

        BinaryPrimitives.WriteInt32LittleEndian(u32, ImageCount);
        stream.Write(u32);
        BinaryPrimitives.WriteInt32LittleEndian(u32, PartCount);
        stream.Write(u32);

        if (Format == WzlDataFormat.Data)
        {
            if (DataHeader80 is null || DataHeader80.Length != 80)
            {
                throw new InvalidOperationException("DataHeader80 must be exactly 80 bytes for Data format MiniData.");
            }

            stream.Write(DataHeader80);
        }

        foreach (var endIndex in PartEndIndexes)
        {
            BinaryPrimitives.WriteInt32LittleEndian(u32, endIndex);
            stream.Write(u32);
        }
    }
}

public sealed class ImagePartInfo
{
    public required string FileName { get; init; }
    public required string Md5 { get; init; }
    public required WzlDataFormat Format { get; init; }
    public required int ImageCount { get; init; }
    public required int PartCount { get; init; }
    public required int[] PartEndIndexes { get; init; }
    public byte[]? DataHeader80 { get; init; }

    public int[] ImageIndexToPart { get; private set; } = [];
    public (int StartIndex, int EndIndex)[] PartRanges { get; private set; } = [];

    public static ImagePartInfo FromMiniData(string fileName, MiniDataDescriptor desc)
    {
        var info = new ImagePartInfo
        {
            FileName = fileName,
            Md5 = desc.Md5,
            Format = desc.Format,
            ImageCount = desc.ImageCount,
            PartCount = desc.PartCount,
            PartEndIndexes = desc.PartEndIndexes,
            DataHeader80 = desc.DataHeader80
        };

        info.BuildIndex();
        return info;
    }

    public bool TryGetPartRange(int partIndex, out int startIndex, out int endIndex)
    {
        if ((uint)partIndex >= (uint)PartRanges.Length)
        {
            startIndex = 0;
            endIndex = 0;
            return false;
        }

        (startIndex, endIndex) = PartRanges[partIndex];
        return true;
    }

    private void BuildIndex()
    {
        ImageIndexToPart = new int[Math.Max(0, ImageCount)];
        PartRanges = new (int StartIndex, int EndIndex)[Math.Max(0, PartCount)];

        var lastIndex = 0;
        for (var part = 0; part < PartCount; part++)
        {
            var end = PartEndIndexes[part];
            for (var idx = lastIndex; idx <= end && idx < ImageCount; idx++)
            {
                ImageIndexToPart[idx] = part;
            }

            var start = part == 0 ? 0 : PartRanges[part - 1].EndIndex + 1;
            PartRanges[part] = (start, end);
            lastIndex = end + 1;
        }
    }
}

