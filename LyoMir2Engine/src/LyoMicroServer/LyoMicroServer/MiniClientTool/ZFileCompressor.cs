using System.Buffers.Binary;
using System.IO.Compression;
using LyoMicroServer.Shared.Formats;
using LyoMicroServer.Shared.Hashing;

namespace MiniClientTool;

internal static class ZFileCompressor
{
    public static void CompressSingle(string inputFile, string outputDir)
    {
        Directory.CreateDirectory(outputDir);
        var ext = Path.GetExtension(inputFile);
        var baseName = Path.GetFileNameWithoutExtension(inputFile);
        var outFile = Path.Combine(outputDir, baseName + ext + ".z");
        CompressToZ(inputFile, outFile);
    }

    public static void CompressForCategory(string inputFile, string outputDir)
    {
        Directory.CreateDirectory(outputDir);
        var ext = Path.GetExtension(inputFile);
        var baseName = Path.GetFileNameWithoutExtension(inputFile);
        var outFile = Path.Combine(outputDir, baseName + ext + ".z");
        CompressToZ(inputFile, outFile);
    }

    public static void CompressToZ(string inputFile, string outFile)
    {
        if (!File.Exists(inputFile))
        {
            return;
        }

        var md5 = HashUtils.Md5HexOfFile(inputFile);

        if (File.Exists(outFile))
        {
            try
            {
                using var fs = File.OpenRead(outFile);
                Span<byte> chk = stackalloc byte[4];
                fs.ReadExactly(chk);
                var code = BinaryPrimitives.ReadUInt32LittleEndian(chk);
                if (code == MiniDataDescriptor.PartCheckCode)
                {
                    Span<byte> md5Bytes = stackalloc byte[32];
                    fs.ReadExactly(md5Bytes);
                    var oldMd5 = System.Text.Encoding.Latin1.GetString(md5Bytes);
                    if (string.Equals(oldMd5, md5, StringComparison.Ordinal))
                    {
                        return;
                    }
                }
            }
            catch
            {
                // ignore and rebuild
            }
        }

        Directory.CreateDirectory(Path.GetDirectoryName(outFile) ?? ".");

        using var input = File.OpenRead(inputFile);
        using var output = File.Create(outFile);

        Span<byte> u32 = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32LittleEndian(u32, MiniDataDescriptor.PartCheckCode);
        output.Write(u32);

        var md5BytesNew = System.Text.Encoding.Latin1.GetBytes(md5);
        output.Write(md5BytesNew);

        using (var z = new ZLibStream(output, CompressionLevel.SmallestSize, leaveOpen: true))
        {
            input.CopyTo(z);
        }

        Console.WriteLine($"写入压缩：{outFile}");
    }
}
