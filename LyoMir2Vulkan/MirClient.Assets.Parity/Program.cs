using System.Buffers.Binary;
using System.IO.Compression;
using MirClient.Assets.Images;
using MirClient.Assets.Light;
using MirClient.Assets.PackData;
using MirClient.Assets.Palettes;
using MirClient.Assets.Wil;
using MirClient.Assets.Wis;
using MirClient.Assets.Wzl;

string workDir = Path.Combine(Path.GetTempPath(), "MirClient.Assets.Parity", Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(workDir);

try
{
    var checks = new List<(string Name, Action Check)>
    {
        ("WIL 8-bit palette, transparent index, mirror-y, offset", () => CheckWil8(workDir)),
        ("WIL 16-bit R5G6B5, transparent zero, mirror-y", () => CheckWil16(workDir)),
        ("WIL 24-bit storage with legacy 32-bit upload, mirror-y", () => CheckWil24(workDir)),
        ("WIL 32-bit forced alpha, transparent zero, mirror-y", () => CheckWil32(workDir)),
        ("WIL unsupported color count opens but skips decode", () => CheckWilUnsupportedColorCount(workDir)),
        ("WIS raw indexed image, transparent index, offset", () => CheckWisRaw8(workDir)),
        ("WIS RLE run/literal decode", () => CheckWisRle(workDir)),
        ("WZL 8-bit palette, transparent index, mirror-y, offset", () => CheckWzl8(workDir)),
        ("WZL compressed 24-bit, transparent zero, mirror-y", () => CheckWzlCompressed24(workDir)),
        ("WZL alpha nibble plane", () => CheckWzlAlpha(workDir)),
        ("PackData 8-bit zlib, transparent index, offset", () => CheckPackData8(workDir)),
        ("PackData 16-bit zlib R5G6B5, transparent zero", () => CheckPackData16(workDir)),
        ("PackData 24-bit zlib, transparent zero", () => CheckPackData24(workDir)),
        ("PackData 32-bit zlib forced alpha, transparent zero", () => CheckPackData32Dib(workDir)),
        ("PackData PNG32 zlib alpha preservation", () => CheckPackDataPng32(workDir)),
        ("PackData RealPng alpha preservation", () => CheckPackDataRealPng(workDir)),
        ("PNG alpha preservation", () => CheckPng(workDir)),
        ("Light DAT alpha scaling", () => CheckLightDat(workDir))
    };

    foreach ((string name, Action check) in checks)
    {
        check();
        Console.WriteLine($"PASS {name}");
    }

    CheckLocalPackDataSample();
    CheckLocalWilResources();

    Console.WriteLine($"Asset parity smoke checks passed: {checks.Count}");
}
finally
{
    try
    {
        Directory.Delete(workDir, recursive: true);
    }
    catch
    {
        // Temp cleanup failure should not hide parity results.
    }
}

static void CheckWil8(string dir)
{
    string wil = Path.Combine(dir, "sample.wil");
    string wix = Path.Combine(dir, "sample.wix");

    byte[] header = new byte[60];
    BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(44, 4), 1);
    BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(48, 4), 256);
    BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(52, 4), 0);
    BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(56, 4), 0);

    byte[] info = new byte[8];
    BinaryPrimitives.WriteUInt16LittleEndian(info.AsSpan(0, 2), 2);
    BinaryPrimitives.WriteUInt16LittleEndian(info.AsSpan(2, 2), 2);
    BinaryPrimitives.WriteInt16LittleEndian(info.AsSpan(4, 2), 3);
    BinaryPrimitives.WriteInt16LittleEndian(info.AsSpan(6, 2), -4);

    byte[] pixels = [1, 0, 0, 0, 2, 3, 0, 0];
    File.WriteAllBytes(wil, Concat(header, info, pixels));

    byte[] wixBytes = new byte[52];
    BinaryPrimitives.WriteInt32LittleEndian(wixBytes.AsSpan(48, 4), 60);
    File.WriteAllBytes(wix, wixBytes);

    using WilFile file = WilFile.Open(wil, wix);
    Require(file.BitCount == 8, $"WIL 8-bit bit count mismatch: {file.BitCount}.");
    Require(file.TryDecodeImage(0, out WilImage image), "WIL image decode failed.");
    Require(image.Width == 2 && image.Height == 2 && image.Px == 3 && image.Py == -4, "WIL metadata mismatch.");

    byte[] expected = PixelsFromPalette([2, 3, 1, 0]);
    AssertBytes(expected, image.Bgra32, "WIL pixels");
}

