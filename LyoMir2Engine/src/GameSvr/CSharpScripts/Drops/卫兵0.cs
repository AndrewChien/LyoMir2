using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/卫兵0.txt
    /// Key：Drops/卫兵0
    /// </summary>
    public sealed class Drops_卫兵0_accf00ba : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/卫兵0");


            registry.Drops.Register(table);
        }
    }
}
