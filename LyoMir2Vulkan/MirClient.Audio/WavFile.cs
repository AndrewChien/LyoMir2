using Silk.NET.OpenAL;
using System.Text;

namespace MirClient.Audio;

internal static class WavFile
{
    public static bool TryLoad(string filePath, out AudioPcmData wav, out string? error)
    {
        wav = default;
        error = null;

        try
        {
            using FileStream fs = File.OpenRead(filePath);
            using var br = new BinaryReader(fs, Encoding.UTF8, leaveOpen: true);

            if (ReadFourCc(br) != "RIFF")
            {
                error = "Not a RIFF file.";
                return false;
            }

            _ = br.ReadInt32(); // file size

            if (ReadFourCc(br) != "WAVE")
            {
                error = "Not a WAVE file.";
                return false;
            }

            ushort audioFormat = 0;
            ushort channels = 0;
            int sampleRate = 0;
            ushort bitsPerSample = 0;
            byte[]? data = null;

            while (fs.Position + 8 <= fs.Length)
            {
                string chunkId = ReadFourCc(br);
                int chunkSize = br.ReadInt32();

                if (chunkSize < 0 || fs.Position + chunkSize > fs.Length)
                {
                    error = "Invalid WAV chunk size.";
                    return false;
                }

                long chunkStart = fs.Position;

                if (chunkId == "fmt ")
                {
                    if (chunkSize < 16)
                    {
                        error = "Invalid fmt chunk.";
                        return false;
                    }

                    audioFormat = br.ReadUInt16();
                    channels = br.ReadUInt16();
                    sampleRate = br.ReadInt32();
                    _ = br.ReadInt32(); // byte rate
                    _ = br.ReadUInt16(); // block align
                    bitsPerSample = br.ReadUInt16();

                    int remaining = chunkSize - 16;
                    if (remaining > 0)
                        _ = br.ReadBytes(remaining);
                }
                else if (chunkId == "data")
                {
                    data = br.ReadBytes(chunkSize);
                }
                else
                {
                    _ = br.ReadBytes(chunkSize);
                }

                fs.Position = chunkStart + chunkSize;

                if ((chunkSize & 1) == 1 && fs.Position < fs.Length)
                    fs.Position++;

                if (audioFormat != 0 && data != null)
                    break;
            }

            if (audioFormat == 0 || channels == 0 || sampleRate <= 0 || bitsPerSample == 0)
            {
                error = "Missing WAV format chunk.";
                return false;
            }

            if (data == null || data.Length == 0)
            {
                error = "Missing WAV data chunk.";
                return false;
            }

            if (audioFormat != 1)
            {
                error = $"Unsupported WAV format: {audioFormat}. Only PCM (1) is supported.";
                return false;
            }

            BufferFormat format;
            if (channels == 1 && bitsPerSample == 8)
                format = BufferFormat.Mono8;
            else if (channels == 1 && bitsPerSample == 16)
                format = BufferFormat.Mono16;
            else if (channels == 2 && bitsPerSample == 8)
                format = BufferFormat.Stereo8;
            else if (channels == 2 && bitsPerSample == 16)
                format = BufferFormat.Stereo16;
            else
            {
                error = $"Unsupported WAV format: channels={channels}, bits={bitsPerSample}.";
                return false;
            }

            wav = new AudioPcmData(format, sampleRate, data);
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    private static string ReadFourCc(BinaryReader br)
    {
        Span<byte> buf = stackalloc byte[4];
        int read = br.Read(buf);
        if (read != 4)
            return string.Empty;
        return Encoding.ASCII.GetString(buf);
    }
}