static void CheckWisRaw8(string dir)
{
    string wis = Path.Combine(dir, "sample.wis");

    byte[] imageBlock = new byte[1 + 12 + 4];
    int o = 1;
    BinaryPrimitives.WriteUInt32LittleEndian(imageBlock.AsSpan(o, 4), 0);
    BinaryPrimitives.WriteUInt16LittleEndian(imageBlock.AsSpan(o + 4, 2), 2);
    BinaryPrimitives.WriteUInt16LittleEndian(imageBlock.AsSpan(o + 6, 2), 2);
    BinaryPrimitives.WriteInt16LittleEndian(imageBlock.AsSpan(o + 8, 2), -7);
    BinaryPrimitives.WriteInt16LittleEndian(imageBlock.AsSpan(o + 10, 2), 8);
    imageBlock[o + 12] = 1;
    imageBlock[o + 13] = 0;
    imageBlock[o + 14] = 2;
    imageBlock[o + 15] = 3;

    byte[] index = new byte[12];
    BinaryPrimitives.WriteUInt32LittleEndian(index.AsSpan(0, 4), 1);
    BinaryPrimitives.WriteUInt32LittleEndian(index.AsSpan(4, 4), 16);
    BinaryPrimitives.WriteUInt32LittleEndian(index.AsSpan(8, 4), 0);
    File.WriteAllBytes(wis, Concat(imageBlock, index));

    using WisFile file = WisFile.Open(wis);
    Require(file.TryDecodeImage(0, out WilImage image), "WIS image decode failed.");
    Require(image.Width == 2 && image.Height == 2 && image.Px == -7 && image.Py == 8, "WIS metadata mismatch.");

    byte[] expected = PixelsFromPalette([1, 0, 2, 3]);
    AssertBytes(expected, image.Bgra32, "WIS pixels");
}

static void CheckWil16(string dir)
{
    string wil = Path.Combine(dir, "sample16.wil");
    string wix = Path.Combine(dir, "sample16.wix");

    byte[] header = new byte[60];
    BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(44, 4), 1);
    BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(48, 4), 65536);

    byte[] info = new byte[8];
    BinaryPrimitives.WriteUInt16LittleEndian(info.AsSpan(0, 2), 2);
    BinaryPrimitives.WriteUInt16LittleEndian(info.AsSpan(2, 2), 2);
    BinaryPrimitives.WriteInt16LittleEndian(info.AsSpan(4, 2), -1);
    BinaryPrimitives.WriteInt16LittleEndian(info.AsSpan(6, 2), 2);

    byte[] pixels = new byte[8];
    WriteRgb565(pixels.AsSpan(0, 2), 0xF800);
    WriteRgb565(pixels.AsSpan(2, 2), 0x0000);
    WriteRgb565(pixels.AsSpan(4, 2), 0x07E0);
    WriteRgb565(pixels.AsSpan(6, 2), 0x001F);
    File.WriteAllBytes(wil, Concat(header, info, pixels));

    byte[] wixBytes = new byte[52];
    BinaryPrimitives.WriteInt32LittleEndian(wixBytes.AsSpan(48, 4), 60);
    File.WriteAllBytes(wix, wixBytes);

    using WilFile file = WilFile.Open(wil, wix);
    Require(file.BitCount == 16, $"WIL 16-bit bit count mismatch: {file.BitCount}.");
    Require(file.TryDecodeImage(0, out WilImage image), "WIL 16-bit image decode failed.");
    Require(image.Width == 2 && image.Height == 2 && image.Px == -1 && image.Py == 2, "WIL 16-bit metadata mismatch.");

    byte[] expected =
    [
        0x00, 0xFC, 0x00, 0xFF,
        0xF8, 0x00, 0x00, 0xFF,
        0x00, 0x00, 0xF8, 0xFF,
        0x00, 0x00, 0x00, 0x00
    ];
    AssertBytes(expected, image.Bgra32, "WIL 16-bit pixels");
}

static void CheckWil24(string dir)
{
    string wil = Path.Combine(dir, "sample24.wil");
    string wix = Path.Combine(dir, "sample24.wix");

    byte[] header = new byte[60];
    BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(44, 4), 1);
    BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(48, 4), 16777216);

    byte[] info = new byte[8];
    BinaryPrimitives.WriteUInt16LittleEndian(info.AsSpan(0, 2), 2);
    BinaryPrimitives.WriteUInt16LittleEndian(info.AsSpan(2, 2), 2);
    BinaryPrimitives.WriteInt16LittleEndian(info.AsSpan(4, 2), 6);
    BinaryPrimitives.WriteInt16LittleEndian(info.AsSpan(6, 2), -9);

    byte[] pixels =
    [
        1, 2, 3, 0, 0, 0, 0, 0,
        4, 5, 6, 7, 8, 9, 0, 0
    ];
    File.WriteAllBytes(wil, Concat(header, info, pixels));

    byte[] wixBytes = new byte[52];
    BinaryPrimitives.WriteInt32LittleEndian(wixBytes.AsSpan(48, 4), 60);
    File.WriteAllBytes(wix, wixBytes);

    using WilFile file = WilFile.Open(wil, wix);
    Require(file.BitCount == 24, $"WIL 24-bit bit count mismatch: {file.BitCount}.");
    Require(file.TryDecodeImage(0, out WilImage image), "WIL 24-bit image decode failed.");
    Require(image.Width == 2 && image.Height == 2 && image.Px == 6 && image.Py == -9, "WIL 24-bit metadata mismatch.");

    byte[] expected =
    [
        4, 5, 6, 0xFF,
        8, 9, 0, 0xFF,
        1, 2, 3, 0xFF,
        0, 0, 0, 0
    ];
    AssertBytes(expected, image.Bgra32, "WIL 24-bit pixels");
}

