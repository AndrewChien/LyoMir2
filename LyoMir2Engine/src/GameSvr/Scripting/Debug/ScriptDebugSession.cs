namespace GameSvr.Scripting.Debug
{
    public sealed class ScriptDebugSession : IDisposable
    {
        private readonly object _gate = new object();
        private readonly HashSet<ScriptDebugBreakpoint> _breakpoints = new HashSet<ScriptDebugBreakpoint>();
        private readonly ManualResetEventSlim _resumeGate = new ManualResetEventSlim(initialState: true);

        private bool _disposed;
        private bool _pauseRequested;
        private bool _cancelRequested;
        private ScriptDebugRunMode _runMode = ScriptDebugRunMode.Run;
        private bool _isPaused;
        private ScriptDebugPauseReason _pauseReason;
        private ScriptDebugLocation _currentLocation;
        private long _pauseSequence;

        public bool Enabled { get; set; } = true;

        public ScriptDebugRunMode RunMode
        {
            get
            {
                using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 31, "GameSvr/Scripting/Debug/ScriptDebugSession.cs :: _gate"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        return _runMode;
                    }
                }
            }
        }

        public bool IsPaused
        {
            get
            {
                using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 31, "GameSvr/Scripting/Debug/ScriptDebugSession.cs :: _gate"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        return _isPaused;
                    }
                }
            }
        }

        public ScriptDebugPauseReason PauseReason
        {
            get
            {
                using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 31, "GameSvr/Scripting/Debug/ScriptDebugSession.cs :: _gate"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        return _pauseReason;
                    }
                }
            }
        }

        public ScriptDebugLocation CurrentLocation
        {
            get
            {
                using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 31, "GameSvr/Scripting/Debug/ScriptDebugSession.cs :: _gate"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        return _currentLocation;
                    }
                }
            }
        }

        public long PauseSequence
        {
            get
            {
                using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 31, "GameSvr/Scripting/Debug/ScriptDebugSession.cs :: _gate"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        return _pauseSequence;
                    }
                }
            }
        }

        public ScriptDebugBreakpoint[] GetBreakpointsSnapshot()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 31, "GameSvr/Scripting/Debug/ScriptDebugSession.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    return _breakpoints
                        .OrderBy(b => b.FilePath, StringComparer.OrdinalIgnoreCase)
                        .ThenBy(b => b.Line)
                        .ToArray();
                }
            }
        }

        public void ClearBreakpoints()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 31, "GameSvr/Scripting/Debug/ScriptDebugSession.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    _breakpoints.Clear();
                }
            }
        }

        public bool AddBreakpoint(string filePath, int line)
        {
            if (string.IsNullOrWhiteSpace(filePath) || line <= 0)
            {
                return false;
            }

            var breakpoint = new ScriptDebugBreakpoint(NormalizePath(filePath), line);
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 31, "GameSvr/Scripting/Debug/ScriptDebugSession.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    return _breakpoints.Add(breakpoint);
                }
            }
        }

        public bool RemoveBreakpoint(string filePath, int line)
        {
            if (string.IsNullOrWhiteSpace(filePath) || line <= 0)
            {
                return false;
            }

            var breakpoint = new ScriptDebugBreakpoint(NormalizePath(filePath), line);
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 31, "GameSvr/Scripting/Debug/ScriptDebugSession.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    return _breakpoints.Remove(breakpoint);
                }
            }
        }

        public void RequestPause()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 31, "GameSvr/Scripting/Debug/ScriptDebugSession.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    _pauseRequested = true;
                }
            }
        }

        public void Continue()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 31, "GameSvr/Scripting/Debug/ScriptDebugSession.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    _runMode = ScriptDebugRunMode.Run;
                    _pauseRequested = false;
                    _isPaused = false;
                    _pauseReason = ScriptDebugPauseReason.None;
                }
            }

            _resumeGate.Set();
        }

        public void StepOnce()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 31, "GameSvr/Scripting/Debug/ScriptDebugSession.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    _runMode = ScriptDebugRunMode.Step;
                    _pauseRequested = false;
                    _isPaused = false;
                    _pauseReason = ScriptDebugPauseReason.None;
                }
            }

            _resumeGate.Set();
        }

        public void Cancel()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 31, "GameSvr/Scripting/Debug/ScriptDebugSession.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    _cancelRequested = true;
                    _pauseRequested = false;
                    _isPaused = false;
                    _pauseReason = ScriptDebugPauseReason.None;
                }
            }

            _resumeGate.Set();
        }

        public void ResetForNewRun()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 31, "GameSvr/Scripting/Debug/ScriptDebugSession.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    _cancelRequested = false;
                    _pauseRequested = false;
                    _runMode = ScriptDebugRunMode.Run;
                    _isPaused = false;
                    _pauseReason = ScriptDebugPauseReason.None;
                    _currentLocation = default;
                }
            }

            _resumeGate.Set();
        }

        internal void Step(string filePath, int line, int column)
        {
            if (!Enabled)
            {
                return;
            }

            ScriptDebugPauseReason reasonToPause = ScriptDebugPauseReason.None;

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 31, "GameSvr/Scripting/Debug/ScriptDebugSession.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (_disposed)
                    {
                        return;
                    }

                    if (_cancelRequested)
                    {
                        throw new OperationCanceledException("脚本调试会话已取消。");
                    }

                    filePath = NormalizePath(filePath);
                    _currentLocation = new ScriptDebugLocation(filePath, line, column);
                    var breakpoint = new ScriptDebugBreakpoint(filePath, line);

                    if (_pauseRequested)
                    {
                        reasonToPause = ScriptDebugPauseReason.PauseRequested;
                        _pauseRequested = false;
                    }
                    else if (_runMode == ScriptDebugRunMode.Step)
                    {
                        reasonToPause = ScriptDebugPauseReason.Step;
                    }
                    else if (breakpoint.IsValid && _breakpoints.Contains(breakpoint))
                    {
                        reasonToPause = ScriptDebugPauseReason.Breakpoint;
                    }

                    if (reasonToPause != ScriptDebugPauseReason.None)
                    {
                        _isPaused = true;
                        _pauseReason = reasonToPause;
                        _pauseSequence++;
                        _resumeGate.Reset();
                    }
                }
            }

            if (reasonToPause == ScriptDebugPauseReason.None)
            {
                return;
            }

            _resumeGate.Wait();

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 31, "GameSvr/Scripting/Debug/ScriptDebugSession.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (_disposed)
                    {
                        return;
                    }

                    if (_cancelRequested)
                    {
                        throw new OperationCanceledException("脚本调试会话已取消。");
                    }
                }
            }
        }

        private static string NormalizePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return string.Empty;
            }

            try
            {
                return Path.GetFullPath(path);
            }
            catch
            {
                return path.Trim();
            }
        }

        public void Dispose()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_gate, 31, "GameSvr/Scripting/Debug/ScriptDebugSession.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (_disposed)
                    {
                        return;
                    }

                    _disposed = true;
                }
            }

            _resumeGate.Set();
            _resumeGate.Dispose();
        }
    }
}
