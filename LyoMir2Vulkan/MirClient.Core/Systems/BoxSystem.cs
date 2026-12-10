using MirClient.Core.World;
using MirClient.Protocol;
using MirClient.Protocol.Packets;
using MirClient.Protocol.Text;
using System.Buffers.Binary;

namespace MirClient.Core.Systems;

public enum RareBoxAnimationArchive
{
    None,
    WMain2,
    WMain3
}

public sealed class BoxSystem
{
    private const int SlotCount = 9;
    private const int OpenBoxItemRecordSize = (sizeof(int) * 2) + ((1 + Grobal2.ItemNameLen) * 2);
    private const int LegacyInitialItemIndex = 9;
    private const int LegacyInitialFlashBoxTimeMs = 5;
    private const int LegacyMaxFlashBoxTimeMs = 450;
    private const int LegacyOpenAnimationFrameCount = 6;
    private const int LegacyOpenAnimationStepMs = 200;
    private const string LegacySelectBoxFlashSound = @"Wav\SelectBoxFlash.wav";
    private const string LegacyFlashBoxSound = @"Wav\FlashBox.wav";

    private readonly Func<ushort, int, ushort, ushort, ushort, CancellationToken, Task> _sendClientMessageAsync;
    private readonly Func<ushort, int, ushort, ushort, ushort, ReadOnlyMemory<byte>, CancellationToken, Task> _sendClientBufferAsync;
    private readonly MirWorldState _world;
    private readonly Action<string>? _log;

    private long _lastActionMs;
    private int _lastServerItemIndex;
    private long _lastFlashAdvanceMs;
    private long _lastLightFlashMs;
    private bool _lightFlashOn;
    private int _flashBoxTimeMs = LegacyInitialFlashBoxTimeMs;
    private int _flashBoxCount;
    private long _pendingFlashFrameAdvanceMs = -1;
    private long _lastRareButtonFlashMs;
    private int _rareButtonFlashFrame;
    private ClientItem _openBoxItem;
    private int _openBoxItemIndex = -1;
    private ClientItem _waitingKeyItem;
    private int _waitingKeyItemIndex = -1;
    private bool _keyAvailable;
    private bool _rareBoxAnimationActive;
    private bool _rareBoxShow;
    private RareBoxAnimationArchive _rareBoxAnimationArchive;
    private int _rareBoxAnimationEffectBaseIndex;
    private int _rareBoxAnimationFrame;
    private long _rareBoxAnimationStepMs;

    public BoxSystem(MirClientSession session, MirWorldState world, Action<string>? log = null)
        : this(SendMessageViaSession(session), SendBufferViaSession(session), world, log)
    {
    }

    public BoxSystem(
        Func<ushort, int, ushort, ushort, ushort, CancellationToken, Task> sendClientMessageAsync,
        MirWorldState world,
        Action<string>? log = null)
        : this(sendClientMessageAsync, (_, _, _, _, _, _, _) => Task.CompletedTask, world, log)
    {
    }

    public BoxSystem(
        Func<ushort, int, ushort, ushort, ushort, CancellationToken, Task> sendClientMessageAsync,
        Func<ushort, int, ushort, ushort, ushort, ReadOnlyMemory<byte>, CancellationToken, Task> sendClientBufferAsync,
        MirWorldState world,
        Action<string>? log = null)
    {
        _sendClientMessageAsync = sendClientMessageAsync ?? throw new ArgumentNullException(nameof(sendClientMessageAsync));
        _sendClientBufferAsync = sendClientBufferAsync ?? throw new ArgumentNullException(nameof(sendClientBufferAsync));
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _log = log;
    }

    public event Action<string>? SoundRequested;

    public int SelectedIndex { get; private set; } = -1;
    public bool FlashRequested { get; private set; }
    public bool GetRequested { get; private set; }
    public bool SelectionFlashActive { get; private set; }
    public int FlashFrameIndex { get; private set; }
    public bool LightFlashOn => _lightFlashOn;
    public bool FlashButtonDownActive => _pendingFlashFrameAdvanceMs >= 0;
    public int RareButtonFlashFrame => _rareButtonFlashFrame;
    public bool RareBoxAnimationActive => _rareBoxAnimationActive;
    public bool RareBoxShow => _rareBoxShow;
    public RareBoxAnimationArchive RareBoxAnimationArchive => _rareBoxAnimationArchive;
    public int RareBoxAnimationEffectBaseIndex => _rareBoxAnimationEffectBaseIndex;
    public int RareBoxAnimationFrame => _rareBoxAnimationFrame;
    public bool PreOpenVisible => _openBoxItem.MakeIndex != 0 && !_world.BoxOpen;
    public bool KeyAvailable => _keyAvailable;
    public ClientItem OpenBoxItem => _openBoxItem;
    public int OpenBoxItemIndex => _openBoxItemIndex;
    public ClientItem WaitingKeyItem => _waitingKeyItem;
    public int WaitingKeyItemIndex => _waitingKeyItemIndex;

