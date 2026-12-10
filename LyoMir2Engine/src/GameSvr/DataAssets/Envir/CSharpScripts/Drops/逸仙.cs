using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/逸仙.txt
    /// Key：Drops/逸仙
    /// </summary>
    public sealed class Drops_逸仙_c73c3744 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/逸仙");


            registry.Drops.Register(table);
        }
    }
}
