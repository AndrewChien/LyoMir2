using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/溺水的奴隶.txt
    /// Key：Drops/溺水的奴隶
    /// </summary>
    public sealed class Drops_溺水的奴隶_5cdcb851 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/溺水的奴隶");


            registry.Drops.Register(table);
        }
    }
}
