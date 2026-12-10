using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/骷髅精灵11.txt
    /// Key：Drops/骷髅精灵11
    /// </summary>
    public sealed class Drops_骷髅精灵11_3b1cfc1f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/骷髅精灵11");


            registry.Drops.Register(table);
        }
    }
}
