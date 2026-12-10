using System.Reflection;
using GameSvr.Simulation;

namespace GameSvr.Simulation.Tests;

public sealed class PlayerProjectionBoundaryTests
{
    [Fact]
    public void FirstPhaseSchemaIsStrictAndContainsNoDomainReferences()
    {
        PlayerProjectionSchema.EnsureValid();

        Type[] components =
        {
            typeof(PlayerIdentityComponent),
            typeof(TransformComponent),
            typeof(PlayerVisibilityComponent),
            typeof(PlayerMovementComponent),
            typeof(PlayerVitalsComponent),
            typeof(PlayerCombatHotComponent),
            typeof(PlayerRuntimeFlagsComponent)
        };
        foreach (Type component in components)
        {
            foreach (FieldInfo field in component.GetFields(BindingFlags.Instance | BindingFlags.Public))
            {
                Assert.DoesNotContain("Item", field.FieldType.FullName ?? string.Empty, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("Storage", field.FieldType.FullName ?? string.Empty, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("Trade", field.FieldType.FullName ?? string.Empty, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("Mail", field.FieldType.FullName ?? string.Empty, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("Parcel", field.FieldType.FullName ?? string.Empty, StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    [Fact]
    public void ProjectionWorldPublicApiNeverExposesDefaultEcsStorageOrByRefComponents()
    {
        MethodInfo[] methods = typeof(DefaultEcsPlayerProjectionWorld)
            .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
        foreach (MethodInfo method in methods)
        {
            Assert.False(method.ReturnType.IsByRef);
            Assert.DoesNotContain("DefaultEcs", method.ReturnType.FullName ?? string.Empty, StringComparison.Ordinal);
            foreach (ParameterInfo parameter in method.GetParameters())
            {
                Assert.DoesNotContain("DefaultEcs", parameter.ParameterType.FullName ?? string.Empty, StringComparison.Ordinal);
            }
        }
    }
}