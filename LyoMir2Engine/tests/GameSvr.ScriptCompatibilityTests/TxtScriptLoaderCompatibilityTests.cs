using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using GameSvr.Configs;
using GameSvr.Scripting;
using SystemModule.Common;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class TxtScriptLoaderCompatibilityTests
{
    private static readonly MethodInfo MakeNewScript =
        typeof(ScriptSystem).GetMethod(
            "LoadScriptFile_MakeNewScript",
            BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("TXT script factory was not found.");

    private static readonly MethodInfo InitializeAppendLabel =
        typeof(ScriptSystem).GetMethod(
            "InitializeAppendLabel",
            BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("TXT system label initializer was not found.");

    private static readonly MethodInfo IsIgnoredLine =
        typeof(ScriptSystem).GetMethod(
            "IsTxtScriptIgnoredLine",
            BindingFlags.Static | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("TXT ignored-line classifier was not found.");

    private static readonly MethodInfo LoadCallScript =
        typeof(ScriptSystem).GetMethod(
            "LoadCallScript",
            BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("TXT call loader was not found.");

    private static readonly MethodInfo LoadCallScriptSegment =
        typeof(ScriptSystem).GetMethod(
            "LoadScriptFile_LoadCallScript",
            BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("TXT call segment loader was not found.");

    static TxtScriptLoaderCompatibilityTests()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    [Fact]
    public void ScriptRecordListResolvesLabelsCaseInsensitively()
    {
        var npc = CreateNpcForParserTests();
        var script = (TScript)MakeNewScript.Invoke(new ScriptSystem(), new object[] { npc })!;
        script.RecordList.Add("@Main", new TSayingRecord { sLabel = "@Main" });

        Assert.True(script.RecordList.TryGetValue("@main", out var record));
        Assert.Equal("@Main", record.sLabel);
    }

    [Fact]
    public void SystemLabelIndexingIsCaseInsensitive()
    {
        var npc = CreateNpcForParserTests();
        Array.Fill(npc.FGotoLable, -1);

        InitializeAppendLabel.Invoke(new ScriptSystem(), new object[] { npc, "@login", 7 });

        Assert.Equal(7, npc.FGotoLable[SctiptDef.NLOGIN]);

        InitializeAppendLabel.Invoke(new ScriptSystem(), new object[] { npc, "@herologin", 8 });

        Assert.Equal(8, npc.FGotoLable[SctiptDef.NHEROLOGIN]);

        InitializeAppendLabel.Invoke(new ScriptSystem(), new object[] { npc, "@playoffline", 9 });

        Assert.Equal(9, npc.FGotoLable[SctiptDef.NPLAYOFFLINE]);

        InitializeAppendLabel.Invoke(new ScriptSystem(), new object[] { npc, "@playreconnection", 10 });

        Assert.Equal(10, npc.FGotoLable[SctiptDef.NPLAYRECONNECTION]);
    }

    [Theory]
    [InlineData("", true)]
    [InlineData("   ", true)]
    [InlineData(";comment", true)]
    [InlineData("\uFEFF;\u00A0comment", true)]
    [InlineData("/comment", true)]
    [InlineData("GIVE Sword 1", false)]
    public void TxtIgnoredLineClassifierHandlesBlankAndCommentForms(string line, bool expected)
    {
        var ignored = (bool)IsIgnoredLine.Invoke(null, new object[] { line })!;

        Assert.Equal(expected, ignored);
    }

    [Fact]
    public void LoadCallScriptFiltersIgnoredLinesAndNormalizesCopiedWhitespace()
    {
        var loadList = new StringList();
        loadList.AppendText("");
        loadList.AppendText(" \u00A0 ");
        loadList.AppendText("; comment");
        loadList.AppendText("\uFEFF/\u00A0comment");
        loadList.AppendText("\uFEFFGIVE\u00A0Sword\u30001\u200B");
        var success = false;
        object[] args = { loadList, success };

        LoadCallScript.Invoke(new ScriptSystem(), args);

        var result = (StringList)args[0];
        Assert.True((bool)args[1]);
        Assert.Equal(1, result.Count);
        Assert.Equal("GIVE Sword 1", result[0]);
    }

    [Fact]
    public void CallScriptSegmentLoaderSkipsIgnoredLinesInsideLabelBlock()
    {
        var scriptFile = Path.Combine(Path.GetTempPath(), "LyoMir2", Guid.NewGuid().ToString("N") + ".txt");
        Directory.CreateDirectory(Path.GetDirectoryName(scriptFile)!);
        File.WriteAllLines(
            scriptFile,
            new[]
            {
                "; heading",
                "",
                "[@Main]",
                "{",
                "; inside",
                "/ inside",
                "GIVE Sword 1",
                "}"
            },
            Encoding.ASCII);

        try
        {
            var list = new StringList();
            var loaded = (bool)LoadCallScriptSegment.Invoke(
                new ScriptSystem(),
                new object[] { "QuestDiary/test", scriptFile, "@Main", list })!;

            Assert.True(loaded);
            Assert.Equal(2, list.Count);
            Assert.Equal("[@Main]", list[0]);
            Assert.Equal("GIVE Sword 1", list[1]);
        }
        finally
        {
            File.Delete(scriptFile);
        }
    }

    [Theory]
    [InlineData("@NumberButtonClick1")]
    [InlineData("@ButtonClick1")]
    [InlineData("@SkillLevelEx1")]
    [InlineData("@KillMon")]
    [InlineData("@KillPlay")]
    [InlineData("@HeroKillMon")]
    [InlineData("@OnKillMob")]
    [InlineData("@GroupKillMon")]
    [InlineData("@OnSlaveDie")]
    [InlineData("@OnCloneDie")]
    [InlineData("@ActiveTitle_01")]
    [InlineData("@UnactiveTitle_01")]
    [InlineData("@StartGroup")]
    [InlineData("@GroupCreate")]
    [InlineData("@GroupAddMember")]
    [InlineData("@GroupDelMember")]
    [InlineData("@LeaveGroup")]
    [InlineData("@JoinGuild")]
    [InlineData("@KillSlave")]
    [InlineData("@Attack")]
    [InlineData("@MagicAttack")]
    [InlineData("@MagSelfFunc2")]
    [InlineData("@MagTagFunc2")]
    [InlineData("@MagTagFuncEx2")]
    [InlineData("@MagMonFunc2")]
    [InlineData("@Struck")]
    [InlineData("@MagicStruck")]
    [InlineData("@HeroAttack")]
    [InlineData("@HeroMagicAttack")]
    [InlineData("@HeroStruck")]
    [InlineData("@HeroMagicStruck")]
    [InlineData("@HeroDie")]
    [InlineData("@H.PickUpItemEx")]
    [InlineData("@TakeOn0")]
    [InlineData("@TakeOn")]
    [InlineData("@TakeOnEx")]
    [InlineData("@TakeOnDragonBlade")]
    [InlineData("@TakeOff0")]
    [InlineData("@TakeOff1")]
    [InlineData("@TakeOff")]
    [InlineData("@TakeOffEx")]
    [InlineData("@TakeOffDragonBlade")]
    [InlineData("@UnMasterEnd1")]
    [InlineData("@UnMasterEnd")]
    public void QFunctionSuffixesLoadAsOrdinaryLabels(string label)
    {
        AssertNpcLabelLoadsAsOrdinaryLabel(label);
    }

    [Fact]
    public void QFunctionStartupLoadsAsOrdinaryLabel()
    {
        AssertNpcLabelLoadsAsOrdinaryLabel("@Startup");
    }

    [Theory]
    [InlineData("@@InPutString")]
    [InlineData("@@InPutInteger")]
    [InlineData("@@InputString1")]
    [InlineData("@@InputInteger22")]
    [InlineData("@InputString1")]
    [InlineData("@InputInteger22")]
    [InlineData("@InputStringFilter")]
    [InlineData("@InputIntegerFilter")]
    public void InputRequestAndFilterLabelsLoadAsOrdinaryLabels(string label)
    {
        AssertNpcLabelLoadsAsOrdinaryLabel(label);
    }

    [Fact]
    public void NpcDialogElementsStayInSayText()
    {
        var previousConfigPath = M2Share.sConfigPath;
        var previousEnvirDir = M2Share.g_Config.sEnvirDir;
        var previousScriptMode = M2Share.g_Config.ScriptMode;
        var tempRoot = Path.Combine(Path.GetTempPath(), "LyoMir2", Guid.NewGuid().ToString("N"));
        var scriptDir = Path.Combine(tempRoot, "Envir", M2Share.sNpc_def);
        Directory.CreateDirectory(scriptDir);
        const string sayLine = "<COUNTDOWN:10:1:249:10:20:@Done><IMGCOUNTDOWN:10:1:100:1:10:40/@Done><ItemShow:D:F:X:Y:Z:W:G:U>";
        File.WriteAllLines(
            Path.Combine(scriptDir, "DialogElements.txt"),
            new[]
            {
                "[@Main]",
                "#SAY",
                sayLine
            },
            Encoding.UTF8);

        try
        {
            M2Share.sConfigPath = tempRoot;
            M2Share.g_Config.sEnvirDir = "Envir";
            M2Share.g_Config.ScriptMode = ScriptModePolicy.TxtConfigValue;

            var npc = CreateNpcForParserTests();
            var result = new ScriptSystem().LoadScriptFile(npc, M2Share.sNpc_def, "DialogElements", false);

            Assert.Equal(1, result);
            var record = npc.m_ScriptList
                .Select(script => script.RecordList.TryGetValue("@Main", out var value) ? value : null)
                .Single(value => value != null);
            Assert.Equal(sayLine, record!.ProcedureList.Single().sSayMsg);
        }
        finally
        {
            M2Share.g_Config.ScriptMode = previousScriptMode;
            M2Share.g_Config.sEnvirDir = previousEnvirDir;
            M2Share.sConfigPath = previousConfigPath;
            Directory.Delete(tempRoot, true);
        }
    }

    private static void AssertNpcLabelLoadsAsOrdinaryLabel(string label)
    {
        var previousConfigPath = M2Share.sConfigPath;
        var previousEnvirDir = M2Share.g_Config.sEnvirDir;
        var previousScriptMode = M2Share.g_Config.ScriptMode;
        var tempRoot = Path.Combine(Path.GetTempPath(), "LyoMir2", Guid.NewGuid().ToString("N"));
        var scriptDir = Path.Combine(tempRoot, "Envir", M2Share.sNpc_def);
        Directory.CreateDirectory(scriptDir);
        var scriptName = "ClickLabel" + label[1..].Replace("@", string.Empty);
        File.WriteAllLines(
            Path.Combine(scriptDir, scriptName + ".txt"),
            new[]
            {
                "[" + label + "]",
                "#SAY",
                "ok"
            },
            Encoding.UTF8);

        try
        {
            M2Share.sConfigPath = tempRoot;
            M2Share.g_Config.sEnvirDir = "Envir";
            M2Share.g_Config.ScriptMode = ScriptModePolicy.TxtConfigValue;

            var npc = CreateNpcForParserTests();
            var result = new ScriptSystem().LoadScriptFile(npc, M2Share.sNpc_def, scriptName, false);

            Assert.Equal(1, result);
            var record = npc.m_ScriptList
                .Select(script => script.RecordList.TryGetValue(label, out var value) ? value : null)
                .Single(value => value != null);
            Assert.Equal(label, record!.sLabel);
            Assert.Equal("ok", record.ProcedureList.Single().sSayMsg);
        }
        finally
        {
            M2Share.g_Config.ScriptMode = previousScriptMode;
            M2Share.g_Config.sEnvirDir = previousEnvirDir;
            M2Share.sConfigPath = previousConfigPath;
            Directory.Delete(tempRoot, true);
        }
    }

    private static NormNpc CreateNpcForParserTests()
    {
        var npc = (NormNpc)RuntimeHelpers.GetUninitializedObject(typeof(NormNpc));
        npc.m_ScriptList = new List<TScript>();
        npc.FGotoLable = new int[100];
        return npc;
    }
}
