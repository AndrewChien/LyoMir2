using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/浪人鬼.txt
    /// Key：Drops/浪人鬼
    /// </summary>
    public sealed class Drops_浪人鬼_ed97caad : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/浪人鬼");


            registry.Drops.Register(table);
        }
    }
}
