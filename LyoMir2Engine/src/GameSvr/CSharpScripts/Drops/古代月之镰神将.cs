using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代月之镰神将.txt
    /// Key：Drops/古代月之镰神将
    /// </summary>
    public sealed class Drops_古代月之镰神将_03a27b18 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代月之镰神将");


            registry.Drops.Register(table);
        }
    }
}
