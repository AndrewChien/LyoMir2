using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/沼玄武0.txt
    /// Key：Drops/沼玄武0
    /// </summary>
    public sealed class Drops_沼玄武0_f046b2e3 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/沼玄武0");


            registry.Drops.Register(table);
        }
    }
}
