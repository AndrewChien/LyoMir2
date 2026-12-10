using MirClient.Core.Util;
using MirClient.Core.World;
using MirClient.Protocol;

namespace MirClient.Core.Effects;

public readonly record struct MagicEffTargetPosition(float X, float Y);

public readonly record struct MagicEffDrawState(
    bool HasEffect,
    bool IsExplosion,
    float X,
    float Y,
    float TargetX,
    float TargetY,
    byte Dir16,
    long ExplosionElapsedMs);

public static class MagicEffRuntimeRules
{
    public const int LegacyTargetCrashDistancePixels = 15;
    public const int LegacyFlyVelocityMagnitudePixels = 500;
    public const int LegacyTargetFlyDivisorMs = 700;
    public const int LegacySpecialTargetlessFlyDivisorMs = 500;
    public const int LegacyTargetVelocitySmoothingDivisor = 10;
    private const long LegacyMaxLifetimeMs = 10_000;

    public static MagicEffInstance Initialize(
        MagicEffInstance effect,
        Func<int, MagicEffTargetPosition?>? resolveTargetPosition = null)
    {
        float targetX = effect.ToX;
        float targetY = effect.ToY;
        if (effect.TargetActorId != 0 && resolveTargetPosition?.Invoke(effect.TargetActorId) is { } targetPosition)
        {
            targetX = targetPosition.X;
            targetY = targetPosition.Y;
        }

        byte dir16 = ComputeDir16(effect.FromX, effect.FromY, targetX, targetY);
        (float velocityX, float velocityY) = ComputeLegacyVelocity(
            effect.FromX * Grobal2.UNITX,
            effect.FromY * Grobal2.UNITY,
            targetX * Grobal2.UNITX,
            targetY * Grobal2.UNITY);

        return effect with
        {
            Dir16 = dir16,
            TravelDurationMs = effect.TargetActorId != 0
                ? 0
                : effect.TravelDurationMs,
            FlyPixelX = effect.FromX * Grobal2.UNITX,
            FlyPixelY = effect.FromY * Grobal2.UNITY,
            FlyVelocityPixelX = velocityX,
            FlyVelocityPixelY = velocityY,
            LastShiftMs = effect.StartMs,
            LastDir16 = dir16,
            CurrentTargetX = (int)MathF.Round(targetX),
            CurrentTargetY = (int)MathF.Round(targetY)
        };
    }

    public static bool TryAdvance(
        MagicEffInstance effect,
        long nowMs,
        Func<int, MagicEffTargetPosition?>? resolveTargetPosition,
        Func<int, int, int, int, bool>? onCrash,
        out MagicEffInstance advanced)
    {
        advanced = Advance(effect, nowMs, resolveTargetPosition, onCrash);
        return !ShouldRemove(advanced, nowMs);
    }

    public static MagicEffDrawState ResolveDrawState(
        MagicEffInstance effect,
        long nowMs,
        Func<int, MagicEffTargetPosition?>? resolveTargetPosition)
    {
        if (effect.EffectNumber == 0)
            return default;

        MagicEffInstance current = effect;
        if (current.TargetActorId != 0 &&
            current.ExplosionStartMs == 0 &&
            resolveTargetPosition?.Invoke(current.TargetActorId) is { } targetPosition)
        {
            current = current with
            {
                CurrentTargetX = (int)MathF.Round(targetPosition.X),
                CurrentTargetY = (int)MathF.Round(targetPosition.Y)
            };
        }

        if (current.ExplosionStartMs > 0)
        {
            MagicEffTargetPosition explosionPosition = ResolveExplosionPosition(current, resolveTargetPosition);
            long explosionElapsed = nowMs - current.ExplosionStartMs;
            if (explosionElapsed < 0)
                explosionElapsed = 0;

            return new MagicEffDrawState(
                HasEffect: true,
                IsExplosion: true,
                X: explosionPosition.X,
                Y: explosionPosition.Y,
                TargetX: explosionPosition.X,
                TargetY: explosionPosition.Y,
                Dir16: current.Dir16,
                ExplosionElapsedMs: explosionElapsed);
        }

        if (current.TargetActorId != 0)
        {
            return new MagicEffDrawState(
                HasEffect: true,
                IsExplosion: false,
                X: current.FlyPixelX / Grobal2.UNITX,
                Y: current.FlyPixelY / Grobal2.UNITY,
                TargetX: current.CurrentTargetX,
                TargetY: current.CurrentTargetY,
                Dir16: current.Dir16,
                ExplosionElapsedMs: 0);
        }

        long elapsed = nowMs - current.StartMs;
        if (elapsed < 0)
            elapsed = 0;

        int travelDurationMs = current.TravelDurationMs;
        if (travelDurationMs < 0)
            travelDurationMs = 0;

        if (travelDurationMs > 0 && elapsed < travelDurationMs)
        {
            float t = Math.Clamp(elapsed / (float)travelDurationMs, 0f, 1f);
            float x = current.FromX + ((current.ToX - current.FromX) * t);
            float y = current.FromY + ((current.ToY - current.FromY) * t);

            return new MagicEffDrawState(
                HasEffect: true,
                IsExplosion: false,
                X: x,
                Y: y,
                TargetX: current.ToX,
                TargetY: current.ToY,
                Dir16: current.Dir16,
                ExplosionElapsedMs: 0);
        }

        long targetlessExplosionElapsed = elapsed - travelDurationMs;
        if (targetlessExplosionElapsed < 0)
            targetlessExplosionElapsed = 0;

        return new MagicEffDrawState(
            HasEffect: true,
            IsExplosion: true,
            X: current.ToX,
            Y: current.ToY,
            TargetX: current.ToX,
            TargetY: current.ToY,
            Dir16: current.Dir16,
            ExplosionElapsedMs: targetlessExplosionElapsed);
    }

