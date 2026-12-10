using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/江白.txt
    /// Key：Drops/江白
    /// </summary>
    public sealed class Drops_江白_2013f84a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/江白");


            registry.Drops.Register(table);
        }
    }
}
