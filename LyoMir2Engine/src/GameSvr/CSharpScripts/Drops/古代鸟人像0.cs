using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代鸟人像0.txt
    /// Key：Drops/古代鸟人像0
    /// </summary>
    public sealed class Drops_古代鸟人像0_75bf7c49 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代鸟人像0");


            registry.Drops.Register(table);
        }
    }
}
