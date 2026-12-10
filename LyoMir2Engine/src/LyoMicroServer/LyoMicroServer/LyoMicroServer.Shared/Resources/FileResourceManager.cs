using LyoMicroServer.Shared.Formats;

namespace LyoMicroServer.Shared.Resources;

public sealed record FileResourceItem(string Name, string SourcePath, string PackedPath);

public sealed class FileResourceManager
{
    private readonly Dictionary<string, FileResourceItem> _files = new(StringComparer.OrdinalIgnoreCase);

    public void Add(string name, string sourcePath, string packedPath)
    {
        _files[name.ToUpperInvariant()] = new FileResourceItem(name, sourcePath, packedPath);
    }

    public bool TryGet(string nameUpper, out FileResourceItem item) => _files.TryGetValue(nameUpper, out item!);

    public void WriteHeaders(Stream stream)
    {
        Span<byte> lenBytes = stackalloc byte[4];
        foreach (var kvp in _files)
        {
            var nameBytes = Encoding.UTF8.GetBytes(kvp.Value.Name);

            stream.WriteByte(MiniResourceTypes.TypeAnyFile);
            BinaryPrimitives.WriteInt32LittleEndian(lenBytes, nameBytes.Length);
            stream.Write(lenBytes);
            stream.Write(nameBytes);
        }
    }
}
