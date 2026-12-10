namespace MirClient.Audio;

public sealed class MirSoundManager : IDisposable
{
    private const int LegacySampleMaxChannels = 4;

    private readonly IMirAudioEngine _engine;
    private readonly Func<long> _tickMs;
    private MirSoundList? _soundList;
    private MirBgMusicList? _bgMusicList;
    private string? _resourceRoot;
    private bool _disabledDueToInitFailure;
    private string? _disabledReason;
    private IntPtr _windowHandle;

    private readonly object _sync = new();
    private readonly List<ActiveSfx> _activeSfx = new();
    private readonly List<PendingSfx> _pendingSfx = new();
    private PendingBgm? _pendingBgm;
    private readonly HashSet<string> _failedLoadDownloadRequests = new(StringComparer.OrdinalIgnoreCase);
    private long _activeSfxCacheTickMs;

    private uint _bgmSource;
    private uint _bgmBuffer;
    private string? _bgmFilePath;
    private float _musicVolume = 0.6f;
    private float _sfxVolume = 0.8f;

    private float _bgmCurrentVolume;
    private long _bgmFadeStartMs;
    private long _bgmFadeEndMs;
    private float _bgmFadeFromVolume;
    private float _bgmFadeToVolume;
    private bool _bgmFadeStopWhenDone;

    public bool Enabled { get; set; } = true;
    public Action<string>? Log { get; set; }
    public Action<string, bool>? DownloadFileRequested { get; set; }
    public Action<string, bool>? DownloadSoundFileRequested { get; set; }
    public int BgmFadeMs { get; set; }
    public int LegacyBgMusicCount => _bgMusicList?.Entries.Count ?? 0;
    public int LegacySoundListCount => _soundList?.Count ?? 0;

    public MirSoundManager()
        : this(new OpenALAudioEngine(), () => Environment.TickCount64)
    {
    }

    public MirSoundManager(IMirAudioEngine engine)
        : this(engine, () => Environment.TickCount64)
    {
    }

    public MirSoundManager(IMirAudioEngine engine, Func<long> tickMs)
    {
        _engine = engine ?? throw new ArgumentNullException(nameof(engine));
        _tickMs = tickMs ?? throw new ArgumentNullException(nameof(tickMs));
    }

    public void Initialize(IntPtr windowHandle)
    {
        if (windowHandle == IntPtr.Zero)
            return;

        _windowHandle = windowHandle;

        if (!Enabled || _disabledDueToInitFailure)
            return;

        lock (_sync)
            TryEnsureEngineInitialized();
    }

    public void Tick(long nowMs)
    {
        lock (_sync)
        {
            ProcessPendingSfxNoLock(nowMs);
            ProcessActiveSfxRefreshNoLock(nowMs);
            CleanupActiveSfxNoLock(nowMs);
            ProcessPendingBgmNoLock(nowMs);
            TickBgmFadeNoLock(nowMs);
        }
    }

    public void SetResourceRoot(string resourceRoot)
    {
        if (string.IsNullOrWhiteSpace(resourceRoot))
            throw new ArgumentException("Resource root is required.", nameof(resourceRoot));

        string fullRoot = Path.GetFullPath(resourceRoot);

        bool rootChanged = _resourceRoot != null &&
                           !string.Equals(_resourceRoot, fullRoot, StringComparison.OrdinalIgnoreCase);

        _resourceRoot = fullRoot;

        ReloadSoundListFromResourceRoot();
        ReloadBgMusicListFromResourceRoot();

        if (rootChanged)
        {
            lock (_sync)
            {
                DeleteAllSourcesNoLock();
                _failedLoadDownloadRequests.Clear();
            }
        }
    }

    public bool ReloadLegacyListFile(string fileName)
    {
        if (_resourceRoot == null || string.IsNullOrWhiteSpace(fileName))
            return false;

        string legacyName = NormalizeRequestFileName(fileName);
        string baseName = Path.GetFileName(legacyName);
        string fullPath = ResolveLegacyListFilePath(_resourceRoot, legacyName);

        if (IsLegacyBgMusicListFile(baseName))
            return ReloadBgMusicList(fullPath, legacyName, append: true);

        if (IsLegacySoundListFile(baseName))
            return ReloadSoundList(fullPath, legacyName, merge: true);

        return false;
    }

    public bool TryGetLegacyBgMusicFile(string mapName, out string fileName)
    {
        if (_bgMusicList != null)
            return _bgMusicList.TryGetFileName(mapName, out fileName);

        fileName = string.Empty;
        return false;
    }

