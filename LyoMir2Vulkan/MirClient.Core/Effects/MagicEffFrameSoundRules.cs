namespace MirClient.Core.Effects;

using MirClient.Core.Systems;

public static class MagicEffFrameSoundRules
{
    public const int DragonExplosionEffectNumber = MagicEffExplosionAtlas.DragonExplosionEffectNumber;
    public const int DragonExplosionSoundFrame = 5;
    public const int DragonExplosionShakeX = 4;
    public const int DragonExplosionShakeY = 2;
    public const int DragonBlastEffectNumber = MagicEffExplosionAtlas.DragonBlastEffectNumber;
    public const int DragonBlastShakeFrame = 4;
    public const int TeleportBujaukEffectNumber = 75;
    public const int TeleportBujaukFrameSoundFrame = 1;
    public const string TeleportBujaukFrameSoundFile = @"Wav\M39-2.wav";
    public const int TeleportBujaukFrameSoundRepeatCount = 2;
    public const int FlameBurstEffectNumber = 108;
    public const int DragonStrikeEffectNumber = 111;

    public static bool CanHaveFrameSound(MagicEffInstance effect) =>
        effect.EffectNumber == DragonExplosionEffectNumber && effect.MagicExplosionSoundId >= 0;

    public static bool CanHaveCrashSound(MagicEffInstance effect) =>
        effect.MagicExplosionSoundId >= 0 &&
        (effect.TargetActorId != 0 ||
            effect.EffectNumber is TeleportBujaukEffectNumber or FlameBurstEffectNumber or DragonStrikeEffectNumber);

    public static LegacyScreenShakeDecision ResolveScreenShakeFrame(MagicEffInstance effect, int frame)
    {
        if (effect.EffectNumber == DragonExplosionEffectNumber && frame == DragonExplosionSoundFrame)
            return new LegacyScreenShakeDecision(true, DragonExplosionShakeX, DragonExplosionShakeY);
        return LegacyScreenShakeDecision.None;
    }

    public static LegacyScreenShakeDecision ResolveScreenShakeFrame(MapMagicEffect effect, int frame)
    {
        if (effect.EffectNumber == DragonBlastEffectNumber && effect.EffectType == (int)MagicType.Explosion && frame == DragonBlastShakeFrame)
            return new LegacyScreenShakeDecision(true, DragonExplosionShakeX, DragonExplosionShakeY);

        return LegacyScreenShakeDecision.None;
    }

    public static MagicEffFrameSoundDecision ResolvePlaySoundExFrame(
        MagicEffInstance effect,
        int frame,
        int sourceX,
        int sourceY,
        int ownerX,
        int ownerY)
    {
        if (!CanHaveFrameSound(effect) || frame != DragonExplosionSoundFrame)
            return MagicEffFrameSoundDecision.None;

        return new MagicEffFrameSoundDecision(
            ShouldPlay: true,
            SoundId: effect.MagicExplosionSoundId,
            SourceX: sourceX,
            SourceY: sourceY,
            TargetX: ownerX,
            TargetY: ownerY);
    }

    public static MagicEffFrameFileSoundDecision ResolveFrameFileSound(MagicEffInstance effect, int frame)
    {
        if (effect.EffectNumber == TeleportBujaukEffectNumber &&
            effect.EffectType == (byte)MagicType.ExploBujauk &&
            frame == TeleportBujaukFrameSoundFrame)
        {
            return new MagicEffFrameFileSoundDecision(
                ShouldPlay: true,
                FileName: TeleportBujaukFrameSoundFile,
                RepeatCount: TeleportBujaukFrameSoundRepeatCount);
        }

        return MagicEffFrameFileSoundDecision.None;
    }

    public static MagicEffCrashSoundDecision ResolveCrashPlaySound(
        MagicEffInstance effect,
        int sourceX,
        int sourceY)
    {
        if (!CanHaveCrashSound(effect))
            return MagicEffCrashSoundDecision.None;

        return new MagicEffCrashSoundDecision(
            ShouldPlay: true,
            SoundId: effect.MagicExplosionSoundId,
            SourceX: sourceX,
            SourceY: sourceY);
    }
}

public readonly record struct MagicEffFrameSoundDecision(
    bool ShouldPlay,
    int SoundId,
    int SourceX,
    int SourceY,
    int TargetX,
    int TargetY)
{
    public static MagicEffFrameSoundDecision None { get; } = new(false, -1, 0, 0, 0, 0);
}

public readonly record struct MagicEffFrameFileSoundDecision(
    bool ShouldPlay,
    string FileName,
    int RepeatCount)
{
    public static MagicEffFrameFileSoundDecision None { get; } = new(false, string.Empty, 0);
}

public readonly record struct MagicEffCrashSoundDecision(
    bool ShouldPlay,
    int SoundId,
    int SourceX,
    int SourceY)
{
    public static MagicEffCrashSoundDecision None { get; } = new(false, -1, 0, 0);
}
