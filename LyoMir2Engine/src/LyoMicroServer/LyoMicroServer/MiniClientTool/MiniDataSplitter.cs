using System.Buffers.Binary;
using LyoMicroServer.Shared.Formats;
using LyoMicroServer.Shared.Hashing;
using LyoMicroServer.Shared.Resources;

namespace MiniClientTool;

internal static class MiniDataSplitter
{
    public static int Split(string inputFile, string outputBaseDir, int partSize, string dataPassword)
    {
        var ext = Path.GetExtension(inputFile).ToUpperInvariant();
        if (ext is not (".WZL" or ".DATA"))
        {
            throw new ArgumentException("仅支持 .wzl/.data", nameof(inputFile));
        }

        var baseName = Path.GetFileNameWithoutExtension(inputFile);
        var outDir = Path.Combine(outputBaseDir, baseName);
        Directory.CreateDirectory(outDir);

        var md5 = HashUtils.Md5HexOfFile(inputFile);
        var miniDataPath = Path.Combine(outDir, baseName + ".MiniData");

        if (File.Exists(miniDataPath))
        {
            try
            {
                var old = MiniDataDescriptor.LoadFromFile(miniDataPath);
                if (string.Equals(old.Md5, md5, StringComparison.Ordinal))
                {
                    Console.WriteLine($"未变化，跳过：{inputFile}");
                    return 1;
                }
            }
            catch
            {
                // ignore and rebuild
            }
        }

        using ImageResourceFileBase src = ext == ".WZL"
            ? new WzlImageResourceFile(inputFile, baseName)
            : new DataImageResourceFile(inputFile, baseName, dataPassword);

        if (src.ImageCount <= 0)
        {
            Console.WriteLine($"图片数为 0，跳过：{inputFile}");
            return 2;
        }

        var partEnd = CalcParts(src, partSize);
        var format = ext == ".WZL" ? WzlDataFormat.Wzl : WzlDataFormat.Data;

        Span<byte> u32 = stackalloc byte[4];

        for (var part = 0; part < partEnd.Count; part++)
        {
            var start = part == 0 ? 0 : partEnd[part - 1] + 1;
            var end = partEnd[part];

            var partPath = Path.Combine(outDir, baseName + (format == WzlDataFormat.Data ? ".data" : ".wzl") + part);
            using var fs = File.Create(partPath);

            BinaryPrimitives.WriteUInt32LittleEndian(u32, MiniDataDescriptor.PartCheckCode);
            fs.Write(u32);

            for (var idx = start; idx <= end; idx++)
            {
                var raw = src.GetEntryRaw(idx);
                BinaryPrimitives.WriteInt32LittleEndian(u32, raw.Length);
                fs.Write(u32);
                if (raw.Length > 0)
                {
                    fs.Write(raw);
                }
            }

            Console.WriteLine($"写入分片：{partPath}");
        }

        byte[]? dataHeader = null;
        if (format == WzlDataFormat.Data)
        {
            using var headerStream = File.OpenRead(inputFile);
            dataHeader = headerStream.ReadExactlyToArray(80);
        }

        var desc = new MiniDataDescriptor
        {
            Format = format,
            Md5 = md5,
            ImageCount = src.ImageCount,
            PartCount = partEnd.Count,
            PartEndIndexes = partEnd.ToArray(),
            DataHeader80 = dataHeader
        };

        desc.SaveToFile(miniDataPath);
        Console.WriteLine($"写入描述：{miniDataPath}");
        return 0;
    }

    private static List<int> CalcParts(ImageResourceFileBase src, int partSize)
    {
        var ends = new List<int>();
        var size = 0;
        for (var i = 0; i < src.ImageCount; i++)
        {
            var len = src.GetEntryRaw(i).Length;
            size += len;
            if (size > partSize || i == src.ImageCount - 1)
            {
                ends.Add(i);
                size = 0;
            }
        }

        return ends;
    }

    private static byte[] ReadExactlyToArray(this Stream stream, int len)
    {
        var buffer = new byte[len];
        stream.ReadExactly(buffer);
        return buffer;
    }
}
