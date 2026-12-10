using System.Buffers.Binary;
using System.Diagnostics;
using System.Reflection;
using GameGate;
using GameSvr.Transport;
using SystemModule.Packages;

namespace Performance.LoadTests.Gateway;

internal sealed class GatewayNetworkPressureRunner
{
    private const string NoneFailureCategory = "none";

    internal async Task<GatewayNetworkPressureReport> RunAsync(
        GatewayNetworkPressureOptions options,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        DateTimeOffset startedAtUtc = DateTimeOffset.UtcNow;
        string runId = $"gateway-{startedAtUtc:yyyyMMddTHHmmssfffZ}-{Environment.ProcessId}";
        var scenarios = new List<GatewayNetworkPressureScenarioResult>(options.Trials * 5);
        for (int trial = 1; trial <= options.Trials; trial++)
        {
            scenarios.Add(await RunScenarioAsync(
                "slow-client-isolation",
                "慢客户端隔离",
                trial,
                options,
                RunSlowClientIsolationAsync,
                cancellationToken).ConfigureAwait(false));
            scenarios.Add(await RunScenarioAsync(
                "malicious-packets",
                "恶意包与半包状态机",
                trial,
                options,
                RunMaliciousPacketsAsync,
                cancellationToken).ConfigureAwait(false));
            scenarios.Add(await RunScenarioAsync(
                "connection-storm",
                "连接风暴",
                trial,
                options,
                RunConnectionStormAsync,
                cancellationToken).ConfigureAwait(false));
            scenarios.Add(await RunScenarioAsync(
                "send-backlog",
                "发送积压硬上限",
                trial,
                options,
                RunSendBacklogAsync,
                cancellationToken).ConfigureAwait(false));
            scenarios.Add(await RunScenarioAsync(
                "reconnect-generation",
                "重连代际隔离",
                trial,
                options,
                RunReconnectGenerationAsync,
                cancellationToken).ConfigureAwait(false));
        }

        var failedChecks = new List<string>();
        foreach (GatewayNetworkPressureScenarioResult scenario in scenarios)
        {
            if (!scenario.Passed)
            {
                failedChecks.Add(
                    $"{scenario.Id}/trial-{scenario.Trial}: " +
                    string.Join("; ", scenario.FailedChecks));
            }
        }

        bool deterministic = scenarios
            .GroupBy(static scenario => scenario.Id, StringComparer.Ordinal)
            .All(static group => group.Select(result => result.StateHash).Distinct().Count() == 1);
        if (!deterministic)
        {
            failedChecks.Add("相同种子和配置的场景状态哈希在试次之间不一致。");
        }

        string failureCategory = scenarios
            .Where(static scenario => !scenario.Passed)
            .Select(static scenario => scenario.FailureCategory)
            .FirstOrDefault() ?? (deterministic ? NoneFailureCategory : "nondeterministic");
        return new GatewayNetworkPressureReport(
            SchemaVersion: 1,
            runId,
            SourceRevision: ReadSourceRevision(),
            startedAtUtc,
            CompletedAtUtc: DateTimeOffset.UtcNow,
            Environment: EnvironmentMetadata.Capture(),
            Configuration: options,
            Scenarios: scenarios,
            deterministic,
            Passed: failedChecks.Count == 0,
            failureCategory,
            FailedChecks: failedChecks.ToArray());
    }

