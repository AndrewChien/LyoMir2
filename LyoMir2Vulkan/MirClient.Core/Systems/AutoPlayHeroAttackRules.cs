using MirClient.Protocol;
using MirClient.Protocol.Packets;

namespace MirClient.Core.Systems;

public static class AutoPlayHeroAttackRules
{
    public const int DefaultMagicRange = 8;
    public const int DefaultSpellTimeMs = 500;

    public const ushort WizardFireWallMagicId = 22;
    public const ushort WizardIceStormMagicId = 23;
    public const ushort WizardGroupLightMagicId = 33;
    public const ushort WizardGroupFireMagicId = 47;
    public const ushort WizardDragonMagicId = 58;
    public const ushort WizardLightningMagicId = 11;
    public const ushort WizardPassThroughLongMagicId = 10;
    public const ushort WizardPassThroughShortMagicId = 9;
    public const ushort WizardRepulsionMagicId = 8;
    public const ushort WizardFireBoomMagicId = 5;
    public const ushort WizardFireBallMagicId = 1;
    public const ushort LegacySmartShieldMagicId = 31;
    public const ushort TaoistHealMagicId = 2;
    public const ushort TaoistPoisonMagicId = 6;
    public const ushort TaoistSoulFireBallMagicId = 13;
    public const ushort TaoistMagicDefenceUpMagicId = 14;
    public const ushort TaoistDoubleDefenceUpMagicId = 15;
    public const ushort TaoistHideMagicId = 18;
    public const ushort TaoistDoubleScMagicId = 50;
    public const ushort TaoistSummonHolyDevaMagicId = 55;
    public const ushort TaoistSummonShinsuMagicId = 30;
    public const ushort TaoistSummonSkeletonMagicId = 17;
    public const ushort TaoistMoonSoulFireBallMagicId = 57;
    public const ushort TaoistRepulsionMagicId = 48;

    public const long TaoistSupportSpellCooldownMs = 5000;
    public const long TaoistFallbackHealCooldownMs = 3000;
    public const long TaoistRecallCooldownMs = 6000;
    public const long TaoistDoubleScCooldownMs = 90000;
    public const long TaoistPoisonCooldownMs = 3500;
    public const long HeroJoinAttackCooldownMs = 3000;
    public const int WizardPassThroughLongDistance = 8;
    public const int WizardPassThroughShortDistance = 5;
    public const int WizardPassThroughNormalThreshold = 3;
    public const int WizardPassThroughBoostThreshold = 1;
    public const int LegacySmartShieldState = 0x00100000;
    public const int LegacyTargetPoisonGreenState = unchecked((int)0x80000000);
    public const int LegacyTargetPoisonRedState = 0x40000000;
    public const int LegacySelfHideState = 0x00800000;
    public const int LegacyMagicDefenceUpState = 0x00200000;
    public const int LegacyDoubleDefenceUpState = 0x00400000;

    public static AutoPlayHeroAttackDecision Evaluate(
        AutoPlayHeroAttackContext context,
        Func<ushort, bool> hasMagic,
        AutoPlayHeroAttackTacticalState tactical = default,
        Func<ushort, bool>? hasHeroMagic = null)
    {
        ArgumentNullException.ThrowIfNull(hasMagic);
        hasHeroMagic ??= _ => false;

        int absX = Math.Abs(context.TargetX - context.SelfX);
        int absY = Math.Abs(context.TargetY - context.SelfY);
        bool adjacent = absX <= 1 && absY <= 1;
        bool ranged = absX > 2 || absY > 2;
        int magicRange = context.MagicRange > 0 ? context.MagicRange : DefaultMagicRange;
        bool inMagicRange = absX <= magicRange && absY <= magicRange;

        if (!context.CanNextAction || !context.ServerAcceptNextAction)
            return AutoPlayHeroAttackDecision.Hold("legacy action gate");

        return context.Job switch
        {
            0 => EvaluateWarrior(context, adjacent, hasMagic, hasHeroMagic),
            1 => EvaluateWizard(context, ranged, adjacent, inMagicRange, hasMagic, hasHeroMagic, tactical),
            2 => EvaluateTaoist(context, ranged, adjacent, inMagicRange, hasMagic, hasHeroMagic, tactical),
            _ => adjacent
                ? AutoPlayHeroAttackDecision.BasicHit("unknown job AttackTarget")
                : AutoPlayHeroAttackDecision.Chase("unknown job chase target")
        };
    }

    public static bool CanLegacyHeroJoinAttack(long nowMs, long latestJoinAttackMs)
    {
        if (latestJoinAttackMs <= 0)
            return true;

        return nowMs - latestJoinAttackMs > HeroJoinAttackCooldownMs;
    }

    public static bool TrySelectLegacyHeroJoinAttackMagic(
        AutoPlayHeroAttackContext context,
        Func<ushort, bool> hasHeroMagic,
        out ushort magicId)
    {
        ArgumentNullException.ThrowIfNull(hasHeroMagic);

        magicId = 0;
        if (!context.HasHero ||
            context.HeroEnergyType == 2 ||
            context.HeroEnergy <= 0 ||
            context.HeroEnergy < context.HeroMaxEnergy ||
            !context.HeroJoinAttackCooldownReady)
        {
            return false;
        }

        magicId = context.Job switch
        {
            0 => context.HeroJob switch
            {
                0 => 60,
                1 => 62,
                2 => 61,
                _ => 0
            },
            1 when context.CanNextSpell => context.HeroJob switch
            {
                0 => 62,
                1 => 65,
                2 => 64,
                _ => 0
            },
            2 when context.CanNextSpell => context.HeroJob switch
            {
                0 => 61,
                1 => 64,
                2 => 63,
                _ => 0
            },
            _ => 0
        };

        if (magicId == 0 || !hasHeroMagic(magicId))
            return false;

        if (!context.CanNextAction || !context.ServerAcceptNextAction)
            return false;

        return context.Job != 0 || context.CanNextHit;
    }

    private static AutoPlayHeroAttackDecision EvaluateWarrior(
        AutoPlayHeroAttackContext context,
        bool adjacent,
        Func<ushort, bool> hasMagic,
        Func<ushort, bool> hasHeroMagic)
    {
        bool fireSeriesSkill = context.SeriesSkillReady;

        if (CanCastLegacySmartShield(context, hasMagic))
            return CastLegacySmartShield(context, "smart shield before warrior attack", fireSeriesSkill);

        if (TrySelectLegacyHeroJoinAttackMagic(context, hasHeroMagic, out ushort joinMagicId))
            return AutoPlayHeroAttackDecision.HeroJoinAttack(joinMagicId, "warrior XPATTACK", fireSeriesSkill);

        return adjacent
            ? AutoPlayHeroAttackDecision.BasicHit("warrior AttackTarget", fireSeriesSkill: fireSeriesSkill)
            : AutoPlayHeroAttackDecision.Chase("warrior chase target", fireSeriesSkill: fireSeriesSkill);
    }

