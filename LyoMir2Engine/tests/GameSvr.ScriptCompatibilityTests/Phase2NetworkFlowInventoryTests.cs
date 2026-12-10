using System.Text.Json;
using GameGate;
using GameSvr.Simulation;
using SystemModule;
using GameSvr.Transport;
using SystemModule.Packages;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class Phase2NetworkFlowInventoryTests
{
    [Fact]
    public void InventoryIsCompleteUniqueAndAnchoredToCurrentProductionSources()
    {
        using JsonDocument document = LoadInventory();
        JsonElement root = document.RootElement;

        Assert.Equal(10, root.GetProperty("schemaVersion").GetInt32());
        Assert.Equal("2026-07-15", root.GetProperty("capturedOn").GetString());
        Assert.True(root.GetProperty("complete").GetBoolean());
        Assert.Equal("GameGate", root.GetProperty("scope").GetProperty("gateway").GetString());

        AssertAnchoredEntries(root.GetProperty("wireContracts"), 3);
        AssertAnchoredEntries(root.GetProperty("hops"), 17);
        AssertCopySites(root.GetProperty("copySites"), 17);
        AssertAnchoredEntries(root.GetProperty("lifecycle"), 5);
        AssertUniqueIds(root.GetProperty("threadBoundaries"), 10);
        AssertUniqueIds(root.GetProperty("knownGaps"), 1);

        JsonElement framing = root.GetProperty("internalFraming");
        Assert.Equal("LYOMIR2_INTERNAL_GATEWAY_FRAMING", framing.GetProperty("featureFlag").GetString());
        Assert.Equal("length-prefixed", framing.GetProperty("defaultMode").GetString());
        Assert.Equal(4, framing.GetProperty("lengthPrefixBytes").GetInt32());
        Assert.Equal(PacketHeader.PacketSize, framing.GetProperty("minimumPayloadBytes").GetInt32());
        Assert.Equal(InternalGatewayFrameCodec.MaximumPayloadLength, framing.GetProperty("maximumPayloadBytes").GetInt32());
        Assert.True(framing.GetProperty("ownedWriterResult").GetBoolean());
        Assert.True(framing.GetProperty("borrowedReaderPayload").GetBoolean());

        JsonElement transport = root.GetProperty("clientSocketTransport");
        Assert.Equal("LYOMIR2_CLIENT_SOCKET_TRANSPORT", transport.GetProperty("featureFlag").GetString());
        Assert.Equal("socket-async-event-args", transport.GetProperty("defaultMode").GetString());
        Assert.True(transport.GetProperty("modeFixedAtConstruction").GetBoolean());
        Assert.Equal(1024, transport.GetProperty("maximumPendingSendCount").GetInt32());
        Assert.Equal(16 * 1024 * 1024, transport.GetProperty("maximumPendingSendBytes").GetInt32());
        Assert.Equal(
            new[] { "apm", "legacy", "0", "false", "off" },
            transport.GetProperty("rollbackValues").EnumerateArray()
                .Select(static value => value.GetString())
                .ToArray());

        JsonElement receive = root.GetProperty("receiveStateMachine");
        Assert.Equal("length-prefixed", receive.GetProperty("defaultFraming").GetString());
        Assert.Equal("borrowed-span", receive.GetProperty("completeFrameOwnership").GetString());
        Assert.Equal("array-pool-lease", receive.GetProperty("fragmentOwnership").GetString());
        Assert.Equal(
            InternalGatewayReceiveStateMachine.MaximumBufferedBytes,
            receive.GetProperty("maximumBufferedBytes").GetInt32());
        Assert.Equal("fault-and-disconnect", receive.GetProperty("invalidLengthAction").GetString());
        Assert.Equal("fault-and-disconnect", receive.GetProperty("invalidPayloadAction").GetString());
        Assert.Equal(6, receive.GetProperty("metrics").GetArrayLength());

        JsonElement parser = root.GetProperty("logicalPacketParser");
        Assert.Equal("borrowed-read-only-span", parser.GetProperty("defaultInput").GetString());
        Assert.Equal("readonly-value-type", parser.GetProperty("headerRepresentation").GetString());
        Assert.Equal(
            "validate-entire-payload-before-dispatch",
            parser.GetProperty("validationOrder").GetString());
        Assert.False(parser.GetProperty("perPacketTemporaryArrays").GetBoolean());
        Assert.Equal(
            "cleared-array-pool-lease",
            parser.GetProperty("asynchronousBodyOwnership").GetString());
        Assert.Equal(
            InternalGatewayFrameCodec.MaximumPayloadLength - PacketHeader.PacketSize,
            parser.GetProperty("maximumPooledBodyBytes").GetInt32());
        Assert.Equal(4, parser.GetProperty("metrics").GetArrayLength());

        JsonElement sharedBroadcast = root.GetProperty("sharedBroadcastPayload");
        Assert.Equal("LYOMIR2_BROADCAST_BATCHING", sharedBroadcast.GetProperty("featureFlag").GetString());
        Assert.Equal("shared-readonly-scatter-gather", sharedBroadcast.GetProperty("defaultMode").GetString());
        Assert.Equal(SharedGateSendBatch.MaximumSocketSegments, sharedBroadcast.GetProperty("maximumSocketSegments").GetInt32());
        Assert.Equal(8, sharedBroadcast.GetProperty("maximumHeaderBodyPairsPerAlignedWindow").GetInt32());
        Assert.Contains("inside any segment", sharedBroadcast.GetProperty("partialSendWindow").GetString(), StringComparison.Ordinal);
        Assert.Equal(0, sharedBroadcast.GetProperty("perRecipientBodyCopiesInGameSvrBatch").GetInt32());
        Assert.Equal(sizeof(int), sharedBroadcast.GetProperty("lengthPrefixBytes").GetInt32());
        Assert.Contains("real vector send", sharedBroadcast.GetProperty("terminalDisposal").GetString(), StringComparison.Ordinal);

        JsonElement outputCoalescing = root.GetProperty("outputCoalescing");
        Assert.Equal("LYOMIR2_OUTPUT_COALESCING", outputCoalescing.GetProperty("featureFlag").GetString());
        Assert.Equal(
            WorldOutputCoalescingFeature.DefaultHighWatermarkPercent,
            outputCoalescing.GetProperty("defaultHighWatermarkPercent").GetInt32());
        Assert.Equal(5, outputCoalescing.GetProperty("coalescableMessageTypes").GetArrayLength());
        Assert.Equal(5, outputCoalescing.GetProperty("coalesceKeyFields").GetArrayLength());
        Assert.Equal(3, outputCoalescing.GetProperty("independentFamilies").GetArrayLength());
        Assert.Contains(
            "never coalesce or overwrite",
            outputCoalescing.GetProperty("unlistedMessagePolicy").GetString(),
            StringComparison.Ordinal);
        Assert.Contains(
            "existing synchronous fallback",
            outputCoalescing.GetProperty("criticalAdmission").GetString(),
            StringComparison.Ordinal);
        Assert.Contains(
            "final client wire",
            outputCoalescing.GetProperty("excludedFutureWork").GetString(),
            StringComparison.Ordinal);
        Assert.Equal(4, outputCoalescing.GetProperty("metrics").GetArrayLength());

        JsonElement flowControl = root.GetProperty("gatewayFlowControl");
        Assert.Equal("LYOMIR2_GATEWAY_FLOW_CONTROL", flowControl.GetProperty("featureFlag").GetString());
        Assert.Equal("bounded-per-connection-backpressure", flowControl.GetProperty("defaultMode").GetString());
        Assert.Equal(
            new[] { "0", "false", "off" },
            flowControl.GetProperty("rollbackValues").EnumerateArray()
                .Select(static value => value.GetString())
                .ToArray());
        Assert.Contains("global hard capacities", flowControl.GetProperty("rollbackSafety").GetString(), StringComparison.Ordinal);
        Assert.Equal("LYOMIR2_GATEWAY_INGRESS_CAPACITY", flowControl.GetProperty("ingressCapacityEnvironment").GetString());
        Assert.Equal(GatewayFlowControlOptions.DefaultIngressQueueCapacity, flowControl.GetProperty("defaultIngressCapacity").GetInt32());
        Assert.Equal("LYOMIR2_GATEWAY_INGRESS_PER_CONNECTION", flowControl.GetProperty("ingressPerConnectionEnvironment").GetString());
        Assert.Equal(GatewayFlowControlOptions.DefaultIngressCommandsPerConnection, flowControl.GetProperty("defaultIngressPerConnection").GetInt32());
        Assert.Equal("LYOMIR2_GATEWAY_INGRESS_MAX_FRAME_BYTES", flowControl.GetProperty("ingressMaxFrameBytesEnvironment").GetString());
        Assert.Equal(GatewayFlowControlOptions.DefaultIngressMaxFrameBytes, flowControl.GetProperty("defaultIngressMaxFrameBytes").GetInt32());
        Assert.Equal("LYOMIR2_GATEWAY_SERVER_MESSAGE_CAPACITY", flowControl.GetProperty("serverMessageCapacityEnvironment").GetString());
        Assert.Equal(GatewayFlowControlOptions.DefaultServerMessageQueueCapacity, flowControl.GetProperty("defaultServerMessageCapacity").GetInt32());
        Assert.Equal("LYOMIR2_GATEWAY_CLIENT_SEND_CAPACITY", flowControl.GetProperty("clientSendCapacityEnvironment").GetString());
        Assert.Equal(GatewayFlowControlOptions.DefaultClientSendQueueCapacity, flowControl.GetProperty("defaultClientSendCapacity").GetInt32());
        Assert.Equal("LYOMIR2_GATEWAY_OUTBOUND_PER_CONNECTION_MESSAGES", flowControl.GetProperty("outboundPerConnectionMessagesEnvironment").GetString());
        Assert.Equal(GatewayFlowControlOptions.DefaultOutboundMessagesPerConnection, flowControl.GetProperty("defaultOutboundPerConnectionMessages").GetInt32());
        Assert.Equal("LYOMIR2_GATEWAY_OUTBOUND_PER_CONNECTION_BYTES", flowControl.GetProperty("outboundPerConnectionBytesEnvironment").GetString());
        Assert.Equal(GatewayFlowControlOptions.DefaultOutboundBytesPerConnection, flowControl.GetProperty("defaultOutboundPerConnectionBytes").GetInt64());
        Assert.Equal("LYOMIR2_GATEWAY_OUTBOUND_GLOBAL_BYTES", flowControl.GetProperty("outboundGlobalBytesEnvironment").GetString());
        Assert.Equal(GatewayFlowControlOptions.DefaultOutboundGlobalBytes, flowControl.GetProperty("defaultOutboundGlobalBytes").GetInt64());
        Assert.Equal("LYOMIR2_GATEWAY_OUTBOUND_MAX_FRAME_BYTES", flowControl.GetProperty("outboundMaxFrameBytesEnvironment").GetString());
        Assert.Equal(InternalGatewayFrameCodec.MaximumPayloadLength + 64, flowControl.GetProperty("defaultOutboundMaxFrameBytes").GetInt32());
        Assert.Equal("LYOMIR2_GATEWAY_BACKLOG_MILLISECONDS", flowControl.GetProperty("backlogMillisecondsEnvironment").GetString());
        Assert.Equal(GatewayFlowControlOptions.DefaultBacklogMilliseconds, flowControl.GetProperty("defaultBacklogMilliseconds").GetInt32());
        Assert.Equal("disconnect-target-connection-without-silent-drop", flowControl.GetProperty("overloadAction").GetString());
        Assert.Equal("TSessionInfo reference", flowControl.GetProperty("generationIdentity").GetString());
        Assert.Equal("per-connection-single-consumer-async-partial-send-loop", flowControl.GetProperty("clientSendModel").GetString());
        Assert.Equal("oldest queued frame", flowControl.GetProperty("backlogAgeSource").GetString());
        Assert.Equal(12, flowControl.GetProperty("metrics").GetArrayLength());

        JsonElement isolation = root.GetProperty("networkThreadIsolation");
        Assert.Equal("copy-and-enqueue-only", isolation.GetProperty("callbackPolicy").GetString());
        Assert.Equal("GameGateReceiveQueue<GateService>", isolation.GetProperty("receiveQueue").GetString());
        Assert.Equal(GameGateReceiveQueueOptions.CapacityEnvironmentVariable, isolation.GetProperty("capacityEnvironment").GetString());
        Assert.Equal(GameGateReceiveQueue<GateService>.DefaultCapacity, isolation.GetProperty("defaultQueueCapacity").GetInt32());
        Assert.Equal(GameGateReceiveQueueOptions.MaximumQueuedBytesEnvironmentVariable, isolation.GetProperty("maximumQueuedBytesEnvironment").GetString());
        Assert.Equal(GameGateReceiveQueue<GateService>.DefaultMaximumQueuedBytes, isolation.GetProperty("maximumQueuedBytes").GetInt64());
        Assert.Equal(GameGateReceiveQueue<GateService>.MaximumChunkBytes, isolation.GetProperty("maximumChunkBytes").GetInt32());
        Assert.Equal("GateService reference", isolation.GetProperty("generationIdentity").GetString());
        Assert.Contains("regardless", isolation.GetProperty("worldInputPolicy").GetString(), StringComparison.Ordinal);
        Assert.Contains("drain every remaining lease", isolation.GetProperty("shutdownPolicy").GetString(), StringComparison.Ordinal);
        Assert.Equal(6, isolation.GetProperty("metrics").GetArrayLength());

        string[] directions = root.GetProperty("hops").EnumerateArray()
            .Select(entry => entry.GetProperty("direction").GetString() ?? string.Empty)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(static value => value, StringComparer.Ordinal)
            .ToArray();
        Assert.Equal(new[] { "inbound", "outbound" }, directions);

        string[] copyStatuses = root.GetProperty("copySites").EnumerateArray()
            .Select(entry => entry.GetProperty("status").GetString() ?? string.Empty)
            .ToArray();
        Assert.Equal(7, copyStatuses.Count(status => status == "retained"));
        Assert.Equal(4, copyStatuses.Count(status => status == "optimized"));
        Assert.Equal(6, copyStatuses.Count(status => status == "removed"));

        JsonElement removedBodyCopy = Find(root.GetProperty("copySites"), "CP-OUT-02");
        Assert.Equal("removed", removedBodyCopy.GetProperty("status").GetString());
        Assert.Equal("output.Payload.Body.CopyTo", removedBodyCopy.GetProperty("removedAnchor").GetString());
    }

    [Fact]
    public void InventoryDistinguishesBoundedCurrentPathsFromKnownLegacyGaps()
    {
        using JsonDocument document = LoadInventory();
        JsonElement root = document.RootElement;

        Assert.False(Find(root.GetProperty("wireContracts"), "WIRE-01")
            .GetProperty("onWireLengthPrefix").GetBoolean());
        Assert.True(Find(root.GetProperty("wireContracts"), "WIRE-02")
            .GetProperty("onWireLengthPrefix").GetBoolean());
        JsonElement outputEnvelope = Find(root.GetProperty("wireContracts"), "WIRE-03");
        Assert.True(outputEnvelope.GetProperty("onWireLengthPrefix").GetBoolean());
        Assert.False(outputEnvelope.GetProperty("prefixConsumedBeforeSocket").GetBoolean());
        Assert.True(outputEnvelope.GetProperty("legacyPrefixConsumedBeforeSocket").GetBoolean());

        Assert.True(Find(root.GetProperty("hops"), "IN-02").GetProperty("bounded").GetBoolean());
        Assert.True(Find(root.GetProperty("hops"), "IN-03").GetProperty("bounded").GetBoolean());
        Assert.True(Find(root.GetProperty("hops"), "IN-05").GetProperty("bounded").GetBoolean());
        Assert.True(Find(root.GetProperty("hops"), "IN-07").GetProperty("bounded").GetBoolean());
        Assert.True(Find(root.GetProperty("hops"), "IN-08").GetProperty("bounded").GetBoolean());
        Assert.True(Find(root.GetProperty("hops"), "OUT-04").GetProperty("bounded").GetBoolean());
        Assert.True(Find(root.GetProperty("hops"), "OUT-05").GetProperty("bounded").GetBoolean());
        Assert.True(Find(root.GetProperty("hops"), "OUT-06").GetProperty("bounded").GetBoolean());
        Assert.True(Find(root.GetProperty("hops"), "OUT-07").GetProperty("bounded").GetBoolean());
        Assert.True(Find(root.GetProperty("hops"), "OUT-08").GetProperty("bounded").GetBoolean());
        foreach (string id in new[] { "TS-01", "TS-03", "TS-07", "TS-08", "TS-09", "TS-10" })
        {
            Assert.True(Find(root.GetProperty("threadBoundaries"), id).GetProperty("bounded").GetBoolean());
        }
        Assert.False(Find(root.GetProperty("threadBoundaries"), "TS-04")
            .GetProperty("isThreadSwitch").GetBoolean());

        string[] gaps = root.GetProperty("knownGaps").EnumerateArray()
            .Select(entry => entry.GetProperty("description").GetString() ?? string.Empty)
            .ToArray();
        Assert.DoesNotContain(gaps, gap => gap.Contains("BeginReceive", StringComparison.Ordinal));
        Assert.DoesNotContain(gaps, gap => gap.Contains("socket callback", StringComparison.Ordinal));
        Assert.DoesNotContain(gaps, gap => gap.Contains("world command buffers", StringComparison.Ordinal));
        Assert.DoesNotContain(gaps, gap => gap.Contains("not an on-wire frame prefix", StringComparison.Ordinal));
        Assert.DoesNotContain(gaps, gap => gap.Contains("cross-callback fragments", StringComparison.Ordinal));
        Assert.DoesNotContain(gaps, gap => gap.Contains("unbounded", StringComparison.Ordinal));
        Assert.DoesNotContain(gaps, gap => gap.Contains("synchronous Socket.Send", StringComparison.Ordinal));
        Assert.Contains(gaps, gap => gap.Contains("one client wire byte array per recipient", StringComparison.Ordinal));
        Assert.Contains(gaps, gap => gap.Contains("no longer copies the canonical broadcast body per observer", StringComparison.Ordinal));
    }

    [Fact]
    public void DiagramCoversEveryInventoryIdWithoutClaimingFutureMigration()
    {
        using JsonDocument document = LoadInventory();
        JsonElement root = document.RootElement;
        string report = Read("tests", "Performance", "Baselines", "phase2-network-flow-inventory-20260714.md");

        Assert.Contains("```mermaid", report, StringComparison.Ordinal);
        Assert.Contains("现状图，不是目标架构", report, StringComparison.Ordinal);
        Assert.Contains("未完成边界", report, StringComparison.Ordinal);
        foreach (string collection in new[]
        {
            "wireContracts",
            "hops",
            "copySites",
            "threadBoundaries",
            "lifecycle",
            "knownGaps"
        })
        {
            foreach (JsonElement entry in root.GetProperty(collection).EnumerateArray())
            {
                string id = entry.GetProperty("id").GetString() ?? string.Empty;
                Assert.Contains($"`{id}`", report, StringComparison.Ordinal);
            }
        }

        Assert.Contains("不声明“所有网络迁移已完成”或“零复制已完成”", report, StringComparison.Ordinal);
        Assert.Equal(1, report.Split("所有网络迁移已完成", StringSplitOptions.None).Length - 1);
        Assert.Equal(1, report.Split("零复制已完成", StringSplitOptions.None).Length - 1);
    }

    private static void AssertAnchoredEntries(JsonElement entries, int expectedCount)
    {
        Assert.Equal(expectedCount, entries.GetArrayLength());
        AssertUniqueIds(entries, expectedCount);
        foreach (JsonElement entry in entries.EnumerateArray())
        {
            string source = entry.GetProperty("source").GetString() ?? string.Empty;
            string anchor = entry.GetProperty("anchor").GetString() ?? string.Empty;
            Assert.False(string.IsNullOrWhiteSpace(source));
            Assert.False(string.IsNullOrWhiteSpace(anchor));

            string absolutePath = RepositoryPath(source.Split('/'));
            Assert.True(File.Exists(absolutePath), source);
            Assert.Contains(anchor, File.ReadAllText(absolutePath), StringComparison.Ordinal);
        }
    }

    private static void AssertCopySites(JsonElement entries, int expectedCount)
    {
        AssertAnchoredEntries(entries, expectedCount);
        foreach (JsonElement entry in entries.EnumerateArray())
        {
            string status = entry.GetProperty("status").GetString() ?? string.Empty;
            string reason = entry.GetProperty("reason").GetString() ?? string.Empty;
            Assert.Contains(status, new[] { "removed", "optimized", "retained" });
            Assert.False(string.IsNullOrWhiteSpace(reason));

            if (entry.TryGetProperty("removedAnchor", out JsonElement removedAnchorElement))
            {
                string source = entry.GetProperty("source").GetString() ?? string.Empty;
                string removedAnchor = removedAnchorElement.GetString() ?? string.Empty;
                Assert.False(string.IsNullOrWhiteSpace(removedAnchor));
                Assert.DoesNotContain(
                    removedAnchor,
                    File.ReadAllText(RepositoryPath(source.Split('/'))),
                    StringComparison.Ordinal);
            }
        }
    }

    private static void AssertUniqueIds(JsonElement entries, int expectedCount)
    {
        string[] ids = entries.EnumerateArray()
            .Select(entry => entry.GetProperty("id").GetString() ?? string.Empty)
            .ToArray();
        Assert.Equal(expectedCount, ids.Length);
        Assert.DoesNotContain(ids, string.IsNullOrWhiteSpace);
        Assert.Equal(expectedCount, ids.Distinct(StringComparer.Ordinal).Count());
    }

    private static JsonElement Find(JsonElement entries, string id) => entries
        .EnumerateArray()
        .Single(entry => entry.GetProperty("id").GetString() == id);

    private static JsonDocument LoadInventory() => JsonDocument.Parse(Read(
        "docs", "Architecture",
        "Inventories",
        "GameClientGateGameSvrNetworkFlow.json"));

    private static string Read(params string[] segments) => File.ReadAllText(RepositoryPath(segments));

    private static string RepositoryPath(params string[] segments) =>
        Path.Combine(new[] { FindRepositoryRoot() }.Concat(segments).ToArray());

    private static string FindRepositoryRoot()
    {
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("Unable to locate the repository root.");
    }
}
