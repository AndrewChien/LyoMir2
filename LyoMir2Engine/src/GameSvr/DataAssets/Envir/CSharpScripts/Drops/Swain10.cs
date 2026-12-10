using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/Swain10.txt
    /// Key：Drops/Swain10
    /// </summary>
    public sealed class Drops_Swain10_9cba5af8 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/Swain10");


            registry.Drops.Register(table);
        }
    }
}
