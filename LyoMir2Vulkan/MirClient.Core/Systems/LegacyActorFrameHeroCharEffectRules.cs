using MirClient.Core.Effects;
using MirClient.Protocol;

namespace MirClient.Core.Systems;

public readonly record struct LegacyActorFrameHeroCharEffectDecision(
    bool ShouldCreateEffect,
    LegacyHeroCharEffectPrototype Prototype)
{
    public static LegacyActorFrameHeroCharEffectDecision None { get; } = new(false, default);
}

public static class LegacyActorFrameHeroCharEffectRules
{
    public const int SpecialSkillEffectFrame = 1;
    public const int DragonLightingRace = 122;
    public const int DragonLightingTriggerFrame = 4;
    public const int GhostShipLightingRace = 123;
    public const int GhostShipLightingTriggerFrame = 4;

    public static bool TryResolveHumanSpecialSkillFrame(int effectNumber, long elapsedMs, out int frame)
    {
        frame = -1;
        if (!IsSpecialSkillEffectNumber(effectNumber))
            return false;

        if (elapsedMs < 0)
            elapsedMs = 0;

        if (!TryGetSpecialSkillActionTiming(effectNumber, out int frames, out int frameTimeMs))
            return false;

        long totalMs = (long)frames * frameTimeMs;
        if (totalMs <= 0 || elapsedMs >= totalMs)
            return false;

        frame = ClampFrame(elapsedMs, frames, frameTimeMs);
        return true;
    }

    public static LegacyActorFrameHeroCharEffectDecision ResolveHumanSpecialSkillEffect(
        ushort action,
        int effectNumber,
        int frame)
    {
        if (action != Grobal2.SM_SPELL || frame != SpecialSkillEffectFrame || !IsSpecialSkillEffectNumber(effectNumber))
            return LegacyActorFrameHeroCharEffectDecision.None;

        return new LegacyActorFrameHeroCharEffectDecision(true, LegacyHeroCharEffectRules.SpecialSkill);
    }

    public static bool IsDragonLightingHeroCharEffectCandidate(int race, ushort action) =>
        race == DragonLightingRace && action == Grobal2.SM_LIGHTING;

    public static LegacyActorFrameHeroCharEffectDecision ResolveMonsterFrameHeroCharEffect(
        ushort action,
        int race,
        int frame)
    {
        if (!IsDragonLightingHeroCharEffectCandidate(race, action) || frame != DragonLightingTriggerFrame)
            return LegacyActorFrameHeroCharEffectDecision.None;

        return new LegacyActorFrameHeroCharEffectDecision(true, LegacyHeroCharEffectRules.DragonLighting);
    }

    public static bool IsGhostShipLightingHeroCharEffectCandidate(int race, int appearance, ushort action) =>
        race == GhostShipLightingRace &&
        action == Grobal2.SM_LIGHTING &&
        appearance is 354 or 815;

    public static LegacyActorFrameHeroCharEffectDecision ResolveGhostShipLightingHeroCharEffect(
        ushort action,
        int race,
        int appearance,
        int frame)
    {
        if (!IsGhostShipLightingHeroCharEffectCandidate(race, appearance, action) || frame != GhostShipLightingTriggerFrame)
            return LegacyActorFrameHeroCharEffectDecision.None;

        return new LegacyActorFrameHeroCharEffectDecision(true, LegacyHeroCharEffectRules.DragonLighting);
    }

    public static bool IsSpecialSkillEffectNumber(int effectNumber) =>
        effectNumber is >= 104 and <= 110 or >= 112 and <= 114;

    private static bool TryGetSpecialSkillActionTiming(int effectNumber, out int frames, out int frameTimeMs)
    {
        frames = 0;
        frameTimeMs = 0;

        if (!LegacyHumanSpellActionRules.TryGetCboSpellActionInfo(effectNumber, out LegacyHumanSpellActionInfo info))
            return false;

        frames = info.Frames;
        frameTimeMs = info.FrameTimeMs;
        return true;
    }

    private static int ClampFrame(long elapsedMs, int frames, int frameTimeMs)
    {
        int frame = (int)(elapsedMs / frameTimeMs);
        if (frame < 0)
            return 0;
        return frame >= frames ? frames - 1 : frame;
    }
}
