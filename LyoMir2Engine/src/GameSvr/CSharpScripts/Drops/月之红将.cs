using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/月之红将.txt
    /// Key：Drops/月之红将
    /// </summary>
    public sealed class Drops_月之红将_e558f119 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/月之红将");


            registry.Drops.Register(table);
        }
    }
}
