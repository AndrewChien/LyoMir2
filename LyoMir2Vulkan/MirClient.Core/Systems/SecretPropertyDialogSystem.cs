using MirClient.Core.World;
using MirClient.Protocol;
using MirClient.Protocol.Packets;

namespace MirClient.Core.Systems;

public enum MirSecretPropertyDialogPage
{
    Decode = 1,
    MakeBook = 2,
    DecodeHelp = 3,
    MakeBookHelp = 4,
}

public sealed class SecretPropertyDialogSystem
{
    private const int ResultEffectFrameCount = 22;
    private const int ResultEffectFrameMs = 80;

    private readonly MirClientSession _session;
    private readonly MirWorldState _world;
    private readonly Action<string>? _log;

    private long _lastActionMs;

    public SecretPropertyDialogSystem(MirClientSession session, MirWorldState world, Action<string>? log = null)
    {
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _log = log;
    }

    public bool Visible { get; private set; }
    public MirSecretPropertyDialogPage Page { get; private set; } = MirSecretPropertyDialogPage.Decode;

    public ClientItem SelectedItem0 { get; private set; }
    public ClientItem SelectedItem1 { get; private set; }
    public int SelectedMakeIndex0 => SelectedItem0.MakeIndex;
    public int SelectedMakeIndex1 => SelectedItem1.MakeIndex;
    public int NextSelectSlot { get; private set; }

    public bool Waiting { get; private set; }
    public long LastSendMs { get; private set; }
    public long LastResultEffectMs { get; private set; }
    public bool LastResultEffectSuccess { get; private set; }
    public string Status { get; private set; } = string.Empty;

    public void Open(bool logUi)
    {
        if (!Visible)
        {
            Page = MirSecretPropertyDialogPage.Decode;
            ClearSelection(logUi: false);
            Status = DescribeHintCode(0) ?? string.Empty;
            Waiting = false;
            LastSendMs = 0;
            LastResultEffectMs = 0;
            LastResultEffectSuccess = false;
            _lastActionMs = 0;
        }

        Visible = true;

        if (logUi)
            _log?.Invoke("[ui] secret property dialog opened");
    }

    public void Close(bool logUi)
    {
        Visible = false;
        ClearSelection(logUi: false);
        Waiting = false;
        LastSendMs = 0;
        LastResultEffectMs = 0;
        LastResultEffectSuccess = false;
        _lastActionMs = 0;
        Status = string.Empty;

        if (logUi)
            _log?.Invoke("[ui] secret property dialog closed");
    }

    public void SetPage(MirSecretPropertyDialogPage page, bool logUi)
    {
        if ((uint)page is < 1u or > 4u)
            page = MirSecretPropertyDialogPage.Decode;

        if (Page == page &&
            Visible &&
            page is not (MirSecretPropertyDialogPage.DecodeHelp or MirSecretPropertyDialogPage.MakeBookHelp))
        {
            return;
        }

        bool pageChanged = Page != page;
        Page = page;
        RestoreSelectionForPage(page, pageChanged);
        Waiting = false;
        LastSendMs = 0;
        Status = page switch
        {
            MirSecretPropertyDialogPage.Decode => DescribeHintCode(0) ?? string.Empty,
            MirSecretPropertyDialogPage.MakeBook => "你可以把你对鉴宝的心得还有你的鉴定经验写在神秘卷轴上，这样的话，就可以帮助更多人解读神秘属性。",
            _ => string.Empty
        };

        if (logUi)
            _log?.Invoke($"[ui] secret property page: {(int)page}");
    }

    public void ToggleWorkPage(bool logUi)
    {
        SetPage(Page == MirSecretPropertyDialogPage.Decode ? MirSecretPropertyDialogPage.MakeBook : MirSecretPropertyDialogPage.Decode, logUi);
    }

