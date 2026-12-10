using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/魔石巨人.txt
    /// Key：Drops/魔石巨人
    /// </summary>
    public sealed class Drops_魔石巨人_6b2e4c5f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/魔石巨人");


            registry.Drops.Register(table);
        }
    }
}
