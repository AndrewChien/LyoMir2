using GameSvr.Simulation.Replay;

namespace GameSvr.Simulation.Tests;

public sealed class DeterministicReplayEngineTests
{
    [Fact]
    public void SameSnapshotAndInputsProduceSameTickAndFinalHashes()
    {
        DeterministicReplayDocument document = CreateDocument();

        DeterministicReplayResult first = DeterministicReplayEngine.Run(document);
        DeterministicReplayResult second = DeterministicReplayEngine.Run(document);

        Assert.Equal(first.StateHash, second.StateHash);
        Assert.Equal(first.TickHashes, second.TickHashes);
        Assert.Equal(3, first.AppliedInputs);
        Assert.Equal(12, first.FinalTick);
    }

    [Fact]
    public void InputOrderIsCanonicalizedByTickAndSequence()
    {
        DeterministicReplayDocument ordered = CreateDocument();
        DeterministicReplayDocument reversed = ordered with
        {
            Inputs = ordered.Inputs.Reverse().ToArray()
        };

        Assert.Equal(
            DeterministicReplayEngine.Run(ordered).StateHash,
            DeterministicReplayEngine.Run(reversed).StateHash);
    }

    [Fact]
    public void ExpectedHashMismatchFailsClosed()
    {
        DeterministicReplayDocument document = CreateDocument() with { ExpectedStateHash = "0000000000000000" };

        InvalidDataException error = Assert.Throws<InvalidDataException>(() => DeterministicReplayEngine.Run(document));

        Assert.Contains("关键状态哈希不匹配", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void DuplicateSnapshotIdentityAndUnknownInputIdentityAreRejected()
    {
        DeterministicReplayDocument duplicate = CreateDocument() with
        {
            Snapshot = new ReplaySnapshot(10, new[]
            {
                new ReplayEntityState(1, 1, 0, 0, 100, 20, 0),
                new ReplayEntityState(1, 1, 1, 1, 100, 20, 0)
            })
        };
        Assert.Throws<InvalidDataException>(() => DeterministicReplayEngine.Run(duplicate));

        DeterministicReplayDocument unknown = CreateDocument() with
        {
            Inputs = new[] { new ReplayInput(11, 0, ReplayCommandType.Move, 99, 1, 1) }
        };
        Assert.Throws<InvalidDataException>(() => DeterministicReplayEngine.Run(unknown));
    }

    private static DeterministicReplayDocument CreateDocument() =>
        new(
            1,
            new ReplaySnapshot(10, new[]
            {
                new ReplayEntityState(1, 1, 10, 10, 100, 20, 0),
                new ReplayEntityState(2, 1, 20, 20, 200, 30, 0)
            }),
            new ReplayInput[]
            {
                new(12, 1, ReplayCommandType.Damage, 2, 40, 0),
                new(11, 0, ReplayCommandType.Move, 1, 2, -1),
                new(12, 0, ReplayCommandType.Transfer, 1, 3, 30, 31)
            },
            null);
}
