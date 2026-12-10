using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代月之金杖蜘蛛.txt
    /// Key：Drops/古代月之金杖蜘蛛
    /// </summary>
    public sealed class Drops_古代月之金杖蜘蛛_7bc1038d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代月之金杖蜘蛛");


            registry.Drops.Register(table);
        }
    }
}
