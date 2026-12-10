using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/逸仙1.txt
    /// Key：Drops/逸仙1
    /// </summary>
    public sealed class Drops_逸仙1_a2460e99 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/逸仙1");


            registry.Drops.Register(table);
        }
    }
}
