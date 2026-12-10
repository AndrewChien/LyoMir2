using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/逸仙3.txt
    /// Key：Drops/逸仙3
    /// </summary>
    public sealed class Drops_逸仙3_c0104b4d : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/逸仙3");


            registry.Drops.Register(table);
        }
    }
}
