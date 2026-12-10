using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/栅栏.txt
    /// Key：Drops/栅栏
    /// </summary>
    public sealed class Drops_栅栏_71061181 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/栅栏");


            registry.Drops.Register(table);
        }
    }
}