    public void SetMusicVolume(float volume)
    {
        _musicVolume = Math.Clamp(volume, 0f, 1f);

        lock (_sync)
        {
            if (_bgmSource == 0 || !_engine.IsAvailable)
                return;

            long nowMs = _tickMs();

            if (IsBgmFadeActiveNoLock() && !_bgmFadeStopWhenDone)
            {
                float current = EstimateBgmFadeVolumeNoLock(nowMs);
                _bgmCurrentVolume = current;
                BeginBgmFadeNoLock(nowMs, current, _musicVolume, Math.Max(0, BgmFadeMs), stopWhenDone: false);
            }
            else
            {
                _bgmCurrentVolume = _musicVolume;
                _engine.SetSourceVolume(_bgmSource, _musicVolume);
            }
        }
    }

    public void SetSfxVolume(float volume) => _sfxVolume = Math.Clamp(volume, 0f, 1f);

    public void PlayBgmById(int musicId)
    {
        if (!Enabled)
            return;

        if (_resourceRoot == null)
            return;

        if (musicId < 0)
            return;

        lock (_sync)
        {
            if (_soundList == null || !_soundList.TryGetRelativePath(musicId, out string relFromList))
                return;

            string filePath = Path.GetFullPath(Path.Combine(_resourceRoot, relFromList));
            if (!File.Exists(filePath))
            {
                RequestDownloadSoundFileNoLock(relFromList, once: false);
                Log?.Invoke($"[snd] bgm not found: id={musicId}");
                return;
            }

            QueuePendingBgmNoLock(filePath);
        }
    }

    public void PlaySfxById(int soundId, float volume = 1.0f, float pan = 0.0f, bool loop = false)
    {
        if (!Enabled)
            return;

        if (_resourceRoot == null)
            return;

        if (soundId < 0)
            return;

        lock (_sync)
        {
            if (_soundList != null && _soundList.TryGetRelativePath(soundId, out string relFromList))
            {
                string mappedPath = Path.GetFullPath(Path.Combine(_resourceRoot, relFromList));
                if (!File.Exists(mappedPath))
                {
                    RequestDownloadSoundFileNoLock(relFromList, once: false);
                    Log?.Invoke($"[snd] sfx not found: id={soundId}");
                    return;
                }

                if (!TryEnsureEngineInitialized())
                    return;

                PlaySfxByFilePathNoLock(mappedPath, volume, pan, loop);
                return;
            }

            string? filePath = ResolveSoundFilePath(_resourceRoot, soundId);
            if (filePath == null)
            {
                string? requestName = ResolveMappedSoundFileRequestName(soundId);
                if (requestName != null)
                    RequestDownloadSoundFileNoLock(requestName, once: false);

                Log?.Invoke($"[snd] sfx not found: id={soundId}");
                return;
            }

            if (!TryEnsureEngineInitialized())
                return;

            PlaySfxByFilePathNoLock(filePath, volume, pan, loop);
        }
    }

    public void PlaySfxByIdEx(
        int soundId,
        int x,
        int y,
        int targetX,
        int targetY,
        int listenerX,
        int listenerY,
        bool loop = false)
    {
        if (soundId < 0)
            return;

        LegacyPlaySoundExSpatial spatial = SoundUtil.ResolvePlaySoundExSpatial(x, y, targetX, targetY, listenerX, listenerY);
        PlaySfxById(soundId, spatial.FinalVolume, spatial.FinalPan, loop);
    }

    public void PlaySoundFile(string fileName, bool loop)
    {
        if (!Enabled)
            return;

        if (_resourceRoot == null)
            return;

        if (string.IsNullOrWhiteSpace(fileName))
        {
            if (loop)
                StopBgm();
            return;
        }

        string? filePath = ResolveArbitrarySoundFilePath(_resourceRoot, fileName);
        if (filePath == null)
        {
            RequestDownloadSoundFileNoLock(fileName, once: false);
            Log?.Invoke($"[snd] file not found: '{fileName}'");
            return;
        }

        lock (_sync)
        {
            if (loop)
                QueuePendingBgmNoLock(filePath);
            else
            {
                if (!TryEnsureEngineInitialized())
                    return;

                PlaySfxByFilePathNoLock(filePath, volume: 1.0f, pan: 0.0f, loop: false);
            }
        }
    }

    public void PlaySfxFile(string fileName, float volume = 1.0f, float pan = 0.0f, bool loop = false)
    {
        if (!Enabled)
            return;

        if (_resourceRoot == null)
            return;

        if (string.IsNullOrWhiteSpace(fileName))
            return;

        string? filePath = ResolveArbitrarySoundFilePath(_resourceRoot, fileName);
        if (filePath == null)
        {
            RequestDownloadSoundFileNoLock(fileName, once: false);
            Log?.Invoke($"[snd] file not found: '{fileName}'");
            return;
        }

        lock (_sync)
        {
            if (!TryEnsureEngineInitialized())
                return;

            PlaySfxByFilePathNoLock(filePath, volume: Math.Clamp(volume, 0f, 1f), pan: Math.Clamp(pan, -1f, 1f), loop);
        }
    }