    public static bool CanNextSpell(
        long nowMs,
        long latestSpellMs,
        int spellTimeMs = DefaultSpellTimeMs,
        int magicDelayTimeMs = 0,
        bool speedRateEnabled = false,
        int magSpeedRate = 0)
    {
        if (latestSpellMs <= 0)
            return true;

        int interval = spellTimeMs + magicDelayTimeMs;
        if (speedRateEnabled)
            interval -= magSpeedRate * 20;

        return nowMs - latestSpellMs > interval;
    }

    public static int GetLegacyUseMagicDelayTimeMs(byte effectType, int delayTimeMs)
    {
        if (effectType == 0)
            return 0;

        long delay = 200L + delayTimeMs;
        if (delay <= 0)
            return 0;

        return delay > int.MaxValue ? int.MaxValue : (int)delay;
    }

    public static bool HasLegacyTaoistConsumable(
        ReadOnlySpan<ClientItem> bagSlots,
        IReadOnlyDictionary<int, ClientItem> useItems,
        string namePart)
    {
        ArgumentNullException.ThrowIfNull(useItems);

        if (useItems.TryGetValue(Grobal2.U_ARMRINGL, out ClientItem armRing) &&
            IsTaoistConsumable(armRing, namePart, checkNeedIdentify: false))
        {
            return true;
        }

        for (int i = Math.Min(6, bagSlots.Length); i < bagSlots.Length; i++)
        {
            if (IsTaoistConsumable(bagSlots[i], namePart, checkNeedIdentify: true))
                return true;
        }

        return false;
    }

    public static int CountLegacyAdjacentTargets(
        AutoPlayActorTarget target,
        IEnumerable<AutoPlayActorTarget> actors,
        bool customMonsterFilterEnabled,
        IReadOnlySet<string>? monsterFilterNames)
    {
        return CountLegacyAdjacentTargetsAt(
            target.X,
            target.Y,
            actors,
            customMonsterFilterEnabled,
            monsterFilterNames);
    }

    public static int CountLegacyAdjacentTargetsAt(
        int x,
        int y,
        IEnumerable<AutoPlayActorTarget> actors,
        bool customMonsterFilterEnabled,
        IReadOnlySet<string>? monsterFilterNames)
    {
        ArgumentNullException.ThrowIfNull(actors);

        int result = 1;
        foreach ((int offsetX, int offsetY) in LegacyAdjacentOffsets)
        {
            int targetX = x + offsetX;
            int targetY = y + offsetY;
            foreach (AutoPlayActorTarget actor in actors)
            {
                if (actor.X != targetX || actor.Y != targetY)
                    continue;

                if (AutoPlayTargetRules.IsProperTarget(actor, customMonsterFilterEnabled, monsterFilterNames))
                {
                    result++;
                    break;
                }
            }
        }

        return result;
    }

    public static int CountLegacyNearbyTargets(
        IEnumerable<AutoPlayActorTarget> actors,
        int selfX,
        int selfY,
        int threshold,
        bool customMonsterFilterEnabled,
        IReadOnlySet<string>? monsterFilterNames)
    {
        ArgumentNullException.ThrowIfNull(actors);

        int result = 0;
        foreach (AutoPlayActorTarget actor in actors)
        {
            if ((Math.Abs(actor.X - selfX) < threshold || Math.Abs(actor.Y - selfY) < threshold) &&
                AutoPlayTargetRules.IsProperTarget(actor, customMonsterFilterEnabled, monsterFilterNames))
            {
                result++;
            }
        }

        return result;
    }

    public static int CountLegacyWizardPassThroughTargets(
        AutoPlayHeroAttackContext context,
        IEnumerable<AutoPlayActorTarget> actors,
        int distance,
        bool customMonsterFilterEnabled,
        IReadOnlySet<string>? monsterFilterNames)
    {
        ArgumentNullException.ThrowIfNull(actors);

        if (distance <= 0)
            return 0;

        byte direction = GetLegacyNextDirection(context.SelfX, context.SelfY, context.TargetX, context.TargetY);
        (int startX, int startY) = StepByLegacyDirection(context.SelfX, context.SelfY, direction);
        (int endX, int endY) = StepByLegacyDirection(context.SelfX, context.SelfY, direction, distance);
        return CountLegacyMagicPassThroughTargets(
            startX,
            startY,
            endX,
            endY,
            actors,
            customMonsterFilterEnabled,
            monsterFilterNames);
    }

    public static int CountLegacyMagicPassThroughTargets(
        int startX,
        int startY,
        int endX,
        int endY,
        IEnumerable<AutoPlayActorTarget> actors,
        bool customMonsterFilterEnabled,
        IReadOnlySet<string>? monsterFilterNames)
    {
        ArgumentNullException.ThrowIfNull(actors);

        AutoPlayActorTarget[] actorSnapshot = actors as AutoPlayActorTarget[] ?? actors.ToArray();
        int count = 0;
        int x = startX;
        int y = startY;

        for (int i = 0; i <= 12; i++)
        {
            foreach (AutoPlayActorTarget actor in actorSnapshot)
            {
                if (actor.X == x &&
                    actor.Y == y &&
                    AutoPlayTargetRules.IsProperTarget(actor, customMonsterFilterEnabled, monsterFilterNames))
                {
                    count++;
                    break;
                }
            }

            if (x == endX && y == endY)
                break;

            byte direction = GetLegacyNextDirection(x, y, endX, endY);
            (int nextX, int nextY) = StepByLegacyDirection(x, y, direction);
            if (nextX == x && nextY == y)
                break;

            x = nextX;
            y = nextY;
        }

        return count;
    }

    public static bool TryGetLegacyWizardFireWallPoint(AutoPlayHeroAttackContext context, out int x, out int y)
    {
        byte direction = GetLegacyNextDirection(context.TargetX, context.TargetY, context.SelfX, context.SelfY);
        (x, y) = StepByLegacyDirection(context.TargetX, context.TargetY, direction);
        (x, y) = StepByLegacyDirection(x, y, direction);
        return true;
    }

    public static bool TryGetLegacyTaoistSummonPoint(AutoPlayHeroAttackContext context, out int x, out int y)
    {
        byte direction = GetLegacyNextDirection(context.SelfX, context.SelfY, context.TargetX, context.TargetY);
        (x, y) = StepByLegacyDirection(context.SelfX, context.SelfY, direction);
        return true;
    }

    public static bool TrySelectLegacyCloseDodgeRunTarget(
        AutoPlayHeroAttackContext context,
        Func<int, int, bool> canWalk,
        out AutoPlayDodgeRunTarget target)
    {
        ArgumentNullException.ThrowIfNull(canWalk);

        byte direction = GetLegacyNextDirection(context.SelfX, context.SelfY, context.TargetX, context.TargetY);
        for (int attempt = 0; attempt < 8; attempt++)
        {
            (int oneStepX, int oneStepY) = StepBackByLegacyDirection(context.SelfX, context.SelfY, direction);
            if (canWalk(oneStepX, oneStepY))
            {
                (int twoStepX, int twoStepY) = StepBackByLegacyDirection(context.SelfX, context.SelfY, direction, steps: 2);
                if (canWalk(twoStepX, twoStepY))
                {
                    target = new AutoPlayDodgeRunTarget(twoStepX, twoStepY, direction, UsedTwoStep: true);
                    return true;
                }

                target = new AutoPlayDodgeRunTarget(oneStepX, oneStepY, direction, UsedTwoStep: false);
                return true;
            }

            direction = (byte)((direction + 1) & 7);
        }

        target = default;
        return false;
    }

