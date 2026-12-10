using System.Text;
using MirClient.Protocol;
using MirClient.Protocol.Packets;
using MirClient.Protocol.Text;

namespace MirClient.Core.Systems;

public readonly record struct BuildAcusPlaceResult(
    bool Placed,
    ClientItem Displaced,
    int DisplacedMovingIndex,
    IReadOnlyList<ClientItem> ReturnedItems);

public sealed class BuildAcusSystem
{
    public const long BuildProgressIntervalMs = 6;

    private readonly ClientItem[] _items = new ClientItem[LegacyBuildAcusRules.SlotCount];
    private readonly int[] _sourceMovingIndices = new int[LegacyBuildAcusRules.SlotCount];
    private bool _requestSent;
    private long _pageFrameTickMs;
    private long _successEffectFrameTickMs;

    public bool Visible { get; private set; }
    public int PageTag { get; private set; } = LegacyBuildAcusRules.WindowHelpTag;
    public LegacyBuildAcusStep Step { get; private set; } = LegacyBuildAcusStep.Ready;
    public int Progress { get; private set; }
    public long ProgressTickMs { get; private set; }
    public int PageFrame { get; private set; }
    public int ResultFrame { get; private set; }
    public int SuccessEffectFrame { get; private set; }
    public int SuccessRate { get; private set; }
    public int FirstShape { get; private set; } = LegacyBuildAcusRules.InvalidShape;
    public int SuccessShapeIndex { get; private set; } = LegacyBuildAcusRules.InvalidShape;

    public ReadOnlySpan<ClientItem> Slots => _items;

    public ClientItem GetSlot(int slotIndex) =>
        (uint)slotIndex < (uint)_items.Length ? _items[slotIndex] : default;

    public int GetSlotMovingIndex(int slotIndex) =>
        (uint)slotIndex < (uint)_sourceMovingIndices.Length ? _sourceMovingIndices[slotIndex] : LegacyMovingItemRules.UnknownMovingIndex;

    public void Open(long nowMs)
    {
        Visible = true;
        PageTag = LegacyBuildAcusRules.WindowHelpTag;
        Step = LegacyBuildAcusStep.Ready;
        Progress = 0;
        ProgressTickMs = nowMs;
        _pageFrameTickMs = nowMs;
        _successEffectFrameTickMs = nowMs;
        PageFrame = 0;
        ResultFrame = 0;
        SuccessEffectFrame = 0;
        SuccessRate = 0;
        FirstShape = LegacyBuildAcusRules.InvalidShape;
        SuccessShapeIndex = LegacyBuildAcusRules.InvalidShape;
        _requestSent = false;
        Array.Fill(_sourceMovingIndices, LegacyMovingItemRules.UnknownMovingIndex);
    }

    public void SetPage(int tag)
    {
        if (!Visible || Step == LegacyBuildAcusStep.Building)
            return;

        PageTag = tag is LegacyBuildAcusRules.WindowMaterialTag or LegacyBuildAcusRules.WindowStartTag
            ? tag
            : LegacyBuildAcusRules.WindowHelpTag;
    }

    public bool CanClose(bool userInitiated) =>
        Visible &&
        (!userInitiated || Step != LegacyBuildAcusStep.Building);

    public bool Close(Action<ClientItem> restoreItem, bool userInitiated)
    {
        ArgumentNullException.ThrowIfNull(restoreItem);

        if (!CanClose(userInitiated))
            return false;

        for (int i = 0; i < _items.Length; i++)
        {
            if (_items[i].MakeIndex != 0)
                restoreItem(_items[i]);

            ClearSlot(i);
        }

        Visible = false;
        PageTag = LegacyBuildAcusRules.WindowHelpTag;
        Step = LegacyBuildAcusStep.Ready;
        Progress = 0;
        ProgressTickMs = 0;
        _pageFrameTickMs = 0;
        _successEffectFrameTickMs = 0;
        PageFrame = 0;
        ResultFrame = 0;
        SuccessEffectFrame = 0;
        SuccessRate = 0;
        FirstShape = LegacyBuildAcusRules.InvalidShape;
        SuccessShapeIndex = LegacyBuildAcusRules.InvalidShape;
        _requestSent = false;
        return true;
    }

    public bool TryFindAutoTargetSlot(ClientItem item, out int slotIndex)
    {
        slotIndex = -1;
        return LegacyBuildAcusRules.IsAcceptingWindow(Visible, PageTag, Step) &&
            LegacyBuildAcusRules.CanDirectBagItemEnterBuildAcus(item) &&
            LegacyBuildAcusRules.TryFindFirstEmptyAllowedSlot(_items, item, out slotIndex);
    }

    public bool ShouldConsumeAutoRoute(ClientItem item) =>
        LegacyBuildAcusRules.IsAcceptingWindow(Visible, PageTag, Step) &&
        LegacyBuildAcusRules.CanDirectBagItemEnterBuildAcus(item);

