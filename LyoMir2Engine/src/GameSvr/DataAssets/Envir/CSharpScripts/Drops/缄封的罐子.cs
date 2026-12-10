using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/缄封的罐子.txt
    /// Key：Drops/缄封的罐子
    /// </summary>
    public sealed class Drops_缄封的罐子_442e8b0a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/缄封的罐子");


            registry.Drops.Register(table);
        }
    }
}
