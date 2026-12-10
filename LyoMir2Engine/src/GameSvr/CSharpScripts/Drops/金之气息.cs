using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/金之气息.txt
    /// Key：Drops/金之气息
    /// </summary>
    public sealed class Drops_金之气息_92fdb5eb : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/金之气息");


            registry.Drops.Register(table);
        }
    }
}
