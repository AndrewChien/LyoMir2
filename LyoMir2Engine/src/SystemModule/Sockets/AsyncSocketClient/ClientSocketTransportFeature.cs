using System;

namespace SystemModule.Sockets
{
    public enum ClientSocketTransportMode
    {
        SocketAsyncEventArgs,
        LegacyApm
    }

    public static class ClientSocketTransportFeature
    {
        public const string EnvironmentVariable = "LYOMIR2_CLIENT_SOCKET_TRANSPORT";

        public static ClientSocketTransportMode CurrentMode =>
            Parse(Environment.GetEnvironmentVariable(EnvironmentVariable));

        public static ClientSocketTransportMode Parse(string value)
        {
            string normalized = value?.Trim().ToLowerInvariant() ?? string.Empty;
            return normalized == "apm"
                || normalized == "legacy"
                || normalized == "0"
                || normalized == "false"
                || normalized == "off"
                    ? ClientSocketTransportMode.LegacyApm
                    : ClientSocketTransportMode.SocketAsyncEventArgs;
        }
    }
}
