using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/古代沃玛教主.txt
    /// Key：Drops/古代沃玛教主
    /// </summary>
    public sealed class Drops_古代沃玛教主_7eea7618 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/古代沃玛教主");


            registry.Drops.Register(table);
        }
    }
}