    public void ClearSelection(bool logUi)
    {
        RestoreSlot(0);
        RestoreSlot(1);
        NextSelectSlot = 0;

        if (logUi)
            _log?.Invoke("[sp] selection cleared");
    }

    private void RestoreSelectionForPage(MirSecretPropertyDialogPage page, bool pageChanged)
    {
        switch (page)
        {
            case MirSecretPropertyDialogPage.Decode:
                if (pageChanged)
                    RestoreSlot(0);
                break;
            case MirSecretPropertyDialogPage.MakeBook:
                if (pageChanged)
                {
                    RestoreSlot(0);
                    RestoreSlot(1);
                }
                break;
            case MirSecretPropertyDialogPage.DecodeHelp:
            case MirSecretPropertyDialogPage.MakeBookHelp:
                RestoreSlot(0);
                RestoreSlot(1);
                break;
        }

        NextSelectSlot = 0;
    }

    public void ClearSlot(int slot, bool logUi)
    {
        int normalizedSlot = slot == 1 ? 1 : 0;
        if (Page == MirSecretPropertyDialogPage.Decode && normalizedSlot == 1)
            RestoreSlot(1);
        else
            RestoreSlot(0);

        NextSelectSlot = normalizedSlot;
        Status = string.Empty;

        if (logUi)
            _log?.Invoke($"[sp] slot {normalizedSlot} cleared");
    }

    public bool HandleBagClick(int slotIndex, ClientItem clicked, bool logUi)
    {
        if (!Visible)
            return false;

        if (clicked.MakeIndex == 0)
            return false;

        if (Page == MirSecretPropertyDialogPage.MakeBook)
        {
            if (!IsParchment(clicked))
            {
                Status = "[失败] 必须放入有效的羊皮卷！";
                return true;
            }

            SelectBagItemIntoSlot(0, clicked);
            RestoreSlot(1);
            NextSelectSlot = 0;
            Status = string.Empty;

            if (logUi)
                _log?.Invoke($"[sp] select parchment slot={slotIndex} makeIndex={clicked.MakeIndex} '{clicked.NameString}'");

            return true;
        }

        if (Page != MirSecretPropertyDialogPage.Decode)
            return true;

        if (IsSecretScroll(clicked))
        {
            SelectBagItemIntoSlot(1, clicked);
            NextSelectSlot = 0;
            Status = string.Empty;

            if (logUi)
                _log?.Invoke($"[sp] select secret scroll slot={slotIndex} makeIndex={clicked.MakeIndex} '{clicked.NameString}'");

            return true;
        }

        if (!IsSecretReadableEquipment(clicked))
        {
            Status = "[失败] 必须放入有“神秘属性(待解读)”的装备！";
            return true;
        }

        SelectBagItemIntoSlot(0, clicked);
        NextSelectSlot = 1;
        Status = string.Empty;
        AutoSelectSecretScroll(exceptMakeIndex: SelectedMakeIndex0);

        if (logUi)
            _log?.Invoke($"[sp] select secret item slot={slotIndex} makeIndex={clicked.MakeIndex} '{clicked.NameString}'");

        return true;
    }

    public bool TryTakeSlotItem(int slot, out ClientItem item, bool logUi)
    {
        item = default;
        if (!Visible || Page is MirSecretPropertyDialogPage.DecodeHelp or MirSecretPropertyDialogPage.MakeBookHelp)
            return false;

        int normalizedSlot = slot == 1 ? 1 : 0;
        if (Page == MirSecretPropertyDialogPage.MakeBook)
            normalizedSlot = 0;

        item = GetSlotItem(normalizedSlot);
        if (item.MakeIndex == 0)
            return false;

        SetSlotItem(normalizedSlot, default);
        NextSelectSlot = normalizedSlot;
        RefreshAfterSlotPlacement(normalizedSlot);

        if (logUi)
            _log?.Invoke($"[sp] slot {normalizedSlot} picked makeIndex={item.MakeIndex} '{item.NameString}'");

        return true;
    }

