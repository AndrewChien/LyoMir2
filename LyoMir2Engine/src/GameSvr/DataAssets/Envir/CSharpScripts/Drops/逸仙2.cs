using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/逸仙2.txt
    /// Key：Drops/逸仙2
    /// </summary>
    public sealed class Drops_逸仙2_1e7d489c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/逸仙2");


            registry.Drops.Register(table);
        }
    }
}
