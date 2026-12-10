using MirClient.Core.Systems;
using MirClient.Core.World;
using MirClient.Protocol;
using MirClient.Protocol.Packets;

namespace MirClient.Core.Messages;

public static class MirStorageMessageHandlers
{
    public static void Register(
        MirMessageDispatcher dispatcher,
        MirWorldState world,
        Action<int>? onOpenStorage = null,
        Action<MirBagItemsUpdate>? onSaveItemList = null,
        Action? onStorageOk = null,
        Action? onStorageFull = null,
        Action<int, int>? onStorageFail = null,
        Func<ClientItem>? getWaitingStorageItem = null,
        Action<string>? showLegacyStorageMessage = null,
        Action<string, int, int>? addLegacyChatBoardLine = null,
        Action<int, int, ClientItem>? onTakeBackStorageOk = null,
        Action<int>? onTakeBackStorageFail = null,
        Action? onTakeBackStorageFullBag = null,
        Action<string>? log = null)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(world);

        dispatcher.Register(Grobal2.SM_SENDUSERSTORAGEITEM, packet =>
        {
            world.ApplyMerchantMode(packet.Header.Recog, MirMerchantMode.Storage);
            onOpenStorage?.Invoke(packet.Header.Recog);
            log?.Invoke($"[storage] SM_SENDUSERSTORAGEITEM merchant={packet.Header.Recog}");
            return ValueTask.CompletedTask;
        });

        dispatcher.Register(Grobal2.SM_STORAGE_OK, _ =>
        {
            onStorageOk?.Invoke();
            log?.Invoke("[storage] SM_STORAGE_OK");
            return ValueTask.CompletedTask;
        });

        dispatcher.Register(Grobal2.SM_STORAGE_FULL, _ =>
        {
            onStorageFull?.Invoke();
            showLegacyStorageMessage?.Invoke(LegacyStorageResultRules.StorageFullMessage);
            log?.Invoke($"[storage] SM_STORAGE_FULL message={LegacyStorageResultRules.StorageFullMessage}");
            return ValueTask.CompletedTask;
        });

        dispatcher.Register(Grobal2.SM_STORAGE_FAIL, packet =>
        {
            ClientItem waitingItem = getWaitingStorageItem?.Invoke() ?? default;
            onStorageFail?.Invoke(packet.Header.Recog, packet.Header.Param);
            string? dMessage = LegacyStorageResultRules.ResolveStorageFailureMessage(packet.Header.Recog);
            if (!string.IsNullOrWhiteSpace(dMessage))
                showLegacyStorageMessage?.Invoke(dMessage);

            string? chatMessage = LegacyStorageResultRules.ResolveStoragePartialSuccessChatMessage(
                waitingItem,
                packet.Header.Recog,
                packet.Header.Param);
            if (!string.IsNullOrWhiteSpace(chatMessage))
            {
                addLegacyChatBoardLine?.Invoke(
                    chatMessage,
                    LegacyStorageResultRules.PartialSuccessChatForegroundTColor,
                    LegacyStorageResultRules.PartialSuccessChatBackgroundTColor);
            }

            log?.Invoke($"[storage] SM_STORAGE_FAIL code={packet.Header.Recog} stored={packet.Header.Param} message={(dMessage ?? chatMessage ?? string.Empty)}");
            return ValueTask.CompletedTask;
        });

        dispatcher.Register(Grobal2.SM_SAVEITEMLIST, packet =>
        {
            MirBagItemsUpdate update = world.ApplySaveItemList(packet.Header.Recog, packet.BodyEncoded);
            onSaveItemList?.Invoke(update);
            log?.Invoke(!string.IsNullOrWhiteSpace(update.SampleNames)
                ? $"[storage] SM_SAVEITEMLIST count={update.Count} sample={update.SampleNames}"
                : $"[storage] SM_SAVEITEMLIST count={update.Count}");
            return ValueTask.CompletedTask;
        });

        dispatcher.Register(Grobal2.SM_TAKEBACKSTORAGEITEM_OK, packet =>
        {
            bool removed = world.TryApplyTakeBackStorageItem(packet.Header.Recog, packet.Header.Param, out ClientItem item);
            onTakeBackStorageOk?.Invoke(packet.Header.Recog, packet.Header.Param, item);
            log?.Invoke(removed
                ? $"[storage] SM_TAKEBACKSTORAGEITEM_OK name='{item.NameString}' makeIndex={item.MakeIndex} remain={packet.Header.Param}"
                : $"[storage] SM_TAKEBACKSTORAGEITEM_OK makeIndex={packet.Header.Recog} remain={packet.Header.Param}");
            return ValueTask.CompletedTask;
        });

        dispatcher.Register(Grobal2.SM_TAKEBACKSTORAGEITEM_FAIL, packet =>
        {
            onTakeBackStorageFail?.Invoke(packet.Header.Recog);
            log?.Invoke($"[storage] SM_TAKEBACKSTORAGEITEM_FAIL code={packet.Header.Recog}");
            return ValueTask.CompletedTask;
        });

        dispatcher.Register(Grobal2.SM_TAKEBACKSTORAGEITEM_FULLBAG, _ =>
        {
            onTakeBackStorageFullBag?.Invoke();
            log?.Invoke("[storage] SM_TAKEBACKSTORAGEITEM_FULLBAG");
            return ValueTask.CompletedTask;
        });
    }
}
