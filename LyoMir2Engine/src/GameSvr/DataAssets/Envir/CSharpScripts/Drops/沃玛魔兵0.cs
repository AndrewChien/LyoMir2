using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/沃玛魔兵0.txt
    /// Key：Drops/沃玛魔兵0
    /// </summary>
    public sealed class Drops_沃玛魔兵0_91164d8f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/沃玛魔兵0");


            registry.Drops.Register(table);
        }
    }
}
