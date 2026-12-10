using System;
using System.Buffers;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using SystemModule.Common;

namespace SystemModule.Sockets
{
    public partial class IClientScoket
    {
        private const int ModernMaximumPendingSendCount = 1024;
        private const int ModernMaximumPendingSendBytes = 16 * 1024 * 1024;
        private readonly object _modernTransitionSync = new object();
        private ModernConnectionState _modernState;

        private void ConnectModern(string ip, int port)
        {
            var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            ModernConnectionState state;
            try
            {
                state = new ModernConnectionState(
                    this,
                    socket,
                    new IPEndPoint(IPAddress.Parse(ip), port),
                    buffersize);
            }
            catch
            {
                socket.Dispose();
                throw;
            }

            ModernConnectionState previous;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_modernTransitionSync, 94, "SystemModule/Sockets/AsyncSocketClient/IClientScoket.SocketAsyncEventArgs.cs :: _modernTransitionSync"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    cli = socket;
                    previous = Interlocked.Exchange(ref _modernState, state);
                    IsConnected = false;
                    IsBusy = true;
                }
            }
            previous?.Stop();
            IssueModernConnect(state);
        }

        private void IssueModernConnect(ModernConnectionState state)
        {
            if (!state.TryBeginOperation())
            {
                return;
            }

            bool pending = false;
            try
            {
                pending = state.Socket.ConnectAsync(state.ConnectArgs);
                if (!pending)
                {
                    ProcessModernConnect(state, state.ConnectArgs);
                }
            }
            catch (ObjectDisposedException)
            {
                if (IsCurrentModernState(state))
                {
                    RaiseModernDisconnected(state);
                }
            }
            catch (SocketException exception)
            {
                HandleModernConnectError(state, exception);
            }
            finally
            {
                if (!pending)
                {
                    state.CompleteOperation();
                }
            }
        }

        private void HandleModernIoCompleted(object sender, SocketAsyncEventArgs e)
        {
            var state = (ModernConnectionState)e.UserToken;
            SocketAsyncOperation operation = e.LastOperation;
            bool continueOperation = false;
            try
            {
                switch (operation)
                {
                    case SocketAsyncOperation.Connect:
                        ProcessModernConnect(state, e);
                        break;
                    case SocketAsyncOperation.Receive:
                        continueOperation = ProcessModernReceive(state, e);
                        break;
                    case SocketAsyncOperation.Send:
                        continueOperation = ProcessModernSend(state, e);
                        break;
                }
            }
            finally
            {
                state.CompleteOperation();
            }

            if (!continueOperation)
            {
                return;
            }

            if (operation == SocketAsyncOperation.Receive)
            {
                StartModernReceive(state);
            }
            else if (operation == SocketAsyncOperation.Send)
            {
                PumpModernSend(state);
            }
        }

        private void ProcessModernConnect(ModernConnectionState state, SocketAsyncEventArgs e)
        {
            if (e.SocketError != SocketError.Success)
            {
                HandleModernConnectError(state, new SocketException((int)e.SocketError));
                return;
            }

            bool raiseConnected = false;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_modernTransitionSync, 94, "SystemModule/Sockets/AsyncSocketClient/IClientScoket.SocketAsyncEventArgs.cs :: _modernTransitionSync"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (!IsCurrentModernState(state) || state.IsStopped)
                    {
                        return;
                    }

                    IsBusy = false;
                    IsConnected = true;
                    raiseConnected = true;
                }
            }

            try
            {
                if (raiseConnected && IsCurrentModernState(state) && !state.IsStopped)
                {
                    OnConnected?.Invoke(this, new DSCClientConnectedEventArgs(state.Socket));
                }
            }
            finally
            {
                if (IsCurrentModernState(state) && !state.IsStopped)
                {
                    StartModernReceive(state);
                }
            }
        }

        private void HandleModernConnectError(ModernConnectionState state, SocketException exception)
        {
            bool raiseError = false;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_modernTransitionSync, 94, "SystemModule/Sockets/AsyncSocketClient/IClientScoket.SocketAsyncEventArgs.cs :: _modernTransitionSync"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (!IsCurrentModernState(state))
                    {
                        return;
                    }

                    Interlocked.Exchange(ref _modernState, null);
                    IsBusy = false;
                    IsConnected = false;
                    raiseError = exception.SocketErrorCode != SocketError.OperationAborted
                        || !state.IsStopped;
                }
            }

            try
            {
                if (raiseError)
                {
                    RaiseErrorEvent(exception);
                }
            }
            finally
            {
                state.Stop();
            }
        }

        private void StartModernReceive(ModernConnectionState state)
        {
            while (IsCurrentModernState(state) && !state.IsStopped)
            {
                if (!state.TryBeginOperation())
                {
                    return;
                }

                bool pending = false;
                bool continueReceive = false;
                try
                {
                    pending = state.Socket.ReceiveAsync(state.ReceiveArgs);
                    if (pending)
                    {
                        return;
                    }
                    continueReceive = ProcessModernReceive(state, state.ReceiveArgs);
                }
                catch (ObjectDisposedException)
                {
                    if (IsCurrentModernState(state) && !state.IsStopped)
                    {
                        RaiseModernDisconnected(state);
                    }
                }
                catch (SocketException exception)
                {
                    HandleModernIoError(state, exception);
                }
                finally
                {
                    if (!pending)
                    {
                        state.CompleteOperation();
                    }
                }

                if (!continueReceive)
                {
                    return;
                }
            }
        }

        private bool ProcessModernReceive(ModernConnectionState state, SocketAsyncEventArgs e)
        {
            if (!IsCurrentModernState(state) || state.IsStopped)
            {
                return false;
            }
            if (e.SocketError != SocketError.Success)
            {
                HandleModernIoError(state, new SocketException((int)e.SocketError));
                return false;
            }
            if (e.BytesTransferred == 0)
            {
                RaiseModernDisconnected(state);
                return false;
            }

            RaiseReceivedData(state.Socket, e.Buffer, e.Offset, e.BytesTransferred);
            return IsCurrentModernState(state) && !state.IsStopped;
        }

        private void SendModern(byte[] buffer)
        {
            if (buffer == null)
            {
                throw new ArgumentNullException(nameof(buffer));
            }
            if (buffer.Length == 0)
            {
                return;
            }

            ModernConnectionState state = Volatile.Read(ref _modernState);
            if (state == null || state.IsStopped || !IsConnected)
            {
                RaiseErrorEvent(new SocketException((int)SocketError.NotConnected));
                return;
            }

            if (!state.TryEnqueueSend(
                    buffer,
                    out bool startPump,
                    out bool capacityExceeded))
            {
                if (capacityExceeded)
                {
                    HandleModernIoError(
                        state,
                        new SocketException((int)SocketError.NoBufferSpaceAvailable));
                }
                return;
            }

            if (startPump)
            {
                PumpModernSend(state);
            }
        }

        private void PumpModernSend(ModernConnectionState state)
        {
            while (IsCurrentModernState(state) && !state.IsStopped)
            {
                if (!state.TryBeginOperation())
                {
                    return;
                }

                bool pending = false;
                bool continueSend = false;
                try
                {
                    if (!state.TryPrepareSend())
                    {
                        return;
                    }

                    pending = state.Socket.SendAsync(state.SendArgs);
                    if (pending)
                    {
                        return;
                    }
                    continueSend = ProcessModernSend(state, state.SendArgs);
                }
                catch (ObjectDisposedException)
                {
                    if (IsCurrentModernState(state) && !state.IsStopped)
                    {
                        RaiseModernDisconnected(state);
                    }
                }
                catch (SocketException exception)
                {
                    HandleModernIoError(state, exception);
                }
                finally
                {
                    if (!pending)
                    {
                        state.CompleteOperation();
                    }
                }

                if (!continueSend)
                {
                    return;
                }
            }
        }

        private bool ProcessModernSend(ModernConnectionState state, SocketAsyncEventArgs e)
        {
            if (!IsCurrentModernState(state) || state.IsStopped)
            {
                return false;
            }
            if (e.SocketError != SocketError.Success || e.BytesTransferred <= 0)
            {
                SocketError error = e.SocketError == SocketError.Success
                    ? SocketError.ConnectionReset
                    : e.SocketError;
                HandleModernIoError(state, new SocketException((int)error));
                return false;
            }

            state.AdvanceSend(e.BytesTransferred);
            return IsCurrentModernState(state) && !state.IsStopped;
        }

        private void HandleModernIoError(ModernConnectionState state, SocketException exception)
        {
            if (!IsCurrentModernState(state))
            {
                return;
            }
            if (exception.SocketErrorCode == SocketError.OperationAborted && state.IsStopped)
            {
                return;
            }

            RaiseModernDisconnected(state, exception);
        }

        private void RaiseModernDisconnected(
            ModernConnectionState state,
            SocketException exception = null)
        {
            bool transitioned = false;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_modernTransitionSync, 94, "SystemModule/Sockets/AsyncSocketClient/IClientScoket.SocketAsyncEventArgs.cs :: _modernTransitionSync"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (!IsCurrentModernState(state) || state.IsStopped || !state.TryMarkDisconnected())
                    {
                        return;
                    }

                    Interlocked.Exchange(ref _modernState, null);
                    IsBusy = false;
                    IsConnected = false;
                    transitioned = true;
                }
            }

            try
            {
                if (transitioned)
                {
                    OnDisconnected?.Invoke(this, new DSCClientConnectedEventArgs(state.Socket));
                }
                if (exception != null)
                {
                    RaiseErrorEvent(exception);
                }
            }
            finally
            {
                state.Stop();
            }
        }

        private void DisconnectModern()
        {
            ModernConnectionState state;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_modernTransitionSync, 94, "SystemModule/Sockets/AsyncSocketClient/IClientScoket.SocketAsyncEventArgs.cs :: _modernTransitionSync"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    state = Interlocked.Exchange(ref _modernState, null);
                    IsBusy = false;
                    IsConnected = false;
                }
            }
            state?.Stop();
        }

        private bool IsCurrentModernState(ModernConnectionState state) =>
            ReferenceEquals(Volatile.Read(ref _modernState), state);

        private sealed class ModernConnectionState
        {
            private const long PendingSendCountUnit = 1L << 32;
            private readonly ConcurrentQueue<byte[]> _sendQueue = new ConcurrentQueue<byte[]>();
            private int _pendingOperations;
            private int _pendingEnqueues;
            private int _stopped;
            private int _disconnected;
            private int _argsDisposed;
            private int _sendPumpActive;
            private long _pendingSendBudget;
            private byte[] _activeSendBuffer;
            private int _activeSendOffset;
            private readonly ArrayPool<byte> _receiveBufferPool;
            private readonly byte[] _receiveBuffer;
            private readonly int _receiveBufferSize;

            public ModernConnectionState(
                IClientScoket owner,
                Socket socket,
                EndPoint remoteEndPoint,
                int receiveBufferSize)
            {
                Socket = socket;
                _receiveBufferPool = ArrayPool<byte>.Shared;
                _receiveBufferSize = receiveBufferSize;
                _receiveBuffer = PooledByteBuffer.Rent(
                    _receiveBufferPool,
                    receiveBufferSize,
                    receiveBufferSize,
                    nameof(receiveBufferSize));
                ConnectArgs = CreateArgs(owner, this);
                ConnectArgs.RemoteEndPoint = remoteEndPoint;
                ReceiveArgs = CreateArgs(owner, this);
                ReceiveArgs.SetBuffer(_receiveBuffer, 0, receiveBufferSize);
                SendArgs = CreateArgs(owner, this);
            }

            public Socket Socket { get; }

            public SocketAsyncEventArgs ConnectArgs { get; }

            public SocketAsyncEventArgs ReceiveArgs { get; }

            public SocketAsyncEventArgs SendArgs { get; }

            public bool IsStopped => Volatile.Read(ref _stopped) != 0;

            public bool TryBeginOperation()
            {
                if (IsStopped)
                {
                    return false;
                }

                Interlocked.Increment(ref _pendingOperations);
                if (!IsStopped)
                {
                    return true;
                }

                CompleteOperation();
                return false;
            }

            public void CompleteOperation()
            {
                Interlocked.Decrement(ref _pendingOperations);
                TryDisposeArgs();
            }

            public bool TryEnqueueSend(
                byte[] buffer,
                out bool startPump,
                out bool capacityExceeded)
            {
                if (!TryBeginEnqueue())
                {
                    startPump = false;
                    capacityExceeded = false;
                    return false;
                }

                bool reserved = false;
                bool queued = false;
                try
                {
                    if (!TryReserveSend(buffer.Length))
                    {
                        startPump = false;
                        capacityExceeded = true;
                        return false;
                    }
                    reserved = true;

                    if (IsStopped)
                    {
                        ReleaseSendReservation(buffer.Length);
                        reserved = false;
                        startPump = false;
                        capacityExceeded = false;
                        return false;
                    }

                    _sendQueue.Enqueue(buffer);
                    queued = true;
                    startPump = Interlocked.CompareExchange(ref _sendPumpActive, 1, 0) == 0;
                    capacityExceeded = false;
                    return !IsStopped;
                }
                finally
                {
                    if (reserved && !queued)
                    {
                        ReleaseSendReservation(buffer.Length);
                    }
                    CompleteEnqueue();
                }
            }

            public bool TryPrepareSend()
            {
                while (_activeSendBuffer == null)
                {
                    if (IsStopped)
                    {
                        Interlocked.Exchange(ref _sendPumpActive, 0);
                        return false;
                    }

                    if (_sendQueue.TryDequeue(out _activeSendBuffer))
                    {
                        _activeSendOffset = 0;
                        break;
                    }

                    Interlocked.Exchange(ref _sendPumpActive, 0);
                    if (_sendQueue.IsEmpty
                        || Interlocked.CompareExchange(ref _sendPumpActive, 1, 0) != 0)
                    {
                        return false;
                    }
                }

                SendArgs.SetBuffer(
                    _activeSendBuffer,
                    _activeSendOffset,
                    _activeSendBuffer.Length - _activeSendOffset);
                return true;
            }

            public void AdvanceSend(int bytesTransferred)
            {
                _activeSendOffset += bytesTransferred;
                if (_activeSendOffset >= _activeSendBuffer.Length)
                {
                    ReleaseSendReservation(_activeSendBuffer.Length);
                    _activeSendBuffer = null;
                    _activeSendOffset = 0;
                }
            }

            public bool TryMarkDisconnected() =>
                Interlocked.Exchange(ref _disconnected, 1) == 0;

            public void Stop()
            {
                if (Interlocked.Exchange(ref _stopped, 1) != 0)
                {
                    return;
                }

                Interlocked.Exchange(ref _sendPumpActive, 0);
                try
                {
                    Socket.Shutdown(SocketShutdown.Both);
                }
                catch (SocketException)
                {
                }
                catch (ObjectDisposedException)
                {
                }
                Socket.Dispose();
                TryDisposeArgs();
            }

            private void TryDisposeArgs()
            {
                if (!IsStopped
                    || Volatile.Read(ref _pendingOperations) != 0
                    || Volatile.Read(ref _pendingEnqueues) != 0)
                {
                    return;
                }
                if (Interlocked.Exchange(ref _argsDisposed, 1) != 0)
                {
                    return;
                }

                while (_sendQueue.TryDequeue(out _))
                {
                }
                Interlocked.Exchange(ref _pendingSendBudget, 0);
                _activeSendBuffer = null;
                _activeSendOffset = 0;
                SendArgs.SetBuffer(null, 0, 0);
                ReceiveArgs.SetBuffer(null, 0, 0);
                ConnectArgs.Dispose();
                ReceiveArgs.Dispose();
                SendArgs.Dispose();
                PooledByteBuffer.ClearAndReturn(
                    _receiveBufferPool,
                    _receiveBuffer,
                    _receiveBufferSize);
            }

            private bool TryBeginEnqueue()
            {
                if (IsStopped)
                {
                    return false;
                }

                Interlocked.Increment(ref _pendingEnqueues);
                if (!IsStopped)
                {
                    return true;
                }

                CompleteEnqueue();
                return false;
            }

            private void CompleteEnqueue()
            {
                Interlocked.Decrement(ref _pendingEnqueues);
                TryDisposeArgs();
            }

            private bool TryReserveSend(int length)
            {
                while (true)
                {
                    long current = Volatile.Read(ref _pendingSendBudget);
                    int count = (int)(current >> 32);
                    int bytes = (int)(current & uint.MaxValue);
                    if (count >= ModernMaximumPendingSendCount
                        || length > ModernMaximumPendingSendBytes - bytes)
                    {
                        return false;
                    }

                    long next = ((long)(count + 1) << 32) | (uint)(bytes + length);
                    if (Interlocked.CompareExchange(ref _pendingSendBudget, next, current) == current)
                    {
                        return true;
                    }
                }
            }

            private void ReleaseSendReservation(int length)
            {
                Interlocked.Add(
                    ref _pendingSendBudget,
                    -PendingSendCountUnit - length);
            }

            private static SocketAsyncEventArgs CreateArgs(
                IClientScoket owner,
                ModernConnectionState state)
            {
                var args = new SocketAsyncEventArgs
                {
                    UserToken = state
                };
                args.Completed += owner.HandleModernIoCompleted;
                return args;
            }
        }
    }
}
