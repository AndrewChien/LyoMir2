using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/满月之寒冰守将.txt
    /// Key：Drops/满月之寒冰守将
    /// </summary>
    public sealed class Drops_满月之寒冰守将_b6b82819 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/满月之寒冰守将");


            registry.Drops.Register(table);
        }
    }
}