    public bool TryPlaceDraggedItem(int slot, ClientItem dragged, out ClientItem displaced, bool logUi)
    {
        displaced = default;
        if (!Visible)
            return false;

        if (dragged.MakeIndex == 0)
            return false;

        int normalizedSlot = slot == 1 ? 1 : 0;
        if (Page == MirSecretPropertyDialogPage.MakeBook)
            normalizedSlot = 0;

        if (!CanPlaceDraggedItem(normalizedSlot, dragged, out string failure))
        {
            Status = failure;
            if (logUi)
                _log?.Invoke($"[sp] slot {normalizedSlot} rejected makeIndex={dragged.MakeIndex} '{dragged.NameString}': {failure}");
            return false;
        }

        ClientItem selected = dragged;
        if (_world.TryRemoveBagItemByMakeIndex(dragged.MakeIndex, out ClientItem removed))
            selected = removed;

        displaced = GetSlotItem(normalizedSlot);
        SetSlotItem(normalizedSlot, selected);
        NextSelectSlot = Page == MirSecretPropertyDialogPage.Decode && normalizedSlot == 0 ? 1 : 0;
        RefreshAfterSlotPlacement(normalizedSlot);

        if (logUi)
        {
            if (displaced.MakeIndex != 0)
                _log?.Invoke($"[sp] slot {normalizedSlot} swapped in makeIndex={selected.MakeIndex} out makeIndex={displaced.MakeIndex}");
            else
                _log?.Invoke($"[sp] slot {normalizedSlot} placed makeIndex={selected.MakeIndex} '{selected.NameString}'");
        }

        return true;
    }

    public void RestoreDraggedItem(int slot, ClientItem item, bool logUi)
    {
        if (item.MakeIndex == 0)
            return;

        int normalizedSlot = slot == 1 ? 1 : 0;
        if (Page == MirSecretPropertyDialogPage.MakeBook)
            normalizedSlot = 0;

        if (!Visible || GetSlotItem(normalizedSlot).MakeIndex != 0 || !CanPlaceDraggedItem(normalizedSlot, item, out _))
        {
            _world.RestoreBagItem(item);
            if (logUi)
                _log?.Invoke($"[sp] dragged item restored to bag makeIndex={item.MakeIndex} '{item.NameString}'");
            return;
        }

        SetSlotItem(normalizedSlot, item);
        RefreshAfterSlotPlacement(normalizedSlot);

        if (logUi)
            _log?.Invoke($"[sp] dragged item restored to slot {normalizedSlot} makeIndex={item.MakeIndex} '{item.NameString}'");
    }

    public void TrySendPrimary(CancellationToken token)
    {
        if (!Visible)
            return;

        if (Page == MirSecretPropertyDialogPage.Decode)
            TrySendDecode(token);
        else if (Page == MirSecretPropertyDialogPage.MakeBook)
            TrySendMakeBook(1, token);
    }

    public void TrySendMakeBook(int level, CancellationToken token)
    {
        if (!Visible || Page != MirSecretPropertyDialogPage.MakeBook)
            return;

        level = Math.Clamp(level, 1, 4);

        ClientItem parchment = SelectedItem0;
        if (parchment.MakeIndex == 0)
        {
            Status = "[失败] 请放入羊皮卷。";
            return;
        }

        if (!IsParchment(parchment))
        {
            Status = "[失败] 必须放入有效的羊皮卷！";
            return;
        }

        if (!TryBeginSend())
            return;

        int makeIndex = parchment.MakeIndex;
        _ = _session.SendClientMessageAsync(Grobal2.CM_SecretProperty, makeIndex, 0, 0, (ushort)level, token)
            .ContinueWith(
                t => _log?.Invoke($"[sp] CM_SecretProperty(make) send failed: {t.Exception?.GetBaseException().Message}"),
                CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted,
                TaskScheduler.Default);

        Status = $"已发送：制作{level}级神秘卷轴";
        _log?.Invoke($"[sp] CM_SecretProperty make parchment={makeIndex} level={level}");
    }

