using MirClient.Core.World;
using MirClient.Protocol;
using MirClient.Protocol.Packets;

namespace MirClient.Core.Systems;

public enum MirTreasureDialogMode
{
    Identify = 1,
    Exchange = 2,
}

public sealed class TreasureDialogSystem
{
    private const int ResultEffectFrameCount = 22;
    private const int ResultEffectFrameMs = 80;

    private readonly MirClientSession _session;
    private readonly MirWorldState _world;
    private readonly Action<string>? _log;

    private long _lastActionMs;
    private int _lastResultEffectBaseImageIndex;

    public TreasureDialogSystem(MirClientSession session, MirWorldState world, Action<string>? log = null)
    {
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _log = log;
    }

    public bool Visible { get; private set; }
    public MirTreasureDialogMode Mode { get; private set; } = MirTreasureDialogMode.Identify;

    public ClientItem SelectedItem0 { get; private set; }
    public ClientItem SelectedItem1 { get; private set; }
    public int SelectedMakeIndex0 => SelectedItem0.MakeIndex;
    public int SelectedMakeIndex1 => SelectedItem1.MakeIndex;
    public int NextSelectSlot { get; private set; }

    public bool Waiting { get; private set; }
    public long LastSendMs { get; private set; }
    public long LastResultEffectMs { get; private set; }
    public string Status { get; private set; } = string.Empty;
    public string? PendingLegacyDMessage { get; private set; }

    public void Open(bool logUi)
    {
        ClearSelection(logUi: false);
        Visible = true;
        Mode = MirTreasureDialogMode.Identify;
        Waiting = false;
        LastSendMs = 0;
        LastResultEffectMs = 0;
        _lastResultEffectBaseImageIndex = 0;
        Status = DescribeIdentifyHint(0);
        PendingLegacyDMessage = null;
        _lastActionMs = 0;

        if (logUi)
            _log?.Invoke("[ui] treasure dialog opened");
    }

    public void Close(bool logUi)
    {
        Visible = false;
        ClearSelection(logUi: false);
        Waiting = false;
        LastSendMs = 0;
        LastResultEffectMs = 0;
        _lastResultEffectBaseImageIndex = 0;
        Status = string.Empty;
        PendingLegacyDMessage = null;
        _lastActionMs = 0;

        if (logUi)
            _log?.Invoke("[ui] treasure dialog closed");
    }

    public void Toggle(bool logUi)
    {
        if (Visible)
            Close(logUi);
        else
            Open(logUi);
    }

    public void ClearSelection(bool logUi)
    {
        RestoreSlot(0);
        RestoreSlot(1);
        NextSelectSlot = 0;
        Status = Mode == MirTreasureDialogMode.Exchange ? DescribeExchangeHint(0) : DescribeIdentifyHint(0);
        PendingLegacyDMessage = null;

        if (logUi)
            _log?.Invoke("[ti] selection cleared");
    }

    public void ClearSlot(int slot, bool logUi)
    {
        int normalizedSlot = slot == 1 ? 1 : 0;
        RestoreSlot(normalizedSlot);

        NextSelectSlot = normalizedSlot;
        Status = Mode == MirTreasureDialogMode.Exchange
            ? (SelectedItem0.MakeIndex == 0 ? DescribeExchangeHint(0) : DescribeExchangeHint(1, item: SelectedItem0))
            : (SelectedItem0.MakeIndex == 0 ? DescribeIdentifyHint(0) : DescribeIdentifyHint(1, item: SelectedItem0));
        PendingLegacyDMessage = null;

        if (logUi)
            _log?.Invoke($"[ti] slot {normalizedSlot} cleared");
    }

    public void SetMode(MirTreasureDialogMode mode, bool logUi)
    {
        if (Mode == mode && Visible)
            return;

        Mode = mode;
        ClearSelection(logUi: false);
        Waiting = false;
        LastSendMs = 0;
        PendingLegacyDMessage = null;

        if (logUi)
            _log?.Invoke($"[ui] treasure mode: {mode}");
    }

    public void ToggleMode(bool logUi)
    {
        SetMode(Mode == MirTreasureDialogMode.Identify ? MirTreasureDialogMode.Exchange : MirTreasureDialogMode.Identify, logUi);
    }

    public bool HandleBagClick(int slotIndex, ClientItem clicked, bool logUi)
    {
        if (!Visible)
            return false;

        if (clicked.MakeIndex == 0)
            return false;

        if (Mode == MirTreasureDialogMode.Exchange)
            return HandleExchangeBagClick(slotIndex, clicked, logUi);

        return HandleIdentifyBagClick(slotIndex, clicked, logUi);
    }

