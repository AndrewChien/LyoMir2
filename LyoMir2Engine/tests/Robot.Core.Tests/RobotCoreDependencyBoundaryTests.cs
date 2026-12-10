using System.Reflection;
using System.Xml.Linq;
using Robot.Core;

namespace Robot.Core.Tests;

public sealed class RobotCoreDependencyBoundaryTests
{
    private static readonly string[] ForbiddenAssemblyPrefixes =
    {
        "GameSvr",
        "RobotSvr",
        "Robot.GameSvrAdapter",
        "Robot.ProtocolAdapter",
        "System.Windows.Forms",
        "PresentationFramework",
        "System.Drawing",
        "System.Net.Sockets"
    };

    private static readonly string[] ForbiddenSourceTokens =
    {
        "using GameSvr",
        "using RobotSvr",
        "using Robot.GameSvrAdapter",
        "using Robot.ProtocolAdapter",
        "System.Windows.Forms",
        "System.Drawing",
        "System.Net.Sockets",
        "Microsoft.Win32",
        "Socket",
        "ClMain",
        "MShare",
        "RobotSvr.Objects",
        "RobotSvr.Scenes",
        "RobotSvr.Maps"
    };

    [Fact]
    public void CoreAssemblyHasNoHostUiOrSocketReferences()
    {
        Assembly coreAssembly = typeof(IRobotBehavior).Assembly;
        string[] references = coreAssembly.GetReferencedAssemblies()
            .Select(reference => reference.Name ?? string.Empty)
            .ToArray();

        foreach (string forbidden in ForbiddenAssemblyPrefixes)
        {
            Assert.DoesNotContain(references, name => name.StartsWith(forbidden, StringComparison.Ordinal));
        }
    }

    [Fact]
    public void PublicContractContainsOnlyCoreAndFrameworkValueContracts()
    {
        Assembly coreAssembly = typeof(IRobotBehavior).Assembly;
        foreach (Type type in coreAssembly.GetExportedTypes())
        {
            AssertAllowed(type);

            foreach (FieldInfo field in type.GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static))
            {
                AssertAllowed(field.FieldType);
            }

            foreach (PropertyInfo property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static))
            {
                AssertAllowed(property.PropertyType);
            }

            foreach (MethodInfo method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                AssertAllowed(method.ReturnType);
                foreach (ParameterInfo parameter in method.GetParameters())
                {
                    AssertAllowed(parameter.ParameterType);
                }
            }
        }
    }

    [Fact]
    public void ProjectAndSourceGuardAgainstHostDependencyDrift()
    {
        string repositoryRoot = FindRepositoryRoot();
        string projectPath = Path.Combine(repositoryRoot, "src", "Robot.Core", "Robot.Core.csproj");
        XDocument project = XDocument.Load(projectPath);

        Assert.Empty(project.Descendants("ProjectReference"));
        Assert.Empty(project.Descendants("PackageReference"));
        Assert.Equal("false", project.Descendants("UseWindowsForms").Single().Value);
        Assert.Equal("false", project.Descendants("UseWPF").Single().Value);
        Assert.Contains(project.Descendants("Target"), target =>
            string.Equals((string?)target.Attribute("Name"), "EnforceHostIndependentRobotCore", StringComparison.Ordinal));

        string sourceDirectory = Path.Combine(repositoryRoot, "src", "Robot.Core");
        foreach (string sourcePath in Directory.EnumerateFiles(sourceDirectory, "*.cs", SearchOption.TopDirectoryOnly))
        {
            string source = File.ReadAllText(sourcePath);
            foreach (string token in ForbiddenSourceTokens)
            {
                Assert.DoesNotContain(token, source, StringComparison.Ordinal);
            }
        }
    }

    private static void AssertAllowed(Type type)
    {
        if (type.IsByRef || type.IsPointer || type.IsArray)
        {
            AssertAllowed(type.GetElementType()!);
            return;
        }

        if (type.IsGenericType)
        {
            foreach (Type argument in type.GetGenericArguments())
            {
                AssertAllowed(argument);
            }
        }

        string assemblyName = type.Assembly.GetName().Name ?? string.Empty;
        foreach (string forbidden in ForbiddenAssemblyPrefixes)
        {
            Assert.False(
                assemblyName.StartsWith(forbidden, StringComparison.Ordinal),
                $"Public Robot.Core contract exposes forbidden type {type.FullName} from {assemblyName}.");
        }
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate the repository root from the test output directory.");
    }
}