    public void SilenceSound()
    {
        lock (_sync)
        {
            SilenceSoundNoLock();
        }
    }

    public void StopBgm()
    {
        lock (_sync)
            StopBgmInternalNoLock(immediate: false);
    }

    public void ReleaseSfxCache()
    {
        lock (_sync)
            ReleaseSfxCacheNoLock();
    }

    public void Dispose()
    {
        lock (_sync)
        {
            DeleteAllSourcesNoLock();
            _engine.Dispose();
        }
    }

    private void SilenceSoundNoLock()
    {
        ClearBgmFadeNoLock();

        if (!_engine.IsAvailable)
            return;

        if (_bgmSource != 0)
        {
            try { _engine.Stop(_bgmSource); } catch { /* ignore */ }
        }

        foreach (ActiveSfx sfx in _activeSfx)
        {
            foreach (ActiveSfxChannel channel in sfx.Channels)
            {
                try { _engine.Stop(channel.Source); } catch { /* ignore */ }
            }
        }
    }

    private void DeleteAllSourcesNoLock()
    {
        StopBgmInternalNoLock(immediate: true);
        _pendingBgm = null;
        ReleaseSfxCacheNoLock();
    }

    private void ReleaseSfxCacheNoLock(bool clearPending = true)
    {
        if (clearPending)
            _pendingSfx.Clear();

        if (_activeSfx.Count > 0)
        {
            foreach (ActiveSfx sfx in _activeSfx)
            {
                foreach (ActiveSfxChannel channel in sfx.Channels)
                {
                    try { _engine.DeleteSource(channel.Source); } catch { /* ignore */ }
                }

                try { _engine.ReleaseBuffer(sfx.Buffer); } catch { /* ignore */ }
            }

            _activeSfx.Clear();
        }

        _activeSfxCacheTickMs = 0;
    }

    private void DisableAudio(string reason)
    {
        if (_disabledDueToInitFailure)
            return;

        _disabledDueToInitFailure = true;
        _disabledReason = reason;
        Enabled = false;

        if (!string.IsNullOrWhiteSpace(reason))
            Log?.Invoke($"[snd] disabled: {reason}");
        else
            Log?.Invoke("[snd] disabled");
    }

    private bool TryEnsureEngineInitialized()
    {
        if (!Enabled)
            return false;

        if (_disabledDueToInitFailure)
            return false;

        if (_windowHandle == IntPtr.Zero)
            return false;

        if (_engine.IsAvailable)
            return true;

        if (HasLoadedAudioDeviceCacheNoLock())
            ReleaseLoadedAudioDeviceCacheBeforeReinitializeNoLock();

        bool initialized;
        try
        {
            initialized = _engine.TryInitialize();
        }
        catch (Exception ex)
        {
            DisableAudio(ex.Message);
            return false;
        }

        if (initialized)
            return true;

        DisableAudio(_engine.LastError ?? "OpenAL init failed");
        return false;
    }

    private bool HasLoadedAudioDeviceCacheNoLock() =>
        _bgmSource != 0 ||
        _bgmBuffer != 0 ||
        _activeSfx.Count > 0;

    private void ReleaseLoadedAudioDeviceCacheBeforeReinitializeNoLock()
    {
        string? restartBgmFilePath = _bgmFilePath;

        StopBgmInternalNoLock(immediate: true);
        if (!_pendingBgm.HasValue &&
            !string.IsNullOrWhiteSpace(restartBgmFilePath) &&
            File.Exists(restartBgmFilePath))
        {
            _pendingBgm = new PendingBgm(restartBgmFilePath);
        }

        ReleaseSfxCacheNoLock(clearPending: false);
        Log?.Invoke("[snd] released stale audio caches before device reinitialize");
    }

    private void CleanupActiveSfxNoLock(long nowMs)
    {
        if (_activeSfx.Count == 0)
            return;

        if (nowMs - _activeSfxCacheTickMs <= 100)
            return;

        _activeSfxCacheTickMs = nowMs;

        int remaining = 16;
        while (remaining > 0 && _activeSfx.Count > 0)
        {
            ActiveSfx sfx = _activeSfx[0];

            bool playing;
            try
            {
                playing = sfx.CurrentSource != 0 && _engine.IsSourcePlaying(sfx.CurrentSource);
            }
            catch
            {
                playing = false;
            }

            if (playing)
            {
                sfx.LastActiveMs = nowMs;
                _activeSfx.RemoveAt(0);
                _activeSfx.Add(sfx);
                remaining--;
                continue;
            }

            if (nowMs - sfx.LastActiveMs <= 8_000)
            {
                _activeSfx.RemoveAt(0);
                _activeSfx.Add(sfx);
                remaining--;
                continue;
            }

            _activeSfx.RemoveAt(0);
            foreach (ActiveSfxChannel channel in sfx.Channels)
            {
                try { _engine.DeleteSource(channel.Source); } catch { /* ignore */ }
            }
            try { _engine.ReleaseBuffer(sfx.Buffer); } catch { /* ignore */ }
            remaining--;
        }
    }

