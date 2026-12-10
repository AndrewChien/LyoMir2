using System.Buffers.Binary;
using LyoMicroServer.Shared.Formats;
using LyoMicroServer.Shared.Resources;

namespace MiniClientTool;

internal static class MiniDataMerger
{
    public static void Merge(string miniDataDir, string outputDir)
    {
        var dirInfo = new DirectoryInfo(miniDataDir);
        if (!dirInfo.Exists)
        {
            throw new DirectoryNotFoundException(miniDataDir);
        }

        var baseName = dirInfo.Name;
        var miniDataPath = Path.Combine(dirInfo.FullName, baseName + ".MiniData");
        if (!File.Exists(miniDataPath))
        {
            throw new FileNotFoundException("缺少 .MiniData", miniDataPath);
        }

        var desc = MiniDataDescriptor.LoadFromFile(miniDataPath);
        Directory.CreateDirectory(outputDir);

        var outFile = Path.Combine(outputDir, baseName + (desc.Format == WzlDataFormat.Wzl ? ".wzl" : ".Data"));
        DoMergeAllParts(desc, dirInfo.FullName, baseName, outFile);
        Console.WriteLine($"合并完成：{outFile}");
    }

    private static void DoMergeAllParts(MiniDataDescriptor desc, string partDir, string baseName, string outFile)
    {
        for (var part = 0; part < desc.PartCount; part++)
        {
            var start = part == 0 ? 0 : desc.PartEndIndexes[part - 1] + 1;
            var end = desc.PartEndIndexes[part];

            var partPath = Path.Combine(partDir, baseName + (desc.Format == WzlDataFormat.Data ? ".data" : ".wzl") + part);
            if (!File.Exists(partPath))
            {
                throw new FileNotFoundException("缺少分片文件", partPath);
            }

            using var partStream = File.OpenRead(partPath);
            MergePart(outFile, desc, start, end, partStream);
        }
    }

