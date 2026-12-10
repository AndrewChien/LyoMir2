using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/弓箭手.txt
    /// Key：Drops/弓箭手
    /// </summary>
    public sealed class Drops_弓箭手_3d586722 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/弓箭手");


            registry.Drops.Register(table);
        }
    }
}