    private static AutoPlayHeroAttackDecision EvaluateWizard(
        AutoPlayHeroAttackContext context,
        bool ranged,
        bool adjacent,
        bool inMagicRange,
        Func<ushort, bool> hasMagic,
        Func<ushort, bool> hasHeroMagic,
        AutoPlayHeroAttackTacticalState tactical)
    {
        if (context.Level < 7)
            return adjacent
                ? AutoPlayHeroAttackDecision.BasicHit("wizard below level 7 AttackTarget")
                : AutoPlayHeroAttackDecision.Chase("wizard below level 7 chase target");

        if (CanCastLegacySmartShield(context, hasMagic))
            return CastLegacySmartShield(context, "smart shield before wizard attack");

        bool fireSeriesSkill = context.SeriesSkillReady && context.MagicLockTargetAlive;

        if (TrySelectLegacyHeroJoinAttackMagic(context, hasHeroMagic, out ushort joinMagicId))
            return AutoPlayHeroAttackDecision.HeroJoinAttack(joinMagicId, "wizard XPATTACK", fireSeriesSkill);

        if (ranged)
        {
            if (!inMagicRange)
                return AutoPlayHeroAttackDecision.Chase("wizard target outside magic range", fireSeriesSkill: fireSeriesSkill);

            if (!context.CanNextSpell)
                return AutoPlayHeroAttackDecision.Hold("wizard waiting CanNextSpell", fireSeriesSkill: fireSeriesSkill);

            if (tactical.TargetCount3 >= 15 &&
                hasMagic(WizardFireWallMagicId) &&
                TryGetLegacyWizardFireWallPoint(context, out int fireWallX, out int fireWallY) &&
                !tactical.WizardFireWallPointHasFireEvent)
            {
                return AutoPlayHeroAttackDecision.CastSpell(
                    WizardFireWallMagicId,
                    "wizard dense target firewall",
                    hasTargetPointOverride: true,
                    targetX: fireWallX,
                    targetY: fireWallY,
                    fireSeriesSkill: fireSeriesSkill);
            }

            bool consumePassThroughBoost = false;
            if (TrySelectLegacyWizardPassThroughMagic(
                    hasMagic,
                    tactical.WizardPassThroughLongCount,
                    tactical.WizardPassThroughShortCount,
                    WizardPassThroughNormalThreshold,
                    out ushort passThroughMagicId))
            {
                return AutoPlayHeroAttackDecision.CastSpell(
                    passThroughMagicId,
                    "wizard pass-through magic",
                    fireSeriesSkill: fireSeriesSkill);
            }

            if (tactical.WizardMagicPassThroughBoostCount > 0)
            {
                consumePassThroughBoost = true;
                if (TrySelectLegacyWizardPassThroughMagic(
                        hasMagic,
                        tactical.WizardPassThroughLongCount,
                        tactical.WizardPassThroughShortCount,
                        WizardPassThroughBoostThreshold,
                        out passThroughMagicId))
                {
                    return AutoPlayHeroAttackDecision.CastSpell(
                        passThroughMagicId,
                        "wizard boosted pass-through magic",
                        fireSeriesSkill: fireSeriesSkill,
                        consumeWizardMagicPassThroughBoost: true);
                }
            }

            AutoPlayHeroAttackDecision FinishWizardRanged(AutoPlayHeroAttackDecision decision) =>
                consumePassThroughBoost ? decision with { ConsumeWizardMagicPassThroughBoost = true } : decision;

            ushort baseMagicId = TrySelectWizardRangedMagic(hasMagic, out ushort selectedBaseMagicId)
                ? selectedBaseMagicId
                : WizardLightningMagicId;

            if (tactical.TargetAdjacentCount >= 2 &&
                TrySelectWizardGroupMagic(baseMagicId, hasMagic, tactical.Random7, tactical.Random8, out ushort groupMagicId))
            {
                return FinishWizardRanged(AutoPlayHeroAttackDecision.CastSpell(groupMagicId, "wizard grouped target magic", fireSeriesSkill: fireSeriesSkill));
            }

            if (hasMagic(baseMagicId))
            {
                ushort magicId = baseMagicId;
                return FinishWizardRanged(AutoPlayHeroAttackDecision.CastSpell(magicId, "wizard ranged magic", fireSeriesSkill: fireSeriesSkill));
            }

            return FinishWizardRanged(AutoPlayHeroAttackDecision.Chase("wizard has no staged ranged magic", fireSeriesSkill: fireSeriesSkill));
        }

        if (adjacent && context.CanNextSpell)
        {
            if (tactical.SelfAdjacentCount >= 5)
            {
                if (TrySelectWizardGroupMagic(
                        baseMagicId: 0,
                        hasMagic,
                        tactical.Random7,
                        tactical.Random8,
                        out ushort closeGroupMagicId))
                {
                    return AutoPlayHeroAttackDecision.CastSpell(
                        closeGroupMagicId,
                        "wizard close relief grouped magic",
                        fireSeriesSkill: fireSeriesSkill);
                }

                if (TrySelectWizardRangedMagic(hasMagic, out ushort closeBaseMagicId))
                {
                    return AutoPlayHeroAttackDecision.CastSpell(
                        closeBaseMagicId,
                        "wizard close relief base magic",
                        fireSeriesSkill: fireSeriesSkill);
                }

                return AutoPlayHeroAttackDecision.Chase("wizard close relief dodge path not modeled", fireSeriesSkill: fireSeriesSkill);
            }

            if (tactical.SelfAdjacentCount >= 4 && hasMagic(WizardRepulsionMagicId))
            {
                return AutoPlayHeroAttackDecision.CastSpell(
                    WizardRepulsionMagicId,
                    "wizard close self repulsion",
                    hasTargetPointOverride: true,
                    targetX: context.SelfX,
                    targetY: context.SelfY,
                    hasTargetActorIdOverride: true,
                    targetActorId: context.SelfId,
                    increaseWizardMagicPassThroughBoostBy: GetLegacyMagicPassThroughBoostIncrease(tactical),
                    fireSeriesSkill: fireSeriesSkill);
            }
        }

        if (adjacent && tactical.LegacyCloseDodgeEvaluated)
        {
            if (tactical.HasLegacyCloseDodgeRunTarget)
            {
                return AutoPlayHeroAttackDecision.DodgeRun(
                    tactical.LegacyCloseDodgeRunX,
                    tactical.LegacyCloseDodgeRunY,
                    "wizard close legacy dodge run",
                    fireSeriesSkill: fireSeriesSkill);
            }

            if (context.CanNextSpell)
            {
                if (TrySelectWizardGroupMagic(
                        baseMagicId: 0,
                        hasMagic,
                        tactical.Random7,
                        tactical.Random8,
                        out ushort forcedGroupMagicId))
                {
                    return AutoPlayHeroAttackDecision.CastSpell(
                        forcedGroupMagicId,
                        "wizard close forced attack after blocked dodge",
                        fireSeriesSkill: fireSeriesSkill);
                }

                if (TrySelectWizardRangedMagic(hasMagic, out ushort forcedBaseMagicId))
                {
                    return AutoPlayHeroAttackDecision.CastSpell(
                        forcedBaseMagicId,
                        "wizard close forced base attack after blocked dodge",
                        fireSeriesSkill: fireSeriesSkill);
                }
            }

            return AutoPlayHeroAttackDecision.Chase("wizard close dodge path blocked", fireSeriesSkill: fireSeriesSkill);
        }

        return adjacent
            ? AutoPlayHeroAttackDecision.BasicHit("wizard close AttackTarget", fireSeriesSkill: fireSeriesSkill)
            : AutoPlayHeroAttackDecision.Chase("wizard close chase target", fireSeriesSkill: fireSeriesSkill);
    }

