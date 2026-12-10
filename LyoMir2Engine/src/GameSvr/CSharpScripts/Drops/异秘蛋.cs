using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/异秘蛋.txt
    /// Key：Drops/异秘蛋
    /// </summary>
    public sealed class Drops_异秘蛋_ec35fce6 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/异秘蛋");


            registry.Drops.Register(table);
        }
    }
}
