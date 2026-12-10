using LyoMicroServer.Shared.Compression;
using LyoMicroServer.Shared.Crypto;
using LyoMicroServer.Shared.Hashing;

namespace LyoMicroServer.Shared.Formats;

public sealed class MiniVerPackage
{
    private readonly Dictionary<string, ImagePartInfo> _imageParts = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _fileMd5 = new(StringComparer.OrdinalIgnoreCase);

    public bool Inited { get; private set; }
    public bool CheckPassword { get; init; } = true;
    public string Root { get; private set; } = string.Empty;

    public static void BuildPackage(IReadOnlyList<string> fileList, string root, string dstFileName, string password)
    {
        root = EnsureTrailingSeparator(Path.GetFullPath(root));

        var miniDataFiles = fileList.Where(f => string.Equals(Path.GetExtension(f), ".MINIDATA", StringComparison.OrdinalIgnoreCase)).ToList();
        var zFiles = fileList.Where(f => string.Equals(Path.GetExtension(f), ".Z", StringComparison.OrdinalIgnoreCase)).ToList();

        using var package = new MemoryStream();

        // Section 1: MiniData blobs
        var miniDataCountPos = package.Position;
        WriteInt32(package, 0); // placeholder
        var miniDataCount = 0;

        foreach (var miniDataPath in miniDataFiles)
        {
            if (!File.Exists(miniDataPath))
            {
                continue;
            }

            var relative = Path.GetRelativePath(root, Path.GetFullPath(miniDataPath));
            var dir = Path.GetDirectoryName(relative)?.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) ?? string.Empty;

            var nameBytes = Encoding.UTF8.GetBytes(dir);
            var fileBytes = File.ReadAllBytes(miniDataPath);

            WriteInt32(package, fileBytes.Length);
            WriteInt32(package, nameBytes.Length);
            package.Write(nameBytes);
            package.Write(fileBytes);
            miniDataCount++;
        }

        var endOfSection1 = package.Position;
        package.Position = miniDataCountPos;
        WriteInt32(package, miniDataCount);
        package.Position = endOfSection1;

        // Section 2: file md5 list from .z files
        var fileCountPos = package.Position;
        WriteInt32(package, 0); // placeholder
        var fileCount = 0;

        Span<byte> md5Bytes = stackalloc byte[32];
        foreach (var zPath in zFiles)
        {
            if (!File.Exists(zPath))
            {
                continue;
            }

            var relative = Path.GetRelativePath(root, Path.GetFullPath(zPath));
            if (relative.EndsWith(".z", StringComparison.OrdinalIgnoreCase))
            {
                relative = relative[..^2];
            }

            var nameBytes = Encoding.UTF8.GetBytes(relative);

            using (var fs = File.OpenRead(zPath))
            {
                if (fs.Length < 4 + 32)
                {
                    continue;
                }

                fs.Position = 4; // skip PART_CHK_CODE
                fs.ReadExactly(md5Bytes);
            }

            WriteInt32(package, 32);
            WriteInt32(package, nameBytes.Length);
            package.Write(nameBytes);
            package.Write(md5Bytes);
            fileCount++;
        }

        var endOfSection2 = package.Position;
        package.Position = fileCountPos;
        WriteInt32(package, fileCount);
        package.Position = endOfSection2;

        // Password MD5 (encoded)
        var md5 = HashUtils.Md5HexOfString(password);
        var encoded = LockBoxCrypto.EncodeSource(md5);
        var encodedBytes = Encoding.Latin1.GetBytes(encoded);
        WriteUInt16(package, checked((ushort)encodedBytes.Length));
        package.Write(encodedBytes);