    public bool TryTakeSlotItem(int slot, out ClientItem item, bool logUi)
    {
        item = default;
        if (!Visible)
            return false;

        int normalizedSlot = slot == 1 ? 1 : 0;
        item = GetSlotItem(normalizedSlot);
        if (item.MakeIndex == 0)
            return false;

        SetSlotItem(normalizedSlot, default);
        NextSelectSlot = normalizedSlot;
        Status = Mode == MirTreasureDialogMode.Exchange
            ? (SelectedItem0.MakeIndex == 0 ? DescribeExchangeHint(0) : DescribeExchangeHint(1, item: SelectedItem0))
            : (SelectedItem0.MakeIndex == 0 ? DescribeIdentifyHint(0) : DescribeIdentifyHint(1, item: SelectedItem0));

        if (logUi)
            _log?.Invoke($"[ti] slot {normalizedSlot} picked makeIndex={item.MakeIndex} '{item.NameString}'");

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
        PendingLegacyDMessage = null;
        if (!CanPlaceDraggedItem(normalizedSlot, dragged, out string failure))
        {
            Status = failure;
            if (Mode == MirTreasureDialogMode.Identify &&
                normalizedSlot == 1 &&
                failure == LegacyTreasureIdentifyDialogRules.InvalidIdentifyBookMessage)
            {
                PendingLegacyDMessage = failure;
            }

            if (logUi)
                _log?.Invoke($"[ti] slot {normalizedSlot} rejected makeIndex={dragged.MakeIndex} '{dragged.NameString}': {failure}");
            return false;
        }

        ClientItem selected = dragged;
        if (_world.TryRemoveBagItemByMakeIndex(dragged.MakeIndex, out ClientItem removed))
            selected = removed;

        displaced = GetSlotItem(normalizedSlot);
        SetSlotItem(normalizedSlot, selected);
        NextSelectSlot = normalizedSlot ^ 1;
        RefreshAfterSlotPlacement(normalizedSlot);

        if (logUi)
        {
            if (displaced.MakeIndex != 0)
                _log?.Invoke($"[ti] slot {normalizedSlot} swapped in makeIndex={selected.MakeIndex} out makeIndex={displaced.MakeIndex}");
            else
                _log?.Invoke($"[ti] slot {normalizedSlot} placed makeIndex={selected.MakeIndex} '{selected.NameString}'");
        }

        return true;
    }

    public void RestoreDraggedItem(int slot, ClientItem item, bool logUi)
    {
        if (item.MakeIndex == 0)
            return;

        int normalizedSlot = slot == 1 ? 1 : 0;
        if (!Visible || GetSlotItem(normalizedSlot).MakeIndex != 0 || !CanPlaceDraggedItem(normalizedSlot, item, out _))
        {
            _world.RestoreBagItem(item);
            if (logUi)
                _log?.Invoke($"[ti] dragged item restored to bag makeIndex={item.MakeIndex} '{item.NameString}'");
            return;
        }

        SetSlotItem(normalizedSlot, item);
        RefreshAfterSlotPlacement(normalizedSlot);

        if (logUi)
            _log?.Invoke($"[ti] dragged item restored to slot {normalizedSlot} makeIndex={item.MakeIndex} '{item.NameString}'");
    }

    private bool HandleIdentifyBagClick(int slotIndex, ClientItem clicked, bool logUi)
    {
        if (IsIdentifyBook(clicked))
        {
            SelectBagItemIntoSlot(1, clicked);
            NextSelectSlot = 0;
            Status = SelectedItem0.MakeIndex == 0 ? DescribeIdentifyHint(0) : DescribeIdentifyHint(1, item: SelectedItem0);

            if (logUi)
                _log?.Invoke($"[ti] select identify book bagSlot={slotIndex} makeIndex={clicked.MakeIndex} '{clicked.NameString}'");

            return true;
        }

        SelectBagItemIntoSlot(0, clicked);
        NextSelectSlot = 1;
        Status = DescribeIdentifyHint(1, item: SelectedItem0);
        AutoSelectTreasureBook(exceptMakeIndex: SelectedMakeIndex0);

        if (logUi)
            _log?.Invoke($"[ti] select treasure item bagSlot={slotIndex} makeIndex={clicked.MakeIndex} '{clicked.NameString}'");

        return true;
    }