    public static int GetLegacyHpPercent(int hp, int maxHp)
    {
        if (hp <= 0 || maxHp <= 0)
            return 0;

        return (int)Math.Round(hp * 100.0 / maxHp, MidpointRounding.AwayFromZero);
    }

    public static bool ShouldUseLegacyTaoistMoonSoulFireBall(
        int hp,
        int maxHp,
        int randomLowHp,
        int random10)
    {
        int hpPercent = GetLegacyHpPercent(hp, maxHp);
        return (hpPercent < 80 && randomLowHp > 5) || random10 > 6;
    }

    private static AutoPlayHeroAttackDecision EvaluateTaoist(
        AutoPlayHeroAttackContext context,
        bool ranged,
        bool adjacent,
        bool inMagicRange,
        Func<ushort, bool> hasMagic,
        Func<ushort, bool> hasHeroMagic,
        AutoPlayHeroAttackTacticalState tactical)
    {
        if (CanCastLegacySmartShield(context, hasMagic))
            return CastLegacySmartShield(context, "smart shield before taoist attack");

        bool hasSoulFire = hasMagic(TaoistSoulFireBallMagicId);
        bool hasAnyTaoistConsumable = context.HasBujuk || context.HasPoison;
        bool updateTaoistRecallTick = false;
        bool updateSupportSpellTick = false;

        AutoPlayHeroAttackDecision Finish(AutoPlayHeroAttackDecision decision) =>
            WithTaoistRecallTick(decision, updateTaoistRecallTick);

        if (tactical.TaoistRecallReady)
        {
            updateTaoistRecallTick = true;
            if (context.HasBujuk &&
                context.TaoistKnownSlaveCount == 0 &&
                TrySelectLegacyTaoistSummonMagic(hasMagic, out ushort summonMagicId) &&
                TryGetLegacyTaoistSummonPoint(context, out int summonX, out int summonY))
            {
                return AutoPlayHeroAttackDecision.CastSpell(
                    summonMagicId,
                    "taoist summon slave",
                    hasTargetPointOverride: true,
                    targetX: summonX,
                    targetY: summonY,
                    hasTargetActorIdOverride: true,
                    targetActorId: 0,
                    updateTaoistRecallTick: true);
            }
        }

        if (tactical.TaoistSupportSpellReady)
        {
            updateSupportSpellTick = true;
            if (TryEvaluateTaoistSupportSpell(
                    context,
                    hasMagic,
                    updateSupportSpellTick,
                    out AutoPlayHeroAttackDecision supportDecision))
            {
                return Finish(supportDecision);
            }
        }

        bool fallbackAttack = context.Level < 18 || !hasSoulFire || !hasAnyTaoistConsumable;
        if (fallbackAttack)
        {
            if (!updateSupportSpellTick && tactical.TaoistFallbackHealReady)
            {
                updateSupportSpellTick = true;
                if (TryEvaluateTaoistFallbackHeal(
                        context,
                        hasMagic,
                        updateSupportSpellTick,
                        out AutoPlayHeroAttackDecision healDecision))
                {
                    return Finish(healDecision);
                }
            }

            return adjacent
                ? Finish(AutoPlayHeroAttackDecision.BasicHit("taoist fallback AttackTarget", updateTaoistSpellTick: updateSupportSpellTick))
                : Finish(AutoPlayHeroAttackDecision.Chase("taoist fallback chase target", updateTaoistSpellTick: updateSupportSpellTick));
        }

        bool fireSeriesSkill = context.SeriesSkillReady && context.MagicLockTargetAlive;

        if (TrySelectLegacyHeroJoinAttackMagic(context, hasHeroMagic, out ushort joinMagicId))
            return Finish(AutoPlayHeroAttackDecision.HeroJoinAttack(joinMagicId, "taoist XPATTACK", fireSeriesSkill, updateSupportSpellTick));

        if (ranged)
        {
            if (!inMagicRange)
                return Finish(AutoPlayHeroAttackDecision.Chase("taoist target outside magic range", updateTaoistSpellTick: updateSupportSpellTick, fireSeriesSkill: fireSeriesSkill));

            if (!context.CanNextSpell)
                return Finish(AutoPlayHeroAttackDecision.Hold("taoist waiting CanNextSpell", updateTaoistSpellTick: updateSupportSpellTick, fireSeriesSkill: fireSeriesSkill));

            if (TryEvaluateTaoistRangedAttackSpell(
                    context,
                    hasMagic,
                    tactical,
                    updateSupportSpellTick,
                    fireSeriesSkill,
                    out AutoPlayHeroAttackDecision rangedDecision,
                    out bool updatePoisonTick))
            {
                return Finish(rangedDecision);
            }

            return Finish(AutoPlayHeroAttackDecision.Chase(
                "taoist has no staged ranged magic",
                updatePoisonTick,
                updateSupportSpellTick,
                fireSeriesSkill));
        }

        if (adjacent && context.CanNextSpell)
        {
            if (tactical.SelfAdjacentCount >= 5)
            {
                bool updateClosePoisonTick;
                if (TryEvaluateTaoistRangedAttackSpell(
                        context,
                        hasMagic,
                        tactical,
                        updateSupportSpellTick,
                        fireSeriesSkill,
                        out AutoPlayHeroAttackDecision closeDecision,
                        out updateClosePoisonTick))
                {
                    return Finish(closeDecision);
                }

                return Finish(AutoPlayHeroAttackDecision.BasicHit(
                    "taoist close relief fallback AttackTarget",
                    updateTaoistSpellTick: updateSupportSpellTick,
                    updateTaoistPoisonTick: updateClosePoisonTick,
                    fireSeriesSkill: fireSeriesSkill));
            }

            if (tactical.SelfAdjacentCount >= 3 && hasMagic(TaoistRepulsionMagicId))
            {
                return Finish(CastTaoistTargetSpell(
                    TaoistRepulsionMagicId,
                    context.SelfId,
                    context.SelfX,
                    context.SelfY,
                    "taoist close self repulsion",
                    updateSupportSpellTick,
                    fireSeriesSkill,
                    GetLegacyMagicPassThroughBoostIncrease(tactical)));
            }
        }

        if (adjacent && tactical.LegacyCloseDodgeEvaluated)
        {
            if (tactical.HasLegacyCloseDodgeRunTarget)
            {
                return Finish(AutoPlayHeroAttackDecision.DodgeRun(
                    tactical.LegacyCloseDodgeRunX,
                    tactical.LegacyCloseDodgeRunY,
                    "taoist close legacy dodge run",
                    updateTaoistSpellTick: updateSupportSpellTick,
                    fireSeriesSkill: fireSeriesSkill));
            }

            if (context.CanNextSpell &&
                TryEvaluateTaoistRangedAttackSpell(
                    context,
                    hasMagic,
                    tactical,
                    updateSupportSpellTick,
                    fireSeriesSkill,
                    out AutoPlayHeroAttackDecision forcedCloseDecision,
                    out bool forcedClosePoisonTick))
            {
                return Finish(forcedCloseDecision);
            }

            return Finish(AutoPlayHeroAttackDecision.BasicHit(
                "taoist close blocked dodge fallback AttackTarget",
                updateTaoistSpellTick: updateSupportSpellTick,
                updateTaoistPoisonTick: context.CanNextSpell && tactical.TaoistPoisonReady,
                fireSeriesSkill: fireSeriesSkill));
        }

        return adjacent
            ? Finish(AutoPlayHeroAttackDecision.BasicHit("taoist close AttackTarget", updateTaoistSpellTick: updateSupportSpellTick, fireSeriesSkill: fireSeriesSkill))
            : Finish(AutoPlayHeroAttackDecision.Chase("taoist close chase target", updateTaoistSpellTick: updateSupportSpellTick, fireSeriesSkill: fireSeriesSkill));
    }

