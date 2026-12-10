using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/天月0.txt
    /// Key：Drops/天月0
    /// </summary>
    public sealed class Drops_天月0_849f3b2d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/天月0");


            registry.Drops.Register(table);
        }
    }
}
