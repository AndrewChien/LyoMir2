using System.Reflection;
using Robot.Core;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class Phase1HotPathCleanupAcceptanceTests
{
    private static readonly MethodInfo CaptureRuntimeState =
        typeof(RobotPlayObject).GetMethod(
            "CaptureAIConfigRuntimeState",
            BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("CaptureAIConfigRuntimeState was not found.");

    private static readonly MethodInfo RestoreRuntimeState =
        typeof(RobotPlayObject).GetMethod(
            "RestoreAIConfigRuntimeState",
            BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("RestoreAIConfigRuntimeState was not found.");

    [Fact]
    public void RobotConfigSnapshotPreservesOrderNullsAndDeepCopyIsolation()
    {
        var robot = new RobotPlayObject();
        var equipped = CreateItem(101, 7);
        var bagged = CreateItem(202, 9);
        var magicInfo = new TMagic();
        var magic = new TUserMagic
        {
            MagicInfo = magicInfo,
            btLevel = 3,
            btStrengthenLevel = 2,
            wMagIdx = 61,
            nTranPoint = 456,
            btKey = 8
        };

        robot.m_UseItemNames[0] = "布衣(男)";
        robot.m_UseItems[0] = equipped;
        robot.m_ItemList = new List<TUserItem> { bagged, null! };
        robot.m_MagicList = new List<TUserMagic> { magic, null! };
        robot.m_BagItemNames = new List<string> { "金创药", "魔法药" };
        robot.m_AISayMsgList = new List<string> { "第一句", null!, "第三句" };
        robot.m_AIConfigGeneratedMagicIds = new List<ushort> { 61, 62 };
        robot.m_AIConfigGeneratedBagItemMakeIndexes = new List<int> { 202, 303 };

        object snapshot = CaptureRuntimeState.Invoke(robot, null)!;

        robot.m_UseItemNames[0] = "已修改";
        equipped.btValue[0] = 99;
        equipped.ItemAddInts[0] = 999;
        bagged.btValue[0] = 88;
        magic.btLevel = 0;
        robot.m_ItemList.Clear();
        robot.m_MagicList.Clear();
        robot.m_BagItemNames.Clear();
        robot.m_AISayMsgList.Clear();
        robot.m_AIConfigGeneratedMagicIds.Clear();
        robot.m_AIConfigGeneratedBagItemMakeIndexes.Clear();

        RestoreRuntimeState.Invoke(robot, new[] { snapshot });

        Assert.Equal("布衣(男)", robot.m_UseItemNames[0]);
        Assert.NotSame(equipped, robot.m_UseItems[0]);
        Assert.NotSame(equipped.btValue, robot.m_UseItems[0].btValue);
        Assert.NotSame(equipped.ItemAddInts, robot.m_UseItems[0].ItemAddInts);
        Assert.Equal((byte)7, robot.m_UseItems[0].btValue[0]);
        Assert.Equal(1_010, robot.m_UseItems[0].ItemAddInts[0]);

        Assert.Equal(2, robot.m_ItemList.Count);
        Assert.NotSame(bagged, robot.m_ItemList[0]);
        Assert.Equal((byte)9, robot.m_ItemList[0].btValue[0]);
        Assert.Null(robot.m_ItemList[1]);

        Assert.Equal(2, robot.m_MagicList.Count);
        Assert.NotSame(magic, robot.m_MagicList[0]);
        Assert.Same(magicInfo, robot.m_MagicList[0].MagicInfo);
        Assert.Equal((byte)3, robot.m_MagicList[0].btLevel);
        Assert.Null(robot.m_MagicList[1]);

        Assert.Equal(new[] { "金创药", "魔法药" }, robot.m_BagItemNames);
        Assert.Equal(3, robot.m_AISayMsgList.Count);
        Assert.Equal("第一句", robot.m_AISayMsgList[0]);
        Assert.Null(robot.m_AISayMsgList[1]);
        Assert.Equal("第三句", robot.m_AISayMsgList[2]);
        Assert.Equal(new ushort[] { 61, 62 }, robot.m_AIConfigGeneratedMagicIds);
        Assert.Equal(new[] { 202, 303 }, robot.m_AIConfigGeneratedBagItemMakeIndexes);
    }

    [Fact]
    public void ConfirmedProductionHotPathsContainNoLinqTemporaryBoxingOrReflectionDispatch()
    {
        string root = FindRepositoryRoot();
        string robot = Read(root, "GameSvr", "RobotPlay", "RobotPlayObject.cs");
        string capture = ExtractMethod(robot, "private AIConfigRuntimeState CaptureAIConfigRuntimeState()");
        Assert.Contains("CloneUserItems(m_ItemList)", capture, StringComparison.Ordinal);
        Assert.Contains("CloneList(m_AISayMsgList)", capture, StringComparison.Ordinal);
        AssertNoForbiddenHotPathOperations(capture);
        AssertNoForbiddenHotPathOperations(ExtractMethod(robot, "internal IReadOnlyList<string> GetAIConfigWatchFilePaths()"));

        string engine = Read(root, "GameSvr", "UsrSystem", "UsrEngn.cs");
        AssertNoForbiddenHotPathOperations(ExtractMethod(engine, "private void ProcessWorldTick()"));
        AssertNoForbiddenHotPathOperations(ExtractMethod(engine, "private void ApplyMonDropItem(TBaseObject mon, TMonItem monItem, int itemCountOverride = -1)"));
        string findMerchant = ExtractMethod(engine, "public object FindMerchant(int merchantId)");
        Assert.Contains("as NormNpc", findMerchant, StringComparison.Ordinal);
        AssertNoForbiddenHotPathOperations(findMerchant);

        string robotRun = ExtractMethod(
            Read(root, "GameSvr", "RobotPlay", "RobotPlayObject.Base.cs"),
            "public override void Run()");
        AssertNoForbiddenHotPathOperations(robotRun);

        string behavior = ExtractMethod(
            Read(root, "Robot.Core", "StandardRobotBehavior.cs"),
            "public RobotDecision Decide(in RobotObservation observation, ref RobotBlackboard blackboard)");
        AssertNoForbiddenHotPathOperations(behavior);

        string config = ExtractMethod(
            Read(root, "GameSvr", "Configs", "AIObjectConf.cs"),
            "public void LoadConfig(RobotPlayObject playObject)");
        Assert.DoesNotContain("new ArrayList(new", config, StringComparison.Ordinal);
        Assert.Contains("HotPathValueSets.IsEquipmentValueMode", config, StringComparison.Ordinal);

        string monitor = ExtractMethod(
            Read(root, "GameSvr", "Scripting", "RobotConfigHotReloadMonitor.cs"),
            "private IReadOnlyList<string> CollectWatchFiles()");
        AssertNoForbiddenHotPathOperations(monitor);
    }

    [Fact]
    public void Phase1EvidenceDocumentsMeasuredScopeAndLoggingBoundary()
    {
        string root = FindRepositoryRoot();
        string adr = Read(root, "Architecture", "ADR", "ADR-0097-phase1-hot-path-cleanup.md");
        string report = Read(root, "Performance", "Baselines", "phase1-hot-path-cleanup-20260714.md");
        string todo = Read(root, "极致性能与统一假人架构改造TODO.md");

        Assert.Contains("- 状态：已接受", adr, StringComparison.Ordinal);
        Assert.Contains("后台管理缓冲始终完整记录", adr, StringComparison.Ordinal);
        Assert.Contains("LegacyLinqSnapshotClone", report, StringComparison.Ordinal);
        Assert.Contains("DirectLoopSnapshotClone", report, StringComparison.Ordinal);
        Assert.Contains("GameSvr.ScriptCompatibility", report, StringComparison.Ordinal);
        Assert.Contains("- [x] 移除热路径 LINQ、闭包、装箱、反射、重复枚举和关闭日志时的字符串构造。", todo,
            StringComparison.Ordinal);
    }

    private static TUserItem CreateItem(int makeIndex, byte marker)
    {
        var item = new TUserItem
        {
            MakeIndex = makeIndex,
            wIndex = (ushort)(makeIndex + 10),
            Dura = 500,
            DuraMax = 1_000
        };
        item.btValue[0] = marker;
        item.ItemAddInts[0] = makeIndex * 10;
        return item;
    }

    private static void AssertNoForbiddenHotPathOperations(string source)
    {
        string[] forbidden =
        [
            ".Select(",
            ".Where(",
            ".Cast<",
            ".ToList(",
            ".ToArray(",
            "Enumerable.",
            "=>",
            "new ArrayList(new",
            ".GetType()",
            "Convert.ChangeType"
        ];
        foreach (string operation in forbidden)
        {
            Assert.DoesNotContain(operation, source, StringComparison.Ordinal);
        }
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

    private static string Read(string root, params string[] segments) =>
        File.ReadAllText(Path.Combine(new[] { root }.Concat(segments).ToArray()));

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