    private void QueuePendingBgmNoLock(string filePath)
    {
        if (!Enabled)
            return;

        if (_resourceRoot == null)
            return;

        string fullPath = Path.GetFullPath(filePath);
        if (!File.Exists(fullPath))
        {
            Log?.Invoke($"[snd] bgm file not found: '{filePath}'");
            return;
        }

        _pendingBgm = new PendingBgm(fullPath);
    }

    private void ProcessPendingSfxNoLock(long nowMs)
    {
        if (_pendingSfx.Count == 0)
            return;

        if (!Enabled || !_engine.IsAvailable)
            return;

        int processed = 0;
        for (int i = _pendingSfx.Count - 1; i >= 0; i--)
        {
            PendingSfx pending = _pendingSfx[i];
            _pendingSfx.RemoveAt(i);

            if (TryCreateSourceNoLock(pending.FilePath, pending.Loop, out uint buffer, out uint source))
            {
                var sfx = new ActiveSfx(buffer, source, pending.FilePath, pending.Loop, nowMs);
                PlaySfxChannelNoLock(sfx, sfx.Channels[0], pending.Volume, pending.Pan, nowMs);
                _activeSfx.Add(sfx);
            }

            processed++;
            if (processed > 10)
                break;
        }
    }

    private void ProcessActiveSfxRefreshNoLock(long nowMs)
    {
        if (_activeSfx.Count == 0)
            return;

        if (!Enabled || !_engine.IsAvailable)
            return;

        for (int i = 0; i < _activeSfx.Count; i++)
        {
            ActiveSfx sfx = _activeSfx[i];
            if (!sfx.PendingRestart)
                continue;

            sfx.PendingRestart = false;
            ActiveSfxChannel? channel = GetNextLegacySampleChannelNoLock(sfx);
            if (channel == null)
                continue;

            PlaySfxChannelNoLock(sfx, channel, sfx.PendingVolume, sfx.PendingPan, nowMs);
        }
    }

    private void ProcessPendingBgmNoLock(long nowMs)
    {
        if (!_pendingBgm.HasValue)
            return;

        if (!Enabled)
            return;

        if (!_engine.IsAvailable && !TryEnsureEngineInitialized())
            return;

        PendingBgm pending = _pendingBgm.Value;
        _pendingBgm = null;

        PlayBgmByFilePathNoLock(pending.FilePath, nowMs);
    }

    private void StartBgmNoLock(uint source, long nowMs)
    {
        int fadeMs = Math.Max(0, BgmFadeMs);
        float initial = fadeMs > 0 ? 0f : _musicVolume;
        _bgmCurrentVolume = initial;

        _engine.SetSourceVolume(source, initial);
        _engine.SetSourcePan(source, 0f);
        _engine.Play(source, restart: true);

        if (fadeMs > 0)
            BeginBgmFadeNoLock(nowMs, fromVolume: 0f, toVolume: _musicVolume, fadeMs, stopWhenDone: false);
        else
            ClearBgmFadeNoLock();
    }

    private void TickBgmFadeNoLock(long nowMs)
    {
        if (_bgmSource == 0)
            return;

        if (!IsBgmFadeActiveNoLock())
            return;

        float current = EstimateBgmFadeVolumeNoLock(nowMs);
        _bgmCurrentVolume = current;
        _engine.SetSourceVolume(_bgmSource, current);

        if (nowMs < _bgmFadeEndMs)
            return;

        _bgmCurrentVolume = _bgmFadeToVolume;

        bool stop = _bgmFadeStopWhenDone;
        ClearBgmFadeNoLock();

        if (stop)
            StopBgmInternalNoLock(immediate: true);
    }

    private float EstimateBgmFadeVolumeNoLock(long nowMs)
    {
        if (!IsBgmFadeActiveNoLock())
            return _bgmCurrentVolume;

        if (nowMs <= _bgmFadeStartMs)
            return _bgmFadeFromVolume;

        if (nowMs >= _bgmFadeEndMs)
            return _bgmFadeToVolume;

        float t = (nowMs - _bgmFadeStartMs) / (float)Math.Max(1, _bgmFadeEndMs - _bgmFadeStartMs);
        return _bgmFadeFromVolume + ((_bgmFadeToVolume - _bgmFadeFromVolume) * t);
    }

