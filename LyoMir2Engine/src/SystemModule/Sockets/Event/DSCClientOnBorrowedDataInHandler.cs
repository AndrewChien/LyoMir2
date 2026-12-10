using System;
using System.Net.Sockets;

namespace SystemModule.Sockets
{
    /// <summary>
    /// 同步借用接收段。处理器不得在回调返回后保留 data 或其底层缓冲区。
    /// </summary>
    public delegate void DSCClientOnBorrowedDataInHandler(
        object sender,
        Socket socket,
        ReadOnlySpan<byte> data);
}
