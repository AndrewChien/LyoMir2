using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/异秘鱼人0.txt
    /// Key：Drops/异秘鱼人0
    /// </summary>
    public sealed class Drops_异秘鱼人0_8395a775 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/异秘鱼人0");


            registry.Drops.Register(table);
        }
    }
}