    private void BeginBgmFadeNoLock(long nowMs, float fromVolume, float toVolume, int fadeMs, bool stopWhenDone)
    {
        if (_bgmSource == 0)
            return;

        int ms = Math.Max(1, fadeMs);

        _bgmFadeStartMs = nowMs;
        _bgmFadeEndMs = nowMs + ms;
        _bgmFadeFromVolume = Math.Clamp(fromVolume, 0f, 1f);
        _bgmFadeToVolume = Math.Clamp(toVolume, 0f, 1f);
        _bgmFadeStopWhenDone = stopWhenDone;

        _engine.SetSourceVolume(_bgmSource, _bgmFadeFromVolume);
    }

    private bool IsBgmFadeActiveNoLock() => _bgmFadeEndMs > _bgmFadeStartMs;

    private void ClearBgmFadeNoLock()
    {
        _bgmFadeStartMs = 0;
        _bgmFadeEndMs = 0;
        _bgmFadeFromVolume = 0;
        _bgmFadeToVolume = 0;
        _bgmFadeStopWhenDone = false;
    }

    private void StopBgmInternalNoLock(bool immediate)
    {
        if (_bgmSource == 0)
            return;

        uint source = _bgmSource;
        uint buffer = _bgmBuffer;

        if (!_engine.IsAvailable)
        {
            _bgmSource = 0;
            _bgmBuffer = 0;
            _bgmFilePath = null;
            ClearBgmFadeNoLock();
            try { _engine.DeleteSource(source); } catch { /* ignore */ }
            try { _engine.ReleaseBuffer(buffer); } catch { /* ignore */ }
            return;
        }

        if (!immediate)
        {
            int fadeMs = Math.Max(0, BgmFadeMs);
            if (fadeMs > 0)
            {
                long nowMs = _tickMs();
                float current = IsBgmFadeActiveNoLock() ? EstimateBgmFadeVolumeNoLock(nowMs) : _bgmCurrentVolume;
                _bgmCurrentVolume = current;
                BeginBgmFadeNoLock(nowMs, current, toVolume: 0f, fadeMs, stopWhenDone: true);
                return;
            }
        }

        _bgmSource = 0;
        _bgmBuffer = 0;
        _bgmFilePath = null;
        ClearBgmFadeNoLock();

        try { _engine.DeleteSource(source); } catch { /* ignore */ }
        try { _engine.ReleaseBuffer(buffer); } catch { /* ignore */ }
    }

    private void PlayBgmByFilePathNoLock(string filePath, long nowMs)
    {
        if (!Enabled)
            return;

        if (_resourceRoot == null)
            return;

        string fullPath = Path.GetFullPath(filePath);
        if (!File.Exists(fullPath))
        {
            Log?.Invoke($"[snd] bgm file not found: '{filePath}'");
            return;
        }

        if (!TryEnsureEngineInitialized())
            return;

        if (_bgmSource != 0 && string.Equals(_bgmFilePath, fullPath, StringComparison.OrdinalIgnoreCase))
        {
            RestartBgmNoLock(_bgmSource);
            Log?.Invoke($"[snd] bgm restarted file='{fullPath}'");
            return;
        }

        StopBgmInternalNoLock(immediate: true);

        if (!TryCreateSourceNoLock(fullPath, loop: true, out uint buffer, out uint source))
            return;

        _bgmSource = source;
        _bgmBuffer = buffer;
        _bgmFilePath = fullPath;

        StartBgmNoLock(source, nowMs);
        Log?.Invoke($"[snd] bgm playing file='{fullPath}'");
    }

    private void RestartBgmNoLock(uint source)
    {
        ClearBgmFadeNoLock();
        _bgmCurrentVolume = _musicVolume;
        _engine.SetSourceVolume(source, _musicVolume);
        _engine.SetSourcePan(source, 0f);
        _engine.Play(source, restart: true);
    }

    private void PlaySfxByFilePathNoLock(string filePath, float volume, float pan, bool loop)
    {
        if (!Enabled)
            return;

        if (_resourceRoot == null)
            return;

        string fullPath = Path.GetFullPath(filePath);
        if (!File.Exists(fullPath))
        {
            Log?.Invoke($"[snd] sfx file not found: '{filePath}'");
            return;
        }

        if (!TryEnsureEngineInitialized())
            return;

        int existingIndex = FindActiveSfxByFilePathNoLock(fullPath);
        float finalVolume = Math.Clamp(_sfxVolume * volume, 0f, 1f);
        float finalPan = Math.Clamp(pan, -1f, 1f);

        if (existingIndex >= 0)
        {
            ActiveSfx existing = _activeSfx[existingIndex];
            existing.LastActiveMs = _tickMs();
            existing.PendingRestart = true;
            existing.PendingVolume = finalVolume;
            existing.PendingPan = finalPan;
            return;
        }

        _pendingSfx.Add(new PendingSfx(fullPath, finalVolume, finalPan, loop));
    }

