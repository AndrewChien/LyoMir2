using MirClient.Protocol.Startup;

namespace MirClient.Core.Scenes;

public sealed class SelectServerScene : IMirScene
{
    private readonly MirSceneContext _ctx;
    private MirLoginResult? _lastLoginResult;
    private string _selectedServer = string.Empty;

    public SelectServerScene(MirSceneContext ctx) => _ctx = ctx;

    public void OnEnter() => _ctx.Log?.Invoke("[scene] SelectServer enter");

    public void OnLeave() => _ctx.Log?.Invoke("[scene] SelectServer leave");

    public void Tick(long nowTimestamp, long nowMs)
    {
        // Old ClientGetSelectServer only hides the login box and shows DSelServerDlg; the dialog has no scene tick or timer.
    }

    public void SetLoginResult(MirLoginResult loginResult)
    {
        _lastLoginResult = loginResult;
        _selectedServer = loginResult.ServerName;
    }

    public string SelectedServer => _selectedServer;

    public void SelectServer(string serverName)
    {
        if (string.IsNullOrWhiteSpace(serverName))
            return;
        _selectedServer = serverName.Trim();
    }
}
