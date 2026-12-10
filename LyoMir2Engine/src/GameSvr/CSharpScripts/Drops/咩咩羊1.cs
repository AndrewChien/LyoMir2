using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/咩咩羊1.txt
    /// Key：Drops/咩咩羊1
    /// </summary>
    public sealed class Drops_咩咩羊1_59568055 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/咩咩羊1");


            registry.Drops.Register(table);
        }
    }
}