    private int FindActiveSfxByFilePathNoLock(string fullPath)
    {
        for (int i = 0; i < _activeSfx.Count; i++)
        {
            if (string.Equals(_activeSfx[i].FilePath, fullPath, StringComparison.OrdinalIgnoreCase))
                return i;
        }

        return -1;
    }

    private ActiveSfxChannel? GetNextLegacySampleChannelNoLock(ActiveSfx sfx)
    {
        foreach (ActiveSfxChannel channel in sfx.Channels)
        {
            bool playing;
            try
            {
                playing = _engine.IsSourcePlaying(channel.Source);
            }
            catch
            {
                playing = false;
            }

            if (!playing)
                return channel;
        }

        if (sfx.Channels.Count < LegacySampleMaxChannels)
        {
            try
            {
                uint source = _engine.CreateSource(sfx.Buffer, sfx.Loop);
                if (source == 0)
                    return null;

                var channel = new ActiveSfxChannel(source);
                sfx.Channels.Add(channel);
                return channel;
            }
            catch (Exception ex)
            {
                Log?.Invoke($"[snd] create sample channel failed: '{sfx.FilePath}' ({ex.Message})");
                return null;
            }
        }

        ActiveSfxChannel lowest = sfx.Channels[0];
        for (int i = 1; i < sfx.Channels.Count; i++)
        {
            ActiveSfxChannel channel = sfx.Channels[i];
            if (channel.LastVolume < lowest.LastVolume)
                lowest = channel;
        }

        return lowest;
    }

    private void PlaySfxChannelNoLock(ActiveSfx sfx, ActiveSfxChannel channel, float volume, float pan, long nowMs)
    {
        sfx.CurrentSource = channel.Source;
        sfx.LastActiveMs = nowMs;
        channel.LastVolume = volume;
        channel.LastPan = pan;
        channel.LastPlayedMs = nowMs;

        _engine.SetSourceVolume(channel.Source, volume);
        _engine.SetSourcePan(channel.Source, pan);
        _engine.Play(channel.Source, restart: true);
    }

    private bool TryCreateSourceNoLock(string filePath, bool loop, out uint buffer, out uint source)
    {
        buffer = 0;
        source = 0;

        try
        {
            buffer = _engine.GetOrCreateBuffer(filePath);
            source = _engine.CreateSource(buffer, loop);
            if (source != 0)
                return true;

            _engine.ReleaseBuffer(buffer);
            buffer = 0;
            return false;
        }
        catch (Exception ex)
        {
            Log?.Invoke($"[snd] create source failed: '{filePath}' ({ex.Message})");
            if (buffer != 0)
            {
                try { _engine.ReleaseBuffer(buffer); } catch { /* ignore */ }
            }
            RequestDownloadSoundFileNoLock(filePath, once: true);
            buffer = 0;
            source = 0;
            return false;
        }
    }

    private void RequestDownloadSoundFileNoLock(string fileName, bool once)
    {
        string normalized = NormalizeRequestFileName(fileName);
        if (string.IsNullOrWhiteSpace(normalized))
            return;

        if (once && !_failedLoadDownloadRequests.Add(normalized))
            return;

        DownloadSoundFileRequested?.Invoke(normalized, false);
    }

    private void RequestDownloadFile(string fileName)
    {
        string normalized = NormalizeRequestFileName(fileName);
        if (string.IsNullOrWhiteSpace(normalized))
            return;

        DownloadFileRequested?.Invoke(normalized, false);
    }

    private static string NormalizeRequestFileName(string fileName) =>
        fileName.Trim().Trim('"').Replace('/', '\\');

    private string? ResolveSoundFilePath(string resourceRoot, int id)
    {
        if (_soundList != null && _soundList.TryGetRelativePath(id, out string relFromList))
        {
            string candidate = Path.GetFullPath(Path.Combine(resourceRoot, relFromList));
            if (File.Exists(candidate))
                return candidate;
        }

        string wavDir = Path.Combine(resourceRoot, "Wav");
        string direct = Path.Combine(wavDir, $"{id}.wav");
        if (File.Exists(direct))
            return Path.GetFullPath(direct);

        string direct3 = Path.Combine(wavDir, id.ToString("D3") + ".wav");
        if (File.Exists(direct3))
            return Path.GetFullPath(direct3);

        int baseId = (id / 10) * 10;
        int suffix = id - baseId;
        if (suffix is >= 0 and <= 9)
        {
            string dashed = Path.Combine(wavDir, $"{baseId}-{suffix}.wav");
            if (File.Exists(dashed))
                return Path.GetFullPath(dashed);
        }

        try
        {
            if (Directory.Exists(wavDir))
            {
                string prefix = id.ToString();
                string? match = Directory.EnumerateFiles(wavDir, "*.wav", SearchOption.TopDirectoryOnly)
                    .OrderBy(static p => p, StringComparer.OrdinalIgnoreCase)
                    .FirstOrDefault(p => Path.GetFileName(p).StartsWith(prefix, StringComparison.OrdinalIgnoreCase));

                if (!string.IsNullOrWhiteSpace(match))
                    return Path.GetFullPath(match);
            }
        }
        catch
        {
            // ignore
        }

        return null;
    }

