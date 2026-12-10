using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/毒妖族草药师.txt
    /// Key：Drops/毒妖族草药师
    /// </summary>
    public sealed class Drops_毒妖族草药师_72b6fbc8 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/毒妖族草药师");


            registry.Drops.Register(table);
        }
    }
}
