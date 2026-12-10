namespace Robot.Core;

public sealed class StandardRobotBehavior : IRobotBehavior
{
    private readonly RobotBehaviorConfig _config;
    private readonly IRobotRandom _random;
    private readonly RobotPrioritySelector _behaviorTree;

    public StandardRobotBehavior(RobotBehaviorConfig? config = null)
        : this(config, XorShiftRobotRandom.Shared)
    {
    }

    public StandardRobotBehavior(RobotBehaviorConfig? config, IRobotRandom random)
    {
        _config = config ?? new RobotBehaviorConfig();
        _config.Validate();
        _random = random ?? throw new ArgumentNullException(nameof(random));
        _behaviorTree = new RobotPrioritySelector(
            new RobotBehaviorNode(RobotBehaviorState.Recover, TryEmergencyDirective),
            new RobotBehaviorNode(RobotBehaviorState.Recover, TryUseHealthItem),
            new RobotBehaviorNode(RobotBehaviorState.Combat, TryCombat),
            new RobotBehaviorNode(RobotBehaviorState.Loot, TryLoot),
            new RobotBehaviorNode(RobotBehaviorState.Directive, TryDirective),
            new RobotBehaviorNode(RobotBehaviorState.Wander, TryWander));
    }

    public RobotDecision Decide(in RobotObservation observation, ref RobotBlackboard blackboard)
    {
        return _behaviorTree.Decide(observation, ref blackboard);
    }

    private static bool TryEmergencyDirective(
        in RobotObservation observation,
        ref RobotBlackboard blackboard,
        out RobotDecision decision)
    {
        _ = blackboard;
        if (observation.Directive.Kind != RobotDirectiveKind.ReturnToTown)
        {
            decision = RobotDecision.None;
            return false;
        }

        decision = new RobotDecision(RobotDecisionKind.ReturnToTown);
        return true;
    }

    private bool TryUseHealthItem(
        in RobotObservation observation,
        ref RobotBlackboard blackboard,
        out RobotDecision decision)
    {
        if (!ShouldUseHealthItem(observation, blackboard))
        {
            decision = RobotDecision.None;
            return false;
        }

        blackboard.HasUsedHealthItem = true;
        blackboard.LastHealthItemTick = observation.Tick;
        decision = new RobotDecision(
            RobotDecisionKind.UseHealthItem,
            ItemSlot: observation.Self.FirstHealthItemSlot);
        return true;
    }

    private bool TryCombat(
        in RobotObservation observation,
        ref RobotBlackboard blackboard,
        out RobotDecision decision)
    {
        RobotVisibleActor? target = FindTarget(observation.Actors.Span, observation.Self, blackboard.TargetActorId);
        if (!target.HasValue)
        {
            blackboard.TargetActorId = 0;
            decision = RobotDecision.None;
            return false;
        }

        blackboard.TargetActorId = target.Value.Id;
        var distance = ChebyshevDistance(observation.Self.X, observation.Self.Y, target.Value.X, target.Value.Y);
        if (observation.Self.CanAttack && distance <= _config.AttackRange)
        {
            decision = new RobotDecision(RobotDecisionKind.Attack, target.Value.Id, target.Value.X, target.Value.Y);
            return true;
        }

        if (observation.Self.CanMove)
        {
            decision = new RobotDecision(RobotDecisionKind.MoveToActor, target.Value.Id, target.Value.X, target.Value.Y);
            return true;
        }

        decision = RobotDecision.None;
        return false;
    }

    private bool TryLoot(
        in RobotObservation observation,
        ref RobotBlackboard blackboard,
        out RobotDecision decision)
    {
        _ = blackboard;
        if (!_config.EnableItemPickup)
        {
            decision = RobotDecision.None;
            return false;
        }

        RobotVisibleItem? item = FindItem(observation.Items.Span, observation.Self);
        if (!item.HasValue)
        {
            decision = RobotDecision.None;
            return false;
        }

        var distance = ChebyshevDistance(observation.Self.X, observation.Self.Y, item.Value.X, item.Value.Y);
        if (distance <= _config.PickUpRange)
        {
            decision = new RobotDecision(RobotDecisionKind.PickUp, item.Value.Id, item.Value.X, item.Value.Y);
            return true;
        }

        if (observation.Self.CanMove)
        {
            decision = new RobotDecision(RobotDecisionKind.MoveToItem, item.Value.Id, item.Value.X, item.Value.Y);
            return true;
        }

        decision = RobotDecision.None;
        return false;
    }