        // Compress and write
        package.Position = 0;
        var compressed = ZlibCodec.Compress(package.ToArray(), CompressionLevel.SmallestSize);
        Directory.CreateDirectory(Path.GetDirectoryName(dstFileName) ?? ".");
        File.WriteAllBytes(dstFileName, compressed);
    }

    public void SetRoot(string root) => Root = EnsureTrailingSeparator(Path.GetFullPath(root));

    public void LoadPackageFromFile(string fileName, string password)
    {
        if (!File.Exists(fileName))
        {
            return;
        }

        LoadPackageFromBytes(File.ReadAllBytes(fileName), password);
    }

    public void LoadPackageFromBytes(ReadOnlySpan<byte> compressedData, string password)
    {
        _imageParts.Clear();
        _fileMd5.Clear();
        Inited = false;

        var plain = ZlibCodec.Decompress(compressedData);
        using var ms = new MemoryStream(plain, writable: false);

        var miniDataCount = ReadInt32(ms);
        for (var i = 0; i < miniDataCount; i++)
        {
            var fileSize = ReadInt32(ms);
            var fileNameSize = ReadInt32(ms);
            var nameBytes = ReadExact(ms, fileNameSize);
            var fileBytes = ReadExact(ms, fileSize);

            var fileName = Encoding.UTF8.GetString(nameBytes);
            using var bin = new MemoryStream(fileBytes, writable: false);
            var desc = MiniDataDescriptor.LoadFromStream(bin);

            var info = ImagePartInfo.FromMiniData(fileName, desc);
            _imageParts[GetImageFileHashKeyName(fileName)] = info;
        }

        var fileCount = ReadInt32(ms);
        for (var i = 0; i < fileCount; i++)
        {
            var md5Size = ReadInt32(ms);
            var fileNameSize = ReadInt32(ms);
            var nameBytes = ReadExact(ms, fileNameSize);
            var md5Bytes = ReadExact(ms, md5Size);

            var fileName = Encoding.UTF8.GetString(nameBytes).ToUpperInvariant();
            var md5 = Encoding.Latin1.GetString(md5Bytes);
            _fileMd5[fileName] = md5;
        }

        var passwordLen = ReadUInt16(ms);
        var encodedBytes = ReadExact(ms, passwordLen);
        var encoded = Encoding.Latin1.GetString(encodedBytes);
        var storedPasswordMd5 = LockBoxCrypto.DecodeSource(encoded);

        // Add image md5 entries
        foreach (var kvp in _imageParts)
        {
            _fileMd5[kvp.Value.FileName.ToUpperInvariant()] = kvp.Value.Md5;
        }

        if (CheckPassword)
        {
            var inputMd5 = HashUtils.Md5HexOfString(password);
            if (!string.Equals(inputMd5, storedPasswordMd5, StringComparison.OrdinalIgnoreCase))
            {
                _imageParts.Clear();
                _fileMd5.Clear();
                Inited = false;
                return;
            }
        }

        Inited = true;
    }

    public bool IncludeFile(string fullPathOrRelative)
    {
        var rel = MakeRelative(fullPathOrRelative);
        return _fileMd5.ContainsKey(rel.ToUpperInvariant());
    }

    public WzlDataFormat IncludeImageFile(string fullPathOrRelative)
    {
        var rel = MakeRelative(fullPathOrRelative);
        rel = Path.ChangeExtension(rel.ToUpperInvariant(), null);
        return _imageParts.TryGetValue(rel, out var info) ? info.Format : WzlDataFormat.None;
    }

    public bool TryGetImagePartInfo(string fileName, out ImagePartInfo partInfo) =>
        _imageParts.TryGetValue(GetImageFileHashKeyName(fileName), out partInfo!);

    public IEnumerable<(string FileName, string Md5)> EnumerateFileMd5() => _fileMd5.Select(kvp => (kvp.Key, kvp.Value));

    public IEnumerable<ImagePartInfo> EnumerateImages() => _imageParts.Values;

    private string MakeRelative(string fullPathOrRelative)
    {
        if (string.IsNullOrEmpty(Root))
        {
            return fullPathOrRelative;
        }

        var full = Path.GetFullPath(fullPathOrRelative);
        if (!full.StartsWith(Root, StringComparison.OrdinalIgnoreCase))
        {
            return fullPathOrRelative;
        }

        return full[Root.Length..];
    }

    public static string GetImageFileHashKeyName(string fileName) => Path.ChangeExtension(fileName, null).ToUpperInvariant();

    private static string EnsureTrailingSeparator(string path)
    {
        if (string.IsNullOrEmpty(path))
        {
            return path;
        }

        return path.EndsWith(Path.DirectorySeparatorChar) ? path : path + Path.DirectorySeparatorChar;
    }

    private static void WriteInt32(Stream s, int value)
    {
        Span<byte> buf = stackalloc byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(buf, value);
        s.Write(buf);
    }

    private static int ReadInt32(Stream s)
    {
        Span<byte> buf = stackalloc byte[4];
        s.ReadExactly(buf);
        return BinaryPrimitives.ReadInt32LittleEndian(buf);
    }

    private static void WriteUInt16(Stream s, ushort value)
    {
        Span<byte> buf = stackalloc byte[2];
        BinaryPrimitives.WriteUInt16LittleEndian(buf, value);
        s.Write(buf);
    }

    private static ushort ReadUInt16(Stream s)
    {
        Span<byte> buf = stackalloc byte[2];
        s.ReadExactly(buf);
        return BinaryPrimitives.ReadUInt16LittleEndian(buf);
    }

    private static byte[] ReadExact(Stream s, int length)
    {
        var buffer = new byte[length];
        s.ReadExactly(buffer);
        return buffer;
    }
}
