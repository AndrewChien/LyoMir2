using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/巨象锤兵.txt
    /// Key：Drops/巨象锤兵
    /// </summary>
    public sealed class Drops_巨象锤兵_4b38c18a : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/巨象锤兵");


            registry.Drops.Register(table);
        }
    }
}