    private bool TryWander(
        in RobotObservation observation,
        ref RobotBlackboard blackboard,
        out RobotDecision decision)
    {
        if (!_config.EnableWander || !observation.Self.CanMove || _config.WanderRadius == 0)
        {
            decision = RobotDecision.None;
            return false;
        }

        if (blackboard.LastWanderTick == 0 ||
            observation.Tick - blackboard.LastWanderTick >= _config.WanderIntervalTicks)
        {
            blackboard.LastWanderTick = observation.Tick;
            blackboard.WanderX = observation.Self.X + NextOffset(ref blackboard, _config.WanderRadius);
            blackboard.WanderY = observation.Self.Y + NextOffset(ref blackboard, _config.WanderRadius);
        }

        decision = new RobotDecision(RobotDecisionKind.Wander, X: blackboard.WanderX, Y: blackboard.WanderY);
        return true;
    }

    private static bool TryDirective(
        in RobotObservation observation,
        ref RobotBlackboard blackboard,
        out RobotDecision decision)
    {
        _ = blackboard;
        RobotDirective directive = observation.Directive;
        if (directive.Kind is not (RobotDirectiveKind.MoveToPosition or RobotDirectiveKind.FollowActor))
        {
            decision = RobotDecision.None;
            return false;
        }

        if (!observation.Self.CanMove ||
            ChebyshevDistance(observation.Self.X, observation.Self.Y, directive.X, directive.Y) <= directive.StopRange)
        {
            decision = RobotDecision.None;
            return true;
        }

        decision = new RobotDecision(
            RobotDecisionKind.MoveToPosition,
            directive.TargetId,
            directive.X,
            directive.Y);
        return true;
    }

    private bool ShouldUseHealthItem(in RobotObservation observation, in RobotBlackboard blackboard)
    {
        if (observation.Self.MaxHealth <= 0 || observation.Self.HealthItemCount <= 0 || observation.Self.FirstHealthItemSlot < 0)
        {
            return false;
        }

        if (blackboard.HasUsedHealthItem &&
            observation.Tick - blackboard.LastHealthItemTick < _config.HealthItemCooldownTicks)
        {
            return false;
        }

        return (long)observation.Self.Health * 100 <=
               (long)observation.Self.MaxHealth * _config.HealthItemThresholdPercent;
    }

    private RobotVisibleActor? FindTarget(
        ReadOnlySpan<RobotVisibleActor> actors,
        in RobotSelfState self,
        int preferredTargetId)
    {
        RobotVisibleActor? best = null;
        var bestDistance = int.MaxValue;

        foreach (RobotVisibleActor actor in actors)
        {
            if (!actor.IsAlive || !actor.IsAttackable)
            {
                continue;
            }

            var distance = ChebyshevDistance(self.X, self.Y, actor.X, actor.Y);
            if (distance > _config.SearchRange)
            {
                continue;
            }

            if (actor.Id == preferredTargetId)
            {
                return actor;
            }

            if (distance < bestDistance || distance == bestDistance && (!best.HasValue || actor.Id < best.Value.Id))
            {
                best = actor;
                bestDistance = distance;
            }
        }

        return best;
    }

    private RobotVisibleItem? FindItem(ReadOnlySpan<RobotVisibleItem> items, in RobotSelfState self)
    {
        RobotVisibleItem? best = null;
        var bestDistance = int.MaxValue;

        foreach (RobotVisibleItem item in items)
        {
            if (!item.CanPickUp)
            {
                continue;
            }

            var distance = ChebyshevDistance(self.X, self.Y, item.X, item.Y);
            if (distance > _config.SearchRange)
            {
                continue;
            }

            if (distance < bestDistance || distance == bestDistance && (!best.HasValue || item.Id < best.Value.Id))
            {
                best = item;
                bestDistance = distance;
            }
        }

        return best;
    }

    private int NextOffset(ref RobotBlackboard blackboard, int radius)
    {
        var width = checked(radius * 2 + 1);
        return (int)(blackboard.NextRandom(_random) % (uint)width) - radius;
    }

    private static int ChebyshevDistance(int x1, int y1, int x2, int y2)
    {
        return Math.Max(Math.Abs(x1 - x2), Math.Abs(y1 - y2));
    }
}
