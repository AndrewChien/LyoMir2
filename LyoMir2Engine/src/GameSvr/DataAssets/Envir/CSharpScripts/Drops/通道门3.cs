using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/通道门3.txt
    /// Key：Drops/通道门3
    /// </summary>
    public sealed class Drops_通道门3_324b99d3 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/通道门3");


            registry.Drops.Register(table);
        }
    }
}