    private string? ResolveMappedSoundFileRequestName(int id)
    {
        if (_soundList != null && _soundList.TryGetRelativePath(id, out string relFromList))
            return relFromList;

        return null;
    }

    private static string? ResolveArbitrarySoundFilePath(string resourceRoot, string fileName)
    {
        string trimmed = fileName.Trim().Trim('"');
        if (string.IsNullOrEmpty(trimmed))
            return null;

        string normalized = trimmed.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);

        if (Path.IsPathRooted(normalized))
        {
            return TryResolveExistingFilePath(normalized);
        }

        string legacyRelative = normalized.TrimStart('.', Path.DirectorySeparatorChar);

        string? direct = TryResolveExistingFilePath(Path.Combine(resourceRoot, legacyRelative));
        if (direct != null)
            return direct;

        string? inWav = TryResolveExistingFilePath(Path.Combine(resourceRoot, "Wav", legacyRelative));
        if (inWav != null)
            return inWav;

        string? inWavLower = TryResolveExistingFilePath(Path.Combine(resourceRoot, "wav", legacyRelative));
        if (inWavLower != null)
            return inWavLower;

        return null;
    }

    private static string? TryResolveExistingFilePath(string filePath)
    {
        string fullPath;
        try
        {
            fullPath = Path.GetFullPath(filePath);
        }
        catch
        {
            return null;
        }

        string? actualPath = TryResolveActualPathCasing(fullPath);
        if (actualPath != null)
            return actualPath;

        return File.Exists(fullPath) ? fullPath : null;
    }

    private static string? TryResolveActualPathCasing(string fullPath)
    {
        string? root = Path.GetPathRoot(fullPath);
        if (string.IsNullOrEmpty(root))
            return null;

        string relative = Path.GetRelativePath(root, fullPath);
        if (relative.Length == 0 || relative == "." || relative.StartsWith("..", StringComparison.Ordinal))
            return null;

        string current = root;
        foreach (string part in relative.Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries))
        {
            if (!Directory.Exists(current))
                return null;

            string? match;
            try
            {
                match = Directory.EnumerateFileSystemEntries(current)
                    .FirstOrDefault(entry => string.Equals(Path.GetFileName(entry), part, StringComparison.OrdinalIgnoreCase));
            }
            catch
            {
                return null;
            }

            if (match == null)
                return null;

            current = match;
        }

        return File.Exists(current) ? Path.GetFullPath(current) : null;
    }

    private static string? TryResolveSoundListPath(string resourceRoot, out string? missingListRequest)
    {
        missingListRequest = null;

        foreach (string candidate in EnumerateSoundListCandidates(resourceRoot, "sound2.lst"))
        {
            if (File.Exists(candidate))
                return Path.GetFullPath(candidate);
        }

        foreach (string candidate in EnumerateSoundListCandidates(resourceRoot, "sound.lst"))
        {
            if (File.Exists(candidate))
                return Path.GetFullPath(candidate);
        }

        missingListRequest = @".\wav\sound.lst";
        return null;
    }

    private void ReloadSoundListFromResourceRoot()
    {
        if (_resourceRoot == null)
            return;

        string? soundListPath = TryResolveSoundListPath(_resourceRoot, out string? missingSoundListRequest);
        if (soundListPath != null && ReloadSoundList(soundListPath))
            return;

        _soundList = null;
        if (missingSoundListRequest != null)
            RequestDownloadFile(missingSoundListRequest);
    }

    private bool ReloadSoundList(string soundListPath, string? requestName = null, bool merge = false)
    {
        if (MirSoundList.TryLoad(soundListPath, out MirSoundList list))
        {
            _soundList = merge && _soundList != null ? _soundList.Merge(list) : list;
            Log?.Invoke($"[snd] sound list loaded: {Path.GetFullPath(soundListPath)}");
            return true;
        }

        RequestDownloadFile(requestName ?? ToLegacyListRequestName(soundListPath));
        return false;
    }

    private static IEnumerable<string> EnumerateSoundListCandidates(string resourceRoot, string fileName)
    {
        yield return Path.Combine(resourceRoot, "Wav", fileName);
        yield return Path.Combine(resourceRoot, "wav", fileName);
        yield return Path.Combine(resourceRoot, fileName);
    }

    private static string? TryResolveBgMusicListPath(string resourceRoot, out string? missingListRequest)
    {
        missingListRequest = null;

        foreach (string candidate in EnumerateSoundListCandidates(resourceRoot, "BGList.lst"))
        {
            if (File.Exists(candidate))
                return Path.GetFullPath(candidate);
        }

        missingListRequest = @".\wav\BGList.lst";
        return null;
    }

    private void ReloadBgMusicListFromResourceRoot()
    {
        if (_resourceRoot == null)
            return;

        string? bgMusicListPath = TryResolveBgMusicListPath(_resourceRoot, out string? missingBgMusicListRequest);
        if (bgMusicListPath != null && ReloadBgMusicList(bgMusicListPath))
            return;

        _bgMusicList = null;
        if (missingBgMusicListRequest != null)
            RequestDownloadFile(missingBgMusicListRequest);
    }

    private bool ReloadBgMusicList(string bgMusicListPath, string? requestName = null, bool append = false)
    {
        if (MirBgMusicList.TryLoad(bgMusicListPath, out MirBgMusicList bgMusicList))
        {
            _bgMusicList = append && _bgMusicList != null ? _bgMusicList.Append(bgMusicList) : bgMusicList;
            Log?.Invoke($"[snd] BGList.lst loaded: {Path.GetFullPath(bgMusicListPath)}");
            return true;
        }

        RequestDownloadFile(requestName ?? ToLegacyListRequestName(bgMusicListPath));
        return false;
    }

    private static string ResolveLegacyListFilePath(string resourceRoot, string fileName)
    {
        string normalized = fileName.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
        if (Path.IsPathRooted(normalized))
            return Path.GetFullPath(normalized);

        string trimmed = normalized.TrimStart('.', Path.DirectorySeparatorChar);
        return Path.GetFullPath(Path.Combine(resourceRoot, trimmed));
    }

    private static bool IsLegacyBgMusicListFile(string baseName) =>
        string.Equals(baseName, "BGList.lst", StringComparison.OrdinalIgnoreCase) ||
        (baseName.EndsWith(".lst", StringComparison.OrdinalIgnoreCase) &&
         baseName.Contains("91", StringComparison.OrdinalIgnoreCase));

    private static bool IsLegacySoundListFile(string baseName) =>
        string.Equals(baseName, "sound2.lst", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(baseName, "sound.lst", StringComparison.OrdinalIgnoreCase) ||
        baseName.EndsWith(".lst", StringComparison.OrdinalIgnoreCase);

    private static string ToLegacyListRequestName(string filePath)
    {
        string normalized = NormalizeRequestFileName(filePath);
        if (!Path.IsPathRooted(normalized))
            return normalized;

        string baseName = Path.GetFileName(normalized);
        return string.Equals(baseName, "BGList.lst", StringComparison.OrdinalIgnoreCase)
            ? @".\wav\BGList.lst"
            : @".\wav\sound.lst";
    }

    private sealed class ActiveSfx
    {
        public ActiveSfx(uint buffer, uint source, string filePath, bool loop, long lastActiveMs)
        {
            Buffer = buffer;
            FilePath = filePath;
            Loop = loop;
            LastActiveMs = lastActiveMs;
            PendingRestart = false;
            PendingVolume = 0f;
            PendingPan = 0f;
            CurrentSource = source;
            Channels = new List<ActiveSfxChannel> { new(source) };
        }

        public uint Buffer { get; }

        public string FilePath { get; }

        public bool Loop { get; }

        public List<ActiveSfxChannel> Channels { get; }

        public uint CurrentSource { get; set; }

        public long LastActiveMs { get; set; }

        public bool PendingRestart { get; set; }

        public float PendingVolume { get; set; }

        public float PendingPan { get; set; }
    }

    private sealed class ActiveSfxChannel
    {
        public ActiveSfxChannel(uint source)
        {
            Source = source;
        }

        public uint Source { get; }

        public float LastVolume { get; set; }

        public float LastPan { get; set; }

        public long LastPlayedMs { get; set; }
    }

    private readonly struct PendingSfx
    {
        public PendingSfx(string filePath, float volume, float pan, bool loop)
        {
            FilePath = filePath;
            Volume = volume;
            Pan = pan;
            Loop = loop;
        }

        public string FilePath { get; }

        public float Volume { get; }

        public float Pan { get; }

        public bool Loop { get; }
    }

    private readonly struct PendingBgm
    {
        public PendingBgm(string filePath)
        {
            FilePath = filePath;
        }

        public string FilePath { get; }
    }
}

