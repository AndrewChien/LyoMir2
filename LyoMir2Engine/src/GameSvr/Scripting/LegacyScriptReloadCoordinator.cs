using System.Collections.Concurrent;
using SystemModule;

namespace GameSvr.Scripting
{
    internal sealed class LegacyScriptReloadCoordinator : IDisposable
    {
        private sealed class ReloadRequest
        {
            public NormNpc Target { get; init; }
            public string ScriptPath { get; init; }
            public string ScriptName { get; init; }
            public bool MerchantScript { get; init; }
            public string DisplayName { get; init; }
            public WeakReference<TPlayObject> Requester { get; init; }
        }

        private sealed class ReloadCompletion
        {
            public ReloadRequest Request { get; init; }
            public bool Parsed { get; init; }
            public string Error { get; init; }
        }

        private readonly BlockingCollection<ReloadRequest> _requests;
        private readonly BlockingCollection<ReloadCompletion> _completions;
        private readonly CancellationTokenSource _stop = new CancellationTokenSource();
        private readonly object _startGate = new object();
        private Thread _worker;
        private int _disposed;

        public LegacyScriptReloadCoordinator(int requestCapacity, int completionCapacity)
        {
            RequestCapacity = Math.Max(1, requestCapacity);
            CompletionCapacity = Math.Max(1, completionCapacity);
            _requests = new BlockingCollection<ReloadRequest>(RequestCapacity);
            _completions = new BlockingCollection<ReloadCompletion>(CompletionCapacity);
        }

        public int RequestCapacity { get; }
        public int CompletionCapacity { get; }
        public int RequestCount => _requests.Count;
        public int CompletionCount => _completions.Count;

        public bool TryQueue(NormNpc target, TPlayObject requester, string displayName)
        {
            ArgumentNullException.ThrowIfNull(target);
            if (Volatile.Read(ref _disposed) != 0)
            {
                ScriptMainTickIsolationMetrics.RecordReloadRequestRejected();
                return false;
            }

            var request = CreateRequest(target, requester, displayName);
            EnsureStarted();
            if (!_requests.TryAdd(request))
            {
                ScriptMainTickIsolationMetrics.RecordReloadRequestRejected();
                return false;
            }

            ScriptMainTickIsolationMetrics.RecordReloadRequestAccepted();
            return true;
        }

        public int Drain(int maxCount)
        {
            var drained = 0;
            var limit = Math.Max(1, maxCount);
            while (drained < limit && _completions.TryTake(out var completion))
            {
                drained++;
                ApplyCompletion(completion);
            }

            return drained;
        }

        private static ReloadRequest CreateRequest(NormNpc target, TPlayObject requester, string displayName)
        {
            if (target is Merchant merchant)
            {
                return new ReloadRequest
                {
                    Target = target,
                    ScriptPath = M2Share.sMarket_Def,
                    ScriptName = merchant.GetMerchantScriptKeyForReload(),
                    MerchantScript = true,
                    DisplayName = string.IsNullOrWhiteSpace(displayName) ? merchant.m_sCharName : displayName,
                    Requester = requester == null ? null : new WeakReference<TPlayObject>(requester)
                };
            }

            var scriptName = target.m_boIsQuest
                ? target.m_sCharName + '-' + target.m_sMapName
                : target.m_sCharName;
            return new ReloadRequest
            {
                Target = target,
                ScriptPath = target.m_sFilePath,
                ScriptName = scriptName,
                MerchantScript = false,
                DisplayName = string.IsNullOrWhiteSpace(displayName) ? target.m_sCharName : displayName,
                Requester = requester == null ? null : new WeakReference<TPlayObject>(requester)
            };
        }

        private void EnsureStarted()
        {
            if (Volatile.Read(ref _worker) != null)
            {
                return;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_startGate, 36, "GameSvr/Scripting/LegacyScriptReloadCoordinator.cs :: _startGate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (_worker != null || Volatile.Read(ref _disposed) != 0)
                    {
                        return;
                    }

                    _worker = new Thread(WorkerLoop)
                    {
                        IsBackground = true,
                        Name = "LegacyScriptReload"
                    };
                    _worker.Start();
                }
            }
        }

        private void WorkerLoop()
        {
            var parser = new ScriptSystem();
            try
            {
                foreach (var request in _requests.GetConsumingEnumerable(_stop.Token))
                {
                    var completion = Parse(parser, request);
                    _completions.Add(completion, _stop.Token);
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
        }

        private static ReloadCompletion Parse(ScriptSystem parser, ReloadRequest request)
        {
            try
            {
                var logicKey = LegacyScriptKey.Build(request.ScriptPath, request.ScriptName);
                if (!ScriptModePolicy.CanRunTxtScript(logicKey))
                {
                    return new ReloadCompletion { Request = request, Parsed = true };
                }

                NormNpc detached = request.MerchantScript ? new Merchant() : new NormNpc();
                var parsed = parser.LoadScriptFile(
                    detached,
                    request.ScriptPath,
                    request.ScriptName,
                    request.MerchantScript) > 0;
                return new ReloadCompletion { Request = request, Parsed = parsed };
            }
            catch (Exception exception)
            {
                return new ReloadCompletion
                {
                    Request = request,
                    Parsed = false,
                    Error = exception.Message
                };
            }
        }

        private static void ApplyCompletion(ReloadCompletion completion)
        {
            var success = completion.Parsed;
            if (success)
            {
                try
                {
                    success = completion.Request.Target is Merchant merchant
                        ? merchant.LoadMerchantScript()
                        : completion.Request.Target.LoadNPCScript();
                }
                catch (Exception exception)
                {
                    completion = new ReloadCompletion
                    {
                        Request = completion.Request,
                        Parsed = false,
                        Error = exception.Message
                    };
                    success = false;
                }
            }

            if (success)
            {
                ScriptMainTickIsolationMetrics.RecordReloadCompleted();
                SendFeedback(completion.Request, completion.Request.DisplayName + "重新加载成功...", MsgColor.Green);
                return;
            }

            ScriptMainTickIsolationMetrics.RecordReloadFailed();
            var suffix = string.IsNullOrWhiteSpace(completion.Error) ? string.Empty : "（" + completion.Error + "）";
            SendFeedback(completion.Request, completion.Request.DisplayName + "重新加载失败" + suffix, MsgColor.Red);
        }

        private static void SendFeedback(ReloadRequest request, string message, MsgColor color)
        {
            if (request.Requester?.TryGetTarget(out var requester) == true)
            {
                requester.SysMsg(message, color, MsgType.Hint);
            }
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
            {
                return;
            }

            _requests.CompleteAdding();
            var worker = Volatile.Read(ref _worker);
            if (worker?.IsAlive == true && !worker.Join(TimeSpan.FromSeconds(2)))
            {
                _stop.Cancel();
                worker.Join(TimeSpan.FromSeconds(2));
            }

            _stop.Cancel();
            _requests.Dispose();
            _completions.Dispose();
            _stop.Dispose();
        }
    }
}
