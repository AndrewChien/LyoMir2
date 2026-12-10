using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/变异的道场法师.txt
    /// Key：Drops/变异的道场法师
    /// </summary>
    public sealed class Drops_变异的道场法师_ee564bfe : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/变异的道场法师");


            registry.Drops.Register(table);
        }
    }
}
