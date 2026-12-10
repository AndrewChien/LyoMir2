using MirClient.Protocol;

namespace MirClient.Core.Systems;

public static class LegacySceneMusicRules
{
    public const int DefaultVarUi = 185;
    public const int MainThemeSoundId = 102;
    public const long PlaySceneMainThemeInitialDelayMs = 1;
    public const long PlaySceneMainThemeIntervalMs = 46_000;

    public static LegacySceneMusicDecision ResolveIntroBgm(int varUi = DefaultVarUi) =>
        LegacySceneMusicDecision.PlayLoopFile(varUi == 176 ? @"wav\Game over2.wav" : @"wav\log-in-long2.wav");

    public static LegacySceneMusicDecision ResolveSelectBgm(int varUi = DefaultVarUi) =>
        LegacySceneMusicDecision.PlayLoopFile(varUi == 176 ? @"wav\sellect-loop2.wav" : @"wav\main_theme.wav");

    public static LegacySceneMusicDecision ResolveGameOverBgm() =>
        LegacySceneMusicDecision.PlayLoopFile(@"wav\game over2.wav");

    public static LegacySceneMusicDecision ResolveIntroSceneClose() =>
        LegacySceneMusicDecision.SilenceSound;

    public static LegacySceneMusicDecision ResolveSelectSceneClose() =>
        LegacySceneMusicDecision.SilenceSound;

    public static LegacySceneMusicDecision ResolvePlaySceneClose() =>
        LegacySceneMusicDecision.SilenceSound;

    public static LegacySceneMusicDecision ResolveMapMusic(int musicId, bool musicEnabled = true)
    {
        if (!musicEnabled || musicId < 0)
            return LegacySceneMusicDecision.SilenceSound;

        return ResolveMapMusicChanged(musicId, previousMusicId: null);
    }

    public static LegacySceneMusicDecision ResolveMapMusicChanged(int musicId, int? previousMusicId, bool musicEnabled = true)
    {
        if (!musicEnabled || musicId < 0)
            return LegacySceneMusicDecision.SilenceSound;

        if (previousMusicId.HasValue && previousMusicId.Value == musicId)
            return LegacySceneMusicDecision.NoChange;

        return LegacySceneMusicDecision.PlayLoopFile(@$"Music\{musicId}.mp3");
    }

    public static LegacySceneMusicDecision ResolveEffectSoundOption(bool soundEnabled, int lastMapMusicId)
    {
        if (!soundEnabled)
            return LegacySceneMusicDecision.SilenceSound;

        if (lastMapMusicId >= 0)
            return LegacySceneMusicDecision.PlayLoopFile(@$"Music\{lastMapMusicId}.mp3");

        return LegacySceneMusicDecision.NoChange;
    }

    public static LegacySceneMusicDecision ResolveActorActionSound(ushort ident, bool isMyself)
    {
        if (ident == Grobal2.SM_NOWDEATH && isMyself)
            return ResolveGameOverBgm();

        if (ident is Grobal2.SM_ALIVE or Grobal2.SM_DIGUP)
            return LegacySceneMusicDecision.SilenceSound;

        return LegacySceneMusicDecision.NoChange;
    }

    public static long ResolvePlaySceneMainThemeInitialDueMs(long nowMs) =>
        nowMs + PlaySceneMainThemeInitialDelayMs;

    public static LegacySceneSoundTickDecision ResolvePlaySceneMainThemeTick(
        long nowMs,
        long nextDueMs,
        bool inPlayScene)
    {
        if (!inPlayScene)
            return LegacySceneSoundTickDecision.Disabled;

        if (nextDueMs <= 0)
        {
            return new LegacySceneSoundTickDecision(
                ShouldPlay: false,
                SoundId: MainThemeSoundId,
                NextDueMs: ResolvePlaySceneMainThemeInitialDueMs(nowMs));
        }

        if (nowMs < nextDueMs)
        {
            return new LegacySceneSoundTickDecision(
                ShouldPlay: false,
                SoundId: MainThemeSoundId,
                NextDueMs: nextDueMs);
        }

        return new LegacySceneSoundTickDecision(
            ShouldPlay: true,
            SoundId: MainThemeSoundId,
            NextDueMs: nowMs + PlaySceneMainThemeIntervalMs);
    }
}

public readonly record struct LegacySceneMusicDecision(
    LegacySceneMusicAction Action,
    string FileName,
    bool Loop)
{
    public static LegacySceneMusicDecision NoChange => new(
        LegacySceneMusicAction.NoChange,
        string.Empty,
        Loop: false);

    public static LegacySceneMusicDecision SilenceSound => new(
        LegacySceneMusicAction.SilenceSound,
        string.Empty,
        Loop: false);

    public static LegacySceneMusicDecision PlayLoopFile(string fileName) => new(
        LegacySceneMusicAction.PlayLoopFile,
        fileName,
        Loop: true);
}

public enum LegacySceneMusicAction
{
    NoChange = -1,
    SilenceSound = 0,
    PlayLoopFile = 1
}

public readonly record struct LegacySceneSoundTickDecision(
    bool ShouldPlay,
    int SoundId,
    long NextDueMs)
{
    public static LegacySceneSoundTickDecision Disabled => new(
        ShouldPlay: false,
        SoundId: LegacySceneMusicRules.MainThemeSoundId,
        NextDueMs: 0);
}
