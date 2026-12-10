using GameSvr.Simulation;

namespace GameSvr.Simulation.Tests;

public sealed class PlayerComponentizationPolicyTests
{
    [Fact]
    public void ExistingProjectionSchemaExactlyMatchesApprovedComponents()
    {
        Type[] approved = PlayerComponentizationPolicy.GetApprovedProjectionComponents();

        Assert.Equal(7, approved.Length);
        Assert.Contains(typeof(PlayerIdentityComponent), approved);
        Assert.Contains(typeof(TransformComponent), approved);
        Assert.Contains(typeof(PlayerVisibilityComponent), approved);
        Assert.Contains(typeof(PlayerMovementComponent), approved);
        Assert.Contains(typeof(PlayerVitalsComponent), approved);
        Assert.Contains(typeof(PlayerCombatHotComponent), approved);
        Assert.Contains(typeof(PlayerRuntimeFlagsComponent), approved);
        Assert.All(approved, component => Assert.True(PlayerComponentizationPolicy.IsApprovedProjectionComponent(component)));
    }

    [Fact]
    public void ApprovedComponentListIsReturnedAsAnIndependentCopy()
    {
        Type[] first = PlayerComponentizationPolicy.GetApprovedProjectionComponents();
        first[0] = typeof(UnreviewedPlayerComponent);

        Type[] second = PlayerComponentizationPolicy.GetApprovedProjectionComponents();

        Assert.Equal(typeof(PlayerIdentityComponent), second[0]);
        Assert.False(PlayerComponentizationPolicy.IsApprovedProjectionComponent(typeof(UnreviewedPlayerComponent)));
    }

    [Fact]
    public void UnknownProjectionComponentCannotBypassPolicyGate()
    {
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(
            PlayerComponentizationPolicy.EnsureApprovedProjectionComponent<UnreviewedPlayerComponent>);

        Assert.Contains("has not passed", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void CurrentDeferredCandidatesHaveNoMigrationApproval()
    {
        PlayerStateCategory[] deferred =
        {
            PlayerStateCategory.SkillCooldowns,
            PlayerStateCategory.BuffState,
            PlayerStateCategory.DetailedVisibilityState,
            PlayerStateCategory.OtherUnprovenHotState
        };

        foreach (PlayerStateCategory category in deferred)
        {
            PlayerComponentizationAssessment assessment = PlayerComponentizationPolicy.AssessCurrent(category);
            Assert.Equal(PlayerComponentizationDisposition.Deferred, assessment.Disposition);
            Assert.NotEqual(PlayerComponentizationEvidence.None, assessment.MissingRequiredEvidence);
            Assert.Equal(PlayerComponentizationEvidence.None, assessment.BlockingEvidence);
        }

        Assert.DoesNotContain(
            PlayerComponentizationPolicy.GetKnownCategories(),
            category => PlayerComponentizationPolicy.AssessCurrent(category).Disposition == PlayerComponentizationDisposition.ApprovedForMigration);
    }

    [Fact]
    public void ComplexDomainStateAlwaysRemainsDomainOwned()
    {
        PlayerStateCategory[] domainOwned =
        {
            PlayerStateCategory.Inventory,
            PlayerStateCategory.Storage,
            PlayerStateCategory.UnlimitedStorage,
            PlayerStateCategory.Equipment,
            PlayerStateCategory.Trade,
            PlayerStateCategory.MailAndParcels,
            PlayerStateCategory.Quests,
            PlayerStateCategory.Guild,
            PlayerStateCategory.ShopAndEconomy,
            PlayerStateCategory.NetworkSession,
            PlayerStateCategory.ScriptContext
        };

        foreach (PlayerStateCategory category in domainOwned)
        {
            PlayerComponentizationAssessment assessment = PlayerComponentizationPolicy.AssessCurrent(category);
            Assert.Equal(PlayerComponentizationDisposition.KeepDomainOwned, assessment.Disposition);
            Assert.NotEqual(PlayerComponentizationEvidence.None, assessment.BlockingEvidence);
        }
    }

    [Theory]
    [InlineData(PlayerComponentizationEvidence.ManagedObjectGraph)]
    [InlineData(PlayerComponentizationEvidence.MutableCollection)]
    [InlineData(PlayerComponentizationEvidence.TransactionAtomicityRequired)]
    [InlineData(PlayerComponentizationEvidence.ExternalIoRequired)]
    [InlineData(PlayerComponentizationEvidence.ComplexSideEffects)]
    [InlineData(PlayerComponentizationEvidence.CreatesDualAuthority)]
    public void AnyAutomaticRejectionEvidenceBlocksMigration(PlayerComponentizationEvidence blocker)
    {
        PlayerComponentizationEvidence evidence = PlayerComponentizationPolicy.RequiredMigrationEvidence | blocker;

        PlayerComponentizationAssessment assessment = PlayerComponentizationPolicy.EvaluateCandidate(PlayerStateCategory.SkillCooldowns, evidence);

        Assert.Equal(PlayerComponentizationDisposition.KeepDomainOwned, assessment.Disposition);
        Assert.Equal(blocker, assessment.BlockingEvidence);
    }

    [Fact]
    public void CandidateRequiresEveryEvidenceGateBeforeApproval()
    {
        PlayerComponentizationEvidence incomplete = PlayerComponentizationPolicy.RequiredMigrationEvidence &
            ~PlayerComponentizationEvidence.ShadowSoakPassed;

        PlayerComponentizationAssessment deferred = PlayerComponentizationPolicy.EvaluateCandidate(PlayerStateCategory.BuffState, incomplete);
        PlayerComponentizationAssessment approved = PlayerComponentizationPolicy.EvaluateCandidate(PlayerStateCategory.BuffState, PlayerComponentizationPolicy.RequiredMigrationEvidence);

        Assert.Equal(PlayerComponentizationDisposition.Deferred, deferred.Disposition);
        Assert.Equal(PlayerComponentizationEvidence.ShadowSoakPassed, deferred.MissingRequiredEvidence);
        Assert.Equal(PlayerComponentizationDisposition.ApprovedForMigration, approved.Disposition);
        Assert.Equal(PlayerComponentizationEvidence.None, approved.MissingRequiredEvidence);
    }

    [Fact]
    public void PublicPolicyContractDoesNotExposeEcsStorageReferences()
    {
        Type policyType = typeof(PlayerComponentizationPolicy);
        foreach (System.Reflection.MethodInfo method in policyType.GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
        {
            string signature = $"{method.ReturnType.FullName} {string.Join(',', method.GetParameters().Select(parameter => parameter.ParameterType.FullName))}";
            Assert.DoesNotContain("DefaultEcs", signature, StringComparison.Ordinal);
            Assert.DoesNotContain("Chunk", signature, StringComparison.Ordinal);
            Assert.DoesNotContain("EntitySet", signature, StringComparison.Ordinal);
            Assert.False(method.ReturnType.IsByRef);
        }
    }

    private struct UnreviewedPlayerComponent
    {
    }
}
