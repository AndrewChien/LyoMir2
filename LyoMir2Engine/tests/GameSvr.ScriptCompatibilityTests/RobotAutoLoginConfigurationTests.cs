using System.Text;
using Robot.Core;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class RobotAutoLoginConfigurationTests
{
    [Fact]
    public void AutoLoginRosterContainsExactlyOneHundredUniqueRobots()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        Encoding gbk = Encoding.GetEncoding(
            936,
            EncoderFallback.ExceptionFallback,
            DecoderFallback.ExceptionFallback);
        string path = Path.Combine(
            FindRepositoryRoot(),
            "src", "GameSvr",
            "DataAssets",
            "Envir",
            "AutoLogin.txt");
        string[] lines = gbk.GetString(File.ReadAllBytes(path))
            .Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
        string[] characterNames = lines
            .Select(line => line.Split((char[]?)null, 2, StringSplitOptions.RemoveEmptyEntries)[0])
            .ToArray();

        var expected = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "test01",
            "test02",
            "test03",
            "自动假人一",
            "自动假人二"
        };
        for (int index = 4; index <= 98; index++)
        {
            expected.Add($"test{index:D2}");
        }

        Assert.Equal(100, lines.Length);
        Assert.Equal(100, characterNames.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.True(expected.SetEquals(characterNames));
        Assert.All(lines, line => Assert.Equal(2, line.Split((char[]?)null, 2, StringSplitOptions.RemoveEmptyEntries).Length));
    }

    [Fact]
    public void IndividualBehaviorExamplesAreGbkEncodedAndParsedByProductionConfigLoader()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        Encoding gbk = Encoding.GetEncoding(
            936,
            EncoderFallback.ExceptionFallback,
            DecoderFallback.ExceptionFallback);
        string robotIniDirectory = Path.Combine(
            FindRepositoryRoot(),
            "src", "GameSvr",
            "DataAssets",
            "Envir",
            "RobotIni");

        RobotBehaviorConfig hunter = LoadExample("test04", robotIniDirectory, gbk);
        Assert.Equal(40, hunter.HealthItemThresholdPercent);
        Assert.Equal(14, hunter.SearchRange);
        Assert.True(hunter.EnableItemPickup);
        Assert.True(hunter.EnableWander);
        Assert.Equal(8, hunter.WanderRadius);

        RobotBehaviorConfig guard = LoadExample("test05", robotIniDirectory, gbk);
        Assert.Equal(65, guard.HealthItemThresholdPercent);
        Assert.Equal(9, guard.SearchRange);
        Assert.False(guard.EnableItemPickup);
        Assert.False(guard.EnableWander);
        Assert.Equal(0, guard.WanderRadius);

        RobotBehaviorConfig collector = LoadExample("test06", robotIniDirectory, gbk);
        Assert.Equal(50, collector.HealthItemThresholdPercent);
        Assert.Equal(5, collector.PickUpRange);
        Assert.True(collector.EnableItemPickup);
        Assert.True(collector.EnableWander);
        Assert.Equal(18, collector.WanderRadius);
        Assert.Equal(4, collector.WanderIntervalTicks);
    }

    [Fact]
    public void BehaviorConfigurationManualDocumentsProductionKeysAndExamples()
    {
        string path = Path.Combine(
            FindRepositoryRoot(),
            "docs",
            "假人行为配置脚本命令手册.md");
        string content = File.ReadAllText(path, new UTF8Encoding(false, true));

        string[] productionKeys =
        {
            "NoDropItem",
            "DropUseItem",
            "DropUseItemRate",
            "Job",
            "Gender",
            "Hair",
            "Level",
            "ProtectStatus",
            "AttatckMode",
            "UseSkill",
            "InitItems",
            "HealthItemThresholdPercent",
            "HealthItemCooldownTicks",
            "AttackRange",
            "PickUpRange",
            "SearchRange",
            "EnableItemPickup",
            "EnableWander",
            "WanderRadius",
            "WanderIntervalTicks"
        };
        Assert.All(productionKeys, key => Assert.Contains($"`{key}`", content, StringComparison.Ordinal));
        Assert.All(new[] { "test04", "test05", "test06" }, name =>
            Assert.Contains($"`{name}`", content, StringComparison.Ordinal));
        Assert.Contains("SETDUMMYCONFIGFILENAME", content, StringComparison.Ordinal);
        Assert.Contains("LOADDUMMYCONFIGFILE", content, StringComparison.Ordinal);
        Assert.Contains("@ReloadRebotsPlay", content, StringComparison.Ordinal);
    }

    private static RobotBehaviorConfig LoadExample(string characterName, string directory, Encoding gbk)
    {
        string path = Path.Combine(directory, characterName + ".txt");
        byte[] bytes = File.ReadAllBytes(path);
        Assert.False(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF);

        string content = gbk.GetString(bytes);
        Assert.Contains(characterName + " 示例", content, StringComparison.Ordinal);
        Assert.Contains("[Info]", content, StringComparison.Ordinal);
        Assert.Contains("[RobotCore]", content, StringComparison.Ordinal);
        Assert.DoesNotContain("\n", content.Replace("\r\n", string.Empty, StringComparison.Ordinal));

        var config = new AIObjectConf(path);
        return config.LoadRobotCoreBehaviorConfig(new RobotBehaviorConfig());
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory != null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Unable to locate repository root.");
    }
}