    public static bool IsLegacyBoxItem(ClientItem item) =>
        item.MakeIndex != 0 &&
        item.S.StdMode == 46 &&
        item.S.Shape is >= 2 and <= 6 &&
        !string.IsNullOrWhiteSpace(item.NameString);

    public static bool IsLegacyBoxKeyItem(ClientItem item) =>
        item.MakeIndex != 0 &&
        item.S.StdMode == 46 &&
        item.S.Shape is >= 12 and <= 16 &&
        !string.IsNullOrWhiteSpace(item.NameString);

    public static bool CanKeyOpenBox(ClientItem key, ClientItem box) =>
        IsLegacyBoxKeyItem(key) &&
        IsLegacyBoxItem(box) &&
        key.S.Shape - 10 == box.S.Shape;

    public void Reset()
    {
        ResetBoxInteractionState();
        _rareBoxAnimationActive = false;
        _rareBoxShow = false;
        _rareBoxAnimationArchive = RareBoxAnimationArchive.None;
        _rareBoxAnimationEffectBaseIndex = 0;
        _rareBoxAnimationFrame = 0;
        _rareBoxAnimationStepMs = 0;
    }

    private void ResetBoxInteractionState()
    {
        SelectedIndex = LegacyInitialItemIndex - 1;
        FlashRequested = false;
        GetRequested = false;
        _lastServerItemIndex = 0;
        _lastActionMs = 0;
        _lastFlashAdvanceMs = 0;
        _lastLightFlashMs = 0;
        _lightFlashOn = false;
        _flashBoxTimeMs = LegacyInitialFlashBoxTimeMs;
        _flashBoxCount = 0;
        FlashFrameIndex = 0;
        _pendingFlashFrameAdvanceMs = -1;
        _lastRareButtonFlashMs = 0;
        _rareButtonFlashFrame = 0;
        SelectionFlashActive = false;
    }

    public bool TrySelectBoxItem(ClientItem item, int bagIndex, bool logUi)
    {
        if (_world.BoxOpen || _keyAvailable || PreOpenVisible || !IsLegacyBoxItem(item))
            return false;

        if (!_world.TryRemoveBagItemBySlot(bagIndex, item.MakeIndex, out ClientItem removed) &&
            !_world.TryRemoveBagItemByMakeIndex(item.MakeIndex, out removed))
            removed = item;

        _openBoxItem = removed;
        _openBoxItemIndex = bagIndex;

        if (logUi)
            _log?.Invoke($"[box] selected box slot={bagIndex} makeIndex={removed.MakeIndex} '{removed.NameString}' shape={removed.S.Shape}");

        return true;
    }

    public bool TryCancelPreOpen(bool logUi)
    {
        if (!PreOpenVisible || _keyAvailable)
            return false;

        RestoreOpenBoxItem(logUi);
        return true;
    }

    public async Task<bool> TryOpenWithKeyAsync(ClientItem keyItem, int keyBagIndex, CancellationToken token)
    {
        if (!PreOpenVisible || _keyAvailable)
            return false;

        if (!IsLegacyBoxKeyItem(keyItem))
            return false;

        if (!CanKeyOpenBox(keyItem, _openBoxItem))
        {
            _log?.Invoke($"[box] key mismatch '{keyItem.NameString}' cannot open '{_openBoxItem.NameString}'");
            return false;
        }

        ClientItem key = keyItem;
        if (_world.TryRemoveBagItemBySlot(keyBagIndex, keyItem.MakeIndex, out ClientItem removed) ||
            _world.TryRemoveBagItemByMakeIndex(keyItem.MakeIndex, out removed))
            key = removed;

        _waitingKeyItem = key;
        _waitingKeyItemIndex = keyBagIndex;
        _keyAvailable = true;

        byte[] body = EncodeOpenBoxItem(_openBoxItem, key);

        try
        {
            await _sendClientBufferAsync(Grobal2.CM_OPENBOX, 0, 0, 0, 0, body, token).ConfigureAwait(false);
            _log?.Invoke($"[box] CM_OPENBOX box='{_openBoxItem.NameString}' key='{key.NameString}' boxMakeIndex={_openBoxItem.MakeIndex} keyMakeIndex={key.MakeIndex}");
            return true;
        }
        catch (Exception ex)
        {
            RestoreWaitingKeyItem(logUi: false);
            _keyAvailable = false;
            _log?.Invoke($"[box] CM_OPENBOX send failed: {ex.GetType().Name}: {ex.Message}");
            return true;
        }
    }

