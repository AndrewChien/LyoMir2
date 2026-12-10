using MirClient.Protocol;

namespace MirClient.Core.Systems;

public enum LegacyHumanStateEffectArchive
{
    Magic,
    Magic6,
    Magic8Images2,
    Magic10
}

public readonly record struct LegacyHumanStateEffectImageRef(
    LegacyHumanStateEffectArchive Archive,
    int ImageIndex);

public static class LegacyHumanStateEffectRules
{
    public const int MagicShieldState = 0x0010_0000;
    public const int AdvancedMagicShieldState = 0x0008_0000;
    public const int BodyAttachState = 0x0004_0000;
    public const int DragonTransformState = 0x0002_0000;

    public const int MagicShieldBase = 3890;
    public const int MagicShieldStruckBase = 3900;
    public const int AdvancedMagicShieldStruckIndex = 720;
    public const int AdvancedMagicShieldBase = 730;
    public const int BodyAttachBase = 2040;
    public const int DragonTransformBase = 160;

    public const int MagicShieldFrameIntervalMs = 200;
    public const int AdvancedMagicShieldFrameIntervalMs = 200;
    public const int BodyAttachFrameIntervalMs = 120;
    public const int DragonTransformFrameIntervalMs = 80;

    public static bool ShouldDrawStateEffects(ushort action, bool useCboLib) =>
        ShouldDrawStateEffects(action, useCboLib, isDead: false);

    public static bool ShouldDrawStateEffects(ushort action, bool useCboLib, bool isDead) =>
        !useCboLib && !isDead && !IsDeadAction(action);

    public static int BuildImageRefs(
        int status,
        ushort action,
        bool useCboLib,
        long nowMs,
        long elapsedMs,
        Span<LegacyHumanStateEffectImageRef> images) =>
        BuildImageRefs(status, action, useCboLib, false, nowMs, elapsedMs, images);

    public static int BuildImageRefs(
        int status,
        ushort action,
        bool useCboLib,
        bool isDead,
        long nowMs,
        long elapsedMs,
        Span<LegacyHumanStateEffectImageRef> images)
    {
        if (status == 0 || !ShouldDrawStateEffects(action, useCboLib, isDead))
            return 0;

        int count = 0;
        if ((status & MagicShieldState) != 0)
        {
            count = AddImage(
                images,
                count,
                new LegacyHumanStateEffectImageRef(
                    LegacyHumanStateEffectArchive.Magic,
                    ResolveMagicShieldImageIndex(action, nowMs, elapsedMs)));
        }

        if ((status & AdvancedMagicShieldState) != 0)
        {
            count = AddImage(
                images,
                count,
                new LegacyHumanStateEffectImageRef(
                    LegacyHumanStateEffectArchive.Magic6,
                    ResolveAdvancedMagicShieldImageIndex(action, nowMs, elapsedMs)));
        }

        if ((status & BodyAttachState) != 0)
        {
            count = AddImage(
                images,
                count,
                new LegacyHumanStateEffectImageRef(
                    LegacyHumanStateEffectArchive.Magic8Images2,
                    BodyAttachBase + GetAnimatedFrame(nowMs, frameCount: 8, BodyAttachFrameIntervalMs)));
        }

        if ((status & DragonTransformState) != 0)
        {
            count = AddImage(
                images,
                count,
                new LegacyHumanStateEffectImageRef(
                    LegacyHumanStateEffectArchive.Magic10,
                    DragonTransformBase + GetAnimatedFrame(nowMs, frameCount: 26, DragonTransformFrameIntervalMs)));
        }

        return count;
    }

    public static int ResolveMagicShieldImageIndex(ushort action, long nowMs, long elapsedMs)
    {
        if (action == Grobal2.SM_STRUCK)
        {
            int struckFrame = GetElapsedFrame(elapsedMs, MagicShieldFrameIntervalMs);
            if (struckFrame < 3)
                return MagicShieldStruckBase + struckFrame;
        }

        return MagicShieldBase + GetAnimatedFrame(nowMs, frameCount: 3, MagicShieldFrameIntervalMs);
    }

    public static int ResolveAdvancedMagicShieldImageIndex(ushort action, long nowMs, long elapsedMs)
    {
        if (action == Grobal2.SM_STRUCK && GetElapsedFrame(elapsedMs, AdvancedMagicShieldFrameIntervalMs) < 6)
            return AdvancedMagicShieldStruckIndex;

        return AdvancedMagicShieldBase + GetAnimatedFrame(nowMs, frameCount: 2, AdvancedMagicShieldFrameIntervalMs);
    }

    private static bool IsDeadAction(ushort action) =>
        action is Grobal2.SM_DEATH or Grobal2.SM_NOWDEATH or Grobal2.SM_SKELETON;

    private static int AddImage(Span<LegacyHumanStateEffectImageRef> images, int count, LegacyHumanStateEffectImageRef image)
    {
        if ((uint)count >= (uint)images.Length)
            return count;

        images[count] = image;
        return count + 1;
    }

    private static int GetElapsedFrame(long elapsedMs, int frameIntervalMs)
    {
        if (elapsedMs < 0)
            elapsedMs = 0;

        return (int)(elapsedMs / Math.Max(1, frameIntervalMs));
    }

    private static int GetAnimatedFrame(long nowMs, int frameCount, int frameIntervalMs)
    {
        if (nowMs < 0)
            nowMs = 0;

        return (int)((nowMs / Math.Max(1, frameIntervalMs)) % Math.Max(1, frameCount));
    }
}