    public static int ComputeTravelDurationMs(int fromX, int fromY, int toX, int toY)
    {
        long dxPx = (long)(toX - fromX) * Grobal2.UNITX;
        long dyPx = (long)(toY - fromY) * Grobal2.UNITY;
        long dominantPx = Math.Max(Math.Abs(dxPx), Math.Abs(dyPx));
        if (dominantPx <= 0)
            return 0;

        long durationMs = (dominantPx * 900 + 499) / 500;
        if (durationMs <= 0)
            return 0;
        if (durationMs > int.MaxValue)
            return int.MaxValue;

        return (int)durationMs;
    }

    public static byte ComputeDir16(float fromX, float fromY, float toX, float toY)
    {
        int dxPx = (int)MathF.Round((toX - fromX) * Grobal2.UNITX);
        int dyPx = (int)MathF.Round((toY - fromY) * Grobal2.UNITY);
        int dir = ClFunc.GetFlyDirection16(0, 0, dxPx, dyPx);
        if (dir < 0)
            dir = 0;
        if (dir > 15)
            dir %= 16;

        return (byte)dir;
    }

    private static MagicEffInstance Advance(
        MagicEffInstance effect,
        long nowMs,
        Func<int, MagicEffTargetPosition?>? resolveTargetPosition,
        Func<int, int, int, int, bool>? onCrash)
    {
        if (effect.EffectNumber == 0)
            return effect;

        if (nowMs <= 0)
            nowMs = effect.StartMs > 0 ? effect.StartMs : Environment.TickCount64;

        long startMs = effect.StartMs > 0 ? effect.StartMs : nowMs;
        MagicEffInstance current = effect.StartMs > 0 ? effect : effect with { StartMs = startMs };
        if (current.LastShiftMs <= 0)
            current = current with { LastShiftMs = startMs };

        if (current.TargetActorId == 0 || current.ExplosionStartMs > 0)
            return current;

        MagicEffTargetPosition? target = resolveTargetPosition?.Invoke(current.TargetActorId);
        if (target == null)
            return current;

        long deltaMs = nowMs - current.LastShiftMs;
        if (deltaMs < 0)
            deltaMs = 0;

        float targetPixelX = target.Value.X * Grobal2.UNITX;
        float targetPixelY = target.Value.Y * Grobal2.UNITY;
        (float desiredVelocityX, float desiredVelocityY) = ComputeLegacyVelocity(
            current.FlyPixelX,
            current.FlyPixelY,
            targetPixelX,
            targetPixelY);

        float velocityX = SmoothVelocity(current.FlyVelocityPixelX, desiredVelocityX);
        float velocityY = SmoothVelocity(current.FlyVelocityPixelY, desiredVelocityY);
        int flyDivisorMs = IsSpecialTargetlessCrashEffect(current.EffectNumber)
            ? LegacySpecialTargetlessFlyDivisorMs
            : LegacyTargetFlyDivisorMs;
        float flyPixelX = current.FlyPixelX + (velocityX * deltaMs / flyDivisorMs);
        float flyPixelY = current.FlyPixelY + (velocityY * deltaMs / flyDivisorMs);
        byte passDir16 = ComputeDir16(
            flyPixelX / Grobal2.UNITX,
            flyPixelY / Grobal2.UNITY,
            target.Value.X,
            target.Value.Y);
        bool crash =
            (MathF.Abs(targetPixelX - flyPixelX) <= LegacyTargetCrashDistancePixels &&
             MathF.Abs(targetPixelY - flyPixelY) <= LegacyTargetCrashDistancePixels) ||
            OverThrough(current.LastDir16, passDir16);

        current = current with
        {
            FlyPixelX = flyPixelX,
            FlyPixelY = flyPixelY,
            FlyVelocityPixelX = velocityX,
            FlyVelocityPixelY = velocityY,
            LastShiftMs = nowMs,
            LastDir16 = passDir16,
            Dir16 = passDir16,
            CurrentTargetX = (int)MathF.Round(target.Value.X),
            CurrentTargetY = (int)MathF.Round(target.Value.Y)
        };

        if (!crash)
            return current;

        int crashX = (int)MathF.Round(target.Value.X);
        int crashY = (int)MathF.Round(target.Value.Y);
        if (onCrash?.Invoke(current.OwnerActorId, current.MagicExplosionSoundId, crashX, crashY) == true)
        {
            current = current with { MagicExplosionSoundId = -1 };
        }

        return current with
        {
            ExplosionStartMs = nowMs,
            CurrentTargetX = crashX,
            CurrentTargetY = crashY
        };
    }