    private static bool TryEvaluateTaoistRangedAttackSpell(
        AutoPlayHeroAttackContext context,
        Func<ushort, bool> hasMagic,
        AutoPlayHeroAttackTacticalState tactical,
        bool updateSupportSpellTick,
        bool fireSeriesSkill,
        out AutoPlayHeroAttackDecision decision,
        out bool updatePoisonTick)
    {
        updatePoisonTick = false;

        if (tactical.TaoistDoubleScReady && hasMagic(TaoistDoubleScMagicId))
        {
            decision = AutoPlayHeroAttackDecision.CastSpell(
                TaoistDoubleScMagicId,
                "taoist old DoubleSC",
                updateTaoistDoubleScTick: true,
                updateTaoistSpellTick: updateSupportSpellTick,
                fireSeriesSkill: fireSeriesSkill);
            return true;
        }

        if (tactical.TaoistPoisonReady)
        {
            updatePoisonTick = true;

            if (hasMagic(TaoistPoisonMagicId) && IsLegacyTargetMissingPoison(context.TargetState))
            {
                decision = AutoPlayHeroAttackDecision.CastSpell(
                    TaoistPoisonMagicId,
                    "taoist poison target",
                    updateTaoistPoisonTick: true,
                    updateTaoistSpellTick: updateSupportSpellTick,
                    fireSeriesSkill: fireSeriesSkill);
                return true;
            }

            if (hasMagic(TaoistHideMagicId) &&
                (context.SelfState & LegacySelfHideState) == 0 &&
                tactical.Random4 == 0 &&
                tactical.TargetCount2 >= 7)
            {
                decision = AutoPlayHeroAttackDecision.CastSpell(
                    TaoistHideMagicId,
                    "taoist hide when crowded",
                    updateTaoistPoisonTick: true,
                    updateTaoistSpellTick: updateSupportSpellTick,
                    fireSeriesSkill: fireSeriesSkill);
                return true;
            }
        }

        if (hasMagic(TaoistSoulFireBallMagicId) || hasMagic(TaoistMoonSoulFireBallMagicId))
        {
            if (hasMagic(TaoistMoonSoulFireBallMagicId) &&
                ShouldUseLegacyTaoistMoonSoulFireBall(
                    context.SelfHp,
                    context.SelfMaxHp,
                    tactical.RandomTaoistLowHp,
                    tactical.Random10))
            {
                decision = AutoPlayHeroAttackDecision.CastSpell(
                    TaoistMoonSoulFireBallMagicId,
                    "taoist MoonSoulFireBall",
                    updateTaoistPoisonTick: updatePoisonTick,
                    updateTaoistSpellTick: updateSupportSpellTick,
                    fireSeriesSkill: fireSeriesSkill);
                return true;
            }

            if (hasMagic(TaoistSoulFireBallMagicId))
            {
                decision = AutoPlayHeroAttackDecision.CastSpell(
                    TaoistSoulFireBallMagicId,
                    "taoist SoulFireBall",
                    updateTaoistPoisonTick: updatePoisonTick,
                    updateTaoistSpellTick: updateSupportSpellTick,
                    fireSeriesSkill: fireSeriesSkill);
                return true;
            }
        }

        decision = default;
        return false;
    }

    private static bool IsLegacyTargetMissingPoison(int state)
    {
        return (state & LegacyTargetPoisonGreenState) == 0 ||
               (state & LegacyTargetPoisonRedState) == 0;
    }

    private static bool TryEvaluateTaoistSupportSpell(
        AutoPlayHeroAttackContext context,
        Func<ushort, bool> hasMagic,
        bool updateSupportSpellTick,
        out AutoPlayHeroAttackDecision decision)
    {
        if (context.HasBujuk && hasMagic(TaoistMagicDefenceUpMagicId))
        {
            if ((context.SelfState & LegacyMagicDefenceUpState) == 0)
            {
                decision = CastTaoistTargetSpell(
                    TaoistMagicDefenceUpMagicId,
                    context.SelfId,
                    context.SelfX,
                    context.SelfY,
                    "taoist self MagicDefenceUp",
                    updateSupportSpellTick);
                return true;
            }

            if (CanCastLegacyTaoistSupportOnHero(context) &&
                (context.HeroState & LegacyMagicDefenceUpState) == 0)
            {
                decision = CastTaoistTargetSpell(
                    TaoistMagicDefenceUpMagicId,
                    context.HeroId,
                    context.HeroX,
                    context.HeroY,
                    "taoist hero MagicDefenceUp",
                    updateSupportSpellTick);
                return true;
            }
        }

        if (context.HasBujuk && hasMagic(TaoistDoubleDefenceUpMagicId))
        {
            if ((context.SelfState & LegacyDoubleDefenceUpState) == 0)
            {
                decision = CastTaoistTargetSpell(
                    TaoistDoubleDefenceUpMagicId,
                    context.SelfId,
                    context.SelfX,
                    context.SelfY,
                    "taoist self DoubleDefenceUp",
                    updateSupportSpellTick);
                return true;
            }

            if (CanCastLegacyTaoistSupportOnHero(context) &&
                (context.HeroState & LegacyDoubleDefenceUpState) == 0)
            {
                decision = CastTaoistTargetSpell(
                    TaoistDoubleDefenceUpMagicId,
                    context.HeroId,
                    context.HeroX,
                    context.HeroY,
                    "taoist hero DoubleDefenceUp",
                    updateSupportSpellTick);
                return true;
            }
        }

        return TryEvaluateTaoistHeal(
            context,
            hasMagic,
            selfHpThresholdPercent: 85,
            heroHpThresholdPercent: 80,
            heroHpThresholdInclusive: true,
            updateSupportSpellTick,
            out decision);
    }