    public void HandleServerResult(int recog, bool logUi)
    {
        Waiting = false;
        LastSendMs = 0;

        int hintCode = RecogToHintCode(recog);
        if (hintCode > 0 && DescribeHintCode(hintCode) is { } hint)
            Status = hint;

        if (recog is 0 or 2)
            BeginResultEffect(success: true);
        else if (recog is -6 or -13 or -14)
            BeginResultEffect(success: false);

        if (logUi)
            _log?.Invoke($"[sp] result recog={recog} status='{Status}'");
    }

    public bool HandleBagItemUpdated(ClientItem item, bool logUi)
    {
        if (item.MakeIndex == 0)
            return false;

        bool updated = false;
        if (SelectedItem0.MakeIndex == item.MakeIndex)
        {
            SelectedItem0 = item;
            updated = true;
        }

        if (SelectedItem1.MakeIndex == item.MakeIndex)
        {
            SelectedItem1 = item;
            updated = true;
        }

        if (updated && logUi)
            _log?.Invoke($"[sp] selected item updated makeIndex={item.MakeIndex} '{item.NameString}'");

        return updated;
    }

    public bool HandleBagItemRemoved(ClientItem item, bool logUi)
    {
        if (item.MakeIndex == 0)
            return false;

        bool removed = false;
        if (SelectedItem0.MakeIndex == item.MakeIndex)
        {
            SelectedItem0 = default;
            removed = true;
        }

        if (SelectedItem1.MakeIndex == item.MakeIndex)
        {
            SelectedItem1 = default;
            removed = true;
        }

        if (removed)
        {
            Waiting = false;
            LastSendMs = 0;
            if (logUi)
                _log?.Invoke($"[sp] selected item removed makeIndex={item.MakeIndex} '{item.NameString}'");
        }

        return removed;
    }

    public bool HandleCounterItemChanged(int makeIndex, int count, string name, bool logUi)
    {
        if (makeIndex == 0)
            return false;

        bool changed = false;
        if (TryApplyCounterChange(SelectedItem0, makeIndex, count, name, out ClientItem slot0))
        {
            SelectedItem0 = slot0;
            changed = true;
        }

        if (TryApplyCounterChange(SelectedItem1, makeIndex, count, name, out ClientItem slot1))
        {
            SelectedItem1 = slot1;
            changed = true;
        }

        if (changed && logUi)
            _log?.Invoke($"[sp] selected item counter changed makeIndex={makeIndex} count={count} name='{name}'");

        return changed;
    }

    public bool TryGetResultEffectImageIndex(long nowMs, out int imageIndex)
    {
        imageIndex = 0;
        if (LastResultEffectMs <= 0)
            return false;

        long elapsed = nowMs - LastResultEffectMs;
        if (elapsed < 0 || elapsed >= ResultEffectFrameCount * ResultEffectFrameMs)
            return false;

        int frame = (int)Math.Clamp(elapsed / ResultEffectFrameMs, 0, ResultEffectFrameCount - 1);
        imageIndex = (LastResultEffectSuccess ? 1000 : 1030) + frame;
        return true;
    }

    public static string? DescribeHintCode(int hintCode) => hintCode switch
    {
        0 => "你可以跟别人购买神秘卷轴，也可以自己制作神秘卷轴来解读宝物的神秘属性。",
        1 => "这次解读不幸失败，解读幸运值、神秘卷轴的等级和熟练度过低可能导致解读失败，不要失望，再接再厉吧。",
        2 => "找不到鉴定物品或卷轴",
        3 => "没有可鉴定的神秘属性",
        4 => "装备不符合神秘解读要求",
        5 => "卷轴类型不符合",
        6 => "卷轴等级不符合",
        7 => "借助神秘卷轴的帮助，已经帮你解读出了一个神秘属性",
        10 => "神秘卷轴制作成功。",
        11 => "这次制作不幸的失败了，可能是因为你的神秘解读技能等级还不够高，或者是你制作的卷轴等级太高了",
        12 => "找不到羊皮卷。",
        13 => "请放入羊皮卷。",
        14 => "精力值不够。",
        15 => "没有解读技能，制作失败。",
        _ => null
    };