    private static bool ShouldRemove(MagicEffInstance effect, long nowMs)
    {
        if (effect.EffectNumber == 0)
            return true;

        long startMs = effect.StartMs > 0 ? effect.StartMs : nowMs;
        long elapsed = nowMs - startMs;
        if (elapsed < 0)
            elapsed = 0;

        if (elapsed > LegacyMaxLifetimeMs)
            return true;

        int explosionFrames = 0;
        int explosionFrameTimeMs = 0;
        if (!MagicEffExplosionAtlas.TryGetInfo(
                effect.EffectNumber,
                effect.EffectType,
                effect.MagicLevel,
                out _,
                out _,
                out explosionFrames,
                out explosionFrameTimeMs) ||
            explosionFrames <= 0 ||
            explosionFrameTimeMs <= 0)
        {
            MagicEffTimelineInfo fallback = MagicEffTimeline.Get(effect.EffectType);
            explosionFrames = fallback.ExplosionFrames;
            explosionFrameTimeMs = fallback.FrameTimeMs;
        }

        long explosionDurationMs = (long)explosionFrames * explosionFrameTimeMs;
        if (explosionDurationMs < 0)
            explosionDurationMs = 0;

        if (effect.TargetActorId != 0)
        {
            if (effect.ExplosionStartMs <= 0)
                return false;

            long explosionElapsed = nowMs - effect.ExplosionStartMs;
            return explosionDurationMs > 0 && explosionElapsed >= explosionDurationMs;
        }

        int travelDurationMs = effect.TravelDurationMs;
        if (travelDurationMs < 0)
            travelDurationMs = 0;

        long totalDurationMs = travelDurationMs + explosionDurationMs;
        return totalDurationMs > 0 && elapsed >= totalDurationMs;
    }

    private static MagicEffTargetPosition ResolveExplosionPosition(
        MagicEffInstance effect,
        Func<int, MagicEffTargetPosition?>? resolveTargetPosition)
    {
        if (effect.TargetActorId != 0 && resolveTargetPosition?.Invoke(effect.TargetActorId) is { } targetPosition)
            return targetPosition;

        if (effect.CurrentTargetX != 0 || effect.CurrentTargetY != 0)
            return new MagicEffTargetPosition(effect.CurrentTargetX, effect.CurrentTargetY);

        return new MagicEffTargetPosition(effect.ToX, effect.ToY);
    }

    private static (float X, float Y) ComputeLegacyVelocity(
        float fromPixelX,
        float fromPixelY,
        float toPixelX,
        float toPixelY)
    {
        float dx = toPixelX - fromPixelX;
        float dy = toPixelY - fromPixelY;
        float tax = dx != 0 ? MathF.Abs(dx) : 1f;
        float tay = dy != 0 ? MathF.Abs(dy) : 1f;

        if (MathF.Abs(dx) > MathF.Abs(dy))
            return (MathF.Round(dx * (LegacyFlyVelocityMagnitudePixels / tax)), MathF.Round(dy * (LegacyFlyVelocityMagnitudePixels / tax)));

        return (MathF.Round(dx * (LegacyFlyVelocityMagnitudePixels / tay)), MathF.Round(dy * (LegacyFlyVelocityMagnitudePixels / tay)));
    }

    private static float SmoothVelocity(float current, float desired)
    {
        if (current < desired)
            return current + Math.Max(1f, MathF.Truncate((desired - current) / LegacyTargetVelocitySmoothingDivisor));
        if (current > desired)
            return current - Math.Max(1f, MathF.Truncate((current - desired) / LegacyTargetVelocitySmoothingDivisor));

        return current;
    }

    private static bool OverThrough(byte oldDir, byte newDir)
    {
        if (Math.Abs(oldDir - newDir) < 2)
            return false;

        return !((oldDir == 0 && newDir == 15) || (oldDir == 15 && newDir == 0));
    }

    private static bool IsSpecialTargetlessCrashEffect(int effectNumber) => effectNumber is 75 or 108 or 111;
}