static void CheckWil32(string dir)
{
    string wil = Path.Combine(dir, "sample32.wil");
    string wix = Path.Combine(dir, "sample32.wix");

    byte[] header = new byte[60];
    BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(44, 4), 1);
    BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(48, 4), 16777217);

    byte[] info = new byte[8];
    BinaryPrimitives.WriteUInt16LittleEndian(info.AsSpan(0, 2), 2);
    BinaryPrimitives.WriteUInt16LittleEndian(info.AsSpan(2, 2), 2);

    byte[] pixels = new byte[16];
    BinaryPrimitives.WriteUInt32LittleEndian(pixels.AsSpan(0, 4), 0x00112233);
    BinaryPrimitives.WriteUInt32LittleEndian(pixels.AsSpan(4, 4), 0x00000000);
    BinaryPrimitives.WriteUInt32LittleEndian(pixels.AsSpan(8, 4), 0x7F445566);
    BinaryPrimitives.WriteUInt32LittleEndian(pixels.AsSpan(12, 4), 0x01020304);
    File.WriteAllBytes(wil, Concat(header, info, pixels));

    byte[] wixBytes = new byte[52];
    BinaryPrimitives.WriteInt32LittleEndian(wixBytes.AsSpan(48, 4), 60);
    File.WriteAllBytes(wix, wixBytes);

    using WilFile file = WilFile.Open(wil, wix);
    Require(file.BitCount == 32, $"WIL 32-bit bit count mismatch: {file.BitCount}.");
    Require(file.TryDecodeImage(0, out WilImage image), "WIL 32-bit image decode failed.");

    byte[] expected =
    [
        0x66, 0x55, 0x44, 0xFF,
        0x04, 0x03, 0x02, 0xFF,
        0x33, 0x22, 0x11, 0xFF,
        0x00, 0x00, 0x00, 0x00
    ];
    AssertBytes(expected, image.Bgra32, "WIL 32-bit pixels");
}

static void CheckWilUnsupportedColorCount(string dir)
{
    string wil = Path.Combine(dir, "unsupported-color-count.wil");
    string wix = Path.Combine(dir, "unsupported-color-count.wix");

    byte[] header = new byte[60];
    BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(44, 4), 1);
    BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(48, 4), 12345);

    byte[] info = new byte[8];
    BinaryPrimitives.WriteUInt16LittleEndian(info.AsSpan(0, 2), 1);
    BinaryPrimitives.WriteUInt16LittleEndian(info.AsSpan(2, 2), 1);
    File.WriteAllBytes(wil, Concat(header, info, [0]));

    byte[] wixBytes = new byte[52];
    BinaryPrimitives.WriteInt32LittleEndian(wixBytes.AsSpan(48, 4), 60);
    File.WriteAllBytes(wix, wixBytes);

    using WilFile file = WilFile.Open(wil, wix);
    Require(file.BitCount == 0, $"WIL unsupported color count must map to skipped bit count, got {file.BitCount}.");
    Require(!file.TryDecodeImage(0, out _), "WIL unsupported color count should skip image decode.");
}

static void CheckWisRle(string dir)
{
    string wis = Path.Combine(dir, "rle.wis");

    byte[] payload = [2, 1, 0, 3, 2, 0, 3, 1, 4, 0, 0];
    byte[] imageBlock = new byte[1 + 12 + payload.Length];
    int o = 1;
    BinaryPrimitives.WriteUInt32LittleEndian(imageBlock.AsSpan(o, 4), 1);
    BinaryPrimitives.WriteUInt16LittleEndian(imageBlock.AsSpan(o + 4, 2), 3);
    BinaryPrimitives.WriteUInt16LittleEndian(imageBlock.AsSpan(o + 6, 2), 2);
    BinaryPrimitives.WriteInt16LittleEndian(imageBlock.AsSpan(o + 8, 2), 4);
    BinaryPrimitives.WriteInt16LittleEndian(imageBlock.AsSpan(o + 10, 2), -5);
    payload.CopyTo(imageBlock.AsSpan(o + 12));

    byte[] index = new byte[12];
    BinaryPrimitives.WriteUInt32LittleEndian(index.AsSpan(0, 4), 1);
    BinaryPrimitives.WriteUInt32LittleEndian(index.AsSpan(4, 4), (uint)(12 + payload.Length));
    BinaryPrimitives.WriteUInt32LittleEndian(index.AsSpan(8, 4), 0);
    File.WriteAllBytes(wis, Concat(imageBlock, index));

    using WisFile file = WisFile.Open(wis);
    Require(file.TryDecodeImage(0, out WilImage image), "WIS RLE image decode failed.");
    Require(image.Width == 3 && image.Height == 2 && image.Px == 4 && image.Py == -5, "WIS RLE metadata mismatch.");

    byte[] expected = PixelsFromPalette([1, 1, 2, 0, 3, 4]);
    AssertBytes(expected, image.Bgra32, "WIS RLE pixels");
}