    private static async Task<GatewayNetworkPressureScenarioResult> RunScenarioAsync(
        string id,
        string name,
        int trial,
        GatewayNetworkPressureOptions options,
        Func<GatewayNetworkPressureOptions, int, CancellationToken, Task<ScenarioSnapshot>> run,
        CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(options.TimeoutSeconds));
        Stopwatch stopwatch = Stopwatch.StartNew();
        try
        {
            ScenarioSnapshot snapshot = await run(options, trial, timeout.Token)
                .ConfigureAwait(false);
            stopwatch.Stop();
            bool passed = snapshot.FailedChecks.Length == 0;
            return snapshot.ToResult(
                id,
                name,
                trial,
                stopwatch.Elapsed.TotalMilliseconds,
                completed: true,
                passed,
                passed ? NoneFailureCategory : "assertion");
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested)
        {
            stopwatch.Stop();
            return ScenarioSnapshot.Failed("场景超过硬超时或被取消。").ToResult(
                id,
                name,
                trial,
                stopwatch.Elapsed.TotalMilliseconds,
                completed: false,
                passed: false,
                failureCategory: "timeout");
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            return ScenarioSnapshot.Failed($"{ex.GetType().Name}: {ex.Message}").ToResult(
                id,
                name,
                trial,
                stopwatch.Elapsed.TotalMilliseconds,
                completed: false,
                passed: false,
                failureCategory: "exception");
        }
    }

    private static async Task<ScenarioSnapshot> RunSlowClientIsolationAsync(
        GatewayNetworkPressureOptions options,
        int trial,
        CancellationToken cancellationToken)
    {
        int capacity = checked(options.Connections * options.MessagesPerConnection + 16);
        GatewayFlowControlOptions flow = CreateFlowOptions(
            options,
            clientSendCapacity: capacity,
            outboundPerConnection: options.MessagesPerConnection + 2,
            outboundGlobalBytes: checked((long)capacity * options.PayloadBytes));
        var slowRelease = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var sessions = CreateSessions(options.Connections, trial * 100_000);
        TSessionInfo slowSession = sessions[0];
        long healthySent = 0;
        async ValueTask<int> SendAsync(
            TSessionInfo session,
            ReadOnlyMemory<byte> payload,
            CancellationToken token)
        {
            if (ReferenceEquals(session, slowSession))
            {
                await slowRelease.Task.WaitAsync(token).ConfigureAwait(false);
            }
            else
            {
                Interlocked.Increment(ref healthySent);
            }
            return payload.Length;
        }

        var queue = new SendQueue(SendAsync, flow);
        long accepted = 0;
        int peakMessages = 0;
        long peakBytes = 0;
        string[] failures;
        long disconnected = 0;
        try
        {
            byte[] payload = CreatePayload(options.PayloadBytes, options.Seed + trial);
            if (queue.AddToQueue(slowSession, payload))
            {
                accepted++;
            }

            Parallel.For(1, sessions.Length, index =>
            {
                for (int message = 0; message < options.MessagesPerConnection; message++)
                {
                    if (queue.AddToQueue(sessions[index], payload))
                    {
                        Interlocked.Increment(ref accepted);
                    }
                }
            });
            peakMessages = Math.Max(queue.GetQueueCount, queue.PendingForConnection(slowSession));
            peakBytes = Math.Max(queue.QueuedBytes, queue.PendingBytesForConnection(slowSession));
            long expectedHealthy = checked(
                (long)(options.Connections - 1) * options.MessagesPerConnection);
            await WaitUntilAsync(
                () => Interlocked.Read(ref healthySent) == expectedHealthy,
                cancellationToken).ConfigureAwait(false);

            var checks = new List<string>();
            AddCheck(
                checks,
                accepted == expectedHealthy + 1,
                "健康连接或慢连接消息被意外拒绝。");
            AddCheck(
                checks,
                queue.PendingForConnection(slowSession) == 1,
                "慢连接没有保持唯一受阻消息。");
            AddCheck(
                checks,
                sessions.Skip(1).All(session => queue.PendingForConnection(session) == 0),
                "慢连接阻塞了健康连接的发送进度。");
            AddCheck(
                checks,
                sessions.Skip(1).All(static session => session.FlowControlDisconnected == 0),
                "健康连接被错误断开。");

            slowRelease.TrySetResult(true);
            await WaitUntilAsync(() => queue.GetQueueCount == 0, cancellationToken)
                .ConfigureAwait(false);
            disconnected = sessions.LongCount(static session => session.FlowControlDisconnected != 0);
            failures = checks.ToArray();
        }
        finally
        {
            slowRelease.TrySetResult(true);
            foreach (TSessionInfo session in sessions)
            {
                queue.CloseSession(session);
            }
            queue.Stop();
            await queue.ProcessSendQueue().ConfigureAwait(false);
        }

        int finalMessages = queue.GetQueueCount;
        long finalBytes = queue.QueuedBytes;
        int leakedStates = queue.ConnectionStateCount;
        var finalFailures = new List<string>(failures);
        AddFinalCleanupChecks(finalFailures, finalMessages, finalBytes, leakedStates);
        return new ScenarioSnapshot(
            Operations: accepted,
            accepted,
            Rejected: 0,
            disconnected,
            peakMessages,
            peakBytes,
            finalMessages,
            finalBytes,
            leakedStates,
            PoolRents: 0,
            PoolReturns: 0,
            finalFailures.ToArray());
    }

    private static Task<ScenarioSnapshot> RunMaliciousPacketsAsync(
        GatewayNetworkPressureOptions options,
        int trial,
        CancellationToken cancellationToken)
    {
        int ingressLimit = Math.Max(256, options.PayloadBytes);
        int perConnectionLimit = Math.Clamp(options.MessagesPerConnection, 2, 64);
        GatewayFlowControlOptions flow = CreateFlowOptions(options) with
        {
            IngressQueueCapacity = Math.Max(128, perConnectionLimit + 1),
            IngressCommandsPerConnection = perConnectionLimit,
            IngressMaxFrameBytes = ingressLimit
        };
        var manager = new ServerManager(flow);
        long accepted = 0;
        long rejected = 0;
        long disconnected = 0;
        long rents = 0;
        long returns = 0;
        int peakMessages = 0;
        long peakBytes = 0;
        var checks = new List<string>();
        try
        {
            byte[] oversized = new byte[ingressLimit + 1];
            for (int index = 0; index < options.Connections; index++)
            {
                var session = new TSessionInfo { SessionId = trial * 100_000 + index };
                if (manager.TrySendQueue(session, oversized))
                {
                    accepted++;
                }
                else
                {
                    rejected++;
                }
                disconnected += session.FlowControlDisconnected;
            }
            AddCheck(
                checks,
                accepted == 0 && rejected == options.Connections,
                "超大入站帧未在复制前全部拒绝。");
            AddCheck(
                checks,
                manager.PendingIngressMessages == 0 && manager.PendingIngressBytes == 0,
                "超大帧拒绝后仍占用入站额度。");

            var quotaSession = new TSessionInfo { SessionId = trial * 100_000 + options.Connections };
            byte[] legalPayload = CreatePayload(options.PayloadBytes, options.Seed + trial);
            for (int index = 0; index < perConnectionLimit; index++)
            {
                if (manager.TrySendQueue(quotaSession, legalPayload))
                {
                    accepted++;
                }
            }
            peakMessages = manager.PendingIngressMessages;
            peakBytes = manager.PendingIngressBytes;
            if (!manager.TrySendQueue(quotaSession, legalPayload))
            {
                rejected++;
            }
            disconnected += quotaSession.FlowControlDisconnected;
            AddCheck(
                checks,
                peakMessages == perConnectionLimit,
                "入站每连接消息硬上限没有被精确占满。");
            AddCheck(
                checks,
                peakBytes == checked((long)perConnectionLimit * options.PayloadBytes),
                "入站每连接字节统计与已接受正文不一致。");
            while (manager.TryReadForValidation(out _))
            {
            }

            byte[] validFrame = CreateInternalFrame(legalPayload);
            using (var fragmented = new InternalGatewayReceiveStateMachine())
            {
                InternalGatewayReceiveStatus first = fragmented.Append(
                    validFrame.AsSpan(0, 5),
                    static _ => true);
                AddCheck(checks, first == InternalGatewayReceiveStatus.NeedMoreData, "截断帧未进入等待状态。");
                rents += fragmented.RentCount;
                fragmented.Dispose();
                returns += fragmented.ReturnCount;
            }

            using (var negative = new InternalGatewayReceiveStateMachine())
            {
                Span<byte> prefix = stackalloc byte[4];
                BinaryPrimitives.WriteInt32LittleEndian(prefix, -1);
                InternalGatewayReceiveStatus status = negative.Append(prefix, static _ => true);
                AddCheck(checks, status == InternalGatewayReceiveStatus.InvalidLength, "负长度未触发协议错误。");
                AddCheck(checks, negative.IsFaulted, "负长度后状态机未锁定 fault。");
                rents += negative.RentCount;
                returns += negative.ReturnCount;
            }

            using (var tooLarge = new InternalGatewayReceiveStateMachine())
            {
                Span<byte> prefix = stackalloc byte[4];
                BinaryPrimitives.WriteInt32LittleEndian(
                    prefix,
                    InternalGatewayFrameCodec.MaximumPayloadLength + 1);
                InternalGatewayReceiveStatus status = tooLarge.Append(prefix, static _ => true);
                AddCheck(checks, status == InternalGatewayReceiveStatus.InvalidLength, "超大长度前缀未触发协议错误。");
                rents += tooLarge.RentCount;
                returns += tooLarge.ReturnCount;
            }

            using (var sticky = new InternalGatewayReceiveStateMachine())
            {
                byte[] invalidTail = new byte[4];
                BinaryPrimitives.WriteInt32LittleEndian(invalidTail, 0);
                byte[] input = new byte[validFrame.Length + invalidTail.Length];
                validFrame.CopyTo(input, 0);
                invalidTail.CopyTo(input, validFrame.Length);
                int handled = 0;
                InternalGatewayReceiveStatus status = sticky.Append(input, _ =>
                {
                    handled++;
                    return true;
                });
                AddCheck(
                    checks,
                    handled == 1 && status == InternalGatewayReceiveStatus.InvalidLength,
                    "粘包中的合法帧和恶意尾帧没有按顺序隔离。");
                rents += sticky.RentCount;
                returns += sticky.ReturnCount;
            }

            cancellationToken.ThrowIfCancellationRequested();
        }
        finally
        {
            manager.Stop();
        }

        int finalMessages = manager.PendingIngressMessages;
        long finalBytes = manager.PendingIngressBytes;
        AddFinalCleanupChecks(checks, finalMessages, finalBytes, leakedStates: 0);
        AddCheck(checks, rents == returns, "接收状态机池化租约未全部归还。");
        return Task.FromResult(new ScenarioSnapshot(
            Operations: accepted + rejected + 4,
            accepted,
            rejected,
            disconnected,
            peakMessages,
            peakBytes,
            finalMessages,
            finalBytes,
            LeakedConnectionStates: 0,
            rents,
            returns,
            checks.ToArray()));
    }

    private static async Task<ScenarioSnapshot> RunConnectionStormAsync(
        GatewayNetworkPressureOptions options,
        int trial,
        CancellationToken cancellationToken)
    {
        int capacity = checked(options.Connections * options.MessagesPerConnection + 16);
        GatewayFlowControlOptions flow = CreateFlowOptions(
            options,
            clientSendCapacity: capacity,
            outboundPerConnection: options.MessagesPerConnection + 1,
            outboundGlobalBytes: checked((long)capacity * options.PayloadBytes));
        long sent = 0;
        ValueTask<int> SendAsync(
            TSessionInfo _,
            ReadOnlyMemory<byte> payload,
            CancellationToken __)
        {
            Interlocked.Increment(ref sent);
            return ValueTask.FromResult(payload.Length);
        }

        var queue = new SendQueue(SendAsync, flow);
        TSessionInfo[] sessions = CreateSessions(options.Connections, trial * 200_000);
        long accepted = 0;
        long rejected = 0;
        int peakMessages = 0;
        long peakBytes = 0;
        string[] failures;
        try
        {
            byte[] payload = CreatePayload(options.PayloadBytes, options.Seed + trial);
            Parallel.For(0, sessions.Length, index =>
            {
                for (int message = 0; message < options.MessagesPerConnection; message++)
                {
                    if (queue.AddToQueue(sessions[index], payload))
                    {
                        Interlocked.Increment(ref accepted);
                    }
                    else
                    {
                        Interlocked.Increment(ref rejected);
                    }
                }
            });
            peakMessages = queue.GetQueueCount;
            peakBytes = queue.QueuedBytes;
            long expected = checked((long)options.Connections * options.MessagesPerConnection);
            await WaitUntilAsync(
                () => Interlocked.Read(ref sent) == expected && queue.GetQueueCount == 0,
                cancellationToken).ConfigureAwait(false);
            var checks = new List<string>();
            AddCheck(checks, accepted == expected && rejected == 0, "连接风暴期间出现丢失或拒绝。");
            AddCheck(checks, sent == expected, "连接风暴发送完成数与接受数不一致。");
            AddCheck(
                checks,
                sessions.All(static session => session.FlowControlDisconnected == 0),
                "连接风暴错误断开了健康连接。");
            failures = checks.ToArray();
        }
        finally
        {
            foreach (TSessionInfo session in sessions)
            {
                queue.CloseSession(session);
            }
            queue.Stop();
            await queue.ProcessSendQueue().ConfigureAwait(false);
        }

        int finalMessages = queue.GetQueueCount;
        long finalBytes = queue.QueuedBytes;
        int leakedStates = queue.ConnectionStateCount;
        var finalFailures = new List<string>(failures);
        AddFinalCleanupChecks(finalFailures, finalMessages, finalBytes, leakedStates);
        return new ScenarioSnapshot(
            Operations: accepted + rejected,
            accepted,
            rejected,
            Disconnected: 0,
            peakMessages,
            peakBytes,
            finalMessages,
            finalBytes,
            leakedStates,
            PoolRents: 0,
            PoolReturns: 0,
            finalFailures.ToArray());
    }

    private static async Task<ScenarioSnapshot> RunSendBacklogAsync(
        GatewayNetworkPressureOptions options,
        int trial,
        CancellationToken cancellationToken)
    {
        int perLimit = Math.Clamp(options.MessagesPerConnection, 2, 64);
        byte[] payload = CreatePayload(options.PayloadBytes, options.Seed + trial);
        long accepted = 0;
        long rejected = 0;
        long disconnected = 0;
        int peakMessages = 0;
        long peakBytes = 0;
        var checks = new List<string>();

        var perGate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        GatewayFlowControlOptions perFlow = CreateFlowOptions(
            options,
            clientSendCapacity: perLimit,
            outboundPerConnection: perLimit,
            outboundGlobalBytes: checked((long)perLimit * options.PayloadBytes));
        async ValueTask<int> PerSendAsync(
            TSessionInfo _,
            ReadOnlyMemory<byte> bytes,
            CancellationToken token)
        {
            await perGate.Task.WaitAsync(token).ConfigureAwait(false);
            return bytes.Length;
        }
        var perQueue = new SendQueue(PerSendAsync, perFlow);
        var perSession = new TSessionInfo { SessionId = trial * 300_000 + 1 };
        try
        {
            for (int index = 0; index < perLimit; index++)
            {
                if (perQueue.AddToQueue(perSession, payload))
                {
                    accepted++;
                }
            }
            peakMessages = perQueue.GetQueueCount;
            peakBytes = perQueue.QueuedBytes;
            if (!perQueue.AddToQueue(perSession, payload))
            {
                rejected++;
            }
            disconnected += perSession.FlowControlDisconnected;
            AddCheck(checks, peakMessages == perLimit, "每连接消息硬上限未被精确占满。");
            AddCheck(
                checks,
                peakBytes == checked((long)perLimit * options.PayloadBytes),
                "每连接字节硬上限与配置不一致。");
            AddCheck(checks, perSession.FlowControlDisconnected != 0, "每连接超限未断开目标连接。");
            await WaitUntilAsync(() => perQueue.GetQueueCount == 0, cancellationToken)
                .ConfigureAwait(false);
        }
        finally
        {
            perGate.TrySetResult(true);
            perQueue.CloseSession(perSession);
            perQueue.Stop();
            await perQueue.ProcessSendQueue().ConfigureAwait(false);
        }
        AddFinalCleanupChecks(
            checks,
            perQueue.GetQueueCount,
            perQueue.QueuedBytes,
            perQueue.ConnectionStateCount);

        int globalLimit = Math.Clamp(options.MessagesPerConnection, 4, 128);
        var globalGate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        GatewayFlowControlOptions globalFlow = CreateFlowOptions(
            options,
            clientSendCapacity: globalLimit,
            outboundPerConnection: globalLimit,
            outboundGlobalBytes: checked((long)globalLimit * options.PayloadBytes));
        async ValueTask<int> GlobalSendAsync(
            TSessionInfo _,
            ReadOnlyMemory<byte> bytes,
            CancellationToken token)
        {
            await globalGate.Task.WaitAsync(token).ConfigureAwait(false);
            return bytes.Length;
        }
        var globalQueue = new SendQueue(GlobalSendAsync, globalFlow);
        TSessionInfo[] globalSessions = CreateSessions(globalLimit + 1, trial * 300_000 + 100);
        try
        {
            for (int index = 0; index < globalLimit; index++)
            {
                if (globalQueue.AddToQueue(globalSessions[index], payload))
                {
                    accepted++;
                }
            }
            peakMessages = Math.Max(peakMessages, globalQueue.GetQueueCount);
            peakBytes = Math.Max(peakBytes, globalQueue.QueuedBytes);
            if (!globalQueue.AddToQueue(globalSessions[^1], payload))
            {
                rejected++;
            }
            disconnected += globalSessions[^1].FlowControlDisconnected;
            AddCheck(checks, globalQueue.GetQueueCount == globalLimit, "全局消息硬上限未保持精确占用。");
            AddCheck(
                checks,
                globalQueue.QueuedBytes == checked((long)globalLimit * options.PayloadBytes),
                "全局字节硬上限未保持精确占用。");
            AddCheck(
                checks,
                globalSessions.Take(globalLimit).All(static session => session.FlowControlDisconnected == 0),
                "全局超限错误断开了已占额度的连接。");
            globalGate.TrySetResult(true);
            await WaitUntilAsync(() => globalQueue.GetQueueCount == 0, cancellationToken)
                .ConfigureAwait(false);
        }
        finally
        {
            globalGate.TrySetResult(true);
            foreach (TSessionInfo session in globalSessions)
            {
                globalQueue.CloseSession(session);
            }
            globalQueue.Stop();
            await globalQueue.ProcessSendQueue().ConfigureAwait(false);
        }

        int finalMessages = perQueue.GetQueueCount + globalQueue.GetQueueCount;
        long finalBytes = perQueue.QueuedBytes + globalQueue.QueuedBytes;
        int leakedStates = perQueue.ConnectionStateCount + globalQueue.ConnectionStateCount;
        AddFinalCleanupChecks(checks, finalMessages, finalBytes, leakedStates);
        AddCheck(checks, rejected == 2 && disconnected == 2, "积压超限没有形成两次确定拒绝和定向断开。");
        return new ScenarioSnapshot(
            Operations: accepted + rejected,
            accepted,
            rejected,
            disconnected,
            peakMessages,
            peakBytes,
            finalMessages,
            finalBytes,
            leakedStates,
            PoolRents: 0,
            PoolReturns: 0,
            checks.ToArray());
    }

    private static async Task<ScenarioSnapshot> RunReconnectGenerationAsync(
        GatewayNetworkPressureOptions options,
        int trial,
        CancellationToken cancellationToken)
    {
        int messageCount = Math.Clamp(options.MessagesPerConnection, 2, 64);
        GatewayFlowControlOptions flow = CreateFlowOptions(
            options,
            clientSendCapacity: messageCount + 4,
            outboundPerConnection: messageCount + 2,
            outboundGlobalBytes: checked((long)(messageCount + 4) * options.PayloadBytes));
        var oldGate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        int sessionId = trial * 400_000 + 7;
        var oldSession = new TSessionInfo { SessionId = sessionId };
        var newSession = new TSessionInfo { SessionId = sessionId };
        long newSent = 0;
        async ValueTask<int> SendAsync(
            TSessionInfo session,
            ReadOnlyMemory<byte> bytes,
            CancellationToken token)
        {
            if (ReferenceEquals(session, oldSession))
            {
                await oldGate.Task.WaitAsync(token).ConfigureAwait(false);
            }
            else
            {
                Interlocked.Increment(ref newSent);
            }
            return bytes.Length;
        }

        var queue = new SendQueue(SendAsync, flow);
        long accepted = 0;
        int peakMessages = 0;
        long peakBytes = 0;
        var checks = new List<string>();
        try
        {
            byte[] payload = CreatePayload(options.PayloadBytes, options.Seed + trial);
            if (queue.AddToQueue(oldSession, payload))
            {
                accepted++;
            }
            for (int index = 0; index < messageCount; index++)
            {
                if (queue.AddToQueue(newSession, payload))
                {
                    accepted++;
                }
            }
            peakMessages = queue.GetQueueCount;
            peakBytes = queue.QueuedBytes;
            await WaitUntilAsync(() => Interlocked.Read(ref newSent) == messageCount, cancellationToken)
                .ConfigureAwait(false);
            AddCheck(checks, oldSession.SessionId == newSession.SessionId, "重连测试没有复用整数 SessionId。");
            AddCheck(
                checks,
                queue.PendingForConnection(oldSession) == 1
                    && queue.PendingForConnection(newSession) == 0,
                "旧代际积压污染了新代际队列。");

            queue.CloseSession(oldSession);
            await WaitUntilAsync(() => queue.GetQueueCount == 0, cancellationToken)
                .ConfigureAwait(false);
            AddCheck(checks, newSession.FlowControlDisconnected == 0, "关闭旧代际错误断开新代际。");
            if (queue.AddToQueue(newSession, payload))
            {
                accepted++;
            }
            await WaitUntilAsync(
                () => Interlocked.Read(ref newSent) == messageCount + 1,
                cancellationToken).ConfigureAwait(false);
            AddCheck(checks, queue.GetQueueCount == 0, "新代际在旧代际取消后无法继续发送。");
        }
        finally
        {
            oldGate.TrySetResult(true);
            queue.CloseSession(oldSession);
            queue.CloseSession(newSession);
            queue.Stop();
            await queue.ProcessSendQueue().ConfigureAwait(false);
        }

        int finalMessages = queue.GetQueueCount;
        long finalBytes = queue.QueuedBytes;
        int leakedStates = queue.ConnectionStateCount;
        AddFinalCleanupChecks(checks, finalMessages, finalBytes, leakedStates);
        return new ScenarioSnapshot(
            Operations: accepted + 1,
            accepted,
            Rejected: 0,
            Disconnected: oldSession.FlowControlDisconnected != 0 ? 1 : 0,
            peakMessages,
            peakBytes,
            finalMessages,
            finalBytes,
            leakedStates,
            PoolRents: 0,
            PoolReturns: 0,
            checks.ToArray());
    }

    private static GatewayFlowControlOptions CreateFlowOptions(
        GatewayNetworkPressureOptions options,
        int? clientSendCapacity = null,
        int? outboundPerConnection = null,
        long? outboundGlobalBytes = null)
    {
        int capacity = clientSendCapacity ?? Math.Max(128, options.MessagesPerConnection * 2);
        long globalBytes = outboundGlobalBytes
            ?? checked((long)capacity * Math.Max(256, options.PayloadBytes));
        return new GatewayFlowControlOptions
        {
            Enabled = true,
            IngressQueueCapacity = 128,
            IngressCommandsPerConnection = Math.Clamp(options.MessagesPerConnection, 2, 64),
            IngressMaxFrameBytes = Math.Max(256, options.PayloadBytes),
            ServerMessageQueueCapacity = 128,
            ClientSendQueueCapacity = capacity,
            OutboundMessagesPerConnection = outboundPerConnection
                ?? Math.Max(2, options.MessagesPerConnection),
            OutboundBytesPerConnection = globalBytes,
            OutboundGlobalBytes = globalBytes,
            OutboundMaxFrameBytes = Math.Max(256, options.PayloadBytes),
            BacklogTimeout = TimeSpan.Zero
        };
    }

    private static TSessionInfo[] CreateSessions(int count, int baseSessionId)
    {
        var sessions = new TSessionInfo[count];
        for (int index = 0; index < sessions.Length; index++)
        {
            sessions[index] = new TSessionInfo { SessionId = baseSessionId + index };
        }
        return sessions;
    }

    private static byte[] CreatePayload(int length, int seed)
    {
        var payload = new byte[length];
        var random = new Random(seed);
        random.NextBytes(payload);
        return payload;
    }

    private static byte[] CreateInternalFrame(ReadOnlySpan<byte> payload)
    {
        var frame = new byte[payload.Length + InternalGatewayFrameCodec.LengthPrefixSize];
        BinaryPrimitives.WriteInt32LittleEndian(frame, payload.Length);
        payload.CopyTo(frame.AsSpan(InternalGatewayFrameCodec.LengthPrefixSize));
        return frame;
    }

    private static async Task WaitUntilAsync(
        Func<bool> predicate,
        CancellationToken cancellationToken)
    {
        while (!predicate())
        {
            cancellationToken.ThrowIfCancellationRequested();
            await Task.Delay(1, cancellationToken).ConfigureAwait(false);
        }
    }

    private static void AddCheck(List<string> failures, bool condition, string failure)
    {
        if (!condition)
        {
            failures.Add(failure);
        }
    }

    private static void AddFinalCleanupChecks(
        List<string> failures,
        int finalMessages,
        long finalBytes,
        int leakedStates)
    {
        AddCheck(failures, finalMessages == 0, "场景结束后仍有排队消息。");
        AddCheck(failures, finalBytes == 0, "场景结束后仍有排队字节。");
        AddCheck(failures, leakedStates == 0, "场景结束后仍有连接队列状态。");
    }

    private static string ReadSourceRevision() =>
        typeof(GatewayNetworkPressureRunner).Assembly
            .GetCustomAttributes(typeof(AssemblyInformationalVersionAttribute), false)
            .OfType<AssemblyInformationalVersionAttribute>()
            .FirstOrDefault()?.InformationalVersion ?? "unknown";

    private sealed record ScenarioSnapshot(
        long Operations,
        long Accepted,
        long Rejected,
        long Disconnected,
        int PeakQueueMessages,
        long PeakQueueBytes,
        int FinalQueueMessages,
        long FinalQueueBytes,
        int LeakedConnectionStates,
        long PoolRents,
        long PoolReturns,
        string[] FailedChecks)
    {
        internal static ScenarioSnapshot Failed(string failure) => new(
            Operations: 0,
            Accepted: 0,
            Rejected: 0,
            Disconnected: 0,
            PeakQueueMessages: 0,
            PeakQueueBytes: 0,
            FinalQueueMessages: -1,
            FinalQueueBytes: -1,
            LeakedConnectionStates: -1,
            PoolRents: 0,
            PoolReturns: 0,
            FailedChecks: [failure]);

        internal GatewayNetworkPressureScenarioResult ToResult(
            string id,
            string name,
            int trial,
            double durationMilliseconds,
            bool completed,
            bool passed,
            string failureCategory) => new(
                id,
                name,
                trial,
                Operations,
                Accepted,
                Rejected,
                Disconnected,
                PeakQueueMessages,
                PeakQueueBytes,
                FinalQueueMessages,
                FinalQueueBytes,
                LeakedConnectionStates,
                PoolRents,
                PoolReturns,
                durationMilliseconds,
                StateHash: CalculateHash(),
                Completed: completed,
                Passed: passed,
                FailureCategory: failureCategory,
                FailedChecks: FailedChecks);

        private ulong CalculateHash()
        {
            const ulong offset = 14695981039346656037UL;
            const ulong prime = 1099511628211UL;
            ulong hash = offset;
            long[] values =
            [
                Operations,
                Accepted,
                Rejected,
                Disconnected,
                FinalQueueMessages,
                FinalQueueBytes,
                LeakedConnectionStates,
                PoolRents,
                PoolReturns,
                FailedChecks.Length
            ];
            foreach (long value in values)
            {
                hash ^= unchecked((ulong)value);
                hash *= prime;
            }
            return hash;
        }
    }
}
