using System.Collections;
using System.Reflection;
using System.Text.RegularExpressions;
using Robot.Core;
using Robot.ProtocolAdapter;
using RobotSvr.Host;
using SystemModule;

namespace Robot.Core.Tests;

public sealed class RobotResourceAuthorityAcceptanceTests
{
    [Fact]
    public void ActiveRobotQueuesAreBoundedAndApplyBackpressure()
    {
        string repositoryRoot = FindRepositoryRoot();
        string hostRoot = Path.Combine(repositoryRoot, "src", "RobotSvr", "Host");
        string[] sources = Directory.GetFiles(hostRoot, "*.cs", SearchOption.AllDirectories);
        Match[] channelFactories = sources
            .SelectMany(static path => Regex.Matches(
                File.ReadAllText(path),
                @"Channel\s*\.\s*Create\w*",
                RegexOptions.CultureInvariant).Cast<Match>())
            .ToArray();

        Assert.Equal(2, channelFactories.Length);
        Assert.All(
            channelFactories,
            static factory => Assert.Equal("Channel.CreateBounded", factory.Value.Replace(" ", string.Empty)));

        foreach (string queueSourceName in new[]
                 {
                     "ProtocolRobotFleetScheduler.cs",
                     "ProtocolRobotLoginAdmission.cs"
                 })
        {
            string source = File.ReadAllText(Path.Combine(hostRoot, queueSourceName));
            Assert.Contains("BoundedChannelFullMode.Wait", source, StringComparison.Ordinal);
            Assert.Contains(
                "ProtocolRobotFleetOptions.MaximumQueueCapacity",
                source,
                StringComparison.Ordinal);
        }
    }

    [Fact]
    public void SessionScopeCreatesNoPrivateThreadOrTimer()
    {
        string repositoryRoot = FindRepositoryRoot();
        string hostRoot = Path.Combine(repositoryRoot, "src", "RobotSvr", "Host");
        string[] sessionScopedFiles =
        [
            "ProtocolRobotSession.cs",
            "ResilientProtocolRobotSession.cs",
            "ProtocolGatewayConnection.cs",
            "ProtocolRobotPerceptionState.cs"
        ];

        foreach (string fileName in sessionScopedFiles)
        {
            string source = File.ReadAllText(Path.Combine(hostRoot, fileName));
            Assert.DoesNotMatch(@"new\s+(?:System\.Threading\.)?Thread\s*\(", source);
            Assert.DoesNotMatch(@"new\s+(?:System\.Threading\.)?Timer\s*\(", source);
            Assert.DoesNotContain("new PeriodicTimer", source, StringComparison.Ordinal);
        }

        string[] allHostSources = Directory.GetFiles(hostRoot, "*.cs", SearchOption.AllDirectories);
        Assert.All(
            allHostSources,
            static path => Assert.DoesNotMatch(
                @"new\s+(?:System\.Threading\.)?Thread\s*\(",
                File.ReadAllText(path)));

        string[] periodicTimerOwners = allHostSources
            .Where(static path => File.ReadAllText(path).Contains(
                "new PeriodicTimer",
                StringComparison.Ordinal))
            .Select(Path.GetFileName)
            .OrderBy(static name => name, StringComparer.Ordinal)
            .ToArray()!;
        Assert.Equal(
            ["ProtocolRobotFleetScheduler.cs", "ProtocolRobotTelemetryPublisher.cs"],
            periodicTimerOwners);
    }

