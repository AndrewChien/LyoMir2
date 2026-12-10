namespace MirClient.Core.Scenes;

/// <summary>
/// Optional SelectCountry stage (Delphi enum contains stSelectCountry; many servers skip it).
/// </summary>
public sealed class SelectCountryScene : IMirScene
{
    private readonly MirSceneContext _ctx;

    public SelectCountryScene(MirSceneContext ctx) => _ctx = ctx;

    public void OnEnter() => _ctx.Log?.Invoke("[scene] SelectCountry enter");

    public void OnLeave() => _ctx.Log?.Invoke("[scene] SelectCountry leave");

    public void Tick(long nowTimestamp, long nowMs)
    {
        // Old DrawScrn.ChangeScene has no stSelectCountry scene assignment, so there is no independent per-frame scene logic here.
    }
}