static void CheckWzl8(string dir)
{
    string wzl = Path.Combine(dir, "sample.wzl");
    string wzx = Path.Combine(dir, "sample.wzx");

    byte[] header = new byte[64];
    BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(44, 4), 1);

    byte[] info = new byte[16];
    info[0] = 3;
    info[1] = 0;
    BinaryPrimitives.WriteInt16LittleEndian(info.AsSpan(4, 2), 2);
    BinaryPrimitives.WriteInt16LittleEndian(info.AsSpan(6, 2), 2);
    BinaryPrimitives.WriteInt16LittleEndian(info.AsSpan(8, 2), 5);
    BinaryPrimitives.WriteInt16LittleEndian(info.AsSpan(10, 2), -6);
    BinaryPrimitives.WriteUInt32LittleEndian(info.AsSpan(12, 4), 0);

    byte[] pixels = [1, 0, 2, 3];
    File.WriteAllBytes(wzl, Concat(header, info, pixels));

    byte[] wzxBytes = new byte[52];
    BinaryPrimitives.WriteInt32LittleEndian(wzxBytes.AsSpan(48, 4), 64);
    File.WriteAllBytes(wzx, wzxBytes);

    using WzlFile file = WzlFile.Open(wzl, wzx);
    Require(file.TryDecodeImage(0, out WilImage image), "WZL image decode failed.");
    Require(image.Width == 2 && image.Height == 2 && image.Px == 5 && image.Py == -6, "WZL metadata mismatch.");

    byte[] expected = PixelsFromPalette([2, 3, 1, 0]);
    AssertBytes(expected, image.Bgra32, "WZL pixels");
}

static void CheckWzlCompressed24(string dir)
{
    string wzl = Path.Combine(dir, "compressed24.wzl");
    string wzx = Path.Combine(dir, "compressed24.wzx");

    byte[] header = new byte[64];
    BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(44, 4), 1);

    byte[] info = new byte[16];
    info[0] = 6;
    info[1] = 0;
    BinaryPrimitives.WriteInt16LittleEndian(info.AsSpan(4, 2), 2);
    BinaryPrimitives.WriteInt16LittleEndian(info.AsSpan(6, 2), 2);
    BinaryPrimitives.WriteInt16LittleEndian(info.AsSpan(8, 2), -2);
    BinaryPrimitives.WriteInt16LittleEndian(info.AsSpan(10, 2), 3);

    byte[] raw =
    [
        1, 2, 3, 0, 0, 0,
        4, 5, 6, 7, 8, 9
    ];
    byte[] compressed = Zlib(raw);
    BinaryPrimitives.WriteUInt32LittleEndian(info.AsSpan(12, 4), (uint)compressed.Length);

    File.WriteAllBytes(wzl, Concat(header, info, compressed));
    byte[] wzxBytes = new byte[52];
    BinaryPrimitives.WriteInt32LittleEndian(wzxBytes.AsSpan(48, 4), 64);
    File.WriteAllBytes(wzx, wzxBytes);

    using WzlFile file = WzlFile.Open(wzl, wzx);
    Require(file.TryDecodeImage(0, out WilImage image), "WZL compressed 24-bit image decode failed.");
    Require(image.Width == 2 && image.Height == 2 && image.Px == -2 && image.Py == 3, "WZL compressed 24-bit metadata mismatch.");

    byte[] expected =
    [
        4, 5, 6, 0xFF,
        7, 8, 9, 0xFF,
        1, 2, 3, 0xFF,
        0, 0, 0, 0
    ];
    AssertBytes(expected, image.Bgra32, "WZL compressed 24-bit pixels");
}

static void CheckWzlAlpha(string dir)
{
    string wzl = Path.Combine(dir, "alpha.wzl");
    string wzx = Path.Combine(dir, "alpha.wzx");

    byte[] header = new byte[64];
    BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(44, 4), 1);

    byte[] info = new byte[16];
    info[0] = 5;
    info[1] = 9;
    BinaryPrimitives.WriteInt16LittleEndian(info.AsSpan(4, 2), 2);
    BinaryPrimitives.WriteInt16LittleEndian(info.AsSpan(6, 2), 2);
    BinaryPrimitives.WriteUInt32LittleEndian(info.AsSpan(12, 4), 0);

    byte[] color = new byte[8];
    WriteRgb565(color.AsSpan(0, 2), 0xF800);
    WriteRgb565(color.AsSpan(2, 2), 0x07E0);
    WriteRgb565(color.AsSpan(4, 2), 0x001F);
    WriteRgb565(color.AsSpan(6, 2), 0xFFFF);
    byte[] alpha = [0x21, 0x43];
    byte[] compressed = Zlib(Concat(color, alpha));

    BinaryPrimitives.WriteUInt32LittleEndian(info.AsSpan(12, 4), (uint)compressed.Length);

    File.WriteAllBytes(wzl, Concat(header, info, compressed));
    byte[] wzxBytes = new byte[52];
    BinaryPrimitives.WriteInt32LittleEndian(wzxBytes.AsSpan(48, 4), 64);
    File.WriteAllBytes(wzx, wzxBytes);

    using WzlFile file = WzlFile.Open(wzl, wzx);
    Require(file.TryDecodeImage(0, out WilImage image), "WZL alpha image decode failed.");

    byte[] expected =
    [
        0xF8, 0x00, 0x00, 0x10,
        0xF8, 0xFC, 0xF8, 0x20,
        0x00, 0x00, 0xF8, 0x30,
        0x00, 0xFC, 0x00, 0x40
    ];
    AssertBytes(expected, image.Bgra32, "WZL alpha pixels");
}

