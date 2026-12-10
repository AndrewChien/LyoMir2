using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/寒冰之门.txt
    /// Key：Drops/寒冰之门
    /// </summary>
    public sealed class Drops_寒冰之门_f62fe58b : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/寒冰之门");


            registry.Drops.Register(table);
        }
    }
}
