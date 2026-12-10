using System.Net;
using System.Net.Sockets;
using SystemModule.Sockets;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class Phase3SocketDisconnectLifecycleTests
{
    [Fact]
    public void PortConflictReportsEndpointAndPreservesSocketCause()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var server = new ISocketServer(1, 128);
        try
        {
            AsyncSocketException exception = Assert.Throws<AsyncSocketException>(
                () => server.Start(IPAddress.Loopback.ToString(), port));

            Assert.Equal(AsyncSocketErrorCode.ServerStartFailure, exception.ErrorCode);
            var socketException = Assert.IsType<SocketException>(exception.InnerException);
            Assert.Equal(SocketError.AddressAlreadyInUse, socketException.SocketErrorCode);
            Assert.Contains(IPAddress.Loopback + ":" + port, exception.Message, StringComparison.Ordinal);
            Assert.Contains("已被占用", exception.Message, StringComparison.Ordinal);
        }
        finally
        {
            server.Shutdown();
            listener.Stop();
        }
    }

    [Fact]
    public async Task DisconnectCallbackRetainsStableConnectionContextAndFiresOnce()
    {
        int port = ReserveLoopbackPort();
        var server = new ISocketServer(4, 128);
        var connected = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var disconnected = new TaskCompletionSource<DisconnectObservation>(TaskCreationOptions.RunContinuationsAsynchronously);
        int disconnectCount = 0;

        server.OnClientConnect += (_, token) => connected.TrySetResult(token.ConnectionId);
        server.OnClientDisconnect += (_, token) =>
        {
            Interlocked.Increment(ref disconnectCount);
            disconnected.TrySetResult(new DisconnectObservation(
                token.ConnectionId,
                token.Socket != null,
                token.RemoteIPaddr,
                token.RemotePort));
        };

        server.Init();
        server.Start(IPAddress.Loopback.ToString(), port);
        try
        {
            using var client = new TcpClient(AddressFamily.InterNetwork);
            await client.ConnectAsync(IPAddress.Loopback, port).WaitAsync(TimeSpan.FromSeconds(5));
            int connectionId = await connected.Task.WaitAsync(TimeSpan.FromSeconds(5));

            client.Close();
            DisconnectObservation observation = await disconnected.Task.WaitAsync(TimeSpan.FromSeconds(5));
            await Task.Delay(100);

            Assert.True(observation.HasSocket);
            Assert.Equal(connectionId, observation.ConnectionId);
            Assert.Equal(IPAddress.Loopback.ToString(), observation.RemoteAddress);
            Assert.InRange(observation.RemotePort, 1, ushort.MaxValue);
            Assert.Equal(1, Volatile.Read(ref disconnectCount));
        }
        finally
        {
            server.Shutdown();
        }
    }

    private static int ReserveLoopbackPort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        try
        {
            return ((IPEndPoint)listener.LocalEndpoint).Port;
        }
        finally
        {
            listener.Stop();
        }
    }

    private readonly record struct DisconnectObservation(
        int ConnectionId,
        bool HasSocket,
        string? RemoteAddress,
        int RemotePort);
}