    public void Tick()
    {
        Tick(Environment.TickCount64);
    }

    public void Tick(long nowMs)
    {
        if (!_world.BoxOpen)
        {
            if (!PreOpenVisible)
                Reset();

            return;
        }

        AdvanceRareBoxOpenAnimation(nowMs);

        if ((uint)SelectedIndex >= SlotCount)
            SelectedIndex = LegacyInitialItemIndex - 1;

        if (_world.BoxServerItemIndex == 0 && _lastServerItemIndex != 0)
        {
            _lastServerItemIndex = 0;
            FlashRequested = false;
            GetRequested = false;
            SelectionFlashActive = false;
            _flashBoxTimeMs = LegacyInitialFlashBoxTimeMs;
            _flashBoxCount = 0;
        }

        if (_world.BoxServerItemIndex != 0 && _world.BoxServerItemIndex != _lastServerItemIndex)
        {
            _lastServerItemIndex = _world.BoxServerItemIndex;
            if (_world.BoxServerItemIndex is >= 1 and <= SlotCount)
            {
                SelectionFlashActive = true;
                FlashRequested = false;
                GetRequested = false;
                _flashBoxTimeMs = LegacyInitialFlashBoxTimeMs;
                _flashBoxCount = 0;
                _lastFlashAdvanceMs = nowMs;
            }
        }

        if (_world.BoxServerItemIndex != 0)
            FlashRequested = false;

        AdvanceFlashButtonFrame(nowMs);
        AdvanceRareButtonFlashFrame(nowMs);

        if (SelectionFlashActive)
            AdvanceSelectionFlash(nowMs);

        if (nowMs - _lastLightFlashMs > 300)
        {
            _lastLightFlashMs = nowMs;
            _lightFlashOn = !_lightFlashOn;
        }
    }

    public int GetSelectedIndexForUi()
    {
        if ((uint)SelectedIndex >= SlotCount)
            SelectedIndex = LegacyInitialItemIndex - 1;

        return SelectedIndex;
    }

    public bool CanClaimSlot(int slotIndex)
    {
        if (!_world.BoxOpen || GetRequested || SelectionFlashActive)
            return false;

        return _world.BoxServerItemIndex is >= 1 and <= SlotCount &&
               slotIndex == _world.BoxServerItemIndex - 1 &&
               SelectedIndex == slotIndex;
    }

    public void Close(bool logUi)
    {
        _world.CloseBox();
        ClearPreOpenState(restoreItems: true, logUi: false);
        Reset();

        if (logUi)
            _log?.Invoke("[box] closed");
    }

    public bool HandleServerOpenBox(int param, long nowMs)
    {
        int shape = param == 1 ? 6 : _openBoxItem.S.Shape;
        ClearPreOpenState(restoreItems: false, logUi: false);
        ResetBoxInteractionState();
        return StartRareBoxOpenAnimation(shape, nowMs);
    }

    public void HandleServerCloseBox(int recog)
    {
        FlashRequested = false;
        GetRequested = false;
        _lastActionMs = 0;

        if (recog != 0)
        {
            ClearPreOpenState(restoreItems: false, logUi: false);
            Reset();
        }
    }

    public void HandleServerSelectBoxFlash(long nowMs)
    {
        FlashRequested = false;
        GetRequested = false;
        _lastActionMs = 0;

        if (!_world.BoxOpen || _world.BoxServerItemIndex is < 1 or > SlotCount)
        {
            SelectionFlashActive = false;
            _lastServerItemIndex = _world.BoxServerItemIndex;
            return;
        }

        _lastServerItemIndex = _world.BoxServerItemIndex;
        SelectionFlashActive = true;
        _flashBoxTimeMs = LegacyInitialFlashBoxTimeMs;
        _flashBoxCount = 0;
        _lastFlashAdvanceMs = nowMs;
    }

    public void HandleServerOpenBoxFail()
    {
        ClearPreOpenState(restoreItems: true, logUi: true);
        Reset();
    }

    public void BeginFlashButtonDown(long nowMs)
    {
        if (!_world.BoxOpen || FlashRequested || GetRequested || SelectionFlashActive || _world.BoxServerItemIndex != 0)
            return;

        _pendingFlashFrameAdvanceMs = nowMs;
    }

