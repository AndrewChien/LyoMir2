using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/大蟒0.txt
    /// Key：Drops/大蟒0
    /// </summary>
    public sealed class Drops_大蟒0_a7c03d5f : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/大蟒0");


            registry.Drops.Register(table);
        }
    }
}
