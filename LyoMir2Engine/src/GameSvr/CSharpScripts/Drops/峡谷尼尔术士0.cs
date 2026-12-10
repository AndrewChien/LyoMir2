using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/峡谷尼尔术士0.txt
    /// Key：Drops/峡谷尼尔术士0
    /// </summary>
    public sealed class Drops_峡谷尼尔术士0_a48a970c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/峡谷尼尔术士0");


            registry.Drops.Register(table);
        }
    }
}