    private static bool TryEvaluateTaoistFallbackHeal(
        AutoPlayHeroAttackContext context,
        Func<ushort, bool> hasMagic,
        bool updateSupportSpellTick,
        out AutoPlayHeroAttackDecision decision)
    {
        return TryEvaluateTaoistHeal(
            context,
            hasMagic,
            selfHpThresholdPercent: 85,
            heroHpThresholdPercent: 85,
            heroHpThresholdInclusive: false,
            updateSupportSpellTick,
            out decision);
    }

    private static bool TryEvaluateTaoistHeal(
        AutoPlayHeroAttackContext context,
        Func<ushort, bool> hasMagic,
        int selfHpThresholdPercent,
        int heroHpThresholdPercent,
        bool heroHpThresholdInclusive,
        bool updateSupportSpellTick,
        out AutoPlayHeroAttackDecision decision)
    {
        if (hasMagic(TaoistHealMagicId))
        {
            if (GetLegacyHpPercent(context.SelfHp, context.SelfMaxHp) < selfHpThresholdPercent)
            {
                decision = CastTaoistTargetSpell(
                    TaoistHealMagicId,
                    context.SelfId,
                    context.SelfX,
                    context.SelfY,
                    "taoist heal self",
                    updateSupportSpellTick);
                return true;
            }

            if (context.HasHero &&
                context.HeroHp != 0 &&
                IsLegacyTaoistHeroHealInRange(context) &&
                IsLegacyHpBelowThreshold(
                    GetLegacyHpPercent(context.HeroHp, context.HeroMaxHp),
                    heroHpThresholdPercent,
                    heroHpThresholdInclusive))
            {
                decision = CastTaoistTargetSpell(
                    TaoistHealMagicId,
                    context.HeroId,
                    context.HeroX,
                    context.HeroY,
                    "taoist heal hero",
                    updateSupportSpellTick);
                return true;
            }

            if (TrySelectLegacyTaoistSlaveHealTarget(
                    context,
                    heroHpThresholdPercent,
                    heroHpThresholdInclusive,
                    out AutoPlayTaoistSlaveTarget slaveTarget))
            {
                decision = CastTaoistTargetSpell(
                    TaoistHealMagicId,
                    slaveTarget.ActorId,
                    slaveTarget.X,
                    slaveTarget.Y,
                    "taoist heal slave",
                    updateSupportSpellTick);
                return true;
            }
        }

        decision = default;
        return false;
    }

    private static bool IsLegacyHpBelowThreshold(int hpPercent, int thresholdPercent, bool inclusive)
    {
        return inclusive ? hpPercent <= thresholdPercent : hpPercent < thresholdPercent;
    }

    private static bool TrySelectLegacyTaoistSlaveHealTarget(
        AutoPlayHeroAttackContext context,
        int hpThresholdPercent,
        bool hpThresholdInclusive,
        out AutoPlayTaoistSlaveTarget target)
    {
        if (context.TaoistSlaveTargets is not null)
        {
            foreach (AutoPlayTaoistSlaveTarget candidate in context.TaoistSlaveTargets)
            {
                if (candidate.Dead || candidate.Hp == 0)
                    continue;

                if (!IsLegacyTaoistSlaveHealInRange(context, candidate))
                    continue;

                int hpPercent = GetLegacyHpPercent(candidate.Hp, candidate.MaxHp);
                if (!IsLegacyHpBelowThreshold(hpPercent, hpThresholdPercent, hpThresholdInclusive))
                    continue;

                target = candidate;
                return true;
            }
        }

        target = default;
        return false;
    }

    private static AutoPlayHeroAttackDecision CastTaoistTargetSpell(
        ushort magicId,
        int targetActorId,
        int targetX,
        int targetY,
        string message,
        bool updateSupportSpellTick,
        bool fireSeriesSkill = false,
        int increaseWizardMagicPassThroughBoostBy = 0)
    {
        return AutoPlayHeroAttackDecision.CastSpell(
            magicId,
            message,
            hasTargetPointOverride: true,
            targetX: targetX,
            targetY: targetY,
            hasTargetActorIdOverride: true,
            targetActorId: targetActorId,
            updateTaoistSpellTick: updateSupportSpellTick,
            increaseWizardMagicPassThroughBoostBy: increaseWizardMagicPassThroughBoostBy,
            fireSeriesSkill: fireSeriesSkill);
    }

    private static bool CanCastLegacySmartShield(AutoPlayHeroAttackContext context, Func<ushort, bool> hasMagic)
    {
        return context.SmartShieldEnabled &&
               context.CanNextSpell &&
               (context.SelfState & LegacySmartShieldState) == 0 &&
               hasMagic(LegacySmartShieldMagicId);
    }

    private static AutoPlayHeroAttackDecision CastLegacySmartShield(
        AutoPlayHeroAttackContext context,
        string message,
        bool fireSeriesSkill = false)
    {
        return AutoPlayHeroAttackDecision.CastSpell(
            LegacySmartShieldMagicId,
            message,
            hasTargetPointOverride: true,
            targetX: context.SelfX,
            targetY: context.SelfY,
            hasTargetActorIdOverride: true,
            targetActorId: 0,
            fireSeriesSkill: fireSeriesSkill);
    }

    private static bool CanCastLegacyTaoistSupportOnHero(AutoPlayHeroAttackContext context)
    {
        return context.HasHero &&
               context.HeroId != 0 &&
               Math.Abs(context.SelfX - context.HeroX) <= GetEffectiveMagicRange(context);
    }

    private static bool IsLegacyTaoistHeroHealInRange(AutoPlayHeroAttackContext context)
    {
        int magicRange = GetEffectiveMagicRange(context);
        return Math.Abs(context.SelfX - context.HeroX + 2) <= magicRange &&
               Math.Abs(context.SelfY - context.HeroY + 2) <= magicRange;
    }

    private static bool IsLegacyTaoistSlaveHealInRange(AutoPlayHeroAttackContext context, AutoPlayTaoistSlaveTarget target)
    {
        int magicRange = GetEffectiveMagicRange(context);
        return Math.Abs(context.SelfX - target.X + 2) <= magicRange &&
               Math.Abs(context.SelfY - target.Y + 2) <= magicRange;
    }

    private static int GetEffectiveMagicRange(AutoPlayHeroAttackContext context)
    {
        return context.MagicRange > 0 ? context.MagicRange : DefaultMagicRange;
    }

    public static bool TrySelectLegacyTaoistSummonMagic(Func<ushort, bool> hasMagic, out ushort magicId)
    {
        ArgumentNullException.ThrowIfNull(hasMagic);

        if (hasMagic(TaoistSummonHolyDevaMagicId))
        {
            magicId = TaoistSummonHolyDevaMagicId;
            return true;
        }

        if (hasMagic(TaoistSummonShinsuMagicId))
        {
            magicId = TaoistSummonShinsuMagicId;
            return true;
        }

        if (hasMagic(TaoistSummonSkeletonMagicId))
        {
            magicId = TaoistSummonSkeletonMagicId;
            return true;
        }

        magicId = 0;
        return false;
    }

