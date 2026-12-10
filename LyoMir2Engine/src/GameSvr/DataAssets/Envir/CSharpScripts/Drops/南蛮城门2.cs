using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/南蛮城门2.txt
    /// Key：Drops/南蛮城门2
    /// </summary>
    public sealed class Drops_南蛮城门2_e56b61cb : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/南蛮城门2");


            registry.Drops.Register(table);
        }
    }
}
