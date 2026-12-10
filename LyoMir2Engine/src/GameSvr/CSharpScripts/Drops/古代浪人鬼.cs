using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代浪人鬼.txt
    /// Key：Drops/古代浪人鬼
    /// </summary>
    public sealed class Drops_古代浪人鬼_b89f24f4 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代浪人鬼");


            registry.Drops.Register(table);
        }
    }
}
