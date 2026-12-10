using System.Runtime.CompilerServices;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class Phase4ChunkedSoaProductionTests
{
    [Fact]
    public void ProjectileSystemScansPackedComponentSpansWithoutDefaultEcsStateReads()
    {
        string world = Read("src", "GameSvr.Simulation", "DefaultEcsProjectileWorld.cs");

        Assert.Contains("ProjectileSoaChunk chunk = _states.GetActiveChunk(chunkIndex);", world, StringComparison.Ordinal);
        Assert.Contains("Span<ProjectileIdentityComponent> identities = chunk.Identities;", world, StringComparison.Ordinal);
        Assert.Contains("Span<TransformComponent> transforms = chunk.Transforms;", world, StringComparison.Ordinal);
        Assert.Contains("Span<ProjectileComponent> projectiles = chunk.Projectiles;", world, StringComparison.Ordinal);
        Assert.DoesNotContain("foreach (Entity storage in _activeProjectiles.GetEntities())", world, StringComparison.Ordinal);
        Assert.DoesNotContain("storage.Get<Projectile", world, StringComparison.Ordinal);
        Assert.DoesNotContain("storage.Set(new ProjectileIdentityComponent", world, StringComparison.Ordinal);
        Assert.DoesNotContain("storage.Set(new TransformComponent", world, StringComparison.Ordinal);
        Assert.DoesNotContain("storage.Set(new ProjectileComponent", world, StringComparison.Ordinal);
    }

    [Fact]
    public void ProjectileStoreKeepsSelectedBoundedPooledChunkContract()
    {
        string store = Read("src", "GameSvr.Simulation", "ProjectileChunkedSoaStore.cs");

        Assert.Contains("internal const int SlotsPerChunk = 512;", store, StringComparison.Ordinal);
        Assert.Contains("ArrayPool<ProjectileIdentityComponent>.Shared.Rent(SlotsPerChunk)", store, StringComparison.Ordinal);
        Assert.Contains("ArrayPool<TransformComponent>.Shared.Rent(SlotsPerChunk)", store, StringComparison.Ordinal);
        Assert.Contains("ArrayPool<ProjectileComponent>.Shared.Rent(SlotsPerChunk)", store, StringComparison.Ordinal);
        Assert.Contains("_slotByEntityIndex[destinationChunk.Identities[destinationOffset].Entity.Index] = slot;", store, StringComparison.Ordinal);
        Assert.Contains("ArrayPool<ProjectileComponent>.Shared.Return(Projectiles);", store, StringComparison.Ordinal);
        Assert.False(RuntimeHelpers.IsReferenceOrContainsReferences<GameSvr.Simulation.ProjectileIdentityComponent>());
        Assert.False(RuntimeHelpers.IsReferenceOrContainsReferences<GameSvr.Simulation.TransformComponent>());
        Assert.False(RuntimeHelpers.IsReferenceOrContainsReferences<GameSvr.Simulation.ProjectileComponent>());
        Assert.True(Unsafe.SizeOf<GameSvr.Simulation.ProjectileIdentityComponent>() * 512 < 85_000);
        Assert.True(Unsafe.SizeOf<GameSvr.Simulation.TransformComponent>() * 512 < 85_000);
        Assert.True(Unsafe.SizeOf<GameSvr.Simulation.ProjectileComponent>() * 512 < 85_000);
    }

    private static string Read(params string[] segments) =>
        File.ReadAllText(Path.Combine(new[] { FindRepositoryRoot() }.Concat(segments).ToArray()));

    private static string FindRepositoryRoot()
    {
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln"))) return directory.FullName;
        }
        throw new DirectoryNotFoundException("Unable to locate the repository root.");
    }
}