    public static bool IsLegacyTaoistSummonMagic(ushort magicId)
    {
        return magicId is TaoistSummonHolyDevaMagicId or TaoistSummonShinsuMagicId or TaoistSummonSkeletonMagicId;
    }

    private static AutoPlayHeroAttackDecision WithTaoistRecallTick(
        AutoPlayHeroAttackDecision decision,
        bool updateRecallTick)
    {
        return updateRecallTick ? decision with { UpdateTaoistRecallTick = true } : decision;
    }

    private static bool TrySelectWizardRangedMagic(Func<ushort, bool> hasMagic, out ushort magicId)
    {
        if (hasMagic(WizardLightningMagicId))
        {
            magicId = WizardLightningMagicId;
            return true;
        }

        if (hasMagic(WizardFireBoomMagicId))
        {
            magicId = WizardFireBoomMagicId;
            return true;
        }

        if (hasMagic(WizardFireBallMagicId))
        {
            magicId = WizardFireBallMagicId;
            return true;
        }

        magicId = 0;
        return false;
    }

    private static bool TrySelectLegacyWizardPassThroughMagic(
        Func<ushort, bool> hasMagic,
        int longCount,
        int shortCount,
        int threshold,
        out ushort magicId)
    {
        if (threshold > 0 &&
            hasMagic(WizardPassThroughLongMagicId) &&
            longCount >= threshold)
        {
            magicId = WizardPassThroughLongMagicId;
            return true;
        }

        if (threshold > 0 &&
            hasMagic(WizardPassThroughShortMagicId) &&
            shortCount >= threshold)
        {
            magicId = WizardPassThroughShortMagicId;
            return true;
        }

        magicId = 0;
        return false;
    }

    private static int GetLegacyMagicPassThroughBoostIncrease(AutoPlayHeroAttackTacticalState tactical)
    {
        if (tactical.WizardMagicPassThroughBoostCount > 0)
            return 0;

        return 1 + Math.Clamp(tactical.RandomMagicPassThroughBoost, 0, 1);
    }

    private static bool TrySelectWizardGroupMagic(
        ushort baseMagicId,
        Func<ushort, bool> hasMagic,
        int random7,
        int random8,
        out ushort magicId)
    {
        magicId = baseMagicId;

        if (random7 > 1)
        {
            if (hasMagic(WizardDragonMagicId) && random8 > 1)
                magicId = WizardDragonMagicId;
            else if (hasMagic(WizardGroupLightMagicId))
                magicId = WizardGroupLightMagicId;
        }
        else if (hasMagic(WizardGroupFireMagicId))
        {
            magicId = WizardGroupFireMagicId;
        }

        if (magicId <= WizardLightningMagicId && hasMagic(WizardIceStormMagicId))
            magicId = WizardIceStormMagicId;

        return hasMagic(magicId);
    }

    private static bool IsTaoistConsumable(ClientItem item, string namePart, bool checkNeedIdentify)
    {
        string name = item.NameString;
        return item.MakeIndex != 0 &&
               item.S.StdMode == 25 &&
               item.S.Shape != 6 &&
               (!checkNeedIdentify || item.S.NeedIdentify < 4) &&
               name.Length > 0 &&
               name.Contains(namePart, StringComparison.Ordinal);
    }

    private static byte GetLegacyNextDirection(int selfX, int selfY, int targetX, int targetY)
    {
        int flagX = selfX < targetX ? 1 : selfX == targetX ? 0 : -1;
        if (Math.Abs(selfY - targetY) > 2 && selfX >= targetX - 1 && selfX <= targetX + 1)
            flagX = 0;

        int flagY = selfY < targetY ? 1 : selfY == targetY ? 0 : -1;
        if (Math.Abs(selfX - targetX) > 2 && selfY > targetY - 1 && selfY <= targetY + 1)
            flagY = 0;

        return (flagX, flagY) switch
        {
            (0, -1) => Grobal2.DR_UP,
            (1, -1) => Grobal2.DR_UPRIGHT,
            (1, 0) => Grobal2.DR_RIGHT,
            (1, 1) => Grobal2.DR_DOWNRIGHT,
            (0, 1) => Grobal2.DR_DOWN,
            (-1, 1) => Grobal2.DR_DOWNLEFT,
            (-1, 0) => Grobal2.DR_LEFT,
            (-1, -1) => Grobal2.DR_UPLEFT,
            _ => Grobal2.DR_DOWN
        };
    }

    private static (int X, int Y) StepByLegacyDirection(int x, int y, byte direction)
    {
        return direction switch
        {
            Grobal2.DR_UP => (x, y - 1),
            Grobal2.DR_DOWN => (x, y + 1),
            Grobal2.DR_LEFT => (x - 1, y),
            Grobal2.DR_RIGHT => (x + 1, y),
            Grobal2.DR_UPLEFT => (x - 1, y - 1),
            Grobal2.DR_UPRIGHT => (x + 1, y - 1),
            Grobal2.DR_DOWNLEFT => (x - 1, y + 1),
            Grobal2.DR_DOWNRIGHT => (x + 1, y + 1),
            _ => (x, y)
        };
    }

    private static (int X, int Y) StepByLegacyDirection(int x, int y, byte direction, int steps)
    {
        for (int i = 0; i < steps; i++)
            (x, y) = StepByLegacyDirection(x, y, direction);

        return (x, y);
    }

    private static (int X, int Y) StepBackByLegacyDirection(int x, int y, byte direction, int steps = 1)
    {
        for (int i = 0; i < steps; i++)
        {
            (x, y) = direction switch
            {
                Grobal2.DR_UP => (x, y + 1),
                Grobal2.DR_DOWN => (x, y - 1),
                Grobal2.DR_LEFT => (x + 1, y),
                Grobal2.DR_RIGHT => (x - 1, y),
                Grobal2.DR_UPLEFT => (x + 1, y + 1),
                Grobal2.DR_UPRIGHT => (x - 1, y + 1),
                Grobal2.DR_DOWNLEFT => (x + 1, y - 1),
                Grobal2.DR_DOWNRIGHT => (x - 1, y - 1),
                _ => (x, y)
            };
        }

        return (x, y);
    }

    private static readonly (int X, int Y)[] LegacyAdjacentOffsets =
    [
        (1, 0),
        (1, 1),
        (1, -1),
        (-1, 0),
        (-1, 1),
        (-1, -1),
        (0, 1),
        (0, -1)
    ];
}

public readonly record struct AutoPlayTaoistSlaveTarget(
    int ActorId,
    int X,
    int Y,
    int Hp,
    int MaxHp,
    bool Dead = false);

public readonly record struct AutoPlayDodgeRunTarget(
    int X,
    int Y,
    byte Direction,
    bool UsedTwoStep);

