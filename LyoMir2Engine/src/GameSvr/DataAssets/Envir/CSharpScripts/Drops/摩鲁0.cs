using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/摩鲁0.txt
    /// Key：Drops/摩鲁0
    /// </summary>
    public sealed class Drops_摩鲁0_c0d70f19 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/摩鲁0");


            registry.Drops.Register(table);
        }
    }
}
