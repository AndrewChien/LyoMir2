using LyoMicroServer.Shared.Formats;

namespace LyoMicroServer.Shared.Resources;

public sealed class ImageResourceManager : IDisposable
{
    private readonly Dictionary<string, ImageResourceFileBase> _images = new(StringComparer.OrdinalIgnoreCase);

    public void Add(string password, string sourcePath, string relativePath)
    {
        var ext = Path.GetExtension(sourcePath).ToUpperInvariant();
        ImageResourceFileBase file = ext switch
        {
            ".WIL" or ".WIS" => new WilImageResourceFile(sourcePath, relativePath),
            ".WZL" => new WzlImageResourceFile(sourcePath, relativePath),
            ".DATA" => new DataImageResourceFile(sourcePath, relativePath, password),
            _ => throw new NotSupportedException($"Unsupported image resource extension: {ext}")
        };

        _images[relativePath.ToUpperInvariant()] = file;
    }

    public bool TryGet(string relativePathUpper, out ImageResourceFileBase file) => _images.TryGetValue(relativePathUpper, out file!);

    public void WriteHeaders(Stream stream)
    {
        Span<byte> lenBytes = stackalloc byte[4];
        foreach (var kvp in _images)
        {
            var file = kvp.Value;
            var nameBytes = Encoding.UTF8.GetBytes(file.RelativePath);

            stream.WriteByte(file.Type);
            BinaryPrimitives.WriteInt32LittleEndian(lenBytes, nameBytes.Length);
            stream.Write(lenBytes);
            stream.Write(nameBytes);
            stream.Write(file.HeaderBytes);
        }
    }

    public void ClearAll()
    {
        foreach (var img in _images.Values)
        {
            img.Dispose();
        }

        _images.Clear();
    }

    public void Dispose() => ClearAll();
}