public readonly record struct AutoPlayHeroAttackContext(
    byte Job,
    int Level,
    int SelfX,
    int SelfY,
    int TargetX,
    int TargetY,
    int MagicRange,
    bool CanNextSpell,
    bool HasBujuk,
    bool HasPoison,
    int SelfHp = 0,
    int SelfMaxHp = 0,
    int SelfState = 0,
    int TargetState = 0,
    int SelfId = 0,
    bool HasHero = false,
    int HeroId = 0,
    int HeroX = 0,
    int HeroY = 0,
    int HeroHp = 0,
    int HeroMaxHp = 0,
    int HeroState = 0,
    byte HeroJob = 0,
    int HeroEnergyType = 0,
    int HeroEnergy = 0,
    int HeroMaxEnergy = 0,
    bool HeroJoinAttackCooldownReady = false,
    bool CanNextAction = true,
    bool ServerAcceptNextAction = true,
    bool CanNextHit = true,
    bool SmartShieldEnabled = true,
    bool SeriesSkillReady = false,
    bool MagicLockTargetAlive = false,
    int TaoistKnownSlaveCount = 0,
    IReadOnlyList<AutoPlayTaoistSlaveTarget>? TaoistSlaveTargets = null);

public readonly record struct AutoPlayHeroAttackTacticalState(
    int TargetAdjacentCount = 1,
    int SelfAdjacentCount = 1,
    int TargetCount2 = 0,
    int TargetCount3 = 0,
    int WizardPassThroughLongCount = 0,
    int WizardPassThroughShortCount = 0,
    int WizardMagicPassThroughBoostCount = 0,
    int Random7 = 6,
    int Random8 = 7,
    int RandomMagicPassThroughBoost = 0,
    bool WizardFireWallPointHasFireEvent = false,
    bool TaoistDoubleScReady = false,
    bool TaoistPoisonReady = false,
    int Random4 = 3,
    int Random10 = 0,
    int RandomTaoistLowHp = 0,
    bool TaoistSupportSpellReady = false,
    bool TaoistFallbackHealReady = false,
    bool TaoistRecallReady = false,
    bool LegacyCloseDodgeEvaluated = false,
    bool HasLegacyCloseDodgeRunTarget = false,
    int LegacyCloseDodgeRunX = 0,
    int LegacyCloseDodgeRunY = 0);

public enum AutoPlayHeroAttackAction
{
    None = 0,
    BasicHit = 1,
    CastSpell = 2,
    Chase = 3,
    Hold = 4,
    HeroJoinAttack = 5,
    DodgeRun = 6
}

public readonly record struct AutoPlayHeroAttackDecision(
    AutoPlayHeroAttackAction Action,
    ushort MagicId,
    string Message,
    bool ConsumesFrame,
    bool HasTargetPointOverride = false,
    int TargetX = 0,
    int TargetY = 0,
    bool HasTargetActorIdOverride = false,
    int TargetActorId = 0,
    bool UpdateTaoistSpellTick = false,
    bool UpdateTaoistDoubleScTick = false,
    bool UpdateTaoistPoisonTick = false,
    bool UpdateTaoistRecallTick = false,
    bool UpdateHeroJoinAttackTick = false,
    bool UpdateLatestSpellTick = false,
    bool ConsumeWizardMagicPassThroughBoost = false,
    int IncreaseWizardMagicPassThroughBoostBy = 0,
    bool FireSeriesSkill = false)
{
    public static AutoPlayHeroAttackDecision None(string message) =>
        new(AutoPlayHeroAttackAction.None, 0, message, ConsumesFrame: false);

    public static AutoPlayHeroAttackDecision BasicHit(
        string message,
        bool updateTaoistSpellTick = false,
        bool updateTaoistPoisonTick = false,
        bool fireSeriesSkill = false) =>
        new(
            AutoPlayHeroAttackAction.BasicHit,
            0,
            message,
            ConsumesFrame: true,
            UpdateTaoistSpellTick: updateTaoistSpellTick,
            UpdateTaoistPoisonTick: updateTaoistPoisonTick,
            FireSeriesSkill: fireSeriesSkill);

    public static AutoPlayHeroAttackDecision CastSpell(
        ushort magicId,
        string message,
        bool hasTargetPointOverride = false,
        int targetX = 0,
        int targetY = 0,
        bool hasTargetActorIdOverride = false,
        int targetActorId = 0,
        bool updateTaoistSpellTick = false,
        bool updateTaoistDoubleScTick = false,
        bool updateTaoistPoisonTick = false,
        bool updateTaoistRecallTick = false,
        bool consumeWizardMagicPassThroughBoost = false,
        int increaseWizardMagicPassThroughBoostBy = 0,
        bool fireSeriesSkill = false) =>
        new(
            AutoPlayHeroAttackAction.CastSpell,
            magicId,
            message,
            ConsumesFrame: true,
            hasTargetPointOverride,
            targetX,
            targetY,
            hasTargetActorIdOverride,
            targetActorId,
            updateTaoistSpellTick,
            updateTaoistDoubleScTick,
            updateTaoistPoisonTick,
            updateTaoistRecallTick,
            ConsumeWizardMagicPassThroughBoost: consumeWizardMagicPassThroughBoost,
            IncreaseWizardMagicPassThroughBoostBy: increaseWizardMagicPassThroughBoostBy,
            FireSeriesSkill: fireSeriesSkill);

    public static AutoPlayHeroAttackDecision HeroJoinAttack(
        ushort magicId,
        string message,
        bool fireSeriesSkill = false,
        bool updateTaoistSpellTick = false) =>
        new(
            AutoPlayHeroAttackAction.HeroJoinAttack,
            magicId,
            message,
            ConsumesFrame: true,
            UpdateTaoistSpellTick: updateTaoistSpellTick,
            UpdateHeroJoinAttackTick: true,
            UpdateLatestSpellTick: true,
            FireSeriesSkill: fireSeriesSkill);

    public static AutoPlayHeroAttackDecision Chase(
        string message,
        bool updateTaoistPoisonTick = false,
        bool updateTaoistSpellTick = false,
        bool fireSeriesSkill = false) =>
        new(
            AutoPlayHeroAttackAction.Chase,
            0,
            message,
            ConsumesFrame: false,
            UpdateTaoistSpellTick: updateTaoistSpellTick,
            UpdateTaoistPoisonTick: updateTaoistPoisonTick,
            FireSeriesSkill: fireSeriesSkill);

    public static AutoPlayHeroAttackDecision Hold(
        string message,
        bool updateTaoistSpellTick = false,
        bool fireSeriesSkill = false) =>
        new(
            AutoPlayHeroAttackAction.Hold,
            0,
            message,
            ConsumesFrame: true,
            UpdateTaoistSpellTick: updateTaoistSpellTick,
            FireSeriesSkill: fireSeriesSkill);

    public static AutoPlayHeroAttackDecision DodgeRun(
        int targetX,
        int targetY,
        string message,
        bool updateTaoistSpellTick = false,
        bool fireSeriesSkill = false) =>
        new(
            AutoPlayHeroAttackAction.DodgeRun,
            0,
            message,
            ConsumesFrame: true,
            HasTargetPointOverride: true,
            TargetX: targetX,
            TargetY: targetY,
            UpdateTaoistSpellTick: updateTaoistSpellTick,
            FireSeriesSkill: fireSeriesSkill);
}
