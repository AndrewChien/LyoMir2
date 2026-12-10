using MirClient.Core.World;
using MirClient.Protocol;

namespace MirClient.Core.Systems;

public sealed class GuildSystem
{
    private const long QueryCooldownMs = 3000;

    private readonly MirClientSession _session;
    private readonly MirWorldState _world;
    private readonly Action<string>? _log;
    private long _queryCooldownUntilMs;
    private bool _chatPreviousMemberListVisible;

    public GuildSystem(MirClientSession session, MirWorldState world, Action<string>? log = null)
    {
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _log = log;
    }

    public bool DialogVisible { get; private set; }
    public bool MemberListVisible { get; private set; }
    public bool ChatVisible { get; private set; }

    public void Reset()
    {
        DialogVisible = false;
        MemberListVisible = false;
        ChatVisible = false;
        _chatPreviousMemberListVisible = false;
        _queryCooldownUntilMs = 0;
    }

    public void CloseAll(bool logUi)
    {
        if (!DialogVisible && !MemberListVisible)
            return;

        DialogVisible = false;
        MemberListVisible = false;
        ChatVisible = false;
        _chatPreviousMemberListVisible = false;

        if (logUi)
            _log?.Invoke("[ui] guild ui closed");
    }

    public void ToggleDialog(CancellationToken token, bool logUi)
    {
        if (!DialogVisible && !MemberListVisible)
        {
            TryOpenDialog(token, logUi);
            return;
        }

        CloseAll(logUi);
    }

    public void ShowDialogFromServer(bool logUi)
    {
        DialogVisible = true;
        MemberListVisible = false;
        ChatVisible = false;
        _chatPreviousMemberListVisible = false;
        if (logUi)
            _log?.Invoke("[ui] guild dialog opened");
    }

    public void ShowMemberListFromServer(bool logUi)
    {
        MemberListVisible = true;
        DialogVisible = false;
        ChatVisible = false;
        _chatPreviousMemberListVisible = false;
        if (logUi)
            _log?.Invoke("[ui] guild members opened");
    }

    public bool TryOpenDialog(CancellationToken token, bool logUi)
    {
        return TrySendDialogRequest(Grobal2.CM_OPENGUILDDLG, "CM_OPENGUILDDLG", token, logUi);
    }

    public bool TryQueryHome(CancellationToken token, bool logUi)
    {
        return TrySendDialogRequest(Grobal2.CM_GUILDHOME, "CM_GUILDHOME", token, logUi);
    }

    private bool TrySendDialogRequest(ushort ident, string label, CancellationToken token, bool logUi)
    {
        if (!_world.MyselfRecogIdSet)
            return false;

        if (!TryEnterQueryCooldown(logUi))
            return false;

        DialogVisible = true;
        MemberListVisible = false;
        ChatVisible = false;
        _chatPreviousMemberListVisible = false;
        _ = _session.SendClientMessageAsync(ident, 0, 0, 0, 0, token)
            .ContinueWith(
                t => _log?.Invoke($"[guild] {label} send failed: {t.Exception?.GetBaseException().Message}"),
                CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted,
                TaskScheduler.Default);
        _log?.Invoke($"[guild] {label}");
        return true;
    }

    public bool TryOpenMemberList(CancellationToken token, bool logUi)
    {
        if (!_world.MyselfRecogIdSet)
            return false;

        if (!TryEnterQueryCooldown(logUi))
            return false;

        MemberListVisible = true;
        DialogVisible = false;
        ChatVisible = false;
        _chatPreviousMemberListVisible = false;
        _ = _session.SendClientMessageAsync(Grobal2.CM_GUILDMEMBERLIST, 0, 0, 0, 0, token)
            .ContinueWith(
                t => _log?.Invoke($"[guild] CM_GUILDMEMBERLIST send failed: {t.Exception?.GetBaseException().Message}"),
                CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted,
                TaskScheduler.Default);
        _log?.Invoke("[guild] CM_GUILDMEMBERLIST");
        return true;
    }

    public void RefreshMemberListAfterMemberMutation(CancellationToken token)
    {
        if (!_world.MyselfRecogIdSet)
            return;

        _ = _session.SendClientMessageAsync(Grobal2.CM_GUILDMEMBERLIST, 0, 0, 0, 0, token)
            .ContinueWith(
                t => _log?.Invoke($"[guild] CM_GUILDMEMBERLIST send failed: {t.Exception?.GetBaseException().Message}"),
                CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted,
                TaskScheduler.Default);
        _log?.Invoke("[guild] CM_GUILDMEMBERLIST");
    }

