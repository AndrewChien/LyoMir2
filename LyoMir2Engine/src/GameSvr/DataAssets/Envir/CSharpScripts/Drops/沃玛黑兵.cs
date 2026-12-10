using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/沃玛黑兵.txt
    /// Key：Drops/沃玛黑兵
    /// </summary>
    public sealed class Drops_沃玛黑兵_e809b383 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/沃玛黑兵");


            registry.Drops.Register(table);
        }
    }
}