    public void EndFlashButtonDown()
    {
        _pendingFlashFrameAdvanceMs = -1;
    }

    public Task HandleSlotClickAsync(int slotIndex, long nowMs, CancellationToken token)
    {
        _ = slotIndex;
        _ = nowMs;
        _ = token;
        return Task.CompletedTask;
    }

    public async Task HandleSlotDoubleClickAsync(int slotIndex, long nowMs, CancellationToken token)
    {
        if (!_world.BoxOpen)
            return;

        if ((uint)slotIndex >= SlotCount)
            return;

        if (!CanClaimSlot(slotIndex))
            return;

        await TryGetAsync(nowMs, token).ConfigureAwait(false);
    }

    public async Task TryFlashAsync(long nowMs, CancellationToken token)
    {
        if (!_world.BoxOpen)
            return;

        if (FlashRequested || GetRequested || SelectionFlashActive || _world.BoxServerItemIndex != 0)
            return;

        if (nowMs - _lastActionMs < 120)
            return;

        _lastActionMs = nowMs;
        FlashRequested = true;

        try
        {
            await _sendClientMessageAsync(Grobal2.CM_SELETEBOXFLASH, 0, 0, 0, 0, token).ConfigureAwait(false);
            _log?.Invoke("[box] CM_SELETEBOXFLASH");
        }
        catch (Exception ex)
        {
            FlashRequested = false;
            _log?.Invoke($"[box] CM_SELETEBOXFLASH send failed: {ex.GetType().Name}: {ex.Message}");
        }
    }

    public async Task TryGetAsync(long nowMs, CancellationToken token)
    {
        if (!_world.BoxOpen)
            return;

        if (GetRequested || SelectionFlashActive || _world.BoxServerItemIndex == 0)
            return;

        if (!CanClaimSlot(SelectedIndex))
            return;

        if (nowMs - _lastActionMs < 120)
            return;

        _lastActionMs = nowMs;
        GetRequested = true;

        try
        {
            await _sendClientMessageAsync(Grobal2.CM_GETBOXITEM, 0, 0, 0, 0, token).ConfigureAwait(false);
            _log?.Invoke("[box] CM_GETBOXITEM");
        }
        catch (Exception ex)
        {
            GetRequested = false;
            _log?.Invoke($"[box] CM_GETBOXITEM send failed: {ex.GetType().Name}: {ex.Message}");
        }
    }

    private void AdvanceSelectionFlash(long nowMs)
    {
        if (_world.BoxServerItemIndex is < 1 or > SlotCount)
        {
            SelectionFlashActive = false;
            return;
        }

        if (nowMs - _lastFlashAdvanceMs <= _flashBoxTimeMs)
            return;

        _lastFlashAdvanceMs = nowMs;

        SelectedIndex++;
        if (SelectedIndex > 7)
            SelectedIndex = 0;

        SoundRequested?.Invoke(LegacyFlashBoxSound);

        if (_flashBoxCount > 20)
            _flashBoxTimeMs += _flashBoxTimeMs / (FlashFrameIndex / 2 + 2);
        else
            _flashBoxTimeMs += (9 - FlashFrameIndex / 2) * 5;

        _flashBoxCount++;

        if (_flashBoxTimeMs > LegacyMaxFlashBoxTimeMs && SelectedIndex == _world.BoxServerItemIndex - 1)
            SelectionFlashActive = false;
    }

    private void AdvanceFlashButtonFrame(long nowMs)
    {
        if (_pendingFlashFrameAdvanceMs < 0 || nowMs - _pendingFlashFrameAdvanceMs <= 100)
            return;

        _pendingFlashFrameAdvanceMs = nowMs;
        FlashFrameIndex += 2;
        if (FlashFrameIndex > 16)
            FlashFrameIndex = 0;

        SoundRequested?.Invoke(LegacySelectBoxFlashSound);

        _flashBoxTimeMs = (16 - FlashFrameIndex) + 20;
    }

    private void AdvanceRareButtonFlashFrame(long nowMs)
    {
        if (nowMs - _lastRareButtonFlashMs <= 300)
            return;

        _lastRareButtonFlashMs = nowMs;
        _rareButtonFlashFrame++;
        if (_rareButtonFlashFrame > 3)
            _rareButtonFlashFrame = 0;
    }

