namespace GameSvr.Simulation;

public enum PlayerComponentizationDisposition
{
    AlreadyProjected,
    Deferred,
    KeepDomainOwned,
    ApprovedForMigration
}

public enum PlayerStateCategory
{
    Identity,
    Transform,
    VisibilitySummary,
    Movement,
    Vitals,
    CombatHotState,
    RuntimeFlags,
    SkillCooldowns,
    BuffState,
    DetailedVisibilityState,
    OtherUnprovenHotState,
    Inventory,
    Storage,
    UnlimitedStorage,
    Equipment,
    Trade,
    MailAndParcels,
    Quests,
    Guild,
    ShopAndEconomy,
    NetworkSession,
    ScriptContext
}

[Flags]
public enum PlayerComponentizationEvidence
{
    None = 0,
    ProductionProfileHotspot = 1 << 0,
    SameMachineBeforeAfterBenchmark = 1 << 1,
    CpuGainThresholdMet = 1 << 2,
    AllocationGainThresholdMet = 1 << 3,
    DeterministicReplayPassed = 1 << 4,
    ScriptProtocolPersistenceCompatible = 1 << 5,
    UnmanagedValueLayout = 1 << 6,
    FeatureFlagMetricsAndRollback = 1 << 7,
    ShadowSoakPassed = 1 << 8,
    ManagedObjectGraph = 1 << 16,
    MutableCollection = 1 << 17,
    TransactionAtomicityRequired = 1 << 18,
    ExternalIoRequired = 1 << 19,
    ComplexSideEffects = 1 << 20,
    CreatesDualAuthority = 1 << 21
}

public readonly record struct PlayerComponentizationAssessment(
    PlayerStateCategory Category,
    PlayerComponentizationDisposition Disposition,
    PlayerComponentizationEvidence PresentEvidence,
    PlayerComponentizationEvidence MissingRequiredEvidence,
    PlayerComponentizationEvidence BlockingEvidence);

/// <summary>
/// Executable approval gate for expanding the player ECS projection boundary.
/// No candidate may migrate merely because it can be represented as a component.
/// </summary>
public static class PlayerComponentizationPolicy
{
    public const double MinimumCpuReductionPercent = 40d;
    public const double MinimumAllocationReductionPercent = 80d;

    public const PlayerComponentizationEvidence RequiredMigrationEvidence =
        PlayerComponentizationEvidence.ProductionProfileHotspot |
        PlayerComponentizationEvidence.SameMachineBeforeAfterBenchmark |
        PlayerComponentizationEvidence.CpuGainThresholdMet |
        PlayerComponentizationEvidence.AllocationGainThresholdMet |
        PlayerComponentizationEvidence.DeterministicReplayPassed |
        PlayerComponentizationEvidence.ScriptProtocolPersistenceCompatible |
        PlayerComponentizationEvidence.UnmanagedValueLayout |
        PlayerComponentizationEvidence.FeatureFlagMetricsAndRollback |
        PlayerComponentizationEvidence.ShadowSoakPassed;

    public const PlayerComponentizationEvidence AutomaticRejectionEvidence =
        PlayerComponentizationEvidence.ManagedObjectGraph |
        PlayerComponentizationEvidence.MutableCollection |
        PlayerComponentizationEvidence.TransactionAtomicityRequired |
        PlayerComponentizationEvidence.ExternalIoRequired |
        PlayerComponentizationEvidence.ComplexSideEffects |
        PlayerComponentizationEvidence.CreatesDualAuthority;

    private static readonly Type[] ApprovedProjectionComponents =
    {
        typeof(PlayerIdentityComponent),
        typeof(TransformComponent),
        typeof(PlayerVisibilityComponent),
        typeof(PlayerMovementComponent),
        typeof(PlayerVitalsComponent),
        typeof(PlayerCombatHotComponent),
        typeof(PlayerRuntimeFlagsComponent)
    };

    public static PlayerStateCategory[] GetKnownCategories()
    {
        return Enum.GetValues<PlayerStateCategory>();
    }

    public static Type[] GetApprovedProjectionComponents()
    {
        return (Type[])ApprovedProjectionComponents.Clone();
    }

