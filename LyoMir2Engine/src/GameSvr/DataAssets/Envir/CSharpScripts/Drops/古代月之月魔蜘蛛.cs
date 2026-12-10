using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代月之月魔蜘蛛.txt
    /// Key：Drops/古代月之月魔蜘蛛
    /// </summary>
    public sealed class Drops_古代月之月魔蜘蛛_224ccfec : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代月之月魔蜘蛛");


            registry.Drops.Register(table);
        }
    }
}
