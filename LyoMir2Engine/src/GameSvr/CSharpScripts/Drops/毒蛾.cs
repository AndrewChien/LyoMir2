using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/毒蛾.txt
    /// Key：Drops/毒蛾
    /// </summary>
    public sealed class Drops_毒蛾_b75605bf : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/毒蛾");


            registry.Drops.Register(table);
        }
    }
}
