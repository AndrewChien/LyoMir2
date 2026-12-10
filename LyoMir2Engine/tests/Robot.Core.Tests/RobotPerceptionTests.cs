using Robot.Core;

namespace Robot.Core.Tests;

public sealed class RobotPerceptionTests
{
    [Fact]
    public void PerceptionContractProvidesEveryRequiredSummary()
    {
        var perception = new TestPerception();

        Assert.Equal(42, perception.Self.Health);
        Assert.Equal(1001, perception.Map.MapId);
        Assert.Equal(1, perception.VisibleActors.Length);
        Assert.Equal(1, perception.VisibleGroundItems.Length);
        Assert.Equal(1, perception.Skills.Length);
        Assert.Equal(1, perception.InventoryItems.Length);
        Assert.Equal(1, perception.Tasks.Length);
    }

    [Fact]
    public void BehaviorObservationUsesTheSameSynchronousPerceptionView()
    {
        var perception = new TestPerception();

        RobotObservation observation = perception.ToBehaviorObservation();

        Assert.Equal(perception.Tick, observation.Tick);
        Assert.Equal(perception.Self, observation.Self);
        Assert.True(perception.VisibleActors.Equals(observation.Actors));
        Assert.True(perception.VisibleGroundItems.Equals(observation.Items));
    }

    [Fact]
    public void CapturedSnapshotOwnsIndependentSummaryArrays()
    {
        var perception = new TestPerception();
        RobotPerceptionSnapshot snapshot = RobotPerceptionSnapshot.Capture(perception);

        perception.Actors[0] = perception.Actors[0] with { Id = 999 };
        perception.GroundItems[0] = perception.GroundItems[0] with { Id = 998 };
        perception.SkillEntries[0] = perception.SkillEntries[0] with { SkillId = 997 };
        perception.Inventory[0] = perception.Inventory[0] with { RuntimeId = 996 };
        perception.TaskEntries[0] = perception.TaskEntries[0] with { TaskId = 995 };

        Assert.Equal(7, snapshot.VisibleActors.Span[0].Id);
        Assert.Equal(8, snapshot.VisibleGroundItems.Span[0].Id);
        Assert.Equal(9, snapshot.Skills.Span[0].SkillId);
        Assert.Equal(10, snapshot.InventoryItems.Span[0].RuntimeId);
        Assert.Equal(11, snapshot.Tasks.Span[0].TaskId);
    }

    [Fact]
    public void SnapshotCanDriveExistingBehaviorWithoutHostTypes()
    {
        var perception = new TestPerception();
        RobotPerceptionSnapshot snapshot = RobotPerceptionSnapshot.Capture(perception);
        var behavior = new StandardRobotBehavior(new RobotBehaviorConfig { EnableWander = false });
        var blackboard = new RobotBlackboard(1);

        RobotDecision decision = behavior.Decide(snapshot.ToBehaviorObservation(), ref blackboard);

        Assert.Equal(RobotDecisionKind.Attack, decision.Kind);
        Assert.Equal(7, decision.TargetId);
    }

    private sealed class TestPerception : IRobotPerception
    {
        public RobotVisibleActor[] Actors { get; } =
        {
            new RobotVisibleActor(7, 10, 10, true, true)
        };

        public RobotVisibleItem[] GroundItems { get; } =
        {
            new RobotVisibleItem(8, 10, 11, true)
        };

        public RobotSkillSummary[] SkillEntries { get; } =
        {
            new RobotSkillSummary(9, 3, 5, 10, 100, RobotSkillCapabilities.Attack)
        };

        public RobotInventoryItemSummary[] Inventory { get; } =
        {
            new RobotInventoryItemSummary(10, 100, 2, 5, RobotItemCapabilities.Consumable)
        };

        public RobotTaskSummary[] TaskEntries { get; } =
        {
            new RobotTaskSummary(11, RobotTaskState.Active, 2, 10, 7)
        };

        public long Tick => 100;

        public RobotSelfState Self => new(10, 10, 42, 100, 0, -1, true, true);

        public RobotMapSummary Map => new(
            1001,
            2,
            512,
            512,
            RobotMapCapabilities.AllowsCombat | RobotMapCapabilities.AllowsItemUse);

        public ReadOnlyMemory<RobotVisibleActor> VisibleActors => Actors;

        public ReadOnlyMemory<RobotVisibleItem> VisibleGroundItems => GroundItems;

        public ReadOnlyMemory<RobotSkillSummary> Skills => SkillEntries;

        public ReadOnlyMemory<RobotInventoryItemSummary> InventoryItems => Inventory;

        public ReadOnlyMemory<RobotTaskSummary> Tasks => TaskEntries;
    }
}
