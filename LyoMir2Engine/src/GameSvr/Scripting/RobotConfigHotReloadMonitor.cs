using SystemModule.Common;

namespace GameSvr.Scripting
{
    internal sealed class RobotConfigHotReloadMonitor : IDisposable
    {
        private const int DefaultDebounceMilliseconds = 750;
        private readonly UserEngine _engine;
        private readonly BoundedSerialExecutor _sync = new(32);
        private readonly int _debounceMilliseconds;
        private readonly List<FileSystemWatcher> _watchers = new List<FileSystemWatcher>();
        private readonly HashSet<string> _watchedFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private Timer _debounceTimer;
        private bool _running;
        private int _changeEventCount;
        private int _reloadCount;
        private int _lastReloadTotal;
        private int _lastReloadSucceeded;
        private int _lastReloadFailed;
        private string _lastChangedPath = string.Empty;

        public RobotConfigHotReloadMonitor(UserEngine engine, int debounceMilliseconds = DefaultDebounceMilliseconds)
        {
            _engine = engine ?? throw new ArgumentNullException(nameof(engine));
            _debounceMilliseconds = Math.Max(50, debounceMilliseconds);
        }

        public void StartOrRefresh()
        {
            var files = CollectWatchFiles();
            _sync.Execute(() =>
            {
                _running = true;
                RebuildWatchers(files);
            });
        }

        public void Refresh()
        {
            var running = _sync.Execute(() => _running);
            if (!running)
            {
                return;
            }

            StartOrRefresh();
        }

        public void Stop()
        {
            _sync.Execute(() =>
            {
                _running = false;
                _debounceTimer?.Dispose();
                _debounceTimer = null;
                ClearWatchers();
                _watchedFiles.Clear();
            });
        }

        public RobotPlayerConfigHotReloadStatus GetStatus()
        {
            return _sync.Execute(() => new RobotPlayerConfigHotReloadStatus
            {
                Running = _running,
                WatchedFileCount = _watchedFiles.Count,
                WatchedDirectoryCount = _watchers.Count,
                ChangeEventCount = _changeEventCount,
                ReloadCount = _reloadCount,
                LastReloadTotal = _lastReloadTotal,
                LastReloadSucceeded = _lastReloadSucceeded,
                LastReloadFailed = _lastReloadFailed,
                LastChangedPath = _lastChangedPath,
                WatchedFiles = _watchedFiles.OrderBy(item => item, StringComparer.OrdinalIgnoreCase).ToList()
            });
        }

        internal bool IsWatchedPathForValidation(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return false;
            }

            var normalized = NormalizePath(path);
            return _sync.Execute(() => _watchedFiles.Contains(normalized));
        }

        internal RobotAIConfigBatchReloadResult TriggerReloadForValidation(string changedPath)
        {
            return ReloadNow(NormalizePath(changedPath));
        }

        internal bool NotifyChangedForValidation(string changedPath)
        {
            return TryScheduleReload(changedPath);
        }

        private IReadOnlyList<string> CollectWatchFiles()
        {
            var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var robot in _engine.SnapshotActiveAIPlayObjects())
            {
                foreach (var path in robot.GetAIConfigWatchFilePaths())
                {
                    if (!string.IsNullOrWhiteSpace(path))
                    {
                        result.Add(NormalizePath(path));
                    }
                }
            }

