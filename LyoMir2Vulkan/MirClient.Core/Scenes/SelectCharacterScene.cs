using MirClient.Core.LegacyUi;
using MirClient.Protocol;
using MirClient.Protocol.Startup;

namespace MirClient.Core.Scenes;

public sealed class SelectCharacterScene : IMirScene
{
    private readonly MirSceneContext _ctx;
    private IReadOnlyList<MirCharacterInfo> _characters = Array.Empty<MirCharacterInfo>();
    private readonly MirLegacySelectCharacterSlotState[] _slots = new MirLegacySelectCharacterSlotState[2];
    private string _selectedName = string.Empty;
    private int _selectedIndex;
    private int _createSlotIndex;
    private bool _startButtonRevealPending;
    private int _startButtonTag;
    private long _startButtonTickMs;
    private MirLegacySelectCharacterAutoReloginStage _autoReloginStage;
    private long _autoReloginWaitStartedMs;
    private int _autoReloginWaitTimeMs;
    private bool _autoReloginStartRequested;

    public SelectCharacterScene(MirSceneContext ctx) => _ctx = ctx;

    public void OnEnter() => _ctx.Log?.Invoke("[scene] SelectCharacter enter");

    public void OnLeave() => _ctx.Log?.Invoke("[scene] SelectCharacter leave");

    public void Tick(long nowTimestamp, long nowMs)
    {
        TickCharacterSlots(nowMs);
        TickStartButtonReveal(nowMs);
        TickAutoRelogin(nowMs);
    }

    public void ApplyLoginResult(MirLoginResult loginResult)
    {
        ApplyCharacters(loginResult.Characters, loginResult.SelectedCharacterName);
    }

    public void ApplyCharacters(IReadOnlyList<MirCharacterInfo> characters, string? selectedName = null)
    {
        _characters = characters ?? Array.Empty<MirCharacterInfo>();

        string requested = string.IsNullOrWhiteSpace(selectedName)
            ? _selectedName
            : selectedName.Trim();

        _selectedName = HasCharacter(requested)
            ? requested
            : ResolveDefaultSelectedName();
        _selectedIndex = ResolveSelectedIndex(_selectedName);
        InitializeSlots();
    }

    public IReadOnlyList<MirCharacterInfo> Characters => _characters;
    public string SelectedName => _selectedName;
    public IReadOnlyList<MirLegacySelectCharacterSlotState> Slots => _slots;
    public int CreateSlotIndex => _createSlotIndex;
    public bool StartButtonRevealPending => _startButtonRevealPending;
    public int StartButtonTag => _startButtonTag;
    public long StartButtonTickMs => _startButtonTickMs;
    public bool StartButtonLocked => _startButtonRevealPending || _startButtonTag > 0;
    public MirLegacySelectCharacterAutoReloginStage AutoReloginStage => _autoReloginStage;
    public long AutoReloginWaitStartedMs => _autoReloginWaitStartedMs;
    public int AutoReloginWaitTimeMs => _autoReloginWaitTimeMs;
    public bool AutoReloginStartRequested => _autoReloginStartRequested;

    public void SelectCharacter(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            _selectedName = string.Empty;
            return;
        }