    private bool CanPlaceDraggedItem(int slot, ClientItem item, out string failure)
    {
        failure = string.Empty;

        if (Mode == MirTreasureDialogMode.Identify)
        {
            if (slot == 1 && !IsIdentifyBook(item))
            {
                failure = LegacyTreasureIdentifyDialogRules.InvalidIdentifyBookMessage;
                return false;
            }

            return true;
        }

        if (slot == 0 && item.S.Eva.EvaTimes == 0)
        {
            failure = DescribeExchangeHint(6);
            return false;
        }

        if (slot == 1 && !IsExchangeCharm(item))
        {
            failure = DescribeExchangeHint(7);
            return false;
        }

        return true;
    }

    private void RefreshAfterSlotPlacement(int slot)
    {
        if (Mode == MirTreasureDialogMode.Identify)
        {
            if (slot == 0)
                AutoSelectTreasureBook(exceptMakeIndex: SelectedMakeIndex0);

            Status = SelectedItem0.MakeIndex == 0 ? DescribeIdentifyHint(0) : DescribeIdentifyHint(1, item: SelectedItem0);
            return;
        }

        if (slot == 0)
            AutoSelectExchangeCharm(exceptMakeIndex: SelectedMakeIndex0);

        Status = SelectedItem0.MakeIndex == 0 ? DescribeExchangeHint(0) : DescribeExchangeHint(1, item: SelectedItem0);
    }

    private bool HandleExchangeBagClick(int slotIndex, ClientItem clicked, bool logUi)
    {
        if (IsExchangeCharm(clicked))
        {
            SelectBagItemIntoSlot(1, clicked);
            NextSelectSlot = 0;
            Status = SelectedItem0.MakeIndex == 0 ? DescribeExchangeHint(0) : DescribeExchangeHint(1, item: SelectedItem0);

            if (logUi)
                _log?.Invoke($"[ti] select exchange charm bagSlot={slotIndex} makeIndex={clicked.MakeIndex} '{clicked.NameString}'");

            return true;
        }

        if (clicked.S.Eva.EvaTimes == 0)
        {
            Status = DescribeExchangeHint(6);
            return true;
        }

        SelectBagItemIntoSlot(0, clicked);
        NextSelectSlot = 1;
        Status = DescribeExchangeHint(1, item: SelectedItem0);
        AutoSelectExchangeCharm(exceptMakeIndex: SelectedMakeIndex0);


        if (logUi)
            _log?.Invoke($"[ti] select exchange item bagSlot={slotIndex} makeIndex={clicked.MakeIndex} '{clicked.NameString}'");

        return true;
    }

    public void TrySendPrimary(CancellationToken token)
    {
        PendingLegacyDMessage = null;

        if (!Visible)
            return;

        if (Mode == MirTreasureDialogMode.Exchange)
            TrySendExchangeItem(token);
        else
            TrySendTreasureIdentify(series: 0, token);
    }

    public void TrySendSecondary(CancellationToken token)
    {
        PendingLegacyDMessage = null;

        if (!Visible)
            return;

        if (Mode == MirTreasureDialogMode.Exchange)
        {
            Status = "更换页没有高级鉴定。";
            return;
        }

        TrySendTreasureIdentify(series: 1, token);
    }

    private void TrySendTreasureIdentify(ushort series, CancellationToken token)
    {
        ClientItem item = SelectedItem0;
        ClientItem book = SelectedItem1;

        if (item.MakeIndex == 0 || book.MakeIndex == 0)
        {
            Status = LegacyTreasureIdentifyDialogRules.EmptyItemMessage;
            if (series == 0)
                PendingLegacyDMessage = Status;
            return;
        }

        if (item.MakeIndex == book.MakeIndex)
        {
            Status = "[失败] 物品选择重复。";
            return;
        }

        if (item.S.Eva.EvaTimesMax == 0)
        {
            Status = DescribeIdentifyHint(1, item: item);
            return;
        }

        if (item.S.Eva.EvaTimes >= item.S.Eva.EvaTimesMax)
        {
            Status = DescribeIdentifyHint(1, item: item);
            return;
        }

        if (!IsIdentifyBook(book))
        {
            SetPendingLegacyDMessage(LegacyTreasureIdentifyDialogRules.InvalidIdentifyBookMessage);
            return;
        }

        int expectedShape = GetExpectedTreasureBookShape(item);
        if (expectedShape is < 1 or > 3 || book.S.Shape != expectedShape)
        {
            Status = DescribeIdentifyHint(31, detail: expectedShape.ToString(System.Globalization.CultureInfo.InvariantCulture));
            return;
        }

        if (!TryBeginSend())
            return;

        int mainMakeIndex = item.MakeIndex;
        int bookMakeIndex = book.MakeIndex;
        ushort lo = unchecked((ushort)(bookMakeIndex & 0xFFFF));
        ushort hi = unchecked((ushort)((bookMakeIndex >> 16) & 0xFFFF));

        _ = _session.SendClientMessageAsync(Grobal2.CM_TreasureIdentify, mainMakeIndex, lo, hi, series, token)
            .ContinueWith(
                t => _log?.Invoke($"[ti] CM_TreasureIdentify send failed: {t.Exception?.GetBaseException().Message}"),
                CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted,
                TaskScheduler.Default);

        Status = series == 0 ? "已发送：普通鉴定" : "已发送：高级鉴定";
        _log?.Invoke($"[ti] CM_TreasureIdentify main={mainMakeIndex} book={bookMakeIndex} series={series}");
    }

