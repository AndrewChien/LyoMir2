using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/异秘蛋1.txt
    /// Key：Drops/异秘蛋1
    /// </summary>
    public sealed class Drops_异秘蛋1_fa993ae5 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/异秘蛋1");


            registry.Drops.Register(table);
        }
    }
}
