using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代鬼豚王.txt
    /// Key：Drops/古代鬼豚王
    /// </summary>
    public sealed class Drops_古代鬼豚王_bf1e8d33 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代鬼豚王");


            registry.Drops.Register(table);
        }
    }
}
