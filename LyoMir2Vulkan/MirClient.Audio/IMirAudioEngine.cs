namespace MirClient.Audio;

public interface IMirAudioEngine : IDisposable
{
    bool IsAvailable { get; }

    string? LastError { get; }

    bool TryInitialize();

    uint GetOrCreateBuffer(string filePath);

    uint CreateSource(uint buffer, bool loop);

    void Play(uint source, bool restart);

    void Stop(uint source);

    void DeleteSource(uint source);

    void ReleaseBuffer(uint buffer);

    bool IsSourcePlaying(uint source);

    void SetSourceVolume(uint source, float volume);

    void SetSourcePan(uint source, float pan);
}
