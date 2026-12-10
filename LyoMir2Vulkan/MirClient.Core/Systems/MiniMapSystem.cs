namespace MirClient.Core.Systems;

public sealed class MiniMapSystem
{
    private const long RequestCooldownMs = 3000;
    private const long BlinkIntervalMs = 300;
    public const int LocalViewLevel = 1;
    public const int ExpandedViewLevel = 2;
    public const int PopupViewLevel = 3;
    public const int FullViewLevel = ExpandedViewLevel;
    public const int LocalSize = 120;
    public const int FullSize = 200;
    public const int PopupSize = 400;

    public int ViewLevel { get; private set; }
    public bool IsOpen { get; private set; }
    public bool AutoPlayRequestPending { get; private set; }
    public long LastRequestMs { get; private set; }
    public long NextRequestAllowedMs { get; private set; }
    public long LastBlinkMs { get; private set; }
    public bool BlinkOn { get; private set; }

    public void Reset()
    {
        ViewLevel = 0;
        IsOpen = false;
        AutoPlayRequestPending = false;
        LastRequestMs = 0;
        NextRequestAllowedMs = 0;
        LastBlinkMs = 0;
        BlinkOn = false;
    }

    public void Tick(long nowMs)
    {
        if (!IsOpen)
            return;

        if (nowMs - LastBlinkMs < BlinkIntervalMs)
            return;

        LastBlinkMs = nowMs;
        BlinkOn = !BlinkOn;
    }

    public MiniMapToggleResult Toggle(long nowMs)
    {
        if (!IsOpen)
        {
            if (nowMs <= NextRequestAllowedMs)
                return new MiniMapToggleResult(ViewLevel, Request: false);

            MarkRequestSent(nowMs);
            ViewLevel = LocalViewLevel;
            return new MiniMapToggleResult(ViewLevel, Request: true);
        }

        if (ViewLevel >= PopupViewLevel)
        {
            ViewLevel = 0;
            IsOpen = false;
            return new MiniMapToggleResult(ViewLevel, Request: false);
        }

        ViewLevel++;
        return new MiniMapToggleResult(ViewLevel, Request: false);
    }

    public void MarkRequestSent(long nowMs)
    {
        LastRequestMs = nowMs;
        NextRequestAllowedMs = nowMs + RequestCooldownMs;
    }

    public void MarkAutoPlayRequestSent(long nowMs)
    {
        LastRequestMs = nowMs;
        NextRequestAllowedMs = nowMs + RequestCooldownMs;
        AutoPlayRequestPending = true;
    }

    public void CompleteReadResponse(long nowMs)
    {
        NextRequestAllowedMs = nowMs;
        AutoPlayRequestPending = false;
    }

    public void CompleteReadFail(long nowMs)
    {
        NextRequestAllowedMs = nowMs;
    }

    public void Close()
    {
        IsOpen = false;
        ViewLevel = 0;
    }

    public void EnsureVisibleLevel()
    {
        IsOpen = true;
        if (ViewLevel <= 0)
            ViewLevel = LocalViewLevel;
    }

    public int StepViewLevelByMapClick()
    {
        if (ViewLevel >= PopupViewLevel)
            return ViewLevel;

        if (ViewLevel >= LocalViewLevel)
            ViewLevel--;
        else
            ViewLevel++;

        return ViewLevel;
    }

    public static bool ShouldShowMapDesc(int viewLevel, int fullMap) =>
        (fullMap == LocalViewLevel && viewLevel == LocalViewLevel) ||
        (fullMap == 0 && viewLevel != LocalViewLevel);

    public readonly record struct MiniMapToggleResult(int ViewLevel, bool Request);
}
