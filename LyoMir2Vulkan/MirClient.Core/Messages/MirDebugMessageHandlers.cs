using MirClient.Core.World;
using MirClient.Protocol;

namespace MirClient.Core.Messages;

public static class MirDebugMessageHandlers
{
    public static void Register(
        MirMessageDispatcher dispatcher,
        MirWorldState world,
        Func<int>? incrementTestReceiveCount = null,
        Action<string>? log = null)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(world);

        dispatcher.Register(Grobal2.SM_TEST, packet =>
        {
            if (incrementTestReceiveCount == null)
            {
                log?.Invoke($"[msg] SM_TEST bodyLen={packet.BodyEncoded.Length}");
                return ValueTask.CompletedTask;
            }

            int count = incrementTestReceiveCount();
            if (count <= 3 || count % 100 == 0)
                log?.Invoke($"[msg] SM_TEST count={count} bodyLen={packet.BodyEncoded.Length}");

            return ValueTask.CompletedTask;
        });
    }
}
