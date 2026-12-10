using LyoMicroServer.Shared.Compression;

namespace LyoMicroServer.Shared.Resources;

public abstract class ImageResourceFileBase : IDisposable
{
    private readonly object _lock = new();
    private readonly Dictionary<int, CachedEntry> _cache = new();
    private DateTime _lastCleanupUtc = DateTime.UtcNow;

    protected ImageResourceFileBase(string sourcePath, string relativePath)
    {
        SourcePath = sourcePath;
        RelativePath = relativePath;
    }

    public abstract byte Type { get; }
    public string SourcePath { get; }
    public string RelativePath { get; }
    public abstract int ImageCount { get; }
    public abstract byte[] HeaderBytes { get; }

    public byte[] GetEntryRaw(int index) => ReadEntryBytes(index);

    public byte[] GetEntryCompressed(int index, CompressionLevel level = CompressionLevel.Fastest)
    {
        var now = DateTime.UtcNow;
        using (var __lyoLockScope = LyoMicroServer.Shared.Diagnostics.LockDiagnostics.Track(_lock, 80, "LyoMicroServer/LyoMicroServer/LyoMicroServer.Shared/Resources/ImageResourceFileBase.cs :: _lock"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                CleanupIfNeeded_NoLock(now);

                if (_cache.TryGetValue(index, out var cached))
                {
                    cached.LastAccessUtc = now;
                    _cache[index] = cached;
                    return cached.Data;
                }
            }
        }

        var raw = ReadEntryBytes(index);
        var compressed = ZlibCodec.Compress(raw, level);

        using (var __lyoLockScope = LyoMicroServer.Shared.Diagnostics.LockDiagnostics.Track(_lock, 80, "LyoMicroServer/LyoMicroServer/LyoMicroServer.Shared/Resources/ImageResourceFileBase.cs :: _lock"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (_cache.TryGetValue(index, out var cached))
                {
                    cached.LastAccessUtc = DateTime.UtcNow;
                    _cache[index] = cached;
                    return cached.Data;
                }

                _cache[index] = new CachedEntry(compressed, DateTime.UtcNow);
                return compressed;
            }
        }
    }

    public void ClearCache()
    {
        using (var __lyoLockScope = LyoMicroServer.Shared.Diagnostics.LockDiagnostics.Track(_lock, 80, "LyoMicroServer/LyoMicroServer/LyoMicroServer.Shared/Resources/ImageResourceFileBase.cs :: _lock"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                _cache.Clear();
            }
        }
    }

    protected abstract byte[] ReadEntryBytes(int index);

    private void CleanupIfNeeded_NoLock(DateTime now)
    {
        if (now - _lastCleanupUtc < TimeSpan.FromSeconds(10))
        {
            return;
        }

        _lastCleanupUtc = now;

        // Mimic the Delphi behavior (evict entries not accessed for ~3 minutes).
        var cutoff = now - TimeSpan.FromMinutes(3);
        if (_cache.Count == 0)
        {
            return;
        }

        List<int>? keysToRemove = null;
        foreach (var pair in _cache)
        {
            if (pair.Value.LastAccessUtc < cutoff)
            {
                (keysToRemove ??= []).Add(pair.Key);
            }
        }

        if (keysToRemove == null)
        {
            return;
        }

        foreach (var key in keysToRemove)
        {
            _cache.Remove(key);
        }
    }

    protected static bool TryReadExactly(FileStream stream, long offset, Span<byte> destination)
    {
        if (offset < 0 || offset > stream.Length - destination.Length)
        {
            return false;
        }

        var totalRead = 0;
        while (totalRead < destination.Length)
        {
            var read = RandomAccess.Read(stream.SafeFileHandle, destination[totalRead..], offset + totalRead);
            if (read <= 0)
            {
                return false;
            }

            totalRead += read;
        }

        return true;
    }

    public virtual void Dispose()
    {
        ClearCache();
    }

    private record struct CachedEntry(byte[] Data, DateTime LastAccessUtc);
}
