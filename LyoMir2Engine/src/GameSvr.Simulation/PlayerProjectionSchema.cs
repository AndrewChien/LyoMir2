using System.Reflection;
using System.Runtime.CompilerServices;

namespace GameSvr.Simulation;

/// <summary>
/// Fail-fast allowlist for the first player projection phase. Adding any component field requires an explicit boundary review.
/// </summary>
public static class PlayerProjectionSchema
{
    static PlayerProjectionSchema()
    {
        ValidateUnmanaged<PlayerIdentityComponent>(nameof(PlayerIdentityComponent.Entity), nameof(PlayerIdentityComponent.ExternalObjectId));
        ValidateUnmanaged<TransformComponent>(nameof(TransformComponent.MapId), nameof(TransformComponent.X), nameof(TransformComponent.Y), nameof(TransformComponent.Direction));
        ValidateUnmanaged<PlayerVisibilityComponent>(nameof(PlayerVisibilityComponent.ViewRange), nameof(PlayerVisibilityComponent.VisibleActors), nameof(PlayerVisibilityComponent.VisibleItems), nameof(PlayerVisibilityComponent.VisibleEvents), nameof(PlayerVisibilityComponent.IsVisibilityActive));
        ValidateUnmanaged<PlayerMovementComponent>(nameof(PlayerMovementComponent.DestinationX), nameof(PlayerMovementComponent.DestinationY), nameof(PlayerMovementComponent.WalkSpeed), nameof(PlayerMovementComponent.WalkStep), nameof(PlayerMovementComponent.WalkCount), nameof(PlayerMovementComponent.LastWalkTick));
        ValidateUnmanaged<PlayerVitalsComponent>(nameof(PlayerVitalsComponent.Health), nameof(PlayerVitalsComponent.MaxHealth), nameof(PlayerVitalsComponent.Mana), nameof(PlayerVitalsComponent.MaxMana));
        ValidateUnmanaged<PlayerCombatHotComponent>(nameof(PlayerCombatHotComponent.Attack), nameof(PlayerCombatHotComponent.Magic), nameof(PlayerCombatHotComponent.Taoism), nameof(PlayerCombatHotComponent.Defense), nameof(PlayerCombatHotComponent.MagicDefense), nameof(PlayerCombatHotComponent.TargetExternalObjectId), nameof(PlayerCombatHotComponent.LastAttackTick), nameof(PlayerCombatHotComponent.NextAttackDelay), nameof(PlayerCombatHotComponent.AttackSpeed), nameof(PlayerCombatHotComponent.Accuracy), nameof(PlayerCombatHotComponent.Agility));
        ValidateUnmanaged<PlayerRuntimeFlagsComponent>(nameof(PlayerRuntimeFlagsComponent.IsDead), nameof(PlayerRuntimeFlagsComponent.IsGhost));
    }

    public static void EnsureValid()
    {
        // Invoking this method runs the static constructor exactly once.
    }

    private static void ValidateUnmanaged<T>(params string[] allowedFields)
    {
        PlayerComponentizationPolicy.EnsureApprovedProjectionComponent<T>();

        if (RuntimeHelpers.IsReferenceOrContainsReferences<T>())
        {
            throw new InvalidOperationException($"Player ECS projection component {typeof(T).Name} contains managed references.");
        }

        FieldInfo[] fields = typeof(T).GetFields(BindingFlags.Instance | BindingFlags.Public);
        if (fields.Length != allowedFields.Length)
        {
            throw new InvalidOperationException($"Player ECS projection component {typeof(T).Name} changed without an ownership-boundary review.");
        }

        var allowed = new HashSet<string>(allowedFields, StringComparer.Ordinal);
        for (var index = 0; index < fields.Length; index++)
        {
            if (!allowed.Remove(fields[index].Name))
            {
                throw new InvalidOperationException($"Player ECS projection field {typeof(T).Name}.{fields[index].Name} is not in the first-phase allowlist.");
            }
        }

        if (allowed.Count != 0)
        {
            throw new InvalidOperationException($"Player ECS projection component {typeof(T).Name} is missing an allowlisted field.");
        }
    }
}