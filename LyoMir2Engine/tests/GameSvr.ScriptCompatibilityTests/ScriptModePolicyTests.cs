using GameSvr.Scripting;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class ScriptModePolicyTests
{
    [Theory]
    [InlineData("Txt", ScriptRuntimeMode.Txt)]
    [InlineData("CSharp", ScriptRuntimeMode.CSharp)]
    [InlineData("C#", ScriptRuntimeMode.CSharp)]
    public void ScriptModeParserAcceptsOnlyProjectScriptModes(string rawMode, ScriptRuntimeMode expected)
    {
        Assert.True(ScriptModePolicy.TryParse(rawMode, out var mode));
        Assert.Equal(expected, mode);
    }

    [Theory]
    [InlineData("OpenMir2Only")]
    [InlineData("FourEngineTxtCompat")]
    [InlineData("StrictSourceEngineTxt")]
    public void ScriptModeParserRejectsTxtCompatibilitySubModes(string rawMode)
    {
        Assert.False(ScriptModePolicy.TryParse(rawMode, out var mode));
        Assert.Equal(ScriptRuntimeMode.Txt, mode);
    }

    [Fact]
    public void ApplyToConfigMakesTxtAndCSharpRuntimeModesExclusive()
    {
        var txtConfig = new GameSvrConfig { ScriptMode = ScriptModePolicy.TxtConfigValue };
        ScriptModePolicy.ApplyToConfig(txtConfig);
        Assert.Equal(ScriptModePolicy.TxtConfigValue, txtConfig.ScriptMode);
        Assert.False(txtConfig.CSharpScriptsEnabled);
        Assert.False(txtConfig.CSharpScriptsSkipTxtNpcLoad);

        var csharpConfig = new GameSvrConfig { ScriptMode = ScriptModePolicy.CSharpConfigValue };
        ScriptModePolicy.ApplyToConfig(csharpConfig);
        Assert.Equal(ScriptModePolicy.CSharpConfigValue, csharpConfig.ScriptMode);
        Assert.True(csharpConfig.CSharpScriptsEnabled);
        Assert.True(csharpConfig.CSharpScriptsSkipTxtNpcLoad);
    }
}