    private static void MergePart(string outFile, MiniDataDescriptor desc, int startIndex, int endIndex, Stream partStream)
    {
        var needHeaderUpdate = false;
        Directory.CreateDirectory(Path.GetDirectoryName(outFile) ?? ".");

        FileStream fileStream;
        if (!File.Exists(outFile))
        {
            fileStream = File.Open(outFile, FileMode.Create, FileAccess.ReadWrite, FileShare.None);
            needHeaderUpdate = true;

            if (desc.Format == WzlDataFormat.Wzl)
            {
                fileStream.Write(BuildWzlHeader(desc.ImageCount));
            }
            else
            {
                if (desc.DataHeader80 is null)
                {
                    throw new InvalidDataException("MiniData 缺少 DataHeader80");
                }

                fileStream.Write(desc.DataHeader80);
            }
        }
        else
        {
            fileStream = File.Open(outFile, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        }

        using (fileStream)
        {
            if (desc.Format == WzlDataFormat.Wzl)
            {
                MergePartWzl(outFile, desc.ImageCount, startIndex, endIndex, partStream, fileStream, needHeaderUpdate);
            }
            else
            {
                MergePartData(desc, startIndex, endIndex, partStream, fileStream, needHeaderUpdate);
            }
        }
    }

    private static void MergePartWzl(string outFile, int imageCount, int startIndex, int endIndex, Stream partStream, FileStream fileStream, bool needHeaderUpdate)
    {
        var wzxPath = Path.ChangeExtension(outFile, ".wzx");
        var indexHeader = new byte[48];
        BinaryPrimitives.WriteInt32LittleEndian(indexHeader.AsSpan(44, 4), imageCount);

        int[] indexArr;
        FileStream wzx;

        if (needHeaderUpdate || !File.Exists(wzxPath))
        {
            wzx = File.Open(wzxPath, FileMode.Create, FileAccess.ReadWrite, FileShare.None);
            wzx.Write(indexHeader);
            indexArr = Enumerable.Repeat(-1, imageCount).ToArray();
        }
        else
        {
            wzx = File.Open(wzxPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            if (wzx.Length < 48 + imageCount * 4)
            {
                wzx.SetLength(0);
                wzx.Write(indexHeader);
                indexArr = Enumerable.Repeat(-1, imageCount).ToArray();
            }
            else
            {
                wzx.Position = 48;
                indexArr = ReadInt32Array(wzx, imageCount);
            }
        }

        using (wzx)
        {
            MergePayload(descFormat: WzlDataFormat.Wzl, startIndex, endIndex, partStream, fileStream, indexArr);

            wzx.Position = 48;
            WriteInt32Array(wzx, indexArr);
        }
    }

    private static void MergePartData(MiniDataDescriptor desc, int startIndex, int endIndex, Stream partStream, FileStream fileStream, bool needHeaderUpdate)
    {
        if (desc.DataHeader80 is null)
        {
            throw new InvalidDataException("MiniData 缺少 DataHeader80");
        }

        PackDataHeader header;
        int[] indexArr;

        if (needHeaderUpdate)
        {
            header = PackDataHeader.Decrypt(desc.DataHeader80);
            header = header with { ImageCount = desc.ImageCount };

            var encHeader = header.Encrypt();
            if (encHeader.Length != 80)
            {
                throw new InvalidDataException("Data header encrypt size != 80");
            }

            fileStream.Position = 0;
            fileStream.Write(encHeader);
            fileStream.SetLength(80);
            indexArr = Enumerable.Repeat(-1, desc.ImageCount).ToArray();
        }
        else
        {
            fileStream.Position = 0;
            var encHeader = new byte[80];
            fileStream.ReadExactly(encHeader);
            header = PackDataHeader.Decrypt(encHeader);

            fileStream.Position = header.IndexOffset;
            if (fileStream.Length - fileStream.Position < desc.ImageCount * 4L)
            {
                // reset
                var resetHeader = header with { ImageCount = desc.ImageCount, IndexOffset = 80 };
                fileStream.Position = 0;
                fileStream.Write(resetHeader.Encrypt());
                fileStream.SetLength(80);
                indexArr = Enumerable.Repeat(-1, desc.ImageCount).ToArray();
                needHeaderUpdate = true;
                header = resetHeader;
            }
            else
            {
                indexArr = ReadInt32Array(fileStream, desc.ImageCount);
            }
        }

        MergePayload(descFormat: WzlDataFormat.Data, startIndex, endIndex, partStream, fileStream, indexArr);

        if (needHeaderUpdate)
        {
            header = header with { IndexOffset = (int)fileStream.Position };
            WriteInt32Array(fileStream, indexArr);
            fileStream.Position = 0;
            fileStream.Write(header.Encrypt());
        }
        else
        {
            fileStream.Position = header.IndexOffset;
            WriteInt32Array(fileStream, indexArr);
        }
    }

    private static void MergePayload(WzlDataFormat descFormat, int startIndex, int endIndex, Stream partStream, FileStream fileStream, int[] indexArr)
    {
        Span<byte> u32 = stackalloc byte[4];
        partStream.ReadExactly(u32);
        var chk = BinaryPrimitives.ReadUInt32LittleEndian(u32);
        if (chk != MiniDataDescriptor.PartCheckCode)
        {
            throw new InvalidDataException("分片文件校验码错误");
        }

        for (var i = startIndex; i <= endIndex; i++)
        {
            if (indexArr[i] != -1)
            {
                return;
            }
        }

        fileStream.Position = fileStream.Length;

        for (var i = startIndex; i <= endIndex; i++)
        {
            indexArr[i] = (int)fileStream.Position;

            partStream.ReadExactly(u32);
            var len = BinaryPrimitives.ReadInt32LittleEndian(u32);
            if (len <= 0)
            {
                indexArr[i] = 0;
                continue;
            }

            CopyExactly(partStream, fileStream, len);
        }
    }

    private static byte[] BuildWzlHeader(int imageCount)
    {
        // TWZLImageHeader (64 bytes): Title ShortString[43] + IndexCount + others
        var header = new byte[64];
        LyoMicroServer.Shared.Formats.DelphiBinary.WriteShortString(header, 0, 43, "91GameEngineMiniResource");
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(44, 4), imageCount);
        return header;
    }

    private static int[] ReadInt32Array(Stream s, int count)
    {
        var result = new int[count];
        Span<byte> buf = stackalloc byte[4];
        for (var i = 0; i < count; i++)
        {
            s.ReadExactly(buf);
            result[i] = BinaryPrimitives.ReadInt32LittleEndian(buf);
        }

        return result;
    }

    private static void WriteInt32Array(Stream s, int[] values)
    {
        Span<byte> buf = stackalloc byte[4];
        foreach (var v in values)
        {
            BinaryPrimitives.WriteInt32LittleEndian(buf, v);
            s.Write(buf);
        }
    }

    private static void CopyExactly(Stream input, Stream output, int len)
    {
        var buffer = new byte[Math.Min(1024 * 64, len)];
        var remaining = len;
        while (remaining > 0)
        {
            var read = input.Read(buffer, 0, Math.Min(buffer.Length, remaining));
            if (read <= 0)
            {
                throw new EndOfStreamException();
            }

            output.Write(buffer, 0, read);
            remaining -= read;
        }
    }
}
