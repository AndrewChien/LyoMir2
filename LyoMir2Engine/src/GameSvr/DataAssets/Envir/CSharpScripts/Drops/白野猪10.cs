using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/白野猪10.txt
    /// Key：Drops/白野猪10
    /// </summary>
    public sealed class Drops_白野猪10_47aa052c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/白野猪10");


            registry.Drops.Register(table);
        }
    }
}
