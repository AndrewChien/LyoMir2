using System.Buffers.Binary;
using LyoMicroServer.Shared.Formats;
using LyoMicroServer.Shared.Resources;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class ImageResourceRandomAccessTests
{
    private const int EntryCount = 8;

    [Fact]
    public async Task ConcurrentRawAndCompressedReadsDoNotShareAFileCursor()
    {
        string root = Path.Combine(Path.GetTempPath(), "lyomir2-random-access-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);

        try
        {
            ResourceFixture wzlFixture = CreateWzlFixture(root);
            ResourceFixture wilFixture = CreateWilFixture(root);
            ResourceFixture dataFixture = CreateDataFixture(root);

            using var wzl = new WzlImageResourceFile(wzlFixture.Path, "fixture.wzl");
            using var wil = new WilImageResourceFile(wilFixture.Path, "fixture.wil");
            using var data = new DataImageResourceFile(dataFixture.Path, "fixture.data", string.Empty);

            ImageResourceFileBase[] resources = [wzl, wil, data];
            byte[][][] expectedRaw = [wzlFixture.ExpectedRaw, wilFixture.ExpectedRaw, dataFixture.ExpectedRaw];
            var expectedCompressed = new byte[resources.Length][][];

            for (var resourceIndex = 0; resourceIndex < resources.Length; resourceIndex++)
            {
                Assert.Equal(EntryCount, resources[resourceIndex].ImageCount);
                expectedCompressed[resourceIndex] = new byte[EntryCount][];
                for (var entryIndex = 0; entryIndex < EntryCount; entryIndex++)
                {
                    Assert.Equal(expectedRaw[resourceIndex][entryIndex], resources[resourceIndex].GetEntryRaw(entryIndex));
                    expectedCompressed[resourceIndex][entryIndex] = resources[resourceIndex].GetEntryCompressed(entryIndex);
                }

                resources[resourceIndex].ClearCache();
            }

            Task[] workers = Enumerable.Range(0, 24)
                .Select(worker => Task.Run(() =>
                {
                    for (var iteration = 0; iteration < 400; iteration++)
                    {
                        int resourceIndex = (worker + iteration) % resources.Length;
                        int entryIndex = ((worker * 17) + (iteration * 5)) % EntryCount;
                        ImageResourceFileBase resource = resources[resourceIndex];

                        if ((iteration & 1) == 0)
                        {
                            Assert.Equal(expectedRaw[resourceIndex][entryIndex], resource.GetEntryRaw(entryIndex));
                        }
                        else
                        {
                            Assert.Equal(expectedCompressed[resourceIndex][entryIndex], resource.GetEntryCompressed(entryIndex));
                        }
                    }
                }))
                .ToArray();

            await Task.WhenAll(workers);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static ResourceFixture CreateWzlFixture(string root)
    {
        string path = Path.Combine(root, "fixture.wzl");
        var header = new byte[64];
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(44, 4), EntryCount);
        var positions = new int[EntryCount];
        var expected = new byte[EntryCount][];

        using (var stream = new MemoryStream())
        {
            stream.Write(header);
            for (var index = 0; index < EntryCount; index++)
            {
                positions[index] = checked((int)stream.Position);
                byte[] payload = CreatePayload(index, 11 + index);
                var info = new byte[16];
                info[0] = 3;
                BinaryPrimitives.WriteInt16LittleEndian(info.AsSpan(4, 2), checked((short)payload.Length));
                BinaryPrimitives.WriteInt16LittleEndian(info.AsSpan(6, 2), 1);
                BinaryPrimitives.WriteUInt32LittleEndian(info.AsSpan(12, 4), checked((uint)payload.Length));
                stream.Write(info);
                stream.Write(payload);
                expected[index] = Combine(info, payload);
            }

            File.WriteAllBytes(path, stream.ToArray());
        }

        string indexPath = Path.ChangeExtension(path, ".wzx");
        using (var stream = new MemoryStream())
        {
            stream.Write(new byte[48]);
            WritePositions(stream, positions);
            File.WriteAllBytes(indexPath, stream.ToArray());
        }

        return new ResourceFixture(path, expected);
    }

    private static ResourceFixture CreateWilFixture(string root)
    {
        string path = Path.Combine(root, "fixture.wil");
        var header = new byte[60];
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(44, 4), EntryCount);
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(48, 4), 256);
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(56, 4), 0);
        var positions = new int[EntryCount];
        var expected = new byte[EntryCount][];

        using (var stream = new MemoryStream())
        {
            stream.Write(header);
            for (var index = 0; index < EntryCount; index++)
            {
                positions[index] = checked((int)stream.Position);
                byte[] payload = CreatePayload(index + 20, 13 + index);
                var info = new byte[12];
                BinaryPrimitives.WriteUInt16LittleEndian(info.AsSpan(0, 2), checked((ushort)payload.Length));
                BinaryPrimitives.WriteUInt16LittleEndian(info.AsSpan(2, 2), 1);
                stream.Write(info);
                stream.Write(payload);
                expected[index] = Combine(info, payload);
            }

            File.WriteAllBytes(path, stream.ToArray());
        }

        string indexPath = Path.ChangeExtension(path, ".wix");
        using (var stream = new MemoryStream())
        {
            stream.Write(new byte[52]);
            WritePositions(stream, positions);
            File.WriteAllBytes(indexPath, stream.ToArray());
        }

        return new ResourceFixture(path, expected);
    }

    private static ResourceFixture CreateDataFixture(string root)
    {
        string path = Path.Combine(root, "fixture.data");
        byte[] header = new PackDataHeader("test", EntryCount, PackDataHeader.EncryptedHeaderSize, 0, string.Empty).Encrypt();
        var positions = new int[EntryCount];
        var expected = new byte[EntryCount][];

        using var stream = new MemoryStream();
        stream.Write(header);
        long indexPosition = stream.Position;
        stream.Write(new byte[EntryCount * sizeof(int)]);

        for (var index = 0; index < EntryCount; index++)
        {
            positions[index] = checked((int)stream.Position);
            byte[] payload = CreatePayload(index + 40, 17 + index);
            var info = new byte[PackDataImageInfo.PlainSize];
            BinaryPrimitives.WriteUInt16LittleEndian(info.AsSpan(0, 2), checked((ushort)payload.Length));
            BinaryPrimitives.WriteUInt16LittleEndian(info.AsSpan(2, 2), 1);
            info[4] = 8;
            BinaryPrimitives.WriteUInt32LittleEndian(info.AsSpan(9, 4), checked((uint)payload.Length));
            stream.Write(info);
            stream.Write(payload);
            expected[index] = Combine(info, payload);
        }

        stream.Position = indexPosition;
        WritePositions(stream, positions);
        File.WriteAllBytes(path, stream.ToArray());
        return new ResourceFixture(path, expected);
    }

    private static void WritePositions(Stream stream, IEnumerable<int> positions)
    {
        Span<byte> buffer = stackalloc byte[sizeof(int)];
        foreach (int position in positions)
        {
            BinaryPrimitives.WriteInt32LittleEndian(buffer, position);
            stream.Write(buffer);
        }
    }

    private static byte[] CreatePayload(int seed, int length)
    {
        return Enumerable.Range(0, length)
            .Select(offset => unchecked((byte)((seed * 31) + (offset * 7))))
            .ToArray();
    }

    private static byte[] Combine(byte[] first, byte[] second)
    {
        var result = new byte[first.Length + second.Length];
        first.CopyTo(result, 0);
        second.CopyTo(result, first.Length);
        return result;
    }

    private sealed record ResourceFixture(string Path, byte[][] ExpectedRaw);
}
