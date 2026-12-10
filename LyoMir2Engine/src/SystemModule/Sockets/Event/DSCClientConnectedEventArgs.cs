using System;
using System.Net;
using System.Net.Sockets;

namespace SystemModule.Sockets
{
    public class DSCClientConnectedEventArgs : EventArgs
    {
        public Socket socket;
        public string RemoteAddress;
        public int RemotePort;

        public DSCClientConnectedEventArgs(Socket soc)
        {
            if (soc == null)
            {
                return;
            }

            this.socket = soc;
            try
            {
                if (soc.Connected == false || soc.RemoteEndPoint == null)
                {
                    return;
                }

                var endPoint = (IPEndPoint)soc.RemoteEndPoint;
                this.RemoteAddress = endPoint.Address?.ToString();
                this.RemotePort = endPoint.Port;
            }
            catch (ObjectDisposedException)
            {
            }
            catch (SocketException)
            {
            }
        }
    }
}
