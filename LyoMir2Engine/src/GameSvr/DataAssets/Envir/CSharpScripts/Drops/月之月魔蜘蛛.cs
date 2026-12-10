using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/月之月魔蜘蛛.txt
    /// Key：Drops/月之月魔蜘蛛
    /// </summary>
    public sealed class Drops_月之月魔蜘蛛_6c0b66a9 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/月之月魔蜘蛛");


            registry.Drops.Register(table);
        }
    }
}
