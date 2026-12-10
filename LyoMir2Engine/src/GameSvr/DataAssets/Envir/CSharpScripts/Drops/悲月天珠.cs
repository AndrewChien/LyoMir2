using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/悲月天珠.txt
    /// Key：Drops/悲月天珠
    /// </summary>
    public sealed class Drops_悲月天珠_94b00cd8 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/悲月天珠");


            registry.Drops.Register(table);
        }
    }
}