        string trimmed = name.Trim();
        if (_characters.Any(c => string.Equals(c.Name, trimmed, StringComparison.OrdinalIgnoreCase)))
            _selectedName = trimmed;
    }

    private bool HasCharacter(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return false;

        string trimmed = name.Trim();
        return _characters.Any(c => string.Equals(c.Name, trimmed, StringComparison.OrdinalIgnoreCase));
    }

    private string ResolveDefaultSelectedName()
    {
        if (_characters.Count == 0)
            return string.Empty;

        MirCharacterInfo? selected = _characters.FirstOrDefault(c => c.Selected);
        return string.IsNullOrWhiteSpace(selected?.Name)
            ? _characters[0].Name.Trim()
            : selected.Name.Trim();
    }

    public void InitializeSlots()
    {
        _slots[0] = default;
        _slots[1] = default;
        _slots[0].FreezeState = false;
        _slots[1].FreezeState = true;
        _slots[0].Selected = true;
        _slots[1].Selected = false;

        _selectedIndex = Math.Clamp(_selectedIndex, 0, 1);
        if (_characters.Count > 0)
        {
            string selected = string.IsNullOrWhiteSpace(_selectedName)
                ? _characters[Math.Clamp(_selectedIndex, 0, Math.Min(1, _characters.Count - 1))].Name
                : _selectedName;
            int resolved = ResolveSelectedIndex(selected);
            if (resolved >= 0)
                _selectedIndex = resolved;
        }

        for (int i = 0; i < _characters.Count && i < 2; i++)
        {
            _slots[i].Info = _characters[i];
            _slots[i].FreezeState = i != _selectedIndex;
            _slots[i].Selected = i == _selectedIndex && _characters[i] != null;
            _slots[i].DarkLevel = 0;
        }

        if (_slots[_selectedIndex].Valid)
        {
            string name = _slots[_selectedIndex].Name.Trim();
            if (!string.IsNullOrWhiteSpace(name))
                _selectedName = name;
        }
    }

    public bool TrySelectCharacterSlot(int slotIndex, long nowMs, out string selectedName)
    {
        selectedName = string.Empty;
        if ((uint)slotIndex > 1u)
            return false;

        ref MirLegacySelectCharacterSlotState slot = ref _slots[slotIndex];
        if (!MirLegacySelectCharacterRules.CanSelectCharacter(slot.Selected, slot.Valid, slot.FreezeState))
            return false;

        _selectedIndex = slotIndex;
        selectedName = slot.Name.Trim();
        if (!string.IsNullOrWhiteSpace(selectedName))
            _selectedName = selectedName;

        ref MirLegacySelectCharacterSlotState other = ref _slots[1 - slotIndex];
        other.Selected = false;

        slot.Selected = true;
        slot.Unfreezing = true;
        slot.AniIndex = 0;
        slot.DarkLevel = 0;
        slot.EffIndex = 0;
        slot.StartMs = nowMs;
        slot.MoreMs = nowMs;
        slot.StartEffMs = nowMs;
        return true;
    }

    public void BeginCreateCharacterPreview(int slotIndex, byte job, byte sex, byte hair, long nowMs)
    {
        _createSlotIndex = Math.Clamp(slotIndex, 0, 1);
        ref MirLegacySelectCharacterSlotState slot = ref _slots[_createSlotIndex];

        slot.Info = new MirCharacterInfo(string.Empty, job, hair, Level: 1, sex, Selected: true);
        slot.Selected = true;
        slot.FreezeState = false;
        slot.Unfreezing = false;
        slot.Freezing = false;
        slot.AniIndex = 0;
        slot.EffIndex = 0;
        slot.DarkLevel = 0;
        slot.StartMs = nowMs;
        slot.MoreMs = nowMs;
        slot.StartEffMs = nowMs;

        ref MirLegacySelectCharacterSlotState other = ref _slots[1 - _createSlotIndex];
        other.Selected = false;
    }

    public void CancelCreateCharacter()
    {
        if ((uint)_createSlotIndex > 1u)
            return;

        ref MirLegacySelectCharacterSlotState slot = ref _slots[_createSlotIndex];
        slot.Info = null;
        slot.Selected = true;
        slot.FreezeState = false;
    }

    public void BeginStartButtonReveal()
    {
        _startButtonRevealPending = true;
        _startButtonTag = 0;
        _startButtonTickMs = 0;
    }

    public void StartStartButtonReveal(int height)
    {
        _startButtonTag = Math.Max(0, height);
        _startButtonRevealPending = false;
        _startButtonTickMs = 0;
    }

    public void ResetStartButtonReveal()
    {
        _startButtonRevealPending = false;
        _startButtonTag = 0;
        _startButtonTickMs = 0;
    }

    public void MarkAutoReloginLogoutRequested()
    {
        _autoReloginStage = MirLegacySelectCharacterAutoReloginStage.LogoutRequested;
        _autoReloginWaitStartedMs = 0;
        _autoReloginWaitTimeMs = 0;
        _autoReloginStartRequested = false;
    }

    public void BeginAutoReloginWait(long nowMs, int waitTimeMs)
    {
        _autoReloginStage = MirLegacySelectCharacterAutoReloginStage.WaitingAtSelectCharacter;
        _autoReloginWaitStartedMs = nowMs;
        _autoReloginWaitTimeMs = Math.Max(0, waitTimeMs);
        _autoReloginStartRequested = false;
    }

    public void MarkAutoReloginRestoring()
    {
        _autoReloginStage = MirLegacySelectCharacterAutoReloginStage.RestoringInPlay;
        _autoReloginStartRequested = false;
    }

    public void ResetAutoRelogin()
    {
        _autoReloginStage = MirLegacySelectCharacterAutoReloginStage.None;
        _autoReloginWaitStartedMs = 0;
        _autoReloginWaitTimeMs = 0;
        _autoReloginStartRequested = false;
    }

    public bool TryConsumeAutoReloginStartRequest()
    {
        if (!_autoReloginStartRequested)
            return false;

        _autoReloginStartRequested = false;
        return true;
    }

    public int ResolveStartCharacterSlot() =>
        MirLegacySelectCharacterRules.ResolveStartCharacterSlot(
            _slots[0].Valid,
            _slots[0].Selected,
            _slots[1].Valid,
            _slots[1].Selected,
            StartButtonLocked);

    public bool CanStartCharacterSlot(int slotIndex)
    {
        if ((uint)slotIndex > 1u)
            return false;

        MirLegacySelectCharacterSlotState slot = _slots[slotIndex];
        return MirLegacySelectCharacterRules.CanStartCharacterSlot(slot.Valid, slot.Selected, StartButtonLocked);
    }

    private int ResolveSelectedIndex(string? selectedName)
    {
        if (!string.IsNullOrWhiteSpace(selectedName))
        {
            string trimmed = selectedName.Trim();
            for (int i = 0; i < _characters.Count && i < 2; i++)
            {
                if (string.Equals(_characters[i].Name, trimmed, StringComparison.OrdinalIgnoreCase))
                    return i;
            }
        }

        for (int i = 0; i < _characters.Count && i < 2; i++)
        {
            if (_characters[i].Selected)
                return i;
        }

        return 0;
    }

    private void TickCharacterSlots(long nowMs)
    {
        for (int n = 0; n < 2; n++)
            TickCharacterSlot(ref _slots[n], nowMs);
    }

    private static void TickCharacterSlot(ref MirLegacySelectCharacterSlotState slot, long nowMs)
    {
        if (!slot.Valid)
            return;

        if (slot.Unfreezing)
        {
            MirLegacySelectCharacterAnimationRules.TryAdvanceFrame(
                nowMs,
                ref slot.StartMs,
                MirLegacySelectCharacterAnimationRules.FreezeFrameStepMs,
                ref slot.AniIndex);
            MirLegacySelectCharacterAnimationRules.TryAdvanceFrame(
                nowMs,
                ref slot.StartEffMs,
                MirLegacySelectCharacterAnimationRules.EffectFrameStepMs,
                ref slot.EffIndex);

            if (slot.AniIndex > MirLegacySelectCharacterAnimationRules.FreezeFrameCount - 1)
            {
                slot.Unfreezing = false;
                slot.FreezeState = false;
                slot.AniIndex = 0;
            }

            return;
        }

        if (!slot.Selected && !slot.FreezeState && !slot.Freezing)
        {
            slot.Freezing = true;
            slot.AniIndex = 0;
            slot.StartMs = nowMs;
        }

        if (slot.Freezing)
        {
            MirLegacySelectCharacterAnimationRules.TryAdvanceFrame(
                nowMs,
                ref slot.StartMs,
                MirLegacySelectCharacterAnimationRules.FreezeFrameStepMs,
                ref slot.AniIndex);

            if (slot.AniIndex > MirLegacySelectCharacterAnimationRules.FreezeFrameCount - 1)
            {
                slot.Freezing = false;
                slot.FreezeState = true;
                slot.AniIndex = 0;
            }

            return;
        }

        if (slot.Selected)
        {
            MirLegacySelectCharacterAnimationRules.TryAdvanceLoopingFrame(
                nowMs,
                ref slot.StartMs,
                MirLegacySelectCharacterAnimationRules.SelectedFrameStepMs,
                ref slot.AniIndex,
                MirLegacySelectCharacterAnimationRules.SelectedFrameCount);

            if (nowMs - slot.MoreMs > MirLegacySelectCharacterAnimationRules.FadeFrameStepMs)
            {
                slot.MoreMs = nowMs;
                if (slot.DarkLevel > 0)
                    slot.DarkLevel--;
            }
        }
    }

    private void TickStartButtonReveal(long nowMs)
    {
        MirLegacySelectCharacterAnimationRules.TryAdvanceStartButtonTag(
            nowMs,
            reselectMode: true,
            ref _startButtonTickMs,
            ref _startButtonTag);
    }

    private void TickAutoRelogin(long nowMs)
    {
        if (_autoReloginStage != MirLegacySelectCharacterAutoReloginStage.WaitingAtSelectCharacter ||
            _autoReloginStartRequested)
            return;

        if (nowMs - _autoReloginWaitStartedMs <= _autoReloginWaitTimeMs)
            return;

        _autoReloginWaitStartedMs = nowMs;
        _autoReloginStage = MirLegacySelectCharacterAutoReloginStage.LoginNoticePending;
        _autoReloginStartRequested = true;
    }
}

public enum MirLegacySelectCharacterAutoReloginStage
{
    None = 0,
    LogoutRequested = 1,
    WaitingAtSelectCharacter = 2,
    LoginNoticePending = 3,
    RestoringInPlay = 4
}