            return new List<string>(result);
        }

        private void RebuildWatchers(IReadOnlyList<string> files)
        {
            ClearWatchers();
            _watchedFiles.Clear();
            foreach (var file in files)
            {
                if (!string.IsNullOrWhiteSpace(file))
                {
                    _watchedFiles.Add(NormalizePath(file));
                }
            }

            var directories = _watchedFiles
                .Select(Path.GetDirectoryName)
                .Where(item => !string.IsNullOrWhiteSpace(item) && Directory.Exists(item))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            foreach (var directory in directories)
            {
                try
                {
                    var watcher = new FileSystemWatcher(directory, "*.txt")
                    {
                        IncludeSubdirectories = false,
                        NotifyFilter = NotifyFilters.FileName
                            | NotifyFilters.LastWrite
                            | NotifyFilters.Size
                            | NotifyFilters.CreationTime
                    };
                    watcher.Changed += OnWatcherChanged;
                    watcher.Created += OnWatcherChanged;
                    watcher.Deleted += OnWatcherChanged;
                    watcher.Renamed += OnWatcherRenamed;
                    watcher.Error += OnWatcherError;
                    watcher.EnableRaisingEvents = true;
                    _watchers.Add(watcher);
                }
                catch (Exception ex)
                {
                    M2Share.MainOutMessage("[RobotConfigHotReload] WARN 监听目录失败: " + directory + " error=" + ex.Message);
                }
            }
        }

        private void ClearWatchers()
        {
            foreach (var watcher in _watchers)
            {
                try
                {
                    watcher.EnableRaisingEvents = false;
                    watcher.Changed -= OnWatcherChanged;
                    watcher.Created -= OnWatcherChanged;
                    watcher.Deleted -= OnWatcherChanged;
                    watcher.Renamed -= OnWatcherRenamed;
                    watcher.Error -= OnWatcherError;
                    watcher.Dispose();
                }
                catch
                {
                    // ignored: watcher disposal must not block server shutdown
                }
            }

            _watchers.Clear();
        }

        private void OnWatcherChanged(object sender, FileSystemEventArgs e)
        {
            TryScheduleReload(e.FullPath);
        }

        private void OnWatcherRenamed(object sender, RenamedEventArgs e)
        {
            if (!TryScheduleReload(e.FullPath))
            {
                TryScheduleReload(e.OldFullPath);
            }
        }

        private void OnWatcherError(object sender, ErrorEventArgs e)
        {
            M2Share.MainOutMessage("[RobotConfigHotReload] WARN 文件监听异常: " + e.GetException().Message);
            Refresh();
        }

        private bool TryScheduleReload(string changedPath)
        {
            if (string.IsNullOrWhiteSpace(changedPath))
            {
                return false;
            }

            var normalized = NormalizePath(changedPath);
            return _sync.Execute(() =>
            {
                if (!_running || !_watchedFiles.Contains(normalized))
                {
                    return false;
                }

                _changeEventCount++;
                _lastChangedPath = normalized;
                _debounceTimer?.Dispose();
                _debounceTimer = new Timer(_ => ReloadNow(normalized), null, _debounceMilliseconds, Timeout.Infinite);
                return true;
            });
        }

        private RobotAIConfigBatchReloadResult ReloadNow(string changedPath)
        {
            var shouldReload = _sync.Execute(() =>
            {
                if (!_running)
                {
                    return false;
                }

                if (!string.IsNullOrWhiteSpace(changedPath) && !_watchedFiles.Contains(changedPath))
                {
                    return false;
                }

                if (!string.Equals(_lastChangedPath, changedPath ?? string.Empty, StringComparison.OrdinalIgnoreCase))
                {
                    _changeEventCount++;
                    _lastChangedPath = changedPath ?? string.Empty;
                }

                return true;
            });
            if (!shouldReload)
            {
                return new RobotAIConfigBatchReloadResult();
            }

            var result = _engine.ReloadActiveAIObjectConfigs();
            _sync.Execute(() =>
            {
                _reloadCount++;
                _lastReloadTotal = result.Total;
                _lastReloadSucceeded = result.Succeeded;
                _lastReloadFailed = result.Failed;
            });

            M2Share.MainOutMessage("[RobotConfigHotReload] changed="
                + (changedPath ?? string.Empty)
                + " "
                + result.GetSummary());
            Refresh();
            return result;
        }

        private static string NormalizePath(string path)
        {
            return string.IsNullOrWhiteSpace(path)
                ? string.Empty
                : Path.GetFullPath(path.Trim());
        }

        public void Dispose()
        {
            Stop();
        }
    }
}