    private void TrySendExchangeItem(CancellationToken token)
    {
        ClientItem item = SelectedItem0;
        ClientItem charm = SelectedItem1;

        if (item.MakeIndex == 0 || charm.MakeIndex == 0)
        {
            SetPendingLegacyDMessage(LegacyTreasureIdentifyDialogRules.EmptyItemMessage);
            return;
        }

        if (item.MakeIndex == charm.MakeIndex)
        {
            Status = "[失败] 物品选择重复。";
            return;
        }

        if (item.S.Eva.EvaTimes == 0)
        {
            SetPendingLegacyDMessage(LegacyTreasureIdentifyDialogRules.ExchangeItemNeverIdentifiedMessage);
            return;
        }

        if (!IsExchangeCharm(charm))
        {
            Status = DescribeExchangeHint(7);
            return;
        }

        if (!TryBeginSend())
            return;

        int mainMakeIndex = item.MakeIndex;
        int charmMakeIndex = charm.MakeIndex;
        ushort lo = unchecked((ushort)(charmMakeIndex & 0xFFFF));
        ushort hi = unchecked((ushort)((charmMakeIndex >> 16) & 0xFFFF));

        _ = _session.SendClientMessageAsync(Grobal2.CM_ExchangeItem, mainMakeIndex, lo, hi, 0, token)
            .ContinueWith(
                t => _log?.Invoke($"[ti] CM_ExchangeItem send failed: {t.Exception?.GetBaseException().Message}"),
                CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted,
                TaskScheduler.Default);

        Status = "已发送：宝物更换";
        _log?.Invoke($"[ti] CM_ExchangeItem main={mainMakeIndex} charm={charmMakeIndex}");
    }

    public void HandleTreasureIdentifyResult(int recog, ushort param, string detail, bool logUi)
    {
        Waiting = false;
        LastSendMs = 0;
        PendingLegacyDMessage = null;

        Status = recog switch
        {
            0 => DescribeIdentifyHint(param switch
            {
                1 => 2,
                2 => 3,
                3 => 4,
                _ => 6
            }, detail),
            1 => DescribeIdentifyHint(9, detail),
            -1 => DescribeIdentifyHint(10),
            -2 => DescribeIdentifyHint(11, detail),
            -3 => DescribeIdentifyHint(12, detail),
            -11 => DescribeIdentifyHint(30),
            -12 => DescribeIdentifyHint(31, detail),
            -50 => DescribeIdentifyHint(6, detail),
            -51 => DescribeIdentifyHint(32, detail),
            -52 => DescribeIdentifyHint(33, detail),
            _ => string.IsNullOrWhiteSpace(detail) ? $"鉴定返回：{recog}" : $"鉴定返回：{recog}，{detail}"
        };

        if (recog is 0 or 1)
            BeginResultEffect(940);
        else if (recog is -50 or -51 or -52)
            BeginResultEffect(970);

        if (logUi)
            _log?.Invoke($"[ti] treasure identify result recog={recog} param={param} status='{Status}'");
    }

