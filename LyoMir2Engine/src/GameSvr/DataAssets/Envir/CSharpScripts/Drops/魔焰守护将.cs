using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/魔焰守护将.txt
    /// Key：Drops/魔焰守护将
    /// </summary>
    public sealed class Drops_魔焰守护将_ca8e33be : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/魔焰守护将");


            registry.Drops.Register(table);
        }
    }
}