    public BuildAcusPlaceResult TryPlaceMovingItem(ClientItem item, int movingIndex, bool heroMoving, int targetSlot)
    {
        if (!LegacyBuildAcusRules.IsAcceptingWindow(Visible, PageTag, Step) ||
            !LegacyBuildAcusRules.CanMoveItemIntoBuildAcus(item, movingIndex, heroMoving) ||
            (uint)targetSlot >= (uint)_items.Length ||
            !LegacyBuildAcusRules.IsAllowedSlotForShape(targetSlot, item.S.Shape))
        {
            return new BuildAcusPlaceResult(false, default, LegacyMovingItemRules.UnknownMovingIndex, Array.Empty<ClientItem>());
        }

        int currentCount = CountItems();
        int newFamily = LegacyBuildAcusRules.GetShapeFamily(item.S.Shape);
        ClientItem displaced = _items[targetSlot];
        int displacedMovingIndex = _sourceMovingIndices[targetSlot];
        List<ClientItem>? returned = null;

        if (currentCount == 0)
        {
            FirstShape = newFamily;
            _items[targetSlot] = item;
            _sourceMovingIndices[targetSlot] = movingIndex;
        }
        else if (FirstShape == newFamily)
        {
            _items[targetSlot] = item;
            _sourceMovingIndices[targetSlot] = movingIndex;
        }
        else
        {
            FirstShape = newFamily;
            _items[targetSlot] = item;
            _sourceMovingIndices[targetSlot] = movingIndex;

            for (int i = 0; i < _items.Length; i++)
            {
                if (i == targetSlot)
                    continue;

                ClientItem existing = _items[i];
                if (existing.MakeIndex == 0)
                    continue;

                if (LegacyBuildAcusRules.GetShapeFamily(existing.S.Shape) == FirstShape)
                    continue;

                returned ??= new List<ClientItem>();
                returned.Add(existing);
                ClearSlot(i);
            }
        }

        SuccessRate = LegacyBuildAcusRules.CalculateSuccessRate(_items);
        Step = LegacyBuildAcusStep.Ready;
        Progress = 0;
        ResultFrame = 0;
        SuccessEffectFrame = 0;
        _requestSent = false;

        IReadOnlyList<ClientItem> returnedItems = returned is null
            ? Array.Empty<ClientItem>()
            : returned;
        return new BuildAcusPlaceResult(true, displaced, displacedMovingIndex, returnedItems);
    }

    public bool TryTakeSlot(int slotIndex, out ClientItem item, out int movingIndex)
    {
        item = default;
        movingIndex = LegacyMovingItemRules.UnknownMovingIndex;
        if (!Visible ||
            Step == LegacyBuildAcusStep.Building ||
            (uint)slotIndex >= (uint)_items.Length ||
            _items[slotIndex].MakeIndex == 0)
        {
            return false;
        }

        item = _items[slotIndex];
        movingIndex = _sourceMovingIndices[slotIndex];
        ClearSlot(slotIndex);

        if (CountItems() == 0)
            FirstShape = LegacyBuildAcusRules.InvalidShape;

        SuccessRate = LegacyBuildAcusRules.CalculateSuccessRate(_items);
        Step = LegacyBuildAcusStep.Ready;
        Progress = 0;
        ResultFrame = 0;
        SuccessEffectFrame = 0;
        _requestSent = false;
        return true;
    }

    public LegacyBuildAcusStartClickDecision ClickStartButton()
    {
        if (!Visible || Step == LegacyBuildAcusStep.Building)
            return new LegacyBuildAcusStartClickDecision(LegacyBuildAcusStartClickAction.None, string.Empty);

        int oldTag = PageTag;
        PageTag = LegacyBuildAcusRules.WindowStartTag;

        if (!LegacyBuildAcusRules.HasAnyNeedleMaterial(_items))
            return new LegacyBuildAcusStartClickDecision(LegacyBuildAcusStartClickAction.None, string.Empty);

        if (oldTag != LegacyBuildAcusRules.WindowStartTag)
            return new LegacyBuildAcusStartClickDecision(LegacyBuildAcusStartClickAction.SwitchedToStartPage, string.Empty);

        return new LegacyBuildAcusStartClickDecision(
            LegacyBuildAcusStartClickAction.Confirm,
            LegacyBuildAcusRules.FormatStartConfirm(FirstShape));
    }

    public bool BeginBuild(long nowMs)
    {
        if (!Visible ||
            Step == LegacyBuildAcusStep.Building ||
            !LegacyBuildAcusRules.HasAnyNeedleMaterial(_items))
        {
            return false;
        }

        Step = LegacyBuildAcusStep.Building;
        Progress = 0;
        ProgressTickMs = nowMs;
        ResultFrame = 0;
        SuccessEffectFrame = 0;
        _successEffectFrameTickMs = nowMs;
        _requestSent = false;
        return true;
    }