    public void HandleExchangeItemResult(int recog, string detail, bool logUi)
    {
        Waiting = false;
        LastSendMs = 0;
        PendingLegacyDMessage = null;

        Status = recog switch
        {
            0 => DescribeExchangeHint(2, detail),
            -1 => DescribeExchangeHint(3),
            -2 => DescribeExchangeHint(4, detail),
            -3 => DescribeExchangeHint(5),
            -4 => DescribeExchangeHint(8),
            _ => string.IsNullOrWhiteSpace(detail) ? $"更换返回：{recog}" : $"更换返回：{recog}，{detail}"
        };

        if (recog == 0)
            BeginResultEffect(1000);
        else if (recog == -4)
            BeginResultEffect(1030);

        if (logUi)
            _log?.Invoke($"[ti] exchange item result recog={recog} status='{Status}'");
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
            _log?.Invoke($"[ti] selected item updated makeIndex={item.MakeIndex} '{item.NameString}'");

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
                _log?.Invoke($"[ti] selected item removed makeIndex={item.MakeIndex} '{item.NameString}'");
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
            _log?.Invoke($"[ti] selected item counter changed makeIndex={makeIndex} count={count} name='{name}'");

        return changed;
    }

    public bool TryGetResultEffectImageIndex(long nowMs, out int imageIndex)
    {
        imageIndex = 0;
        if (LastResultEffectMs <= 0 || _lastResultEffectBaseImageIndex <= 0)
            return false;

        long elapsed = nowMs - LastResultEffectMs;
        if (elapsed < 0 || elapsed >= ResultEffectFrameCount * ResultEffectFrameMs)
            return false;

        int frame = (int)Math.Clamp(elapsed / ResultEffectFrameMs, 0, ResultEffectFrameCount - 1);
        imageIndex = _lastResultEffectBaseImageIndex + frame;
        return true;
    }

    public string GetHintText() => Mode == MirTreasureDialogMode.Exchange
        ? (SelectedItem0.MakeIndex == 0 ? DescribeExchangeHint(0) : DescribeExchangeHint(1, item: SelectedItem0))
        : (SelectedItem0.MakeIndex == 0 ? DescribeIdentifyHint(0) : DescribeIdentifyHint(1, item: SelectedItem0));

    public bool TryConsumeLegacyDMessage(out string message)
    {
        message = PendingLegacyDMessage ?? string.Empty;
        PendingLegacyDMessage = null;
        return !string.IsNullOrWhiteSpace(message);
    }

    private void SetPendingLegacyDMessage(string message)
    {
        Status = message;
        PendingLegacyDMessage = message;
    }

    public static string DescribeIdentifyHint(int idx, string detail = "", ClientItem? item = null)
    {
        ClientItem ci = item ?? default;
        string name = !string.IsNullOrWhiteSpace(detail)
            ? detail.Trim()
            : !string.IsNullOrWhiteSpace(ci.NameString)
                ? ci.NameString.Trim()
                : "宝物";

        return idx switch
        {
            0 => "我收藏天下的奇珍异宝，走南闯北几十年了，各种神器见过不少，把你要鉴定的装备放在桌子上吧！",
            1 when ci.MakeIndex == 0 => string.Empty,
            1 when ci.S.Eva.EvaTimesMax == 0 => "标志了不可鉴定的物品我是鉴定不了的，你换一个吧。",
            1 when ci.S.Eva.EvaTimes < ci.S.Eva.EvaTimesMax => ci.S.Eva.EvaTimes switch
            {
                0 => "第一次鉴定我需要一个一级鉴定卷轴，你快去收集一个吧！",
                1 => "第二次鉴定我需要一个二级鉴定卷轴，你快去收集一个吧！",
                2 => "第三次鉴定我需要一个三级鉴定卷轴，你快去收集一个吧！",
                _ => "我需要一个三级鉴定卷轴来鉴定你这个装备。"
            },
            1 => $"你的这件{name}已经不能再鉴定了。",
            2 => $"借助卷轴的力量，我已经帮你发现了你这{name}的潜能。",
            3 => $"借助卷轴的力量，我已经帮你发现了你这{name}的神秘潜能。",
            4 => $"这{name}虽然没能发现更大的潜能，但是他拥有感应其他宝物存在的特殊能力。",
            5 => $"我并没能从你的这个{name}上发现更多的潜能。你不要沮丧，我会给你额外的补偿。",
            6 => $"我并没能从你的这个{name}上发现更多的潜能。",
            7 => $"我并没能从你的这个{name}上发现更多的潜能。你的宝物已经不可鉴定。",
            8 => "你缺少宝物或者卷轴。",
            9 => $"恭喜你的宝物被鉴定为主宰装备，你获得了{name}。",
            10 => "待鉴物品错误或不存在！",
            11 => $"你的这件{name}不可以鉴定！",
            12 => $"以我目前的能力，{name}只能先鉴定到这里了。",
            30 => "鉴定卷轴错误或不存在！",
            31 => $"我需要一个{name}级鉴定卷轴，你的卷轴不符合要求！",
            32 => $"高级鉴定失败，你的{name}消失了！",
            33 => $"服务器没有{name}的数据，高级鉴定失败！",
            _ => string.Empty
        };
    }

