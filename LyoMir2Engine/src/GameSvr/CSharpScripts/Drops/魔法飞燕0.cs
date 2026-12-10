using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/魔法飞燕0.txt
    /// Key：Drops/魔法飞燕0
    /// </summary>
    public sealed class Drops_魔法飞燕0_1a31cecf : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/魔法飞燕0");


            registry.Drops.Register(table);
        }
    }
}
