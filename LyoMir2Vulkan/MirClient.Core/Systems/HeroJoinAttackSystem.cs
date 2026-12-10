using MirClient.Protocol;

namespace MirClient.Core.Systems;

public sealed class HeroJoinAttackSystem
{
    private readonly MirClientSession _session;
    private readonly Action<string>? _log;

    public HeroJoinAttackSystem(MirClientSession session, Action<string>? log = null)
    {
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _log = log;
    }

    public bool TrySend(int targetRecogId, int targetX, int targetY, CancellationToken token)
    {
        if (_session.Stage is not MirSessionStage.RunGate and not MirSessionStage.InGame)
            return false;

        (ushort tx, ushort ty) = ClampLegacyPoint(targetX, targetY);

        _ = _session.SendClientMessageAsync(Grobal2.CM_HEROSETTARGET, targetRecogId, tx, ty, 0, token)
            .ContinueWith(
                t => _log?.Invoke($"[hero] CM_HEROSETTARGET send failed: {t.Exception?.GetBaseException().Message}"),
                CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted,
                TaskScheduler.Default);

        _ = _session.SendClientMessageAsync(Grobal2.CM_HERORJOINTATTACK, 0, 0, 0, 0, token)
            .ContinueWith(
                t => _log?.Invoke($"[hero] CM_HERORJOINTATTACK send failed: {t.Exception?.GetBaseException().Message}"),
                CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted,
                TaskScheduler.Default);

        _log?.Invoke($"[hero] CM_HEROSETTARGET target={targetRecogId} x={tx} y={ty}");
        _log?.Invoke("[hero] CM_HERORJOINTATTACK");
        return true;
    }

    public static HeroJoinAttackMessages BuildLegacyMessages(int targetRecogId, int targetX, int targetY)
    {
        (ushort tx, ushort ty) = ClampLegacyPoint(targetX, targetY);
        return new HeroJoinAttackMessages(
            new HeroJoinAttackMessage(Grobal2.CM_HEROSETTARGET, targetRecogId, tx, ty, 0),
            new HeroJoinAttackMessage(Grobal2.CM_HERORJOINTATTACK, 0, 0, 0, 0));
    }

    private static (ushort X, ushort Y) ClampLegacyPoint(int x, int y) =>
        ((ushort)Math.Clamp(x, 0, ushort.MaxValue), (ushort)Math.Clamp(y, 0, ushort.MaxValue));
}

public readonly record struct HeroJoinAttackMessages(
    HeroJoinAttackMessage SetTarget,
    HeroJoinAttackMessage JoinAttack);

public readonly record struct HeroJoinAttackMessage(
    ushort Ident,
    int Recog,
    ushort Param,
    ushort Tag,
    ushort Series);
