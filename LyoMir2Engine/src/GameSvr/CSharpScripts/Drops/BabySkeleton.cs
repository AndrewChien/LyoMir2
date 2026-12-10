using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/BabySkeleton.txt
    /// Key：Drops/BabySkeleton
    /// </summary>
    public sealed class Drops_BabySkeleton_fe81bfb7 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/BabySkeleton");


            registry.Drops.Register(table);
        }
    }
}
