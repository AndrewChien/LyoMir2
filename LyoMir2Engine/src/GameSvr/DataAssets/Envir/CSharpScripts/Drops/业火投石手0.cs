using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/业火投石手0.txt
    /// Key：Drops/业火投石手0
    /// </summary>
    public sealed class Drops_业火投石手0_33f798de : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/业火投石手0");


            registry.Drops.Register(table);
        }
    }
}