static void CheckPackData8(string dir)
{
    string data = Path.Combine(dir, "sample.data");

    byte[] raw = [1, 0, 2, 3];
    WritePackDataFile(data, 2, 2, 8, 7, -8, PackDataGraphicType.Dib, Zlib(raw));

    using PackDataFile file = PackDataFile.Open(data);
    Require(file.TryDecodeImage(0, out PackDataImage image), "PackData image decode failed.");
    Require(image.Width == 2 && image.Height == 2 && image.Px == 7 && image.Py == -8, "PackData metadata mismatch.");

    byte[] expected = PixelsFromPalette([1, 0, 2, 3]);
    AssertBytes(expected, image.Bgra32, "PackData pixels");
}

static void CheckPackData16(string dir)
{
    string data = Path.Combine(dir, "dib16.data");

    byte[] raw = new byte[8];
    WriteRgb565(raw.AsSpan(0, 2), 0xF800);
    WriteRgb565(raw.AsSpan(2, 2), 0x0000);
    WriteRgb565(raw.AsSpan(4, 2), 0x07E0);
    WriteRgb565(raw.AsSpan(6, 2), 0x001F);
    WritePackDataFile(data, 2, 2, 16, -2, 5, PackDataGraphicType.Dib, Zlib(raw));

    using PackDataFile file = PackDataFile.Open(data);
    Require(file.TryDecodeImage(0, out PackDataImage image), "PackData 16-bit image decode failed.");
    Require(image.Width == 2 && image.Height == 2 && image.Px == -2 && image.Py == 5, "PackData 16-bit metadata mismatch.");

    byte[] expected =
    [
        0x00, 0x00, 0xF8, 0xFF,
        0x00, 0x00, 0x00, 0x00,
        0x00, 0xFC, 0x00, 0xFF,
        0xF8, 0x00, 0x00, 0xFF
    ];
    AssertBytes(expected, image.Bgra32, "PackData 16-bit pixels");
}

static void CheckPackData24(string dir)
{
    string data = Path.Combine(dir, "dib24.data");
    byte[] raw =
    [
        1, 2, 3, 0, 0, 0,
        4, 5, 6, 7, 8, 9
    ];
    WritePackDataFile(data, 2, 2, 24, 3, -6, PackDataGraphicType.Dib, Zlib(raw));

    using PackDataFile file = PackDataFile.Open(data);
    Require(file.TryDecodeImage(0, out PackDataImage image), "PackData 24-bit image decode failed.");
    Require(image.Width == 2 && image.Height == 2 && image.Px == 3 && image.Py == -6, "PackData 24-bit metadata mismatch.");

    byte[] expected =
    [
        1, 2, 3, 0xFF,
        0, 0, 0, 0,
        4, 5, 6, 0xFF,
        7, 8, 9, 0xFF
    ];
    AssertBytes(expected, image.Bgra32, "PackData 24-bit pixels");
}

static void CheckPackData32Dib(string dir)
{
    string data = Path.Combine(dir, "dib32.data");

    byte[] raw = new byte[16];
    BinaryPrimitives.WriteUInt32LittleEndian(raw.AsSpan(0, 4), 0x00112233);
    BinaryPrimitives.WriteUInt32LittleEndian(raw.AsSpan(4, 4), 0x00000000);
    BinaryPrimitives.WriteUInt32LittleEndian(raw.AsSpan(8, 4), 0x7F445566);
    BinaryPrimitives.WriteUInt32LittleEndian(raw.AsSpan(12, 4), 0x01020304);
    WritePackDataFile(data, 2, 2, 32, -7, 8, PackDataGraphicType.Dib, Zlib(raw));

    using PackDataFile file = PackDataFile.Open(data);
    Require(file.TryDecodeImage(0, out PackDataImage image), "PackData 32-bit DIB image decode failed.");
    Require(image.Width == 2 && image.Height == 2 && image.Px == -7 && image.Py == 8, "PackData 32-bit DIB metadata mismatch.");

    byte[] expected =
    [
        0x33, 0x22, 0x11, 0xFF,
        0x00, 0x00, 0x00, 0x00,
        0x66, 0x55, 0x44, 0xFF,
        0x04, 0x03, 0x02, 0xFF
    ];
    AssertBytes(expected, image.Bgra32, "PackData 32-bit DIB pixels");
}

static void CheckPackDataPng32(string dir)
{
    string data = Path.Combine(dir, "png32.data");
    byte[] raw =
    [
        1, 2, 3, 4,
        5, 6, 7, 8,
        9, 10, 11, 12,
        13, 14, 15, 16
    ];
    WritePackDataFile(data, 2, 2, 32, 1, -1, PackDataGraphicType.Png, Zlib(raw));

    using PackDataFile file = PackDataFile.Open(data);
    Require(file.TryDecodeImage(0, out PackDataImage image), "PackData PNG32 image decode failed.");
    Require(image.Width == 2 && image.Height == 2 && image.Px == 1 && image.Py == -1, "PackData PNG32 metadata mismatch.");
    Require(!image.IsRealPng, "PackData PNG32 must not be marked as legacy PNG texture.");
    AssertBytes(raw, image.Bgra32, "PackData PNG32 pixels");
}

