using System.IO;
using System.Text;
using GameSvr.Scripting;

namespace LomScripts.MonGen.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/MonGen.txt。
    /// </summary>
    [ScriptModule("MonGen/MonGen", Order = 1000)]
    public sealed class MonGen : IScriptModule
    {
        private static readonly Encoding LegacyEncoding = SystemModule.LegacyProtocolEncoding.Gb2312;

        public void Register(ScriptRegistry registry)
        {
            var definition = new TextFileDefinition("MonGen/MonGen");
            var sourcePath = Path.Combine(M2Share.sConfigPath, M2Share.g_Config.sEnvirDir, "MonGen.txt");

            if (File.Exists(sourcePath))
            {
                foreach (var line in File.ReadAllLines(sourcePath, LegacyEncoding))
                {
                    definition.AddLine(line);
                }
            }

            registry.RegisterTextFile(definition);
        }
    }
}
