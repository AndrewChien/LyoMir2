using System.Buffers.Binary;
using MirClient.Core.World;
using MirClient.Protocol;
using MirClient.Protocol.Packets;
using MirClient.Protocol.Text;

namespace MirClient.Core.Systems;

public sealed class YbDealPostDialogSystem
{
    public const int ItemSlotCount = 9;
    public const int DiamondSlot = 9;
    public const int TotalSlotCount = 10;
    public const int MaxPostEntries = 11;
    public const int TpsInfoSize = 1 + Grobal2.ItemNameLen + sizeof(int);

    private const long ActionCooldownMs = 250;

    private readonly MirClientSession _session;
    private readonly MirWorldState _world;
    private readonly Func<string> _selfNameProvider;
    private readonly Action<string>? _log;
    private readonly ClientItem[] _items = new ClientItem[TotalSlotCount];

    private long _lastActionMs;
    private int _diamondCount;

    public YbDealPostDialogSystem(
        MirClientSession session,
        MirWorldState world,
        Func<string> selfNameProvider,
        Action<string>? log = null)
    {
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _selfNameProvider = selfNameProvider ?? throw new ArgumentNullException(nameof(selfNameProvider));
        _log = log;
    }

    public bool Visible { get; private set; }
    public int MerchantId { get; private set; }
    public bool Waiting { get; private set; }
    public long LastSendMs { get; private set; }
    public string TargetName { get; private set; } = string.Empty;
    public string PriceText { get; private set; } = string.Empty;
    public string Status { get; private set; } = string.Empty;
    public ReadOnlySpan<ClientItem> Items => _items;
    public int DiamondCount => _diamondCount;
    public bool IsDiamondSlotSet => _diamondCount > 0;

    public void Open(int merchantId, bool logUi)
    {
        Close(restoreItems: true, logUi: false);

        Visible = true;
        MerchantId = merchantId;
        Waiting = false;
        LastSendMs = 0;
        TargetName = string.Empty;
        PriceText = string.Empty;
        Status = string.Empty;
        _lastActionMs = 0;
        _diamondCount = 0;
        Array.Clear(_items);

        if (logUi)
            _log?.Invoke($"[ybpost] dialog opened merchant={merchantId}");
    }

    public void Close(bool restoreItems, bool logUi)
    {
        if (restoreItems)
            RestoreAllItems();
        else
            Array.Clear(_items);

        Visible = false;
        MerchantId = 0;
        Waiting = false;
        LastSendMs = 0;
        TargetName = string.Empty;
        PriceText = string.Empty;
        Status = string.Empty;
        _lastActionMs = 0;
        _diamondCount = 0;

        if (logUi)
            _log?.Invoke("[ybpost] dialog closed");
    }

    public void SetTargetName(string value)
    {
        TargetName = TrimToMaxGbkBytes(value, Grobal2.ActorNameLen);
        Status = string.Empty;
    }

    public void SetPriceText(string value)
    {
        PriceText = TrimAsciiDigits(value, maxChars: 4);
        Status = string.Empty;
    }

    public bool SetDiamondCount(int count, bool logUi)
    {
        if (!Visible)
            return false;

        if (count <= 0)
        {
            _diamondCount = 0;
            Status = string.Empty;
            if (logUi)
                _log?.Invoke("[ybpost] diamond cleared");
            return true;
        }

        if (count > 9999)
        {
            Status = "[失败]：请输入合理的金刚石数量，在0~9999之间！";
            return false;
        }

        _diamondCount = count;
        Status = string.Empty;

        if (logUi)
            _log?.Invoke($"[ybpost] diamond count={count}");

        return true;
    }

    public bool TryTakeSlotItem(int slot, out ClientItem item, bool logUi)
    {
        item = default;
        if (!Visible || (uint)slot >= ItemSlotCount)
            return false;

        item = _items[slot];
        if (item.MakeIndex == 0)
            return false;

        _items[slot] = default;
        Status = string.Empty;

        if (logUi)
            _log?.Invoke($"[ybpost] picked slot={slot} makeIndex={item.MakeIndex} '{item.NameString}'");

        return true;
    }

    public bool HandleBagClick(int slotIndex, ClientItem clicked, bool logUi)
    {
        if (!Visible)
            return false;

        if (clicked.MakeIndex == 0 || string.IsNullOrWhiteSpace(clicked.NameString))
            return false;

        for (int i = 0; i < ItemSlotCount; i++)
        {
            if (_items[i].MakeIndex == clicked.MakeIndex)
                return true;
        }

        if (!TryPlaceDraggedItem(clicked, out int selectedSlot, logUi))
            return true;

        if (logUi)
            _log?.Invoke($"[ybpost] select bagSlot={slotIndex} -> slot={selectedSlot} makeIndex={clicked.MakeIndex} '{clicked.NameString}'");

        return true;
    }