static void CheckPackDataRealPng(string dir)
{
    string data = Path.Combine(dir, "realpng.data");
    byte[] rgba =
    [
        10, 20, 30, 40,
        50, 60, 70, 80,
        90, 100, 110, 120,
        130, 140, 150, 160
    ];
    byte[] png = CreatePngRgba(2, 2, rgba);
    WritePackDataFile(data, 2, 2, 32, -3, 4, PackDataGraphicType.RealPng, png);

    using PackDataFile file = PackDataFile.Open(data);
    Require(file.TryDecodeImage(0, out PackDataImage image), "PackData RealPng image decode failed.");
    Require(image.Width == 2 && image.Height == 2 && image.Px == -3 && image.Py == 4, "PackData RealPng metadata mismatch.");
    Require(image.IsRealPng, "PackData RealPng must be marked as legacy PNG texture.");

    byte[] expected =
    [
        30, 20, 10, 40,
        70, 60, 50, 80,
        110, 100, 90, 120,
        150, 140, 130, 160
    ];
    AssertBytes(expected, image.Bgra32, "PackData RealPng pixels");
}

static void CheckPng(string dir)
{
    string png = Path.Combine(dir, "sample.png");
    byte[] rgba =
    [
        255, 0, 0, 128,
        0, 255, 0, 255,
        0, 0, 255, 64,
        0, 0, 0, 0
    ];
    WritePngRgba(png, 2, 2, rgba);

    PngImage image = PngImage.Read(png);
    byte[] expected =
    [
        0, 0, 255, 128,
        0, 255, 0, 255,
        255, 0, 0, 64,
        0, 0, 0, 0
    ];
    Require(image.Width == 2 && image.Height == 2, "PNG metadata mismatch.");
    AssertBytes(expected, image.Bgra32, "PNG pixels");
}

static void CheckLightDat(string dir)
{
    string dat = Path.Combine(dir, "lig0a.dat");
    byte[] bytes = new byte[12];
    BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(0, 4), 2);
    BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(4, 4), 2);
    bytes[8] = 0;
    bytes[9] = 15;
    bytes[10] = 30;
    bytes[11] = 60;
    File.WriteAllBytes(dat, bytes);

    LightDatFile light = LightDatFile.Read(dat);
    byte[] bgra = light.ToBgra32();
    byte[] expected =
    [
        0, 0, 0, 255,
        128, 128, 128, 255,
        255, 255, 255, 255,
        255, 255, 255, 255
    ];
    Require(light.Width == 2 && light.Height == 2, "Light metadata mismatch.");
    AssertBytes(expected, bgra, "Light pixels");
}

static void CheckLocalPackDataSample()
{
    string? samplePath = ResolveLocalPackDataSample();
    if (samplePath == null)
    {
        Console.WriteLine("SKIP PackData local resource sample not found.");
        return;
    }

    using PackDataFile file = PackDataFile.Open(samplePath);
    Require(file.Header.ImageCount == 3032, $"Local PackData sample image count mismatch: {file.Header.ImageCount}.");
    Require(file.Header.IndexOffset == 5_502_384, $"Local PackData sample index offset mismatch: {file.Header.IndexOffset}.");

    var bitCounts = new Dictionary<byte, int>();
    int decoded = 0;
    int decodeFailures = 0;
    for (int i = 0; i < file.ImageCount; i++)
    {
        if (file.TryReadImageInfo(i, out PackDataImageInfo info))
        {
            bitCounts.TryGetValue(info.BitCount, out int count);
            bitCounts[info.BitCount] = count + 1;

            if (!file.TryDecodeImage(i, out PackDataImage image))
            {
                decodeFailures++;
                continue;
            }

            Require(image.Width > 0 && image.Height > 0, "Local PackData sample decoded invalid dimensions.");
            Require(image.Bgra32.Length == checked(image.Width * image.Height * 4), "Local PackData sample decoded invalid pixel buffer length.");
            decoded++;
        }
    }

    Require(decoded > 0, $"Local PackData sample did not decode any image: {samplePath}");
    Require(decodeFailures == 0, $"Local PackData sample had {decodeFailures} undecodable indexed image(s): {samplePath}");
    Require(bitCounts.TryGetValue(8, out int bit8) && bit8 > 0, "Local PackData sample did not expose any 8-bit image info.");
    Require(bitCounts.TryGetValue(16, out int bit16) && bit16 > 0, "Local PackData sample did not expose any 16-bit image info.");

    string summary = string.Join(
        "; ",
        bitCounts.OrderBy(static item => item.Key).Select(static item => $"bits={item.Key}:{item.Value}"));

    Console.WriteLine($"PASS PackData local resource sample decoded {decoded} image(s): {summary}: {samplePath}");
}

