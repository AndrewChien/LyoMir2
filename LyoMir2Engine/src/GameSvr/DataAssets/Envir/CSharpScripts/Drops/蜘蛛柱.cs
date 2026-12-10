using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/蜘蛛柱.txt
    /// Key：Drops/蜘蛛柱
    /// </summary>
    public sealed class Drops_蜘蛛柱_6b3df6fa : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/蜘蛛柱");


            registry.Drops.Register(table);
        }
    }
}
