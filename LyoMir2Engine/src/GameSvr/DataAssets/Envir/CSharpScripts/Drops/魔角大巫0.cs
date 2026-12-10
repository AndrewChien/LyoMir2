using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/魔角大巫0.txt
    /// Key：Drops/魔角大巫0
    /// </summary>
    public sealed class Drops_魔角大巫0_70acbdf3 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/魔角大巫0");


            registry.Drops.Register(table);
        }
    }
}