    public static string DescribeExchangeHint(int idx, string detail = "", ClientItem? item = null)
    {
        ClientItem ci = item ?? default;
        string name = !string.IsNullOrWhiteSpace(detail)
            ? detail.Trim()
            : !string.IsNullOrWhiteSpace(ci.NameString)
                ? ci.NameString.Trim()
                : "宝物";

        return idx switch
        {
            0 => "如果你不喜欢已经鉴定过了的宝物，你可以把他给我，我平素最爱收藏各种宝物，我会给你一个一模一样的没鉴定过的装备作为补偿。",
            1 => $"这个{name}，看上去不错，我这里正好有没有鉴定过的各种{name}你可以挑一把，要换的话，你要给我一个幸运符。",
            2 => $"我已经给了你一把没鉴定过的{name}，跟你原来的{name}没鉴定过之前是一模一样的！",
            3 => "缺少宝物或材料。",
            4 => $"你的这件{name}并没有鉴定过。",
            5 => "材料不符合，请放入幸运符。",
            6 => "该物品框只能放鉴定过的宝物，你的东西不符合，我已经将它放回你的包裹了。",
            7 => "该物品框只能放幸运符，你的东西不符合，我已经将它放回你的包裹了。",
            8 => "宝物更换失败。",
            _ => string.Empty
        };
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

    private void AutoSelectTreasureBook(int exceptMakeIndex)
    {
        ClientItem item = SelectedItem0;
        if (item.MakeIndex == 0 || item.S.Eva.EvaTimesMax == 0 || item.S.Eva.EvaTimes >= item.S.Eva.EvaTimesMax)
            return;

        int expectedShape = GetExpectedTreasureBookShape(item);
        if (expectedShape is < 1 or > 3)
            expectedShape = 3;

        if (SelectedItem1.MakeIndex != 0 && IsIdentifyBook(SelectedItem1) && SelectedItem1.S.Shape == expectedShape)
            return;

        ReplaceSlot1FromBag(match: candidate =>
            candidate.MakeIndex != exceptMakeIndex &&
            IsIdentifyBook(candidate) &&
            candidate.S.Shape == expectedShape);
    }

    private void AutoSelectExchangeCharm(int exceptMakeIndex)
    {
        ClientItem item = SelectedItem0;
        if (item.MakeIndex == 0 || item.S.Eva.EvaTimesMax == 0 || item.S.Eva.EvaTimes == 0)
            return;

        if (SelectedItem1.MakeIndex != 0 && IsExchangeCharm(SelectedItem1))
            return;

        ReplaceSlot1FromBag(match: candidate =>
            candidate.MakeIndex != exceptMakeIndex &&
            IsExchangeCharm(candidate));
    }

    private void ReplaceSlot1FromBag(Func<ClientItem, bool> match)
    {
        ClientItem previous = SelectedItem1;
        SelectedItem1 = default;

        ReadOnlySpan<ClientItem> bagSlots = _world.BagSlots;
        for (int i = bagSlots.Length - 1; i >= 6; i--)
        {
            ClientItem candidate = bagSlots[i];
            if (candidate.MakeIndex == 0 || !match(candidate))
                continue;

            ClientItem selected = candidate;
            if (_world.TryRemoveBagItemByMakeIndex(candidate.MakeIndex, out ClientItem removed))
                selected = removed;

            SelectedItem1 = selected;
            if (previous.MakeIndex != 0)
                _world.RestoreBagItem(previous);
            return;
        }

        SelectedItem1 = previous;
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

    private void BeginResultEffect(int baseImageIndex)
    {
        _lastResultEffectBaseImageIndex = baseImageIndex;
        LastResultEffectMs = Environment.TickCount64;
    }

    private static int GetExpectedTreasureBookShape(in ClientItem item) => item.S.Eva.EvaTimes + 1;

    private static bool IsIdentifyBook(in ClientItem item) => item.S.StdMode == 56;

    private static bool IsExchangeCharm(in ClientItem item) => item.S.StdMode == 41 && item.S.Shape == 30;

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
