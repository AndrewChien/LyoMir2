using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/寒冰羊人.txt
    /// Key：Drops/寒冰羊人
    /// </summary>
    public sealed class Drops_寒冰羊人_732369a2 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/寒冰羊人");


            registry.Drops.Register(table);
        }
    }
}