    public bool TryPlaceDraggedItem(int slot, ClientItem dragged, out ClientItem displaced, bool logUi)
    {
        displaced = default;
        if (!Visible || (uint)slot >= ItemSlotCount)
            return false;

        if (dragged.MakeIndex == 0 || string.IsNullOrWhiteSpace(dragged.NameString))
            return false;

        ClientItem selected = dragged;
        if (_world.TryRemoveBagItemByMakeIndex(dragged.MakeIndex, out ClientItem removed))
            selected = removed;

        displaced = _items[slot];
        _items[slot] = selected;
        Status = string.Empty;

        if (logUi)
        {
            if (displaced.MakeIndex != 0)
                _log?.Invoke($"[ybpost] swapped slot={slot} in={selected.MakeIndex} out={displaced.MakeIndex}");
            else
                _log?.Invoke($"[ybpost] placed slot={slot} makeIndex={selected.MakeIndex} '{selected.NameString}'");
        }

        return true;
    }

    public bool TryPlaceDraggedItem(ClientItem dragged, out int slot, bool logUi)
    {
        return TryAddMovingItem(dragged, out slot, logUi);
    }

    public bool TryAddMovingItem(ClientItem dragged, out int slot, bool logUi)
    {
        slot = -1;
        if (!Visible || dragged.MakeIndex == 0 || string.IsNullOrWhiteSpace(dragged.NameString))
            return false;

        for (int i = 0; i < ItemSlotCount; i++)
        {
            if (_items[i].MakeIndex != 0)
                continue;

            if (!TryPlaceDraggedItem(i, dragged, out _, logUi))
                return false;

            slot = i;
            if (logUi)
                _log?.Invoke($"[ybpost] added moving item to first empty slot={slot} makeIndex={dragged.MakeIndex} '{dragged.NameString}'");

            return true;
        }

        Status = "[失败]：物品格已满！";
        return false;
    }

    public void RestoreDraggedItem(int preferredSlot, ClientItem item, bool logUi)
    {
        if (item.MakeIndex == 0)
            return;

        bool legacyMovingIndex = LegacyYbDealPostWindowRules.TryGetSlotFromMovingItemIndex(preferredSlot, out int legacySlot);
        int normalizedSlot = legacyMovingIndex
            ? legacySlot
            : ((uint)preferredSlot < ItemSlotCount ? preferredSlot : -1);

        if (legacyMovingIndex && Visible)
        {
            for (int i = 0; i < ItemSlotCount; i++)
            {
                if (_items[i].MakeIndex != 0)
                    continue;

                _items[i] = item;
                if (logUi)
                    _log?.Invoke($"[ybpost] dragged legacy item restored to first empty slot={i} source={preferredSlot} makeIndex={item.MakeIndex} '{item.NameString}'");
                return;
            }
        }

        if (Visible && normalizedSlot >= 0 && _items[normalizedSlot].MakeIndex == 0)
        {
            _items[normalizedSlot] = item;
            if (logUi)
                _log?.Invoke($"[ybpost] dragged item restored to slot={normalizedSlot} makeIndex={item.MakeIndex} '{item.NameString}'");
            return;
        }

        if (Visible)
        {
            for (int i = 0; i < ItemSlotCount; i++)
            {
                if (_items[i].MakeIndex != 0)
                    continue;

                _items[i] = item;
                if (logUi)
                    _log?.Invoke($"[ybpost] dragged item restored to empty slot={i} makeIndex={item.MakeIndex} '{item.NameString}'");
                return;
            }
        }

        _world.RestoreBagItem(item);
        if (logUi)
            _log?.Invoke($"[ybpost] dragged item restored to bag makeIndex={item.MakeIndex} '{item.NameString}'");
    }

    public bool HandleBagItemUpdated(ClientItem item, bool logUi)
    {
        if (item.MakeIndex == 0)
            return false;

        for (int i = 0; i < ItemSlotCount; i++)
        {
            if (_items[i].MakeIndex != item.MakeIndex)
                continue;

            _items[i] = item;
            if (logUi)
                _log?.Invoke($"[ybpost] selected item updated slot={i} makeIndex={item.MakeIndex} '{item.NameString}'");
            return true;
        }

        return false;
    }