    public void AdvanceVisuals(long nowMs)
    {
        if (!Visible)
            return;

        if (PageTag == LegacyBuildAcusRules.WindowStartTag &&
            nowMs - _pageFrameTickMs > LegacyBuildAcusRenderRules.StartPageFrameIntervalMs)
        {
            _pageFrameTickMs = nowMs;
            PageFrame++;
            if (PageFrame >= LegacyBuildAcusRenderRules.StartPageFrameCount)
                PageFrame = 0;
        }

        if (Step is LegacyBuildAcusStep.Success or LegacyBuildAcusStep.Failed &&
            ResultFrame < LegacyBuildAcusRenderRules.ResultFrameMax &&
            nowMs - ProgressTickMs > LegacyBuildAcusRenderRules.ResultFrameIntervalMs)
        {
            ProgressTickMs = nowMs;
            ResultFrame++;
        }

        if (Step == LegacyBuildAcusStep.Success &&
            ResultFrame >= 4 &&
            nowMs - _successEffectFrameTickMs > LegacyBuildAcusRenderRules.SuccessEffectFrameIntervalMs)
        {
            _successEffectFrameTickMs = nowMs;
            SuccessEffectFrame++;
            if (SuccessEffectFrame >= LegacyBuildAcusRenderRules.SuccessEffectFrameCount)
                SuccessEffectFrame = 0;
        }
    }

    public bool Tick(long nowMs, out byte[] requestBody)
    {
        requestBody = Array.Empty<byte>();
        if (!Visible || Step != LegacyBuildAcusStep.Building || _requestSent)
            return false;

        if (Progress < 100 && nowMs - ProgressTickMs > BuildProgressIntervalMs)
        {
            ProgressTickMs = nowMs;
            Progress++;
        }

        if (Progress < 100)
            return false;

        requestBody = BuildRequestBody();
        _requestSent = true;
        return true;
    }

    public void HandleServerResult(int code, long nowMs)
    {
        if (code == 0)
        {
            ClearSlots();
            Progress = 0;
            ProgressTickMs = nowMs;
            ResultFrame = 0;
            SuccessEffectFrame = 0;
            _successEffectFrameTickMs = nowMs;
            SuccessShapeIndex = FirstShape is >= 10 and <= 14
                ? FirstShape - 10
                : LegacyBuildAcusRules.InvalidShape;
            FirstShape = LegacyBuildAcusRules.InvalidShape;
            Step = LegacyBuildAcusStep.Success;
            SuccessRate = 0;
            _requestSent = false;
            return;
        }

        if (code == -5)
        {
            ClearSlots();
            Progress = 0;
            ProgressTickMs = nowMs;
            ResultFrame = 0;
            SuccessEffectFrame = 0;
            _successEffectFrameTickMs = nowMs;
            FirstShape = LegacyBuildAcusRules.InvalidShape;
            SuccessShapeIndex = LegacyBuildAcusRules.InvalidShape;
            Step = LegacyBuildAcusStep.Failed;
            SuccessRate = 0;
            _requestSent = false;
        }
    }

    public void ResetBuildRequestAfterSendFailure()
    {
        if (Step != LegacyBuildAcusStep.Building)
            return;

        _requestSent = false;
        Progress = Math.Min(Progress, 99);
    }

    public byte[] BuildRequestBody()
    {
        using var ms = new MemoryStream(256);
        using var writer = new BinaryWriter(ms, Encoding.UTF8, leaveOpen: true);

        for (int i = 0; i < LegacyBuildAcusRules.SlotCount; i++)
        {
            writer.Write(_items[i].MakeIndex);
            WritePascalString(writer, TrimToMaxGbkBytes(_items[i].NameString, Grobal2.ItemNameLen), Grobal2.ItemNameLen);
        }

        return ms.ToArray();
    }

    private int CountItems()
    {
        int count = 0;
        for (int i = 0; i < _items.Length; i++)
        {
            if (_items[i].MakeIndex != 0)
                count++;
        }

        return count;
    }

    private void ClearSlots()
    {
        Array.Clear(_items, 0, _items.Length);
        Array.Fill(_sourceMovingIndices, LegacyMovingItemRules.UnknownMovingIndex);
    }

    private void ClearSlot(int slotIndex)
    {
        _items[slotIndex] = default;
        _sourceMovingIndices[slotIndex] = LegacyMovingItemRules.UnknownMovingIndex;
    }

    private static void WritePascalString(BinaryWriter writer, string value, int size)
    {
        byte[] bytes = string.IsNullOrEmpty(value) ? Array.Empty<byte>() : GbkEncoding.Instance.GetBytes(value);
        int len = Math.Min(bytes.Length, size);

        writer.Write(unchecked((byte)len));
        if (len > 0)
            writer.Write(bytes, 0, len);

        int pad = size - len;
        if (pad > 0)
            writer.Write(new byte[pad]);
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
