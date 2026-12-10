using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/变异多头毒蛇.txt
    /// Key：Drops/变异多头毒蛇
    /// </summary>
    public sealed class Drops_变异多头毒蛇_097df8d7 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/变异多头毒蛇");


            registry.Drops.Register(table);
        }
    }
}
