using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/咒魔石尊0.txt
    /// Key：Drops/咒魔石尊0
    /// </summary>
    public sealed class Drops_咒魔石尊0_84db1d48 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/咒魔石尊0");


            registry.Drops.Register(table);
        }
    }
}
