using System.Xml.Linq;
using RobotSvr.Host;

namespace Robot.Core.Tests;

public sealed class RobotSvrHeadlessDependencyTests
{
    private static readonly string[] ForbiddenSourceTokens =
    [
        "System.Drawing",
        "System.Windows.Forms",
        "Microsoft.Win32",
        "RegistryKey",
        "ResourceManager",
        "Properties.Resources",
        "RobotSvr.Forms",
        "FrmDlg",
        "ClMain",
        "MShare"
    ];

    private static readonly string[] ForbiddenAssetExtensions =
    [
        ".resx",
        ".resources",
        ".bmp",
        ".gif",
        ".ico",
        ".jpeg",
        ".jpg",
        ".png",
        ".tga",
        ".wav",
        ".mp3",
        ".mid",
        ".pak",
        ".wil",
        ".wix",
        ".wis"
    ];

    private static readonly string[] ForbiddenAssemblyNames =
    [
        "System.Drawing",
        "System.Drawing.Common",
        "System.Windows.Forms",
        "Microsoft.Win32.Registry",
        "PresentationCore",
        "PresentationFramework",
        "WindowsBase"
    ];

    [Fact]
    public void RobotSvrCompilesEveryRemainingSourceByDefault()
    {
        string projectPath = Path.Combine(FindRepositoryRoot(), "src", "RobotSvr", "RobotSvr.csproj");
        XDocument project = XDocument.Load(projectPath);
        XElement root = Assert.IsType<XElement>(project.Root);
        string? enableDefaultCompileItems = root.Descendants("EnableDefaultCompileItems")
            .Select(static element => element.Value.Trim())
            .SingleOrDefault();

        Assert.False(string.Equals("false", enableDefaultCompileItems, StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(
            root.Descendants("Compile"),
            static element => element.Attribute("Remove") is not null);
        Assert.DoesNotContain(
            root.Descendants("Compile"),
            static element => element.Attribute("Include") is not null);
    }

    [Fact]
    public void RobotSvrTreeContainsNoClientPresentationOrResourceArtifacts()
    {
        string robotSvrRoot = Path.Combine(FindRepositoryRoot(), "src", "RobotSvr");
        string[] files = Directory.GetFiles(robotSvrRoot, "*", SearchOption.AllDirectories)
            .Where(static path =>
                !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase) &&
                !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
            .ToArray();
        string[] sourceFiles = files
            .Where(static path => string.Equals(Path.GetExtension(path), ".cs", StringComparison.OrdinalIgnoreCase))
            .ToArray();
        string source = string.Join('\n', sourceFiles.Select(File.ReadAllText));

        Assert.False(File.Exists(Path.Combine(robotSvrRoot, "ClFunc.cs")));
        Assert.DoesNotContain(
            files,
            path => ForbiddenAssetExtensions.Contains(
                Path.GetExtension(path),
                StringComparer.OrdinalIgnoreCase));
        Assert.All(
            ForbiddenSourceTokens,
            token => Assert.DoesNotContain(token, source, StringComparison.Ordinal));
    }

    [Fact]
    public void RobotSvrProjectAndAssemblyHaveNoWindowsDesktopDependencies()
    {
        string projectPath = Path.Combine(FindRepositoryRoot(), "src", "RobotSvr", "RobotSvr.csproj");
        XDocument project = XDocument.Load(projectPath);
        XElement root = Assert.IsType<XElement>(project.Root);
        string targetFramework = root.Descendants("TargetFramework").Single().Value.Trim();
        string[] packageReferences = root.Descendants("PackageReference")
            .Select(static element => element.Attribute("Include")?.Value)
            .Where(static value => value is not null)
            .Cast<string>()
            .ToArray();
        string[] projectReferences = root.Descendants("ProjectReference")
            .Select(static element => element.Attribute("Include")?.Value.Replace('\\', '/'))
            .Where(static value => value is not null)
            .Cast<string>()
            .ToArray();
        string[] assemblyReferences = typeof(ProtocolRobotSession).Assembly.GetReferencedAssemblies()
            .Select(static assembly => assembly.Name ?? string.Empty)
            .ToArray();

        Assert.Equal("net11.0", targetFramework);
        Assert.Empty(root.Descendants("UseWindowsForms"));
        Assert.Empty(root.Descendants("UseWPF"));
        Assert.Empty(root.Descendants("EnableWindowsTargeting"));
        Assert.Equal(["Microsoft.Extensions.Hosting"], packageReferences);
        Assert.Equal(
            ["../AdminContracts/AdminContracts.csproj", "../Robot.Core/Robot.Core.csproj", "../Robot.ProtocolAdapter/Robot.ProtocolAdapter.csproj"],
            projectReferences);
        Assert.DoesNotContain(
            assemblyReferences,
            name => ForbiddenAssemblyNames.Contains(name, StringComparer.OrdinalIgnoreCase));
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

        throw new DirectoryNotFoundException("无法从测试输出目录定位 LyoMir2.sln。");
    }
}
