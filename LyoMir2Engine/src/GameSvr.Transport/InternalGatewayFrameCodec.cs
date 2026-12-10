using System;
using System.Buffers.Binary;
using SystemModule.Packages;

namespace GameSvr.Transport
{
    public enum InternalGatewayFramingMode
    {
        LengthPrefixed,
        Legacy
    }

    public enum InternalGatewayFrameReadStatus
    {
        Complete,
        NeedMoreData,
        InvalidLength
    }

    public static class InternalGatewayFramingFeature
    {
        public const string EnvironmentVariable = "LYOMIR2_INTERNAL_GATEWAY_FRAMING";

        public static InternalGatewayFramingMode CurrentMode =>
            Parse(Environment.GetEnvironmentVariable(EnvironmentVariable));

        public static InternalGatewayFramingMode Parse(string value)
        {
            string normalized = value?.Trim().ToLowerInvariant() ?? string.Empty;
            return normalized == "legacy"
                || normalized == "0"
                || normalized == "false"
                || normalized == "off"
                    ? InternalGatewayFramingMode.Legacy
                    : InternalGatewayFramingMode.LengthPrefixed;
        }
    }

    /// <summary>
    /// GameGate 与 GameSvr 的内部传输 frame。返回数组归调用方所有；解析 payload 仅在输入 Span 生命周期内借用。
    /// </summary>
    public static class InternalGatewayFrameCodec
    {
        public const int LengthPrefixSize = sizeof(int);
        public const int MinimumPayloadLength = PacketHeader.PacketSize;
        public const int MaximumPayloadLength = 4 * 1024 * 1024;

        public static byte[] CreateOwnedFrame(ReadOnlySpan<byte> payload)
        {
            ValidatePayloadLength(payload.Length);
            var frame = new byte[checked(LengthPrefixSize + payload.Length)];
            WriteLengthPrefix(frame, payload.Length);
            payload.CopyTo(frame.AsSpan(LengthPrefixSize));
            return frame;
        }

        public static void WriteLengthPrefix(Span<byte> destination, int payloadLength)
        {
            ValidatePayloadLength(payloadLength);
            if (destination.Length < LengthPrefixSize)
            {
                throw new ArgumentException("内部网关 frame 长度前缀目标缓冲区不足。", nameof(destination));
            }

            BinaryPrimitives.WriteInt32LittleEndian(destination, payloadLength);
        }

        public static InternalGatewayFrameReadStatus TryReadFrame(
            ReadOnlySpan<byte> source,
            out ReadOnlySpan<byte> payload,
            out int consumedLength)
        {
            payload = default;
            consumedLength = 0;
            if (source.Length < LengthPrefixSize)
            {
                return InternalGatewayFrameReadStatus.NeedMoreData;
            }

            int payloadLength = BinaryPrimitives.ReadInt32LittleEndian(source);
            if (payloadLength < MinimumPayloadLength || payloadLength > MaximumPayloadLength)
            {
                return InternalGatewayFrameReadStatus.InvalidLength;
            }

            int frameLength = checked(LengthPrefixSize + payloadLength);
            if (source.Length < frameLength)
            {
                return InternalGatewayFrameReadStatus.NeedMoreData;
            }

            payload = source.Slice(LengthPrefixSize, payloadLength);
            consumedLength = frameLength;
            return InternalGatewayFrameReadStatus.Complete;
        }

        public static void ValidatePayloadLength(int payloadLength)
        {
            if (payloadLength < MinimumPayloadLength || payloadLength > MaximumPayloadLength)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(payloadLength),
                    payloadLength,
                    $"内部网关 frame payload 必须位于 {MinimumPayloadLength}..{MaximumPayloadLength} 字节。");
            }
        }
    }
}
