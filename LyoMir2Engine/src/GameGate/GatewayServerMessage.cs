using System;
using System.Threading;

namespace GameGate
{
    internal sealed class GatewayServerMessage : IDisposable
    {
        private SessionManager _owner;
        private byte[] _buffer;
        private readonly int _payloadLength;
        private readonly bool _returnBufferToPool;

        internal GatewayServerMessage(
            int messageId,
            int signedLength,
            byte[] buffer,
            int payloadLength,
            TSessionInfo targetSession,
            long enqueuedTimestamp,
            SessionManager owner,
            bool returnBufferToPool)
        {
            MessageId = messageId;
            SignedLength = signedLength;
            _buffer = buffer ?? throw new ArgumentNullException(nameof(buffer));
            _payloadLength = payloadLength;
            TargetSession = targetSession;
            EnqueuedTimestamp = enqueuedTimestamp;
            _owner = owner ?? throw new ArgumentNullException(nameof(owner));
            _returnBufferToPool = returnBufferToPool;
        }

        public int MessageId { get; }

        public int SignedLength { get; }

        internal int PayloadLength => _payloadLength;

        internal TSessionInfo TargetSession { get; }

        internal long EnqueuedTimestamp { get; }

        public ReadOnlySpan<byte> Payload
        {
            get
            {
                byte[] buffer = Volatile.Read(ref _buffer);
                return buffer == null
                    ? ReadOnlySpan<byte>.Empty
                    : buffer.AsSpan(0, _payloadLength);
            }
        }

        public void Dispose()
        {
            byte[] buffer = Interlocked.Exchange(ref _buffer, null);
            if (buffer == null)
            {
                return;
            }

            SessionManager owner = Interlocked.Exchange(ref _owner, null);
            owner?.ReleaseQueuedMessage(
                TargetSession,
                buffer,
                _payloadLength,
                _returnBufferToPool);
        }
    }
}
