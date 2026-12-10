using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/魔风石怪0.txt
    /// Key：Drops/魔风石怪0
    /// </summary>
    public sealed class Drops_魔风石怪0_08391d09 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/魔风石怪0");


            registry.Drops.Register(table);
        }
    }
}
