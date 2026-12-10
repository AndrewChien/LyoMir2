using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/01Fishing.txt
    /// Key：Drops/01Fishing
    /// </summary>
    public sealed class Drops_01Fishing_b5b1800c : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/01Fishing");


            registry.Drops.Register(table);
        }
    }
}
