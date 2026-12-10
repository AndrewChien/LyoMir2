using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/悲月天珠0.txt
    /// Key：Drops/悲月天珠0
    /// </summary>
    public sealed class Drops_悲月天珠0_b6e9fb9a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/悲月天珠0");


            registry.Drops.Register(table);
        }
    }
}
