using System.Reflection;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class Phase1CompactCollectionAcceptanceTests
{
    [Fact]
    public void RobotSayMessagesPublishStableSnapshotsForEveryColdMutation()
    {
        var collection = new RobotSayMessageCollection();
        collection.ReplaceWith(new List<string> { "first", "second", null! });

        string[] firstSnapshot = collection.Snapshot;
        Assert.Equal(new[] { "first", "second", null }, firstSnapshot);

        collection[0] = "changed";
        collection.Insert(1, "inserted");
        collection.Remove("second");
        collection.Add("last");

        Assert.Equal(new[] { "first", "second", null }, firstSnapshot);
        Assert.Equal(new[] { "changed", "inserted", null, "last" }, collection.Snapshot);

        collection.RemoveAt(2);
        Assert.Equal(new[] { "changed", "inserted", "last" }, collection.Snapshot);
        collection.Clear();
        Assert.Empty(collection.Snapshot);
    }

    [Fact]
    public void RobotPropertyCopiesColdInputAndHotReadsAllocateNothing()
    {
        var source = new List<string> { "alpha", "beta", "gamma" };
        var robot = new RobotPlayObject
        {
            m_AISayMsgList = source
        };

        source[0] = "mutated outside";
        Assert.Equal("alpha", robot.AISayMessagesSnapshotForValidation.Span[0]);

        var checksum = ReadRobotSayMessages(robot, 1_000);
        long before = GC.GetAllocatedBytesForCurrentThread();
        checksum += ReadRobotSayMessages(robot, 10_000);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.True(checksum > 0);
        Assert.Equal(0, allocated);
    }

    [Fact]
    public void GenericAuditRetentionPreservesCapacityAndFifoOrder()
    {
        MethodInfo appendMethod = typeof(M2Share).GetMethod(
            "AppendBoundedAuditRecord",
            BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("AppendBoundedAuditRecord was not found.");
        var append = appendMethod.CreateDelegate<Action<List<string>, string>>();
        var records = new List<string>();

        for (var index = 0; index < 8_200; index++)
        {
            append(records, index.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        Assert.Equal(8_192, records.Count);
        Assert.Equal("8", records[0]);
        Assert.Equal("8199", records[^1]);
    }

    [Fact]
    public void ActiveProductionSourcesContainNoArrayListAndUseTypedOwners()
    {
        string root = FindRepositoryRoot();
        string gameSvrRoot = Path.Combine(root, "src", "GameSvr");
        foreach (string path in Directory.EnumerateFiles(gameSvrRoot, "*.cs", SearchOption.AllDirectories))
        {
            string relativePath = Path.GetRelativePath(gameSvrRoot, path);
            if (relativePath.StartsWith(
                    Path.Combine("ScriptSystem", "ReferenceOpenMir2"),
                    StringComparison.OrdinalIgnoreCase)
                || relativePath.StartsWith($"bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
                || relativePath.StartsWith($"obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
                || relativePath.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
                || relativePath.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            Assert.DoesNotContain("ArrayList", File.ReadAllText(path), StringComparison.Ordinal);
        }

        Assert.Null(typeof(Association).GetField("NoticeList"));
        Assert.Null(typeof(Association).GetField("TeamFightDeadList"));
        Assert.Equal(
            typeof(IReadOnlyList<string>),
            typeof(GuildRelationsSnapshot).GetProperty(nameof(GuildRelationsSnapshot.Notices))!.PropertyType);
        Assert.Equal(
            typeof(IReadOnlyList<string>),
            typeof(GuildRelationsSnapshot).GetProperty(nameof(GuildRelationsSnapshot.ContestMembers))!.PropertyType);
        Assert.Equal(typeof(List<string>), typeof(TQDDinfo).GetField(nameof(TQDDinfo.sList))!.FieldType);
        Assert.Equal(typeof(List<string>), typeof(M2Share).GetField(nameof(M2Share.LogStringList))!.FieldType);
        Assert.Equal(typeof(List<string>), typeof(M2Share).GetField(nameof(M2Share.LogonCostLogList))!.FieldType);
        Assert.Equal(typeof(IList<string>), typeof(RobotPlayObject).GetProperty(nameof(RobotPlayObject.m_AISayMsgList))!.PropertyType);

        string engine = File.ReadAllText(Path.Combine(gameSvrRoot, "UsrSystem", "UsrEngn.cs"));
        string points = File.ReadAllText(Path.Combine(gameSvrRoot, "Maps", "MapPoint.cs"));
        string robotBase = File.ReadAllText(Path.Combine(gameSvrRoot, "RobotPlay", "RobotPlayObject.Base.cs"));
        Assert.DoesNotContain("m_MonFreeList", engine, StringComparison.Ordinal);
        Assert.DoesNotContain("FPointList", points, StringComparison.Ordinal);
        string struck = ExtractMethod(robotBase, "public override void Struck(TBaseObject hiter)");
        Assert.Contains("GetAISayMessagesSnapshot()", struck, StringComparison.Ordinal);
        Assert.DoesNotContain("m_AISayMsgList", struck, StringComparison.Ordinal);
        string robotSource = File.ReadAllText(Path.Combine(gameSvrRoot, "RobotPlay", "RobotPlayObject.cs"));
        string hear = ExtractMethod(robotSource, "public void Hear(int nIndex, string sMsg)");
        Assert.Contains("GetAISayMessagesSnapshot()", hear, StringComparison.Ordinal);
        Assert.DoesNotContain("m_AISayMsgList", hear, StringComparison.Ordinal);
    }

    [Fact]
    public void CompletionEvidenceRecordsAcceptedDesignMeasuredResultAndCheckedTodo()
    {
        string root = FindRepositoryRoot();
        string adr = File.ReadAllText(Path.Combine(
            root,
            "docs", "Architecture",
            "ADR",
            "ADR-0098-phase1-compact-hot-cold-collections.md"));
        string report = File.ReadAllText(Path.Combine(
            root,
            "tests", "Performance",
            "Baselines",
            "phase1-compact-hot-cold-collections-20260714.md"));
        string todo = File.ReadAllText(Path.Combine(root, "极致性能与统一假人架构改造TODO.md"));

        Assert.Contains("- 状态：已接受", adr, StringComparison.Ordinal);
        Assert.Contains("活动 GameSvr C# 生产源码不再拥有 `ArrayList`", adr, StringComparison.Ordinal);
        Assert.Contains("LegacyArrayListMessageRead", report, StringComparison.Ordinal);
        Assert.Contains("CompactArrayMessageRead", report, StringComparison.Ordinal);
        Assert.Contains("GameSvr.ScriptCompatibility：2,052/2,052 通过", report, StringComparison.Ordinal);
        Assert.Contains("- [x] 将热点 `ArrayList` 改为泛型紧凑集合；冷数据与热数据分离。", todo,
            StringComparison.Ordinal);
    }

    private static int ReadRobotSayMessages(RobotPlayObject robot, int iterations)
    {
        var checksum = 0;
        for (var index = 0; index < iterations; index++)
        {
            ReadOnlySpan<string> messages = robot.AISayMessagesSnapshotForValidation.Span;
            checksum += messages[index % messages.Length].Length;
        }
        return checksum;
    }

    private static string ExtractMethod(string source, string signature)
    {
        int start = source.IndexOf(signature, StringComparison.Ordinal);
        Assert.True(start >= 0, $"Method not found: {signature}");
        int openBrace = source.IndexOf('{', start);
        int depth = 0;
        for (int index = openBrace; index < source.Length; index++)
        {
            if (source[index] == '{')
            {
                depth++;
            }
            else if (source[index] == '}' && --depth == 0)
            {
                return source[start..(index + 1)];
            }
        }

        throw new InvalidOperationException($"Method body not found: {signature}");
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

        throw new DirectoryNotFoundException("Unable to locate the repository root.");
    }
}
