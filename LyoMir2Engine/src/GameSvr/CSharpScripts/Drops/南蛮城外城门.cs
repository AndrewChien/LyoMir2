using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/南蛮城外城门.txt
    /// Key：Drops/南蛮城外城门
    /// </summary>
    public sealed class Drops_南蛮城外城门_89c0c01c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/南蛮城外城门");


            registry.Drops.Register(table);
        }
    }
}
