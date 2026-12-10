using System;
using SystemModule;
using SystemModule.Packages;

namespace GameSvr.Transport
{
    /// <summary>
    /// 生成 GameSvr 内部输出 envelope；默认完整进入 TCP，legacy 回滚模式只发送 prefix 后的 payload。
    /// </summary>
    internal static class GateOutputEnvelope
    {
        internal const int LengthPrefixSize = InternalGatewayFrameCodec.LengthPrefixSize;

        internal static byte[] Create(
            PacketHeader header,
            ClientPacket clientPacket,
            ReadOnlySpan<byte> payload)
        {
            if (header == null)
            {
                throw new ArgumentNullException(nameof(header));
            }

            int packetLength = clientPacket == null ? 0 : ClientPacket.PackSize;
            int actualFrameLength = checked(PacketHeader.PacketSize + packetLength + payload.Length);
            int declaredFrameLength = checked(PacketHeader.PacketSize + Math.Abs(header.PackLength));
            if (actualFrameLength != declaredFrameLength)
            {
                throw new ArgumentException("内部输出 frame 声明长度与实际 payload 不一致。", nameof(payload));
            }

            int envelopeLength = checked(LengthPrefixSize + actualFrameLength);
            var envelope = new byte[envelopeLength];

            InternalGatewayFrameCodec.WriteLengthPrefix(envelope, declaredFrameLength);

            int offset = LengthPrefixSize;
            header.Write(envelope.AsSpan(offset, PacketHeader.PacketSize));
            offset += PacketHeader.PacketSize;
            if (clientPacket != null)
            {
                clientPacket.Write(envelope.AsSpan(offset, ClientPacket.PackSize));
                offset += ClientPacket.PackSize;
            }

            payload.CopyTo(envelope.AsSpan(offset));
            return envelope;
        }
    }
}
