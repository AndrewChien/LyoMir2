using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/岩石精灵0.txt
    /// Key：Drops/岩石精灵0
    /// </summary>
    public sealed class Drops_岩石精灵0_fc0ba6ed : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/岩石精灵0");


            registry.Drops.Register(table);
        }
    }
}
