using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/业火投石手.txt
    /// Key：Drops/业火投石手
    /// </summary>
    public sealed class Drops_业火投石手_4195e6d5 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/业火投石手");


            registry.Drops.Register(table);
        }
    }
}
