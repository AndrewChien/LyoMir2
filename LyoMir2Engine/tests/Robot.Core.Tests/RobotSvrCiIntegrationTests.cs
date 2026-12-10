namespace Robot.Core.Tests;

public sealed class RobotSvrCiIntegrationTests
{
    private const string RobotSvrProjectGuid = "D81DFF13-C20B-43E8-AE51-CE7E1C24E845";

    [Fact]
    public void SolutionBuildsRobotSvrInReleaseConfigurations()
    {
        string repositoryRoot = FindRepositoryRoot();
        string solution = File.ReadAllText(Path.Combine(repositoryRoot, "LyoMir2.sln"));

        Assert.Contains(
            "= \"RobotSvr\", \"RobotSvr\\RobotSvr.csproj\"",
            solution,
            StringComparison.Ordinal);
        Assert.Contains(
            $"{{{RobotSvrProjectGuid}}}.Release|Any CPU.Build.0 = Release|Any CPU",
            solution,
            StringComparison.Ordinal);
        Assert.Contains(
            $"{{{RobotSvrProjectGuid}}}.Release|x64.Build.0 = Release|Any CPU",
            solution,
            StringComparison.Ordinal);
        Assert.Contains(
            $"{{{RobotSvrProjectGuid}}}.Release|x86.Build.0 = Release|Any CPU",
            solution,
            StringComparison.Ordinal);
    }

    [Fact]
    public void DedicatedWorkflowBuildsTestsAndSmokeRunsRobotSvr()
    {
        string repositoryRoot = FindRepositoryRoot();
        string workflowPath = Path.Combine(
            repositoryRoot,
            ".github",
            "workflows",
            "robotsvr-ci.yml");
        string workflow = File.ReadAllText(workflowPath);

        Assert.Contains("runs-on: windows-latest", workflow, StringComparison.Ordinal);
        Assert.Contains(
            "dotnet build .\\RobotSvr\\RobotSvr.csproj -c Release --no-restore --nologo",
            workflow,
            StringComparison.Ordinal);
        Assert.Contains(
            "FullyQualifiedName~ProtocolRobot|FullyQualifiedName~RobotSvr",
            workflow,
            StringComparison.Ordinal);
        Assert.Contains(
            "dotnet run --project .\\RobotSvr\\RobotSvr.csproj -c Release --no-build -- --smoke",
            workflow,
            StringComparison.Ordinal);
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
