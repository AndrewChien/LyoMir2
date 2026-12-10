using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/暗黑噬夢者.txt
    /// Key：Drops/暗黑噬夢者
    /// </summary>
    public sealed class Drops_暗黑噬夢者_71e01c54 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/暗黑噬夢者");


            registry.Drops.Register(table);
        }
    }
}
