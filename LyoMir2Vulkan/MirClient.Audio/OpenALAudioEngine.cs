using Silk.NET.OpenAL;

namespace MirClient.Audio;

public sealed class OpenALAudioEngine : IMirAudioEngine
{
    private AL? _al;
    private AudioContext? _audioContext;
    private bool _initialized;
    private bool _disposed;

    private readonly Dictionary<string, CachedBuffer> _bufferCache = new(StringComparer.OrdinalIgnoreCase);

    public bool IsAvailable => _initialized;
    public string? LastError { get; private set; }

    public bool TryInitialize()
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(OpenALAudioEngine));

        if (_initialized)
            return true;

        try
        {
            _al = AL.GetApi(false);
            _audioContext = new AudioContext();

            _al.SetListenerProperty(ListenerVector3.Position, 0f, 0f, 0f);
            _al.SetListenerProperty(ListenerVector3.Velocity, 0f, 0f, 0f);
            unsafe
            {
                float* orientation = stackalloc float[6] { 0f, 0f, -1f, 0f, 1f, 0f };
                _al.SetListenerProperty(ListenerFloatArray.Orientation, orientation);
            }

            LastError = null;
            _initialized = true;
            return true;
        }
        catch (DllNotFoundException ex)
        {
            LastError = ex.Message;
            return false;
        }
        catch (BadImageFormatException ex)
        {
            LastError = ex.Message;
            return false;
        }
        catch (EntryPointNotFoundException ex)
        {
            LastError = ex.Message;
            return false;
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            return false;
        }
    }

    public uint GetOrCreateBuffer(string filePath)
    {
        if (!_initialized || _al == null)
            throw new InvalidOperationException("OpenAL engine is not initialized.");

        string fullPath = Path.GetFullPath(filePath);
        if (_bufferCache.TryGetValue(fullPath, out CachedBuffer? cached))
        {
            cached.RefCount++;
            return cached.Buffer;
        }

        if (!AudioFile.TryLoad(fullPath, out AudioPcmData audio, out string? error))
            throw new InvalidOperationException(error ?? "Failed to load audio file.");

        uint buffer = _al.GenBuffer();
        _al.BufferData(buffer, audio.Format, audio.Data, audio.SampleRate);

        _bufferCache.Add(fullPath, new CachedBuffer(buffer));
        return buffer;
    }

    public uint CreateSource(uint buffer, bool loop)
    {
        if (!_initialized || _al == null)
            throw new InvalidOperationException("OpenAL engine is not initialized.");

        uint source = _al.GenSource();
        _al.SetSourceProperty(source, SourceInteger.Buffer, buffer);
        _al.SetSourceProperty(source, SourceBoolean.Looping, loop);
        _al.SetSourceProperty(source, SourceFloat.Gain, 1f);
        _al.SetSourceProperty(source, SourceBoolean.SourceRelative, true);
        _al.SetSourceProperty(source, SourceVector3.Position, 0f, 0f, 0f);
        _al.SetSourceProperty(source, SourceVector3.Velocity, 0f, 0f, 0f);
        _al.SetSourceProperty(source, SourceFloat.RolloffFactor, 0f);
        return source;
    }

    public void Play(uint source, bool restart)
    {
        if (!_initialized || _al == null)
            return;

        if (restart)
        {
            _al.SourceStop(source);
            _al.SourceRewind(source);
        }

        _al.SourcePlay(source);
    }

    public void Stop(uint source)
    {
        if (!_initialized || _al == null)
            return;

        _al.SourceStop(source);
    }

    public void DeleteSource(uint source)
    {
        if (!_initialized || _al == null)
            return;

        try
        {
            _al.SourceStop(source);
        }
        catch
        {
            // ignore
        }

        _al.DeleteSource(source);
    }

    public void ReleaseBuffer(uint buffer)
    {
        if (buffer == 0)
            return;

        string? cachedPath = null;
        CachedBuffer? cached = null;
        foreach ((string path, CachedBuffer entry) in _bufferCache)
        {
            if (entry.Buffer == buffer)
            {
                cachedPath = path;
                cached = entry;
                break;
            }
        }

        if (cached == null)
            return;

        cached.RefCount--;
        if (cached.RefCount > 0)
            return;

        if (cachedPath != null)
            _bufferCache.Remove(cachedPath);

        if (!_initialized || _al == null)
            return;

        try { _al.DeleteBuffer(buffer); } catch { /* ignore */ }
    }

    public bool IsSourcePlaying(uint source)
    {
        if (!_initialized || _al == null)
            return false;

        _al.GetSourceProperty(source, GetSourceInteger.SourceState, out int stateValue);
        return (SourceState)stateValue == SourceState.Playing;
    }

    public void SetSourceVolume(uint source, float volume)
    {
        if (!_initialized || _al == null)
            return;

        _al.SetSourceProperty(source, SourceFloat.Gain, Math.Clamp(volume, 0f, 1f));
    }

    public void SetSourcePan(uint source, float pan)
    {
        if (!_initialized || _al == null)
            return;

        float x = Math.Clamp(pan, -1f, 1f);
        _al.SetSourceProperty(source, SourceVector3.Position, x, 0f, 0f);
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;

        if (_al != null)
        {
            foreach ((_, CachedBuffer cached) in _bufferCache)
            {
                try { _al.DeleteBuffer(cached.Buffer); } catch { /* ignore */ }
            }
            _bufferCache.Clear();
        }

        try { _audioContext?.Dispose(); } catch { /* ignore */ }
        _audioContext = null;

        _initialized = false;
    }

    private sealed class CachedBuffer
    {
        public CachedBuffer(uint buffer)
        {
            Buffer = buffer;
            RefCount = 1;
        }

        public uint Buffer { get; }

        public int RefCount { get; set; }
    }
}