static void CheckLocalWilResources()
{
    string? dataRoot = ResolveLocalWilResourceRoot();
    if (dataRoot == null)
    {
        Console.WriteLine("SKIP local WIL resource scan not found.");
        return;
    }

    string[] wilFiles = Directory.GetFiles(dataRoot, "*.wil", SearchOption.AllDirectories);
    if (wilFiles.Length == 0)
    {
        Console.WriteLine($"SKIP local WIL resource scan found no .wil files: {dataRoot}");
        return;
    }

    var headerCounts = new Dictionary<(int ColorCount, int VerFlag, int BitCount), int>();
    int decoded = 0;
    foreach (string wilPath in wilFiles)
    {
        (int colorCount, int verFlag, int bitCount) = ReadWilHeaderSummary(wilPath);
        var key = (colorCount, verFlag, bitCount);
        headerCounts.TryGetValue(key, out int count);
        headerCounts[key] = count + 1;

        Require(bitCount is 8 or 16 or 24 or 32 or 0, $"Unexpected WIL bit depth mapping: {wilPath}, colorCount={colorCount}, verFlag={verFlag}, bitCount={bitCount}");

        if (decoded >= 10 || bitCount == 0)
            continue;

        string wixPath = Path.ChangeExtension(wilPath, ".wix");
        using WilFile file = WilFile.Open(wilPath, File.Exists(wixPath) ? wixPath : null);
        int limit = Math.Min(file.ImageCount, 500);
        for (int i = 0; i < limit && decoded < 10; i++)
        {
            if (!file.TryDecodeImage(i, out WilImage image))
                continue;

            Require(image.Width > 0 && image.Height > 0, "Local WIL resource decoded invalid dimensions.");
            Require(image.Bgra32.Length == checked(image.Width * image.Height * 4), "Local WIL resource decoded invalid pixel buffer length.");
            decoded++;
            break;
        }
    }

    Require(decoded > 0, $"Local WIL resource scan did not decode any image: {dataRoot}");

    string summary = string.Join(
        "; ",
        headerCounts
            .OrderBy(static item => item.Key.ColorCount)
            .ThenBy(static item => item.Key.VerFlag)
            .ThenBy(static item => item.Key.BitCount)
            .Select(static item => $"colors={item.Key.ColorCount},ver={item.Key.VerFlag},bits={item.Key.BitCount}:{item.Value}"));

    Console.WriteLine($"PASS local WIL resource scan {wilFiles.Length} file(s), decoded {decoded}: {summary}");
}

static string? ResolveLocalPackDataSample()
{
    string? envPath = Environment.GetEnvironmentVariable("MIRCLIENT_PACKDATA_SAMPLE");
    if (!string.IsNullOrWhiteSpace(envPath) && File.Exists(envPath))
        return Path.GetFullPath(envPath);

    string cwd = Directory.GetCurrentDirectory();
    string[] candidates =
    [
        Path.Combine(cwd, "..", "Build", "Client", "data", "NewopUI.Data"),
        Path.Combine(cwd, "Build", "Client", "data", "NewopUI.Data"),
        Path.GetFullPath(Path.Combine(cwd, "..", "..", "Build", "Client", "data", "NewopUI.Data")),
        Path.Combine(cwd, "..", "Build", "Client", "Data", "NewopUI.Data"),
        Path.Combine(cwd, "Build", "Client", "Data", "NewopUI.Data"),
        Path.GetFullPath(Path.Combine(cwd, "..", "..", "Build", "Client", "Data", "NewopUI.Data"))
    ];

    foreach (string candidate in candidates)
    {
        if (File.Exists(candidate))
            return Path.GetFullPath(candidate);
    }

    return null;
}

static string? ResolveLocalWilResourceRoot()
{
    string? envPath = Environment.GetEnvironmentVariable("MIRCLIENT_WIL_ROOT");
    if (!string.IsNullOrWhiteSpace(envPath) && Directory.Exists(envPath))
        return Path.GetFullPath(envPath);

    string cwd = Directory.GetCurrentDirectory();
    string[] candidates =
    [
        Path.Combine(cwd, "..", "BuildVortice", "Client", "Data"),
        Path.Combine(cwd, "BuildVortice", "Client", "Data"),
        Path.GetFullPath(Path.Combine(cwd, "..", "..", "BuildVortice", "Client", "Data")),
        Path.Combine(cwd, "..", "Build", "Client", "Data"),
        Path.Combine(cwd, "Build", "Client", "Data"),
        Path.GetFullPath(Path.Combine(cwd, "..", "..", "Build", "Client", "Data"))
    ];

    foreach (string candidate in candidates)
    {
        if (Directory.Exists(candidate))
            return Path.GetFullPath(candidate);
    }

    return null;
}

static (int ColorCount, int VerFlag, int BitCount) ReadWilHeaderSummary(string path)
{
    byte[] bytes = File.ReadAllBytes(path);
    Require(bytes.Length >= 60, $"WIL header too short: {path}");
    byte[] header = bytes[..60];
    int colorCount = BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(48, 4));
    int verFlag = BinaryPrimitives.ReadInt32LittleEndian(header.AsSpan(56, 4));
    int bitCount = verFlag == 0x20
        ? 16
        : colorCount switch
        {
            256 => 8,
            65536 => 16,
            16777216 => 24,
            > 16777216 => 32,
            _ => 0
        };

    return (colorCount, verFlag, bitCount);
}

