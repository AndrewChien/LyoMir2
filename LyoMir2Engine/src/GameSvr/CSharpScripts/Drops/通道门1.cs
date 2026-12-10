using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/通道门1.txt
    /// Key：Drops/通道门1
    /// </summary>
    public sealed class Drops_通道门1_1b462cf1 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/通道门1");


            registry.Drops.Register(table);
        }
    }
}
