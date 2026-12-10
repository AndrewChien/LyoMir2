using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/通道门2.txt
    /// Key：Drops/通道门2
    /// </summary>
    public sealed class Drops_通道门2_40bf77c2 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/通道门2");


            registry.Drops.Register(table);
        }
    }
}
