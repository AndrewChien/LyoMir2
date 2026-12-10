using System.Buffers.Binary;
using System.Text.RegularExpressions;
using MirClient.Audio;
using Silk.NET.OpenAL;

string workDir = Path.Combine(Path.GetTempPath(), "MirClient.Audio.Parity", Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(workDir);

try
{
    var checks = new List<(string Name, Action Check)>
    {
        ("WAV PCM mono 8-bit", () => CheckWav(workDir, channels: 1, bitsPerSample: 8, sampleRate: 11025, BufferFormat.Mono8)),
        ("WAV PCM mono 16-bit", () => CheckWav(workDir, channels: 1, bitsPerSample: 16, sampleRate: 22050, BufferFormat.Mono16)),
        ("WAV PCM stereo 8-bit", () => CheckWav(workDir, channels: 2, bitsPerSample: 8, sampleRate: 22050, BufferFormat.Stereo8)),
        ("WAV PCM stereo 16-bit", () => CheckWav(workDir, channels: 2, bitsPerSample: 16, sampleRate: 44100, BufferFormat.Stereo16)),
        ("OGG Vorbis mono 16-bit", () => CheckBundledAudioSample("noise_tone.ogg", BufferFormat.Mono16, 44100, 1_764_000)),
        ("MP3 stereo 16-bit", () => CheckBundledAudioSample("sample-3s.mp3", BufferFormat.Stereo16, 44100, 571_392))
    };

    foreach ((string name, Action check) in checks)
    {
        check();
        Console.WriteLine($"PASS {name}");
    }

    CheckLocalWavResources();
    CheckLocalAudioResourceSet();
    Console.WriteLine($"Audio parity smoke checks passed: {checks.Count}");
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

static void CheckWav(string dir, ushort channels, ushort bitsPerSample, int sampleRate, BufferFormat expectedFormat)
{
    string path = Path.Combine(dir, $"pcm-{channels}ch-{bitsPerSample}bit.wav");
    byte[] data = MakeSampleData(channels, bitsPerSample);
    WritePcmWav(path, channels, bitsPerSample, sampleRate, data);

    Require(WavFile.TryLoad(path, out AudioPcmData wav, out string? error), $"WAV decode failed: {error}");
    Require(wav.Format == expectedFormat, $"WAV format mismatch: expected {expectedFormat}, actual {wav.Format}.");
    Require(wav.SampleRate == sampleRate, $"WAV sample rate mismatch: expected {sampleRate}, actual {wav.SampleRate}.");
    AssertBytes(data, wav.Data, "WAV PCM bytes");
}

static void CheckLocalWavResources()
{
    string? wavRoot = ResolveLocalWavRoot();
    if (wavRoot == null)
    {
        Console.WriteLine("SKIP local WAV resource scan not found.");
        return;
    }

    string[] files = Directory.GetFiles(wavRoot, "*.wav", SearchOption.AllDirectories);
    Require(files.Length > 0, $"Local WAV resource scan found no .wav files: {wavRoot}");

    var formats = new Dictionary<(ushort AudioFormat, ushort Channels, ushort BitsPerSample, int SampleRate), int>();
    foreach (string file in files)
    {
        WavHeader header = ReadWavHeader(file);
        var key = (header.AudioFormat, header.Channels, header.BitsPerSample, header.SampleRate);
        formats.TryGetValue(key, out int count);
        formats[key] = count + 1;

        Require(header.AudioFormat == 1, $"Non-PCM WAV resource found: {file}, format={header.AudioFormat}");
        Require(header.Channels is 1 or 2, $"Unsupported WAV channel count found: {file}, channels={header.Channels}");
        Require(header.BitsPerSample is 8 or 16, $"Unsupported WAV bit depth found: {file}, bits={header.BitsPerSample}");
        Require(WavFile.TryLoad(file, out AudioPcmData wav, out string? error), $"Local WAV decode failed: {file}: {error}");
        Require(wav.Data.Length == header.DataLength, $"Local WAV data length mismatch: {file}");
    }

    string summary = string.Join(
        "; ",
        formats
            .OrderBy(static x => x.Key.AudioFormat)
            .ThenBy(static x => x.Key.Channels)
            .ThenBy(static x => x.Key.BitsPerSample)
            .ThenBy(static x => x.Key.SampleRate)
            .Select(static x => $"fmt={x.Key.AudioFormat},ch={x.Key.Channels},bits={x.Key.BitsPerSample},hz={x.Key.SampleRate}:{x.Value}"));

    Console.WriteLine($"PASS local WAV resource scan {files.Length} file(s): {summary}");
}

static void CheckLocalAudioResourceSet()
{
    string? clientRoot = ResolveLocalClientRoot();
    if (clientRoot == null)
    {
        Console.WriteLine("SKIP local audio resource set scan not found.");
        return;
    }

    var audioFileExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        ".wav",
        ".mp1",
        ".mp2",
        ".mp3",
        ".ogg",
        ".wma",
        ".mid",
        ".midi",
        ".aac",
        ".flac"
    };

    FileInfo[] audioFiles = Directory
        .EnumerateFiles(clientRoot, "*", SearchOption.AllDirectories)
        .Select(static path => new FileInfo(path))
        .Where(file => audioFileExtensions.Contains(file.Extension))
        .ToArray();

    var fileExtensionCounts = audioFiles
        .GroupBy(static file => file.Extension.ToLowerInvariant())
        .OrderBy(static group => group.Key)
        .ToDictionary(static group => group.Key, static group => group.Count());

    Require(fileExtensionCounts.Count == 1 && fileExtensionCounts.TryGetValue(".wav", out int wavCount) && wavCount > 0,
        "Local client contains non-WAV audio resources: " + FormatCounts(fileExtensionCounts));

    var referenceExtensionCounts = ScanAudioReferences(clientRoot);
    Require(referenceExtensionCounts.Count == 1 && referenceExtensionCounts.TryGetValue(".wav", out int wavRefs) && wavRefs > 0,
        "Local client text/list files reference non-WAV audio resources: " + FormatCounts(referenceExtensionCounts));

    Console.WriteLine($"PASS local audio resource set scan files={FormatCounts(fileExtensionCounts)} refs={FormatCounts(referenceExtensionCounts)}");
}

static void CheckBundledAudioSample(string fileName, BufferFormat expectedFormat, int expectedSampleRate, int expectedLength)
{
    string samplePath = Path.Combine(AppContext.BaseDirectory, "Samples", fileName);
    Require(File.Exists(samplePath), $"Bundled audio sample not found: {samplePath}");

    Require(AudioFile.TryLoad(samplePath, out AudioPcmData pcm, out string? error), $"Bundled audio decode failed: {samplePath}: {error}");
    Require(pcm.Format == expectedFormat, $"Bundled audio format mismatch: {samplePath}, expected {expectedFormat}, actual {pcm.Format}.");
    Require(pcm.SampleRate == expectedSampleRate, $"Bundled audio sample rate mismatch: {samplePath}, expected {expectedSampleRate}, actual {pcm.SampleRate}.");
    Require(pcm.Data.Length == expectedLength, $"Bundled audio data length mismatch: {samplePath}, expected {expectedLength}, actual {pcm.Data.Length}.");
    Console.WriteLine($"PASS bundled audio sample {fileName}: format={pcm.Format}, hz={pcm.SampleRate}, bytes={pcm.Data.Length}");
}

static Dictionary<string, int> ScanAudioReferences(string clientRoot)
{
    string[] textExtensions = [".lst", ".ini", ".txt"];
    var textFileExtensions = new HashSet<string>(textExtensions, StringComparer.OrdinalIgnoreCase);
    Regex audioRef = new(@"[^\s:""']+\.(wav|mp1|mp2|mp3|ogg|wma|mid|midi|aac|flac)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

    foreach (string file in Directory.EnumerateFiles(clientRoot, "*", SearchOption.AllDirectories))
    {
        if (!textFileExtensions.Contains(Path.GetExtension(file)))
            continue;

        string text = File.ReadAllText(file);
        foreach (Match match in audioRef.Matches(text))
        {
            string extension = Path.GetExtension(match.Value).ToLowerInvariant();
            counts.TryGetValue(extension, out int count);
            counts[extension] = count + 1;
        }
    }

    return counts;
}

static string FormatCounts(IReadOnlyDictionary<string, int> counts)
{
    if (counts.Count == 0)
        return "(none)";

    return string.Join(", ", counts.OrderBy(static item => item.Key).Select(static item => $"{item.Key}:{item.Value}"));
}

static string? ResolveLocalClientRoot()
{
    string? wavRoot = ResolveLocalWavRoot();
    if (wavRoot == null)
        return null;

    return Directory.GetParent(wavRoot)?.FullName;
}

static string? ResolveLocalWavRoot()
{
    string? envPath = Environment.GetEnvironmentVariable("MIRCLIENT_WAV_ROOT");
    if (!string.IsNullOrWhiteSpace(envPath) && Directory.Exists(envPath))
        return Path.GetFullPath(envPath);

    string cwd = Directory.GetCurrentDirectory();
    string[] candidates =
    [
        Path.Combine(cwd, "..", "Build", "Client", "wav"),
        Path.Combine(cwd, "Build", "Client", "wav"),
        Path.GetFullPath(Path.Combine(cwd, "..", "..", "Build", "Client", "wav"))
    ];

    foreach (string candidate in candidates)
    {
        if (Directory.Exists(candidate))
            return Path.GetFullPath(candidate);
    }

    return null;
}

static byte[] MakeSampleData(ushort channels, ushort bitsPerSample)
{
    int bytesPerSample = bitsPerSample / 8;
    byte[] data = new byte[channels * bytesPerSample * 4];
    for (int i = 0; i < data.Length; i++)
        data[i] = (byte)(i * 17);
    return data;
}

static void WritePcmWav(string path, ushort channels, ushort bitsPerSample, int sampleRate, byte[] data)
{
    ushort blockAlign = (ushort)(channels * (bitsPerSample / 8));
    int byteRate = sampleRate * blockAlign;

    byte[] wav = new byte[44 + data.Length];
    "RIFF"u8.CopyTo(wav);
    BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(4, 4), 36 + data.Length);
    "WAVE"u8.CopyTo(wav.AsSpan(8));
    "fmt "u8.CopyTo(wav.AsSpan(12));
    BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(16, 4), 16);
    BinaryPrimitives.WriteUInt16LittleEndian(wav.AsSpan(20, 2), 1);
    BinaryPrimitives.WriteUInt16LittleEndian(wav.AsSpan(22, 2), channels);
    BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(24, 4), sampleRate);
    BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(28, 4), byteRate);
    BinaryPrimitives.WriteUInt16LittleEndian(wav.AsSpan(32, 2), blockAlign);
    BinaryPrimitives.WriteUInt16LittleEndian(wav.AsSpan(34, 2), bitsPerSample);
    "data"u8.CopyTo(wav.AsSpan(36));
    BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(40, 4), data.Length);
    data.CopyTo(wav.AsSpan(44));
    File.WriteAllBytes(path, wav);
}