    public static PlayerComponentizationAssessment AssessCurrent(PlayerStateCategory category)
    {
        return category switch
        {
            PlayerStateCategory.Identity or
            PlayerStateCategory.Transform or
            PlayerStateCategory.VisibilitySummary or
            PlayerStateCategory.Movement or
            PlayerStateCategory.Vitals or
            PlayerStateCategory.CombatHotState or
            PlayerStateCategory.RuntimeFlags => new(category, PlayerComponentizationDisposition.AlreadyProjected, RequiredMigrationEvidence, PlayerComponentizationEvidence.None, PlayerComponentizationEvidence.None),

            PlayerStateCategory.SkillCooldowns or
            PlayerStateCategory.BuffState or
            PlayerStateCategory.DetailedVisibilityState or
            PlayerStateCategory.OtherUnprovenHotState => EvaluateCandidate(category, PlayerComponentizationEvidence.None),

            PlayerStateCategory.Inventory => KeepDomainOwned(category, PlayerComponentizationEvidence.ManagedObjectGraph | PlayerComponentizationEvidence.MutableCollection | PlayerComponentizationEvidence.TransactionAtomicityRequired | PlayerComponentizationEvidence.ComplexSideEffects),
            PlayerStateCategory.Storage or PlayerStateCategory.UnlimitedStorage => KeepDomainOwned(category, PlayerComponentizationEvidence.ManagedObjectGraph | PlayerComponentizationEvidence.MutableCollection | PlayerComponentizationEvidence.TransactionAtomicityRequired | PlayerComponentizationEvidence.ExternalIoRequired),
            PlayerStateCategory.Equipment => KeepDomainOwned(category, PlayerComponentizationEvidence.ManagedObjectGraph | PlayerComponentizationEvidence.MutableCollection | PlayerComponentizationEvidence.TransactionAtomicityRequired | PlayerComponentizationEvidence.ComplexSideEffects),
            PlayerStateCategory.Trade => KeepDomainOwned(category, PlayerComponentizationEvidence.ManagedObjectGraph | PlayerComponentizationEvidence.TransactionAtomicityRequired | PlayerComponentizationEvidence.ExternalIoRequired | PlayerComponentizationEvidence.ComplexSideEffects),
            PlayerStateCategory.MailAndParcels => KeepDomainOwned(category, PlayerComponentizationEvidence.ManagedObjectGraph | PlayerComponentizationEvidence.MutableCollection | PlayerComponentizationEvidence.TransactionAtomicityRequired | PlayerComponentizationEvidence.ExternalIoRequired),
            PlayerStateCategory.Quests or PlayerStateCategory.Guild => KeepDomainOwned(category, PlayerComponentizationEvidence.ManagedObjectGraph | PlayerComponentizationEvidence.MutableCollection | PlayerComponentizationEvidence.ExternalIoRequired | PlayerComponentizationEvidence.ComplexSideEffects),
            PlayerStateCategory.ShopAndEconomy => KeepDomainOwned(category, PlayerComponentizationEvidence.ManagedObjectGraph | PlayerComponentizationEvidence.TransactionAtomicityRequired | PlayerComponentizationEvidence.ExternalIoRequired | PlayerComponentizationEvidence.ComplexSideEffects),
            PlayerStateCategory.NetworkSession => KeepDomainOwned(category, PlayerComponentizationEvidence.ManagedObjectGraph | PlayerComponentizationEvidence.ExternalIoRequired | PlayerComponentizationEvidence.ComplexSideEffects),
            PlayerStateCategory.ScriptContext => KeepDomainOwned(category, PlayerComponentizationEvidence.ManagedObjectGraph | PlayerComponentizationEvidence.MutableCollection | PlayerComponentizationEvidence.ComplexSideEffects | PlayerComponentizationEvidence.CreatesDualAuthority),
            _ => throw new ArgumentOutOfRangeException(nameof(category), category, "Unknown player state category.")
        };
    }

    public static PlayerComponentizationAssessment EvaluateCandidate(PlayerStateCategory category, PlayerComponentizationEvidence evidence)
    {
        if (IsAlreadyProjected(category) || IsDomainOwned(category))
        {
            throw new ArgumentException("Only deferred player state categories can be evaluated as migration candidates.", nameof(category));
        }

        PlayerComponentizationEvidence blocking = evidence & AutomaticRejectionEvidence;
        PlayerComponentizationEvidence missing = RequiredMigrationEvidence & ~evidence;
        PlayerComponentizationDisposition disposition = blocking != PlayerComponentizationEvidence.None
            ? PlayerComponentizationDisposition.KeepDomainOwned
            : missing == PlayerComponentizationEvidence.None
                ? PlayerComponentizationDisposition.ApprovedForMigration
                : PlayerComponentizationDisposition.Deferred;

        return new PlayerComponentizationAssessment(category, disposition, evidence, missing, blocking);
    }

    public static bool IsApprovedProjectionComponent(Type componentType)
    {
        ArgumentNullException.ThrowIfNull(componentType);
        return Array.IndexOf(ApprovedProjectionComponents, componentType) >= 0;
    }

    public static void EnsureApprovedProjectionComponent<T>()
    {
        if (!IsApprovedProjectionComponent(typeof(T)))
        {
            throw new InvalidOperationException($"Player ECS projection component {typeof(T).Name} has not passed the componentization policy gate.");
        }
    }

    private static PlayerComponentizationAssessment KeepDomainOwned(PlayerStateCategory category, PlayerComponentizationEvidence blocking)
    {
        return new PlayerComponentizationAssessment(category, PlayerComponentizationDisposition.KeepDomainOwned, blocking, RequiredMigrationEvidence, blocking);
    }

    private static bool IsAlreadyProjected(PlayerStateCategory category)
    {
        return category is >= PlayerStateCategory.Identity and <= PlayerStateCategory.RuntimeFlags;
    }

    private static bool IsDomainOwned(PlayerStateCategory category)
    {
        return category is >= PlayerStateCategory.Inventory and <= PlayerStateCategory.ScriptContext;
    }
}