    public bool HandleBagItemRemoved(ClientItem item, bool logUi)
    {
        if (item.MakeIndex == 0)
            return false;

        for (int i = 0; i < ItemSlotCount; i++)
        {
            if (_items[i].MakeIndex != item.MakeIndex)
                continue;

            _items[i] = default;
            Waiting = false;
            LastSendMs = 0;
            if (logUi)
                _log?.Invoke($"[ybpost] selected item removed slot={i} makeIndex={item.MakeIndex} '{item.NameString}'");
            return true;
        }

        return false;
    }

    public bool HandleCounterItemChanged(int makeIndex, int count, string name, bool logUi)
    {
        if (makeIndex == 0)
            return false;

        for (int i = 0; i < ItemSlotCount; i++)
        {
            ClientItem current = _items[i];
            if (current.MakeIndex != makeIndex || current.S.Overlap <= 0)
                continue;

            if (!string.Equals(current.NameString, name, StringComparison.Ordinal))
                continue;

            current.Dura = unchecked((ushort)Math.Clamp(count, 0, ushort.MaxValue));
            _items[i] = current;
            if (logUi)
                _log?.Invoke($"[ybpost] selected item counter changed slot={i} makeIndex={makeIndex} count={count} name='{name}'");
            return true;
        }

        return false;
    }

    public bool TryBuildPostSellBuffer(
        string targetName,
        int price,
        out byte[] buffer,
        out ushort tag,
        out string error)
    {
        buffer = Array.Empty<byte>();
        tag = 0;
        error = string.Empty;

        if (!ValidatePost(targetName, price, out error))
            return false;

        var entries = new List<(string Name, int Value)>(MaxPostEntries)
        {
            (targetName.Trim(), price)
        };

        for (int i = 0; i < ItemSlotCount; i++)
        {
            ClientItem item = _items[i];
            if (item.MakeIndex == 0 || string.IsNullOrWhiteSpace(item.NameString))
                continue;

            entries.Add((item.NameString.Trim(), item.MakeIndex));
        }

        if (IsDiamondSlotSet)
            entries.Add(("金刚石", DiamondCount));

        if (entries.Count > MaxPostEntries)
        {
            error = "[失败]：寄售物品数量过多！";
            return false;
        }

        buffer = new byte[entries.Count * TpsInfoSize];
        for (int i = 0; i < entries.Count; i++)
            WriteTpsInfo(buffer.AsSpan(i * TpsInfoSize, TpsInfoSize), entries[i].Name, entries[i].Value);

        tag = unchecked((ushort)entries.Count);
        return true;
    }

    public bool TrySendPostSell(CancellationToken token)
    {
        if (!Visible)
            return false;

        if (Waiting)
            return false;

        if (MerchantId <= 0)
        {
            Status = "[失败]：NPC准备未就绪，请重试！";
            _log?.Invoke("[ybpost] send ignored: merchant not set");
            return false;
        }

        if (!TryParsePrice(PriceText, out int price))
        {
            Status = "[失败]：请输入合理的元宝数量，在0~9999之间！";
            return false;
        }

        if (!TryBuildPostSellBuffer(TargetName, price, out byte[] buffer, out ushort tag, out string error))
        {
            Status = error;
            return false;
        }

        long nowMs = Environment.TickCount64;
        if (nowMs - _lastActionMs < ActionCooldownMs)
            return false;

        _lastActionMs = nowMs;
        Waiting = true;
        LastSendMs = nowMs;

        _ = _session.SendClientBufferAsync(Grobal2.CM_POSTSELL, MerchantId, 0, tag, 0, buffer, token)
            .ContinueWith(
                t =>
                {
                    Waiting = false;
                    _log?.Invoke($"[ybpost] CM_POSTSELL send failed: {t.Exception?.GetBaseException().Message}");
                },
                CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted,
                TaskScheduler.Default);

        Visible = false;
        Status = "已发送：元宝寄售";
        _log?.Invoke($"[ybpost] CM_POSTSELL merchant={MerchantId} target='{TargetName.Trim()}' price={price} tag={tag}");
        return true;
    }

    public void HandleServerResult(int code, bool logUi)
    {
        if (!Waiting && !HasSelectedItems())
            return;

        bool accepted = code == 1;
        if (accepted)
        {
            Array.Clear(_items);
            _diamondCount = 0;
        }
        else
        {
            RestoreAllItems();
        }

        Visible = false;
        Waiting = false;
        LastSendMs = 0;
        TargetName = string.Empty;
        PriceText = string.Empty;
        Status = string.Empty;
        MerchantId = 0;

        if (logUi)
        {
            _log?.Invoke(accepted
                ? "[ybpost] post accepted and pending items cleared"
                : $"[ybpost] post failed code={code}, detached items restored");
        }
    }

