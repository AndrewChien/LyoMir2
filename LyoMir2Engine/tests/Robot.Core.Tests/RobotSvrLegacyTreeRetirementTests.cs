using System.Text.Json;

namespace Robot.Core.Tests;

public sealed class RobotSvrLegacyTreeRetirementTests
{
    private static readonly string[] RetiredPaths =
    [
        "src/RobotSvr/ClMain.cs",
        "src/RobotSvr/MShare.cs",
        "src/RobotSvr/Objects",
        "src/RobotSvr/Scenes",
        "src/RobotSvr/Maps"
    ];

    [Fact]
    public void LegacyClientWorldAndPresentationTreeIsRetired()
    {
        string repositoryRoot = FindRepositoryRoot();

        foreach (string relativePath in RetiredPaths)
        {
            string path = Path.Combine(
                repositoryRoot,
                relativePath.Replace('/', Path.DirectorySeparatorChar));
            Assert.False(File.Exists(path), $"旧客户端文件仍存在：{relativePath}");
            Assert.False(Directory.Exists(path), $"旧客户端目录仍存在：{relativePath}");
        }
    }

    [Fact]
    public void RetirementInventoryAccountsForEveryRemovedSource()
    {
        string repositoryRoot = FindRepositoryRoot();
        string inventoryPath = Path.Combine(
            repositoryRoot,
            "docs", "Architecture",
            "Inventories",
            "RobotSvrLegacyTreeInventory.json");
        using JsonDocument inventory = JsonDocument.Parse(File.ReadAllText(inventoryPath));
        JsonElement root = inventory.RootElement;
        JsonElement[] entries = root.GetProperty("entries").EnumerateArray().ToArray();
        string[] paths = entries
            .Select(static entry => entry.GetProperty("path").GetString()!)
            .ToArray();

        Assert.Equal(1, root.GetProperty("schemaVersion").GetInt32());
        Assert.Equal(72, root.GetProperty("sourceFileCount").GetInt32());
        Assert.Equal(1_578_327, root.GetProperty("sourceByteCount").GetInt64());
        Assert.Equal(72, entries.Length);
        Assert.Equal(72, paths.Distinct(StringComparer.Ordinal).Count());
        Assert.Contains("src/RobotSvr/ClMain.cs", paths, StringComparer.Ordinal);
        Assert.Contains("src/RobotSvr/MShare.cs", paths, StringComparer.Ordinal);
        Assert.Equal(53, paths.Count(static path => path.StartsWith("src/RobotSvr/Objects/", StringComparison.Ordinal)));
        Assert.Equal(14, paths.Count(static path => path.StartsWith("src/RobotSvr/Scenes/", StringComparison.Ordinal)));
        Assert.Equal(3, paths.Count(static path => path.StartsWith("src/RobotSvr/Maps/", StringComparison.Ordinal)));
        Assert.All(entries, static entry =>
        {
            Assert.True(entry.GetProperty("bytes").GetInt64() > 0);
            Assert.Matches("^[0-9A-F]{64}$", entry.GetProperty("sha256").GetString());
            Assert.Equal(
                "removed-after-headless-migration",
                entry.GetProperty("disposition").GetString());
        });
    }

    [Fact]
    public void ActiveRobotSvrSourcesDoNotReferenceRetiredClientNamespaces()
    {
        string repositoryRoot = FindRepositoryRoot();
        string[] activeSources = Directory.GetFiles(
            Path.Combine(repositoryRoot, "src", "RobotSvr", "Host"),
            "*.cs",
            SearchOption.AllDirectories);
        string source = string.Join('\n', activeSources.Select(File.ReadAllText));

        Assert.DoesNotContain("RobotSvr.Objects", source, StringComparison.Ordinal);
        Assert.DoesNotContain("RobotSvr.Scenes", source, StringComparison.Ordinal);
        Assert.DoesNotContain("RobotSvr.Maps", source, StringComparison.Ordinal);
        Assert.DoesNotContain("System.Drawing", source, StringComparison.Ordinal);
        Assert.DoesNotContain("Microsoft.Win32", source, StringComparison.Ordinal);
        Assert.DoesNotContain("System.Windows.Forms", source, StringComparison.Ordinal);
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