using System;
using GameSvr.Transport;
using SystemModule.Packages;

namespace GameGate;

internal sealed record GatewayFlowControlOptions
{
    internal const int DefaultIngressQueueCapacity = 8_192;
    internal const int DefaultIngressCommandsPerConnection = 64;
    internal const int DefaultIngressMaxFrameBytes = 10_240;
    internal const int DefaultServerMessageQueueCapacity = 32_768;
    internal const int DefaultClientSendQueueCapacity = 32_768;
    internal const int DefaultOutboundMessagesPerConnection = 256;
    internal const long DefaultOutboundBytesPerConnection = 8L * 1024 * 1024;
    internal const long DefaultOutboundGlobalBytes = 64L * 1024 * 1024;
    internal const int DefaultBacklogMilliseconds = 5_000;

    private static readonly Lazy<GatewayFlowControlOptions> CurrentOptions =
        new(CreateFromEnvironment);

    internal static GatewayFlowControlOptions Current => CurrentOptions.Value;

    internal bool Enabled { get; init; } = true;

    internal int IngressQueueCapacity { get; init; } = DefaultIngressQueueCapacity;

    internal int IngressCommandsPerConnection { get; init; } =
        DefaultIngressCommandsPerConnection;

    internal int IngressMaxFrameBytes { get; init; } = DefaultIngressMaxFrameBytes;

    internal int ServerMessageQueueCapacity { get; init; } =
        DefaultServerMessageQueueCapacity;

    internal int ClientSendQueueCapacity { get; init; } =
        DefaultClientSendQueueCapacity;

    internal int OutboundMessagesPerConnection { get; init; } =
        DefaultOutboundMessagesPerConnection;

    internal long OutboundBytesPerConnection { get; init; } =
        DefaultOutboundBytesPerConnection;

    internal long OutboundGlobalBytes { get; init; } = DefaultOutboundGlobalBytes;

    internal int OutboundMaxFrameBytes { get; init; } =
        InternalGatewayFrameCodec.MaximumPayloadLength + 64;

    internal TimeSpan BacklogTimeout { get; init; } =
        TimeSpan.FromMilliseconds(DefaultBacklogMilliseconds);

    internal int EffectiveIngressCommandsPerConnection =>
        Enabled ? IngressCommandsPerConnection : IngressQueueCapacity;

    internal int EffectiveOutboundMessagesPerConnection(int globalCapacity) =>
        Enabled ? OutboundMessagesPerConnection : globalCapacity;

    internal long EffectiveOutboundBytesPerConnection =>
        Enabled ? OutboundBytesPerConnection : OutboundGlobalBytes;

    internal bool IsBacklogTimeoutEnabled => Enabled && BacklogTimeout > TimeSpan.Zero;

    private static GatewayFlowControlOptions CreateFromEnvironment()
    {
        int outboundMaximum = InternalGatewayFrameCodec.MaximumPayloadLength + 64;
        return new GatewayFlowControlOptions
        {
            Enabled = ReadEnabled("LYOMIR2_GATEWAY_FLOW_CONTROL", defaultValue: true),
            IngressQueueCapacity = ReadInt(
                "LYOMIR2_GATEWAY_INGRESS_CAPACITY",
                DefaultIngressQueueCapacity,
                128,
                1_048_576),
            IngressCommandsPerConnection = ReadInt(
                "LYOMIR2_GATEWAY_INGRESS_PER_CONNECTION",
                DefaultIngressCommandsPerConnection,
                1,
                65_536),
            IngressMaxFrameBytes = ReadInt(
                "LYOMIR2_GATEWAY_INGRESS_MAX_FRAME_BYTES",
                DefaultIngressMaxFrameBytes,
                256,
                InternalGatewayFrameCodec.MaximumPayloadLength),
            ServerMessageQueueCapacity = ReadInt(
                "LYOMIR2_GATEWAY_SERVER_MESSAGE_CAPACITY",
                DefaultServerMessageQueueCapacity,
                128,
                1_048_576),
            ClientSendQueueCapacity = ReadInt(
                "LYOMIR2_GATEWAY_CLIENT_SEND_CAPACITY",
                DefaultClientSendQueueCapacity,
                128,
                1_048_576),
            OutboundMessagesPerConnection = ReadInt(
                "LYOMIR2_GATEWAY_OUTBOUND_PER_CONNECTION_MESSAGES",
                DefaultOutboundMessagesPerConnection,
                1,
                65_536),
            OutboundBytesPerConnection = ReadLong(
                "LYOMIR2_GATEWAY_OUTBOUND_PER_CONNECTION_BYTES",
                DefaultOutboundBytesPerConnection,
                outboundMaximum,
                1024L * 1024 * 1024),
            OutboundGlobalBytes = ReadLong(
                "LYOMIR2_GATEWAY_OUTBOUND_GLOBAL_BYTES",
                DefaultOutboundGlobalBytes,
                outboundMaximum,
                8L * 1024 * 1024 * 1024),
            OutboundMaxFrameBytes = ReadInt(
                "LYOMIR2_GATEWAY_OUTBOUND_MAX_FRAME_BYTES",
                outboundMaximum,
                256,
                outboundMaximum),
            BacklogTimeout = TimeSpan.FromMilliseconds(ReadInt(
                "LYOMIR2_GATEWAY_BACKLOG_MILLISECONDS",
                DefaultBacklogMilliseconds,
                100,
                60_000))
        };
    }

    private static bool ReadEnabled(string name, bool defaultValue)
    {
        string value = Environment.GetEnvironmentVariable(name);
        if (string.IsNullOrWhiteSpace(value))
        {
            return defaultValue;
        }

        return !string.Equals(value, "0", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(value, "false", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(value, "off", StringComparison.OrdinalIgnoreCase);
    }

    private static int ReadInt(string name, int defaultValue, int minimum, int maximum)
    {
        string value = Environment.GetEnvironmentVariable(name);
        return int.TryParse(value, out int parsed)
            ? Math.Clamp(parsed, minimum, maximum)
            : defaultValue;
    }

    private static long ReadLong(string name, long defaultValue, long minimum, long maximum)
    {
        string value = Environment.GetEnvironmentVariable(name);
        return long.TryParse(value, out long parsed)
            ? Math.Clamp(parsed, minimum, maximum)
            : defaultValue;
    }
}