static WavHeader ReadWavHeader(string path)
{
    using FileStream fs = File.OpenRead(path);
    using var br = new BinaryReader(fs);

    Require(ReadFourCc(br) == "RIFF", $"Not a RIFF file: {path}");
    _ = br.ReadInt32();
    Require(ReadFourCc(br) == "WAVE", $"Not a WAVE file: {path}");

    ushort audioFormat = 0;
    ushort channels = 0;
    int sampleRate = 0;
    ushort bitsPerSample = 0;
    int dataLength = 0;

    while (fs.Position + 8 <= fs.Length)
    {
        string chunkId = ReadFourCc(br);
        int chunkSize = br.ReadInt32();
        Require(chunkSize >= 0 && fs.Position + chunkSize <= fs.Length, $"Invalid WAV chunk size: {path}");

        long chunkStart = fs.Position;
        if (chunkId == "fmt ")
        {
            Require(chunkSize >= 16, $"Invalid WAV fmt chunk: {path}");
            audioFormat = br.ReadUInt16();
            channels = br.ReadUInt16();
            sampleRate = br.ReadInt32();
            _ = br.ReadInt32();
            _ = br.ReadUInt16();
            bitsPerSample = br.ReadUInt16();
        }
        else if (chunkId == "data")
        {
            dataLength = chunkSize;
        }

        fs.Position = chunkStart + chunkSize;
        if ((chunkSize & 1) == 1 && fs.Position < fs.Length)
            fs.Position++;

        if (audioFormat != 0 && dataLength > 0)
            break;
    }

    Require(audioFormat != 0 && channels != 0 && sampleRate > 0 && bitsPerSample != 0, $"Missing WAV format chunk: {path}");
    Require(dataLength > 0, $"Missing WAV data chunk: {path}");
    return new WavHeader(audioFormat, channels, sampleRate, bitsPerSample, dataLength);
}

static string ReadFourCc(BinaryReader br)
{
    Span<byte> buf = stackalloc byte[4];
    int read = br.Read(buf);
    return read == 4 ? System.Text.Encoding.ASCII.GetString(buf) : string.Empty;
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

internal readonly record struct WavHeader(
    ushort AudioFormat,
    ushort Channels,
    int SampleRate,
    ushort BitsPerSample,
    int DataLength);
