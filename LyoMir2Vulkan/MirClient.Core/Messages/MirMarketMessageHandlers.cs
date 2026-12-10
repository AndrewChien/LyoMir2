using MirClient.Core.World;
using MirClient.Core.Systems;
using MirClient.Protocol;

namespace MirClient.Core.Messages;

public static class MirMarketMessageHandlers
{
    public static void Register(
        MirMessageDispatcher dispatcher,
        MirWorldState world,
        Action<bool>? onMarketList = null,
        Action<int>? onReadyToSell = null,
        Action<LegacyMarketResultDecision>? onMarketResult = null,
        Action<string>? showLegacyMessage = null,
        Action<string>? log = null)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(world);

        dispatcher.Register(Grobal2.SM_MARKET_LIST, packet =>
        {
            bool first = packet.Header.Tag != 0;
            MirBagItemsUpdate update = world.ApplyMarketList(packet.Header.Recog, packet.Header.Param, first, packet.BodyEncoded);
            onMarketList?.Invoke(first);
            log?.Invoke(!string.IsNullOrWhiteSpace(update.SampleNames)
                ? $"[market] SM_MARKET_LIST userMode={packet.Header.Recog} type={packet.Header.Param} first={(first ? 1 : 0)} page={world.MarketCurrentPage}/{world.MarketMaxPage} count={update.Count} sample={update.SampleNames}"
                : $"[market] SM_MARKET_LIST userMode={packet.Header.Recog} type={packet.Header.Param} first={(first ? 1 : 0)} page={world.MarketCurrentPage}/{world.MarketMaxPage} count={update.Count}");
            return ValueTask.CompletedTask;
        });

        dispatcher.Register(Grobal2.SM_MARKET_RESULT, packet =>
        {
            LegacyMarketResultDecision decision = LegacyMarketResultRules.Resolve(packet.Header.Param);
            onMarketResult?.Invoke(decision);

            if (!string.IsNullOrWhiteSpace(decision.Message))
                showLegacyMessage?.Invoke(decision.Message);

            if (decision.OpenSellDialog)
                onReadyToSell?.Invoke(packet.Header.Recog);

            log?.Invoke($"[market] SM_MARKET_RESULT code={packet.Header.Param}({decision.Name}) recog={packet.Header.Recog} tag={packet.Header.Tag} series={packet.Header.Series}");
            return ValueTask.CompletedTask;
        });
    }
}
