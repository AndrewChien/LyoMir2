using NAudio.Vorbis;
using Silk.NET.OpenAL;

namespace MirClient.Audio;

internal static class OggAudioFile
{
    public static bool TryLoad(string filePath, out AudioPcmData pcm, out string? error)
    {
        pcm = default;
        error = null;

        try
        {
            using var ogg = new VorbisWaveReader(filePath);

            int channels = ogg.WaveFormat.Channels;
            int sampleRate = ogg.WaveFormat.SampleRate;
            if (channels is not (1 or 2) || sampleRate <= 0)
            {
                error = $"Unsupported OGG format: channels={channels}, sampleRate={sampleRate}.";
                return false;
            }

            var output = new List<byte>();
            float[] sampleBuffer = new float[4096 * channels];
            while (true)
            {
                int samplesRead = ogg.Read(sampleBuffer, 0, sampleBuffer.Length);
                if (samplesRead <= 0)
                    break;

                AppendPcm16(output, sampleBuffer, samplesRead);
            }

            if (output.Count == 0)
            {
                error = "No OGG samples decoded.";
                return false;
            }

            pcm = new AudioPcmData(
                channels == 1 ? BufferFormat.Mono16 : BufferFormat.Stereo16,
                sampleRate,
                output.ToArray());
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    private static void AppendPcm16(List<byte> output, float[] samples, int count)
    {
        for (int i = 0; i < count; i++)
        {
            float clamped = Math.Clamp(samples[i], -1f, 1f);
            short value = (short)MathF.Round(clamped * short.MaxValue);
            output.Add((byte)value);
            output.Add((byte)(value >> 8));
        }
    }
}
