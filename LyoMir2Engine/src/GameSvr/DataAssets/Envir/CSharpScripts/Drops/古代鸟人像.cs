using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代鸟人像.txt
    /// Key：Drops/古代鸟人像
    /// </summary>
    public sealed class Drops_古代鸟人像_a0046e64 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代鸟人像");


            registry.Drops.Register(table);
        }
    }
}
