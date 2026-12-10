using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/混沌教主.txt
    /// Key：Drops/混沌教主
    /// </summary>
    public sealed class Drops_混沌教主_f63ef362 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/混沌教主");


            registry.Drops.Register(table);
        }
    }
}
