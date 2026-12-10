using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/毒妖族战士3.txt
    /// Key：Drops/毒妖族战士3
    /// </summary>
    public sealed class Drops_毒妖族战士3_51d9d41a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/毒妖族战士3");


            registry.Drops.Register(table);
        }
    }
}
