using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/寒冰侍卫.txt
    /// Key：Drops/寒冰侍卫
    /// </summary>
    public sealed class Drops_寒冰侍卫_062fba42 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/寒冰侍卫");


            registry.Drops.Register(table);
        }
    }
}
