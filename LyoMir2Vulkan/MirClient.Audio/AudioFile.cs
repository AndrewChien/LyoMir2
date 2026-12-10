namespace MirClient.Audio;

internal static class AudioFile
{
    public static bool TryLoad(string filePath, out AudioPcmData pcm, out string? error)
    {
        if (WavFile.TryLoad(filePath, out pcm, out string? wavError))
        {
            error = null;
            return true;
        }

        string extension = Path.GetExtension(filePath);
        bool isOgg = extension.Equals(".ogg", StringComparison.OrdinalIgnoreCase) ||
                     extension.Equals(".oga", StringComparison.OrdinalIgnoreCase) ||
                     HasOggSignature(filePath);
        if (isOgg)
        {
            if (OggAudioFile.TryLoad(filePath, out pcm, out string? oggError))
            {
                error = null;
                return true;
            }

            error = oggError ?? wavError ?? "Failed to load OGG audio.";
            return false;
        }

        if (extension.Equals(".mp3", StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".mp2", StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".mp1", StringComparison.OrdinalIgnoreCase))
        {
            if (MpegAudioFile.TryLoad(filePath, out pcm, out string? mpegError))
            {
                error = null;
                return true;
            }

            error = mpegError ?? wavError ?? "Failed to load MPEG audio.";
            return false;
        }

        error = wavError ?? "Unsupported audio file.";
        return false;
    }

    private static bool HasOggSignature(string filePath)
    {
        try
        {
            using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            if (stream.Length < 4)
                return false;

            Span<byte> header = stackalloc byte[4];
            if (stream.Read(header) != 4)
                return false;

            return header[0] == (byte)'O' &&
                   header[1] == (byte)'g' &&
                   header[2] == (byte)'g' &&
                   header[3] == (byte)'S';
        }
        catch
        {
            return false;
        }
    }
}
