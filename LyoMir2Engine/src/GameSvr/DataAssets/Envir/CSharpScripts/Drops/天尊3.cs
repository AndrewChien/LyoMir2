using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/天尊3.txt
    /// Key：Drops/天尊3
    /// </summary>
    public sealed class Drops_天尊3_84023708 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/天尊3");


            registry.Drops.Register(table);
        }
    }
}