    private bool StartRareBoxOpenAnimation(int shape, long nowMs)
    {
        _rareBoxAnimationArchive = RareBoxAnimationArchive.None;
        _rareBoxAnimationEffectBaseIndex = 0;
        _rareBoxAnimationFrame = 0;
        _rareBoxAnimationStepMs = nowMs;
        _rareBoxShow = false;

        if (shape is >= 2 and <= 5)
        {
            _rareBoxAnimationArchive = RareBoxAnimationArchive.WMain3;
            _rareBoxAnimationEffectBaseIndex = 521 + ((shape - 2) * 20);
        }
        else if (shape == 6)
        {
            _rareBoxAnimationArchive = RareBoxAnimationArchive.WMain2;
            _rareBoxAnimationEffectBaseIndex = 131;
        }
        else
        {
            _rareBoxAnimationActive = false;
            _rareBoxShow = true;
            return false;
        }

        _rareBoxAnimationActive = true;
        return true;
    }

    private void AdvanceRareBoxOpenAnimation(long nowMs)
    {
        if (!_rareBoxAnimationActive || _rareBoxShow)
            return;

        if (nowMs - _rareBoxAnimationStepMs <= LegacyOpenAnimationStepMs)
            return;

        _rareBoxAnimationStepMs = nowMs;
        _rareBoxAnimationFrame++;
        if (_rareBoxAnimationFrame > LegacyOpenAnimationFrameCount - 1)
        {
            _rareBoxAnimationFrame = 0;
            _rareBoxShow = true;
        }
    }

    private void ClearPreOpenState(bool restoreItems, bool logUi)
    {
        if (restoreItems)
        {
            RestoreOpenBoxItem(logUi);
            RestoreWaitingKeyItem(logUi);
        }
        else
        {
            _openBoxItem = default;
            _openBoxItemIndex = -1;
            _waitingKeyItem = default;
            _waitingKeyItemIndex = -1;
        }

        _keyAvailable = false;
    }

    private void RestoreOpenBoxItem(bool logUi)
    {
        ClientItem item = _openBoxItem;
        int index = _openBoxItemIndex;
        _openBoxItem = default;
        _openBoxItemIndex = -1;

        if (item.MakeIndex == 0)
            return;

        _world.RestoreBagItem(item, index);

        if (logUi)
            _log?.Invoke($"[box] restored box item slot={index} makeIndex={item.MakeIndex} '{item.NameString}'");
    }

    private void RestoreWaitingKeyItem(bool logUi)
    {
        ClientItem item = _waitingKeyItem;
        int index = _waitingKeyItemIndex;
        _waitingKeyItem = default;
        _waitingKeyItemIndex = -1;

        if (item.MakeIndex == 0)
            return;

        _world.RestoreBagItem(item, index);

        if (logUi)
            _log?.Invoke($"[box] restored key item slot={index} makeIndex={item.MakeIndex} '{item.NameString}'");
    }

    public static byte[] EncodeOpenBoxItem(ClientItem box, ClientItem key)
    {
        byte[] body = new byte[OpenBoxItemRecordSize];
        BinaryPrimitives.WriteInt32LittleEndian(body.AsSpan(0, sizeof(int)), box.MakeIndex);
        WritePascalItemName(body.AsSpan(sizeof(int), 1 + Grobal2.ItemNameLen), box.NameString);

        int keyOffset = sizeof(int) + 1 + Grobal2.ItemNameLen;
        BinaryPrimitives.WriteInt32LittleEndian(body.AsSpan(keyOffset, sizeof(int)), key.MakeIndex);
        WritePascalItemName(body.AsSpan(keyOffset + sizeof(int), 1 + Grobal2.ItemNameLen), key.NameString);
        return body;
    }

    private static void WritePascalItemName(Span<byte> destination, string value)
    {
        destination.Clear();
        if (destination.Length < 1 + Grobal2.ItemNameLen || string.IsNullOrEmpty(value))
            return;

        byte[] bytes = GbkEncoding.Instance.GetBytes(value);
        int len = Math.Min(bytes.Length, Grobal2.ItemNameLen);
        destination[0] = (byte)len;
        bytes.AsSpan(0, len).CopyTo(destination[1..]);
    }

    private static Func<ushort, int, ushort, ushort, ushort, CancellationToken, Task> SendMessageViaSession(MirClientSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        return session.SendClientMessageAsync;
    }

    private static Func<ushort, int, ushort, ushort, ushort, ReadOnlyMemory<byte>, CancellationToken, Task> SendBufferViaSession(MirClientSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        return (ident, recog, param, tag, series, body, token) =>
            session.SendClientBufferAsync(ident, recog, param, tag, series, body.Span, token);
    }
}
