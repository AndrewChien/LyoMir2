using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/吸血蜘蛛.txt
    /// Key：Drops/吸血蜘蛛
    /// </summary>
    public sealed class Drops_吸血蜘蛛_a1d1ff7c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/吸血蜘蛛");


            registry.Drops.Register(table);
        }
    }
}