    public static void WriteTpsInfo(Span<byte> destination, string value, int nInt)
    {
        if (destination.Length < TpsInfoSize)
            throw new ArgumentException("Destination is too small.", nameof(destination));

        destination[..TpsInfoSize].Clear();
        WritePascalString(destination[..(1 + Grobal2.ItemNameLen)], value, Grobal2.ItemNameLen);
        BinaryPrimitives.WriteInt32LittleEndian(destination.Slice(1 + Grobal2.ItemNameLen, sizeof(int)), nInt);
    }

    public static string ReadTpsInfoString(ReadOnlySpan<byte> source)
    {
        if (source.Length < 1 + Grobal2.ItemNameLen)
            return string.Empty;

        int len = Math.Min((int)source[0], Grobal2.ItemNameLen);
        return len <= 0 ? string.Empty : GbkEncoding.Instance.GetString(source.Slice(1, len));
    }

    public static int ReadTpsInfoInt(ReadOnlySpan<byte> source)
    {
        if (source.Length < TpsInfoSize)
            return 0;

        return BinaryPrimitives.ReadInt32LittleEndian(source.Slice(1 + Grobal2.ItemNameLen, sizeof(int)));
    }

    private bool ValidatePost(string targetName, int price, out string error)
    {
        string trimmedTarget = targetName.Trim();
        int itemCount = CountRealItems();

        if (itemCount <= 0)
        {
            error = "[失败]：交易物品不能为空！";
            return false;
        }

        int targetBytes = GbkEncoding.Instance.GetByteCount(trimmedTarget);
        if (targetBytes <= 2 || targetBytes > 14)
        {
            error = "[失败]：对方角色名不正确！";
            return false;
        }

        string selfName = _selfNameProvider().Trim();
        if (!string.IsNullOrWhiteSpace(selfName) &&
            string.Equals(trimmedTarget, selfName, StringComparison.OrdinalIgnoreCase))
        {
            error = "[失败]：角色名不能是自己";
            return false;
        }

        if (price <= 0 || price > 9999)
        {
            error = "[失败]：请输入合理的元宝数量，在0~9999之间！";
            return false;
        }

        if (IsDiamondSlotSet && DiamondCount is <= 0 or > 9999)
        {
            error = "[失败]：请输入合理的金刚石数量，在0~9999之间！";
            return false;
        }

        error = string.Empty;
        return true;
    }

    private int CountRealItems()
    {
        int count = 0;
        for (int i = 0; i < ItemSlotCount; i++)
        {
            if (_items[i].MakeIndex != 0 && !string.IsNullOrWhiteSpace(_items[i].NameString))
                count++;
        }

        return count;
    }

    private void RestoreAllItems()
    {
        for (int i = 0; i < ItemSlotCount; i++)
        {
            ClientItem item = _items[i];
            if (item.MakeIndex != 0)
                _world.RestoreBagItem(item);
        }

        Array.Clear(_items);
        _diamondCount = 0;
    }

    private bool HasSelectedItems()
    {
        for (int i = 0; i < ItemSlotCount; i++)
        {
            if (_items[i].MakeIndex != 0 && !string.IsNullOrWhiteSpace(_items[i].NameString))
                return true;
        }

        return _diamondCount > 0;
    }

    private static bool TryParsePrice(string value, out int price)
    {
        price = 0;
        string trimmed = value.Trim();
        return trimmed.Length > 0 &&
               int.TryParse(trimmed, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out price);
    }

    private static string TrimAsciiDigits(string value, int maxChars)
    {
        if (string.IsNullOrEmpty(value) || maxChars <= 0)
            return string.Empty;

        Span<char> chars = stackalloc char[Math.Min(maxChars, value.Length)];
        int count = 0;
        for (int i = 0; i < value.Length && count < chars.Length; i++)
        {
            char c = value[i];
            if (c is >= '0' and <= '9')
                chars[count++] = c;
        }

        return new string(chars[..count]);
    }

    private static void WritePascalString(Span<byte> destination, string value, int size)
    {
        byte[] bytes = string.IsNullOrEmpty(value) ? Array.Empty<byte>() : GbkEncoding.Instance.GetBytes(TrimToMaxGbkBytes(value, size));
        int len = Math.Min(bytes.Length, size);

        destination[0] = unchecked((byte)len);
        if (len > 0)
            bytes.AsSpan(0, len).CopyTo(destination[1..]);
    }

    private static string TrimToMaxGbkBytes(string value, int maxBytes)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        string trimmed = value.Trim();
        while (trimmed.Length > 0 && GbkEncoding.Instance.GetByteCount(trimmed) > maxBytes)
            trimmed = trimmed[..^1];

        return trimmed;
    }

}
