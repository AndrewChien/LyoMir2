using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/流觞弓匠.txt
    /// Key：Drops/流觞弓匠
    /// </summary>
    public sealed class Drops_流觞弓匠_d6f1d9d0 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/流觞弓匠");


            registry.Drops.Register(table);
        }
    }
}