    private void TrySendDecode(CancellationToken token)
    {
        ClientItem item = SelectedItem0;
        ClientItem scroll = SelectedItem1;

        if (item.MakeIndex == 0)
        {
            Status = "[失败] 缺少待解读物品。";
            return;
        }

        if (scroll.MakeIndex == 0)
        {
            Status = "[失败] 缺少神秘卷轴。";
            return;
        }

        if (item.MakeIndex == scroll.MakeIndex)
        {
            Status = "[失败] 物品选择重复。";
            return;
        }

        if (!IsSecretReadableEquipment(item))
        {
            Status = "[失败] 必须放入有“神秘属性(待解读)”的装备！";
            return;
        }

        if (!IsSecretScroll(scroll))
        {
            Status = "[失败] 必须放入有效的神秘卷轴！";
            return;
        }

        if (!TryBeginSend())
            return;

        int itemMakeIndex = item.MakeIndex;
        int scrollMakeIndex = scroll.MakeIndex;
        ushort lo = unchecked((ushort)(scrollMakeIndex & 0xFFFF));
        ushort hi = unchecked((ushort)((scrollMakeIndex >> 16) & 0xFFFF));

        _ = _session.SendClientMessageAsync(Grobal2.CM_SecretProperty, itemMakeIndex, lo, hi, 0, token)
            .ContinueWith(
                t => _log?.Invoke($"[sp] CM_SecretProperty(decode) send failed: {t.Exception?.GetBaseException().Message}"),
                CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted,
                TaskScheduler.Default);

        Status = "已发送：神秘属性解读";
        _log?.Invoke($"[sp] CM_SecretProperty decode item={itemMakeIndex} scroll={scrollMakeIndex}");
    }

    private bool TryBeginSend()
    {
        if (Waiting)
            return false;

        long nowMs = Environment.TickCount64;
        if (nowMs - _lastActionMs < 250)
            return false;

        _lastActionMs = nowMs;
        LastSendMs = nowMs;
        Waiting = true;
        return true;
    }

    private void SelectBagItemIntoSlot(int slot, ClientItem clicked)
    {
        if (clicked.MakeIndex == 0)
            return;

        int normalizedSlot = slot == 1 ? 1 : 0;
        if (GetSlotItem(normalizedSlot).MakeIndex == clicked.MakeIndex)
            return;

        RestoreSlot(normalizedSlot);

        ClientItem selected = clicked;
        if (_world.TryRemoveBagItemByMakeIndex(clicked.MakeIndex, out ClientItem removed))
            selected = removed;

        SetSlotItem(normalizedSlot, selected);
    }

    private void AutoSelectSecretScroll(int exceptMakeIndex)
    {
        if (SelectedItem1.MakeIndex != 0 && IsSecretScroll(SelectedItem1))
            return;

        RestoreSlot(1);

        ReadOnlySpan<ClientItem> bagSlots = _world.BagSlots;
        for (int i = bagSlots.Length - 1; i >= 6; i--)
        {
            ClientItem item = bagSlots[i];
            if (item.MakeIndex == 0 || item.MakeIndex == exceptMakeIndex || !IsSecretScroll(item))
                continue;

            SelectBagItemIntoSlot(1, item);
            break;
        }
    }

