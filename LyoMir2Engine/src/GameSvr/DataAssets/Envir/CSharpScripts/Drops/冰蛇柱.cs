using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/冰蛇柱.txt
    /// Key：Drops/冰蛇柱
    /// </summary>
    public sealed class Drops_冰蛇柱_24be599d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/冰蛇柱");


            registry.Drops.Register(table);
        }
    }
}