    public async Task<bool> TryAddMemberAsync(string who, CancellationToken token)
    {
        string trimmed = (who ?? string.Empty).Trim();
        if (trimmed.Length == 0)
            return false;

        try
        {
            await _session.SendClientStringAsync(Grobal2.CM_GUILDADDMEMBER, 0, 0, 0, 0, trimmed, token).ConfigureAwait(false);
            _log?.Invoke($"[guild] CM_GUILDADDMEMBER '{trimmed}'");
            return true;
        }
        catch (Exception ex)
        {
            _log?.Invoke($"[guild] CM_GUILDADDMEMBER send failed: {ex.GetType().Name}: {ex.Message}");
            return false;
        }
    }

    public async Task<bool> TryDeleteMemberAsync(string who, CancellationToken token)
    {
        string trimmed = (who ?? string.Empty).Trim();
        if (trimmed.Length == 0)
            return false;

        try
        {
            await _session.SendClientStringAsync(Grobal2.CM_GUILDDELMEMBER, 0, 0, 0, 0, trimmed, token).ConfigureAwait(false);
            _log?.Invoke($"[guild] CM_GUILDDELMEMBER '{trimmed}'");
            return true;
        }
        catch (Exception ex)
        {
            _log?.Invoke($"[guild] CM_GUILDDELMEMBER send failed: {ex.GetType().Name}: {ex.Message}");
            return false;
        }
    }

    public async Task<bool> TryUpdateNoticeAsync(string notices, CancellationToken token)
    {
        string payload = notices ?? string.Empty;
        try
        {
            await _session.SendClientStringAsync(Grobal2.CM_GUILDUPDATENOTICE, 0, 0, 0, 0, payload, token).ConfigureAwait(false);
            _log?.Invoke($"[guild] CM_GUILDUPDATENOTICE chars={payload.Length}");
            return true;
        }
        catch (Exception ex)
        {
            _log?.Invoke($"[guild] CM_GUILDUPDATENOTICE send failed: {ex.GetType().Name}: {ex.Message}");
            return false;
        }
    }

    public async Task<bool> TryUpdateRankInfoAsync(string rankInfo, CancellationToken token)
    {
        string payload = rankInfo ?? string.Empty;
        try
        {
            await _session.SendClientStringAsync(Grobal2.CM_GUILDUPDATERANKINFO, 0, 0, 0, 0, payload, token).ConfigureAwait(false);
            _log?.Invoke($"[guild] CM_GUILDUPDATERANKINFO chars={payload.Length}");
            return true;
        }
        catch (Exception ex)
        {
            _log?.Invoke($"[guild] CM_GUILDUPDATERANKINFO send failed: {ex.GetType().Name}: {ex.Message}");
            return false;
        }
    }

    public void ToggleMemberList(CancellationToken token, bool logUi)
    {
        if (MemberListVisible)
        {
            MemberListVisible = false;
            ChatVisible = false;
            if (logUi)
                _log?.Invoke("[ui] guild members closed");
            return;
        }

        _ = TryOpenMemberList(token, logUi);
    }

    public void ToggleChat(bool logUi)
    {
        if (!DialogVisible && !MemberListVisible)
            return;

        ChatVisible = !ChatVisible;
        if (ChatVisible)
        {
            _chatPreviousMemberListVisible = MemberListVisible;
        }
        else if (_chatPreviousMemberListVisible)
        {
            MemberListVisible = true;
            DialogVisible = false;
            _chatPreviousMemberListVisible = false;
        }
        else
        {
            DialogVisible = true;
            MemberListVisible = false;
            _chatPreviousMemberListVisible = false;
        }

        if (logUi)
            _log?.Invoke(ChatVisible ? "[ui] guild chat opened" : "[ui] guild chat closed");
    }

    private bool TryEnterQueryCooldown(bool logUi)
    {
        long nowMs = Environment.TickCount64;
        if (nowMs <= _queryCooldownUntilMs)
        {
            if (logUi)
                _log?.Invoke("[guild] query ignored: cooldown");
            return false;
        }

        _queryCooldownUntilMs = nowMs + QueryCooldownMs;
        return true;
    }
}