    private bool CanPlaceDraggedItem(int slot, ClientItem item, out string failure)
    {
        failure = string.Empty;

        if (Page == MirSecretPropertyDialogPage.Decode)
        {
            if (slot == 0 && !IsSecretReadableEquipment(item))
            {
                failure = "[失败] 必须放入有“神秘属性(待解读)”的装备！";
                return false;
            }

            if (slot == 1 && !IsSecretScroll(item))
            {
                failure = "[失败] 必须放入有效的神秘卷轴！";
                return false;
            }

            return true;
        }

        if (Page == MirSecretPropertyDialogPage.MakeBook)
        {
            if (slot != 0 || !IsParchment(item))
            {
                failure = "[失败] 必须放入有效的羊皮卷！";
                return false;
            }

            return true;
        }

        failure = string.Empty;
        return false;
    }

    private void RefreshAfterSlotPlacement(int slot)
    {
        if (Page == MirSecretPropertyDialogPage.Decode)
        {
            if (slot == 0)
                AutoSelectSecretScroll(exceptMakeIndex: SelectedMakeIndex0);

            Status = string.Empty;
            return;
        }

        if (Page == MirSecretPropertyDialogPage.MakeBook)
        {
            RestoreSlot(1);
            Status = string.Empty;
        }
    }

    private void RestoreSlot(int slot)
    {
        int normalizedSlot = slot == 1 ? 1 : 0;
        ClientItem item = GetSlotItem(normalizedSlot);
        if (item.MakeIndex != 0)
            _world.RestoreBagItem(item);

        SetSlotItem(normalizedSlot, default);
    }

    private ClientItem GetSlotItem(int slot) => slot == 1 ? SelectedItem1 : SelectedItem0;

    private void SetSlotItem(int slot, ClientItem item)
    {
        if (slot == 1)
            SelectedItem1 = item;
        else
            SelectedItem0 = item;
    }

    private void BeginResultEffect(bool success)
    {
        LastResultEffectSuccess = success;
        LastResultEffectMs = Environment.TickCount64;
    }

    private static int RecogToHintCode(int recog) => recog switch
    {
        0 => 7,
        2 => 10,
        -1 => 2,
        -2 => 4,
        -3 => 5,
        -4 => 3,
        -5 => 6,
        -6 => 1,
        -10 => 12,
        -11 => 13,
        -12 => 14,
        -13 => 15,
        -14 => 11,
        _ => -1
    };

    private static bool IsSecretScroll(in ClientItem item) => item.S.StdMode == 56 && item.S.Shape == 0;

    private static bool IsParchment(in ClientItem item) => item.S.StdMode == 41 && item.S.Shape == 50;

    private static bool IsSecretReadableEquipment(in ClientItem item)
    {
        byte stdMode = item.S.StdMode;
        if (stdMode is not (5 or 6 or 10 or 11 or 12 or 13 or 15 or 16 or 17 or 18 or 19 or 20 or 21 or 22 or 23 or 24 or 26 or 27 or 28 or 29 or 30))
            return false;

        Evaluation eva = item.S.Eva;
        if (eva.AdvAbilMax == 0)
            return false;

        int knownCount = 0;
        for (int i = eva.BaseMax; i < 8; i++)
        {
            if (eva.GetAbil(i).Value == 0)
                break;

            knownCount++;
        }

        knownCount += CountBits(eva.AdvAbil);
        knownCount += CountBits(eva.SpSkill);
        return eva.AdvAbilMax > knownCount;
    }

    private static int CountBits(byte value)
    {
        int count = 0;
        int v = value;
        while (v != 0)
        {
            count += v & 1;
            v >>= 1;
        }

        return count;
    }

    private static bool TryApplyCounterChange(ClientItem current, int makeIndex, int count, string name, out ClientItem updated)
    {
        updated = current;
        if (current.MakeIndex != makeIndex || current.S.Overlap <= 0)
            return false;

        if (!string.Equals(current.NameString, name, StringComparison.Ordinal))
            return false;

        updated.Dura = unchecked((ushort)Math.Clamp(count, 0, ushort.MaxValue));
        return true;
    }
}
