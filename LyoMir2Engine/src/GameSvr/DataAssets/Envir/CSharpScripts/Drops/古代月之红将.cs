using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代月之红将.txt
    /// Key：Drops/古代月之红将
    /// </summary>
    public sealed class Drops_古代月之红将_17c20c00 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代月之红将");


            registry.Drops.Register(table);
        }
    }
}
