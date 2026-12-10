using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/石魔兽0.txt
    /// Key：Drops/石魔兽0
    /// </summary>
    public sealed class Drops_石魔兽0_a348e8f6 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/石魔兽0");


            registry.Drops.Register(table);
        }
    }
}
