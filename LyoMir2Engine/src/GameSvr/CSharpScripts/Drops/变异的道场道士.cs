using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/变异的道场道士.txt
    /// Key：Drops/变异的道场道士
    /// </summary>
    public sealed class Drops_变异的道场道士_6484dc30 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/变异的道场道士");


            registry.Drops.Register(table);
        }
    }
}
