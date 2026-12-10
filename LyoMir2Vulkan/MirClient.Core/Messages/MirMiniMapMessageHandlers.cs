using MirClient.Core.Util;
using MirClient.Core.Systems;
using MirClient.Core.World;
using MirClient.Protocol;

namespace MirClient.Core.Messages;

public static class MirMiniMapMessageHandlers
{
    public static void Register(
        MirMessageDispatcher dispatcher,
        MirWorldState world,
        MiniMapSystem? miniMapSystem = null,
        Action<string, MirColor4>? addChatLine = null,
        Action<string, int, int>? addLegacyChatBoardLine = null,
        Func<long>? tickMs = null,
        Action<string>? log = null)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(world);

        dispatcher.Register(Grobal2.SM_READMINIMAP_OK, packet =>
        {
            long nowMs = tickMs?.Invoke() ?? Environment.TickCount64;
            bool autoPlayMiniMapReply = miniMapSystem?.AutoPlayRequestPending == true;
            miniMapSystem?.CompleteReadResponse(nowMs);
            if (!autoPlayMiniMapReply && packet.Header.Param >= 1)
                miniMapSystem?.EnsureVisibleLevel();

            world.ApplyReadMiniMapOk(packet.Header.Param);
            log?.Invoke($"[minimap] SM_READMINIMAP_OK visible={(world.MiniMapVisible ? 1 : 0)} index={world.MiniMapIndex} param={packet.Header.Param}");
            return ValueTask.CompletedTask;
        });

        dispatcher.Register(Grobal2.SM_READMINIMAP_FAIL, _ =>
        {
            long nowMs = tickMs?.Invoke() ?? Environment.TickCount64;
            bool autoPlayMiniMapReply = miniMapSystem?.AutoPlayRequestPending == true;
            miniMapSystem?.CompleteReadFail(nowMs);
            world.ApplyReadMiniMapFail();
            if (addLegacyChatBoardLine != null)
            {
                addLegacyChatBoardLine(
                    "没有小地图",
                    LegacyTextRenderingRules.ClWhite,
                    LegacyTextRenderingRules.ClRed);
            }
            else
            {
                addChatLine?.Invoke("没有小地图", new MirColor4(1.0f, 0.35f, 0.35f, 1f));
            }

            log?.Invoke($"[minimap] SM_READMINIMAP_FAIL autoplay={(autoPlayMiniMapReply ? 1 : 0)}");
            return ValueTask.CompletedTask;
        });
    }
}
