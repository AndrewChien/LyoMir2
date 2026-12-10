using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/气元素0.txt
    /// Key：Drops/气元素0
    /// </summary>
    public sealed class Drops_气元素0_9e957798 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/气元素0");


            registry.Drops.Register(table);
        }
    }
}
