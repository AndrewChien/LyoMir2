using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/南蛮城墙.txt
    /// Key：Drops/南蛮城墙
    /// </summary>
    public sealed class Drops_南蛮城墙_723dc2f3 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/南蛮城墙");


            registry.Drops.Register(table);
        }
    }
}
