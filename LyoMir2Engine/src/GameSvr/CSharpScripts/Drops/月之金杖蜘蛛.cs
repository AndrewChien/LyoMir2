using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/月之金杖蜘蛛.txt
    /// Key：Drops/月之金杖蜘蛛
    /// </summary>
    public sealed class Drops_月之金杖蜘蛛_81a45d02 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/月之金杖蜘蛛");


            registry.Drops.Register(table);
        }
    }
}
