using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/玄壶.txt
    /// Key：Drops/玄壶
    /// </summary>
    public sealed class Drops_玄壶_a966f74e : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/玄壶");


            registry.Drops.Register(table);
        }
    }
}
