using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/咒魔幻术师.txt
    /// Key：Drops/咒魔幻术师
    /// </summary>
    public sealed class Drops_咒魔幻术师_e4f1fef6 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/咒魔幻术师");


            registry.Drops.Register(table);
        }
    }
}
