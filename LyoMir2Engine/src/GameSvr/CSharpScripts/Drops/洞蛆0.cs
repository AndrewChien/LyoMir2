using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/洞蛆0.txt
    /// Key：Drops/洞蛆0
    /// </summary>
    public sealed class Drops_洞蛆0_26a2c3ac : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/洞蛆0");


            registry.Drops.Register(table);
        }
    }
}
