using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/溺水的奴隶0.txt
    /// Key：Drops/溺水的奴隶0
    /// </summary>
    public sealed class Drops_溺水的奴隶0_915305d7 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/溺水的奴隶0");


            registry.Drops.Register(table);
        }
    }
}
