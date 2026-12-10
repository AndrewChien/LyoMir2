using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/翼虎王.txt
    /// Key：Drops/翼虎王
    /// </summary>
    public sealed class Drops_翼虎王_b15e9d47 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/翼虎王");


            registry.Drops.Register(table);
        }
    }
}