static byte[] PixelsFromPalette(byte[] indexes)
{
    byte[] bgra = new byte[indexes.Length * 4];
    for (int i = 0; i < indexes.Length; i++)
    {
        uint color = indexes[i] == 0 ? 0u : Mir2ColorTable.GetArgb(indexes[i]);
        int o = i * 4;
        bgra[o + 0] = (byte)(color & 0xFF);
        bgra[o + 1] = (byte)((color >> 8) & 0xFF);
        bgra[o + 2] = (byte)((color >> 16) & 0xFF);
        bgra[o + 3] = (byte)((color >> 24) & 0xFF);
    }

    return bgra;
}

static byte[] Zlib(byte[] raw)
{
    using var ms = new MemoryStream();
    using (var zlib = new ZLibStream(ms, CompressionLevel.SmallestSize, leaveOpen: true))
        zlib.Write(raw);
    return ms.ToArray();
}

static void WriteRgb565(Span<byte> dst, ushort value) => BinaryPrimitives.WriteUInt16LittleEndian(dst, value);

static void WritePackDataFile(string path, ushort width, ushort height, byte bitCount, short px, short py, PackDataGraphicType graphicType, byte[] payload)
{
    byte[] header = new byte[72];
    header[0] = 8;
    "PackData"u8.CopyTo(header.AsSpan(1));
    BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(44, 4), 1);
    BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(48, 4), 72);
    BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(52, 2), 0);

    byte[] index = new byte[4];
    BinaryPrimitives.WriteInt32LittleEndian(index, 76);

    byte[] info = new byte[14];
    BinaryPrimitives.WriteUInt16LittleEndian(info.AsSpan(0, 2), width);
    BinaryPrimitives.WriteUInt16LittleEndian(info.AsSpan(2, 2), height);
    info[4] = bitCount;
    BinaryPrimitives.WriteInt16LittleEndian(info.AsSpan(5, 2), px);
    BinaryPrimitives.WriteInt16LittleEndian(info.AsSpan(7, 2), py);
    BinaryPrimitives.WriteUInt32LittleEndian(info.AsSpan(9, 4), (uint)payload.Length);
    info[13] = (byte)graphicType;

    File.WriteAllBytes(path, Concat(header, index, info, payload));
}

static byte[] Concat(params byte[][] arrays)
{
    int total = arrays.Sum(static a => a.Length);
    byte[] result = new byte[total];
    int offset = 0;
    foreach (byte[] array in arrays)
    {
        array.CopyTo(result, offset);
        offset += array.Length;
    }

    return result;
}

static void WritePngRgba(string path, int width, int height, byte[] rgba)
{
    File.WriteAllBytes(path, CreatePngRgba(width, height, rgba));
}

static byte[] CreatePngRgba(int width, int height, byte[] rgba)
{
    using var ms = new MemoryStream();
    ms.Write([137, 80, 78, 71, 13, 10, 26, 10]);

    byte[] ihdr = new byte[13];
    BinaryPrimitives.WriteInt32BigEndian(ihdr.AsSpan(0, 4), width);
    BinaryPrimitives.WriteInt32BigEndian(ihdr.AsSpan(4, 4), height);
    ihdr[8] = 8;
    ihdr[9] = 6;
    WritePngChunk(ms, "IHDR", ihdr);

    byte[] scanlines = new byte[height * ((width * 4) + 1)];
    int src = 0;
    int dst = 0;
    for (int y = 0; y < height; y++)
    {
        scanlines[dst++] = 0;
        Array.Copy(rgba, src, scanlines, dst, width * 4);
        src += width * 4;
        dst += width * 4;
    }

    WritePngChunk(ms, "IDAT", Zlib(scanlines));
    WritePngChunk(ms, "IEND", []);
    return ms.ToArray();
}

static void WritePngChunk(Stream stream, string type, byte[] data)
{
    Span<byte> len = stackalloc byte[4];
    BinaryPrimitives.WriteInt32BigEndian(len, data.Length);
    stream.Write(len);

    byte[] typeBytes = System.Text.Encoding.ASCII.GetBytes(type);
    stream.Write(typeBytes);
    stream.Write(data);

    uint crc = Crc32(typeBytes, data);
    Span<byte> crcBytes = stackalloc byte[4];
    BinaryPrimitives.WriteUInt32BigEndian(crcBytes, crc);
    stream.Write(crcBytes);
}

static uint Crc32(byte[] type, byte[] data)
{
    uint crc = 0xFFFFFFFFu;
    foreach (byte b in type)
        crc = UpdateCrc(crc, b);
    foreach (byte b in data)
        crc = UpdateCrc(crc, b);
    return crc ^ 0xFFFFFFFFu;
}

static uint UpdateCrc(uint crc, byte value)
{
    crc ^= value;
    for (int i = 0; i < 8; i++)
        crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : crc >> 1;
    return crc;
}

static void Require(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
}

static void AssertBytes(byte[] expected, byte[] actual, string label)
{
    Require(expected.Length == actual.Length, $"{label} length mismatch: expected {expected.Length}, actual {actual.Length}.");
    for (int i = 0; i < expected.Length; i++)
    {
        if (expected[i] != actual[i])
            throw new InvalidOperationException($"{label} mismatch at byte {i}: expected {expected[i]}, actual {actual[i]}.");
    }
}
