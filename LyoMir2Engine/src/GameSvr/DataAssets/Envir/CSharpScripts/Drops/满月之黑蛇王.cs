using GameSvr.Scripting;

namespace LomScripts.Drops
{
    /// <summary>
    /// 自动生成：对齐 Envir/Drops/满月之黑蛇王.txt
    /// Key：Drops/满月之黑蛇王
    /// </summary>
    public sealed class Drops_满月之黑蛇王_88a90869 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var table = new DropTableDefinition("Drops/满月之黑蛇王");


            registry.Drops.Register(table);
        }
    }
}
