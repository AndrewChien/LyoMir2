using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代红野猪0.txt
    /// Key：Drops/古代红野猪0
    /// </summary>
    public sealed class Drops_古代红野猪0_a51ca768 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代红野猪0");


            registry.Drops.Register(table);
        }
    }
}
