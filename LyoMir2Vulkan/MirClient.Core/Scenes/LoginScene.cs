using MirClient.Protocol.Startup;

namespace MirClient.Core.Scenes;

public sealed class LoginScene : IMirScene
{
    public const int DoorFrameMs = 28;
    public const int DoorFrames = 10;
    public const int DoorBaseImageIndex = 23;

    private readonly MirSceneContext _ctx;
    private bool _loginInProgress;
    private bool _doorOpening;
    private int _doorFrameIndex;
    private long _doorFrameStartMs;

    public LoginScene(MirSceneContext ctx) => _ctx = ctx;

    public int DoorFrameIndex => _doorFrameIndex;
    public int DoorImageIndex => DoorBaseImageIndex + _doorFrameIndex;
    public bool DoorOpening => _doorOpening;
    public bool DoorAnimationComplete => _doorOpening && _doorFrameIndex >= DoorFrames - 1;

    public void OnEnter()
    {
        ResetDoorAnimation();
        _ctx.Log?.Invoke("[scene] Login enter");
    }

    public void OnLeave() => _ctx.Log?.Invoke("[scene] Login leave");

    public void Tick(long nowTimestamp, long nowMs)
    {
        if (!_doorOpening || DoorAnimationComplete)
            return;

        if (nowMs - _doorFrameStartMs <= DoorFrameMs)
            return;

        _doorFrameStartMs = nowMs;
        _doorFrameIndex++;
        if (_doorFrameIndex > DoorFrames - 1)
            _doorFrameIndex = DoorFrames - 1;
    }

    public void BeginDoorOpening(long nowMs)
    {
        _doorOpening = true;
        _doorFrameIndex = 0;
        _doorFrameStartMs = nowMs;
    }

    public void ResetDoorAnimation()
    {
        _doorOpening = false;
        _doorFrameIndex = 0;
        _doorFrameStartMs = 0;
    }

    public async Task<MirLoginResult> RunLoginAsync(
        MirStartupInfo startup,
        MirLoginCredentials credentials,
        CancellationToken cancellationToken)
    {
        if (_loginInProgress)
            throw new InvalidOperationException("Login already in progress.");

        _loginInProgress = true;
        try
        {
            MirLoginResult result = await _ctx.Session.LoginAsync(startup, credentials, cancellationToken).ConfigureAwait(false);
            _ctx.SetLoginResult(credentials, result);
            return result;
        }
        finally
        {
            _loginInProgress = false;
        }
    }
}
