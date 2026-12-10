using Performance.EcsComparison;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class MonsterEcsCandidateTests
{
    [Fact]
    public void RealMonGenDataParsesExpectedRowsAndMonsterCount()
    {
        MonsterWorkload workload = LoadWorkload();

        Assert.Equal(3_090, workload.ParsedSpawnRows);
        Assert.Equal(1, workload.IgnoredRows);
        Assert.Equal(26_992, workload.Monsters.Count);
        Assert.Equal(26_992 * 4, workload.RandomEntityIds.Length);
        Assert.Equal(26_992 / 20, workload.StructuralEntityIds.Length);
        Assert.Equal("9A52CCB5ED3FA7B1C1473AD0528077928CDE595D0FB3DFAB90F58846E536EFAA", workload.SourceSha256);
    }

    [Fact]
    public void ThreeCandidatesProduceIdenticalStateForSameRealMonsterFlow()
    {
        MonsterWorkload workload = LoadWorkload();
        Func<IMonsterEcsCandidate>[] factories =
        [
            static () => new ChunkEcsCandidate(),
            static () => new ArchEcsCandidate(),
            static () => new DefaultEcsCandidate()
        ];
        MonsterSnapshot[][] results = new MonsterSnapshot[factories.Length][];

        for (int index = 0; index < factories.Length; index++)
        {
            using IMonsterEcsCandidate candidate = factories[index]();
            candidate.Reset(workload.Monsters);
            _ = candidate.SequentialUpdate(2);
            _ = candidate.RandomAccess(workload.RandomEntityIds.AsSpan(0, 4_096));
            _ = candidate.StructuralChange(workload.StructuralEntityIds, 1);
            _ = candidate.CachedQuery(2);
            _ = candidate.ParallelUpdate(2, 2);
            results[index] = new MonsterSnapshot[workload.Monsters.Count];
            candidate.CopySnapshots(results[index]);
        }

        Assert.Equal(results[0], results[1]);
        Assert.Equal(results[0], results[2]);
    }

    [Theory]
    [InlineData("chunk")]
    [InlineData("arch")]
    [InlineData("default")]
    public void StructuralChangeRoundTripRestoresActiveArchetype(string candidateName)
    {
        MonsterWorkload workload = LoadWorkload();
        using IMonsterEcsCandidate candidate = candidateName switch
        {
            "chunk" => new ChunkEcsCandidate(),
            "arch" => new ArchEcsCandidate(),
            "default" => new DefaultEcsCandidate(),
            _ => throw new ArgumentOutOfRangeException(nameof(candidateName))
        };
        candidate.Reset(workload.Monsters);
        MonsterSnapshot[] before = new MonsterSnapshot[workload.Monsters.Count];
        candidate.CopySnapshots(before);

        _ = candidate.StructuralChange(workload.StructuralEntityIds, 2);

        MonsterSnapshot[] after = new MonsterSnapshot[workload.Monsters.Count];
        candidate.CopySnapshots(after);
        Assert.Equal(before, after);
    }

    private static MonsterWorkload LoadWorkload()
    {
        string root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
        return MonsterWorkloadLoader.Load(Path.Combine(root, "src", "GameSvr", "DataAssets", "Envir", "MonGen.txt"));
    }
}