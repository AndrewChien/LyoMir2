using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/魅蛇.txt
    /// Key：Drops/魅蛇
    /// </summary>
    public sealed class Drops_魅蛇_09dc2f9a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/魅蛇");


            registry.Drops.Register(table);
        }
    }
}