    [Fact]
    public void PerceptionStateKeepsOnlyBoundedLocalActorsAndNoMapCopy()
    {
        const int actorLimit = 256;
        Type stateType = typeof(ProtocolRobotPerceptionState);
        FieldInfo? maximumVisibleActors = stateType.GetField(
            "MaximumVisibleActors",
            BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(maximumVisibleActors);
        Assert.True(maximumVisibleActors.IsLiteral);
        Assert.Equal(actorLimit, maximumVisibleActors.GetRawConstantValue());

        FieldInfo[] instanceFields = stateType.GetFields(
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        Assert.DoesNotContain(instanceFields, static field => field.FieldType.IsArray);
        Assert.DoesNotContain(instanceFields, static field => field.FieldType == typeof(RobotMapSummary));
        FieldInfo[] collectionFields = instanceFields
            .Where(static field => typeof(IEnumerable).IsAssignableFrom(field.FieldType))
            .ToArray();
        FieldInfo actorField = Assert.Single(collectionFields);
        Assert.Equal(
            typeof(Dictionary<int, RobotVisibleActor>),
            actorField.FieldType);

        var state = new ProtocolRobotPerceptionState(selfObjectId: 42, x: 10, y: 20);
        for (var index = 0; index < actorLimit + 64; index++)
        {
            state.ApplyServerMessage(HostileActorMessage(
                objectId: 1_000 + index,
                x: index % 100,
                y: index / 100));
        }

        RobotPerceptionSnapshot snapshot = state.CaptureNext();
        Assert.Equal(actorLimit, snapshot.VisibleActors.Length);
        Assert.Equal(Enumerable.Range(1_000, actorLimit), snapshot.VisibleActors.Span.ToArray().Select(static actor => actor.Id));
        AssertUnknownMap(snapshot.Map);
        Assert.True(snapshot.VisibleGroundItems.IsEmpty);
        Assert.True(snapshot.Skills.IsEmpty);
        Assert.True(snapshot.InventoryItems.IsEmpty);
        Assert.True(snapshot.Tasks.IsEmpty);
    }

    [Fact]
    public void SubmittedCombatCommandCannotMutateServerAuthoritativeWorldState()
    {
        var state = new ProtocolRobotPerceptionState(selfObjectId: 42, x: 10, y: 20);
        state.ApplyServerMessage(HostileActorMessage(objectId: 900, x: 11, y: 20));
        RobotPerceptionSnapshot before = state.CaptureNext();
        RobotVisibleActor actorBefore = Assert.Single(before.VisibleActors.Span.ToArray());

        RobotCommand attack = RobotCommand.Attack(tick: 2, sequence: 1, targetId: 900);
        var hit = new ProtocolWireMessage(Grobal2.CM_HIT, 900, 0, 0, 0, string.Empty);
        state.ApplySubmittedPrediction(attack, hit);

        RobotPerceptionSnapshot after = state.CaptureNext();
        RobotVisibleActor actorAfter = Assert.Single(after.VisibleActors.Span.ToArray());
        Assert.Equal(before.Self, after.Self);
        Assert.Equal(actorBefore, actorAfter);
        Assert.True(actorAfter.IsAlive);
        Assert.True(actorAfter.IsAttackable);
        AssertUnknownMap(after.Map);
        Assert.True(after.VisibleGroundItems.IsEmpty);
    }

    private static ProtocolGatewayMessage HostileActorMessage(int objectId, int x, int y)
    {
        byte[] descriptor = new byte[8];
        BitConverter.GetBytes(Grobal2.MakeMonsterFeature(20, 0, 1)).CopyTo(descriptor, 0);
        return new ProtocolGatewayMessage(
            new ClientPacket
            {
                Recog = objectId,
                Ident = Grobal2.SM_TURN,
                Param = checked((ushort)x),
                Tag = checked((ushort)y)
            },
            EDcode.EncodeBuffer(descriptor, descriptor.Length));
    }

    private static void AssertUnknownMap(RobotMapSummary map)
    {
        Assert.Equal(-1, map.MapId);
        Assert.Equal(-1, map.InstanceId);
        Assert.Equal(0, map.Width);
        Assert.Equal(0, map.Height);
        Assert.Equal(RobotMapCapabilities.None, map.Capabilities);
    }

    private static string FindRepositoryRoot()
    {
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("无法定位包含 LyoMir2.sln 的仓库根目录。");
    }
}
