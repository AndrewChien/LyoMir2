using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/峡谷尼尔刺客0.txt
    /// Key：Drops/峡谷尼尔刺客0
    /// </summary>
    public sealed class Drops_峡谷尼尔刺客0_c6965570 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/峡谷尼尔刺客0");


            registry.Drops.Register(table);
        }
    }
}
